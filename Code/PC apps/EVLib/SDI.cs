using System;
using System.Collections.Generic;
using System.Text;
using EVLibs.Transports;

namespace EVLibs
{
    public abstract class SDI
    {
        protected IPacketTransport _transport;

        public SDI(IPacketTransport transport)
        {
            _transport = transport;
            if (_transport != null)
                _transport.PacketReceivedCallback = this.ProcessPacket;
        }

        public delegate void CmdResponseHandler(Status status, Commands command, object result);

        public const int MaxStringsRead = 3;
        public const int MaxValueRead = 25;

        public enum Status
        {
            Error = 0,
            Successful = 1,
            TimedOut,
            UnexpectResponseReceived,
            UnknownResponse,
            NotInitialised
        };

        public enum Commands : byte
        {
            WriteParams = 0x01,
            WriteParamsResponse = 0x81,
            ReadParams = 0x02,
            ReadParamsResponse = 0x82,
            SetFastRead = 0x03,
            SetFastReadResponse = 0x83,
            FastRead = 0x04,
            FastReadResponse = 0x84,
            ReadVars = 0x05,
            ReadVarsResponse = 0x85,
            ReadParamStrings = 0x06,
            ReadParamStringsResponse = 0x86,
            ReadVarStrings = 0x07,
            ReadVarStringsResponse = 0x87,
            RunCommand = 0x08,
		    RunCommandResponse = 0x88,
		    ReadCommandStrings = 0x09,
		    ReadCommandStringsResponse = 0x89,
            SetupAsyncFastRead = 0x0A,
            SetupAsyncFastReadResponse = 0x8A,

            AsycnFastRead = 0x0D,

            ForwardData = 0x0E,
            ForwardDataResponse = 0x8E,

            ReadConfig = 0x0F,
            ReadConfigResponse = 0x8F,

            NotInitialised = 0xFE,
            FailedResponse = 0xFF
        };

        public enum HardwareType : byte
        {
            Unknown = 0x00,
            DSPE = 0x01,
            AuxIo = 0x08,
            HwBoot = 0x80
        };

        public enum QTypes : short
        {
            Q0 = 0,
            Q1,
            Q2,
            Q3,
            Q4,
            Q5,
            Q6,
            Q7,
            Q8,
            Q9,
            Q10,
            Q11,
            Q12,
            Q13,
            Q14,
            Q15,
            Q16,

            Bool = 33,

            [Scaler(0.0015)] // Ltc6802 cell voltage scaler
            Ltc6802CellVoltage = 34,

            BatMonBalanceRes = 35,

            [Scaler(0.0015)] // Ltc6802 temperature scaler
            Ltc6802Temp = 36,

            [Scaler(1)] // NOT CORRECT!!!
            BatMonPackVoltage = 37,
        };

        public struct BatMonBalanceParam
        {
            public UInt16 CellAddress;
            public bool ResistorEnabled;
            public BatMonBalanceParam(UInt16 address, bool resistorEnabled) { CellAddress = address; ResistorEnabled = resistorEnabled; }
        }

        public struct BatMonCellVoltage
        {
            public UInt16 CellAddress;
            public float CellVoltage;
        }

        public struct BatMonBatteryTemperature
        {
            public enum TemperatureIds : byte
            {
                Temp1 = 0,
                Temp2,
                InternalTemp
            }
            public TemperatureIds TemperatureId;
            public byte DeviceIndex;
            public float Temperature;
        }

        public class ScalerAttribute : Attribute
        {
            private readonly double _scaler;
            public ScalerAttribute(double scaler) { _scaler = scaler; }
            public double Scaler { get { return _scaler; } }
        }

        public virtual void Dispose()
        {
            if (_transport != null)
            {
                _transport.PacketReceivedCallback = null;
                _transport = null;
            }
        }

        public IPacketTransport Transport
        {
            get { return _transport; }
        }

        protected abstract void ProcessPacket(UInt16[] packet);

        public class LogMessage
        {
            public enum Status
            {
                StartJob,
                EndJob,
                JobNotFound,
                JobTimeout,
            }

            internal LogMessage(Commands command, Status status, byte messageId, string message, int txDataLen, int rxDataLen)
            { MessageStatus = status; Command = command; Message = message; MsgIndex = messageId; TxDataLen = txDataLen; RxDataLen = rxDataLen; TimeStamp = DateTime.Now; }

            public Status MessageStatus { get; internal set; }
            public Commands Command { get; internal set; }
            public string Message { get; internal set; }
            public byte MsgIndex { get; internal set; }
            public int TxDataLen { get; internal set; }
            public int RxDataLen { get; internal set; }
            public DateTime TimeStamp { get; internal set; }

            public override string ToString()
            {
                return TimeStamp.ToShortTimeString() + " Id: " + MsgIndex.ToString() + ", Cmd: " + Command.ToString() + ", Status: " + MessageStatus.ToString() + ", Tx: " + TxDataLen.ToString() + ", Rx: " + RxDataLen.ToString() + ", Msg: " + Message;
            }
        }

        public delegate void LogHandler(SDI sender, LogMessage message);

        public event LogHandler LogEvent;

        protected void SendLogMessage(LogMessage message)
        {
            if (LogEvent != null)
                LogEvent.BeginInvoke(this, message, null, null);
        }
    }

    public static class ExtensionMethods
    {
        public static double QTypeScaler(this SDI.QTypes type)
        {
            Type t = type.GetType();
            System.Reflection.FieldInfo fieldInfo = t.GetField(type.ToString());
            SDI.ScalerAttribute[] attribs = fieldInfo.GetCustomAttributes(typeof(SDI.ScalerAttribute), false) as SDI.ScalerAttribute[];
            return (attribs.Length > 0) ? attribs[0].Scaler : 1;
        }

        public static SDI.BatMonBalanceParam BatMonBalanceRes(this SDI.QTypes type, UInt16 val)
        {
            SDI.BatMonBalanceParam res;
            res.CellAddress = 0;
            res.ResistorEnabled = false;
            if (type.ToString() != SDI.QTypes.BatMonBalanceRes.ToString())
                return res;
            res.CellAddress = (UInt16)(val & 0x7FFF);
            res.ResistorEnabled = (val & 0x8000) != 0;
            return res;
        }
        public static UInt16 BatMonBalanceResToInt(this SDI.QTypes type, SDI.BatMonBalanceParam cell)
        {
            if (type.ToString() != SDI.QTypes.BatMonBalanceRes.ToString())
                return 0;
            return (UInt16)((cell.CellAddress & 0x7FFF) | (cell.ResistorEnabled ? 0x8000 : 0));
        }
    }
}
