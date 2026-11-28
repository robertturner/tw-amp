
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
#include "signalMon.h"

static volatile bool hadATick = false;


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

Gpio uiIo1(1, _BV(7)), uiIo2(1, _BV(4)), uiIo3(1, _BV(6)), uiIo4(1, _BV(5));

extern "C" int main()
{
	simple_m051_init();

	M051Ctrl::regUnlock();
	{
		// Flash power saving
		FMC->u32FATCON = _BV(0) | _BV(4);
		SYSCLK->CLKSEL1.UART_S = 2; // Int 22MHz
		NVIC_SetPriority(SysTick_IRQn, (1 << __NVIC_PRIO_BITS) - 1);
	}
	M051Ctrl::regLock();

    //NVIC_SetPriority(I2C0_IRQn, (1<<__NVIC_PRIO_BITS) - 3);
	M051Ctrl::connectI2C();
	I2Cdrv::Init(60); // results in just over 100kHz which is good with ~5kR pullups
	
	ParamManager::initialise(sizeof(paramDefaults) / sizeof(int32_t), paramDefaults, paramChangedHandlers);

	ampReset.configDir(Gpio::DirOutputFull);
	ampPdn.configDir(Gpio::DirOutputFull);
	pbtl.configDir(Gpio::DirOutputFull);
	anPdn.configDir(Gpio::DirOutputFull);
	inSel.configDir(Gpio::DirOutputFull);
	clip.configDir(Gpio::DirInputTristate);
	otw.configDir(Gpio::DirInputTristate);
	fault.configDir(Gpio::DirInputTristate);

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

	while (1)
	{
		if (hadATick)
		{
			hadATick = 0;
			M051Ctrl::patWatchdog();

			while (CheckEvents())
			{ }

			// The only place param flash is written (see ParamManager)
			ParamManager::Service();

			
			//io11 = 1;
			M051Ctrl::enterSleep();
			//io11 = 0;
		}
	}

	return 0;
}

// Called from HardFault_Handler (see fault_handlers.c): restart into the serial bootloader
extern "C" void Fault_RunBootloader()
{
	__disable_irq();
	M051Ctrl::regUnlock();
	FirmwareManager::enableISP(true);
	FirmwareManager::runBoot(); // does not return
}

extern "C" void SysTick_Handler()
{
	hadATick = true;
	ampCtrl.Do();
	signalMon.Tick();
}
