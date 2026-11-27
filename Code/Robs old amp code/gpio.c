
#include <avr/io.h>
#include <avr/interrupt.h>
#include "gpio.h"
#include "rtos_twi_m.h"
#include "hardware.h"
#include "timers.h"
#include "database.h"
#include "ampDbControls.h"

#define RegGlobalCurrent	(0x02)
#define RegConfig			(0x04)
#define RegTransitionMask	(0x06)
#define Run					_BV(0)
#define IndividualCurrent	_BV(6)
#define TransitionDetect	_BV(7)
#define ConfigVal			(Run | IndividualCurrent | TransitionDetect)

#define debug_putc(_c)
//#define debug_putc(_c)		uart_putc(_c)
#include "uart.h"

xQueueHandle buttonQueue;
volatile static uint8_t s_rxVal, s_prevButton = 0;

static void gpioTimerCallback(timer_t timer)
{
	int8_t yield = pdFALSE;
	uint8_t val = (s_prevButton & 3) | buttonHold;
	xQueueSendFromISR(buttonQueue, &val, &yield);
}

static void gpioCallback(twiId_t transferId, uint8_t address, uint8_t *rxBuff, uint8_t rxLen)
{
	int8_t yield = pdFALSE;
	uint8_t val;
	// This should only be from a button loaded transfer
	s_rxVal ^= 3;
	s_rxVal &= 3;
	val = s_rxVal;
																debug_putc(0x91);
																debug_putc(s_rxVal);
	// There is the slightest possibility that one button got released while one was pressed at exactly same  
	// time but we're going to pretend it didn't happen because I'm lazy
	if ((s_rxVal ^ s_prevButton) & 1)
	{
		if (s_rxVal & 1) // button pressed
			val |= buttonPress;
		else // button released
			val |= buttonRelease | 1;
	}
	else if ((s_rxVal ^ s_prevButton) & 2)
	{
		if (s_rxVal & 2) // button pressed
			val |= buttonPress;
		else // button released
			val |= buttonRelease | 2;
	}
	if (val & buttonPress)
		TimerSet(timerGpio, ((portTickType)dbGetVal8(dbeKeyBlinkTicks)) * 100);
	else
		TimerClear(timerGpio);

	xQueueSendFromISR(buttonQueue, &val, &yield);
	s_prevButton = s_rxVal;
	s_rxVal = 0;
	if (yield == pdTRUE)
		taskYIELD();
}


void GpioInit(uint8_t queueLength)
{
	uint8_t buff[4] = { RegConfig, Run | IndividualCurrent, 0, 0x30 };
	buttonQueue = xQueueCreate(queueLength, sizeof(buttonId));

	TimerSetCallback(timerGpio, gpioTimerCallback);
	eepromRestoreDb(dbeKeyBlinkTicks);

	TCCR1B |= _BV(ICES1);
	TIMSK1 |= _BV(ICIE1);
	EICRA |= _BV(ISC11);
	EIMSK |= _BV(INT1);

	TwiTransfer(GPIO_TWI_ADDRESS, buff, 4, NULL, 0, twiNullCallback);
	
	// Setup pins as LEDs and inputs (P31 as output for INT). Refer page 12 of MAX6956 datasheet.
	buff[0] = 0x0D;
	buff[1] = 0x3F;
	buff[2] = 0x00;
	buff[3] = 0x4F;
	TwiTransfer(GPIO_TWI_ADDRESS, buff, 4, NULL, 0, twiNullCallback);

	buff[0] = RegConfig;
	buff[1] = ConfigVal;
	TwiTransfer(GPIO_TWI_ADDRESS, buff, 2, NULL, 0, twiNullCallback);
}


void GpioSetLeds(ledId mask, ledId value)
{
	uint8_t buff[3];
	if (mask & _BV(ledTop))
	{ 
		buff[0] = 0x3A;
		buff[1] = (value & _BV(ledTop)) ? 1 : 0;
		TwiTransfer(GPIO_TWI_ADDRESS, buff, 2, NULL, 0, twiNullCallback);
	}
	if (mask & _BV(ledBottom))
	{
		buff[0] = 0x3E;
		buff[1] = (value & _BV(ledBottom)) ? 1 : 0;
		TwiTransfer(GPIO_TWI_ADDRESS, buff, 2, NULL, 0, twiNullCallback);
	}
	if (mask & _BV(backlightLeft))
	{
		buff[0] = 0x37;
		buff[1] = buff[2] = (value & _BV(backlightLeft)) ? 1 : 0;
		TwiTransfer(GPIO_TWI_ADDRESS, buff, 3, NULL, 0, twiNullCallback);
	}
	if (mask & _BV(backlightRight))
	{
		buff[0] = 0x39;
		buff[1] = (value & _BV(backlightRight)) ? 1 : 0;
		TwiTransfer(GPIO_TWI_ADDRESS, buff, 2, NULL, 0, twiNullCallback);
		buff[0] = 0x3B;
		TwiTransfer(GPIO_TWI_ADDRESS, buff, 2, NULL, 0, twiNullCallback);
	}
}


void GpioSetBrightness(uint8_t ledTop, uint8_t ledBottom, uint8_t backlightLeft, uint8_t backlightRight)
{
	ledTop &= 0xF;
	ledBottom &= 0xF;
	backlightLeft &= 0xF;
	backlightRight &= 0xF;

	uint8_t buff[] = { 0x1B, 
						backlightLeft << 4,	// P23/22
						backlightRight << 4 | backlightLeft, // P25/24
						backlightRight << 4 | ledTop,
						0,
						ledBottom };
	TwiTransfer(GPIO_TWI_ADDRESS, buff, 6, NULL, 0, twiNullCallback);
}


ISR(SIG_INPUT_CAPTURE1) // GPIO
{
	/*uart_putc(0xFB);
	if (!(dbGetVal8(dbeGlobalStatus) & ampPowerOn))
	{
		// Power down tends to pull I2C down. Enable PSU first. Bit of a hack but meh
		PSU_ON();
		//for (volatile uint32_t i = 0; i < 90000; i++)
			;
		uart_putc(0xFC);
	}*/
	{
		uint8_t tx = 0x5C;
		TwiTransferFromISR(GPIO_TWI_ADDRESS, &tx, 1, (uint8_t*)&s_rxVal, 1, NULL); // No callback, just does it
	}
	{ // Need to reset transition detection bit.
		uint8_t txBuff[] = { RegConfig, ConfigVal };
		TwiTransferFromISR(GPIO_TWI_ADDRESS, txBuff, 2, NULL, 0, gpioCallback);
	}
}


ISR(SIG_INTERRUPT1) // rotary encoder
{
	uint8_t pins = (PIND & _BV(4)) ? 1 : 0, encoder;
	int8_t yield = pdFALSE;
	static uint8_t edge_type = 0;
																debug_putc(pins);

	encoder = (((pins ^ edge_type) + 1) << 2) | buttonPress;
	if (edge_type == 0) // Trigger was on the falling edge
		EICRA |= _BV(ISC10);
	else
		EICRA &= ~_BV(ISC10);
	edge_type ^= 1;
																debug_putc(encoder);
	xQueueSendFromISR(buttonQueue, &encoder, &yield);
	if (yield == pdTRUE)
		portYIELD();
}
