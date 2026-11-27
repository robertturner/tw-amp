
#include "rtos_twi_m.h"
#include "task.h"
#include "semphr.h"
#include "util.h"
#include <avr/interrupt.h>
#include <util/twi.h>

		//#define debug_putc(_c)	uart_putc(_c)

		#ifndef debug_putc
		#define debug_putc(_c)
		#else
		#include "uart.h"
		#endif


// queue packet:
//  Byte 0: address + async
//		bit 0: async
//		bit 1-7: address
//	Byte 1: ID
//	Byte 2: txLen
//	Byte 3: rxLen
//	If async:
//		Byte 4-5: callback address
//		if rxLen > 0:
//			Byte 6-7: rxBuffer
//		Byte 6 or 8 - n: tx data (of length txLen)
//	If synchronous:
//		Byte 4-5: task handle to be resumed
//		if txLen > 0
//			Byte 6-7: txBuff
//		if rxLen > 0
//			Byte 8-9: rxBuff


static xQueueHandle queue;
static xSemaphoreHandle queueAccess;
static volatile uint8_t s_newId = 1, s_address, s_currentId = 0, s_rxLen, s_txLen, * volatile s_rxBuff, * volatile s_syncTxBuff, s_numOnQueue = 0;
static volatile void * s_callbackOrTask;
static uint8_t s_queueLen;

static __inline__ void StartTransfer(void);
static int8_t PopAndStartFromISR(void);
static void PopAndStart(void);

void twiNullCallback(twiId_t transferId, uint8_t address, uint8_t *rxBuff, uint8_t rxLen)
{ 
	debug_putc(0x9a);
}

void TwiInit(uint8_t queueLen)
{
	TWBR = TWBR_VAL;
	TWCR = _BV(TWIE) | _BV(TWEN);
	TWSR = _BV(TWPS0);
	
	s_queueLen = queueLen;
	queue = xQueueCreate(queueLen, sizeof(uint8_t));
	vSemaphoreCreateBinary(queueAccess);
}

