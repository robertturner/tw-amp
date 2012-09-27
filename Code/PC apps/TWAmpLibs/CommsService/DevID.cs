using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.Runtime.Serialization;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
    [DataContract]
    [KnownType(typeof(BmsProc.Cmd))]
    internal class DevID
    {
        [DataMember]
        public byte ID;
        [DataMember]
        public string Name;
        [DataMember]
        public BmsProc.Cmd[] Cmds;

        public DevID(byte id, string name, BmsProc.Cmd[] cmds)
        {
            ID = id; Name = name; Cmds = cmds;
        }
    }
}
