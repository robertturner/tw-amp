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
        protected ServProc _proc = null;

        public TWServer()
        {

        }


        public void Start()
        {
            Console.WriteLine("Starting Server...");

            if (_host != null)
                Close();

            _host = new ServiceHost(
                typeof(ServProc),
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
            if (_host != null)
            {
                _host.Close();
                _host = null;
            }
        }

    }
}
