
#ifndef _H_GPIO
#define _H_GPIO

#include <stdint.h>
#include <stdlib.h>
#include "task.h"
#include "queue.h"

enum
{
	buttonTop = 1,
	buttonBottom = 2,
	rotateAnti = 4,
	rotateClockwise = 8,
	buttonPress = 0x10,
	buttonRelease = 0x20,
	buttonHold = 0x40
};
typedef uint8_t buttonId; // bitwise combination of buttons.
enum
{
	ledTop = 0,
	ledBottom,
	backlightLeft,
	backlightRight
};
typedef uint8_t ledId; // bitwise combination of LEDs.

#define ledMaxBrightness	0x0F

extern xQueueHandle buttonQueue;

void GpioInit(uint8_t queueLength);

void GpioSetLeds(ledId mask, ledId value);

void GpioSetBrightness(uint8_t ledTop, uint8_t ledBottom, uint8_t backlightLeft, uint8_t backlightRight);

#endif /* _H_GPIO */
