#include "cmsis.h"
#include <stdlib.h>

extern "C"
{

#define ALIAS(f) __attribute__ ((weak, alias (#f)))
#define WEAK __attribute__ ((weak))

void Boot_Init() __attribute__ ((naked));
void Board_EarlyInit();
void Board_LateInit();
void Board_StartScheduler();
int main();



//extern void __libc_init_array(void) __attribute__ ((weak));
//extern void __libc_fini_array() __attribute__ ((weak));
//extern int __main() __attribute__ ((weak));
//extern int main(int, char **);
extern void exit(int) __attribute__ ((noreturn, weak));

extern void UserInit();

// Taken from newlib:
extern void (*__preinit_array_start []) (void) __attribute__((weak));
extern void (*__preinit_array_end []) (void) __attribute__((weak));
extern void (*__init_array_start []) (void);
extern void (*__init_array_end []) (void);

extern void _init (void);

static void __libc_init_array (void)
{
	size_t count;
	size_t i;

	count = __preinit_array_end - __preinit_array_start;
	for (i = 0; i < count; i++)
		__preinit_array_start[i] ();

	_init ();

	count = __init_array_end - __init_array_start;
	for (i = 0; i < count; i++)
		__init_array_start[i] ();
}

} // extern "C"

void Boot_Init()
{
	// Stuff to init before globals etc (eg basic clocks, power etc)
	//Board_EarlyInit();

	__libc_init_array();

	// Stuff to init before user gets a chance to init
	Board_LateInit();

	//UserInit();

	Board_StartScheduler();

	// Stuff to start scheduler eg ticks
	main();

#if 0
	if (__libc_fini_array)
		__libc_fini_array();

	if (exit)
		exit(0);

	while(1)
		;
#endif
}



