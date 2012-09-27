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
	[ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant,
        InstanceContextMode = InstanceContextMode.Single)]
    internal class ServProc : IServProc
    {
        private CommsProc _proc;

        public ServProc(CommsProc proc) { _proc = proc; }

        public bool Connect(Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds)
        {
            try
            {
                _proc.Subscribe(OperationContext.Current, knownDevsCmds);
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
                _proc.Disconnect(OperationContext.Current.InstanceContext, allowClose);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool Log
        {
            get { return _proc.Log; }
            set { _proc.Log = value; }
        }

        public string[] AvailableCommPorts()
        {
            return SerialPort.GetPortNames();
        }

        public int Baud
        {
            get { return _proc.Baud; }
            set { _proc.Baud = value; }
        }

        public string CommPort
        {
            get { return _proc.CommPort; }
            set { _proc.CommPort = value; }
        }

        public bool Enumerate()
        {
            return _proc.Enumerate();
        }

        public byte[] GetKnownDevs()
        {
            return _proc.KnownDevs;
        }

        public bool ClosePort()
        {
            return _proc.ClosePort();
        }

        public void AddCmd(BmsCmdItem item)
        {

            _proc.AddCmd(item, OperationContext.Current.InstanceContext);
        }
    }
}