twiId_t TwiTransfer(uint8_t destAddress, uint8_t *txBuff, uint8_t txLen, uint8_t *rxBuff, uint8_t rxLen, twiCallback callback)
{
	twiId_t id;
	criticalSavedVal_t crit;

	taskXENTER_CRITICAL(crit);
	if (xSemaphoreIsTaken(queueAccess) == pdTRUE)
	{
										debug_putc(0x50);
		taskXEXIT_CRITICAL(crit);
		if (xSemaphoreTake(queueAccess, TWI_MAX_WAIT) == pdFALSE)
			return TWI_ID_ERROR_MASK;
		taskXENTER_CRITICAL(crit);
	}
	else
	{
										debug_putc(0x52);
		xSemaphoreTake(queueAccess, 0);
	}

	twiId_t currentId;
	// Get a new ID num:
	id = s_newId;
	if (s_newId >= TWI_ID_MAX)
		s_newId = TWI_ID_MIN;
	else
		++s_newId;
	currentId = s_currentId;
										debug_putc(0x53);
										debug_putc(id);
	uint8_t len = 6 + (rxLen > 0 ? 2 : 0);
	if (callback != NULL) // Async
	{
		destAddress |= 1;
		len += txLen;
	}
	else
	{
		destAddress &= 0xFE;
		len += txLen > 0 ? 2 : 0;
	}
	/*if (destAddress & 1) // Async
		len += txLen;
	else
		len += txLen > 0 ? 2 : 0;*/
	if (s_queueLen < len)
	{
										debug_putc(0x54);
		xSemaphoreGive(queueAccess);
		taskXEXIT_CRITICAL(crit);
		return TWI_ID_ERROR_MASK;
	}

	if (currentId == 0) // no transfer presently operating
	{
		s_txLen = txLen;
		s_rxLen = rxLen;
		s_rxBuff = rxBuff;
		s_currentId = id;
		s_address = destAddress;
										debug_putc(0x22);
		if (!(destAddress & 1)) // synchronous
		{
			s_syncTxBuff = txBuff;
			s_callbackOrTask = (void*)xTaskGetCurrentTaskHandle();

			StartTransfer();
			xSemaphoreGive(queueAccess);
													debug_putc(0x55);
			// We get resumed again by the twi module when we're done
			vTaskSuspendFromCritical(NULL, crit);
													debug_putc(0x56);
		}
		else
		{
			s_callbackOrTask = (void*)callback;
			for (; txLen; --txLen)
			{
													debug_putc(0x57);
				QueueSendDefinate(queue, txBuff++);
			}
			StartTransfer();
			xSemaphoreGive(queueAccess);
													debug_putc(0x58);
			taskXEXIT_CRITICAL(crit);
		}
	}
	else
	{
		taskXEXIT_CRITICAL(crit);

		if (!(destAddress & 1)) // synchronous
		{
			uint16_t tHandle = (uint16_t)xTaskGetCurrentTaskHandle();
			uint8_t buff[6] = { destAddress, id, txLen, rxLen };
			buff[4] = (uint8_t)(tHandle & 0xFF);
			buff[5] = (uint8_t)(tHandle >> 8);
													debug_putc(0x59);
			if (txLen > 0)
			{
				if (rxLen > 0)
				{
					uint8_t buff2[4];
					buff[0] = (uint8_t)((uint16_t)txBuff & 0xFF);
					buff[1] = (uint8_t)((uint16_t)txBuff >> 8);
					buff[2] = (uint8_t)((uint16_t)rxBuff & 0xFF);
					buff[3] = (uint8_t)((uint16_t)rxBuff >> 8);
					while (xQueueSendMultiple(queue, buff, buff2, 0xFFFF, 6, 4) == pdFALSE)
						;
				}
				else
				{
					uint8_t buff2[2];
					buff[0] = (uint8_t)((uint16_t)txBuff & 0xFF);
					buff[1] = (uint8_t)((uint16_t)txBuff >> 8);
					while (xQueueSendMultiple(queue, buff, buff2, 0xFFFF, 6, 2) == pdFALSE)
						;
				}
			}
			else if (rxLen > 0)
			{
				uint8_t buff2[2];
				buff[0] = (uint8_t)((uint16_t)rxBuff & 0xFF);
				buff[1] = (uint8_t)((uint16_t)rxBuff >> 8);
				while (xQueueSendMultiple(queue, buff, buff2, 0xFFFF, 6, 2) == pdFALSE)
					;
			}

			taskXENTER_CRITICAL(crit);
			{
				if (s_currentId == 0) // Job has finished in mean time so need to start this one. Pop/start job
				{
														debug_putc(0x5a);
					PopAndStart();
				}
				else
				{
					++s_numOnQueue;
														debug_putc(0x5b);
				}
				xSemaphoreGive(queueAccess);
				// We get resumed again by the twi module when we're done
			}
			vTaskSuspendFromCritical(NULL, crit);
													debug_putc(0x5c);
		}
		else
		{
													debug_putc(0x5d);
			uint8_t buff[8] = { destAddress, id, txLen, rxLen };
			buff[4] = (uint8_t)((uint16_t)callback & 0xFF);
			buff[5] = (uint8_t)((uint16_t)callback >> 8);
			if (rxLen > 0)
			{
				buff[6] = (uint8_t)((uint16_t)rxBuff & 0xFF);
				buff[7] = (uint8_t)((uint16_t)rxBuff >> 8);
				while (xQueueSendMultiple(queue, buff, txBuff, 0xFFFF, 8, txLen) == pdFALSE)
					;
			}
			else
			{
				while (xQueueSendMultiple(queue, buff, txBuff, 0xFFFF, 6, txLen) == pdFALSE)
					;
			}

			taskENTER_CRITICAL();
			{
				if (s_currentId == 0) // Job has finished in mean time so need to start this one. Pop/start job
				{
														debug_putc(0x5e);
					PopAndStart();
				}
				else
				{
					++s_numOnQueue;
														debug_putc(0x5f);
				}
				xSemaphoreGive(queueAccess);
			}
			taskEXIT_CRITICAL();
		}
	}

	return id;
}

static void PopAndStart(void)
{
	xQueueReceive(queue, (void*)&s_address, 0);
	xQueueReceive(queue, (void*)&s_currentId, 0);
	xQueueReceive(queue, (void*)&s_txLen, 0);
	xQueueReceive(queue, (void*)&s_rxLen, 0);
	s_callbackOrTask = (void*)PopWord(queue, 0);
	if (s_address & 1) // Asynchronous
	{
		if (s_rxLen > 0)
			s_rxBuff = (uint8_t*)PopWord(queue, 0);
	}
	else
	{
		if (s_txLen > 0)
			s_syncTxBuff = (uint8_t*)PopWord(queue, 0);
		if (s_rxLen > 0)
			s_rxBuff = (uint8_t*)PopWord(queue, 0);
	}
																		debug_putc(0x60);
																		debug_putc(s_currentId);
	while (TWCR & _BV(TWSTO))
		;
																		debug_putc(0x61);
	StartTransfer();
																					debug_putc(0x62);
}

