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

        public ClientProcCallbacks(TWClient parent)
        {
            _parent = parent;
        }

        public void NewDev(byte devID)
        {
            
        }

        public void CmdSentToDev(byte devID, BmsCmdItem cmd)
        {

        }

		public void Dispose()
		{

		}
    }


}
