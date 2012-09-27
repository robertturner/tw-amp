using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
    [CallbackBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    internal class ClientProcCallbacks : IServProcCallbacks, IDisposable
    {
        protected TWClient _parent;
        private Action<BmsProc.BmsNode[]> _devsChanged;

        public ClientProcCallbacks(TWClient parent, Action<BmsProc.BmsNode[]> devsChanged)
        {
            _parent = parent;
            _devsChanged = devsChanged;
        }

        public void DevsChanged(BmsProc.BmsNode[] nodes)
        {
            if (_devsChanged != null)
                _devsChanged(nodes);
        }

        public void CmdSentToDev(BmsCmdItem cmd)
        {

        }

        public void CmdResponse(byte src, BmsCmdItem sentCmd, byte[] rxData, TimeSpan timespan)
        {
        }

        public void CmdResponseFromOther(byte src, BmsCmdItem sentCmd, byte[] rxData, TimeSpan timespan)
        {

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
