
#ifndef _H_TAS5508
#define _H_TAS5508

#include <stdint.h>
#include <i2c.h>
#include <hardware.h>

class Tas5508
{
public:
	enum Regs
	{
		REG_CLOCK_CONTROL = 0x00, // 1
		REG_GENERAL_STATUS,
		REG_ERROR_STATUS,
		REG_SYS_CONTROL1,
		REG_SYS_CONTROL2,
		REG_CHANNEL_CONFIGS,
		REG_HEADPHONE_CONFIG = 0x0D,
		REG_SERIAL_DATA,
		REG_SOFTMUTE,
		REG_AUTOMUTE_CONTROL = 0x14,
		REG_AUTOMUTE_THRESHOLD,
		REG_MOD_LIMIT,
		REG_INTERCHANNEL_DELAY = 0x1B,
		REG_INTERCHANNEL_OFFSET = 0x23,
		REG_BANK_SWITCHING_CMD = 0x40, // 4

		REG_INPUT_MIXER_1 = 0x41,		// 32 bytes
		REG_INPUT_MIXER_2,
		REG_INPUT_MIXER_3,
		REG_INPUT_MIXER_4,
		REG_INPUT_MIXER_5,
		REG_INPUT_MIXER_6,

		REG_BASS_TREBLE_BYPASSES = 0x89, // 8 each
		REG_LOUDNESS_LOG2_LG = 0x91, // 4
		REG_LOUDNESS_LOG2_LO, // 8
		REG_LOUDNESS_G, // 4
		REG_LOUDNESS_O, // 8
	
		REG_VOL_1 = 0xD1, // 4
		REG_VOL_2,
		REG_VOL_3,
		REG_VOL_4,
		REG_VOL_5,
		REG_VOL_6,
		REG_VOL_7,
		REG_VOL_8,
		REG_VOL_MASTER,

		REG_BASS_SET = 0xDA,
		REG_BASS_INDEX,
		REG_TREBLE_SET,
		REG_TREBLE_INDEX,
	
		REG_AM_MODE,
		REG_PSVC_CONTROL,
		REG_GENERAL_CONTROL,

		REG_MULTIPLE_BYTE_WRITE_APPEND = 0xFE
	};

	enum AutomuteVals
	{
		AutomuteDelay1ms = 0,
		AutomuteDelay2ms,
		AutomuteDelay3ms,
		AutomuteDelay4ms,
		AutomuteDelay5ms,
		AutomuteDelay10ms,
		AutomuteDelay20ms,
		AutomuteDelay30ms,
		AutomuteDelay40ms,
		AutomuteDelay50ms,
		AutomuteDelay60ms,
		AutomuteDelay70ms,
		AutomuteDelay80ms,
		AutomuteDelay90ms,
		AutomuteDelay100ms,
		AutomuteDelay110ms,

		AutomuteThreshBit1 = 0,
		AutomuteThreshBit2 = 0x20,
		AutomuteThreshBit3 = 0x30,
		AutomuteThreshBit4 = 0x40,
		AutomuteThreshBit5 = 0x50,
		AutomuteThreshBit6 = 0x60,
		AutomuteThreshBit7 = 0x70,
		AutomuteThreshBit8 = 0x80,
		AutomuteThreshBit9 = 0x90,
		AutomuteThreshBit10 = 0xA0,
		AutomuteThreshBit11 = 0xB0,
		AutomuteThreshBit12 = 0xC0,
		AutomuteThreshBit13 = 0xD0,
		AutomuteThreshBit14 = 0xE0,
		AutomuteThreshBit15 = 0xF0,
	};

	static I2Cdrv::Status Init();
	static I2Cdrv::Status SetVol(unsigned vol);
	static I2Cdrv::Status SetTone(unsigned val, bool bass);
	static I2Cdrv::Status SetAutomute(AutomuteVals vals);
};

#endif // _H_TAS5508

