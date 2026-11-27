using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;

namespace EVLibs.Bms
{
    public class BmsMaster : IDisposable
    {
        protected byte nodeTypeID_m, address_m = BMS_MASTER_ADDRESS, txId_m = 0, pktId_m = 0;
        protected ITransport _port;
        protected byte[] rxBuff_m;
        protected byte rxCrc_m = 0;
        protected int rxBuffIdx_m = 0;

        public enum EscChars : byte
        {
            ESC_ACK = 0x00,
            ESC_START = 0x7D, 
            ESC_END = 0x7E, 
            ESC_ESC = 0x7F
        }

        protected const int RX_IDX_START				= -1;
        protected const byte RX_IDX_DEST				= 0;
        protected const byte RX_IDX_SRC                 = 1;
        protected const byte RX_IDX_ID                  = 2;
        protected const byte RX_IDX_CMD					= 3;
        protected const byte RX_IDX_DATA				= 4;

        public const byte BMS_NO_ADDRESS = 0xFD;
        public const byte BMS_MASTER_ADDRESS = 0;

        public const byte BMS_BROADCAST = 0xFF;
        public const byte BMS_NEXT_NODE = 0xFE;

        public const byte ID_RESPONSE = 0x80;
        public const byte ID_MASK = 0x7F;

        public enum BaseCMDS : byte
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

            CMDS_FORWARD = 0x40,
            
            CMDS_SEND_ACK = 0x80,
	    };

        public enum FAIL_RESPONSES : byte
	    {
		    FAIL_UNKNOWN_CMD = 0x01,
		    FAIL_WRONG_USAGE = 0x02,
		    FAIL_OUT_OF_MEM = 0x03,
		    FAIL_ENUM_ADDRESS_FAIL = 0x04,
            FAIL_FUNCTION_DISABLED = 0x05,

            FAIL_TIMEOUT = 0x40
	    };

        public enum APP_STATE : byte
	    {
		    APP_APP = 0,
		    APP_BOOT
	    };

        [Flags]
        public enum ENUM_DEV_PROPS : byte
	    {
		    ENUM_SUPPORT_RETRY = 0x01
	    };


        public BmsMaster(ITransport port, ProcessMsgHandler callback, int rxBuffLen, byte nodeTypeID)
        {

            MsgCallback = callback;
            nodeTypeID_m = nodeTypeID;
            rxBuff_m = new byte[rxBuffLen];
            _port = port;
            port.DataReceivedCallback = rxHandler;
        }

        public void Dispose()
        {
            if (_port != null)
            {
                _port.DataReceivedCallback = null;
                _port = null;
            }
        }

        public delegate bool ProcessMsgHandler(BmsMaster master, byte dest, byte src, byte command, byte msgId, byte[] rxData);

        public ProcessMsgHandler MsgCallback;

        public byte SendCmd(byte command, byte destID, byte[] txData)
        {
	        if (txId_m != 0)
		        return 0;

	        if (++pktId_m >= ID_RESPONSE)
		        pktId_m = 1;
	        byte txId = txId_m = pktId_m;
            SendPacket(destID, command, txId, txData);
            //StartTimer();
            return txId;	
        }

        //public int RxTimeout;

        public static UInt32 bytesToWord(byte[] bytes)
        {
            if (bytes.Length < 4)
                throw new Exception("Data size incorrect!");
            UInt32 d = (uint)(bytes[0] << 0);
            d |= (uint)(bytes[1] << 8);
            d |= (uint)(bytes[2] << 16);
            d |= (uint)(bytes[3] << 24);
            return d; 
        }
        public static byte[] wordToBytes(UInt32 word)
        {
            byte[] dest = new byte[4];
            dest[0] = (byte)((word & 0x000000FF) >> 0);
            dest[1] = (byte)((word & 0x0000FF00) >> 8);
            dest[2] = (byte)((word & 0x00FF0000) >> 16);
            dest[3] = (byte)((word & 0xFF000000) >> 24);
            return dest;
        }

        public static UInt16 bytesToShort(byte[] bytes)
        {
            if (bytes.Length < 2)
                throw new Exception("Data size incorrect!");
            UInt16 d = (UInt16)(bytes[0] << 0);
            d |= (UInt16)(bytes[1] << 8);
            return d;
        }
        public static byte[] shortToBytes(UInt16 word)
        {
            byte[] dest = new byte[2];
            dest[0] = (byte)((word & 0x000000FF) >> 0);
            dest[1] = (byte)((word & 0x0000FF00) >> 8);
            return dest;
        }

        protected void AddByte(ref List<byte> buff, ref byte crc, ref int idx, byte data)
        {
            CalcCRC8(ref crc, data);
            if ((data >= (byte)EscChars.ESC_START) && (data <= (byte)EscChars.ESC_ESC))
            {
                buff.Add((byte)EscChars.ESC_ESC);
                data -= 0x70;
            }
            buff.Add(data);
        }

