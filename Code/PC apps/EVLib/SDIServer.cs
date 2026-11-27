using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.ParamVars;
using System.Threading;

namespace EVLibs
{
    public class SDIServer : SDI
    {
        public UInt16 ParamVarVer = 0;
        public HardwareType Hardware = HardwareType.Unknown;
        public bool Initialised = false;
        public List<ParamVar> Params = new List<ParamVar>(), Vars = new List<ParamVar>();
        public List<Cmd> Cmds = new List<Cmd>();
        //public SetupFastVarHandler SetupFastVarCallback = null;
        //public SetupAsyncFastVarHandler SetupAsyncFastVarCallback = null;

        protected Dictionary<UInt16, FastVarGroup> _fastVarGroups = new Dictionary<UInt16, FastVarGroup>();

        //public delegate void SetupFastVarHandler(UInt16 fastVarGroup, UInt16[] addresses);
        //public delegate void SetupAsyncFastVarHandler(UInt16 fastVarGroup, UInt16 interval);

        public SDIServer(IPacketTransport transport)
            : base(transport) { }
        public SDIServer() : base(null) { }

        public class FastVarGroup
        {
            private SDIServer _server;
            private UInt16 _groupIndex;
            private UInt16[] _addresses;
            private Timer _asyncTimer = null;
            internal FastVarGroup(SDIServer server, UInt16 groupIndex, UInt16[] addresses)
            {
                _server = server; _groupIndex = groupIndex; _addresses = addresses;
            }
            public void Dispose()
            {
                _server = null;
                _addresses = null;
            }
            public UInt16[] Addresses { get { return _addresses; } }
            public UInt16 GroupIndex { get { return _groupIndex; } }

            internal void SetAsyncInterval(UInt16 intervalMs)
            {
                if (_asyncTimer != null)
                {
                    _asyncTimer.Change(Timeout.Infinite, Timeout.Infinite);
                    _asyncTimer.Dispose();
                    _asyncTimer = null;
                }
                if (intervalMs > 0)
                {
                    _asyncTimer = new Timer(DoAsyncUpdate, null, (uint)intervalMs, (uint)intervalMs);
                }
            }

            private void DoAsyncUpdate(object o)
            {
                ParamVar[] vars = (from adds in _addresses select _server.FindParamVar(false, adds)).ToArray();
                //var vals = (from var in vars select ((UInt16)var.ValAsQ));
                UInt16[] packet = new UInt16[vars.Length * 2 + 2];
                for (int i = 0; i < vars.Length; i++)
                {
                    packet[i * 2 + 2] = vars[i].Address;
                    packet[i * 2 + 3] = (UInt16)vars[i].ValAsQ;
                }
                packet[0] = (UInt16)((UInt16)Commands.AsycnFastRead | ((UInt16)0 << 8));
                packet[1] = _groupIndex;
                _server._transport.SendPacket(packet);
            }
        }
        public class ParamVar
        {
            public string Name;
            public UInt16 Address;
            public Int16 QType;
            public float Value = 0;
            public ParamVar(string name, UInt16 address, Int16 qType)
            { Name = name; Address = address; QType = qType; }
            public override string ToString()
            {
                return '\"' + Name + "\" Q" + QType.ToString() + ", addr " + Address.ToString() + ", \"" + Value.ToString() + '\"';
            }
            //public Int16 ValAsQ { get { return FixedPoint.FtoQ(Value, QType); } }
            public Int16 ValAsQ { get { return SdiMgr.UnscaleVal(Value, QType); } }
        }
        public class Cmd
        {
            public string Name;
            public UInt16 Address;
            public Cmd(string name, UInt16 address)
            { Name = name; Address = address; }
            public override string  ToString()
            {
                return '\"' + Name + "\", addr " + Address.ToString();
            }
        }

        private void SetupFastVarCallback(UInt16 groupIndex, UInt16[] addresses)
        {
            if (_fastVarGroups.ContainsKey(groupIndex))
            {
                _fastVarGroups[groupIndex].Dispose();
                _fastVarGroups.Remove(groupIndex);
            }
            _fastVarGroups.Add(groupIndex, new FastVarGroup(this, groupIndex, addresses));
        }

        private void SetupAsyncFastVarCallback(UInt16 fastVarGroup, UInt16 interval)
        {
            if (!_fastVarGroups.ContainsKey(fastVarGroup))
                return;
            _fastVarGroups[fastVarGroup].SetAsyncInterval(interval);
        }

        internal ParamVar FindParamVar(bool isParam, UInt16 address)
        {
            List<ParamVar> l = isParam ? Params : Vars;
            return l.Find(delegate(ParamVar p) { return p.Address == address; });

        }


