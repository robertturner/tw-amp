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

        public BmsProc.Cmd ToCmd(TWAmpDev.TWAMP_CMDS cmd)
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

        public enum CmdRespState
        {
            Successful,
            IncorrectNodeType,
            UnableToSend,
            Timeout,
            ServerNoRecognise,
            ReceivedDiffCmd,
            SentDataNotRecognised,
            ResponseNotRecognised
        };

        protected override bool finishedCmdProcess(BmsProc.BmsNode node, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timeSpan, string sender, object callerState, Delegate callback)
        {
            if (sentItem == null)
            {
                // Probably an event



                return false;
            }
            else
            {
                bool handled = true;
                CmdRespState r = CmdRespState.Successful;
                if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_FAIL)
                    r = CmdRespState.ServerNoRecognise;
                else if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                    r = CmdRespState.Timeout;
                else if (sentItem.Cmd != receivedCmd)
                    r = CmdRespState.ReceivedDiffCmd;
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

                            GetIncrementingValHandler cb = callback as GetIncrementingValHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, v);
                            if (DoneGetIncrementingValue != null)
                                DoneGetIncrementingValue(r, callerState, sender, timeSpan, v);
                            handled = cb != null || DoneGetIncrementingValue != null;
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_PARAM:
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

                            GetParamVarHandler cb = callback as GetParamVarHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, sentIdx, v, type);
                            if (DoneGetParam != null)
                                DoneGetParam(r, callerState, sender, timeSpan, sentIdx, v, type);
                            handled = cb != null || DoneGetParam != null;
                        }
                        break;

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

                            SetParamHandler cb = callback as SetParamHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, sentIdx, sentVal);
                            if (DoneSetParam != null)
                                DoneSetParam(r, callerState, sender, timeSpan, sentIdx, sentVal);
                            handled = cb != null || DoneSetParam != null;
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_NUM_PARAMS:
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

                            GetNumParamVarHandler cb = callback as GetNumParamVarHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, num);
                            if (DoneGetNumParams != null)
                                DoneGetNumParams(r, callerState, sender, timeSpan, num);
                            handled = cb != null || DoneGetNumParams != null;
                        }
                        break;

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

                            GetParamVarHandler cb = callback as GetParamVarHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, sentIdx, v, type);
                            if (DoneGetVar != null)
                                DoneGetVar(r, callerState, sender, timeSpan, sentIdx, v, type);
                            handled = cb != null || DoneGetVar != null;
                        }
                        break;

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

                            GetNumParamVarHandler cb = callback as GetNumParamVarHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan, num);
                            if (DoneGetNumVars != null)
                                DoneGetNumVars(r, callerState, sender, timeSpan, num);
                            handled = cb != null || DoneGetNumVars != null;
                        }
                        break;

                    case TWAMP_CMDS.CMDS_CLEAR_ERRORS:
                        {
                            if (r == CmdRespState.Successful)
                            {
                                if ((sentItem.TxData != null && sentItem.TxData.Length > 0))
                                    r = CmdRespState.SentDataNotRecognised;
                                else if (rxData != null || rxData.Length > 0)
                                    r = CmdRespState.ResponseNotRecognised;
                            }
                            CmdSimpleHandler cb = callback as CmdSimpleHandler;
                            if (cb != null)
                                cb(r, callerState, sender, timeSpan);
                            if (DoneClearErrors != null)
                                DoneClearErrors(r, callerState, sender, timeSpan);
                            handled = cb != null || DoneClearErrors != null;
                        }
                        break;

                    default:
                        handled = false;
                        break;
                }
                return handled;
            }
        }

        public delegate void GetIncrementingValHandler(CmdRespState respState, object state, string sender, TimeSpan timespan, byte val);
        public event GetIncrementingValHandler DoneGetIncrementingValue;

        public delegate void CmdSimpleHandler(CmdRespState respState, object state, string sender, TimeSpan timespan);

        public delegate void GetParamVarHandler(CmdRespState respState, object state, string sender, TimeSpan timespan, UInt16 index, float val, BmsProc.ParamTypes type);
        public event GetParamVarHandler DoneGetParam;

        public delegate void GetNumParamVarHandler(CmdRespState respState, object state, string sender, TimeSpan timespan, UInt16 num);
        public event GetNumParamVarHandler DoneGetNumParams;

        public delegate void SetParamHandler(CmdRespState respState, object state, string sender, TimeSpan timespan, UInt16 index, Int32 val);
        public event SetParamHandler DoneSetParam;

        public event GetParamVarHandler DoneGetVar;
        public event GetNumParamVarHandler DoneGetNumVars;

        public event CmdSimpleHandler DoneClearErrors;

        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, GetIncrementingValHandler callback, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode, null, forward, state, callback);
        }

        public bool SentGetNumParams(BmsProc.BmsNode destNode, bool forward, GetNumParamVarHandler callback, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_PARAMS), destNode, null, forward, state, callback);
        }
        public bool SendGetParam(BmsProc.BmsNode destNode, bool forward, GetParamVarHandler callback, object state, UInt16 index)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_PARAM), destNode, BmsMaster.shortToBytes(index), forward, state, callback);
        }
        public bool SendSetParam(BmsProc.BmsNode destNode, bool forward, SetParamHandler callback, object state, UInt16 index, Int32 val)
        {
            byte[] data = BmsMaster.wordToBytes((UInt32)val);
            data = data.Concat(BmsMaster.shortToBytes(index)).ToArray();
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_SET_PARAM), destNode, data, forward, state, callback);
        }

        public bool SentGetNumVars(BmsProc.BmsNode destNode, bool forward, GetNumParamVarHandler callback, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_VARS), destNode, null, forward, state, callback);
        }
        public bool SendGetVar(BmsProc.BmsNode destNode, bool forward, GetParamVarHandler callback, object state, UInt16 index)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_VAR), destNode, BmsMaster.shortToBytes(index), forward, state, callback);
        }

        public bool SendClearErrors(BmsProc.BmsNode destNode, bool forward, CmdSimpleHandler callback, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_CLEAR_ERRORS), destNode, null, forward, state, callback);
        }


        #region Async API

        public class CommsRes
        {
            public bool Sent { get; protected set; }
            public string Sender { get; protected set; }
            public TWAmpDev.CmdRespState RespState { get; protected set; }
            public TimeSpan TimeSpan { get; protected set; }
            public CommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan)
            { Sent = sent; Sender = sender; RespState = respState; TimeSpan = timespan; }
            internal CommsRes(TWAmpDev.CmdRespState respState)
            { Sent = false; Sender = "Us"; RespState = respState; TimeSpan = new TimeSpan(0); }
            public static CommsRes FailedRes(TWAmpDev.CmdRespState respState) { return new CommsRes(respState); }
        }

        public class GetIncCommsRes : CommsRes
        {
            public byte Val { get; protected set; }
            public GetIncCommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan, byte val)
                : base(sent, sender, respState, timespan)
            { Val = val; }
            protected GetIncCommsRes(TWAmpDev.CmdRespState respState)
                : base(respState)
            { Val = 0; }
            public static GetIncCommsRes FailedRes(TWAmpDev.CmdRespState respState) { return new GetIncCommsRes(respState); }
        }

        public Task<GetIncCommsRes> GetIncrementingVal(BmsProc.BmsNode node, bool forward)
        {
            var t = new TaskCompletionSource<GetIncCommsRes>();
            if (node.Type.ID != (byte)Devs.TYPE_TWAMP)
                t.SetResult(GetIncCommsRes.FailedRes(CmdRespState.IncorrectNodeType));
            else
            {
                try
                {
                    if (!SendGetIncrementingVal(node, forward, (respState, callerState, sender, timespan, val) =>
                    {
                        t.TrySetResult(new GetIncCommsRes(true, sender, respState, timespan, val));
                    }, this))
                        t.SetResult(GetIncCommsRes.FailedRes(CmdRespState.UnableToSend));
                }
                catch (Exception e)
                {
                    t.SetException(e);
                }
            }
            return t.Task;
        }

        public class GetParamVarCommsRes : CommsRes
        {
            public UInt16 Index { get; protected set; }
            public float Val { get; protected set; }
            public BmsProc.ParamTypes Type { get; protected set; }
            public GetParamVarCommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan, UInt16 index, float val, BmsProc.ParamTypes type)
                : base(sent, sender, respState, timespan)
            { Index = index; Val = val; Type = type; }
            protected GetParamVarCommsRes(TWAmpDev.CmdRespState respState)
                : base(respState)
            { Index = 0; Val = 0; Type = BmsProc.ParamTypes.q0; }
            public static GetParamVarCommsRes FailedRes(TWAmpDev.CmdRespState respState) { return new GetParamVarCommsRes(respState); }
        }

        public Task<GetParamVarCommsRes> GetParam(BmsProc.BmsNode node, bool forward, UInt16 index)
        {
            var t = new TaskCompletionSource<GetParamVarCommsRes>();
            try
            {
                if (!SendGetParam(node, forward, (respState, callerState, sender, timespan, respIndex, val, type) =>
                {
                    t.TrySetResult(new GetParamVarCommsRes(true, sender, respState, timespan, respIndex, val, type));
                }, this, index))
                    t.SetResult(GetParamVarCommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public Task<CommsRes> SetParam(BmsProc.BmsNode node, bool forward, UInt16 index, Int32 val)
        {
            var t = new TaskCompletionSource<CommsRes>();
            try
            {
                if (!SendSetParam(node, forward, (respState, callerState, sender, timespan, respIndex, respVal) =>
                {
                    t.TrySetResult(new CommsRes(true, sender, respState, timespan));
                }, this, index, val))
                    t.SetResult(GetParamVarCommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public class GetNumParamVarCommsRes : CommsRes
        {
            public UInt16 Num { get; protected set; }
            public GetNumParamVarCommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan, UInt16 num)
                : base(sent, sender, respState, timespan)
            { Num = num; }
            protected GetNumParamVarCommsRes(TWAmpDev.CmdRespState respState)
                : base(respState)
            { Num = 0; }
            public static GetNumParamVarCommsRes FailedRes(TWAmpDev.CmdRespState respState) { return new GetNumParamVarCommsRes(respState); }
        }

        public Task<GetNumParamVarCommsRes> GetNumParams(BmsProc.BmsNode node, bool forward)
        {
            var t = new TaskCompletionSource<GetNumParamVarCommsRes>();
            try
            {
                if (!SentGetNumParams(node, forward, (respState, callerState, sender, timespan, num) =>
                {
                    t.TrySetResult(new GetNumParamVarCommsRes(true, sender, respState, timespan, num));
                }, this))
                    t.SetResult(GetNumParamVarCommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public Task<GetParamVarCommsRes> GetVar(BmsProc.BmsNode node, bool forward, UInt16 index)
        {
            var t = new TaskCompletionSource<GetParamVarCommsRes>();
            try
            {
                if (!SendGetVar(node, forward, (respState, callerState, sender, timespan, respIndex, val, type) =>
                {
                    t.TrySetResult(new GetParamVarCommsRes(true, sender, respState, timespan, respIndex, val, type));
                }, this, index))
                    t.SetResult(GetParamVarCommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public Task<GetNumParamVarCommsRes> GetNumVars(BmsProc.BmsNode node, bool forward)
        {
            var t = new TaskCompletionSource<GetNumParamVarCommsRes>();
            try
            {
                if (!SentGetNumVars(node, forward, (respState, callerState, sender, timespan, num) =>
                {
                    t.TrySetResult(new GetNumParamVarCommsRes(true, sender, respState, timespan, num));
                }, this))
                    t.SetResult(GetNumParamVarCommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public Task<CommsRes> ClearErros(BmsProc.BmsNode node, bool forward)
        {
            var t = new TaskCompletionSource<CommsRes>();
            try
            {
                if (!SendClearErrors(node, forward, (respState, callerState, sender, timespan) =>
                {
                    t.TrySetResult(new CommsRes(true, sender, respState, timespan));
                }, this))
                    t.SetResult(CommsRes.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }


        #endregion

    }
}
