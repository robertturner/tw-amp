

/*
 * Frame format:
 *	[ START | DEST | ID | CMD | n*DATA | CRC | END ]
 *	
 *	START:	start escape-character. 0x55
 *	DEST:	Destination node address. Zero is the master. 0xFF is broadcast, 0xFE is one step up to the next node.
 *	ID:		Packet ID. Used to link together sends and receives
 *	CMD:	7-bit frame ID. 8th bit (MSB) is 1 if packet is a response.
 *	n*DATA:	n-data bytes of packet
 *	CRC:	ccitt8 of the n-data words
 *
 *
 * Packet format (embedded within a frame):
 *	Byte0-n:	n command-specific bytes
 *
 *	Standard commands:
 *		0x01:	Enumerate next address. 
 *		0x02:	Identify node types
 *		
 *		0x41:	Update bootloader prog
 *		0x42:	Update application prog
 *
 *	BMS commands:
 *
 *
 *	0x01 - Enumerate addresses. Must be done as address "NEXT_NODE". Sets node address.
 *		byte0:	Address ID to use
 *	0x80 - Enumerate adresses response:
 *		byte0: Node type ID
 *
 *	0x02 - Reset address. Resets node address to "NO_ADDRESS"
 *		[no data]
 *	0x82 - Identify node types response
 *		[no data]
 *
 *
 */

#include "bms_comms.h"


#ifndef BMS_SLAVE_CODE
	#error BMS_SLAVE_CODE not defined!
#endif // BMS_SLAVE_CODE

#ifndef BMS_MASTER_CODE
	#error BMS_MASTER_CODE not defined!
#endif // BMS_MASTER_CODE


#if !defined(WIN32) && 0
#include <util/crc.h>
#else
FORCE_INLINE static inline uint8_t _crc_ibutton_update(uint8_t crc, uint8_t data)
{
	crc = crc ^ data;
	for (unsigned i = 0; i < 8; i++)
	{
		if (crc & 0x01)
			crc = (crc >> 1) ^ 0x8C;
		else
			crc >>= 1;
	}
	return crc;
}
#endif // def WIN32


//BmsComms::BmsComms(putc_t rxPutc, putc_t txPutc)
//{ }

#define RX_IDX_START				((unsigned)(0-1))
#define RX_IDX_DEST					0
#define RX_IDX_SRC					1
#define RX_IDX_ID					2
#define RX_IDX_CMD					3
#define RX_IDX_DATA					4

void BmsProc::CalcCRC8(uint8_t &crc, uint8_t c)
{
	crc = _crc_ibutton_update(crc, c);
}

