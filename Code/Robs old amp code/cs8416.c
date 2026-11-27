
#include "cs8416.h"
#include "rtos_twi_m.h"
#include "hardware.h"

/* CS8416 Register bit defs */
#define AutoInc		0x80

#define Control4	0x04
enum {
	TXSEL0 = 0,
	TXSEL1,
	TXSEL2,
	RXD = 6,
	RUN				// Device operational
};

#define SerialAudioDataFormat	0x05
enum {
	SOLRPOL = 0,	// OLRCK clock polarity (SDOUT right/!left when OLRCK high)
	SOSPOL,			// Sample polarity (SDOUT on falling/!rising edge)
	SODEL,			// Delay of SDOUT (MSB in second period/!MSB in first)
	SOJUST,			// Right justified/!Left justified
	SORES0,			// Data resolution (00 - 24bit, 01 - 20bit, 10 - 16bit, 11 - direct copy)
	SORES1,			
	SOSF,			// OSCLK freq (usually 0 for I2Ss)
	SOMS			// Master/!Slave
};

#define FormatDetectStatus	0x0B
enum {
	_96KHz = 0,
	DGTL_SIL,
	DTS_CD = 3,
	DTS_LD,
	IEC61937,
	PCM
};


void cs8416SetInput(inputType input)
{
	if (input == INPUT_OPTICAL1)
		input = 0;
	else if (input == INPUT_OPTICAL2)
		input = _BV(RXSEL0);
	else if (input == INPUT_USB)
		input = _BV(RXSEL1);
	else if (input == INPUT_COAX)
		input = _BV(RXSEL1) | _BV(RXSEL0);

	uint8_t buff[] = { AutoInc | Control4,
		_BV(RUN) | input,
		_BV(SOLRPOL) | _BV(SODEL) | _BV(SOMS) };

	TwiTransfer(CS8416_TWI_ADDRESS, buff, 3, NULL, 0, twiNullCallback);
}

static uint8_t c;

inputData cs8416inputDataType(void)
{
	uint8_t b = FormatDetectStatus;
	TwiTransfer(CS8416_TWI_ADDRESS, &b, 1, &c, 1, NULL);
	return c;
//#error Complete this
}
