using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace WCFLibs
{
    public class ServContextBase<TServCallbacks, TConnectData>
        where TServCallbacks : IServCallbackBase
    {

        public ServContextBase(TServCallbacks callbacks, InstanceContext context, TConnectData connectData)
        {
            Callbacks = callbacks;
            Context = context;
            ConnectData = connectData;
        }

        public ServContextBase()
        {
        }

        public string SessionID { get; set; }

        public InstanceContext Context { get; set; }

        public TServCallbacks Callbacks { get; set; }

        public TConnectData ConnectData { get; set; }

        public override bool Equals(object other)
        {
            ServContextBase<TServCallbacks, TConnectData> val = other as ServContextBase<TServCallbacks, TConnectData>;
            return val != null && val.Callbacks.Equals(Callbacks);
        }

        public override int GetHashCode()
        {
            return Callbacks.GetHashCode();
        }

    }
}
