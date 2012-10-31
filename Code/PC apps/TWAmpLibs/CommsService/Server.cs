using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using TWAmpLibs;

namespace TWAmpLibs.CommsService
{
    public class TWServer : IServConfig
    {
        protected ServiceHost _host = null;
        private CommsProc _commsProc;

        public readonly string ConfigPort = "ServPort";
        public readonly string DefaultPort = "COM1";
        public readonly string ConfigBaud = "ServBaud";
        public readonly int DefaultBaud = 9600;

        public readonly string ConfigServerLog = "ServLog";
        public readonly bool DefaultServerLog = true;
        public readonly string ConfigServerLogVerbose = "ServLogVerbose";
        public readonly bool DefaultServerLogVerbose = false;


        public TWServer()
        {
            _commsProc = new CommsProc(this);
        }

        public void Start()
        {
            if (_host != null)
                Close();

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


        public string CommPort
        {
            get
            {
                string port;
                if (!TWConfig.ReadString(ConfigPort, out port))
                {
                    port = DefaultPort;
                    TWConfig.WriteString(ConfigPort, port);
                }
                return port;
            }
            set
            {
                TWConfig.WriteString(ConfigPort, value);
            }
        }

        public int Baud
        {
            get
            {
                int baud;
                if (!TWConfig.ReadInt(ConfigBaud, out baud))
                {
                    baud = DefaultBaud;
                    TWConfig.WriteInt(ConfigBaud, baud);
                }
                return baud;
            }
            set
            {
                TWConfig.WriteInt(ConfigBaud, value);
            }
        }

        public bool Log
        {
            get
            {
                bool log;
                if (!TWConfig.ReadBool(ConfigServerLog, out log))
                {
                    log = DefaultServerLog;
                    TWConfig.WriteBool(ConfigServerLog, log);
                }
                return log;
            }
            set
            {
                TWConfig.WriteBool(ConfigServerLog, value);
            }
        }

        public bool LogVerbose
        {
            get
            {
                bool log;
                if (!TWConfig.ReadBool(ConfigServerLogVerbose, out log))
                {
                    log = DefaultServerLogVerbose;
                    TWConfig.WriteBool(ConfigServerLogVerbose, log);
                }
                return log;
            }
            set
            {
                TWConfig.WriteBool(ConfigServerLogVerbose, value);
            }
        }


    }
}
