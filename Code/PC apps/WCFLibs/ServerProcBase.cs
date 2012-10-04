using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace WCFLibs
{

    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant,
        InstanceContextMode = InstanceContextMode.Single)]
    public class ServerProcBase<TServContract, TServCallbacks, TServContext, TConnectData>
        : IDisposable, IServContractBase<TConnectData>
        where TServContract : IServContractBase<TConnectData>
        where TServCallbacks : class, IServCallbackBase
        where TServContext : ServContextBase<TServCallbacks, TConnectData>, new()
    {

        private List<TServContext> _subscribers = new List<TServContext>();

        public ServerProcBase()
        {
            try
            {
                if (!typeof(TServContract).IsDefined(typeof(ServiceContractAttribute), false))
                {
                    throw new Exception("Doesn't implement ServiceContractAttribute");
                }
                object[] objs = typeof(TServContract).GetCustomAttributes(typeof(ServiceContractAttribute), false);
                ServiceContractAttribute sca = objs[0] as ServiceContractAttribute;
                if (sca.CallbackContract != typeof(TServCallbacks))
                    throw new Exception("Doesn't specify " + typeof(TServCallbacks).ToString() + " as CallbackContract in ServiceContract!");
                if (sca.SessionMode != SessionMode.Required)
                    throw new Exception("ServiceContract.SessionMode is not specified as Required!");
                objs = GetType().GetCustomAttributes(typeof(ServiceBehaviorAttribute), true);
                ServiceBehaviorAttribute sb = objs[0] as ServiceBehaviorAttribute;
                if (sb.InstanceContextMode != InstanceContextMode.Single)
                    throw new Exception(typeof(TServContract).ToString() + " doesn't specify ServiceBehaviour.InstanceContextMode as Single!");
            }
            catch (Exception e)
            {
                throw new Exception(e.Message);
            }
        }

        public Action Closed { get; set; }
        public Action<TConnectData> NewConnection { get; set; }

        public void Dispose()
        {
            Close();
            Closed = null;
        }

        public bool Subscribe(TConnectData connectData)
        {
            try
            {
                OperationContext oc = OperationContext.Current;
                TServContext sc = new TServContext();
                sc.Callbacks = oc.GetCallbackChannel<TServCallbacks>();
                sc.Context = oc.InstanceContext;
                sc.ConnectData = connectData;
                sc.SessionID = oc.SessionId;
                lock (_subscribers)
                {
                    if (ServContextFromCallbacks(sc.Callbacks) == null)
                    {
                        _subscribers.Add(sc);
                        ((IClientChannel)sc.Callbacks).Closing += sc_Closing;
                        oc.InstanceContext.Closed += ic_Closed;
                    }
                }
                if (NewConnection != null)
                    NewConnection(connectData);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Disconnect(TServContext sc, bool allowClose)
        {
            if (sc == null)
                return;
            lock (_subscribers)
            {
                _subscribers.Remove(sc);
                if (_subscribers.Count < 1 && allowClose)
                {
                    // Close connection and quit
                    Close();
                }
            }
            ((IClientChannel)sc.Callbacks).Closing -= sc_Closing;
            sc.Context.Closed -= ic_Closed;
        }

        public void Disconnect(InstanceContext context, bool allowClose)
        {
            Disconnect(ServContextFromInstance(context), allowClose);
        }
        public void Disconnect(TServCallbacks callbacks, bool allowClose)
        {
            Disconnect(ServContextFromCallbacks(callbacks), allowClose);
        }

        public bool Disconnect(bool allowClose)
        {
            try
            {
                Disconnect(OperationContext.Current.GetCallbackChannel<TServCallbacks>(), allowClose);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool _closing = false;
        public void Close()
        {
            if (!_closing)
            {
                _closing = true;
                lock (_subscribers)
                {
                    while (_subscribers.Count > 0)
                    {
                        TServContext sc = _subscribers[0];
                        try
                        {
                            sc.Callbacks.ServerClosing();
                            ((IClientChannel)sc.Callbacks).Close();
                        }
                        catch
                        {
                            ((IClientChannel)sc.Callbacks).Abort();
                        }
                        ((IClientChannel)sc.Callbacks).Closing -= sc_Closing;
                        sc.Context.Closed -= ic_Closed;
                        _subscribers.Remove(sc);
                    }
                    _subscribers.Clear();
                }
                if (Closed != null)
                    Closed();
                _closing = false;
            }
        }

        protected TServContext ServContextFromCallbacks(TServCallbacks callbacks)
        {
            if (callbacks != null)
            {
                lock (_subscribers)
                {
                    foreach (TServContext s in Subscribers)
                    {
                        if (s.Callbacks == callbacks)
                        {
                            return s;
                        }
                    }
                }
            }
            return null;
        }

        protected TServContext ServContextFromInstance(InstanceContext context)
        {
            if (context != null)
            {
                lock (_subscribers)
                {
                    foreach (TServContext s in Subscribers)
                    {
                        if (s.Context == context)
                        {
                            return s;
                        }
                    }
                }
            }
            return null;
        }

        protected List<TServContext> Subscribers { get { return _subscribers; } }

        protected TServContext CurrentContext
        {
            get
            {
                return ServContextFromCallbacks(OperationContext.Current.GetCallbackChannel<TServCallbacks>());
            }
        }

        private void sc_Closing(object sender, EventArgs args)
        {
            TServCallbacks callbacks = sender as TServCallbacks;
            if (callbacks == null)
                return;
            Disconnect(callbacks, false);
        }

        private void ic_Closed(object sender, EventArgs args)
        {
            InstanceContext ic = sender as InstanceContext;
            if (ic == null)
                return;
            Disconnect(ic, false);
        }
    }

}
