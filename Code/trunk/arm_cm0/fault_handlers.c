
#include <stdint.h>
#include <cmsis.h>

void sys_fault(void)
{
	__disable_irq();
	while (1)
	{ }
}


typedef struct
{
	uint32_t r0, r1, r2, r3, r12, lr, pc, xPSR;
} exception_frame_t;


#if !defined(STRIPPED_CORE)

	void HardFault_Handler2(exception_frame_t *frame) __attribute__ ((noinline));

	void HardFault_Handler(void) __attribute__ ((naked));
	void HardFault_Handler(void)
	{
		__asm volatile
		(
	#if defined(CORTEX_M3)
			"tst lr, #4						\n"
			"ite eq							\n"
			"mrseq r0, msp					\n"
			"mrsne r0, psp					\n"
	#elif defined(CORTEX_M0)
	#if defined(freertos)
		// Check which stack is in use
			"MOVS   R0, #4  \n"
			"MOV    R1, LR  \n"
			"TST    R0, R1  \n"
			"BEQ    _HF_MSP \n"
			"MRS    R0, PSP \n"
			"B      _HF_PSP \n"
		"_HF_MSP:  \n"
			"MRS    R0, MSP \n"
		"_HF_PSP:  \n"
	#elif defined(simpleOS) || defined(NO_OS)
			"mov r0, sp						\n"
	#else
		#error Unknown OS!
	#endif
	#else
	#error UNKNOWN CORE!
	#endif
			"b HardFault_Handler2			\n"
			 ::: "r0"
		);
	}

	#define SEMIHOST_BKPT	0xBEAB


	void HardFault_Handler2(exception_frame_t *frame)
	{
		unsigned pc = frame->pc;
	#if SEMIHOSTED != 0 || 1
		uint16_t prevInst = ((uint16_t *)pc)[0] & 0xFFFF;
		if (prevInst == SEMIHOST_BKPT)
		{
			pc += 4;
			frame->pc = pc;
			return;
		}
	#endif // SEMIHOSTED

	#if 0
		// Configurable Fault Status Register
		// Consists of MMSR, BFSR and UFSR
		unsigned long _CFSR = (*((volatile unsigned long *)(0xE000ED28))) ;   

		// Hard Fault Status Register
		unsigned long _HFSR = (*((volatile unsigned long *)(0xE000ED2C))) ;

		// Debug Fault Status Register
		unsigned long _DFSR = (*((volatile unsigned long *)(0xE000ED30))) ;

		// Auxiliary Fault Status Register
		unsigned long _AFSR = (*((volatile unsigned long *)(0xE000ED3C))) ;

		// Read the Fault Address Registers. These may not contain valid values.
		// Check BFARVALID/MMARVALID to see if they are valid values
		// MemManage Fault Address Register
		unsigned long _MMAR = (*((volatile unsigned long *)(0xE000ED34))) ;
		// Bus Fault Address Register
		unsigned long _BFAR = (*((volatile unsigned long *)(0xE000ED38))) ;
	#endif

		while (1)
		{
			__NOP();
		}
	}

#else // defined(STRIPPED_CORE)
#if defined(FAULT_RUNS_BOOTLOADER)
// This unit boots from APROM (CONFIG0), so a crashing app would otherwise need SWD/ICP to
// recover. Instead, restart into the LDROM serial bootloader, which then stays resident
// until told RUN [00]. Defined in the application (main.cpp).
extern void Fault_RunBootloader(void);
void HardFault_Handler(void) { Fault_RunBootloader(); while (1); }
#else
void HardFault_Handler(void) { while (1); }
#endif
#endif // !defined(STRIPPED_CORE)



