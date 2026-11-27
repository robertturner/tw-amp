
#ifndef _H_CRITICAL
#define _H_CRITICAL

#include <stdint.h>

// Nestable interrupt-disable section for Cortex-M0 (saves and restores PRIMASK).
static inline uint32_t irqSave()
{
	uint32_t primask;
	__asm__ volatile ("mrs %0, primask\n\tcpsid i" : "=r" (primask) : : "memory");
	return primask;
}

static inline void irqRestore(uint32_t primask)
{
	__asm__ volatile ("msr primask, %0" : : "r" (primask) : "memory");
}

#endif // _H_CRITICAL
