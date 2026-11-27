/*
 *	FreeRTOS TWI routines.
 *
 *	To initiate a tranfer call TwiQueueTransfer. If a callback function ptr is given the transfer happens asynchronously and the 
 *	transmit data is pushed onto to the queue until the TWI is free. If a callback is not given the transfer will happen synchronisly.
 *	When a asynchronous transfer is started a queue ID is returned and is given when the callback is called to allow identification of
 *	which transfer happened.
 *	All TWI addresses must already be left shifted one!!!!!!!
 *
 */


#ifndef _H_TWI_M
#define _H_TWI_M

#include <avr/io.h>
#include <stdint.h>
#include "FreeRTOS.h"
#include "queue.h"

// TWBR value to set baud rate
#define TWBR_VAL			50
#define TWI_MAX_WAIT		0xFFFF
#define TWI_ID_MAX			0x7F
#define TWI_ID_MIN			1
#define TWI_ID_ERROR_MASK	0x80

typedef uint8_t twiId_t;
typedef void (*twiCallback)(twiId_t transferId, uint8_t address, uint8_t *rxBuff, uint8_t rxLen);

void TwiInit(uint8_t queueLen);

// If callback NULL synchronous transfer. If callback != NULL async
twiId_t TwiTransfer(uint8_t destAddress, uint8_t *txBuff, uint8_t txLen, uint8_t *rxBuff, uint8_t rxLen, twiCallback callback);

twiId_t TwiTransferFromISR(uint8_t destAddress, uint8_t *txBuff, uint8_t txLen, uint8_t *rxBuff, uint8_t rxLen, twiCallback callback);


// Used if you don't want to do anything for an async transfer:
void twiNullCallback(twiId_t transferId, uint8_t address, uint8_t *rxBuff, uint8_t rxLen);


#endif /* _H_TWI_M */
