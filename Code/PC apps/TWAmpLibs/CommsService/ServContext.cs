using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
    internal class ServContext : IEquatable<ServContext>, IEquatable<IServProcCallbacks>
    {

        public ServContext(IServProcCallbacks callback, InstanceContext context, Dictionary<byte, BmsProc.Cmd[]> knownDevCmds)
        {
            Callbacks = callback;
            Context = context;
            KnownDevCmds = knownDevCmds;
        }

        public Dictionary<byte, BmsProc.Cmd[]> KnownDevCmds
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


        public bool Equals(ServContext other)
        {
            return this.Callbacks == other.Callbacks;
        }

        public bool Equals(IServProcCallbacks other)
        {
            return this.Callbacks == other;
        }
    }
}
