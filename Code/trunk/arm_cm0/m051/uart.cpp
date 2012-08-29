
#include <uart.h>

Uart Uart::Uart0(UART0);
Uart Uart::Uart1(UART1);

// UART0_IRQHandler
void EXTINT12()
{
	UART0->IER.RDA_IEN = 0;

	Uart::IntStatus intStatus;
	intStatus.u32isr = Uart::Uart0.UART_m->u32ISR;
	if (Uart::Uart0.callback_m)
		Uart::Uart0.callback_m(intStatus);

	UART0->IER.RDA_IEN = 1;
}

// UART1_IRQHandler
void EXTINT13()
{
	UART1->IER.RDA_IEN = 0;
	Uart::IntStatus intStatus;
	intStatus.u32isr = Uart::Uart1.UART_m->u32ISR;
	if (Uart::Uart1.callback_m)
		Uart::Uart1.callback_m(intStatus);
	UART1->IER.RDA_IEN = 1;
}


unsigned Uart::uartClockFreq_s;

void Uart::setBaudRate(unsigned baudRate)
{
	unsigned clk = uartClockFreq_s;
  	int tmp;
    if ((((clk / baudRate) % 16) < 2) && (clk > (baudRate * 16 * 2)))  /* Source Clock mod 16 < 2 => Using Divider X =16 (MODE#0) */ 
	{								  
		UART_m->BAUD.DIV_X_EN = 0;
	    UART_m->BAUD.DIV_X_ONE = 0;
		tmp = (clk / (baudRate * 16)) - 2;
		UART_m->BAUD.BRD = tmp; 
	}
	else							  /* Source Clock mod 16 >2 => Up 5% Error BaudRate */
	{			 
#if 0
		UART_m->BAUD.DIV_X_EN = 1;			  /* Try to Set Divider X = 1 (MODE#2)*/
	    UART_m->BAUD.DIV_X_ONE = 1;
		tmp = (clk / baudRate) - 2;

		if(tmp > 0xFFFF)			  /* If Divider > Range  */
		{
			UART_m->BAUD.DIV_X_EN = 1;		  /* Try to Set Divider X up 10 (MODE#1) */
			UART_m->BAUD.DIV_X_ONE   = 0;

			for(uint32_t div2 = 8; div2 < 16; div2++)
			{
#if 0
				//div_t d = div(clk / baudRate, div2 + 1);
				unsigned num = clk / baudRate, den = div2 + 1
					, quot = num / den, rem = num - (den * quot);
				
				if((rem) < 3)
				{
					UART_m->BAUD.DIVIDER_X = div2;
					tmp = quot - 2;
					break;
				}
#else
				if(((clk / baudRate) % (div2 + 1)) < 3)
				{
					UART_m->BAUD.DIVIDER_X = div2;
					tmp = (clk / (baudRate * (div2 + 1))) - 2;
					break;
				}
#endif
			}
		}
		UART_m->BAUD.BRD = tmp; 
#endif
	}

}


#define M051_UART_FCR_RX_DIS	_BV(8)
#define M051_UART_FCR_TFR		_BV(2)
#define M051_UART_FCR_RFR		_BV(1)
#define M051_UART_LCR_8BITS		3
#define M051_UART_LCR_NSB		_BV(2)
#define M051_UART_LCR_PBE		_BV(3)


void Uart::open()
{
	bool isUart0 = (&Uart0 == this);
	if (isUart0)
	{
		SYSCLK->u32APBCLK |= M051_APBCLK_UART0;
#if 0
		__NOP();
		SYS->IPRSTC2.UART0_RST = 1;
		SYS->IPRSTC2.UART0_RST = 0;
#endif
	}
	else // uart1
	{
		SYSCLK->u32APBCLK |= M051_APBCLK_UART1;
#if 0
		__NOP();
		SYS->IPRSTC2.UART1_RST = 1;
		SYS->IPRSTC2.UART1_RST = 0;
#endif
	}

	/* Tx FIFO Reset & Rx FIFO Reset & FIFO Mode Enable */
	UART_m->u32FCR = M051_UART_FCR_TFR | M051_UART_FCR_RFR | M051_UART_FCR_RX_DIS;

	// Default to 8-N-1
	UART_m->u32LCR = M051_UART_LCR_8BITS;

	IRQn_Type irq = isUart0 ? UART0_IRQn : UART1_IRQn;
	NVIC_SetPriority(irq, (1<<__NVIC_PRIO_BITS) - 2);
	NVIC_EnableIRQ(irq);
}

void Uart::putc(uint8_t c)
{
	bool irda = UART_m->FUNSEL.FUN_SEL == 2;
	while (UART_m->FSR.TX_FULL == 1)
	{ }
	if (irda)
	{
		UART_m->IRCR.TX_SELECT = 1;
		UART_m->DATA = c;
		while (UART_m->FSR.TE_FLAG == 0)
		{ }
		UART_m->IRCR.TX_SELECT = 0;
	}
	else
	{
		UART_m->DATA = c;
	}
}

int Uart::readc(uint8_t *c)
{
	while (UART_m->FSR.RX_EMPTY == 1)
	{ }
	bool wasCorrupt = false;
	while (UART_m->FSR.FEF) // Flush a corrupted byte
	{
		UART_m->FSR.FEF = 1; // clear flag
		volatile char b = UART_m->DATA;
		(void)b;
		wasCorrupt = true;
	}
	if (wasCorrupt)
		return 0;
	*c = UART_m->DATA & 0xFF;

	return 1;
}

