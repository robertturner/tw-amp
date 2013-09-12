

#include <force_inline.h>
#include <cmsis.h>
#include <m051ctrl.h>
#include <uart.h>

#define M051_PWRCON_OSC22M_EN	_BV(2)
#define M051_PWRCON_OSC10K_EN	_BV(3)
#define M051_PWRCON_PD_WU_DLY	_BV(4)
#define M051_PWRCON_PD_WAIT_CPU	_BV(8)

#define M051_HCLK_INT22MHZ	7
#define M051_SYSTICK_HCLK2		3

static inline void simple_m051_init()
{
	M051Ctrl::regUnlock();
	{
#ifdef BOOTLOADER
		SYSCLK->u32AHBCLK = 4; // Disable EBI clock leaving only ISP.
#else
		SYSCLK->u32AHBCLK = 0; // Disable EBI and ISP clocks.
#endif
		SYSINT->u32NMISEL = 0x1F;

		//M051Ctrl::setForIdle();
		SCB->SCR &= ~_BV(2);
#if 0
		SYSCLK->PWRCON.PWR_DOWN_EN = 0;
		SYSCLK->PWRCON.PD_WAIT_CPU = 1;

		SYSCLK->PWRCON.OSC10K_EN = 1;
		SYSCLK->PWRCON.OSC22M_EN = 1;
#else

#ifdef BOOTLOADER
		SYSCLK->u32PWRCON = M051_PWRCON_OSC22M_EN | M051_PWRCON_OSC10K_EN | M051_PWRCON_PD_WU_DLY | M051_PWRCON_PD_WAIT_CPU;
#else
		SYSCLK->u32PWRCON = M051_PWRCON_OSC22M_EN | M051_PWRCON_OSC10K_EN | M051_PWRCON_PD_WU_DLY | M051_PWRCON_PD_WAIT_CPU;
#endif

#endif
		if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
			SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;
		while (!(SYSCLK->CLKSTATUS.OSC22M_STB))
		{ }
		SYSCLK->CLKSEL0.HCLK_S = M051_HCLK_INT22MHZ;

		// SysTick:
		SYSCLK->CLKSEL0.STCLK_S = M051_SYSTICK_HCLK2;
		{
			uint32_t tF = __IRC22M / 2, tR = 1000; // default 1000Hz
			SysTick->LOAD = (tF / tR) - 1UL;
			SysTick->VAL = 1;
		}

#ifndef BOOTLOADER
		// WDT 10kHz:
		SYSCLK->CLKSEL1.WDT_S = 3;
		SYSCLK->APBCLK.WDT_EN = 1;
		{
			NVIC_SetPriority(WDT_IRQn, (1 << __NVIC_PRIO_BITS) - 2);
			NVIC_EnableIRQ(WDT_IRQn); 
			WDT_T wtcr; 
			wtcr.u32WTCR = WDT->u32WTCR;
			wtcr.WTCR.WTIS = (unsigned)M051Ctrl::WatchdogIntervalClk2to18;
			// Enable wakeup:
			wtcr.WTCR.WTWKE = 1;
			wtcr.WTCR.WTIE = 1;
			// Enable reset:
			wtcr.WTCR.WTRE = 1;
			// Start:
			wtcr.WTCR.WTE = 1;
			WDT->u32WTCR = wtcr.u32WTCR;	
		}
#endif

		// Set flash power save and low freq optimisation
		//FMC->u32FATCON = _BV(0) | _BV(4);

		// Enable ISP fnc
		//SYSCLK->AHBCLK.ISP_EN = 1;
	}
	M051Ctrl::regLock();
}


