using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.Bms;
using System.Threading;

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

#if true

        public enum CmdRespState
        {
            Successful,
            Timeout,
            ServerNoRecognise,
            ReceivedDiffCmd,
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
#if false
                if (sentItem.Cmd != receivedCmd) // What we got back wasn't what we sent!
                {
                    return false;
                }
#endif
                if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                {

                }
                bool handled = true;
                switch ((TWAMP_CMDS)sentItem.Cmd.CmdID)
                {
                    case TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL:
                        {
                            // Trying setting this to null!
                            GetIncrementingValHandler cb = callback as GetIncrementingValHandler;
                            if (cb == null)
                                return false;
                            if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                            {
                                cb(CmdRespState.Timeout, callerState, sender, timeSpan, 0);
                            }
                            else
                            {
                                CmdRespState r = CmdRespState.Successful;
                                byte v = 0;
                                if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_FAIL)
                                    r = CmdRespState.ServerNoRecognise;
                                else if (sentItem.Cmd != receivedCmd)
                                    r = CmdRespState.ReceivedDiffCmd;
                                else if ((rxData != null) &&
                                    (rxData.Length == 1))
                                    r = CmdRespState.ResponseNotRecognised;
                                else
                                    v = rxData[0];
                                cb(r, callerState, sender, timeSpan, v);

                            }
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

        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, GetIncrementingValHandler callback, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode, null, forward, state, callback);
        }