void BmsProc::PacketDecode(uint8_t c)
{
	if (c == ESC_START)
	{
		((uint8_t*)rxBuff_m)[0] = 0;
		rxBuffIdx_m = RX_IDX_START;
	}
	else if (rxBuffIdx_m)
	{
		if (ESC_END == c)
		{
			{
				rxBuffIdx_m--; // gets back to crc idx
				if ((rxBuffIdx_m < RX_IDX_DATA) || (((uint8_t*)rxBuff_m)[rxBuffIdx_m] != rxCrc_m))
				{
					// Corrupt packet. Ditch it
				}
				else
				{
					uint8_t destAddress = ((uint8_t*)rxBuff_m)[RX_IDX_DEST];
					uint8_t id = ((uint8_t*)rxBuff_m)[RX_IDX_ID];
					CMDS cmd = (CMDS)((uint8_t*)rxBuff_m)[RX_IDX_CMD]; // There is potential this isn't initialised but useful packet wouldn't pass crc anyway
					((uint8_t*)rxBuff_m)[rxBuffIdx_m] = 0; // clear the crc byte
					unsigned dataLen = rxBuffIdx_m - RX_IDX_DATA;
					msgContext_t *msg = (msgContext_t*)rxBuff_m;

					if ((destAddress == comms_m->DevAddress()) || 
						(destAddress == BMS_BROADCAST) || 
						(destAddress == BMS_NEXT_NODE) || 
						(cmd & BmsProc::CMDS_FORWARD)) // check its dest. Catch ones for us and broadcasts
					{
						bool handled = ProcessPacket(msg, dataLen);
						if (!processor_m(this, msg, dataLen) && !handled)
						{
							if (destAddress != BMS_BROADCAST)
							{
								// Was a response to us but we didn't do anything with it so just ditch it.
	#if BMS_MASTER_CODE
								if (comms_m->DevAddress() == BMS_MASTER_ADDRESS)
								{
									// We're end of the chain so ditch
								}
								else // we're a slave
	#endif // BMS_MASTER_CODE
								{
									if (!IS_RESPONSE(id))
									{
										// Command wasn't processed as it wasn't known
										uint8_t r = FAIL_UNKNOWN_CMD;
										RxRespond(BMS_MASTER_ADDRESS, CMDS_FAIL, id, &r, 1);
									}
								}
							}
							else // broadcast
							{
	#if BMS_MASTER_CODE
								if (comms_m->DevAddress() == BMS_MASTER_ADDRESS)
								{
									// We're end of the chain so ditch
								}
								else // we're a slave
	#endif // BMS_MASTER_CODE
								{
									// Pass through broadcast responses as we've caught them
									RxForward(msg, dataLen);
								}
							}
						}
					}
					else // Not for us so forward
					{
						RxForward(msg, dataLen);
					}
				}
			}
			rxBuffIdx_m = 0;
			return;
		} // ESC_END

		if (rxBuffIdx_m == RX_IDX_START)
		{
			InitCRC8(rxCrc_m);
			rxBuffIdx_m = 0;
		}

		if (ESC_ESC == c)
		{
			((uint8_t*)rxBuff_m)[rxBuffIdx_m] = ESC_ESC;
			if (rxBuffIdx_m == 0) // have to make non-zero again
				rxBuffIdx_m = RX_IDX_START;
			// don't increment idx
			return;
		}
		if (ESC_ESC == ((uint8_t*)rxBuff_m)[rxBuffIdx_m])
		{
			c += 0x70;
		}

		((uint8_t*)rxBuff_m)[rxBuffIdx_m] = c;

		if (0 == rxBuffIdx_m)
		{
			// c is dest address
		}
		else // 0 != rxBuffIdx_m
		{
			if (rxBuffIdx_m >= rxBuffLen_m)
			{
				// ran out of room!!!
				rxBuffIdx_m = 0;

				uint8_t src = ((uint8_t*)rxBuff_m)[RX_IDX_SRC]; // May not be initialised but doesn't matter
				uint8_t r = FAIL_OUT_OF_MEM;
				RxRespond(src, CMDS_FAIL, ((uint8_t*)rxBuff_m)[RX_IDX_ID], &r, 1);
				return;
			}
			CalcCRC8(rxCrc_m, ((uint8_t*)rxBuff_m)[rxBuffIdx_m - 1]);
		}
		((uint8_t*)rxBuff_m)[++rxBuffIdx_m] = 0;
	}
}

void BmsProc::SendPacket(Uart *putc_m, msgContext_t *msg, uint8_t *data, unsigned len)
{
	for (unsigned i = 8; i; --i)
	{
		putEsc(putc_m, 0);
	}
	putEsc(putc_m, ESC_START);
	uint8_t *b = (uint8_t*)msg;
	uint8_t crc;
	InitCRC8(crc);
	for (unsigned i = 4; i; --i)
	{
		putc(putc_m, *b);
		CalcCRC8(crc, *b++);
	}
	if (data)
	{
		for ( ; len > 0; len--)
		{
			putc(putc_m, *data);
			CalcCRC8(crc, *data++);
		}
	}
	putc(putc_m, crc);
	putEsc(putc_m, ESC_END);
}

uint8_t BmsProc::SendCmd(CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen)
{
	if (txId_m)
		return false;
	
	if (++pktId_m >= ID_RESPONSE)
		pktId_m = 1;
	txId_m = pktId_m;

	uint32_t tmp; uint8_t *b = (uint8_t*)&tmp;
	b[0] = destID; b[1] = comms_m->DevAddress(); b[2] = txId_m; b[3] = (uint8_t)command;
	SendPacket(putcResp_m, (msgContext_t*)&tmp, txData, txLen);
	return txId_m;	
}

