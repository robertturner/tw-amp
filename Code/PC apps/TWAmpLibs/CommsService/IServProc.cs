using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using EVLibs.Bms;
using WCFLibs;

namespace TWAmpLibs.CommsService
{
	/* Notes:
	 *	- http://msdn.microsoft.com/en-us/magazine/cc163537.aspx
	 *	- http://msdn.microsoft.com/en-us/library/ms735103.aspx
	 */


    [ServiceContract(SessionMode=SessionMode.Required,
        CallbackContract = typeof(IServProcCallbacks))]
    [ServiceKnownType(typeof(Dictionary<byte, BmsProc.Cmd[]>))]
    internal interface IServProc : IServContractBase<Dictionary<byte, BmsProc.Cmd[]>>
    {
#if false
        // Service commands
        [OperationContract(IsInitiating = true)]
        bool Subscribe(Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds);

        [OperationContract(IsInitiating = false, IsTerminating = true)]
        bool Disconnect(bool allowClose);
#endif
        // Comms interface control
        [OperationContract(IsInitiating = false)]
        string[] AvailableCommPorts();


        [OperationContract(IsInitiating = false)]
        int GetBaud();
        [OperationContract(IsInitiating = false)]
        bool SetBaud(int baud);

        [OperationContract(IsInitiating = false)]
        string GetCommPort();
        [OperationContract(IsInitiating = false)]
        bool SetCommPort(string port);

        [OperationContract(IsInitiating = false)]
        bool ClosePort();

        bool ClientLog
        {
            [OperationContract(IsInitiating = false)]
            get;
            [OperationContract(IsInitiating = false)]
            set;
        }

        bool ServerLog
        {
            [OperationContract(IsInitiating = false)]
            get;
            [OperationContract(IsInitiating = false)]
            set;
        }

        bool LogVerbose
        {
            [OperationContract(IsInitiating = false)]
            get;
            [OperationContract(IsInitiating = false)]
            set;
        }

        // Dev commands
        [OperationContract(IsInitiating = false)]
        bool Enumerate();

        [OperationContract(IsInitiating = false)]
        byte[] GetKnownDevs();

        [OperationContract(IsInitiating = false)]
        bool AddCmd(BmsCmdItem item);
    }

    internal interface IServProcCallbacks : IServCallbackBase
    {
        [OperationContract(IsOneWay = true)]
        void Log(string text);

        // General event for for handling devs
        [OperationContract(IsOneWay = true)]
        void DevsChanged(NodeID[] nodes);

        [OperationContract(IsOneWay = true)]
        void CmdSentToDev(BmsCmdItem cmd, string sessionID);

        [OperationContract(IsOneWay = true)]
        void CmdResponse(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan);

        [OperationContract(IsOneWay = true)]
        void CmdResponseFromOther(byte srcDev, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan, string sessionID);

        [OperationContract(IsOneWay = true)]
        void CmdUnexpected(byte src, BmsProc.Cmd cmd, byte[] rxData);

        [OperationContract]
        bool ProcPaused();
    }

}
