
#ifndef _H_SAA2505
#define _H_SAA2505

#include <stdint.h>
#include "hardware.h"

#define SAA2505_RESET_DELAY		(20)

typedef struct
{
	uint8_t a, b, c;
} uint24_t;

void saa2505Init(void);

void saa2505Read(uint8_t high, uint8_t load, uint8_t *buff);

uint24_t saa2505HostPreamble(void);

uint24_t saa2505PCMPreamble(void);

#endif // _H_SAA2505
