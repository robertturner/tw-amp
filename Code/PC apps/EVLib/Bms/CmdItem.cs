using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.ComponentModel;
using EVLibs.Bms;
using System.Runtime.Serialization;

namespace EVLibs.Bms
{
    [DataContract]
    [KnownType(typeof(Dictionary<byte, bool>))]
    public class BmsCmdItem : INotifyPropertyChanged
    {
        [DataMember]
        protected Dictionary<byte, bool> expectedRespAddresses;
        
        public BmsCmdItem(BmsProc.Cmd cmd, byte destAddr, byte[] txData, byte[] expectedResponseAddresses, object state)
        {
            TxData = txData;
            Cmd = cmd;
            DestAddr = destAddr;
            ExpectResp = expectedResponseAddresses != null && expectedResponseAddresses.Length > 0;
            expectedRespAddresses = new Dictionary<byte, bool>(ExpectResp ? (expectedResponseAddresses.Length) : 1);
            if (ExpectResp)
            {
                foreach (byte respAddr in expectedResponseAddresses)
                    expectedRespAddresses.Add(respAddr, false);
            }
            else
                expectedRespAddresses.Add(BmsMaster.BMS_BROADCAST, true);
            State = state;
        }

        public BmsCmdItem(BmsMaster.BaseCMDS cmd, byte destAddr, byte[] txData, byte[] expectedResponseAddresses, object state)
            : this(BmsProc.BmsMasterCmdAsCmd(cmd), destAddr, txData, expectedResponseAddresses, state)
        { }

        [DataMember]
        public byte[] TxData
        {
            get;
            protected set;
        }

        [DataMember]
        public bool Sent { get; set; }

        [DataMember]
        public BmsProc.Cmd Cmd
        {
            get;
            protected set;
        }

        public string CmdText { get { return CmdToString(Cmd); } }

        public static string CmdToString(BmsProc.Cmd command)
        {
            string str = command.Name;
            if ((command.CmdID & (int)BmsMaster.BaseCMDS.CMDS_FORWARD) != 0)
                str += " Fwd";
            return str;
        }

        public bool CmdForwarded { get { return (Cmd.CmdID & (int)BmsMaster.BaseCMDS.CMDS_FORWARD) != 0; } }

        [DataMember]
        public byte DestAddr
        {
            get;
            protected set;
        }

        public bool ExpectingThisAddr(byte addr) { return expectedRespAddresses.ContainsKey(addr); }

        public bool GotAllExpectedResps { get { return !expectedRespAddresses.ContainsValue(false); } }

        public void GotResp(byte address) { expectedRespAddresses[address] = true; }

        public int NumExpectedResps { get { return expectedRespAddresses.Count; } }

        public byte[] ExpectedAddresses { get { return expectedRespAddresses.Keys.ToArray(); } }

        public string DestText
        {
            get
            {
                switch (DestAddr)
                {
                    case BmsMaster.BMS_BROADCAST:
                        return "Broadcast";
                    case BmsMaster.BMS_NEXT_NODE:
                        return "Next Node";
                    default:
                        return DestAddr.ToString();
                }
            }
        }

        [DataMember]
        public bool ExpectResp
        {
            get;
            protected set;
        }

        [DataMember]
        protected byte txId;
        public byte TxID
        {
            get { return txId; }
            set
            {
                txId = value;
                NotifyPropertyChanged("TxID");
            }
        }

        [DataMember]
        public object State { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged(string info)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(info));
            }
        }
    }
}
