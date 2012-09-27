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

namespace TWAmpLibs.CommsService
{
    internal class CommsProc
    {
        private BmsProc _proc = null;
        private SerialPort _port = null;
        private string _commPort = null;
        private int _baud = -1;
        private List<ServContext> _subscribers = new List<ServContext>();

        public CommsProc()
        { }


        public List<ServContext> Subscribers { get { return _subscribers; } }

        public void Subscribe(OperationContext context, Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds)
        {
            ServContext sc = new ServContext(context.GetCallbackChannel<IServProcCallbacks>(), context.InstanceContext, knownDevsCmds);
            lock (_subscribers)
            {
                if (!_subscribers.Contains(sc))
                    _subscribers.Add(sc);
            }
            Logger("Got connection from \"" + context.SessionId + "\"");
            context.InstanceContext.Closed += InstanceContext_Closed;
            UpdateKnownDevs(knownDevsCmds);
        }

        public void Disconnect(InstanceContext context, bool allowClose)
        {
            lock (_subscribers)
            {
                _subscribers.Remove(ServContextFromInstance(context));
                if (_subscribers.Count < 1 && allowClose)
                {
                    // Close connection and quit
                    Close();
                }
            }
            context.Closed -= InstanceContext_Closed;
        }

        protected ServContext ServContextFromInstance(InstanceContext context)
        {
            lock (_subscribers)
            {
                foreach (ServContext s in Subscribers)
                {
                    if (s.Context == context)
                    {
                        return s;
                    }
                }
            }
            return null;
        }

        private void InstanceContext_Closed(object sender, EventArgs args)
        {
            InstanceContext ic = sender as InstanceContext;
            if (ic == null)
                return;
            Disconnect(ic, false);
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
                            BmsProc.DevType dev = new BmsProc.DevType("DevID " + devId.ToString(), devId, cmdHandler, unexpectedHandler);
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


        public bool Log { get; set; }

        public void Logger(string text)
        {
            if (Log)
                Console.WriteLine(text);
        }

        public int Baud
        {
            get
            {
                return _baud;
            }
            set
            {
                _baud = value;
                if (IsOpen)
                {
                    // Reopen
                    Close();
                    Enumerate();
                }
                else
                    Close();
            }
        }

        public bool IsOpen
        {
            get
            {
                return _proc != null && _port != null && _port.IsOpen;
            }
        }

        public string CommPort
        {
            get
            {
                if (_port == null || !_port.IsOpen)
                {
                    Close();
                    return null;
                }
                return _port.PortName;
            }
            set
            {
                _commPort = value;
                if (IsOpen)
                {
                    // Reopen
                    Close();
                    Enumerate();
                }
                else
                    Close();
            }
        }

        public bool Enumerate()
        {
            if (_baud < 1 || _commPort == null)
                return false;
            if (!IsOpen)
            {
                Close();
                try
                {
                    _port = new SerialPort(_commPort, _baud);
                    _port.Open();
                }
                catch
                {
                    return false;
                }
                SerialTransport st = new SerialTransport(_port);
                _proc = new BmsProc(st, populateDevCmds);
#if false
                proc.ChunkSize = (int)numericUpDownChunkSize.Value;
#endif
                _proc.KnownNodes.ListChanged += new ListChangedEventHandler(KnownNodes_ListChanged);
                _proc.Logger += Logger;
                _proc.PausedChanged += new Action<bool>(_proc_PausedChanged);

                ThreadPool.QueueUserWorkItem(new WaitCallback((obj) =>
                {
                    _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS, BmsMaster.BMS_BROADCAST, null, null, null));
                    _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_ENUM_NEXT_ADDRESS, BmsMaster.BMS_NEXT_NODE, new byte[] { 0, 1 }, new byte[] { 1 }, null));
                }));

            }
            return true;
        }

        private BmsProc.DevType populateDevCmds(byte devID)
        {

            BmsProc.DevType dev = new BmsProc.DevType("DevID " + devID.ToString(), devID, cmdHandler, unexpectedHandler);
            lock (_subscribers)
            {
                foreach (ServContext s in _subscribers)
                {
                    if (s.KnownDevCmds.ContainsKey(devID))
                    {
                        BmsProc.Cmd[] cmds = s.KnownDevCmds[devID];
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

        public void AddCmd(BmsCmdItem item, InstanceContext context)
        {
            if (IsOpen)
            {
                object origState = item.State;
                item.State = null;
                // Tell everyone else about it
                ServContext thisSc = null;
                lock (_subscribers)
                {
                    foreach (ServContext sc in _subscribers)
                    {
                        if (context == sc.Context)
                        {
                            thisSc = sc;
                            continue;
                        }

                        bool tell = false;
                        if (item.DestAddr != BmsMaster.BMS_BROADCAST)
                        {
                            foreach (byte dest in item.ExpectedAddresses)
                            {
                                byte dev = DevTypeFromNode(dest);
                                if (sc.KnownDevCmds.ContainsKey(dev) && sc.KnownDevCmds[dev].Contains(item.Cmd))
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
                                if (sc.KnownDevCmds.ContainsKey(dev) && sc.KnownDevCmds[dev].Contains(item.Cmd))
                                {
                                    tell = true;
                                    break;
                                }
                            }
                        }
                        if (tell)
                            sc.Callbacks.CmdSentToDev(item);
                    }
                }
                item.State = new StateHolder(thisSc, origState);
                _proc.AddCmd(item);
            }
        }

        private void _proc_PausedChanged(bool pauseState)
        {
            bool restart = false;
            foreach (ServContext sc in _subscribers)
            {
                restart = restart || sc.Callbacks.ProcPaused();
            }
            _proc.Pause = false;
        }


        private bool cmdHandler(BmsMaster bms, BmsProc.BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            StateHolder state = item.State as StateHolder;
            if (state == null)
            {
                throw new Exception("This shouldn't happen!");
            }

            // Check if client handles this

            return false;
        }

        private bool unexpectedHandler(BmsMaster bms, BmsProc.BmsNode node, BmsProc.Cmd cmd, byte[] rxData)
        {
            return false;
        }

        private void KnownNodes_ListChanged(object sender, ListChangedEventArgs e)
        {
            BmsProc.BmsNode[] nodes = _proc.KnownNodes.ToArray();
            byte[] knownDevs = KnownDevs;
            lock (_subscribers)
            {
                foreach (ServContext s in _subscribers)
                {
                    List<BmsProc.BmsNode> clientNodes = new List<BmsProc.BmsNode>(nodes.Length);
                    foreach (BmsProc.BmsNode node in _proc.KnownNodes)
                    {
                        if (s.KnownDevCmds.ContainsKey(node.Type.ID))
                            clientNodes.Add(node);
                        else
                            clientNodes.Add(new BmsProc.BmsNode(node.Address, node.Type));
                    }
                    if (clientNodes.Count > 0)
                        s.Callbacks.DevsChanged(clientNodes.ToArray());
                }
            }
        }

        public byte[] KnownDevs
        {
            get
            {
                if (!IsOpen)
                    return null;
                Dictionary<byte, bool> devs = new Dictionary<byte, bool>();
                foreach (BmsProc.BmsNode node in _proc.KnownNodes)
                {
                    devs[node.Type.ID] = true;
                }
                return devs.Keys.ToArray();
            }
        }

        public bool ClosePort()
        {
            if (!IsOpen)
                return false;
            Close();
            return true;
        }

        public void Close()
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
        }
    }
}
