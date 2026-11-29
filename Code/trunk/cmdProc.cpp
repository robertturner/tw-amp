
#include <firmware_updater.h>
#include <uart.h>
#include <adc.h>
#include "cmdProc.h"
#include "params.h"
#include <i2c.h>
#include "ampCtrl.h"
#include "uiCtrl.h"
#include "critical.h"
#include "signalMon.h"

static unsigned rxBuff1[BMS_PROC_RX_BUFF_LEN / 4], txBuff1[BMS_PROC_TX_BUFF_LEN / 4];

static bool slaveCmdProcess(BmsProc *bmsComms, BmsProc::msgContext_t *msg, unsigned rxDataLen);

BmsSlave bmsNode0(&(Uart::Uart0), &(Uart::Uart1), slaveCmdProcess, BmsComms::TYPE_TWAMP, rxBuff1, sizeof(rxBuff1), txBuff1, sizeof(txBuff1));

// Event state is written from the UART and SysTick interrupts (SendEvent) and consumed
// from the main loop (CheckEvents), so every update is done with interrupts disabled.
static volatile uint16_t eventRate = 0, eventCountdown = 0, pendingEvents = 0;
static volatile int32_t eventVals[16];

// Every port a host has sent a request on: [0] = UART0 side, [1] = UART1 side. Replies always
// go back out of the receiving port; events go to every host port, so a PC on one jack and the
// Home Assistant bridge on the other both see changes made by the other (or the front panel).
static BmsProc * volatile hostProcs[2] = { 0, 0 };

static inline unsigned portIndex(BmsProc *proc)
{
	return (proc->GetUartResp() == &Uart::Uart0) ? 0 : 1;
}

bool SendEvent(uint16_t event, int32_t val)
{
	if (event >= sizeof(eventVals)/sizeof(*eventVals))
		return false;
	uint32_t primask = irqSave();
	pendingEvents |= _BV(event);
	eventVals[event] = val;
	eventCountdown = eventRate;
	irqRestore(primask);
	return true;
}

// Called from the main loop. Sends at most one pending event.
bool CheckEvents()
{
	uint16_t i;
	int32_t val;

	uint32_t primask = irqSave();
	BmsProc *procs[2] = { hostProcs[0], hostProcs[1] };
	if (!pendingEvents || (!procs[0] && !procs[1]))
	{
		irqRestore(primask);
		return false;
	}
	if (eventCountdown)
	{
		--eventCountdown;
		irqRestore(primask);
		return false;
	}
	// Don't start talking while a request is half received on a host port: the reply to it
	// would be sent from the UART interrupt and the two frames could interleave.
	if ((procs[0] && !procs[0]->RxIdle()) || (procs[1] && !procs[1]->RxIdle()))
	{
		irqRestore(primask);
		return false;
	}
	for (i = 0; i < sizeof(eventVals)/sizeof(*eventVals); ++i)
	{
		if (_BV(i) & pendingEvents)
		{
			pendingEvents &= ~_BV(i);
			break;
		}
	}
	val = eventVals[i];
	irqRestore(primask);

	int32_t r[2];
	((uint16_t*)r)[1] = i;
	r[1] = val;
	for (unsigned p = 0; p < 2; ++p)
	{
		BmsProc *proc = procs[p];
		if (!proc)
			continue;
		// Mask that port's UART interrupt (which sends command replies on the same wire) while
		// the event frame goes out, so the two can never interleave. Received bytes wait in the FIFO.
		IRQn_Type irq = (p == 0) ? UART0_IRQn : UART1_IRQn;
		NVIC_DisableIRQ(irq);
		// Unsolicited notification: nothing acknowledges it, so don't leave the sender marked
		// busy (bug B2: that blocked every event after the first).
		proc->SendCmd((BmsProc::CMDS)CMDS_UPDATE_EVENT, BMS_MASTER_ADDRESS, (uint8_t*)(((uint16_t*)r) + 1), 6);
		proc->ResetMaster();
		NVIC_EnableIRQ(irq);
	}
	return true;
}

