

#include "m051ctrl.h"
#include "uart.h"

void M051Ctrl::regUnlock()
{
	UNLOCKREG();
}
void M051Ctrl::regLock()
{
	LOCKREG();
}


void M051Ctrl::patWatchdog()
{
	UNLOCKREG();
	WDT->WTCR.WTR = 1;
	LOCKREG();
}

void M051Ctrl::setForIdle()
{
	// Set for idle:
	SCB->SCR &= ~_BV(2);
	SYSCLK->PWRCON.PWR_DOWN_EN = 0;
	SYSCLK->PWRCON.PD_WAIT_CPU = 1;
}


static void shortDelay()
{
	volatile int i;
	// Experimentally determined value for ext xtal to stabilise then tripled it
	for (i = 0; i < 1500; i++)
	{
		__NOP();
	}
}

bool M051Ctrl::enableInt10kHzClk()
{
	// Enable 10kHz clock
	if (!(SYSCLK->PWRCON.OSC10K_EN))
	{
		SYSCLK->PWRCON.OSC10K_EN = 1;
		// Wait till stable
		if (!(SYSCLK->CLKSTATUS.OSC10K_STB))
		{
			shortDelay();
			if (!(SYSCLK->CLKSTATUS.OSC10K_STB))
			{
				return false;
			}
		}
	}
	return true;
}

bool M051Ctrl::enableInt22MHzClk()
{
	if (!(SYSCLK->PWRCON.OSC22M_EN))
	{
		SYSCLK->PWRCON.OSC22M_EN = 1;
		// Wait till stable
		if (!(SYSCLK->CLKSTATUS.OSC22M_STB))
		{
			shortDelay();
			if (!(SYSCLK->CLKSTATUS.OSC22M_STB))
			{
				return false;
			}
		}
	}
	return true;
}

unsigned M051Ctrl::extXtlFreq = 0;

bool M051Ctrl::enableExt12MHzClk()
{
	if (extXtlFreq < 1)
		return false;
	if (!(SYSCLK->PWRCON.XTL12M_EN))
	{
		SYSCLK->PWRCON.XTL12M_EN = 1;
		// Wait till stable
		if (!(SYSCLK->CLKSTATUS.XTL12M_STB))
		{
			shortDelay();
			if (!(SYSCLK->CLKSTATUS.XTL12M_STB))
			{
				return false;
			}
		}
	}
	return true;
}

#define M051_HCLK_EXT12MHZ	0
#define M051_HCLK_PLL		2
#define M051_HCLK_INT10KHZ	3
// Following is actually _BV(2) and must stay so:
#define M051_HCLK_INT22MHZ	7
#define M051_HCLK_INT22MHZ_Msk	4

#define M051_SYSTICK_EXT12MHZ	0
#define M051_SYSTICK_EXT12MHZ2	2
#define M051_SYSTICK_HCLK2		3
// Following is actually _BV(2) and must stay so:
#define M051_SYSTICK_INT22MHZ2	7
#define M051_SYSTICK_INT22MHZ2_Msk	4

#define M051_APBCLK_UART0		_BV(16)
#define M051_APBCLK_UART1		_BV(17)


#define M051_WTCR_WTR			_BV(0)
#define M051_WTCR_WTRE			_BV(1)
#define M051_WTCR_WTRF			_BV(2)
#define M051_WTCR_WTIF			_BV(3)
#define M051_WTCR_WTWKE			_BV(4)
#define M051_WTCR_WTWKF			_BV(5)
#define M051_WTCR_WTIE			_BV(6)
#define M051_WTCR_WTE			_BV(7)
#define M051_WTCR_WTIS_Msk		0x30


unsigned M051Ctrl::tickRateHz_s = 100; // default 100
unsigned M051Ctrl::systemCoreClock_s = 0;

static unsigned tickFreq = 0;

void M051Ctrl::updateTickLoad()
{
	// Use tickFreq and tickRateHz to update SysTick-LOAD val
	uint32_t tF = tickFreq, tR = tickRateHz_s;
	SysTick->LOAD = (tF / tR) - 1UL;
}

