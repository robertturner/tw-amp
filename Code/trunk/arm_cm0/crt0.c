#include <stdint.h>
#include <string.h>

#include "cmsis.h"
#include "os_init.h"



extern void Dev_Init();

// Symbols defined by the linker:
extern unsigned int __data_init_start__, 
					__data_start__, __data_end__,
					__bss_start__, __bss_end__,
					__heap_start__, __heap_size__;



__attribute__ ((naked)) void Reset_Handler(void)
{
	// Copy the data segment initializers from flash to RAM
	{
		register unsigned int *src  = &__data_init_start__;
		register unsigned int *dest = &__data_start__;
		while (dest < &__data_end__)
			*(dest++) = *(src++);
	}

	// Zero fill the bss segment
	{
		register unsigned int *dest = &__bss_start__;
		while (dest < &__bss_end__)
			*(dest++) = 0;
	}

#if defined(DEBUG)
	// Fill heap with some known values to make debugging easier
	{
		register unsigned int *dest = &__heap_start__;
		register unsigned long size = (unsigned long)&__heap_size__;
		register unsigned int *end = dest + size;
		while (dest < end)
			*(dest++) = 0xa1a2a3a4;
	}
#endif

	Dev_Init();

	// Boot the system: hardware initialisation etc., eventually runs kernel
	Boot_Init();
}

