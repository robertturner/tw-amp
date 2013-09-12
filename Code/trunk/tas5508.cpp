
#include "tas5508.h"

I2Cdrv::Status Tas5508::Init()
{
	{
		// Change bass/treble from bypass to inline
		uint8_t b[] = { REG_BASS_TREBLE_BYPASSES, // cmd
			0, 0, 0, 0, 0, 0x80, 0, 0 };

		for (int i = 6; i; --i)
		{
			I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_TAS5508, b, sizeof(b), 0, 0);
			for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
			{ }
			if (r)
				return r;
			++(b[0]);
		}
	}
	{
		// Set channels 3 to 8 to mute
		uint8_t b[] = { REG_VOL_3, // cmd
		0, 
		0,
		0x3,
		0xFF };

		for (int i = 6; i; --i)
		{
			I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_TAS5508, b, sizeof(b), 0, 0);
			for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
			{ }
			if (r)
				return r;
			++(b[0]);
		}
	}
	return I2Cdrv::NotRunning;
}

I2Cdrv::Status Tas5508::SetVol(unsigned vol)
{
	uint16_t val2 = (uint16_t)vol;

	uint8_t b[] = { REG_VOL_MASTER, // cmd
		0, 
		0,
		(uint8_t)(val2 >> 8),
		(uint8_t)(val2 & 0xFF) };

	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_TAS5508, b, sizeof(b), 0, 0);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}

I2Cdrv::Status Tas5508::SetTone(unsigned val, bool bass)
{
	val += 0x12;
	val = 0x24 - val;
	uint8_t b[] = { bass ? REG_BASS_INDEX : REG_TREBLE_INDEX,
	(uint8_t)0x12,
	(uint8_t)0x12,
	(uint8_t)0x12,
	(uint8_t)val };
	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_TAS5508, b, sizeof(b), 0, 0);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}

I2Cdrv::Status Tas5508::SetAutomute(Tas5508::AutomuteVals vals)
{
	uint8_t b[] = { REG_AUTOMUTE_CONTROL, // cmd
		(uint8_t)vals };
	I2Cdrv::Status r = I2Cdrv::Transfer(I2C_ADDR_TAS5508, b, sizeof(b), 0, 0);
	for (; r == I2Cdrv::Busy; r = I2Cdrv::GetStatus())
	{ }
	return r;
}
