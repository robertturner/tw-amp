using System;
using System.Collections.Generic;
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

        public TWClient()
        {
        }


        public bool Connect(string server, Dictionary<byte, BmsProc.Cmd[]> knownDevCmds)
        {
            if (_proxy != null)
                Close();

            ClientProcCallbacks callback = new ClientProcCallbacks(this);

            NetTcpBinding binding = new NetTcpBinding();
            binding.Security.Mode = SecurityMode.None;
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;


            _factory = new DuplexChannelFactory<IServProc>(callback, binding, new EndpointAddress("net.tcp://" + server + "/TWCommsServer"));

            _proxy = _factory.CreateChannel();

            try
            {
                _proxy.Connect(knownDevCmds);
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

        public void Do()
        {
            EVLibs.Bms.BmsProc.DevType d = new EVLibs.Bms.BmsProc.DevType("bob", 1, null);
            //_proxy.DoSomething(i);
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

    }
}
