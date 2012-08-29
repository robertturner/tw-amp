
#include <stdint.h>
#include "cmsis.h"

#define WEAK __attribute__ ((weak))
#define ALIAS(f) __attribute__ ((weak, alias (#f)))

extern void Reset_Handler();
static void UnhandledIRQ_Handler();

extern unsigned int __stacks_top__;

void NMI_Handler(void) ALIAS(UnhandledIRQ_Handler);
void HardFault_Handler(void) ALIAS(UnhandledIRQ_Handler);
void SVCall_Handler(void) ALIAS(UnhandledIRQ_Handler);
void PendSV_Handler(void) ALIAS(UnhandledIRQ_Handler);
void SysTick_Handler(void) ALIAS(UnhandledIRQ_Handler);

void EXTINT0(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT1(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT2(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT3(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT4(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT5(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT6(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT7(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT8(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT9(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT10(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT11(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT12(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT13(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT14(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT15(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT16(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT17(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT18(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT19(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT20(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT21(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT22(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT23(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT24(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT25(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT26(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT27(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT28(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT29(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT30(void) ALIAS(UnhandledIRQ_Handler);
void EXTINT31(void) ALIAS(UnhandledIRQ_Handler);


// Vector table:
void (* const vectors[])(void)
		__attribute__ ((section(".vectors"))) =
{
	(void (*)())&__stacks_top__,	// Initial stack pointer
	Reset_Handler,
	NMI_Handler,
	HardFault_Handler,
	0,			
	0,
	0,
	0, 0, 0, 0, 					// (reserved)
	SVCall_Handler,
	0,
	0,								// (reserved)
	PendSV_Handler,
	SysTick_Handler,

// External ints:
	EXTINT0,
	EXTINT1,
	EXTINT2,
	EXTINT3,
	EXTINT4,
	EXTINT5,
	EXTINT6,
	EXTINT7,
	EXTINT8,
	EXTINT9,
	EXTINT10,
	EXTINT11,
	EXTINT12,
	EXTINT13
#if !defined(SHORT_VECTORS) || !SHORT_VECTORS
	,EXTINT14,
	EXTINT15,
	EXTINT16,
	EXTINT17,
	EXTINT18,
	EXTINT19,
	EXTINT20,
	EXTINT21,
	EXTINT22,
	EXTINT23,
	EXTINT24,
	EXTINT25,
	EXTINT26,
	EXTINT27,
	EXTINT28,
	EXTINT29,
	EXTINT30,
	EXTINT31
#endif
};




void Dev_Init()
{
	// Specific core init stuff like interrupts etc
}

extern void sys_fault(void);

void UnhandledIRQ_Handler()
{ 
	sys_fault();
}



