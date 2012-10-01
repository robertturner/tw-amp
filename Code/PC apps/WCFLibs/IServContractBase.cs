using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace WCFLibs
{
    /* Notes:
     *	- http://msdn.microsoft.com/en-us/magazine/cc163537.aspx
     *	- http://msdn.microsoft.com/en-us/library/ms735103.aspx
     */


    [ServiceContract(SessionMode = SessionMode.Required,
        CallbackContract = typeof(IServCallbackBase))]
    public interface IServContractBase<TConnectData>
    {
        [OperationContract(IsInitiating = true)]
        bool Subscribe(TConnectData conData);

        [OperationContract(IsInitiating = false, IsTerminating = true)]
        bool Disconnect(bool allowClose);

    }
}