#else
        protected override bool finishedCmdProcess(BmsProc.BmsNode node, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timeSpan, string sender, object callerState)
        {
            if (sentItem == null)
            {
                // Probably an event



                return false;
            }
            else
            {
#if false
                if (sentItem.Cmd != receivedCmd) // What we got back wasn't what we sent!
                {
                    return false;
                }
#endif
                if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                {
                    if (CmdTimeout == null)
                        return false;
                    CmdTimeout((TWAMP_CMDS)sentItem.Cmd.CmdID, callerState, sender, timeSpan);
                    return true;
                }
                bool handled = true;
                switch ((TWAMP_CMDS)sentItem.Cmd.CmdID)
                {
                    case TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL:
                        {
                            if (DoneGetIncrementingValue == null)
                                return false;
                            bool successful = (sentItem.Cmd == receivedCmd) && (rxData != null) && (rxData.Length == 1);
                            if (!successful && receivedCmd.CmdID != (byte)BmsMaster.BaseCMDS.CMDS_FAIL)
                                return false;
                            DoneGetIncrementingValue(successful, callerState, sender, timeSpan, rxData[0]);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_PARAM:
                        {
                            if (DoneGetParam == null)
                                return false;
                            bool ok = false;
                            Int16 tmp = -1;
                            UInt16 sentIdx = (UInt16)tmp;
                            float v = 0;
                            BmsProc.ParamTypes type = (BmsProc.ParamTypes)0;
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
                                    if (sentIdx == valIdx)
                                        ok = true;
                                }
                            }
                            DoneGetParam(ok, callerState, sender, timeSpan, sentIdx, v, type);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_SET_PARAM:
                        {
                            if (DoneSetParam == null)
                                return false;
                            bool ok = false;
                            Int32 sentVal = 0;
                            Int16 tmp = -1;
                            UInt16 sentIdx = (UInt16)tmp;
                            if (sentItem.TxData != null && sentItem.TxData.Length == 6)
                            {
                                sentVal = (Int32)BmsMaster.bytesToWord(sentItem.TxData);
                                sentIdx = BmsMaster.bytesToShort(sentItem.TxData.SubArray(4, 2));
                                if (rxData == null || rxData.Length == 0)
                                    ok = true;
                            }
                            DoneSetParam(ok, callerState, sender, timeSpan, sentIdx, sentVal);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_NUM_PARAMS:
                        {
                            if (DoneGetNumParams == null)
                                return false;
                            if (rxData != null && rxData.Length == 2 &&
                                (sentItem.TxData == null || sentItem.TxData.Length == 0))
                            {
                                UInt16 num = BmsMaster.bytesToShort(rxData);
                                DoneGetNumParams(true, callerState, sender, timeSpan, num);
                            }
                            else
                                DoneGetNumParams(false, callerState, sender, timeSpan, 0);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_VAR:
                        {
                            if (DoneGetVar == null)
                                return false;
                            bool ok = false;
                            Int16 tmp = -1;
                            UInt16 sentIdx = (UInt16)tmp;
                            float v = 0;
                            BmsProc.ParamTypes type = (BmsProc.ParamTypes)0;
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
                                    if (sentIdx == valIdx)
                                        ok = true;
                                }
                            }
                            DoneGetVar(ok, callerState, sender, timeSpan, sentIdx, v, type);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_GET_NUM_VARS:
                        {
                            if (DoneGetNumVars == null)
                                return false;
                            if (rxData != null && rxData.Length == 2 &&
                                (sentItem.TxData == null || sentItem.TxData.Length == 0))
                            {
                                UInt16 num = BmsMaster.bytesToShort(rxData);
                                DoneGetNumVars(true, callerState, sender, timeSpan, num);
                            }
                            else
                                DoneGetNumVars(false, callerState, sender, timeSpan, 0);
                        }
                        break;

                    case TWAMP_CMDS.CMDS_CLEAR_ERRORS:
                        {
                            if (DoneClearErrors == null)
                                return false;
                            bool ok = (rxData == null || rxData.Length == 0) &&
                                (sentItem.TxData == null || sentItem.TxData.Length == 0);
                            DoneClearErrors(ok, callerState, sender, timeSpan);
                        }
                        break;

                    default:
                        handled = false;
                        break;
                }
                return handled;
            }
        }

        public delegate void CmdTimeoutHandler(TWAMP_CMDS cmd, object state, string sender, TimeSpan timespan);
        public event CmdTimeoutHandler CmdTimeout;

        public delegate void CmdSimpleHandler(bool successful, object state, string sender, TimeSpan timespan);

        public delegate void GetIncrementingValHandler(bool successful, object state, string sender, TimeSpan timespan, byte val);
        public event GetIncrementingValHandler DoneGetIncrementingValue;

        public delegate void GetParamVarHandler(bool successful, object state, string sender, TimeSpan timespan, UInt16 index, float val, BmsProc.ParamTypes type);
        public event GetParamVarHandler DoneGetParam;

        public delegate void GetNumParamVarHandler(bool successful, object state, string sender, TimeSpan timespan, UInt16 num);
        public event GetNumParamVarHandler DoneGetNumParams;

        public delegate void SetParamHandler(bool successful, object state, string sender, TimeSpan timespan, UInt16 index, Int32 val);
        public event SetParamHandler DoneSetParam;

        public event GetParamVarHandler DoneGetVar;
        public event GetNumParamVarHandler DoneGetNumVars;

        public event CmdSimpleHandler DoneClearErrors;

        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode, null, forward, state);
        }

        public bool SentGetNumParams(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_PARAMS), destNode, null, forward, state);
        }
        public bool SendGetParam(BmsProc.BmsNode destNode, bool forward, object state, UInt16 index)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_PARAM), destNode, BmsMaster.shortToBytes(index), forward, state);
        }
        public bool SendSetParam(BmsProc.BmsNode destNode, bool forward, object state, UInt16 index, Int32 val)
        {
            byte[] data = BmsMaster.wordToBytes((UInt32)val);
            data = data.Concat(BmsMaster.shortToBytes(index)).ToArray();
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_SET_PARAM), destNode, data, forward, state);
        }

        public bool SentGetNumVars(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_NUM_VARS), destNode, null, forward, state);
        }
        public bool SendGetVar(BmsProc.BmsNode destNode, bool forward, object state, UInt16 index)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_VAR), destNode, BmsMaster.shortToBytes(index), forward, state);
        }

        public bool SendClearErrors(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_CLEAR_ERRORS), destNode, null, forward, state);
        }
#endif
    }
}
