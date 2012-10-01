using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace WCFLibs
{
    public interface IServCallbackBase
    {
        [OperationContract(IsOneWay = true)]
        void ServerClosing();
    }
}