        protected void SendPacket(byte dest, byte cmd, byte id, byte[] data)
        {
            int idx = 0;
            List<byte> packet = new List<byte>(((data == null) ? 0 : data.Length) + 10);

            //_port.Send(new byte[] { (byte)EscChars.ESC_START });
            //System.Threading.Thread.Sleep(10);

            for (int i = 7; i > 0; --i)
            {
                packet.Add(0);
            }
            for (int i = 1; i > 0; --i)
            {
                packet.Add((byte)EscChars.ESC_START);
            }
            byte crc = InitCRC8();
            AddByte(ref packet, ref crc, ref idx, dest);
            AddByte(ref packet, ref crc, ref idx, this.address_m);
            AddByte(ref packet, ref crc, ref idx, id);
            AddByte(ref packet, ref crc, ref idx, cmd);
            if (data != null)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    AddByte(ref packet, ref crc, ref idx, data[i]);
                }
            }
            AddByte(ref packet, ref crc, ref idx, crc);
            packet.Add((byte)EscChars.ESC_END);
            _port.Send(packet.ToArray());
        }

        public bool Busy { get { return txId_m != 0; } }
        public byte ProcID { get { return txId_m; } }
        public void Reset() 
        { 
            txId_m = 0;
        }

        public void RxRespond(byte dest, byte cmd, byte id, byte[] data)
	    {
		    SendPacket(dest, (byte)(cmd | ID_RESPONSE), (byte)(id | ID_RESPONSE), data);
	    }

        public void RxForward(byte dest, byte cmd, byte id, byte[] data)
        {
            throw new Exception("Can't handle slave requests");
        }

        protected void rxHandler(byte[] data, int numBytes)
        {
            for (int i = 0; i < numBytes; i++)
                PacketDecode(data[i]);
        }

        protected void PacketDecode(byte c)
        {
            if (c == (byte)EscChars.ESC_START)
            {
                rxCrc_m = InitCRC8();
                rxBuff_m[0] = 0;
                rxBuffIdx_m = RX_IDX_START;
            }
            else if (rxBuffIdx_m != 0)
            {
                if ((byte)EscChars.ESC_END == c)
                {
                    rxBuffIdx_m--; // gets back to crc idx
                    if ((rxBuffIdx_m < RX_IDX_DATA) || (rxBuff_m[rxBuffIdx_m] != rxCrc_m))
                    {
                        // Corrupt packet. Ditch it
                    }
                    else
                    {
                        byte destAddress = rxBuff_m[RX_IDX_DEST];
                        byte srcAddress = rxBuff_m[RX_IDX_SRC];
                        rxBuff_m[rxBuffIdx_m] = 0; // clear the crc byte
                        byte cmd = rxBuff_m[RX_IDX_CMD];
                        byte id = rxBuff_m[RX_IDX_ID];
                        int dataLen = rxBuffIdx_m - RX_IDX_DATA;
                        byte[] rxData = new byte[dataLen];
                        Array.ConstrainedCopy(rxBuff_m, RX_IDX_DATA, rxData, 0, dataLen);
                        if ((cmd & (int)BmsMaster.BaseCMDS.CMDS_SEND_ACK) != 0)
                        {
                            _port.Send(new[] { (byte)EscChars.ESC_ACK });
                            cmd = (byte)(cmd & ~(int)BmsMaster.BaseCMDS.CMDS_SEND_ACK);
                        }

                        // Have all state reset by the time we start doing callbacks.
                        rxBuffIdx_m = 0;
                        Reset();

                        bool handled = ProcessPacket(destAddress, srcAddress, cmd, id, rxData, dataLen);
                        if (!MsgCallback(this, destAddress, srcAddress, cmd, id, rxData) && !handled)
                        {
                            if (destAddress != BMS_BROADCAST)
                            {
                                // Was a response to us but we didn't do anything with it so just ditch it.
                                if (address_m == BMS_MASTER_ADDRESS)
                                {
                                    // We're end of the chain so ditch
                                }
                                else // we're a slave
                                {
                                    if ((ID_RESPONSE & id) == 0) // not a response
                                    {
                                        // Command wasn't processed as it wasn't known
                                        byte r = (byte)FAIL_RESPONSES.FAIL_UNKNOWN_CMD;
                                        RxRespond(BMS_MASTER_ADDRESS, (byte)BaseCMDS.CMDS_FAIL, id, new byte[] { r });
                                    }
                                }
                            }
                            else // broadcast
                            {
                                if (address_m == BMS_MASTER_ADDRESS)
                                {
                                    // We're end of the chain so ditch
                                }
                                else // we're a slave
                                {
                                    // Pass through broadcast responses as we've caught them
                                    RxForward(destAddress, cmd, id, rxData);
                                }
                            }
                        }
                    }
                    return;
                } // ESC_END

                if (rxBuffIdx_m == RX_IDX_START)
                    rxBuffIdx_m = 0;

                if ((byte)EscChars.ESC_ESC == c)
                {
                    rxBuff_m[rxBuffIdx_m] = (byte)EscChars.ESC_ESC;
                    if (rxBuffIdx_m == 0) // have to make non-zero again
                        rxBuffIdx_m = RX_IDX_START;
                    // don't increment idx
                    return;
                }
                if ((byte)EscChars.ESC_ESC == rxBuff_m[rxBuffIdx_m])
                {
                    c += 0x70;
                }

                rxBuff_m[rxBuffIdx_m] = c;
                if (0 == rxBuffIdx_m)
                {
                    ++rxBuffIdx_m;
                }
                else
                {
                    CalcCRC8(ref rxCrc_m, rxBuff_m[rxBuffIdx_m - 1]);
                    ++rxBuffIdx_m;
                    if (rxBuffIdx_m >= rxBuff_m.Length)
                    {
                        // run out of room!!!
                        rxBuffIdx_m = 0;
                        throw new Exception("Out of room in buffer!");
                    }
                }
                rxBuff_m[rxBuffIdx_m] = 0;
            }
        }

        protected bool ProcessPacket(byte dest, byte src, byte command, byte msgId, byte[] rxData, int rxDataLen)
        {
	        // Check if it's a response or not, and if we're master or not
	        // Check if destined for us, broadcast or next_node
	        bool handled = false;
	        if (address_m == BMS_MASTER_ADDRESS)
	        {

	        }
	        else // we're a slave
	        {
                if ((msgId & ID_RESPONSE) != 0)
		        {

		        }
		        else // not a response
		        {
			        handled = true;
			        switch ((BaseCMDS)(command))
			        {
			        case BaseCMDS.CMDS_ENUM_NEXT_ADDRESS:
				        if (dest == BMS_BROADCAST)
				        {
					        // Don't do anything with broadcast
				        }
				        else if ((dest != BMS_NEXT_NODE) || (rxDataLen < 2))
				        {
					        byte r = (byte)FAIL_RESPONSES.FAIL_WRONG_USAGE;
                            RxRespond(BMS_MASTER_ADDRESS, (byte)BaseCMDS.CMDS_FAIL, msgId, new byte[] { r });
				        }
				        else
				        {
					        // If (data[1] <= our address) then reply with error
					        // Else if (data[0] == 0) then we set our dev address to be data[1]
					        // Else if (data[0] == our address) then send one up with data[0] == 0 (and data[1])
					        // Else send up

                            if ((address_m != BMS_NO_ADDRESS) && (rxData[1] <= address_m))
					        {
                                byte r = (byte)FAIL_RESPONSES.FAIL_ENUM_ADDRESS_FAIL;
                                RxRespond(BMS_MASTER_ADDRESS, (byte)BaseCMDS.CMDS_FAIL, msgId, new byte[] { r });
					        }
					        else if (rxData[0] == 0)
					        {
						        address_m = rxData[1];
                                RxRespond(BMS_MASTER_ADDRESS, command, msgId, new byte[] { nodeTypeID_m });
					        }
                            else if (rxData[0] == address_m)
					        {
						        RxForward(BMS_NEXT_NODE, command, msgId, new byte[] { 0, rxData[1] });
						        rxData[0] = address_m;
					        }
					        else
					        {
						        RxForward(BMS_NEXT_NODE, command, msgId, new byte[] { rxData[0], rxData[1] });
					        }
				        }
				        break;
                    case BaseCMDS.CMDS_RESET_ADDRESS:
				        if ((dest == BMS_NEXT_NODE) || (rxDataLen != 0))
				        {
                            byte r = (byte)FAIL_RESPONSES.FAIL_WRONG_USAGE;
                            RxRespond(BMS_MASTER_ADDRESS, (byte)BaseCMDS.CMDS_FAIL, msgId, new byte[] { r });
				        }
				        else
				        {
                            address_m = BMS_NO_ADDRESS;
					        if (BMS_BROADCAST != dest)
					        {
						        RxRespond(BMS_MASTER_ADDRESS, command, msgId, null);
					        }
				        }
				        break;
                    case BaseCMDS.CMDS_PROG_BOOTLOADER:
                    case BaseCMDS.CMDS_PROG_APP:
			        default:
				        handled = false;
				        break;
			        }
		        }
	        }
	        return handled;
        }

        protected static byte InitCRC8()
        {
            return 0;
        }

        protected static void CalcCRC8(ref byte crc, byte data)
        {
            crc = (byte)(crc ^ data);
            for (byte i = 0; i < 8; i++)
            {
                if ((crc & 0x01) != 0)
                    crc = (byte)((crc >> 1) ^ 0x8C);
                else
                    crc >>= 1;
            }
        }

        public static UInt32 InitCRC32() { return 0xFFFFFFFF; }

        public static void CalcCRC32(ref UInt32 crc, byte data)
        {
            crc = crc ^ data;            /* Fetch byte from memory, XOR into CRC */
            for (uint i = 0; i < 8; i++)             /* Prepare to rotate 8 bits */
            {
                if ((crc & 1) != 0)                  /* b0 is set... */
                    crc = (crc >> 1) ^ 0xEDB88320;    /* rotate and XOR with ZIP polynomic */
                else                          /* b0 is clear... */
                    crc >>= 1;                  /* just rotate */
            }                             /* Loop for 8 bits */
        }

        public static UInt32 CalcCRC32(byte[] data)
        {
            UInt32 crc = InitCRC32();
            foreach (byte b in data)
                CalcCRC32(ref crc, b);
            return crc;
        }
    }
}
