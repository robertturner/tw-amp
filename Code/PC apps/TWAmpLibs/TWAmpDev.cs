using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.Bms;
using System.Threading;
using System.Threading.Tasks;

namespace TWAmpLibs
{
    public class TWAmpDev : DevProcBase
    {

        public enum Devs : byte
        {
            TYPE_TWAMP = 0x09,
        };

        public enum TWAMP_CMDS : byte
        {
            CMDS_GET_INCREMENTING_VAL = BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS + 0x10,
            CMDS_SET_INCREMENTING_VAL,
            CMDS_GET_USER_DATA,
            CMDS_GET_PARAM,
            CMDS_SET_PARAM,
            CMDS_GET_NUM_PARAMS,
            CMDS_GET_VAR,
            CMDS_GET_NUM_VARS,
            CMDS_I2C_TRANSFER,
            CMDS_CLEAR_ERRORS,
            CMDS_FORCE_IO,
            CMDS_FORCE_UI_EVENT,
            CMDS_UPDATE_EVENT
        };

        public TWAmpDev()
        {
        }

        private class TWAmpProcDev : BmsProc.DevType
        {
            public TWAmpDev Parent { get; protected set; }
            public TWAmpProcDev(TWAmpDev parent, string name, byte id, BmsProc.CmdHandler cmdCallback, BmsProc.UnexpectedCmdHandler unexpectedHandler, BmsProc.FailedCmdHandler failedCallback)
                : base(name, id, cmdCallback, unexpectedHandler, failedCallback)
            { Parent = parent; }
        }

#if false
        protected BmsProc.Cmd[] _cmds = null;
        protected BmsProc.Cmd[] Cmds
        {
            get
            {
                if (_cmds == null)
                {
                    List<BmsProc.Cmd> cmdList = new List<BmsProc.Cmd>(Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)).Length);
                    foreach (TWAmpDev.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)))
                    {
                        cmdList.Add(ToCmd(cmd));
                    }
                    cmdList.Add(new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT));
                    cmdList.Add(new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_FAIL.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_FAIL));
                    _cmds = cmdList.ToArray();
                }
                return _cmds;
            }
        }
