using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.ServiceModel;
using System.ServiceModel.Channels;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
    public class TWClient : ICommsProc
    {
        private IServProc _proxy = null;
        private DuplexChannelFactory<IServProc> _factory = null;
        protected readonly BindingList<BmsProc.BmsNode> _knownNodes = new BindingList<BmsProc.BmsNode>();
        protected Dictionary<byte, BmsProc.DevType> _devs;
        protected SynchronizationContext _syncContext;
        protected ManualResetEvent _sync = new ManualResetEvent(false);

        public static readonly string ConfigDefaultServer = "ClientDest";
        public static readonly string DefaultServerAddress = "localhost";
        public static readonly string ConfigClientConnectOnStartup = "ClientConnectStartup";
        public static readonly bool DefaultClientConnectOnStartup = false;

        public static readonly string ConfigClientLog = "ClientLog";
        public static readonly bool DefaultClientLog = true;


        public enum FailCodes
        {
            None,
            Timeout,
            EndpointNotFound
        }

        public TWClient(BmsProc.DevType[] knownDevs)
        {
            ServerAddress = null;
            _devs = knownDevs.ToDictionary(dev => dev.ID, dev => dev);
            BmsProc.DevType masterDev = new BmsProc.DevType("Master", 0, null);
            masterDev.Cmds.Clear();
            masterDev.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT, BmsProc.BmsMasterCmdAsCmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT));
            _devs[0] = masterDev;

            _syncContext = SynchronizationContext.Current;
            if (_syncContext == null)
                _syncContext = new SynchronizationContext();
        }

        public BindingList<BmsProc.BmsNode> KnownNodes { get { return _knownNodes; } }

        public Dictionary<byte, BmsProc.DevType> Devs { get { return _devs; } }

        public event Action ServerClosed;

        public event Action<Exception> CommsError;

        public FailCodes Connect()
        {
            return Connect(DefaultServer);
        }

        public static string DefaultServer
        {
            get
            {
                string server;
                if (!TWConfig.ReadString(ConfigDefaultServer, out server))
                {
                    server = DefaultServerAddress;
                    TWConfig.WriteString(ConfigDefaultServer, server);
                }
                return server;
            }
            set
            {
                TWConfig.WriteString(ConfigDefaultServer, value);
            }
        }

        public static bool ConnectOnStartup
        {
            get
            {
                bool val;
                if (!TWConfig.ReadBool(ConfigClientConnectOnStartup, out val))
                {
                    val = DefaultClientConnectOnStartup;
                    TWConfig.WriteBool(ConfigClientConnectOnStartup, val);
                }
                return val;
            }
            set
            {
                TWConfig.WriteBool(ConfigClientConnectOnStartup, value);
            }
        }

        public static bool ClientLogConfig
        {
            get
            {
                bool val;
                if (!TWConfig.ReadBool(ConfigClientLog, out val))
                {
                    val = DefaultClientLog;
                    TWConfig.WriteBool(ConfigClientLog, val);
                }
                return val;
            }
            set
            {
                TWConfig.WriteBool(ConfigClientLog, value);
            }
        }


        public FailCodes Connect(string server)
        {
            if (_proxy != null)
                Close();

            ServerAddress = server;
            ClientProcCallbacks callback = new ClientProcCallbacks(this, _syncContext);

            NetTcpBinding binding = new NetTcpBinding();
            binding.Security.Mode = SecurityMode.None;
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;

            _factory = new DuplexChannelFactory<IServProc>(callback, binding, new EndpointAddress("net.tcp://" + server + "/TWCommsServer"));
            _factory.Closing += new EventHandler(_proxy_Closing);

            _proxy = _factory.CreateChannel();
            ((IClientChannel)_proxy).Closing += new EventHandler(_proxy_Closing);
            ((IClientChannel)_proxy).Faulted += new EventHandler(_proxy_Closing);

            Dictionary<byte, BmsProc.Cmd[]> cmds = _devs.Keys.ToArray().
                ToDictionary(dev => dev, dev => _devs[dev].Cmds.Values.ToArray());

            try
            {
                _proxy.Subscribe(cmds);
            }
            catch (TimeoutException te)
            {
                // If we timeout on a connect then close
                Close();
                return FailCodes.Timeout;
            }
            catch (EndpointNotFoundException e)
            {
                Close();
                return FailCodes.EndpointNotFound;
            }
            return FailCodes.None;
        }

        public string[] GetAvailableCommPorts()
        {
            if (_proxy == null)
                return null;
            return _proxy.AvailableCommPorts();
        }

        public string GetCommPort() { return (_proxy == null) ? null : _proxy.GetCommPort(); }

        public bool SetCommPort(string port)
        {
            if (_proxy == null)
                return false;
            return _proxy.SetCommPort(port);
        }

        public int GetBaud() { return (_proxy == null) ? -1 : _proxy.GetBaud(); }

        public bool SetBaud(int baud)
        {
            if (_proxy == null)
                return false;
            return _proxy.SetBaud(baud);
        }

        public bool ClosePort()
        {
            if (_proxy == null)
                return false;
            return _proxy.ClosePort();
        }

        public string ServerAddress { get; private set; }

        private void _proxy_Closing(object sender, EventArgs args)
        {
            serverClosing();
        }

        private bool _closing = false;
        internal void serverClosing()
        {
            lock (this)
            {
                if (!_closing)
                {
                    _closing = true;
                    if (!Closed)
                    {
                        Close();
                        if (ServerClosed != null)
                            ServerClosed();
                    }
                    _closing = false;
                }
            }
        }

        internal void clientFault(Exception e)
        {
            if (CommsError != null)
                CommsError(e);
            serverClosing();
        }

        public bool Enumerate()
        {
            if (_proxy == null)
                return false;

            _knownNodes.Clear();

            return _proxy.Enumerate();
        }

        public bool ClientLog
        {
            get { return (_proxy == null) ? false : _proxy.ClientLog; }
            set { if (_proxy != null) _proxy.ClientLog = value; }
        }

        public bool ServerLog
        {
            get { return (_proxy == null) ? false : _proxy.ServerLog; }
            set { if (_proxy != null) _proxy.ServerLog = value; }
        }

        public bool LogVerbose
        {
            get { return (_proxy == null) ? false : _proxy.LogVerbose; }
            set { if (_proxy != null) _proxy.LogVerbose = value; }
        }

        public bool Closed { get { return _proxy == null; } }

        public void Close()
        {
            if (_proxy != null)
            {
                try
                {
                    ((IClientChannel)_proxy).Close();
                }
                catch
                {
                    ((IClientChannel)_proxy).Abort();
                }
                _proxy = null;
            }
            if (_factory != null)
            {
                try
                {
                    _factory.Abort();
                    //_factory.Close();
                }
                catch
                {
                }
                _factory = null;
            }
            ServerAddress = null;
        }

        public bool AddCmd(BmsCmdItem item)
        {
            if (_proxy == null)
                return false;
            try
            {
                _proxy.AddCmd(item);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public event Action<string> Log;

        internal void log(string text)
        {
            if (Log != null)
                Log(text);
        }

        internal void devsChanged(NodeID[] nodes)
        {
            lock (this)
            {
                try
                {
                    _knownNodes.Clear();
                    foreach (NodeID node in nodes)
                    {
                        _knownNodes.Add(new BmsProc.BmsNode(node.Address, _devs[node.DevType], node.Signature));
                    }
                }
                catch (Exception e)
                {
                    clientFault(e);
                }
            }
        }

        internal void cmdSentToDev(BmsCmdItem cmd, string sessionID)
        {
            if (cmd.DestAddr > _knownNodes.Count)
            {
                if (CommsError != null)
                    CommsError(new Exception("Node count inconsistent!"));
                serverClosing();
            }
            BmsProc.BmsNode node = _knownNodes[cmd.DestAddr];
            BmsProc.DevType dev = node.Type;
            bool handled = false;
            if (dev.CmdCallback != null && dev.Cmds.ContainsKey(cmd.Cmd.CmdID))
                handled = dev.CmdCallback((sessionID == null) ? (object)this : (object)sessionID, node, cmd, null, new TimeSpan(0));
            if (!handled)
            {
                // Unhandled command
            }
        }

        internal void cmdResponseFromOther(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan, string sessionID)
        {
            bool diffCmd = !sentCmd.Cmd.Equals(receivedCmd);
            if (src > _knownNodes.Count || sentCmd.DestAddr > _knownNodes.Count)
            {
                if (CommsError != null)
                    CommsError(new Exception("Node count inconsistent!"));
                serverClosing();
            }
            BmsProc.BmsNode node = _knownNodes[src];
            BmsProc.DevType dev = node.Type;
            bool handled = false;
            if (diffCmd && dev.FailedCmdHandler != null)
                handled = dev.FailedCmdHandler((sessionID == null) ? (object)this : (object)sessionID, node, sentCmd, receivedCmd, rxData, timespan);
            else if (!diffCmd && dev.CmdCallback != null && dev.Cmds.ContainsKey(sentCmd.Cmd.CmdID))
                handled = dev.CmdCallback((sessionID == null) ? (object)this : (object)sessionID, node, sentCmd, rxData, timespan);
            if (!handled)
            {
                // Unhandled command
            }
        }

        internal void cmdResponse(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            cmdResponseFromOther(src, sentCmd, receivedCmd, rxData, timespan, null);
        }

        internal void cmdUnexpected(byte src, BmsProc.Cmd cmd, byte[] rxData)
        {
            if (src > _knownNodes.Count)
            {
                if (CommsError != null)
                    CommsError(new Exception("Node count inconsistent!"));
                serverClosing();
            }
            BmsProc.BmsNode node = _knownNodes[src];
            BmsProc.DevType dev = node.Type;
            bool handled = false;
            if (dev.UnexpectedCmdCallback != null && dev.Cmds.ContainsKey(cmd.CmdID))
                handled = dev.UnexpectedCmdCallback(this, node, cmd, rxData);
            if (!handled)
            {
                // Unhandled command
            }
        }
    }
}
