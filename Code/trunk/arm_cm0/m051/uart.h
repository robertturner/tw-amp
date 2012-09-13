
#ifndef _H_M051_UART
#define _H_M051_UART

#include <cmsis.h>
#include <force_inline.h>
#include <stdint.h>

#ifndef _BV
#define _BV(bit) (1 << (bit))
#endif

#define M051_APBCLK_UART0		_BV(16)
#define M051_APBCLK_UART1		_BV(17)

// UART0_IRQHandler
extern "C" void EXTINT12();
// UART1_IRQHandler
extern "C" void EXTINT13();

class Uart
{
	friend void EXTINT12();
	friend void EXTINT13();
	friend class M051Ctrl;
public:
	
	static Uart Uart0;
	static Uart Uart1;

	void open();

	void setBaudRate(unsigned baudRate);

	inline void setBaudInline(unsigned baudRate, unsigned clockFreq)
	{
		unsigned tmp = (clockFreq / (baudRate * 16)) - 2;
		union
		{
			UART_BAUD_T baud;
			unsigned long u32baud;
		} baudReg;
		baudReg.u32baud = 0;
		baudReg.baud.BRD = tmp;
		UART_m->u32BAUD = baudReg.u32baud;
#if 0
		UART_m->BAUD.DIV_X_EN = 0;
	    UART_m->BAUD.DIV_X_ONE = 0;
		UART_m->BAUD.BRD = tmp; 
#endif
	}

	void putc(uint8_t c);
	inline void write(uint8_t *data, int num) FORCE_INLINE
	{
		for (; num; num--)
		{
			putc(*data++);
		}
	}
	int readc(uint8_t *c);
	
	inline unsigned bytesWaiting() FORCE_INLINE { return UART_m->FSR.RX_POINTER; }

	inline bool rxEmpty() FORCE_INLINE { return UART_m->FSR.RX_EMPTY; }

	inline bool txEmpty() FORCE_INLINE { return UART_m->FSR.TE_FLAG; }

	union IntStatus
	{
		unsigned u32isr;
		UART_ISR_T isr;
	};
	typedef void (*intCallback_t)(IntStatus status);

	inline void setCallback(intCallback_t callback) FORCE_INLINE 
	{ 
		callback_m = callback; 
		if (callback)
			UART_m->IER.RDA_IEN = 1;
		else
			UART_m->IER.RDA_IEN = 0;
	}

	enum Modes
	{
		ModeNormal = 0,
		ModeIrda = 2,
		ModeRS485 = 3
	};
	inline void setMode(Modes mode) FORCE_INLINE { UART_m->u32FUNSEL = (unsigned)mode; }

	inline void setIrdaInv(bool txInv, bool rxInv) FORCE_INLINE 
	{
		union
		{
			UART_IRCR_T ircr;
			uint32_t u32ircr;
		} ircr;
		ircr.u32ircr = UART_m->u32IRCR;
		ircr.ircr.INV_TX = txInv ? 1 : 0;
		ircr.ircr.INV_RX = rxInv ? 1 : 0;
		UART_m->u32IRCR = ircr.u32ircr;
	}

protected:

	inline Uart(UART_T *uart) FORCE_INLINE
		: UART_m(uart), callback_m(0)
	{ }


	UART_T *UART_m;
	intCallback_t callback_m;
	static unsigned uartClockFreq_s;
};



#endif // _H_M051_UART
