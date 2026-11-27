using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs.Transports
{
    public delegate void DataReceivedHandler(byte[] data, int numBytes);

    public interface ITransport : IDisposable
    {
        /// <summary>
        /// Send array of bytes.
        /// </summary>
        /// <param name="data"></param>
        /// <returns>Number successfully sent</returns>
        int Send(byte[] data);

        DataReceivedHandler DataReceivedCallback { set; }

        void Close();
    }
}
