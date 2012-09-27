using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.Threading;
using System.ComponentModel;
using EVLibs.Bms;
using EVLibs.Transports;
using System.IO.Ports;

namespace TWAmpLibs.CommsService
{
	[ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public class ServProc : IServProc
    {
        protected static BmsProc _proc = null;
        protected static SerialPort _port = null;
        protected static string _commPort = null;
        protected static int _baud = -1;
        private static List<ServContext> _subscribers = new List<ServContext>();
        private static bool _log = false;

        public ServProc() { }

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
        
        public bool Connect(Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds)
        {
            try
            {
                IServProcCallbacks callback = OperationContext.Current.GetCallbackChannel<IServProcCallbacks>();
                ServContext sc = new ServContext(callback, OperationContext.Current.InstanceContext, knownDevsCmds);
                lock (_subscribers)
                {
                    if (!_subscribers.Contains(sc))
                        _subscribers.Add(sc);
                }
                logger("Got connection from \"" + OperationContext.Current.SessionId + "\"");
                OperationContext.Current.InstanceContext.Closed += new EventHandler(InstanceContext_Closed);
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
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool Disconnect(bool allowClose)
        {
            try
            {
                IServProcCallbacks callback = OperationContext.Current.GetCallbackChannel<IServProcCallbacks>();
                lock (_subscribers)
                {
                    foreach (ServContext s in _subscribers)
                    {
                        if (s.Callbacks == callback)
                        {
                            _subscribers.Remove(s);
                            break;
                        }
                    }
                    if (_subscribers.Count < 1 && allowClose)
                    {
                        // Close connection and quit
                        Close();
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void InstanceContext_Closed(object sender, EventArgs args)
        {
            InstanceContext ic = sender as InstanceContext;
            if (ic == null)
                return;
            lock (_subscribers)
            {
                foreach (ServContext s in _subscribers)
                {
                    if (s.Context == ic)
                    {
                        _subscribers.Remove(s);
                        break;
                    }
                }
            }
        }

        public bool Log
        {
            get
            {
                return _log;
            }
            set
            {
                _log = value;
            }
        }

        protected void logger(string text)
        {
            if (Log)
                Console.WriteLine(text);
        }

        public string[] AvailableCommPorts()
        {
            return SerialPort.GetPortNames();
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

        static public bool IsOpen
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

        public bool ClosePort()
        {
            if (!IsOpen)
                return false;
            Close();
            return true;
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
                dataGridViewCmds.DataSource = proc.RunningCommands;
                dataGridViewKnownNodes.DataSource = proc.KnownNodes;
                proc.KnownNodes.ListChanged += new ListChangedEventHandler(KnownNodes_ListChanged);
                proc.Logger += new Action<string>(proc_Logger);
                proc.PausedChanged += new Action<bool>(proc_PausedChanged);
                proc.ChunkSize = (int)numericUpDownChunkSize.Value;
#endif
                _proc.KnownNodes.ListChanged += new ListChangedEventHandler(KnownNodes_ListChanged);
                _proc.Logger += new Action<string>(logger);

                ThreadPool.QueueUserWorkItem(new WaitCallback((obj) =>
                    {
                        _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS, BmsMaster.BMS_BROADCAST, null, null, null));
                        _proc.AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_ENUM_NEXT_ADDRESS, BmsMaster.BMS_NEXT_NODE, new byte[] { 0, 1 }, new byte[] { 1 }, null));
                    }));

            }
            return false;
        }

        


        private bool cmdHandler(BmsMaster bms, BmsProc.BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            return false;
        }

        private bool unexpectedHandler(BmsMaster bms, BmsProc.BmsNode node, BmsProc.Cmd cmd, byte[] rxData)
        {
            return false;
        }

        private void KnownNodes_ListChanged(object sender, ListChangedEventArgs e)
        {
            BmsProc.BmsNode[] nodes = _proc.KnownNodes.ToArray();
            foreach (ServContext s in _subscribers)
            {
                //if (
            }
        }

        public byte[] GetKnownDevs()
        {
            return null;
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
