

#ifndef _H_BMS_COMMS_
#define _H_BMS_COMMS_

#include <stdint.h>
#include <force_inline.h>

// Setup bms comms in defs file:
#include "bms_defs.h"
#include <uart.h>

#define IS_ESC(_c)		((_c) >= 0x7D && (_c) <= 0x7F)

#define BMS_BROADCAST		0xFF
#define BMS_NEXT_NODE		0xFE
#define BMS_NO_ADDRESS		0xFD
#define BMS_MASTER_ADDRESS	0

#define ID_RESPONSE			0x80
#define IS_RESPONSE(_id)	((_id) & ID_RESPONSE)
#define ID_MASK				0x7F

#define ID_SLAVE_RX			1
#define ID_SLAVE_TX			0x80


class BmsComms
{
public:
	typedef enum
	{
		TYPE_MASTER = 0x00,
		TYPE_BMS = 0x01,
		TYPE_TWAMP = 0x09,
		TYPE_BMS_DEVEL1 = 0x21,
		TYPE_MASTER_BOOT = 0x40,
		TYPE_BMS_BOOT = 0x41,
		TYPE_TWAMP_BOOT = 0x49,
		TYPE_BMS_DEVEL1_BOOT = 0x61
	} TYPE_IDS;

	inline uint8_t DevAddress() FORCE_INLINE { return address_m; }
	inline void SetDevAddress(uint8_t address) FORCE_INLINE { address_m = address; }
	inline uint8_t NodeTypeID() FORCE_INLINE { return nodeTypeID_m; }
	inline void SetNodeSig(uint32_t sig) FORCE_INLINE { nodeSig_m = sig; }
	inline uint32_t NodeSig() FORCE_INLINE { return nodeSig_m; }
protected:
	inline BmsComms(uint8_t nodeTypeID) FORCE_INLINE
		: nodeTypeID_m(nodeTypeID), address_m(BMS_NO_ADDRESS), nodeSig_m(0)
	{ }

	uint8_t nodeTypeID_m, address_m;
	uint32_t nodeSig_m;
};

class BmsProc
{
public:
	typedef enum
	{
		FAIL_UNKNOWN_CMD = 0x01,
		FAIL_WRONG_USAGE = 0x02,
		FAIL_OUT_OF_MEM = 0x03,
		FAIL_ENUM_ADDRESS_FAIL = 0x04,
	} FAIL_RESPONSES;

	typedef enum
	{
		CMDS_ENUM_NEXT_ADDRESS = 0x01,
		CMDS_RESET_ADDRESS = 0x02,

		CMDS_PROG_START_BOOT = 0x21,
		CMDS_PROG_START_APP = 0x22,
		CMDS_PROG_BOOTLOADER = 0x25,
		CMDS_PROG_APP = 0x26,
		CMDS_PROG_READ_CRC_BOOT = 0x29,
		CMDS_PROG_READ_CRC_APP = 0x2A,

		CMDS_RUN = 0x2B,

		CMDS_FAIL = 0x30,
        CMDS_TIMEOUT = 0x31,

		// It's up to the processor to do forwards:
		CMDS_FORWARD = 0x40,

		CMDS_RESPONSE = 0x80,
	} CMDS;

	typedef enum
	{
		APP_APP = 0,
		APP_BOOT
	} APP_STATE;

	typedef enum { ESC_START = 0x7D, ESC_END = 0x7E, ESC_ESC = 0x7F } ESC_CHARS;

	struct msgContext_t
	{
		uint8_t dest;
		uint8_t src;
		uint8_t id;
		uint8_t cmd;
		unsigned data[1];
	};

	typedef unsigned wordAlignedByte_t;
	typedef bool (*processMsg_t)(BmsProc *bmsProc, msgContext_t *msg, unsigned rxDataLen);

	inline BmsProc(BmsComms *comms, Uart *putcResp, Uart *putcFwd, processMsg_t processor, unsigned *rxBuff, unsigned rxBuffLen) FORCE_INLINE
		: comms_m(comms), putcResp_m(putcResp), putcFwd_m(putcFwd), processor_m(processor), rxCrc_m(0), pktId_m(0), rxBuffLen_m(rxBuffLen), rxBuffIdx_m(0), txId_m(0), rxBuff_m(rxBuff)
	{ }

	void PacketDecode(uint8_t c);

