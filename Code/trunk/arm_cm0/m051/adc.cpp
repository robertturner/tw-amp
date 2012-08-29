

#include "adc.h"

#define M051_APBCLK_ADC		_BV(28)

#define M051_ADC_ADST			_BV(11)
#define M051_ADC_DIFFEN			_BV(10)
#define M051_ADC_ADMD_single	(0 << 2)
#define M051_ADC_ADMD_burst		(1 << 2)
#define M051_ADC_ADMD_scan		(2 << 2)
#define M051_ADC_ADMD_cont		(3 << 2)
#define M051_ADC_ADIE			_BV(1)
#define M051_ADC_ADEN			_BV(0)

#define __IRC4M				(4000000UL)

static unsigned freq;

static void setDesiredClock(unsigned desired)
{
	if (SYSCLK->PWRCON.OSC22M_EN)
	{
		SYSCLK->CLKSEL1.ADC_S = 3;
		freq = __IRC22M;
	}
#if defined(M051_EXTXTL)
	else
	{
		SYSCLK->CLKSEL1.ADC_S = 0;
		extern uint32_t extXtlFreq;
		freq = extXtlFreq;
	}
#endif

	// We're aiming for clk of 8MHz or less. Safer to go for something like 4MHz or less:
	unsigned div;
	if (freq < desired)
		div = 0;
	else
	{
		div = ((freq / desired) - 1) + 1; // Add an extra one to slow it down further
	}
	SYSCLK->CLKDIV.ADC_N = div;
}


void Adc::initialise()
{
#if 0
		SYS->IPRSTC2.ADC_RST = 1;
		SYS->IPRSTC2.ADC_RST = 0;
#endif
		setDesiredClock(__IRC4M);

		SYSCLK->u32APBCLK |= M051_APBCLK_ADC;
			
	    ADC->u32ADCR = M051_ADC_ADEN | M051_ADC_ADMD_single;

		// Do calibration in ADCALR
		ADC->ADCALR.CALEN = 0;
		ADC->ADCALR.CALEN = 1;
		while (ADC->ADCALR.CALDONE == 0)
		{ }
}

void Adc::close()
{
	ADC->u32ADCR = 0;
	SYSCLK->u32APBCLK &= ~M051_APBCLK_ADC;			
}

int Adc::readChannel(channels_t chEnum)
{
	unsigned channel = (unsigned)chEnum, ch = 0;
	if (chEnum == ChBandgap)
	{
		setDesiredClock(300000);
		//setDesiredClock(100000);
		ch = _BV(7) |  _BV(8);
		channel = 7;
	}
	else if (channel > ChBandgap)
	{
		return -1;
	}
	else
	{
		ch = _BV(channel);
	}

	ADC->u32ADCHER = ch;
	// Clear flag but not compare flags.
	ADC->u32ADSR = (ADC->u32ADSR & ~0x7) | 0x1;

	ADC->ADCR.ADST = 1;

	while (ADC->ADCR.ADST == 1)
	{ }
	union
	{
		unsigned u32res;
		ADC_ADDR_T res;
	} result;
	result.u32res = ADC->u32ADDR[channel];

	if (!(result.res.VALID))
		return -1;

	if (chEnum == ChBandgap)
		setDesiredClock(__IRC4M);

	return (int)(result.u32res & 0xFFF);
}