        public new IPacketTransport Transport
        {
            get { return base.Transport; }
            set 
            { 
                _transport = value;
                if (_transport != null)
                    _transport.PacketReceivedCallback = ProcessPacket;
            }
        }

        protected override void ProcessPacket(UInt16[] packet)
        {
            int len = packet.Length - 1;
            Commands command = (Commands)ByteUtils.LowByte(packet[0]);
            byte index = ByteUtils.HighByte(packet[0]);
            Commands returnCommand = (Commands)((byte)command | 0x80);
            UInt16[] retPacket = new UInt16[1];
            SendLogMessage(new LogMessage(command, LogMessage.Status.StartJob, index, "", 0, packet.Length));
            if (command == Commands.ReadConfig)
            {
                retPacket = new UInt16[5];
                retPacket[1] = (UInt16)((UInt16)ParamVarVer | ((UInt16)Hardware << 8));
                retPacket[2] = (UInt16)Params.Count;
                retPacket[3] = (UInt16)Vars.Count;
                retPacket[4] = (UInt16)Cmds.Count;
                Initialised = true;
            }
            else
            {
                if (Initialised)
                {
                    switch (command)
                    {
                        case Commands.ReadParams:
                        case Commands.ReadVars:
                            retPacket = new UInt16[2 * len + 1];
                            for (int i = 0; i < len; i++)
                            {
                                UInt16 addr = packet[i + 1];
                                retPacket[i * 2 + 1] = addr;
                                Int16 v = FindParamVar(command == Commands.ReadParams, addr).ValAsQ;
                                retPacket[i * 2 + 2] = (UInt16)v;
                            }
                            break;
                        case Commands.SetFastRead:
                            {
                                UInt16 groupIndex = packet[1];
                                int numAddresses = len - 1;
                                UInt16[] addresses = new UInt16[numAddresses];
                                Array.Copy(packet, 2, addresses, 0, numAddresses);
                                SetupFastVarCallback(groupIndex, addresses);
                                retPacket = new UInt16[2];
                                retPacket[1] = groupIndex;
                            }
                            break;
                        case Commands.FastRead:
                            {
                                if (len != 1)
                                    throw new Exception("Wrong length!");
                                UInt16 groupIndex = packet[1];
                                if (_fastVarGroups.ContainsKey(groupIndex))
                                {
                                    
                                    var vars = from adds in _fastVarGroups[groupIndex].Addresses select FindParamVar(false, adds);
                                    var vals = (from var in vars select ((UInt16)var.ValAsQ));
                                    retPacket.Concat(vals);
                                }
                            }
                            break;
                        case Commands.ReadParamStrings:
                        case Commands.ReadVarStrings:
                            {
                                List<UInt16> sendpacket = new List<UInt16>();
                                sendpacket.Add(0);
                                for (int i = 0; i < len; i++)
                                {
                                    UInt16 addr = packet[i + 1];
                                    int strLen;
                                    ParamVar pv = FindParamVar(command == Commands.ReadParamStrings, addr);
                                    if (pv != null)
                                    {
                                        strLen = pv.Name.Length;
                                        byte[] str = new byte[strLen + 1];
                                        Encoding.ASCII.GetBytes(pv.Name, 0, strLen, str, 0);
                                        int k = 0;
                                        sendpacket.Add(addr);
                                        sendpacket.Add((UInt16)pv.QType);
                                        sendpacket.Add((UInt16)(strLen-- | (((UInt16)str[k++]) << 8)));
                                        for (int j = 0; j < strLen; j += 2)
                                        {
                                            sendpacket.Add((UInt16)(((UInt16)str[k++]) | (((UInt16)str[k++]) << 8)));
                                        }
                                    }
                                    else
                                    {
                                        sendpacket.Add(addr);
                                        sendpacket.Add(unchecked((UInt16)(-1)));
                                        sendpacket.Add(0);
                                    }
                                }
                                retPacket = sendpacket.ToArray();
                            }
                            break;
                        case Commands.SetupAsyncFastRead:
                            {
                                UInt16 groupIndex = packet[1];
                                UInt16 interval = packet[2];
                                SetupAsyncFastVarCallback(groupIndex, interval);
                                retPacket = new UInt16[2];
                                retPacket[1] = groupIndex;
                            }
                            break;
                        default:
                            returnCommand = Commands.FailedResponse;
                            break;
                    }
                }
                else
                    returnCommand = Commands.NotInitialised;
            }
            retPacket[0] = (UInt16)((UInt16)returnCommand | ((UInt16)index << 8));
            SendLogMessage(new LogMessage(returnCommand, LogMessage.Status.EndJob, index, "", retPacket.Length, 0));
            _transport.SendPacket(retPacket);
        }
    }
}
