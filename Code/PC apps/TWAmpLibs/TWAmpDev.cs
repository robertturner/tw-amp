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
        protected class AsyncTracker : IAsyncResult
        {
            public ManualResetEvent ResetEvent { get; protected set;  }
            public AsyncCallback Callback { get; protected set; }
            public object Result { get; set; }
            public bool Successful { get; set; }
            public int StateKey { get; protected set; }

            public AsyncTracker(AsyncCallback callback, object asyncState, int stateKey)
            {
                StateKey = stateKey;
                AsyncState = asyncState;
                Callback = callback;
                ResetEvent = new ManualResetEvent(false);
                Result = null;
                Successful = false;
                CompletedSynchronously = false;
                IsCompleted = false;
            }

            public object AsyncState { get; protected set; }
            public WaitHandle AsyncWaitHandle { get { return ResetEvent; } }
            public bool CompletedSynchronously { get; set; }
            public bool IsCompleted { get; set; }
        }

        protected Dictionary<int, AsyncTracker> _runningCmds = new Dictionary<int, AsyncTracker>();

#endif 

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
                return dev;
            }
        }

        protected override bool finishedCmdProcess(BmsProc.BmsNode node, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timeSpan, string sender, object callerState)
        {
            if (sentItem == null)
            {
                // Probably an event



                return false;
            }
            else
            {
                if (sentItem.Cmd != receivedCmd)
                {
                    return false;
                }
                else
                {
                    bool handled = true;
                    switch ((TWAMP_CMDS)receivedCmd.CmdID)
                    {
                        case TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL:
                            {
                                if (DoneGetIncrementingValue == null)
                                    handled = false;
                                bool successful = rxData != null && rxData.Length == 1;
                                DoneGetIncrementingValue(successful, callerState, sender, timeSpan, rxData[0]);
                            }
                            break;
                        case TWAMP_CMDS.CMDS_GET_PARAM:
                            {
                                if (rxData != null && rxData.Length != 8)
                                {
#if false
                                    if (item.State.GetType() != typeof(UInt16))
                                        throw new Exception("Wrong data type!");
                                    UInt16 index = (UInt16)item.State;
                                    Int32 val = (Int32)BmsMaster.bytesToWord(rxData);
                                    UInt16 valIdx = BmsMaster.bytesToShort(rxData.SubArray(4, 2));
                                    ParamTypes type = (ParamTypes)(BmsMaster.bytesToShort(rxData.SubArray(6, 2)));
                                    string valStr;
                                    if ((int)type <= 32)
                                    {
                                        float v = (float)val / (1L << ((int)type));
                                        valStr = v.ToString();
                                    }
                                    else
                                        valStr = string.Format("0x{0:X}", val);
                                    if (valIdx != index)
                                        log("--> Requested index ({0}) is not what got back ({1}). Val is {2}.", index, valIdx, valStr);
                                    else
                                        log("--> Param type {0} @ idx {1} is {2}", type.ToString(), index, valStr);
#endif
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
        }

        public delegate void GetIncrementingValHandler(bool successful, object state, string sender, TimeSpan timespan, byte val);
        public event GetIncrementingValHandler DoneGetIncrementingValue;

        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode, null, forward, state);
        }

#if false
        public IAsyncResult BeginGetIncrementingValue(BmsProc.BmsNode destNode, AsyncCallback callback, object state)
        {
            if (destNode == null)
                return null;
            AsyncTracker tracker = SetupCmdTracker(callback, state);

            BmsCmdItem cmd = new BmsCmdItem(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode.Address, null, new byte[] { destNode.Address }, tracker.StateKey);
            if (Proc.AddCmd(cmd))
                return tracker;
            else
            {
                _runningCmds.Remove(tracker.StateKey);
                return null;
            }
        }

        public bool EndGetIncrementingValue(IAsyncResult asyncResult, out byte result)
        {
            AsyncTracker tracker = asyncResult as AsyncTracker;
            if (!asyncResult.IsCompleted || tracker == null)
            {
                result = 0;
                return false;
            }
            result = ((byte[])tracker.Result)[0];
            return true;
        }
#endif
    }
}
