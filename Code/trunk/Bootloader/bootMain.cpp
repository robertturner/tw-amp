
#include <cmsis.h>
#include <m051ctrl.h>
#include <gpio.h>
#include <uart.h>
#include <string.h>
#include "bms_comms.h"
#include <simple_init.h>
#include <firmware_updater.h>
#include <adc.h>

static unsigned rxBuff1[640/4], txBuff1[640/4];

bool slaveCmdProcess(BmsProc *bmsComms, BmsProc::msgContext_t *msg, unsigned rxDataLen);

static BmsSlave bmsNode0(&(Uart::Uart0), &(Uart::Uart1), slaveCmdProcess, BmsComms::TYPE_TWAMP_BOOT, rxBuff1, sizeof(rxBuff1), txBuff1, sizeof(txBuff1));


volatile bool hadATick = false, gotChar = false;

bool slaveCmdProcess(BmsProc *bmsComms, BmsProc::msgContext_t *msg, unsigned rxDataLen)
{
	gotChar = true;
	uint8_t ourAddress = bmsComms->Parent()->DevAddress();
	if (ourAddress == BMS_NO_ADDRESS)
		return false;

	unsigned destAddress = msg->dest;
	BmsProc::CMDS command = (BmsProc::CMDS)msg->cmd;
	unsigned msgId = msg->id;
	unsigned src = msg->src;

	bool isForward = command & BmsProc::CMDS_FORWARD;
	if (isForward) // It's up to us to forward
	{
		if (destAddress > ourAddress)
			bmsComms->RxForward(msg, rxDataLen);
		command = (BmsProc::CMDS)(~BmsProc::CMDS_FORWARD & command);
	}

	if (IS_RESPONSE(msgId) || destAddress == BMS_NEXT_NODE || src != BMS_MASTER_ADDRESS)
	{
		return false;
	}
	else
	{
		bool successful = true;
		BmsProc::wordAlignedByte_t *rxDataW = msg->data;
		switch ((int)command)
		{
		case BmsProc::CMDS_PROG_START_APP:
		case BmsProc::CMDS_PROG_APP:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (command == BmsProc::CMDS_PROG_START_APP)
				{
					if (rxDataLen != 8)
					{
						successful = false;
						break;
					}
				}
				else
				{
					if (!rxDataLen)
					{
						successful = false;
						break;
					}
				}
				M051Ctrl::regUnlock();
				if (command == BmsProc::CMDS_PROG_START_APP)
				{
					unsigned size = rxDataW[0];
					unsigned expectedCrc = rxDataW[1];
					FirmwareManager::startAppUpdate(size, expectedCrc);
				}
				else // CMDS_PROG_APP
				{
					FirmwareManager::writeAppUpdate(rxDataW, rxDataLen);
				}
				M051Ctrl::regLock();
				bmsComms->RxRespond(src, command, msgId, 0, 0);
			}
			break;

		case BmsProc::CMDS_PROG_READ_CRC_APP:
		case BmsProc::CMDS_PROG_READ_CRC_BOOT:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen)
				{
					successful = false;
					break;
				}
				uint32_t size, crc, crcExpect;
				M051Ctrl::regUnlock();
				{
					size = FirmwareManager::getSize(command == BmsProc::CMDS_PROG_READ_CRC_APP);
					crcExpect = FirmwareManager::getExpectedCRC(command == BmsProc::CMDS_PROG_READ_CRC_APP);
					if (size == 0xFFFFFFFF)
						size = 0;
					crc = (command == BmsProc::CMDS_PROG_READ_CRC_APP) ? FirmwareManager::getAppCRC(size) : FirmwareManager::getBootCRC(size) ;
				}
				M051Ctrl::regLock();
				unsigned resp[3] = { size, crcExpect, crc };
				bmsComms->RxRespond(src, command, msgId, (uint8_t*)resp, 12);
			}
			break;

		case BmsProc::CMDS_RUN:
			{
				// Data:
				//  0=run app
				//	1=run boot
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen > 1)
				{
					successful = false;
					break;
				}
				M051Ctrl::regUnlock();
				{
					if (rxDataLen == 0) // Read mode
					{
						uint8_t r = FirmwareManager::didAppBoot() ? BmsProc::APP_APP : BmsProc::APP_BOOT;
						bmsComms->RxRespond(src, command, msgId, &r, 1);
					}
					else if (((uint8_t*)rxDataW)[0] == BmsProc::APP_APP) // Run App
					{
						uint8_t r = FirmwareManager::checkAppCRC() ? 1 : 0;
						// Check CRC
						bmsComms->RxRespond(src, command, msgId, &r, 1);
						while (!(bmsComms->GetUartResp()->txEmpty()))
						{ }
						if (r)
						{
							FirmwareManager::runApp();
						}
					}
					else if (((uint8_t*)rxDataW)[0] == BmsProc::APP_BOOT) // Run Bootloader
					{
						uint8_t r = false;
						bmsComms->RxRespond(src, command, msgId, &r, 1);
					}
					else
						successful = false;
				}
				M051Ctrl::regLock();
			}
			break;

		default:
			return false;
		}
		if (!successful)
		{
			uint8_t r = BmsProc::FAIL_WRONG_USAGE;
			bmsComms->RxRespond(BMS_MASTER_ADDRESS, BmsProc::CMDS_FAIL, msgId, &r, 1);
		}

		return true;
	}
}


