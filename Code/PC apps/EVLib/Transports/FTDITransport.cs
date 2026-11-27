using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using FTD2XX_NET;

namespace EVLibs.Transports
{
    public class FTDITransport : ITransport
    {
        private bool _waitForRx = true;
        private FTDI _dev;
        //private static FTDI masterDev = new FTDI();
        private EventWaitHandle _rxChHndl;
        private Thread _worker;
        private DataReceivedHandler _callback = null;
        private int _writeDelays = 0;
        private uint _devNum;

        private FTDITransport(FTDI dev, byte endEscapeChar, uint devNum)
        {
            /*this.PacketReceivedCallback = RecPacket;
            //UInt16[] p = new ushort[] { 2, 6, 1, 200, 0x7e, 0x7d, 0x7f, 3 };
            ushort[] p = new ushort[] { 1 };
            byte[] c = EncodePacket(p);
            int len = DecodePacket(c, c.Length);
            //UInt16[] p2 = DecodePacket(c, c.Length);*/

            //FTDI dev = null;
            if (!dev.IsOpen)
                throw new Exception("FTDI isn't open!");
            _dev = dev;
            _dev.SetFlowControl(FTDI.FT_FLOW_CONTROL.FT_FLOW_NONE, 0, 0);
            _dev.SetLatency(5);
            _dev.SetTimeouts(5, 1000);
            _dev.SetCharacters(endEscapeChar, true, 0, false);
            _devNum = devNum;

            _rxChHndl = new EventWaitHandle(false, EventResetMode.AutoReset);

            _worker = new Thread(new ThreadStart(WorkerThreadStart));
            _worker.Start();
        }

        private FTDITransport(FTDI dev, byte endEscapeChar, int writeDelays, uint devNum)
            : this(dev, endEscapeChar, devNum)
        { _writeDelays = writeDelays; }

        public static uint NumDevices
        {
            get
            {
                FTDI dev = new FTDI();
                uint count = 0;
                dev.GetNumberOfDevices(ref count);
                return count;
            }
        }

        public static FTDITransport OpenFTDI(uint index, uint baudRate, byte endEscapeChar)
        {
            return OpenFTDI(index, baudRate, endEscapeChar, 0);
        }
        public static FTDITransport OpenFTDI(uint index, uint baudRate, byte endEscapeChar, int writeDelays)
        {
            FTDI dev = new FTDI();
            dev.OpenByIndex(index);
            dev.SetBaudRate(baudRate);
            return new FTDITransport(dev, endEscapeChar, writeDelays, index);
        }

        public DataReceivedHandler DataReceivedCallback { set { _callback = value; } }

        ~FTDITransport()
        {
            Close();
        }

        public uint DevIndex { get { return _devNum; } }

        public void Dispose() { Close(); }
        public void Close()
        {
            _waitForRx = false;
            if (_rxChHndl != null)
            {
                _rxChHndl.Set();
                _rxChHndl.Close();
                _rxChHndl = null;
            }
            if (_dev != null)
            {
                _dev.Close();
                _dev = null;
            }
            if (_worker != null)
            {
                _worker.Abort();
                _worker = null;
            }
            _callback = null;
        }

        public int Send(byte[] data)
        {
            uint numSent = 0;
            if (_writeDelays > 0)
            {
                uint numSent2 = 0;
                byte[] buff = new byte[1];
                for (int i = 0; i < data.Length; i++)
                {
                    buff[0] = data[i];
                    _dev.Write(buff, 1, ref numSent2);
			//#error REMOVE SLEEP
                    Thread.Sleep(_writeDelays);
                    numSent += numSent2;
                }
            }
            else
            {
                _dev.Write(data, data.Length, ref numSent);
            }
            return (int)numSent;
        }

        private void WorkerThreadStart()
        {
            uint bytesWaiting = 0;
            byte[] bytesBuff = new byte[255];

            _dev.SetEventNotification(FTDI.FT_EVENTS.FT_EVENT_RXCHAR, _rxChHndl);
            while (_waitForRx)
            {
                _rxChHndl.WaitOne();
                if (_dev == null)
                    return;

                // should've got some bytes
                _dev.GetRxBytesAvailable(ref bytesWaiting);
                if (bytesWaiting > 0)
                {
                    uint numRead = 0;
                    _dev.Read(bytesBuff, 255, ref numRead);
                    if (numRead > 0 && _callback != null)
                        _callback(bytesBuff, (int)numRead);
                }
            }
        }
    }
}
