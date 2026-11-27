using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;

namespace EVLibs.ParamVars
{
    public class ThreadedMgr
    {


        /** 
         *  - Clients make calls for params/vars and this class schedules them, runs them and keeps an eye on them.
         *  - Is thread safe so data can be updated _at same time_ as requests (ie interlock accesses/updates)
         *  
         * 
         *  - Threads add themselves to list of external threads. Once added they can 
         *  - Async var updates need to be checked with a timer.
         *  - 
         */


        private SDIClient _client;
        private Thread _workerThread;
        private AutoResetEvent _asyncVarEvent;
        protected ConcurrentDictionary<UInt16, AsyncVarUpdateGroup> _updateGroups = new ConcurrentDictionary<UInt16, AsyncVarUpdateGroup>();
        //private Queue<SAsyncUpdateContainer> _asyncUpdateContainers = new Queue<SAsyncUpdateContainer>(10);
        private ConcurrentQueue<SAsyncUpdateContainer> _asyncUpdateContainers = new ConcurrentQueue<SAsyncUpdateContainer>();

        public ThreadedMgr(SDIClient client)
        {
            _client = client;
            _asyncVarEvent = new AutoResetEvent(false);
            _workerThread = new Thread(WorkerThread);
            _client.AsyncFastVarCallback = AsyncVarUpdateCallback;
            _workerThread.Start();
        }

        public void Dispose()
        {
            //lock (this)
            {
                if (_client != null)
                {
                    // Unsubscribe to fast updates!
                    _client.AsyncFastVarCallback = null;
                    if (_updateGroups != null)
                    {
                        foreach (AsyncVarUpdateGroup i in _updateGroups.Values)
                            i.Dispose();
                    }
                    _client = null;
                }
                if (_asyncUpdateContainers != null)
                {
                    _asyncUpdateContainers = null;
                }
                if (_asyncVarEvent != null)
                    _asyncVarEvent.Set();
                if (_updateGroups != null)
                {
                    if (_client != null)
                    {
                        foreach (AsyncVarUpdateGroup i in _updateGroups.Values)
                            i.Dispose();
                    }
                    _updateGroups.Clear();
                    _updateGroups = null;
                }
            }
        }

        public class AsyncVarUpdateGroup
        {
            private ThreadedMgr _mgr;
            private UInt16 _interval = 0;
            private UInt16 _groupIndex;
            private VarMgr.Var[] _vars = new VarMgr.Var[0];
            private bool _dataValid = false;
            private VarMgr.VarVal[] _recentVals = new VarMgr.VarVal[0]; 
            public delegate void AsyncVarUpdateHandler(AsyncVarUpdateGroup updater, VarMgr.VarVal[] values);

            internal AsyncVarUpdateGroup(ThreadedMgr mgr, UInt16 groupIndex)
            { _mgr = mgr; _groupIndex = groupIndex; }

            public void Dispose()
            {
                FastAsyncVarUpdate = null;
                _interval = 0;
                UpdateFastGroupInterval();
                _vars = new VarMgr.Var[0];
                UpdateFastGroupVars();
                _vars = null;
                _mgr = null;
                _dataValid = false;
            }

            public UInt16 Interval
            {
                get { return _interval; }
                set
                {
                    _interval = value;
                    UpdateFastGroupInterval();
                }
            }

            public VarMgr.Var[] Vars
            {
                get { return (VarMgr.Var[])_vars.Clone(); }
                set
                {
                    //_vars.Clear();
                    //foreach (VarMgr.Var v in value)
                    //    _vars.Add(v.Id, v);
                    _vars = value;
                    UpdateFastGroupVars();
                }
            }

            public VarMgr.VarVal[] RecentVals
            {
                get { return _dataValid ? (VarMgr.VarVal[])_recentVals.Clone() : null; }
            }

            public event AsyncVarUpdateHandler FastAsyncVarUpdate;

            private void UpdateFastGroupVars()
            {
                _dataValid = false;
                _mgr.UpdateFastVarReadGroup(_groupIndex, (from v in _vars select v.Id).ToArray(), ClientUpdatedCallback);
            }

            private void UpdateFastGroupInterval()
            {
                //_mgr.UpdateFastVarReadGroup(_groupIndex, (from v in _vars select v.Id).ToArray(), ClientUpdatedCallback);
                _mgr.UpdateFastVarGroupInterval(_groupIndex, _interval, ClientUpdatedCallback);
            }

            private void ClientUpdatedCallback(SDI.Status status, SDI.Commands command, object result)
            {
                if (status == SDI.Status.Successful)
                    _dataValid = true;
            }

