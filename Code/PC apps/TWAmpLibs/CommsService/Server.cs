using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace TWAmpLibs.CommsService
{
    public class TWServer
    {
        protected ServiceHost _host = null;
        private CommsProc _commsProc;

        public TWServer()
        {
            _commsProc = new CommsProc();
        }


        public void Start()
        {
            if (_host != null)
                Close();

            _commsProc = new CommsProc();

            _host = new ServiceHost(
                _commsProc,
                new Uri[] {
                    new Uri("net.tcp://localhost")
                });

            NetTcpBinding binding = new NetTcpBinding();
            binding.Security.Mode = SecurityMode.None;
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;

            _host.AddServiceEndpoint(typeof(IServProc), binding, "TWCommsServer");

            _host.Open();
        }

        public void Close()
        {
            if (_commsProc != null)
            {
                _commsProc.Dispose();
                _commsProc = null;
            }
            if (_host != null)
            {
                _host.Close();
                _host = null;
            }
        }

    }
}
