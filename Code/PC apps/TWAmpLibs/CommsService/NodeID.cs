using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace TWAmpLibs.CommsService
{
    [DataContract]
    public class NodeID
    {
        [DataMember]
        public byte Address { get; protected set; }
        [DataMember]
        public byte DevType { get; protected set; }
        public NodeID(byte address, byte devType)
        { Address = address; DevType = devType; }
    }
}
