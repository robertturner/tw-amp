using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using EVLibs.Bms;

namespace TWAmpLibs.CommsService
{
	/* Notes:
	 *	- http://msdn.microsoft.com/en-us/magazine/cc163537.aspx
	 *	- http://msdn.microsoft.com/en-us/library/ms735103.aspx
	 */


    [ServiceContract(SessionMode=SessionMode.Required,
        CallbackContract = typeof(IServProcCallbacks))]
    [ServiceKnownType(typeof(Dictionary<byte, BmsProc.Cmd[]>))]
    internal interface IServProc
    {
        // Service commands
        [OperationContract(IsInitiating = true)]
        bool Connect(Dictionary<byte, BmsProc.Cmd[]> knownDevsCmds);

        [OperationContract(IsInitiating = false, IsTerminating = true)]
        bool Disconnect(bool allowClose);

        // Comms interface control
        [OperationContract(IsInitiating = false)]
        string[] AvailableCommPorts();

        int Baud
        {
            [OperationContract(IsInitiating = false)]
            get;
            [OperationContract(IsInitiating = false)]
            set;
        }

        string CommPort
        {
            [OperationContract(IsInitiating = false)]
            get;
            [OperationContract(IsInitiating = false)]
            set;
        }

        [OperationContract(IsInitiating = false)]
        bool ClosePort();

        bool Log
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
        void AddCmd(BmsCmdItem item);
    }

    internal interface IServProcCallbacks
    {

        // General event for for handling devs
        [OperationContract(IsOneWay = true)]
        void DevsChanged(NodeID[] nodes);

        [OperationContract(IsOneWay = true)]
        void CmdSentToDev(BmsCmdItem cmd);

        [OperationContract(IsOneWay = true)]
        void CmdResponse(byte src, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan);

        [OperationContract(IsOneWay = true)]
        void CmdResponseFromOther(byte srcDev, BmsCmdItem sentCmd, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timespan);

        [OperationContract(IsOneWay = true)]
        void CmdUnexpected(byte src, BmsProc.Cmd cmd, byte[] rxData);

        [OperationContract]
        bool ProcPaused();
    }

}