extern "C" void SysTick_Handler()
{
	hadATick = true;
}


void uart0Callback(Uart::IntStatus status)
{
	//PORT3->DOUT |= _BV(7); 
	if (status.isr.RDA_IF)
	{
		uint8_t c;
		while (!(Uart::Uart0.rxEmpty()))
		{
			if (Uart::Uart0.readc(&c))
			{
				//gotChar = true;
				bmsNode0.RxDecode(c);
			}
		}
	}
	//PORT3->DOUT &= ~_BV(7); 
}

void uart1Callback(Uart::IntStatus status)
{
	if (status.isr.RDA_IF)
	{
		uint8_t c;
		while (!(Uart::Uart1.rxEmpty()))
		{
			if (Uart::Uart1.readc(&c))
			{
				//gotChar = true;
				bmsNode0.TxDecode(c);
			}
		}
	}
}

#define FLASH_LED			0

extern "C" int main()
{
	simple_m051_init();

	M051Ctrl::regUnlock();
	{
		FMC->ISPCON.ISPEN = 1;
		// Flash power saving
		FMC->u32FATCON = _BV(0) | _BV(4);

		SYSCLK->CLKSEL1.UART_S = 2; // Int 22MHz
	}
	M051Ctrl::regLock();

#if FLASH_LED
	Gpio led(2, _BV(2));
#endif
	//Gpio io11(3, _BV(5)), io14(3, _BV(7));
	Gpio uart0RxIo(3, _BV(0)), uart1RxIo(1, _BV(2));
#if FLASH_LED
	led.configDir(Gpio::DirOutputFull);
#endif
	/*io11.configDir(Gpio::DirOutputFull);
	io14.configDir(Gpio::DirOutputFull);*/

	uart0RxIo.configDir(Gpio::DirInputTristate);
	//uart0RxIo.configSchmittTrigger(true);
	uart1RxIo.configDir(Gpio::DirInputTristate);
	//uart1RxIo.configSchmittTrigger(true);

	const unsigned baud = 9600;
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

	Adc::close();

	M051Ctrl::regUnlock();
	{
		bmsNode0.SetNodeSig(FirmwareManager::getExpectedCRC(false));
	}
	M051Ctrl::regLock();

	unsigned cnt, cnt2 = 0, prevRegState = 0xFFFFFFFF;
    
#if 1
#if 0
	if (FirmwareManager::didAppStartBoot() ||
		M051Ctrl::didWatchdogReset())
#else
	if (FirmwareManager::didAppStartBoot())
#endif
		cnt = 20;
	else
#endif
		cnt = 1000;
	FirmwareManager::clearBootAppStart();

	while (1)
	{
		if (hadATick)
		{
			hadATick = 0;
			//M051Ctrl::patWatchdog();

			if (gotChar)
			{
				gotChar = false;
				// Reset deep sleep timer
				cnt2 = 20;
				cnt = 20;
			}

			if (--cnt == 0)
			{
				cnt = 20;

#if FLASH_LED
				led = 0;
#endif
				if (cnt2)
					--cnt2;
				else
				{
#if 1
					//FMC->ISPCON.ISPEN = 0;

					UART0->IER.RDA_IEN = 0;
					M051Ctrl::disconnectUart(M051Ctrl::UartDev0);
					uart0RxIo.enableInterruptOnFalling(true);

					UART1->IER.RDA_IEN = 0;
					M051Ctrl::disconnectUart(M051Ctrl::UartDev1);
					uart1RxIo.enableInterruptOnFalling(true);

					SYSCLK->u32APBCLK = 0;
					SYSCLK->u32AHBCLK = 0;

					M051Ctrl::enterDeepSleep();

					SYSCLK->u32AHBCLK = 4; // Reenable EBI and ISP clocks.

					Uart::Uart0.open();
					Uart::Uart1.open();

					uart0RxIo.enableInterruptOnFalling(false);
					M051Ctrl::enableUart(M051Ctrl::UartDev0);
					UART0->IER.RDA_IEN = 1;

					uart1RxIo.enableInterruptOnFalling(false);
					M051Ctrl::enableUart(M051Ctrl::UartDev1);
					UART1->IER.RDA_IEN = 1;

					//FMC->ISPCON.ISPEN = 1;

#endif
				}
			}
#if FLASH_LED
			else if (cnt == 10)
			{
				led = 1;
			}
#endif
			else if (cnt == 22)
			{
				// Run app
				M051Ctrl::regUnlock();
				{
					if (FirmwareManager::checkAppCRC())
					{
						FirmwareManager::runApp();
					}
				}
				M051Ctrl::regLock();

			}
			
			M051Ctrl::enterSleep();

		}
	}

	return 0;
}
