using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EVLibs.Bms
{
    public abstract class DevProcBase
    {
        public ICommsProc Proc { get; set; }

        public Func<BmsProc.BmsNode, BmsCmdItem, BmsProc.Cmd, byte[], TimeSpan, object, bool> UnhandledCmdCallback;

        private class CmdTracker
        {
            public object CallerState { get; set; }
            public Delegate Callback { get; set; }
            public int StateKey { get; protected set; }
            public BmsCmdItem SentItem { get; protected set; }
            public string Sender { get; set; }
            public CmdTracker(BmsCmdItem sentItem, int stateKey, object callerState, string sender)
            { StateKey = stateKey; SentItem = sentItem; CallerState = callerState; Sender = sender; Callback = null; }
        }

        public DevProcBase()
        {
        }

        private readonly Dictionary<string, Dictionary<int, CmdTracker>> _runningCmds = new Dictionary<string,Dictionary<int,CmdTracker>>();

        private int _keyIndex = 0;
        private int GetNewStateKey()
        {
            int index;
            lock (this)
            {
                index = ++_keyIndex;
            }
            return index;
        }

        protected bool cmdHandler(object objSender, BmsProc.BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            CmdTracker tracker;
            string sender = objSender as string;
            sender = (sender == null) ? "Us" : sender;
            lock (this)
            {
                if (!item.Sent || item.State == null || item.State.GetType() != typeof(int) || !_runningCmds.ContainsKey(sender) || !_runningCmds[sender].ContainsKey((int)item.State))
                    tracker = null;
                else
                {
                    tracker = _runningCmds[sender][(int)item.State];
                    if (tracker.StateKey != (int)item.State)
                        throw new Exception("RunningCmds inconsistency!");
                    _runningCmds[sender].Remove((int)item.State);
                    if (_runningCmds[sender].Count < 1)
                        _runningCmds.Remove(sender);
                }
            }

            if (tracker != null)
            {
                return preFinishedCmdProcess(node, item, item.Cmd, rxData, timespan, tracker.Sender, tracker.CallerState, tracker.Callback);
            }
            else
            {
                if (!item.Sent && rxData == null) // Someone else sent the cmd so we save the request
                {
                    tracker = SetupCmdTracker(item, null, objSender);
                    tracker.CallerState = null;
                    return true;
                }
                else
                {
                    return preFinishedCmdProcess(node, item, item.Cmd, rxData, timespan, null, null, null);
                }
            }
        }

        protected bool unexpectedCmdHandler(object sender, BmsProc.BmsNode node, BmsProc.Cmd cmd, byte[] rxData)
        {
            return preFinishedCmdProcess(node, null, cmd, rxData, new TimeSpan(0), null, null, null);
        }

        protected bool failedCmdHandler(object objSender, BmsProc.BmsNode node, BmsCmdItem item, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            CmdTracker tracker;
            string sender = objSender as string;
            sender = (sender == null) ? "Us" : sender;
            lock (this)
            {
                if (!item.Sent || item.State == null || item.State.GetType() != typeof(int) || !_runningCmds.ContainsKey(sender) || !_runningCmds[sender].ContainsKey((int)item.State))
                    tracker = null;
                else
                {
                    tracker = _runningCmds[sender][(int)item.State];
                    if (tracker.StateKey != (int)item.State)
                        throw new Exception("RunningCmds inconsistency!");
                    _runningCmds[sender].Remove((int)item.State);
                    if (_runningCmds[sender].Count < 1)
                        _runningCmds.Remove(sender);
                }
            }

            object callerState = (tracker == null) ? null : tracker.CallerState;
            return preFinishedCmdProcess(node, item, receivedCmd, rxData, timespan, (tracker == null) ? null : tracker.Sender, callerState, (tracker == null) ? null : tracker.Callback);
        }

        private CmdTracker SetupCmdTracker(BmsCmdItem sentItem, object callerState, object objSender)
        {
            int stateKey;
            if (sentItem.State == null || sentItem.State.GetType() != typeof(int))
            {
                stateKey = GetNewStateKey();
                sentItem.State = stateKey;
            }
            else
                stateKey = (int)sentItem.State;
            string sender = objSender as string;
            sender = (sender == null) ? "Us" : sender;
            CmdTracker tracker = new CmdTracker(sentItem, stateKey, callerState, sender);
            lock (this)
            {
                if (!_runningCmds.ContainsKey(sender))
                    _runningCmds[sender] = new Dictionary<int, CmdTracker>();
                _runningCmds[sender][stateKey] = tracker;
            }
            return tracker;
        }

        private bool preFinishedCmdProcess(BmsProc.BmsNode node, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timeSpan, string sender, object callerState, Delegate callback)
        {
            CmdRespState r = CmdRespState.Successful;
            if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_FAIL)
                r = CmdRespState.ServerNoRecognise;
            else if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                r = CmdRespState.Timeout;
            else if (sentItem != null && sentItem.Cmd != receivedCmd)
                r = CmdRespState.ReceivedDiffCmd;

            CmdBase origCmd = callerState as CmdBase;
            CmdEventArgs args = new CmdEventArgs(true, sender, r, timeSpan, sentItem, (origCmd == null) ? callerState : origCmd.State);
            CmdEventArgs newArgs = finishedCmdProcess(origCmd, sentItem, receivedCmd, rxData, args);
            if (newArgs == null)
            {
                if (UnhandledCmdCallback == null)
                    return false;
                return UnhandledCmdCallback(node, sentItem, receivedCmd, rxData, timeSpan, callerState);
            }
            if (callback != null)
            {
                CmdHandler<CmdEventArgs> cb = callback as CmdHandler<CmdEventArgs>;
                if (cb != null)
                    cb(node, newArgs);
                else
                {
                    // We'll try Reflection aye
                    try
                    {
                        callback.Method.Invoke(callback.Target, new object[] { node, newArgs });
                    }
                    catch
                    { }
                }
            }
            if (CmdDone != null)
                CmdDone(node, newArgs);
            return true;
        }

        protected abstract CmdEventArgs finishedCmdProcess(CmdBase origCmd, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, CmdEventArgs args);

        private bool SendCmd(BmsProc.Cmd cmd, BmsProc.BmsNode destNode, byte[] txData, bool forward, object state, Delegate callback)
        {
            if (Proc == null || destNode == null)
                return false;
            byte[] expectedResps;
            if (forward)
                expectedResps = BmsProc.ExpectedForwardingAddresses(destNode.Address);
            else
                expectedResps = new byte[] { destNode.Address };
            BmsCmdItem cmdItem = new BmsCmdItem(cmd, destNode.Address, txData, expectedResps, null);
            CmdTracker tracker = SetupCmdTracker(cmdItem, state, null);
            tracker.Callback = callback;
            return Proc.AddCmd(cmdItem);
        }

        public bool SendCmd(CmdBase cmd, BmsProc.BmsNode destNode, bool forward, Delegate callback)
        {
            return SendCmd(cmd.Cmd, destNode, cmd.TxPacketData, forward, cmd, callback);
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


        public class CmdEventArgs : EventArgs
        {
            public bool Sent { get; protected set; }
            public CmdRespState RespState { get; protected set; }
            public object State { get; protected set; }
            public string Sender { get; protected set; }
            public TimeSpan TimeSpan { get; protected set; }
            public BmsCmdItem SentCmd { get; protected set; }
            public CmdEventArgs(bool sent, string sender, CmdRespState respState, TimeSpan timeSpan, BmsCmdItem sentCmd, object state)
            { Sent = sent; RespState = respState; State = state; Sender = sender; TimeSpan = timeSpan; SentCmd = sentCmd; State = state; }
            public CmdEventArgs(CmdEventArgs args, CmdRespState newRespState)
            {
                if (args == null)
                    FailedRes(this);
                else
                {
                    Sent = args.Sent; Sender = args.Sender; TimeSpan = args.TimeSpan; State = args.State; SentCmd = args.SentCmd;
                }
                RespState = newRespState; 
            }
            public CmdEventArgs()
                : this(null, CmdRespState.UnableToSend)
            { }
            public static CmdEventArgs FailedRes(CmdRespState respState) { return new CmdEventArgs(null, respState); }
            public static void FailedRes(CmdEventArgs args)
            {
                args.Sent = false; args.Sender = "Us"; args.TimeSpan = new TimeSpan(0); args.SentCmd = null; args.State = null;
            }
        }


        public delegate void CmdHandler<TArgs>(BmsProc.BmsNode sender, TArgs args) where TArgs : CmdEventArgs;

        public event CmdHandler<CmdEventArgs> CmdDone;

        public abstract class CmdBase
        {
            public BmsProc.Cmd Cmd { get; private set; }
            public CmdBase(BmsProc.Cmd cmd)
            {
                Cmd = cmd;
            }

            public object State { get; set; }

            public virtual byte[] TxPacketData { get { return new byte[0]; } }
        }

        public Task<CmdEventArgs> SendCmd(CmdBase cmd, BmsProc.BmsNode node, bool forward)
        {
            var t = new TaskCompletionSource<CmdEventArgs>();
            try
            {
                if (!SendCmd(cmd, node, forward, new CmdHandler<CmdEventArgs>((senderObj, args) => t.TrySetResult(args))))
                    t.SetResult(CmdEventArgs.FailedRes(CmdRespState.UnableToSend));
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }

        public Task<TArgs> SendCmdAsync<TArgs>(CmdBase cmd, BmsProc.BmsNode node, bool forward) where TArgs : CmdEventArgs, new()
        {
            var t = new TaskCompletionSource<TArgs>();
            try
            {
                if (!SendCmd(cmd, node, forward, new CmdHandler<TArgs>((senderObj, args) => t.TrySetResult(args))))
                {
                    TArgs args = new TArgs();
                    CmdEventArgs.FailedRes(args);
                    t.SetResult(args);
                }
            }
            catch (Exception e)
            {
                t.SetException(e);
            }
            return t.Task;
        }



    }


}
