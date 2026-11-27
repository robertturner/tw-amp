using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace EVLibs.Transports
{
    public class PacketTransportTester : IPacketTransport
    {
        private PacketReceivedHandler callback;

        public void Close()
        { this.callback = null; }

        public ITransport Transport { get { return null; } }

        public int SendPacket(UInt16[] data)
        {
            SDI.Commands command = (SDI.Commands)ByteUtils.LowByte(data[0]);
            byte index = ByteUtils.HighByte(data[0]);
            UInt16[] returnPacket = null;

            switch (command)
            {
                case SDI.Commands.WriteParams:
                    returnPacket = new ushort[1];
                    break;
                    
                default:
                    throw new Exception("Not implemented!");

            }
            if (returnPacket != null)
            {
                returnPacket[0] = (UInt16)(((UInt16)command | 0x80) | ((UInt16)index << 8));

                // Also do invoke
                if (this.callback != null)
                {
#if true
                    {
                        PacketReceivedHandler t = new PacketReceivedHandler(CallbackCaller);
                        IAsyncResult res = t.BeginInvoke(returnPacket, InvokeCallback, null);
                        //t.Invoke(returnPacket);
                    }
#else
                    {
                        CallbackCaller(returnPacket);
                    }
#endif
                }
            }

            return data.Length;
        }

        public void Dispose() { this.callback = null; } 

        static void InvokeCallback(IAsyncResult ar)
        {
            
            //PacketReceivedHandler d = (PacketReceivedHandler)ar.AsyncState;
            //Console.WriteLine("Delegate returned {0}", d.EndInvoke(ar));
        }


        private void CallbackCaller(UInt16[] returnPacket)
        {
            // Test packet receive delay
            Thread.Sleep(500);
            this.callback(returnPacket);
        }


        public PacketReceivedHandler PacketReceivedCallback
        {
            set { this.callback = value; }
        }


    }
}