            internal void UpdateVals(UInt16[] addresses, UInt16[] vals)
            {
                if (!_dataValid)
                    return;
                int len = addresses.Length;
                if (len != _vars.Length)
                    throw new Exception("Len of received vars is not same as loaded!");
                VarMgr.VarVal[] varVals = new VarMgr.VarVal[len];
                Parallel.For(0, len, i =>
                {
                    Int16 val = (Int16)vals[i];
                    VarMgr.Var var = _vars[i];
                    varVals[i] = var.CloneWithVal(val, SdiMgr.ScaleVal(val, var.QType)); ;
                });
                /*for (int i = 0; i < len; i++)
                {
                    Int16 val = (Int16)vals[i];
                    VarMgr.Var var = _vars[i];
                    varVals[i] = var.CloneWithVal(val, SdiMgr.ScaleVal(val, var.QType)); ;
                }*/

                _recentVals = varVals;
                if (FastAsyncVarUpdate != null)
                {
                    // Don't clone to save time. We trust that they won't be modified
                    //foreach (AsyncVarUpdateHandler d in FastAsyncVarUpdate.GetInvocationList())
                    //    ThreadPool.QueueUserWorkItem(delegate { d(this, varVals); });
                    FastAsyncVarUpdate.BeginInvoke(this, varVals, null, null);
                    //FastAsyncVarUpdate(this, varVals);
                }
            }
        }

        internal bool UpdateFastVarReadGroup(UInt16 groupIndex, UInt16[] addresses, SDI.CmdResponseHandler callback)
        {
            if (_client == null)
                return false;
            SDIClient.SetupFastVarReadResponse r;
            if (_client.SetupFastVarRead(groupIndex, addresses, callback, out r) == SDI.Status.Successful)
                return true;
            return false;
        }
        internal bool UpdateFastVarGroupInterval(UInt16 groupIndex, UInt16 interval, SDI.CmdResponseHandler callback)
        {
            if (_client == null)
                return false;
            SDIClient.SetupAsyncFastVarReadResponse r;
            if (_client.SetupAsyncFastVarRead(groupIndex, interval, callback, out r) == SDI.Status.Successful)
                return true;
            return false;
        }

        public int NumAsyncUpdateGroups { get { return _updateGroups.Count; } }

        public UInt16[] AsyncUpdateGroups { get { return _updateGroups.Keys.ToArray(); } }

        //public int[] AsyncUpdateGroupIntervals { get { return (from g in _updateGroups select g.Interval).ToArray(); } }
        public int AsyncUpdateGroupInterval(UInt16 groupIndex) { return _updateGroups[groupIndex].Interval; }

        public bool RemoveAsyncUpdateGroup(UInt16 groupIndex)
        {
            if (!_updateGroups.Keys.Contains(groupIndex))
                return false;
            AsyncVarUpdateGroup varGroup;
            _updateGroups.TryRemove(groupIndex, out varGroup);
            varGroup.Dispose();
            return true;
        }

        public bool AddAsyncUpdateGroup(UInt16 groupIndex)
        {
            if (_updateGroups.Keys.Contains(groupIndex))
                return false;
            _updateGroups.TryAdd(groupIndex, new AsyncVarUpdateGroup(this, groupIndex));
            return true;
        }

        public AsyncVarUpdateGroup UpdateGroup(UInt16 groupIndex)
        {
            return _updateGroups[groupIndex];
        }

        public AsyncVarUpdateGroup this[UInt16 groupIndex]
        {
            get { return _updateGroups[groupIndex]; }
        }

        private sealed class SAsyncUpdateContainer
        {
            public UInt16 VarGroupIndex;
            public UInt16[] Addresses, Vars;
            public SAsyncUpdateContainer(UInt16 index, UInt16[] addresses, UInt16[] vars)
            { VarGroupIndex = index; Addresses = addresses; Vars = vars; }
        }
       
        private void AsyncVarUpdateCallback(UInt16 fastVarGroup, UInt16[] addresses, UInt16[] vars)
        {
            // gets called by SDIClient when fast var update has happened. Add to queue and wake WorkerThread
            _asyncUpdateContainers.Enqueue(new SAsyncUpdateContainer(fastVarGroup, addresses, vars));
            _asyncVarEvent.Set();
        }

        private void WorkerThread()
        {
            while (true)
            {
                if (_asyncUpdateContainers == null)
                    break;
                while (_asyncUpdateContainers.Count != 0)
                {
                    SAsyncUpdateContainer c;
                    if (!_asyncUpdateContainers.TryDequeue(out c))
                        break;
                    // Scale and then pass to Container
                    UInt16 groupIndex = c.VarGroupIndex;
                    AsyncVarUpdateGroup v;
                    lock (_updateGroups)
                    {
                        if (!_updateGroups.Keys.Contains(groupIndex))
                            continue;
                        v = _updateGroups[groupIndex];
                    }
                    if (v != null)
                        v.UpdateVals(c.Addresses, c.Vars);
                }
    
                _asyncVarEvent.WaitOne(); // Might want to have a timeout (ie twice expected interval length) to check working
            }
            _asyncVarEvent.Close();
            _asyncVarEvent = null;
            _workerThread = null;
        }
    }
}
