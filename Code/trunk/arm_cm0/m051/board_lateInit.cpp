
#include <cmsis.h>
#include <m051ctrl.h>

extern "C" void setForIdle();
extern "C" void sys_fault();

// Board init after all globals and constructors have been done
extern "C" void Board_LateInit()
{
#if !defined(STRIPPED_CORE)
	M051Ctrl::regUnlock();
	{
		SYSCLK->u32AHBCLK = 0; // Disable EBI and ISP clocks.
		SYSINT->u32NMISEL = 0x1F;

		M051Ctrl::setForIdle();

		M051Ctrl::setCpuClkInt22MHz();
		M051Ctrl::setSysTickSrcHclkDiv2();
		M051Ctrl::setSysTickRate(100);
		M051Ctrl::enableInt10kHzClk();
		M051Ctrl::setWatchdogClock(M051Ctrl::WdtClkInt10kHz);
		M051Ctrl::setWatchdog((M051Ctrl::WatchdogCtrls)(M051Ctrl::WatchdogEnableResetFunction | M051Ctrl::WatchdogStart), M051Ctrl::WatchdogIntervalClk2to14);
		M051Ctrl::setFlashPowerSave(true);
	}
	M051Ctrl::regLock();
#endif // !defined(STRIPPED_CORE)
}

#define portNVIC_SYSPRI2			( ( volatile unsigned long *) 0xe000ed20 )
#define portNVIC_SYSTICK_PRI		( portMIN_INTERRUPT_PRIORITY << 24UL )
#define portMIN_INTERRUPT_PRIORITY	( 255UL )

extern "C" void Board_StartScheduler()
{
	// Setup SysTick
	M051Ctrl::regUnlock();
	{
		//SysTick->LOAD = 0; // Done in LateInit
		SysTick->VAL = 0;

		// Use chosen clk src
		SysTick->CTRL = SysTick_CTRL_TICKINT_Msk | SysTick_CTRL_ENABLE_Msk;

		//NVIC_SetPriority(SysTick_IRQn, (1<<__NVIC_PRIO_BITS) - 1);
	}
	M051Ctrl::regLock();

	__enable_irq();
}

