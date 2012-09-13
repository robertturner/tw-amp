
#include <cmsis.h>
#include <m051ctrl.h>
#include <gpio.h>
#include <uart.h>
#include <string.h>
#include <firmware_updater.h>
#include "simple_init.h"
#include <adc.h>
#include <i2c.h>
#include "cmdProc.h"
#include "params.h"
#include "ampCtrl.h"

static volatile bool hadATick = false;

extern "C" void SysTick_Handler()
{
	hadATick = true;
}

static void uart0Callback(Uart::IntStatus status)
{
	if (status.isr.RDA_IF)
	{
		uint8_t c;
		//while (!(Uart::Uart0.rxEmpty()))
		{
			if (Uart::Uart0.readc(&c))
			{
				bmsNode0.RxDecode(c);
			}
		}
	}
}


static void uart1Callback(Uart::IntStatus status)
{
	if (status.isr.RDA_IF)
	{
		uint8_t c;
		//while (!(Uart::Uart1.rxEmpty()))
		{
			if (Uart::Uart1.readc(&c))
			{
				bmsNode0.TxDecode(c);
			}
		}
	}
}

#define FLASH_LED	0

Gpio ampReset(0, _BV(0)), clip(0, _BV(1)), otw(0, _BV(2)), ampPdn(0, _BV(3)), pbtl(0, _BV(4)), anPdn(0, _BV(5)), inSel(0, _BV(6)), fault(0, _BV(7));

extern "C" int main()
{
	simple_m051_init();

	M051Ctrl::regUnlock();
	{
		// Flash power saving
		FMC->u32FATCON = _BV(0) | _BV(4);
		SYSCLK->CLKSEL1.UART_S = 2; // Int 22MHz
	}
	M051Ctrl::regLock();

    //NVIC_SetPriority(I2C0_IRQn, (1<<__NVIC_PRIO_BITS) - 3);
	M051Ctrl::connectI2C();
	I2Cdrv::Init(60); // results in just over 100kHz which is good with ~5kR pullups
	
	ParamManager::initialise(sizeof(paramDefaults) / sizeof(int32_t), paramDefaults, paramChangedHandlers);


#if 0
	Gpio led(2, _BV(2));
	led = 0;
	led.configDir(Gpio::DirOutputFull);
#endif

	ampReset.configDir(Gpio::DirOutputFull);
	ampPdn.configDir(Gpio::DirOutputFull);
	pbtl.configDir(Gpio::DirOutputFull);
	anPdn.configDir(Gpio::DirOutputFull);
	inSel.configDir(Gpio::DirOutputFull);
	clip.configDir(Gpio::DirInputTristate);
	otw.configDir(Gpio::DirInputTristate);
	fault.configDir(Gpio::DirInputTristate);

	/* Debug info:
		CS8416:
			- got running on input 0 with following I2C tx commands: 132, 128, 133
			
	*/


	Adc::initialise();

	unsigned baud = 9600;
	M051Ctrl::enableUart(M051Ctrl::UartDev0);
	Uart::Uart0.open();
	Uart::Uart0.setCallback(uart0Callback);
	Uart::Uart0.setBaudInline(baud, __IRC22M);
	Uart::Uart0.setMode(Uart::ModeNormal);

	M051Ctrl::enableUart(M051Ctrl::UartDev1);
	Uart::Uart1.open();
	Uart::Uart1.setCallback(uart1Callback);
	Uart::Uart1.setBaudInline(baud, __IRC22M);
	Uart::Uart1.setMode(Uart::ModeNormal);

	bmsNode0.SetNodeSig(FirmwareManager::getExpectedCRCDirect(true));

	unsigned cnt = 0, cnt2 = 0;
     
	while (1)
	{
		if (hadATick)
		{
			hadATick = 0;
			M051Ctrl::patWatchdog();

			ampCtrl.Do();

			if (cnt++ >= 20)
			{
				cnt = 0;
#if FLASH_LED
				led = 0;
#endif

				if (cnt2)
					--cnt2;
				else
				{

				}
			}
			else if (cnt == 10)
			{
#if FLASH_LED
				led = 1;
#endif
			}
			
			//io11 = 1;
			M051Ctrl::enterSleep();
			//io11 = 0;
		}
	}

	return 0;
}