	uint8_t SendCmd(CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen);
	inline bool MasterBusy() FORCE_INLINE { return txId_m != 0; }
	inline unsigned MasterProcID() FORCE_INLINE { return txId_m; }
	inline void ResetMaster() FORCE_INLINE { txId_m = 0; }
	// True when no frame is partly received
	inline bool RxIdle() FORCE_INLINE { return rxBuffIdx_m == 0; }

	void RxRespond(uint8_t dest, CMDS cmd, uint8_t id, uint8_t *data, unsigned len);

	inline void RxForward(msgContext_t *msg, unsigned len) FORCE_INLINE
	{
		SendPacket(putcFwd_m, msg, (uint8_t*)msg->data, len);
	}

	inline BmsComms * Parent() FORCE_INLINE { return comms_m; }

	static inline void InitCRC8(uint8_t &crc) FORCE_INLINE { crc = 0x00; }
	static void CalcCRC8(uint8_t &crc, uint8_t byte);

	inline Uart * GetUartResp() FORCE_INLINE { return putcResp_m; }
	inline Uart * GetUartFwd() FORCE_INLINE { return putcFwd_m; }

protected:

	BmsComms *comms_m;
	Uart *putcResp_m, *putcFwd_m;
	processMsg_t processor_m;
	uint8_t rxCrc_m;
	uint8_t pktId_m;
	unsigned rxBuffLen_m;
	unsigned rxBuffIdx_m;
	unsigned txId_m;
	unsigned *rxBuff_m;

	void SendPacket(Uart *putc_m, msgContext_t *msg, uint8_t *data, unsigned len);
	bool ProcessPacket(msgContext_t *msg, unsigned rxDataLen);

	inline void putEsc(Uart *putc_m, uint8_t c) FORCE_INLINE
	{
#if 0
		if (putc_m)
			putc_m(c);
#else
		putc_m->putc(c);
#endif
	}
	void putc(Uart *putc_m, uint8_t c);
};


class BmsSlave : public BmsComms
{
public:
	inline BmsSlave(Uart *putcRx, Uart *putcTx, BmsProc::processMsg_t processor, unsigned nodeTypeID, unsigned *rxBuff, unsigned rxBuffLen, unsigned *txBuff, unsigned txBuffLen) FORCE_INLINE
		: BmsComms(nodeTypeID),
		rx_m(this, putcRx, putcTx, processor, rxBuff, rxBuffLen),
		tx_m(this, putcTx, putcRx, processor, txBuff, txBuffLen)
	{ }

	inline void RxDecode(uint8_t c) FORCE_INLINE { rx_m.PacketDecode(c); }
	inline void TxDecode(uint8_t c) FORCE_INLINE { tx_m.PacketDecode(c); }

	inline uint8_t RxSendCmd(BmsProc::CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen) FORCE_INLINE
	{
		return rx_m.SendCmd(command, destID, txData, txLen);
	}
	// Unsolicited notification upstream: nothing ever acknowledges it, so don't leave
	// the sender marked busy (bug B2: that blocked every event after the first).
	inline uint8_t RxSendNotify(BmsProc::CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen) FORCE_INLINE
	{
		uint8_t id = rx_m.SendCmd(command, destID, txData, txLen);
		rx_m.ResetMaster();
		return id;
	}
	inline bool RxIdle() FORCE_INLINE { return rx_m.RxIdle(); }
	inline uint8_t TxSendCmd(BmsProc::CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen) FORCE_INLINE
	{
		return tx_m.SendCmd(command, destID, txData, txLen);
	}

protected:
	BmsProc rx_m, tx_m;
};

class BmsMaster : public BmsComms
{
public:
	inline BmsMaster(Uart *putc, BmsProc::processMsg_t processor, unsigned nodeTypeID, unsigned *rxBuff, unsigned rxBuffLen) FORCE_INLINE
		: BmsComms(nodeTypeID),
		tx_m(this, putc, 0, processor, rxBuff, rxBuffLen)
	{ }

	inline void TxDecode(uint8_t c) FORCE_INLINE { tx_m.PacketDecode(c); }

	inline uint8_t SendCmd(BmsProc::CMDS command, uint8_t destID, uint8_t *txData, unsigned txLen) FORCE_INLINE
	{
		return tx_m.SendCmd(command, destID, txData, txLen);
	}

	inline bool Busy() FORCE_INLINE { return tx_m.MasterBusy(); }
	inline uint8_t ProcID() FORCE_INLINE { return tx_m.MasterProcID(); }
	inline void Reset() FORCE_INLINE { tx_m.ResetMaster(); }

protected:
	BmsProc tx_m;
};





#endif // _H_BMS_COMMS_