unsigned M051Ctrl::getTickRateHz()
{
	unsigned tF = tickFreq;
	if (!tF)
		return 0;
	return tF / (SysTick->LOAD + 1UL);
}

bool M051Ctrl::setSysTickRate(unsigned rate)
{
	if (!tickFreq)
		return false;
	tickRateHz_s = rate;
	updateTickLoad();
	return true;
}

bool M051Ctrl::setCpuClkInt10kHz()
{
	/* Clear Clock Switch Fail Flag */
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;

	if (!enableInt10kHzClk())
		return false;
	SYSCLK->CLKSEL0.HCLK_S = M051_HCLK_INT10KHZ;

	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		return false;

	unsigned freq = __IRC10K;
	systemCoreClock_s = freq;
	if (SYSCLK->CLKSEL0.STCLK_S == M051_SYSTICK_HCLK2)
		tickFreq = freq / 2;
	updateTickLoad();
	return true;
}

bool M051Ctrl::setCpuClkInt22MHz()
{
	/* Clear Clock Switch Fail Flag */
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;

	if (!enableInt22MHzClk())
		return false;
	SYSCLK->CLKSEL0.HCLK_S = M051_HCLK_INT22MHZ;

	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		return false;

	unsigned freq = __IRC22M;
	systemCoreClock_s = freq;
	// Check if HCLK used by SysTick
	if (SYSCLK->CLKSEL0.STCLK_S == M051_SYSTICK_HCLK2)
		tickFreq = freq / 2;
	updateTickLoad();
	return true;
}

bool M051Ctrl::setSysTickSrcHclkDiv2()
{
	/* Clear Clock Switch Fail Flag */
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;

	SYSCLK->CLKSEL0.STCLK_S = M051_SYSTICK_HCLK2;
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		return false;

	tickFreq = systemCoreClock_s / 2;
	updateTickLoad();
	return true;
}

bool M051Ctrl::setSysTickSrcInt22MHzDiv2()
{
	/* Clear Clock Switch Fail Flag */
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;

	if (!enableInt22MHzClk())
		return false;
	SYSCLK->CLKSEL0.STCLK_S = M051_SYSTICK_INT22MHZ2;
	if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
		return false;

	tickFreq = __IRC22M / 2;
	updateTickLoad();
	return true;
}


void M051Ctrl::setWatchdogClock(WatchdogClks clkSrc)
{
	if (clkSrc == WdtDisable)
		SYSCLK->APBCLK.WDT_EN = 0;
	else
	{
		if (clkSrc == WdtClkInt10kHz)
			SYSCLK->CLKSEL1.WDT_S = 3;
		else //if (clkSrc == WdtClkHclk2048)
			SYSCLK->CLKSEL1.WDT_S = 2;
		SYSCLK->APBCLK.WDT_EN = 1;
	}
}

void M051Ctrl::setWatchdog(WatchdogCtrls ctrl, WatchdogIntervals interval)
{
	if (SYSCLK->APBCLK.WDT_EN == 0)
		SYSCLK->APBCLK.WDT_EN = 1;
	
	WDT_T wtcr; 
	wtcr.u32WTCR = WDT->u32WTCR;
	wtcr.WTCR.WTE = 0;
	WDT->u32WTCR = wtcr.u32WTCR;

	if (wtcr.WTCR.WTIF == 1)
		wtcr.WTCR.WTIF = 1;

	wtcr.WTCR.WTIS = (unsigned)interval;

	if (ctrl & M051Ctrl::WatchdogEnableWakeup)
	{
		// Watchdog wakeup requires that interrupt is enabled
		wtcr.WTCR.WTWKE = 1;
		NVIC_SetPriority(WDT_IRQn, (1 << __NVIC_PRIO_BITS) - 2);
		NVIC_EnableIRQ(WDT_IRQn); 
		wtcr.WTCR.WTIE = 1;
	}
	if (ctrl & M051Ctrl::WatchdogDisableWakeup)
	{
		NVIC_DisableIRQ(WDT_IRQn); 
		wtcr.WTCR.WTWKE = 0;
		wtcr.WTCR.WTIE = 0;
	}
	if (ctrl &  M051Ctrl::WatchdogEnableResetFunction)
		wtcr.WTCR.WTRE = 1;
	if (ctrl &  M051Ctrl::WatchdogDisableResetFunction)
		wtcr.WTCR.WTRE = 0;
	if (ctrl &  M051Ctrl::WatchdogStart)
		wtcr.WTCR.WTE = 1;
	if (ctrl &  M051Ctrl::WatchdogStop)
	{
		//WDT->WTCR.WTE = 0;
	}
	WDT->u32WTCR = wtcr.u32WTCR;	
}

