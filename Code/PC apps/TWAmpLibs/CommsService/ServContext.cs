using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using EVLibs.Bms;
using WCFLibs;

namespace TWAmpLibs.CommsService
{
    internal class ServContext : ServContextBase<IServProcCallbacks, Dictionary<byte, BmsProc.Cmd[]>>, IEquatable<ServContext>, IEquatable<IServProcCallbacks>
    {

        public ServContext(IServProcCallbacks callback, InstanceContext context, Dictionary<byte, BmsProc.Cmd[]> knownDevCmds)
        {
            Callbacks = callback;
            Context = context;
            ConnectData = knownDevCmds;
            Log = false;
        }

        public ServContext() { }

        public bool Log { get; set; }

        public bool Equals(ServContext other)
        {
            return Callbacks == other.Callbacks;
        }

        public bool Equals(IServProcCallbacks other)
        {
            return Callbacks == other;
        }
    }
}
