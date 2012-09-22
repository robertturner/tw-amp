

#ifndef _H_M051_GPIO
#define _H_M051_GPIO

#include <cmsis.h>
#include <force_inline.h>

#ifndef _BV
#define _BV(bit) (1 << (bit))
#endif

#define PORT_OFFSET   0x40

extern "C" void EXTINT4();
extern "C" void EXTINT5();

class Gpio
{
	friend void EXTINT4();
	friend void EXTINT5();
public:
	enum GpioDir
	{
		DirOutputFull,
		DirOutputOpenDrain,
		DirOutputQuasiIO,
		DirInputPullUp,
		DirInputPullDown,
		DirInputTristate
	};

	enum GpioIntCtrl
	{
		InterruptDisable,
		InterruptOnRising,
		InterruptOnFalling,
		InterruptOnRisingOrFalling,
		InterruptOnHigh,
		InterruptOnLow,
		InterruptOnHighOrLow
	};

	inline Gpio(unsigned port, unsigned bit) FORCE_INLINE
		: PORT_m((PORT_T*)((uint32_t)PORT0 + (port*PORT_OFFSET))), bit_m(bit & 0xFF)
	{ }

	// copy constructor
	inline Gpio(const Gpio& other) FORCE_INLINE
		: PORT_m(other.PORT_m), bit_m(other.bit_m)
	{ }

	// copy operator
	inline Gpio& operator=(const Gpio& rhs) FORCE_INLINE
	{
		PORT_m = rhs.PORT_m;
		bit_m = rhs.bit_m;
		return *this;
	}

	void configDir(GpioDir dir);

	inline void write(int val) FORCE_INLINE 
	{ 
		if (val) 
			PORT_m->DOUT |= bit_m; 
		else
			PORT_m->DOUT &= ~bit_m; 
	}

	inline int read() FORCE_INLINE
	{
		return PORT_m->PIN & bit_m;
	}

	inline Gpio& operator= (int value) FORCE_INLINE { write(value); return *this; }

	void configInterrupt(GpioIntCtrl mode);
	void enableInterruptOnFalling(bool enabled);

	void disableInterrupt();

	inline void configSchmittTrigger(bool enable) FORCE_INLINE
	{
		unsigned port = ((unsigned)PORT_m - (unsigned)PORT0) / PORT_OFFSET;
		unsigned long volatile * mfp = &(SYS->u32P0_MFP);
		if (enable)
			mfp[port] |= (bit_m << 16);
		else
			mfp[port] &= ~(bit_m << 16);
	}

protected:
	PORT_T *PORT_m; 
	unsigned bit_m;
};


#endif // _H_M051_GPIO
