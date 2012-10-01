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
        }

        public ServContext() { }

#if false
        public Dictionary<byte, BmsProc.Cmd[]> ConnectData
        {
            get;
            private set;
        }

        public IServProcCallbacks Callbacks
        {
            get;
            protected set;
        }

        public InstanceContext Context
        {
            get;
            protected set;
        }
#endif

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
