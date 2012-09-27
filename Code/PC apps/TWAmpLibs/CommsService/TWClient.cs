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
    public class TWClient
    {
        private IServProc _proxy = null;
        private DuplexChannelFactory<IServProc> _factory = null;
        protected readonly BindingList<BmsProc.BmsNode> _knownNodes = new BindingList<BmsProc.BmsNode>();
        protected readonly Dictionary<byte, BmsProc.DevType> _devs = new Dictionary<byte, BmsProc.DevType>();


        public TWClient(BmsProc.DevType[] knownDevs)
        {
            foreach (BmsProc.DevType dev in knownDevs)
            {
                _devs[dev.ID] = dev;
            }
        }

        public BindingList<BmsProc.BmsNode> KnownNodes { get { return _knownNodes; } }

        public bool Connect(string server)
        {
            if (_proxy != null)
                Close();

            ClientProcCallbacks callback = new ClientProcCallbacks(this, devsChanged);

            NetTcpBinding binding = new NetTcpBinding();
            binding.Security.Mode = SecurityMode.None;
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;


            _factory = new DuplexChannelFactory<IServProc>(callback, binding, new EndpointAddress("net.tcp://" + server + "/TWCommsServer"));

            _proxy = _factory.CreateChannel();

            Dictionary<byte, BmsProc.Cmd[]> cmds = new Dictionary<byte,BmsProc.Cmd[]>(_devs.Keys.Count);
            foreach (byte dev in _devs.Keys.ToArray())
            {
                cmds[dev] = _devs[dev].Cmds.Values.ToArray();
            }

            try
            {
                _proxy.Connect(cmds);
            }
            catch (TimeoutException te)
            {
                // If we timeout on a connect then close
                Close();
                return false;
            }
            return true;
        }

        public bool Config(string portName, int baud)
        {
            if (_proxy == null)
                return false;
            _proxy.CommPort = portName;
            _proxy.Baud = baud;
            return _proxy.Enumerate();
            
        }

        public bool Log
        {
            get { return (_proxy == null) ? false : _proxy.Log; }
            set { if (_proxy != null) _proxy.Log = value; }
        }



        public bool Do()
        {
            if (_proxy == null)
                return false;

            return true;
        }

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
                    _factory.Close();
                }
                catch
                {
                    _factory.Abort();
                }
                _factory = null;
            }
        }

        private void devsChanged(BmsProc.BmsNode[] nodes)
        {
            _knownNodes.Clear();            
            foreach (BmsProc.BmsNode dev in nodes)
            {
                _knownNodes.Add(dev);
            }

        }
    }
}
