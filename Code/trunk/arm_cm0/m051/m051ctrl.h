
#ifndef _H_M051_CTRL
#define _H_M051_CTRL

#include <cmsis.h>
#include <force_inline.h>

#ifndef _BV
#define _BV(bit) (1 << (bit))
#endif

#define M051_P1_MFP_RXD1		_BV(2)
#define M051_P1_ALT_RXD1		_BV(2+8)
#define M051_P1_MFP_TXD1		_BV(3)
#define M051_P1_ALT_TXD1		_BV(3+8)
#define M051_P3_MFP_RXD0		_BV(0)
#define M051_P3_ALT_RXD0		_BV(0+8)
#define M051_P3_MFP_TXD0		_BV(1)
#define M051_P3_ALT_TXD0		_BV(1+8)

#define M051_P3_MFP_I2CSDA		_BV(4)
#define M051_P3_ALT_I2CSDA		_BV(4+8)
#define M051_P3_MFP_I2CSCL		_BV(5)
#define M051_P3_ALT_I2CSCL		_BV(5+8)


class M051Ctrl
{
public:
	static void regUnlock();
	static void regLock();

	static void patWatchdog();
	static inline void enterSleep() FORCE_INLINE { __WFI(); }
	static void setForIdle();

	/* Clock Functions */
	static unsigned extXtlFreq;

	static bool enableInt10kHzClk();
	static bool enableInt22MHzClk();
	static bool enableExt12MHzClk();

	static bool setCpuClkInt10kHz();
	static bool setCpuClkInt22MHz();
	static bool setCpuClkExtXtl();

	static bool setSysTickSrcExtXtl();
	static bool setSysTickSrcExtXtlDiv2();
	static bool setSysTickSrcHclkDiv2();
	static bool setSysTickSrcInt22MHzDiv2();

	static inline unsigned getSystemCoreClockHz() FORCE_INLINE { return systemCoreClock_s; }
	static unsigned getTickRateHz();

	static bool setSysTickRate(unsigned rate);

	/* Peripheral Functions */
	enum WatchdogClks
	{
		WdtClkInt10kHz,
		WdtClkHclk2048,
		WdtDisable
	};
	static void setWatchdogClock(WatchdogClks clk);
	
	enum WatchdogCtrls
	{
		WatchdogStart = 1,
		WatchdogStop = 2,
		WatchdogEnableWakeup = 4,
		WatchdogDisableWakeup = 8,
		WatchdogEnableResetFunction = 0x10,
		WatchdogDisableResetFunction = 0x20,
	};

	enum WatchdogIntervals
	{
		WatchdogIntervalClk2to4 = 0,
		WatchdogIntervalClk2to6 = 1,
		WatchdogIntervalClk2to8 = 2,
		WatchdogIntervalClk2to10 = 3,
		WatchdogIntervalClk2to12 = 4,
		WatchdogIntervalClk2to14 = 5,
		WatchdogIntervalClk2to16 = 6,
		WatchdogIntervalClk2to18 = 7,
	};
	static void setWatchdog(WatchdogCtrls ctrl, WatchdogIntervals interval);

	enum UartDevs
	{
		UartDev0,
		UartDev1
	};

	enum UartClks
	{
#if defined(M051_EXTXTL)
		UartClkExtXtl,
#endif
#if defined(M051_PLL)
		UartClkPll,
#endif
		UartClkInt22MHz
	};
	static void setUartClock(UartDevs dev, UartClks clk, unsigned clkDiv);
	static void enableUart(UartDevs dev);

	static void disconnectUart(UartDevs dev);

	static void connectI2C();
	static void disconnectI2C();

	static inline void setFlashPowerSave(bool enabled) FORCE_INLINE { FMC->FATCON.FPSEN = enabled ? 1 : 0; }

	static void enterDeepSleep();

	static inline bool didWatchdogReset() FORCE_INLINE { return !!(SYS->RSTSRC.RSTS_WDT); }

protected:

	static void updateTickLoad();
	static unsigned systemCoreClock_s, tickRateHz_s;
};



#endif // _H_M051_CTRL