void M051Ctrl::setUartClock(UartDevs dev, UartClks clkSrc, unsigned clkDiv)
{
	if (dev == UartDev0)
	{
		SYS->u32P3_MFP |= M051_P3_MFP_RXD0 | M051_P3_MFP_TXD0;
	}
	else // UART1
	{
		SYS->u32P1_MFP |= M051_P1_ALT_RXD1 | M051_P1_ALT_TXD1;
	}

	unsigned long freq;
#if defined(M051_EXTXTL)
	if (clkSrc == UartClkExtXtl)
	{
		if (extXtlFreq < 1)
			return false;
		freq = extXtlFreq;
		SYSCLK->CLKSEL1.UART_S = 0;
	}
	else
#endif
#if defined(M051_PLL)
	if (clkSrc == PeriphPLL)
	{
		SYSCLK->CLKSEL1.UART_S = 1;
		#error not finished!
	}
	else
#endif
	if (clkSrc == UartClkInt22MHz)
	{
		freq = __IRC22M;
		SYSCLK->CLKSEL1.UART_S = 2;
	}

	SYSCLK->CLKDIV.UART_N = clkDiv;
	Uart::uartClockFreq_s = freq / (clkDiv + 1);
	//return true;
}

void M051Ctrl::enableUart(UartDevs dev) 
{
	if (dev == UartDev0)
	{
		SYS->u32P3_MFP |= M051_P3_MFP_RXD0 | M051_P3_MFP_TXD0;
	}
	else // UART1
	{
		SYS->u32P1_MFP |= M051_P1_ALT_RXD1 | M051_P1_ALT_TXD1;
	}
	//SYSCLK->CLKSEL1.UART_S = 2; // Int 22MHz
}

void M051Ctrl::disconnectUart(UartDevs dev)
{
	if (dev == UartDev0)
	{
		//SYSCLK->u32APBCLK &= ~M051_APBCLK_UART0;
		SYS->u32P3_MFP &= ~(M051_P3_MFP_RXD0 | M051_P3_MFP_TXD0);
	}
	else
	{
		//SYSCLK->u32APBCLK &= ~M051_APBCLK_UART1;
		SYS->u32P1_MFP &= ~(M051_P1_ALT_RXD1 | M051_P1_ALT_TXD1);
	}		
}

void M051Ctrl::connectI2C()
{
	SYS->u32P3_MFP |= M051_P3_ALT_I2CSDA | M051_P3_ALT_I2CSCL;
}

void M051Ctrl::disconnectI2C()
{
	SYS->u32P3_MFP &= ~(M051_P3_ALT_I2CSDA | M051_P3_ALT_I2CSCL);
}


#if 0
extern "C" void EXTINT1() // Watchdog timeout int
{
	// Clear the WDT INT Flag?
    WDT->WTCR.WTIF = 1;
}
#endif