enum BmsVars
{
	ERR_COMMS_CNT = 0,
	ERR_SOFT_CNT,
	AMPCTRL_STATE,
	UICTRL_STATE,
	AMPCTRL_DELAY,
	UICTRL_DELAY,
	SIGNAL_PRESENT,		// 1/0, -1 unknown (analog input or amp not running/standby)
	MUSIC_PRESENT,		// 1/0, -1 unknown
	FORMAT_DETECT,		// raw CS8416 reg 0x0B from the last poll, -1 if not polled
	VARS_END
};


static uint8_t incrementingVal = 0;

bool slaveCmdProcess(BmsProc *bmsComms, BmsProc::msgContext_t *msg, unsigned rxDataLen)
{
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
		hostProcs[portIndex(bmsComms)] = bmsComms; // this port has a host: send it events
		bool successful = true;
		BmsProc::wordAlignedByte_t *rxDataW = msg->data;
		uint8_t *rxData = (uint8_t*)rxDataW;
		switch ((int)command)
		{
		case CMDS_GET_INCREMENTING_VAL:
		case CMDS_SET_INCREMENTING_VAL:
			{
				unsigned expectLen = ((int)command == CMDS_GET_INCREMENTING_VAL) ? 0 : 1;
				if (rxDataLen != expectLen)
				{
					successful = false;
					break;
				}
				if ((int)command == CMDS_GET_INCREMENTING_VAL)
				{
					++incrementingVal;
				}
				else // CMDS_SET_INCREMENTING_VAL
				{
					incrementingVal = rxData[0];
				}
				if (destAddress != BMS_BROADCAST)
					bmsComms->RxRespond(src, command, msgId, &incrementingVal, 1);
			}
			break;

		case CMDS_GET_USER_DATA:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 2)
				{
					successful = false;
					break;
				}
				uint16_t addr = *((uint16_t*)rxDataW);
				if (addr > ((FirmwareManager::PageSize * 2) - 1))
				{
					successful = false;
					break;
				}
				uint32_t data = *(((uint32_t*)FirmwareManager::FirmwareDetailsPageLoc) + addr);
				bmsComms->RxRespond(src, command, msgId, (uint8_t*)&data, 4);
			}
			break;

		case CMDS_GET_PARAM:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 2)
				{
					successful = false;
					break;
				}
				uint16_t index = *((uint16_t*)rxDataW);
				int32_t val = 0;
				if (ParamManager::getParam32(index, val))
				{
					uint32_t resp[2];
					*resp = val;
					((uint16_t*)resp)[2] = index;
					((uint16_t*)resp)[3] = (uint16_t)((index < NUM_PARAMS) ? paramTypes[index] : q0);
					bmsComms->RxRespond(src, command, msgId, (uint8_t*)resp, 8);
				}
				else
				{
					successful = false;
					break;
				}
			}
			break;

		case CMDS_SET_PARAM:
		case CMDS_SET_PARAM_DEFERRED:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 6)
				{
					successful = false;
					break;
				}
				int32_t val = *((int32_t*)rxDataW);
				uint16_t index = *(((uint16_t*)rxDataW) + 2);
				ParamManager::SaveMode mode = ((int)command == CMDS_SET_PARAM_DEFERRED) ? ParamManager::SaveDeferred : ParamManager::SaveNow;
				if (ParamManager::setParam32(index, val, mode))
					bmsComms->RxRespond(src, command, msgId, 0, 0);
				else
				{
					successful = false;
					break;
				}
			}
			break;

		case CMDS_GET_NUM_PARAMS:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 0)
				{
					successful = false;
					break;
				}
				unsigned num = ParamManager::getExpectedNum();
				if (num > INT16_MAX)
					num = INT16_MAX;
				uint16_t v = (uint16_t)num;
				bmsComms->RxRespond(src, command, msgId, (uint8_t*)&v, 2);
			}
			break;

		case CMDS_GET_VAR:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 2)
				{
					successful = false;
					break;
				}
				uint16_t index = *((uint16_t*)rxDataW);
				int32_t val = 0;
				successful = true;
				dataTypes type = q0;
				switch (index)
				{
				case ERR_COMMS_CNT:
					{
						val = ampCtrl.NumCommsErr();
						type = q0;
					}
					break;
				case ERR_SOFT_CNT:
					{
						val = ampCtrl.NumSoftErr();
						type = q0;
					}
					break;
				case AMPCTRL_STATE:
					{
						val = (int)ampCtrl.CurrentState();
						type = q0;
					}
					break;
				case UICTRL_STATE:
					{
						val = (int)uiCtrl.CurrentState();
						type = q0;
					}
					break;
				case AMPCTRL_DELAY:
					{
						val = ampCtrl.GetDelay();
						type = q0;
					}
					break;
				case UICTRL_DELAY:
					{
						val = uiCtrl.GetDelay();
						type = q0;
					}
					break;
				case SIGNAL_PRESENT: val = signalMon.SignalPresent(); break;
				case MUSIC_PRESENT: val = signalMon.MusicPresent(); break;
				case FORMAT_DETECT: val = signalMon.RawFormat(); break;
				default:
					successful = false;
				}
				if (successful)
				{
					uint32_t resp[2];
					*resp = val;
					((uint16_t*)resp)[2] = index;
					((uint16_t*)resp)[3] = (uint16_t)type;
					bmsComms->RxRespond(src, command, msgId, (uint8_t*)resp, 8);
				}
			}
			break;

		case CMDS_GET_NUM_VARS:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 0)
				{
					successful = false;
					break;
				}
				uint16_t v = (uint16_t)VARS_END;
				bmsComms->RxRespond(src, command, msgId, (uint8_t*)&v, 2);
			}
			break;

		case CMDS_I2C_TRANSFER:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				/* Rx packet format:
					0: address
					1: txLen
					2: rxLen
					3-n: txData (txLen)
				   Resp packet format:
					0: resp status
					1-n: rxData (rxLen)
				*/
				if (rxDataLen < 3 || (rxDataLen != (3u + rxData[1])) ||
					rxData[2] > I2C_TRANSFER_MAX_RX) // respBuff below is a VLA on the ISR stack
				{
					successful = false;
					break;
				}
				
				unsigned devAddr = rxData[0], txLen = rxData[1], rxLen = rxData[2];
				uint8_t respBuff[rxLen + 1];
				I2Cdrv::Status r = I2Cdrv::Transfer(devAddr, &rxData[3], txLen, respBuff + 1, rxLen);

				while (r == I2Cdrv::Busy)
				{
					r = I2Cdrv::GetStatus();
				}
				respBuff[0] = (uint8_t)(-r);
				I2Cdrv::ClearStatus();

				bmsComms->RxRespond(src, command, msgId, respBuff, rxLen + 1);
			}
			break;
		case CMDS_CLEAR_ERRORS:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen)
				{
					successful = false;
					break;
				}
				ampCtrl.ClearErr();
				bmsComms->RxRespond(src, command, msgId, 0, 0);
			}
			break;

		case CMDS_FORCE_IO:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 2)
				{
					successful = false;
					break;
				}
				switch (rxData[0])
				{
				case 0: ampReset = rxData[1] ? 1 : 0; break;
				case 1: ampPdn = rxData[1] ? 1 : 0; break;
				case 2: anPdn = rxData[1] ? 1 : 0; break;
				case 3: inSel = rxData[1] ? 1 : 0; break;
				case 4: pbtl = rxData[1] ? 1 : 0; break;
				default: successful = false;
				}
				if (successful)
					bmsComms->RxRespond(src, command, msgId, 0, 0);
			}
			break;

		case CMDS_FORCE_UI_EVENT:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 1)
				{
					successful = false;
					break;
				}
				uiCtrl.Event((UIEvents::Events)*rxData);
				uint8_t r = (uint8_t)uiCtrl.EventsPending();
				bmsComms->RxRespond(src, command, msgId, &r, 1);
			}
			break;

		case CMDS_UPDATE_EVENT:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen != 4 && rxDataLen != 0)
				{
					successful = false;
					break;
				}
				if (rxDataLen == 4)
				{
					ampCtrl.Feedbacks = ((uint16_t*)rxDataW)[0];
					eventRate = ((uint16_t*)rxDataW)[1];
				}
				uint16_t r[] = { (uint16_t)ampCtrl.Feedbacks, eventRate };
				bmsComms->RxRespond(src, command, msgId, (uint8_t*)&r, sizeof(r));
			}
			break;

		case CMDS_STANDBY:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (rxDataLen > 1 || (rxDataLen == 1 && rxData[0] > 1))
				{
					successful = false;
					break;
				}
				if (rxDataLen == 1)
					ampCtrl.SetStandby(rxData[0] != 0);
				// Reports the requested state; GET_VAR AMPCTRL_STATE shows when it has been reached (5 = Standby)
				uint8_t r = ampCtrl.StandbyRequested() ? 1 : 0;
				bmsComms->RxRespond(src, command, msgId, &r, 1);
			}
			break;

		case BmsProc::CMDS_PROG_START_BOOT:
		case BmsProc::CMDS_PROG_BOOTLOADER:
			{
				if (destAddress == BMS_BROADCAST)
					return false;
				if (command == BmsProc::CMDS_PROG_START_BOOT)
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
				if (command == BmsProc::CMDS_PROG_START_BOOT)
				{
					FirmwareManager::enableISP(true);
					FirmwareManager::enableLDUpdate(true); // Only needed for LD rom update apparently...
					unsigned size = rxDataW[0];
					unsigned expectedCrc = rxDataW[1];
					FirmwareManager::startBootUpdate(size, expectedCrc);
				}
				else // CMDS_PROG_BOOT
				{
					FirmwareManager::writeBootUpdate(rxDataW, rxDataLen);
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
				FirmwareManager::enableISP(true);
				{
					FirmwareManager::enableLDUpdate(true); // Only needed for LD rom update apparently...
					size = FirmwareManager::getSize(command == BmsProc::CMDS_PROG_READ_CRC_APP);
					crcExpect = FirmwareManager::getExpectedCRC(command == BmsProc::CMDS_PROG_READ_CRC_APP);
					if (size == 0xFFFFFFFF)
						size = 0;
					crc = (command == BmsProc::CMDS_PROG_READ_CRC_APP) ? FirmwareManager::getAppCRC(size) : FirmwareManager::getBootCRC(size) ;
					FirmwareManager::enableLDUpdate(false); // Only needed for LD rom update apparently...
				}
				FirmwareManager::enableISP(false);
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
					FirmwareManager::enableISP(true);
					if (rxDataLen == 0) // Read mode
					{
						uint8_t r = FirmwareManager::didAppBoot() ? BmsProc::APP_APP : BmsProc::APP_BOOT;
						bmsComms->RxRespond(src, command, msgId, &r, 1);
					}
					else if (rxData[0] == BmsProc::APP_APP) // Run App
					{
						uint8_t r = false;
						bmsComms->RxRespond(src, command, msgId, &r, 1);
					}
					else if (rxData[0] == BmsProc::APP_BOOT) // Run Bootloader
					{
						uint8_t r = FirmwareManager::checkBootCRC() ? 1 : 0;
						// Check CRC
						bmsComms->RxRespond(src, command, msgId, &r, 1);
						while (!(bmsComms->GetUartResp()->txEmpty()))
						{ }
						if (r)
						{
							FirmwareManager::runBoot();
						}
					}
					else
						successful = false;
					FirmwareManager::enableISP(false);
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
