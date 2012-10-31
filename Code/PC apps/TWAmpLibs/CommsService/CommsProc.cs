using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Bms;
using EVLibs.Transports;
using System.IO.Ports;
using System.ServiceModel;
using System.Threading;
using System.ComponentModel;
using WCFLibs;

namespace TWAmpLibs.CommsService
{
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant,
        InstanceContextMode = InstanceContextMode.Single)]
    internal class CommsProc : ServerProcBase<IServProc, IServProcCallbacks, ServContext, Dictionary<byte, BmsProc.Cmd[]>>, IServProc
    {
        private BmsProc _proc = null;
        private SerialPort _port = null;
        private IServConfig _config;

        public CommsProc(IServConfig config)
        {
            _config = config;
        }

        public void UpdateKnownDevs(Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds)
        {
            if (IsOpen)
            {
                lock (_proc)
                {
                    Dictionary<byte, BmsProc.DevType> currentDevs = _proc.Devs;
                    foreach (byte devId in knownDevsCmds.Keys.ToArray())
                    {
                        BmsProc.Cmd[] cmds = knownDevsCmds[devId];
                        Dictionary<byte, BmsProc.Cmd> currentCmds;
                        if (currentDevs.ContainsKey(devId))
                        {
                            currentCmds = currentDevs[devId].Cmds;
                        }
                        else
                        {
                            BmsProc.DevType dev = new BmsProc.DevType("DevID " + devId.ToString(), devId, cmdHandler, unexpectedHandler, failedHandler);
                            currentCmds = dev.Cmds;
                        }
                        foreach (BmsProc.Cmd cmd in cmds)
                        {
                            currentCmds[cmd.CmdID] = cmd;
                        }
                    }
                }
            }
        }

        public bool ClientLog 
        {
            get
            {
                IServProcCallbacks callbacks = OperationContext.Current.GetCallbackChannel<IServProcCallbacks>();
                foreach (ServContext sc in Subscribers)
                {
                    if (sc.Callbacks == callbacks)
                    {
                        return sc.Log;
                    }
                }
                return false;
            }
            set
            {
                IServProcCallbacks callbacks = OperationContext.Current.GetCallbackChannel<IServProcCallbacks>();
                foreach (ServContext sc in Subscribers)
                {
                    if (sc.Callbacks == callbacks)
                    {
                        sc.Log = value;
                    }
                }
            }
        }

        public bool ServerLog 
        {
            get { return _config.Log; }
            set { _config.Log = value; }
        }

        public bool LogVerbose
        {
            get { return _config.LogVerbose; }
            set
            {
                _config.LogVerbose = value;
                if (IsOpen)
                    _proc.VerboseLogging = value;
            }
        }

        public string[] AvailableCommPorts()
        {
            return SerialPort.GetPortNames();
        }

        public void Logger(string text)
        {
            if (ServerLog)
                Console.WriteLine(text);
            foreach (ServContext sc in Subscribers)
            {
                if (sc.Log)
                    sc.Callbacks.Log(text);
            }
        }

        public int GetBaud()
        {
            return _config.Baud;
        }

        public bool SetBaud(int baud)
        {
            if (IsOpen)
                return false;
            int prev = _config.Baud;
            _config.Baud = baud;
            return true;
        }

        public bool IsOpen
        {
            get
            {
                return _proc != null && _port != null && _port.IsOpen;
            }
        }


        public string GetCommPort()
        {
            return _config.CommPort;
        }

        public bool SetCommPort(string port)
        {
            if (IsOpen)
                return false;
            _config.CommPort = port;
            return true;
        }

        public bool Enumerate()
        {
            int baud = _config.Baud;
            string commPort = _config.CommPort;
            if (baud < 1 || commPort == null)
                return false;
            if (!IsOpen)
            {
                ClosePort();
                try
                {
                    _port = new SerialPort(commPort, baud);
                    _port.Open();
                }
                catch
                {
                    Logger("Failed to open " + commPort);
                    return false;
                }
                Logger("Opened " + commPort + ", " + baud.ToString() + " baud");
                SerialTransport st = new SerialTransport(_port);
                _proc = new BmsProc(st, populateDevCmds);
                _proc.KnownNodes.ListChanged += new ListChangedEventHandler(KnownNodes_ListChanged);
                _proc.Logger += Logger;
                _proc.VerboseLogging = _config.LogVerbose;
                _proc.PausedChanged += new Action<bool>(_proc_PausedChanged);

                ThreadPool.QueueUserWorkItem(new WaitCallback((obj) =>
                {
                    _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS, BmsMaster.BMS_BROADCAST, null, null, null));
                    _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_ENUM_NEXT_ADDRESS, BmsMaster.BMS_NEXT_NODE, new byte[] { 0, 1 }, new byte[] { 1 }, null));
                }));
            }
            else
            {
                try
                {
                    NodeID[] clientNodes = NodeIDs;
                    if (_proc.KnownNodes.Count < 1 || clientNodes.Length > 0)
                        CurrentContext.Callbacks.DevsChanged(clientNodes);                
                }
                catch
                {
                }
            }
            return true;
        }

        private BmsProc.DevType populateDevCmds(byte devID)
        {

            BmsProc.DevType dev = new BmsProc.DevType("DevID " + devID.ToString(), devID, cmdHandler, unexpectedHandler, failedHandler);
            lock (this)
            {
                foreach (ServContext s in Subscribers)
                {
                    if (s.ConnectData.ContainsKey(devID))
                    {
                        BmsProc.Cmd[] cmds = s.ConnectData[devID];
                        foreach (BmsProc.Cmd cmd in cmds)
                        {
                            dev.Cmds[cmd.CmdID] = cmd;
                        }
                    }
                }
            }
            return dev;
        }

        protected byte DevTypeFromNode(int address)
        {
            return _proc.KnownNodes[address].Type.ID;
        }

        private class StateHolder
        {
            public object State;
            public ServContext Context;
            public StateHolder(ServContext context, object state)
            {
                State = state;
                Context = context;
            }
        }

        public bool AddCmd(BmsCmdItem item)
        {
            if (IsOpen)
            {
                IServProcCallbacks callbacks = OperationContext.Current.GetCallbackChannel<IServProcCallbacks>();

                object origState = item.State;
                //item.State = null;

                // Tell everyone else about it
                ServContext thisSc = ServContextFromCallbacks(callbacks);
                lock (this)
                {
                    foreach (ServContext sc in Subscribers)
                    {
                        if (callbacks == sc.Callbacks)
                        {
                            continue;
                        }

                        bool tell = false;
                        if (item.DestAddr != BmsMaster.BMS_BROADCAST)
                        {
                            foreach (byte dest in item.ExpectedAddresses)
                            {
                                byte dev = DevTypeFromNode(dest);
                                if (sc.ConnectData.ContainsKey(dev) && sc.ConnectData[dev].Contains(item.Cmd))
                                {
                                    tell = true;
                                    break;
                                }
                            }
                        }
                        else // broadcast
                        {
                            for (int i = 0; i < _proc.KnownNodes.Count; i++)
                            {
                                byte dev = DevTypeFromNode(i);
                                if (sc.ConnectData.ContainsKey(dev) && sc.ConnectData[dev].Contains(item.Cmd))
                                {
                                    tell = true;
                                    break;
                                }
                            }
                        }
                        if (tell)
                            sc.Callbacks.CmdSentToDev(item, thisSc.SessionID);
                    }
                }
                item.State = new StateHolder(thisSc, origState);
                _proc.AddCmd(item);
                return true;
            }
            return false;
        }

        private void _proc_PausedChanged(bool pauseState)
        {
            bool restart = false;
            foreach (ServContext sc in Subscribers)
            {
                restart = restart || sc.Callbacks.ProcPaused();
            }
            _proc.Pause = restart;
        }

        private bool cmdSentToDev(BmsCmdItem cmd)
        {
            return false;
        }

        private bool failedHandler(object sender, BmsProc.BmsNode node, BmsCmdItem item, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            StateHolder state = item.State as StateHolder;
            if (state == null)
            {
                throw new Exception("This shouldn't happen!");
            }
            // Restore orig state
            item.State = state.State;

            ServContext context = state.Context;

            bool handled = false;
            foreach (ServContext sc in Subscribers)
            {
                if (context == sc)
                {
                    if (!sc.ConnectData.ContainsKey(node.Type.ID) || !sc.ConnectData[node.Type.ID].Contains(item.Cmd))
                    {
                        // Shouldn't be handling cmd!!
                        throw new Exception("Shouldn't have been able to send this command!");
                    }
                    sc.Callbacks.CmdResponse(node.Address, item, receivedCmd, rxData, timespan);
                    handled = true;
                }
                else
                {
                    // Check if other clients are interested
                    if (sc.ConnectData.ContainsKey(node.Type.ID) || sc.ConnectData[node.Type.ID].Contains(item.Cmd))
                    {
                        sc.Callbacks.CmdResponseFromOther(node.Address, item, receivedCmd, rxData, timespan, context.SessionID);
                        handled = true;
                    }
                }
            }
            return handled;
        }

        private bool cmdHandler(object sender, BmsProc.BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            return failedHandler(sender, node, item, item.Cmd, rxData, timespan);
        }

        private bool unexpectedHandler(object sender, BmsProc.BmsNode node, BmsProc.Cmd cmd, byte[] rxData)
        {
            bool handled = false;
            foreach (ServContext sc in Subscribers)
            {
                // Check if other clients are interested
                if (sc.ConnectData.ContainsKey(node.Type.ID) || sc.ConnectData[node.Type.ID].Contains(cmd))
                {
                    sc.Callbacks.CmdUnexpected(node.Address, cmd, rxData);
                    handled = true;
                }
            }
            return handled;
        }

        private NodeID[] NodeIDs { get { return _proc.KnownNodes.Select(node => new NodeID(node.Address, node.Type.ID, node.Signature)).ToArray(); } }

        private void KnownNodes_ListChanged(object sender, ListChangedEventArgs e)
        {
            int nodeCount = _proc.KnownNodes.Count;
            NodeID[] clientNodes = NodeIDs;
            lock (this)
            {
                foreach (ServContext s in Subscribers)
                {
                    if (nodeCount < 1 || clientNodes.Length > 0)
                        s.Callbacks.DevsChanged(clientNodes);
                }
            }
        }

        public byte[] KnownDevs
        {
            get
            {
                if (!IsOpen)
                    return null;
                return _proc.KnownNodes.ToDictionary(node => node.Type.ID, node => true).Keys.ToArray();
            }
        }

        public byte[] GetKnownDevs() { return KnownDevs; }

        public bool ClosePort()
        {
            if (_proc != null)
            {
                _proc.Dispose();
                _proc = null;
            }
            if (_port != null)
            {
                _port.Close();
                _port = null;
            }
            return true;
        }

        

    }
}
