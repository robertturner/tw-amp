using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs.Transports
{
    public delegate void PacketReceivedHandler(UInt16[] packet);

    public interface IPacketTransport : IDisposable
    {
        void Close();

        int SendPacket(UInt16[] data);
        PacketReceivedHandler PacketReceivedCallback { set; }

        ITransport Transport { get; }
    }
}