twiId_t TwiTransferFromISR(uint8_t destAddress, uint8_t *txBuff, uint8_t txLen, uint8_t *rxBuff, uint8_t rxLen, twiCallback callback)
{
	twiId_t id, currentId;
	int8_t yield = pdFALSE;
										debug_putc(0x99);
	// Get a new ID num:
	id = s_newId;
	if (s_newId >= TWI_ID_MAX)
		s_newId = TWI_ID_MIN;
	else
		++s_newId;
	currentId = s_currentId;
										debug_putc(0x21);
										debug_putc(id);
	destAddress |= 1; // Treat all ISR transfers as async

	if (currentId == 0)
	{
		s_txLen = txLen;
		s_rxLen = rxLen;
		s_rxBuff = rxBuff;
		s_currentId = id;
										debug_putc(0x22);
		s_callbackOrTask = (void*)callback;
		s_address = destAddress;
		QueueSendMultipleDefinateFromISR(queue, txBuff, NULL, &yield, txLen, 0);

		StartTransfer();
	}
	else
	{
		uint8_t len = 6 + (rxLen > 0 ? 2 : 0) + txLen, spaceFree = s_queueLen - uxQueueMessagesWaiting(queue);
										debug_putc(0x23);
		if (spaceFree < len)
			return TWI_ID_ERROR_MASK;
		uint8_t buff[6] = { destAddress, id, txLen, rxLen };
		buff[4] = (uint8_t)((uint16_t)callback & 0xFF);
		buff[5] = (uint8_t)((uint16_t)callback >> 8);
		QueueSendMultipleDefinateFromISR(queue, buff, NULL, &yield, 6, 0);
		if (rxLen > 0)
			PushWordFromISR(queue, (uint16_t)rxBuff);
		QueueSendMultipleDefinateFromISR(queue, txBuff, NULL, &yield, txLen, 0);
		++s_numOnQueue;
	}

													debug_putc(0x34);
	return id;
}


static __inline__ void StartTransfer(void)
{
																		debug_putc(0x63);
	TWCR |= _BV(TWSTA) | _BV(TWINT) | _BV(TWEA);
}



static int8_t PopAndStartFromISR(void) // CALLED FROM ISR
{
	int8_t yield;
	// As you go check success. If queue is short don't start, task will start it eventually.
	// Peek at lengths to determine how long job is. If not all there don't start
	xQueueReceiveFromISR(queue, (void*)&s_address, &yield);
	xQueueReceiveFromISR(queue, (void*)&s_currentId, &yield);
	xQueueReceiveFromISR(queue, (void*)&s_txLen, &yield);
	xQueueReceiveFromISR(queue, (void*)&s_rxLen, &yield);
	s_callbackOrTask = (void*)PopWordFromISR(queue, &yield);
	if (s_address & 1) // Asynchronous
	{
		if (s_rxLen > 0)
			s_rxBuff = (uint8_t*)PopWordFromISR(queue, &yield);
		// Leave txBuff on queue, ISR pops it as needed
	}
	else
	{
		if (s_txLen > 0)
			s_syncTxBuff = (uint8_t*)PopWordFromISR(queue, &yield);
		if (s_rxLen > 0)
			s_rxBuff = (uint8_t*)PopWordFromISR(queue, &yield);
	}
																		debug_putc(0x64);
																		debug_putc(s_currentId);
	--s_numOnQueue;

	while (TWCR & _BV(TWSTO))
		;
	StartTransfer();
	return yield;
}