void BmsProc::RxRespond(uint8_t dest, CMDS cmd, uint8_t id, uint8_t *data, unsigned len)
{
	uint32_t tmp; uint8_t *b = (uint8_t*)&tmp;
	b[0] = dest; b[1] = comms_m->DevAddress(); b[2] = id | ID_RESPONSE; b[3] = cmd | CMDS_RESPONSE;
	SendPacket(putcResp_m, (msgContext_t*)&tmp, data, len);
}

void BmsProc::putc(Uart *putc_m, uint8_t c)
{
#if 0
	if (!putc_m)
		return;
	if (IS_ESC(c))
	{
		putc_m(ESC_ESC);
		c -= 0x70;
	}
	putc_m(c);
#else
	if (IS_ESC(c))
	{
		putc_m->putc(ESC_ESC);
		c -= 0x70;
	}
	putc_m->putc(c);
#endif
}

bool BmsProc::ProcessPacket(msgContext_t *msg, unsigned rxDataLen)
{
	unsigned dest = msg->dest;
	CMDS command = (CMDS)msg->cmd;
	unsigned msgId = msg->id;
	uint8_t *rxData = (uint8_t*)msg->data;
	// Check if it's a response or not, and if we're master or not
	// Check if destined for us, broadcast or next_node
	bool handled = false;
#if BMS_MASTER_CODE
	if (comms_m->DevAddress() == BMS_MASTER_ADDRESS)
	{


	}
	else // we're a slave
#endif // BMS_MASTER_CODE
	{
		if (IS_RESPONSE(msgId))
		{

		}
		else // not a response
		{
			handled = true;
			if (command == CMDS_ENUM_NEXT_ADDRESS)
			{
				if (dest == BMS_BROADCAST)
				{
					if (dest == BMS_BROADCAST)
						handled = false;
					// Don't do anything with broadcast
				}
				else if ((dest != BMS_NEXT_NODE) || (rxDataLen != 2))
				{
					uint8_t r = FAIL_WRONG_USAGE;
					RxRespond(BMS_MASTER_ADDRESS, CMDS_FAIL, msgId, &r, 1);
				}
				else
				{
					uint8_t ourAddr = comms_m->DevAddress();
					// If (data[1] <= our address) then reply with error
					// Else if (data[0] == 0) then we set our dev address to be data[1]
					// Else if (data[0] == our address) then send one up with data[0] == 0 (and data[1])
					// Else send up

					if ((ourAddr != BMS_NO_ADDRESS) && (rxData[1] <= comms_m->DevAddress()))
					{
						uint8_t r = FAIL_ENUM_ADDRESS_FAIL;
						RxRespond(BMS_MASTER_ADDRESS, CMDS_FAIL, msgId, &r, 1);
					}
					else if (rxData[0] == 0)
					{
						comms_m->SetDevAddress(rxData[1]);
						uint32_t resp[2];
						((uint8_t*)resp)[3] = comms_m->NodeTypeID();
						resp[1] = comms_m->NodeSig();
						RxRespond(BMS_MASTER_ADDRESS, command, msgId, ((uint8_t*)resp) + 3, 5);
					}
					else 
					{
						if (rxData[0] == ourAddr)
							rxData[0] = 0;
						uint8_t prevSrc = msg->src;
						msg->src = ourAddr;
						RxForward(msg, 2);
						msg->src = prevSrc;
					}
				}
			}
			else if (command == CMDS_RESET_ADDRESS)
			{
				if ((dest == BMS_NEXT_NODE) || (rxDataLen != 0))
				{
					uint8_t r = FAIL_WRONG_USAGE;
					RxRespond(BMS_MASTER_ADDRESS, CMDS_FAIL, msgId, &r, 1);
				}
				else
				{
					if (dest == BMS_BROADCAST)
						handled = false;
					comms_m->SetDevAddress(BMS_NO_ADDRESS);
					if (BMS_BROADCAST != dest)
					{
						RxRespond(BMS_MASTER_ADDRESS, command, msgId, 0, 0);
					}
				}
			}
			else
				handled = false;
		}
	}
	return handled;
}

