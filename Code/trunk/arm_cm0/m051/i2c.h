

#ifndef _H_I2C
#define _H_I2C

#include <stdint.h>

// I2C_IRQHandler
extern "C" void EXTINT18();

class I2Cdrv
{
public:
	enum Status
	{
		NotRunning = 0,
		Busy = -1,
		NotInitialised = -2,
		BusTimeout = -3,
		ArbitrationLoss = -4,
		BusError = -5,
		NoAck = -6,
		InvalidArgs = -7
	};

	static inline Status GetStatus()
	{
		return (devAddr_s > 0) ? Busy : (Status)devAddr_s;
	}

	static void Init(unsigned clk);
	static void Close();

	static inline void ClearStatus() { devAddr_s = 0; }

	static Status Transfer(uint8_t devAddr, uint8_t *txData, unsigned txLen, uint8_t *rxData, unsigned rxLen);

protected:
	static volatile int devAddr_s;

	friend void EXTINT18();
};

#endif // _H_I2C