static void EndTransfer(void) // CALLED FROM ISR
{
	uint8_t *rxBuff = (uint8_t*)s_rxBuff, rxLen = s_rxLen, id = s_currentId, address = s_address;
	void *callbackOrTask = (void*)s_callbackOrTask;
	int8_t yield = pdFALSE;

																		debug_putc(0x65);
	// If something else on queue initiate new transfer else we're finished
	// If another transfer is to be done, set stop bit, clear TWINT flag and then send another start.
	
	TWCR |= _BV(TWSTO); // cleared automatically
	TWCR |= _BV(TWINT);

	s_rxLen = s_txLen = s_currentId = s_address = 0;
	s_callbackOrTask = NULL;
	s_rxBuff = NULL;

	if (s_numOnQueue != 0) // Start the next
	{
																		debug_putc(0x66);
		// Pull off queue setting all params, decrement s_numOnQueue, start new transfer by first ending existing one.
		yield = PopAndStartFromISR();
	}

	// Do callback or resume task now
	if (address & 1) // Asynchronous
	{
		if (callbackOrTask != NULL)
			((twiCallback)callbackOrTask)(id, address & 0xFE, rxBuff, rxLen);
	}
	else
		yield |= xTaskResumeFromISR((xTaskHandle)callbackOrTask);
	if (yield != pdFALSE)
		taskYIELD();
}


ISR(SIG_2WIRE_SERIAL)
{
	static uint8_t i = 0;
	int8_t taskWoken = pdFALSE;
	uint8_t status = TWSR & 0xF8;
	switch (status)
	{
	case TW_START:
	case TW_REP_START:
										//debug_putc(s_address);
										debug_putc(0x11);
		if (s_txLen > 0)
			TWDR = s_address & 0xFE;
		else
			TWDR = s_address | 1;
		TWCR &= ~_BV(TWSTA);
		i = 0;
		break;
	case TW_MT_SLA_ACK:
		if (s_txLen > 0)
		{
			if (s_address & 1) // Asynchronous
			{
										debug_putc(0x19);
				uint8_t tmp;
				xQueueReceiveFromISR(queue, &tmp, &taskWoken);
				TWDR = tmp;
			}
			else
			{
				uint8_t b = s_syncTxBuff[i];
										debug_putc(0x1a);
										debug_putc(b);
				TWDR = b;
			}
			++i;
		}
		else
		{
										debug_putc(0x12);
			EndTransfer();
			return;
		}
		break;
	case TW_MT_DATA_ACK:
										//debug_putc(0x13);
		if (i >= s_txLen) // Finished transmitting
		{
			if (s_rxLen > 0)
			{
										debug_putc(0x1b);
				s_txLen = 0;
				TWCR |= _BV(TWSTA);
			}
			else
			{
										debug_putc(0x1c);
				EndTransfer();
				return;
			}
		}
		else
		{
			if (s_address & 1) // Asynchronous
			{
										debug_putc(0x1d);
				uint8_t tmp;
				xQueueReceiveFromISR(queue, &tmp, &taskWoken);
				TWDR = tmp;
			}
			else
			{
				uint8_t b = s_syncTxBuff[i];
										debug_putc(0x1e);
										debug_putc(b);
				TWDR = b;
			}
			++i;
		}
		break;	
		
	case TW_MR_DATA_ACK:
										debug_putc(0x14);
		s_rxBuff[i++] = TWDR;
		// Fall through
	case TW_MR_SLA_ACK:
										debug_putc(0x15);
		if (i + 1 >= s_rxLen) // Last byte has no ack
			TWCR &= ~_BV(TWEA);
		break;
	case TW_MR_DATA_NACK:
										debug_putc(0x16);
		s_rxBuff[i++] = TWDR;
		EndTransfer();
		return;

	case TW_MT_SLA_NACK: // Error. Need to flush WHOLE queue s_txLen.
	case TW_MT_DATA_NACK:	
	case TW_MT_ARB_LOST:	
		{
			uint8_t t = i;
			if (s_address & 1)
			{
				for (; i < s_txLen; i++)
				{
					uint8_t tmp;
					xQueueReceiveFromISR(queue, &tmp, &taskWoken);
				}
			}
			s_txLen = t;
			s_rxLen = 0;
			s_currentId |= TWI_ID_ERROR_MASK;
			EndTransfer();
		}
		return;
	default:
										debug_putc(0x1f);
										debug_putc(status);
		if (TWCR & _BV(TWSTA))
			TWCR &= ~_BV(TWSTA);
		s_currentId |= TWI_ID_ERROR_MASK;
		EndTransfer();
		return;
	}
	
	TWCR |= _BV(TWINT);
	if (taskWoken)
		taskYIELD();
}

