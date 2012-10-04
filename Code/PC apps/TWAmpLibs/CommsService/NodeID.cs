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
        [DataMember]
        public UInt32 Signature { get; protected set; }
        public NodeID(byte address, byte devType, UInt32 signature)
        { Address = address; DevType = devType; Signature = signature; }
    }
}
