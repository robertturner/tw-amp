using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.Bms;
using System.Threading;

namespace TWAmpLibs
{
    public class TWAmpDev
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

        public ICommsProc Proc { get; set; }

        private class TWAmpProcDev : BmsProc.DevType
        {
            public TWAmpDev Parent { get; protected set; }
            public TWAmpProcDev(TWAmpDev parent, string name, byte id, BmsProc.CmdHandler cmdCallback, BmsProc.UnexpectedCmdHandler unexpectedHandler, BmsProc.FailedCmdHandler failedCallback)
                : base(name, id, cmdCallback, unexpectedHandler, failedCallback)
            { Parent = parent; }
        }

        protected class AsyncTracker : IAsyncResult
        {
            public ManualResetEvent ResetEvent { get; protected set;  }
            public AsyncCallback Callback { get; protected set; }
            public object Result { get; set; }
            public bool Successful { get; set; }

            public AsyncTracker(AsyncCallback callback, object asyncState)
            {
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

        protected int _keyIndex = 0;
        protected int GetNewStateKey()
        {
            int index;
            lock (this)
            {
                index = ++_keyIndex;
            }
            return index;
        }

        protected Dictionary<int, AsyncTracker> _runningCmds = new Dictionary<int, AsyncTracker>();

        private bool cmdHandler(BmsProc.BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            AsyncTracker tracker;
            lock (this)
            {
                if (item.State == null || item.State.GetType() != typeof(int) || !_runningCmds.ContainsKey((int)item.State))
                    throw new Exception("State corrupted!");
                tracker = _runningCmds[(int)item.State];
                _runningCmds.Remove((int)item.State);
            }

            tracker.Successful = true;
            tracker.Result = rxData;
            tracker.IsCompleted = true;
            tracker.ResetEvent.Set();
            if (tracker.Callback != null)
                tracker.Callback(tracker);

            return true;
        }

        private bool unexpectedCmdHandler(BmsProc.BmsNode node, BmsProc.Cmd cmd, byte[] rxData)
        {
            return false;
        }

        private bool failedCmdHandler(BmsProc.BmsNode node, BmsCmdItem item, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            AsyncTracker tracker;
            lock (this)
            {
                if (item.State.GetType() != typeof(int) || !_runningCmds.ContainsKey((int)item.State))
                    throw new Exception("State corrupted!");
                tracker = _runningCmds[(int)item.State];
                _runningCmds.Remove((int)item.State);
            }
            // Do something here!!
            return false;
        }

        public IAsyncResult BeginGetIncrementingValue(BmsProc.BmsNode destNode, AsyncCallback callback, object state)
        {
            if (destNode == null)
                return null;
            int stateKey = GetNewStateKey();

            AsyncTracker tracker = new AsyncTracker(callback, state);
            lock (this)
            {
                _runningCmds[stateKey] = tracker;
            }

            BmsCmdItem cmd = new BmsCmdItem(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode.Address, null, new byte[] { destNode.Address }, stateKey);
            if (Proc.AddCmd(cmd))
                return tracker;
            _runningCmds.Remove(stateKey);
            return null;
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
    }
}
