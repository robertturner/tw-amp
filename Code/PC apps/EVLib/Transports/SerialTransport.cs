using System;
using System.Collections.Generic;
using System.Text;
using System.IO.Ports;

namespace EVLibs.Transports
{
    public class SerialTransport : ITransport
    {
        private SerialPort _port;
        private DataReceivedHandler _callback = null;
        public bool Enabled = true;

        public SerialTransport(SerialPort port)
        {
            _port = port;
            if (!_port.IsOpen)
                throw new Exception("Port must be open!");
            _port.DiscardInBuffer();
            _port.DiscardOutBuffer();
            _port.Encoding = Encoding.UTF8;
            _port.ReadTimeout = 5;
            _port.WriteTimeout = SerialPort.InfiniteTimeout;
            _port.DataReceived += port_DataReceived;
        }

        private void port_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (!Enabled)
                return;
            lock (_port)
            {
                int num;
                while ((num = _port.BytesToRead) != 0)
                {
                    byte[] data = new byte[num];
                    num = _port.Read(data, 0, num);
                    if (_callback != null)
                        _callback(data, num);
                }
            }
        }

        public SerialPort Port { get { return _port; } }

        public int Send(byte[] data)
        {
            int len = data.Length;
            if (!Enabled)
                return len;
#if false
            
            _port.Write(data, 0, len);
#else
            if (!_port.IsOpen)
                return 0;
            {
                //byte[] buff = new byte[2];
                int n = 50, i;
                for (i = 0; i < (len - n + 1); i += n)
                {
                    //buff[0] = data[i];
                    //buff[1] = data[i + 1];
                    _port.Write(data, i, n);
                    //System.Threading.Thread.Sleep(1);
                    //for (int j = 0; j < 1000; j++)
                    { }
                    //numSent += numSent2;
                }
                if (i < len)
                    _port.Write(data, i, len - i);
            }
#endif
            return len;
        }

        public DataReceivedHandler DataReceivedCallback { set { _callback = value; } }

        public void Close() { Dispose(); }
        public void Dispose()
        {
            if (_port != null)
            {
                lock (_port)
                {
                    _port.DataReceived -= port_DataReceived;
                    //_port.Close();
                }
                //_port.Dispose();
                _port = null;
            }
            _callback = null;
        }
    }
}
