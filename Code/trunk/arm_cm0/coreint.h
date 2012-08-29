

#ifndef _H_COREINT
#define _H_COREINT

#define portCHAR		char
#define portFLOAT		float
#define portDOUBLE		double
#define portLONG		long
#define portSHORT		short
#define portSTACK_TYPE	unsigned portLONG
#define portBASE_TYPE	long



#define portSTACK_GROWTH			( -1 )
#define portBYTE_ALIGNMENT			8

#error The following is wrong:
extern unsigned int __stacks_min__, __heap_start__;
#define configTOTAL_HEAP_SIZE	(&__stacks_min__ - &__heap_start__)


#endif // _H_COREINT
