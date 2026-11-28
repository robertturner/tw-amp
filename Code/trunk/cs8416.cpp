
#include "cs8416.h"

/* CS8416 Register bit defs */
#define AutoInc		0x80

#define Control2	0x02
enum 
{
	GPO0SEL0 = 0,
	EMPH_CNTL0 = 4,
	DETCI = 7
};

#define Control4	0x04
enum 
{
	TXSEL0 = 0,
	TXSEL1,
	TXSEL2,
	RXSEL0 = 3,
	RXD = 6,
	RUN				// Device operational
};

#define SerialAudioDataFormat	0x05
enum 
{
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
enum 
{
	_96KHz = 0,
	DGTL_SIL,
	DTS_CD = 3,
	DTS_LD,
	IEC61937,
	PCM
};

I2Cdrv::Status Cs8416::SetInput(unsigned input)
{
	if (input > 7)
		input = 7;
	uint8_t b[] = { AutoInc | Control2, // cmd
		4 << EMPH_CNTL0, // Auto emphasis
		0,
		(uint8_t)(_BV(RUN) | input << RXSEL0),
		_BV(SOLRPOL) | _BV(SODEL) | _BV(SOMS)
	};

	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_CS8416, b, sizeof(b), 0, 0);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}

I2Cdrv::Status Cs8416::ReadFormat(uint8_t &fmt)
{
	uint8_t reg = FormatDetectStatus;
	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_CS8416, &reg, 1, &fmt, 1);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}

I2Cdrv::Status Cs8416::Disable()
{
	uint8_t b[] = { AutoInc | Control4, // cmd
		0
	};

	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_CS8416, b, sizeof(b), 0, 0);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}