#endif

        public static BmsProc.Cmd ToCmd(TWAmpDev.TWAMP_CMDS cmd)
        {
            return new BmsProc.Cmd(cmd.ToString(), (byte)cmd);
        }

        public BmsProc.DevType Dev
        {
            get
            {
                TWAmpProcDev dev = new TWAmpProcDev(this, TWAmpDev.Devs.TYPE_TWAMP.ToString(), (byte)TWAmpDev.Devs.TYPE_TWAMP, cmdHandler, unexpectedCmdHandler, failedCmdHandler);
                foreach (TWAmpDev.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)))
                {
                    dev.Cmds.Add((byte)cmd, new BmsProc.Cmd(cmd.ToString(), (byte)cmd));
                }
                dev.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT, new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT));
                dev.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_FAIL, new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_FAIL.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_FAIL));
                return dev;
            }
        }



        #region Cmd Process

        protected override CmdEventArgs finishedCmdProcess(CmdBase origCmd, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, CmdEventArgs args)
        {
            if (sentItem == null)
            {
                // Probably an event

                return null;
            }
            else
            {
                CmdRespState r = args.RespState;
                switch ((TWAMP_CMDS)sentItem.Cmd.CmdID)
                {
                    case TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL:
                        {
                            byte v = 0;
                            if (r == CmdRespState.Successful)
                            {
                                if (sentItem.TxData != null && sentItem.TxData.Length > 0)
                                    r = CmdRespState.SentDataNotRecognised;
                                else if ((rxData == null) || (rxData.Length != 1))
                                    r = CmdRespState.ResponseNotRecognised;
                                else
                                    v = rxData[0];
                            }

                            return new GetIncCmdEventArgs(args, r, v);
                        }

                    case TWAMP_CMDS.CMDS_GET_NUM_PARAMS:
                    case TWAMP_CMDS.CMDS_GET_NUM_VARS:
                        {
                            UInt16 num = 0;
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null && sentItem.TxData.Length > 0))
                                    r = CmdRespState.SentDataNotRecognised;
                                else if (rxData != null && rxData.Length == 2)
                                    num = BmsMaster.bytesToShort(rxData);
                                else
                                    r = CmdRespState.ResponseNotRecognised;
                            }

                            return new GetNumParamVarsArgs(args, r, num);
                        }

                    case TWAMP_CMDS.CMDS_GET_PARAM:
                    case TWAMP_CMDS.CMDS_GET_VAR:
                        {
                            Int16 tmp = -1;
                            UInt16 sentIdx = (UInt16)tmp;
                            float v = 0;
                            BmsProc.ParamTypes type = (BmsProc.ParamTypes)0;
                            if (r == CmdRespState.Successful)
                            {
                                if (sentItem.TxData != null && sentItem.TxData.Length == 2)
                                {
                                    sentIdx = BmsMaster.bytesToShort(sentItem.TxData);
                                    if (rxData != null && rxData.Length == 8 &&
                                        sentItem.TxData != null && sentItem.TxData.Length == 2)
                                    {
                                        Int32 val = (Int32)BmsMaster.bytesToWord(rxData);
                                        UInt16 valIdx = BmsMaster.bytesToShort(rxData.SubArray(4, 2));
                                        type = (BmsProc.ParamTypes)(BmsMaster.bytesToShort(rxData.SubArray(6, 2)));
                                        if ((int)type <= 32)
                                            v = (float)val / (1L << ((int)type));
                                        else
                                            v = (float)val;
                                        if (sentIdx != valIdx)
                                            r = CmdRespState.ResponseNotRecognised;
                                    }
                                    else
                                        r = CmdRespState.ResponseNotRecognised;
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }

                            return new GetParamVarArgs(args, r, sentIdx, v, type);
                        }

                    case TWAMP_CMDS.CMDS_SET_PARAM:
                        {
                            Int32 sentVal = 0;
                            Int16 tmp = -1;
                            UInt16 sentIdx = (UInt16)tmp;
                            if (r == CmdRespState.Successful)
                            {
                                if (sentItem.TxData != null && sentItem.TxData.Length == 6)
                                {
                                    sentVal = (Int32)BmsMaster.bytesToWord(sentItem.TxData);
                                    sentIdx = BmsMaster.bytesToShort(sentItem.TxData.SubArray(4, 2));
                                    if (rxData != null && rxData.Length != 0)
                                        r = CmdRespState.ResponseNotRecognised;
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }

                            return new SetParamArgs(args, r, sentIdx, sentVal);
                        }

                    case TWAMP_CMDS.CMDS_CLEAR_ERRORS:
                        {
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null && sentItem.TxData.Length > 0))
                                    r = CmdRespState.SentDataNotRecognised;
                                else if (rxData != null || rxData.Length > 0)
                                    r = CmdRespState.ResponseNotRecognised;
                            }
                            return new CmdEventArgs(args, r);
                        }

                    case TWAMP_CMDS.CMDS_I2C_TRANSFER:
                        {
                            byte devAddress = 0;
                            byte[] txData = null;
                            byte[] txRxData = null;
                            I2CTransferArgs.I2CDevStatus devStatus = (I2CTransferArgs.I2CDevStatus)0;
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null) &&
                                    (sentItem.TxData.Length >= 3) &&
                                    (sentItem.TxData.Length == (3 + sentItem.TxData[1])))
                                {
                                    devAddress = sentItem.TxData[0];
                                    txData = sentItem.TxData.SubArray(3, sentItem.TxData.Length - 3);
                                    int expectedRx = sentItem.TxData[2];
                                    if (rxData == null || rxData.Length != (expectedRx + 1))
                                        r = CmdRespState.ResponseNotRecognised;
                                    else
                                    {
                                        txRxData = rxData.SubArray(1, rxData.Length - 1);
                                        devStatus = (I2CTransferArgs.I2CDevStatus)rxData[0];
                                    }
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }
                            return new I2CTransferArgs(args, r, devAddress, txData, txRxData, devStatus);
                        }

                    case TWAMP_CMDS.CMDS_GET_USER_DATA:
                        {
                            UInt32 val = 0;
                            UInt16 addr = 0;
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null) &&
                                    (sentItem.TxData.Length == 2))
                                {
                                    addr = BmsMaster.bytesToShort(sentItem.TxData);
                                    if (rxData == null || rxData.Length != 4)
                                        r = CmdRespState.ResponseNotRecognised;
                                    else
                                        val = BmsMaster.bytesToWord(rxData);
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }
                            return new GetUserDataArgs(args, r, addr, val);
                        }

                    case TWAMP_CMDS.CMDS_FORCE_UI_EVENT:
                        {
                            byte sentEvents = 0;
                            byte eventsPending = 0;
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null) && (sentItem.TxData.Length == 1))
                                {
                                    sentEvents = sentItem.TxData[0];
                                    if (rxData == null || rxData.Length != 1)
                                        r = CmdRespState.ResponseNotRecognised;
                                    else
                                        eventsPending = rxData[0];
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }
                            return new ForceUIEventArgs(args, r, sentEvents, eventsPending);
                        }

                    case TWAMP_CMDS.CMDS_UPDATE_EVENT:
                        {
                            UInt16 feedbacksSent = 0;
                            UInt16 eventRate = 0;
                            UInt16 allFeedbacks = 0;
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData == null) || (sentItem.TxData.Length == 0) ||
                                    (sentItem.TxData.Length == 4))
                                {
                                    if (rxData == null || rxData.Length != 4)
                                        r = CmdRespState.ResponseNotRecognised;
                                    else
                                    {
                                        allFeedbacks = BmsMaster.bytesToShort(rxData);
                                        eventRate = BmsMaster.bytesToShort(rxData.SubArray(2, 2));
                                        if ((sentItem.TxData != null) && (sentItem.TxData.Length == 4))
                                        {
                                            feedbacksSent = BmsMaster.bytesToShort(sentItem.TxData);
                                            UInt16 eventRateSent = BmsMaster.bytesToShort(sentItem.TxData.SubArray(2, 2));
                                            if (eventRateSent != eventRate)
                                                r = CmdRespState.ResponseNotRecognised;
                                        }
                                    }
                                }
                                else
                                    r = CmdRespState.SentDataNotRecognised;
                            }
                            return new UpdateEventsArgs(args, r, feedbacksSent, eventRate, allFeedbacks);
                        }

                    default:
                        return null;
                }
            }
        }

        public static Int32 SetParamScale(float val, BmsProc.ParamTypes type)
        {
            if ((int)type <= 32)
                return (Int32)(val * (1L << ((int)type)));
            else
                return (Int32)val;
        }

        #endregion

        #region Cmds

        public class CmdGetIncrementingVal : CmdBase
        {
            public CmdGetIncrementingVal(object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL))
            { State = state; }
        }

        public class GetIncCmdEventArgs : CmdEventArgs
        {
            public byte Val { get; protected set; }
            public GetIncCmdEventArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public GetIncCmdEventArgs(CmdEventArgs args, CmdRespState newRespState, byte val)
                : base(args, newRespState)
            { Val = val; }
        }

        public class CmdGetNumParams : CmdBase
        {
            public CmdGetNumParams(object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_PARAMS))
            { State = state; }
        }
        public class CmdGetNumVars : CmdBase
        {
            public CmdGetNumVars(object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_VARS))
            { State = state; }
        }

        public class GetNumParamVarsArgs : CmdEventArgs
        {
            public UInt16 Num { get; protected set; }
            public GetNumParamVarsArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public GetNumParamVarsArgs(CmdEventArgs args, CmdRespState newRespState, UInt16 num)
                : base(args, newRespState)
            { Num = num; }
        }

        public class CmdGetParam : CmdBase
        {
            public UInt16 Index { get; protected set; }
            public CmdGetParam(UInt16 index, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_PARAM))
            { Index = index; State = state; }
            public override byte[] TxPacketData { get { return BmsMaster.shortToBytes(Index); } }
        }
        public class CmdGetVar : CmdBase
        {
            public UInt16 Index { get; protected set; }
            public CmdGetVar(UInt16 index, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_VAR))
            { Index = index; State = state; }
            public override byte[] TxPacketData { get { return BmsMaster.shortToBytes(Index); } }
        }

        public class GetParamVarArgs : CmdEventArgs
        {
            public UInt16 Index { get; protected set; }
            public float Val { get; protected set; }
            public BmsProc.ParamTypes Type { get; protected set; }
            public GetParamVarArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public GetParamVarArgs(CmdEventArgs args, CmdRespState newRespState, UInt16 index, float val, BmsProc.ParamTypes type)
                : base(args, newRespState)
            { Index = index; Val = val; Type = type; }
        }

        public class CmdSetParam : CmdBase
        {
            public UInt16 Index { get; protected set; }
            public Int32 Val { get; protected set; }
            public CmdSetParam(UInt16 index, Int32 val, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_SET_PARAM))
            { Index = index; Val = val; State = state; }
            public override byte[] TxPacketData 
            { 
                get 
                {
                    byte[] data = BmsMaster.wordToBytes((UInt32)Val);
                    return data.Concat(BmsMaster.shortToBytes(Index)).ToArray();
                } 
            }
        }

        public class SetParamArgs : CmdEventArgs
        {
            public UInt16 Index { get; protected set; }
            public float Val { get; protected set; }
            public SetParamArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public SetParamArgs(CmdEventArgs args, CmdRespState newRespState, UInt16 index, float val)
                : base(args, newRespState)
            { Index = index; Val = val; }
        }

        public class CmdClearErrors : CmdBase
        {
            public CmdClearErrors(object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_CLEAR_ERRORS))
            { State = state; }
        }

        public class CmdI2CTransfer : CmdBase
        {
            public byte DevAddress { get; protected set; }
            public byte[] TxData { get; protected set; }
            public byte NumRxData { get; protected set; }
            public CmdI2CTransfer(byte devAddress, byte[] txData, byte numRxData, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_I2C_TRANSFER))
            { DevAddress = devAddress; TxData = txData; NumRxData = numRxData; State = state; }
            public override byte[] TxPacketData
            {
                get
                {
                    List<byte> tx = new List<byte>(TxData.Length + 2);
                    tx.Add(DevAddress);
                    tx.Add((byte)TxData.Length);
                    tx.Add(NumRxData);
                    tx.AddRange(TxData);
                    return tx.ToArray();
                }
            }
        }

        public class I2CTransferArgs : CmdEventArgs
        {
            public byte DevAddress { get; protected set; }
            public byte[] TxData { get; protected set; }
            public byte[] RxData { get; protected set; }
            public I2CDevStatus DevStatus { get; protected set; }
            public I2CTransferArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public I2CTransferArgs(CmdEventArgs args, CmdRespState newRespState, byte devAddress, byte[] txData, byte[] rxData, I2CDevStatus devStatus)
                : base(args, newRespState)
            { DevAddress = devAddress; TxData = txData; RxData = rxData; DevStatus = devStatus; }

            public enum I2CDevStatus : byte
            {
                NotRunning = 0,
                Busy = 1,
                NotInitialised = 2,
                BusTimeout = 3,
                ArbitrationLoss = 4,
                BusError = 5,
                NoAck = 6,
                InvalidArgs = 7
            };
        }

        public class CmdGetUserData : CmdBase
        {
            public UInt16 Addr { get; protected set; }
            public CmdGetUserData(UInt16 addr, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_GET_USER_DATA))
            { Addr = addr; State = state; }
            public override byte[] TxPacketData
            {
                get
                {
                    return BmsMaster.shortToBytes(Addr);
                }
            }
        }

        public class GetUserDataArgs : CmdEventArgs
        {
            public UInt16 Addr { get; protected set; }
            public UInt32 Data { get; protected set; }
            public GetUserDataArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public GetUserDataArgs(CmdEventArgs args, CmdRespState newRespState, UInt16 addr, UInt32 data)
                : base(args, newRespState)
            { Addr = addr; Data = data; }
        }

        public class CmdUpdateEventArgs : CmdBase
        {
            public UInt16 Feedbacks { get; protected set; }
            public UInt16 EventRate { get; protected set; }
            protected bool _updateFeedbacks = true;
            public CmdUpdateEventArgs(UInt16 feedbacks, UInt16 eventRate, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_UPDATE_EVENT))
            { Feedbacks = feedbacks; EventRate = eventRate; State = state; }
            public CmdUpdateEventArgs(object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_UPDATE_EVENT))
            { _updateFeedbacks = false; State = state; }
            public override byte[] TxPacketData
            {
                get
                {
                    if (!_updateFeedbacks)
                        return null;
                    byte[] data = BmsMaster.shortToBytes(Feedbacks);
                    return data.Concat(BmsMaster.shortToBytes(EventRate)).ToArray();
                }
            }
        }

        public class UpdateEventsArgs : CmdEventArgs
        {
            public UInt16 FeedbacksSent { get; protected set; }
            public UInt16 EventRate { get; protected set; }
            public UInt16 AllFeedbacks { get; protected set; }
            public UpdateEventsArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public UpdateEventsArgs(CmdEventArgs args, CmdRespState newRespState, UInt16 feedbacksSent, UInt16 eventRate, UInt16 allFeedbacks)
                : base(args, newRespState)
            { FeedbacksSent = feedbacksSent; EventRate = eventRate; AllFeedbacks = allFeedbacks; }
        }

        public class CmdForceUIEvent : CmdBase
        {
            public byte Events { get; protected set; }
            public CmdForceUIEvent(byte events, object state)
                : base(ToCmd(TWAMP_CMDS.CMDS_FORCE_UI_EVENT))
            { Events = events; State = state; }
            public override byte[] TxPacketData
            {
                get
                {
                    return new byte[] { Events };
                }
            }
        }

        public class ForceUIEventArgs : CmdEventArgs
        {
            public byte SentEvents { get; protected set; }
            public byte EventsPending { get; protected set; }
            public ForceUIEventArgs()
                : base(null, CmdRespState.UnableToSend)
            { }
            public ForceUIEventArgs(CmdEventArgs args, CmdRespState newRespState, byte sentEvents, byte eventsPending)
                : base(args, newRespState)
            { SentEvents = sentEvents; EventsPending = eventsPending; }
        }


        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetIncCmdEventArgs> callback)
        {
            return SendCmd(new CmdGetIncrementingVal(state), destNode, forward, callback);
        }

        public bool SendGetNumParams(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetNumParamVarsArgs> callback)
        {
            return SendCmd(new CmdGetNumParams(state), destNode, forward, callback);
        }

        public bool SendGetParam(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetParamVarArgs> callback, UInt16 index)
        {
            return SendCmd(new CmdGetParam(index, state), destNode, forward, callback);
        }

        public bool SendSetParam(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<SetParamArgs> callback, UInt16 index, Int32 val)
        {
            return SendCmd(new CmdSetParam(index, val, state), destNode, forward, callback);
        }

        public bool SendGetNumVars(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetNumParamVarsArgs> callback)
        {
            return SendCmd(new CmdGetNumVars(state), destNode, forward, callback);
        }

        public bool SendGetVar(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetParamVarArgs> callback, UInt16 index)
        {
            return SendCmd(new CmdGetVar(index, state), destNode, forward, callback);
        }

        public bool SendClearErrors(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<CmdEventArgs> callback)
        {
            return SendCmd(new CmdClearErrors(state), destNode, forward, callback);
        }

        public bool SendI2CTransfer(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<I2CTransferArgs> callback, byte devAddress, byte[] txData, byte numRxData)
        {
            return SendCmd(new CmdI2CTransfer(devAddress, txData, numRxData, state), destNode, forward, callback);
        }

        public bool SendGetUserData(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<GetUserDataArgs> callback, UInt16 addr)
        {
            return SendCmd(new CmdGetUserData(addr, state), destNode, forward, callback);
        }

        public bool SendForceUIEvent(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<ForceUIEventArgs> callback, byte events)
        {
            return SendCmd(new CmdForceUIEvent(events, state), destNode, forward, callback);
        }

        public bool SendGetUpdateEvents(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<UpdateEventsArgs> callback)
        {
            return SendCmd(new CmdUpdateEventArgs(state), destNode, forward, callback);
        }

        public bool SendUpdateEvents(BmsProc.BmsNode destNode, bool forward, object state, CmdHandler<UpdateEventsArgs> callback, UInt16 feedbacks, UInt16 eventRate)
        {
            return SendCmd(new CmdUpdateEventArgs(feedbacks, eventRate, state), destNode, forward, callback);
        }

        #endregion

        #region Async Cmds

        public Task<GetIncCmdEventArgs> GetIncrementingValAsync(BmsProc.BmsNode destNode, bool forward)
        {
            return SendCmdAsync<GetIncCmdEventArgs>(new CmdGetIncrementingVal(this), destNode, forward);
        }

        public Task<GetNumParamVarsArgs> GetNumParamsAsync(BmsProc.BmsNode destNode, bool forward)
        {
            return SendCmdAsync<GetNumParamVarsArgs>(new CmdGetNumParams(this), destNode, forward);
        }

        public Task<GetParamVarArgs> GetParamAsync(BmsProc.BmsNode destNode, bool forward, UInt16 index)
        {
            return SendCmdAsync<GetParamVarArgs>(new CmdGetParam(index, this), destNode, forward);
        }

        public Task<SetParamArgs> SetParamAsync(BmsProc.BmsNode destNode, bool forward, UInt16 index, Int32 val)
        {
            return SendCmdAsync<SetParamArgs>(new CmdSetParam(index, val, this), destNode, forward);
        }

        public Task<GetNumParamVarsArgs> GetNumVarsAsync(BmsProc.BmsNode destNode, bool forward)
        {
            return SendCmdAsync<GetNumParamVarsArgs>(new CmdGetNumVars(this), destNode, forward);
        }

        public Task<GetParamVarArgs> GetVarAsync(BmsProc.BmsNode destNode, bool forward, UInt16 index)
        {
            return SendCmdAsync<GetParamVarArgs>(new CmdGetVar(index, this), destNode, forward);
        }

        public Task<CmdEventArgs> ClearErrorsAsync(BmsProc.BmsNode destNode, bool forward)
        {
            return SendCmdAsync<CmdEventArgs>(new CmdClearErrors(this), destNode, forward);
        }

        public Task<I2CTransferArgs> I2CTransferAsync(BmsProc.BmsNode destNode, bool forward, byte devAddress, byte[] txData, byte numRxData)
        {
            return SendCmdAsync<I2CTransferArgs>(new CmdI2CTransfer(devAddress, txData, numRxData, this), destNode, forward);
        }

        public Task<GetUserDataArgs> GetUserDataAsync(BmsProc.BmsNode destNode, bool forward, UInt16 addr)
        {
            return SendCmdAsync<GetUserDataArgs>(new CmdGetUserData(addr, this), destNode, forward);
        }

        public Task<ForceUIEventArgs> ForceUIEventAsync(BmsProc.BmsNode destNode, bool forward, byte events)
        {
            return SendCmdAsync<ForceUIEventArgs>(new CmdForceUIEvent(events, this), destNode, forward);
        }

        public Task<UpdateEventsArgs> GetUpdateEventsAsync(BmsProc.BmsNode destNode, bool forward)
        {
            return SendCmdAsync<UpdateEventsArgs>(new CmdUpdateEventArgs(this), destNode, forward);
        }

        public Task<UpdateEventsArgs> UpdateEventsAsync(BmsProc.BmsNode destNode, bool forward, UInt16 feedbacks, UInt16 eventRate)
        {
            return SendCmdAsync<UpdateEventsArgs>(new CmdUpdateEventArgs(feedbacks, eventRate, this), destNode, forward);
        }

        #endregion

    }
}
