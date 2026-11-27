
#ifndef _H_TAS5518
#define _H_TAS5518

#include <stdint.h>

#define AMP_USE_16BIT_VALS	0
#if AMP_USE_16BIT_VALS == 1
typedef uint16_t ampVal_t;
#else
typedef uint8_t ampVal_t;
#endif

#define TAS5518_RESET_DELAY		(20)

#define volumeMaster			(0)

#define bassTrebleMax			(18)
#define bassTrebleMin			(-18)


enum
{
	volumeMute = 0,
	volume0dB = 0xED,
	volumeMax = 0xFF
};

void tas5518SetupParams(void);

// channel 1 to 8, 0 for master
void tas5518SetVolume(uint8_t channel, uint8_t val);

void tas5518VolToChar(uint8_t vol, char *buff);

void tas5518SetInputMixer(uint8_t channel, uint8_t inputChannel);

//void tas5518SetBass(int8_t *channels); // 3 int8_t for each channel pair
//void tas5518SetTreble(int8_t *channels); // 3 int8_t for each channel pair
void tas5518SetTone(int8_t *ch, uint8_t bass);

uint8_t tas5518CheckClip(void);

#endif // _H_TAS5518
