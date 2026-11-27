
#include "tas5518.h"
#include "rtos_twi_m.h"
#include "hardware.h"
#include <stdlib.h>
#include <string.h>

enum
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


/*static void send28bit(uint8_t regAddress, ampVal_t val)
{
	uint8_t buff[] = { regAddress,
		0x00,
#if AMP_USE_16BIT_VALS == 1
		(uint8_t)((val & 0x000F) << 4),
		(uint8_t)((val & 0x0FF0) >> 4),
		(uint8_t)((val & 0xF000) >> 12) 
#else
		0x00,
		(val & 0x0F) << 4,
		(val & 0xF0) >> 4
#endif
	};

	TwiTransfer(TAS5518_TWI_ADDRESS, buff, 5, NULL, 0, twiNullCallback);
}
*/

void tas5518SetupParams(void)
{
	uint8_t b[] = { 0, 0, 0, 0, 0, 0, 0x80, 0, 0 }, i;

	// Set bass+trebble inline
	for (i = 0; i < 6; ++i)
	{
		b[0] = REG_BASS_TREBLE_BYPASSES + i;
		TwiTransfer(TAS5518_TWI_ADDRESS, b, 9, NULL, 0, twiNullCallback);		
	}
}


void tas5518SetVolume(uint8_t channel, uint8_t val)
{
	uint8_t buff[5];
	uint16_t val2;
	if (channel == 0)
		channel = 9;
	buff[0] = channel + (REG_VOL_1 - 1);

	if (val)
		val2 = 0x200 - ((uint16_t)val * 2);
	else
		val2 = 0x3FF; // mute
	buff[1] = buff[2] = 0x00;
	buff[3] = (uint8_t)(val2 >> 8);
	buff[4] = (uint8_t)(val2 & 0xFF);
	TwiTransfer(TAS5518_TWI_ADDRESS, buff, 5, NULL, 0, twiNullCallback);
}


void tas5518VolToChar(uint8_t vol, char *buff)
{
	int8_t v = (int8_t)((int8_t)(vol / 2) - 110);
	uint8_t isOdd = vol % 2;
	if (v < 0 && isOdd)
		v++;
	itoa(v , buff, 10);
	if (isOdd) // odd number, is a .5 dB
	{
		uint8_t i = strlen(buff);
		buff[i++] = '.';
		buff[i++] = '5';
		buff[i] = '\0';
	}
}

void tas5518SetInputMixer(uint8_t channel, uint8_t inputChannel)
{
	uint8_t i;
	uint8_t buff[33];
	inputChannel = inputChannel * 4 + 1;
	buff[0] = REG_INPUT_MIXER_1 + channel;
	for (i = 0; i < 32; i++)
		buff[i + 1] = (i == inputChannel) ? 0x80 : 0;
	TwiTransfer(TAS5518_TWI_ADDRESS, buff, 33, NULL, 0, NULL); // do null callback incase someone comes and uses the buffer
}

void tas5518SetTone(int8_t *ch, uint8_t bass)
{
	uint8_t buff[5] = { (bass) ? REG_BASS_INDEX : REG_TREBLE_INDEX,
		(uint8_t)(0x12),
		(uint8_t)(18 - ch[2]),
		(uint8_t)(18 - ch[1]),
		(uint8_t)(18 - ch[0]) };
	TwiTransfer(TAS5518_TWI_ADDRESS, buff, 5, NULL, 0, twiNullCallback);
}

uint8_t tas5518CheckClip(void)
{
	uint8_t i[] = { REG_GENERAL_STATUS, 0 }, clip;
	TwiTransfer(TAS5518_TWI_ADDRESS, i, 1, &clip, 1, NULL);
	clip =  (clip & _BV(7)) ? 1 : 0;
	if (clip) // if clipped need to write to status to clear flag
		TwiTransfer(TAS5518_TWI_ADDRESS, i, 2, NULL, 0, twiNullCallback);
	return clip;
}

//void 

