
#include <cmsis.h>
#include <m051ctrl.h>
#include <gpio.h>
#include <uart.h>
#include <string.h>
#include <firmware_updater.h>
#include "simple_init.h"
#include <adc.h>
#include "bmsCmdProc.h"
#include "params.h"
#include "batMon.h"

static volatile bool hadATick = false, gotChar = false;

extern "C" void SysTick_Handler()
{
	hadATick = true;
}

static void uart0Callback(Uart::IntStatus status)
{
	if (status.isr.RDA_IF)
	{
		gotChar = true;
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
		gotChar = true;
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

	ParamManager::initialise(sizeof(paramDefaults) / sizeof(int32_t), paramDefaults, paramChangedHandlers);

	Gpio led(2, _BV(2));
	Gpio balIo(2, _BV(3));

	Adc::initialise();

	balIo = 1;
	balIo.configDir(Gpio::DirOutputFull);
	BatMon::initialise(&balIo);

	//Gpio io11(3, _BV(5)), io14(3, _BV(7));
	Gpio uart0RxIo(3, _BV(0)), uart1RxIo(1, _BV(2)), regUartInd(2, _BV(0));
	led = 0;
	led.configDir(Gpio::DirOutputFull);
	/*io11.configDir(Gpio::DirOutputFull);
	io14.configDir(Gpio::DirOutputFull);*/
	regUartInd.configDir(Gpio::DirOutputQuasiIO);

	uart0RxIo.configDir(Gpio::DirInputTristate);
	//uart0RxIo.configSchmittTrigger(true);
	uart1RxIo.configDir(Gpio::DirInputTristate);
	//uart1RxIo.configSchmittTrigger(true);

	unsigned baud = 9600;
	M051Ctrl::enableUart(M051Ctrl::UartDev0);
	Uart::Uart0.open();
	Uart::Uart0.setCallback(uart0Callback);
	Uart::Uart0.setBaudInline(baud, __IRC22M);

	M051Ctrl::enableUart(M051Ctrl::UartDev1);
	Uart::Uart1.open();
	Uart::Uart1.setCallback(uart1Callback);
	Uart::Uart1.setBaudInline(baud, __IRC22M);
	Uart::Uart1.setMode(Uart::ModeIrda);
	Uart::Uart1.setIrdaInv(true, false);

	bmsNode0.SetNodeSig(FirmwareManager::getExpectedCRCDirect(true));

	unsigned cnt = 0, cnt2 = 0, prevRegState = 0xFFFFFFFF;
     
	while (1)
	{
		if (hadATick)
		{
			hadATick = 0;
			M051Ctrl::patWatchdog();

			unsigned t = regUartInd.read();
			if (t != prevRegState)
			{
				prevRegState = t;
				// Set uart type accordingly
				if (!t)
					Uart::Uart0.setMode(Uart::ModeNormal);
				else
				{
					Uart::Uart0.setMode(Uart::ModeIrda);
					Uart::Uart0.setIrdaInv(false, true);
				}
			}


			if (gotChar)
			{
				gotChar = false;
				// Reset deep sleep timer
				cnt2 = 20;
			}

			if (cnt++ >= 20)
			{
				cnt = 0;
#if FLASH_LED
				led = 0;
#endif
				BatMon::readVoltage();

				if (cnt2)
					--cnt2;
				else
				{
#if 1
					Adc::close();
					UART0->IER.RDA_IEN = 0;
					M051Ctrl::disconnectUart(M051Ctrl::UartDev0);
					uart0RxIo.enableInterruptOnFalling(true);

					UART1->IER.RDA_IEN = 0;
					M051Ctrl::disconnectUart(M051Ctrl::UartDev1);
					uart1RxIo.enableInterruptOnFalling(true);

					SYSCLK->u32APBCLK &= ~M051_APBCLK_UART0;
					SYSCLK->u32APBCLK &= ~M051_APBCLK_UART1;

					M051Ctrl::enterDeepSleep();

					SYSCLK->u32APBCLK |= M051_APBCLK_UART0;
					SYSCLK->u32APBCLK |= M051_APBCLK_UART1;

					Uart::Uart0.open();
					/*Uart::Uart0.setBaudInline(baud, __IRC22M);
					Uart::Uart0.setMode(Uart::ModeIrda);
					Uart::Uart0.setIrdaInv(false, true);*/

					Uart::Uart1.open();
					/*Uart::Uart1.setBaudInline(baud, __IRC22M);
					Uart::Uart1.setMode(Uart::ModeIrda);
					Uart::Uart1.setIrdaInv(true, false);*/

					uart0RxIo.enableInterruptOnFalling(false);
					M051Ctrl::enableUart(M051Ctrl::UartDev0);
					UART0->IER.RDA_IEN = 1;

					uart1RxIo.enableInterruptOnFalling(false);
					M051Ctrl::enableUart(M051Ctrl::UartDev1);
					UART1->IER.RDA_IEN = 1;

					Adc::initialise();
#endif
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
