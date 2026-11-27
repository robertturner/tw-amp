

#ifndef _H_CS8416
#define _H_CS8416

#include <stdint.h>
#include <avr/io.h>

#define CS8416_RESET_DELAY	(10)

enum
{
	RXSEL0 = 3,
	RXSEL1,
	RXSEL2
};

enum
{
	INPUT_OPTICAL1 = 0,
	INPUT_OPTICAL2,
	INPUT_USB,
	INPUT_COAX
};
typedef uint8_t inputType;

enum
{
	inputType96KHz = 0,
	inputTypeDgtlSilence,
	inputTypeDtsCD = 3,
	inputTypeDtsLD,
	inputTypeIEC61937,
	inputTypePCM
};
typedef uint8_t inputData;

void cs8416SetInput(inputType input);

inputData cs8416inputDataType(void);

#endif /* _H_CS8416 */
