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

        protected void clientFault(Exception e)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.clientFault(e);
                }, null);
            }
            catch
            {
                // ?!!??!
            }
        }

        public void Log(string text)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.log(text);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void ServerClosing()
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.serverClosing();
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void DevsChanged(NodeID[] nodes)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.devsChanged(nodes);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void CmdSentToDev(BmsCmdItem cmd, string sessionID)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.cmdSentToDev(cmd, sessionID);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void CmdResponse(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.cmdResponse(src, sentCmd, receivedCmd, rxData,timespan);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void CmdResponseFromOther(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan, string sessionID)
        {
            try
            {
                _syncContext.Post(delegate
                {
                    _parent.cmdResponseFromOther(src, sentCmd, receivedCmd, rxData, timespan, sessionID);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

        public void CmdUnexpected(byte src, BmsProc.Cmd cmd, byte[] rxData)
        {
            try
            {
               _syncContext.Post(delegate
                {
                    _parent.cmdUnexpected(src, cmd, rxData);
                }, null);
            }
            catch (Exception e)
            {
                clientFault(e);
            }
        }

		public void Dispose()
		{

		}

        public bool ProcPaused()
        {
            //throw new Exception("Not sure what to do now!");
            return false;
        }
    }
}
