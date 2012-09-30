using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.Threading;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
    [CallbackBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    internal class ClientProcCallbacks : IServProcCallbacks, IDisposable
    {
        protected TWClient _parent;
        private SynchronizationContext _syncContext;

        public ClientProcCallbacks(TWClient parent, SynchronizationContext syncContext)
        {
            _parent = parent;
            _syncContext = syncContext;
        }

        public void ServerClosing()
        {
            _syncContext.Post(delegate
            {
                _parent.serverClosing();
            }, null);
        }

        public void DevsChanged(NodeID[] nodes)
        {
            _syncContext.Post(delegate
            {
                _parent.devsChanged(nodes);
            }, null);
        }

        public void CmdSentToDev(BmsCmdItem cmd)
        {
            _syncContext.Post(delegate
            {
                _parent.cmdSentToDev(cmd);
            }, null);
        }

        public void CmdResponse(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            _syncContext.Post(delegate
            {
                _parent.cmdResponse(src, sentCmd, receivedCmd, rxData,timespan);
            }, null);
        }

        public void CmdResponseFromOther(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            _syncContext.Post(delegate
            {
                _parent.cmdResponseFromOther(src, sentCmd, receivedCmd, rxData, timespan);
            }, null);
        }

        public void CmdUnexpected(byte src, BmsProc.Cmd cmd, byte[] rxData)
        {
            _syncContext.Post(delegate
            {
                _parent.cmdUnexpected(src, cmd, rxData);
            }, null);
        }

		public void Dispose()
		{

		}

        public bool ProcPaused()
        {
            throw new Exception("Not sure what to do now!");
            return false;
        }
    }
}