void M051Ctrl::enterDeepSleep()
{
	__disable_irq();
	regUnlock();

	// clear any pending SysTicks
	SCB->ICSR |= _BV(25);

	// Have interrupts disabled so routines aren't called after wakeup.
	// Might be able to get away with using WDT wakeup int but not having an ISR by clearing the flag before reenabling ints

	SCB->SCR = _BV(2);
	SYSCLK->PWRCON.PD_WAIT_CPU = 1;
	SYSCLK->PWRCON.PWR_DOWN_EN = 1;

	WDT_T wtcr; 
	wtcr.u32WTCR = WDT->u32WTCR;
	//if (wtcr.WTCR.WTE) // watchdog enabled
	{
		WDT_T wtcrPre = wtcr;
		wtcr.WTCR.WTR = 1; // pat watchdog
#if 0 // Don't need to worry about this as long as we pat watchdog right after wakeup
		if (wtcrPre.WTCR.WTRE)
		{
			// Disable reset function while asleep. Safe to do as ints are disabled
			wtcr.WTCR.WTRE = 0;
		}
#endif
		//wtcr.WTCR.WTIF = 1;
		union
		{
			uint32_t u32clk;
			SYSCLK_CLKSEL0_T clk;
		} clk, prevClk;
		WDT->u32WTCR = wtcr.u32WTCR; // In case we wake up from some other interrupt and then reset
		//if (wtcrPre.WTCR.WTWKE) // watchdog can wakeup
		{
			//wtcr.WTCR.WTWKF = 1;
#if 1
			// Datasheet recommends setting CPU clk to WDT clock (10kHz) before deepsleep
			if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
				SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;

			clk.u32clk = SYSCLK->u32CLKSEL0;
			prevClk = clk;
			prevClk.clk.HCLK_S = M051_HCLK_INT10KHZ;
			SYSCLK->u32CLKSEL0 = prevClk.u32clk;
#if defined(M051_EXTXTL)
#error need to selectively disable clks
#endif
			SYSCLK->PWRCON.OSC22M_EN = 0;
#endif
		}

		//regLock();
		//PORT3->DOUT &= ~_BV(5); 
		__WFI();
		//regUnlock();

		//if (wtcrPre.WTCR.WTWKE) // watchdog could've been the waker
		{
#if 1
			// Put cpu clk back
			/*if (SYSCLK->CLKSTATUS.CLK_SW_FAIL)
				SYSCLK->CLKSTATUS.CLK_SW_FAIL = 1;*/

			unsigned hclk_src = clk.clk.HCLK_S;
#if defined(M051_EXTXTL)

			if (hclk_src == M051_HCLK_EXT12MHZ)
			{
				while (!(SYSCLK->CLKSTATUS.XTL12M_STB))
				{ }
			}
			else 
#endif
#if defined(M051_PLL)
				if (hclk_src == M051_HCLK_PLL)
			{
				while (!(SYSCLK->CLKSTATUS.PLL_STB))
				{ }
			}
			else 
				if (hclk_src & M051_HCLK_INT22MHZ_Msk)
#endif
			{
				SYSCLK->PWRCON.OSC22M_EN = 1;
				while (!(SYSCLK->CLKSTATUS.OSC22M_STB))
				{ }
			}

			SYSCLK->u32CLKSEL0 = clk.u32clk;
#endif
		}
		wtcr.u32WTCR = WDT->u32WTCR;
		wtcr.WTCR.WTR = 1;
		if (wtcr.WTCR.WTE) // watchdog enabled
		{
			if (wtcr.WTCR.WTWKF) // watchdog caused the wakeup
			{
				wtcr.WTCR.WTWKF = 1;
			}
			if (wtcr.WTCR.WTIF) // watchdog int flag set
			{
				wtcr.WTCR.WTIF = 1;
			}
			WDT->u32WTCR = wtcr.u32WTCR;
			// Clear any pending watchdog interrupts.
			//if (NVIC->ICPR[0] & _BV(1)) 
			{
				NVIC->ICPR[0] = _BV(1);
			}
		}
	}
#if 0
	else
	{
		//SYSCLK->PWRCON.OSC22M_EN = 0;
		__WFI();
	}
#endif

	setForIdle();

	regLock();
	//PORT3->DOUT |= _BV(5); 
	__enable_irq();
}
