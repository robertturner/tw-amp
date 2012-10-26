using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;
using TWAmpLibs;
using TWAmpLibs.CommsService;
using TWAmpLibs.GUI;
using EVLibs.Bms;

namespace TWAmpRemote
{
    public partial class Form1 : Form
    {
        private TWClient _comms = null;
        private TWAmpDev _twAmp = null;

        protected bool formLoaded = false;

        public Form1()
        {
            InitializeComponent();
            dataGridViewKnownNodes.AutoGenerateColumns = false;
        }

        private TWClient Connection
        {
            get
            {
                if (_comms == null)
                {
                    _twAmp = new TWAmpDev();
                    //_twAmp.DoneGetIncrementingValue += _twAmp_DoneGetIncrementingValue;
                    //_twAmp.DoneGetParam += new TWAmpDev.GetParamVarHandler(_twAmp_DoneGetParam);

                    BmsProc.DevType[] devs = new BmsProc.DevType[] { _twAmp.Dev };

                    _comms = new TWClient(devs);
                    dataGridViewKnownNodes.DataSource = _comms.KnownNodes;
                    _comms.KnownNodes.ListChanged += new ListChangedEventHandler(KnownNodes_ListChanged);
                    _comms.ServerClosed += serverClosed;
                    _twAmp.Proc = _comms;
                }
                return _comms;
            }
        }

        void KnownNodes_ListChanged(object sender, ListChangedEventArgs e)
        {
            selectDevToolStripMenuItem.DropDownItems.Clear();
            foreach (BmsProc.BmsNode n in Connection.KnownNodes)
            {
                ToolStripMenuItem i = new ToolStripMenuItem(n.Address.ToString() + ": " + n.Type.ToString() + " (" + n.SignatureString + ")");
                i.Tag = n.Address;
                selectDevToolStripMenuItem.DropDownItems.Add(i);
            }
        }

#if false
        private void button1_Click(object sender, EventArgs e)
        {
            if (_comms != null)
            {
                MessageBox.Show("Already open!");
                return;
            }

            TWClient comms = Connection;

            TWClient.FailCodes res = comms.Connect(textBoxServer.Text);
            if (res != TWClient.FailCodes.None)
            {
                if (res == TWClient.FailCodes.EndpointNotFound)
                    MessageBox.Show("Host not found.");
                else if (res == TWClient.FailCodes.Timeout)
                    MessageBox.Show("Connection timeout");
                else
                    throw new Exception("Unknown & unhandled cause!");
                _comms.Close();
                _comms = null;
                return;
            }
            _comms.ServerLog = true;


            //if (!_comms.Config(textBoxCommPort.Text, int.Parse(textBoxBaud.Text)))
            if (!_comms.Enumerate())
            {
                _comms.Close();
                _comms = null;
                MessageBox.Show("Config (enumerate) failed");
            }
            _twAmp.Proc = _comms;
        }
#else
        protected bool Connect()
        {
            TWClient.FailCodes status = Connection.Connect(TWClient.DefaultServer);
            if (status == TWClient.FailCodes.None)
            {
                Log("Connected to " + TWClient.DefaultServer);
                if (!Connection.Enumerate())
                    Log("Couldn't enumerate devices!");
                else
                    return true;
            }
            else
                Log("Couldn't connect: \"" + status.ToString() + "\"");
            return false;
        }
#endif

        private void serverClosed()
        {
            _comms = null;
            Invoke((Action)delegate()
            {
                Log("Server closed!");
            });
        }

        protected BmsProc.DevType selectedDevType = null;

        private void dataGridViewKnownNodes_SelectionChanged(object sender, EventArgs e)
        {
            BmsProc.BmsNode selNode = null;
            if (dataGridViewKnownNodes.SelectedRows.Count != 0)
            {
                selNode = dataGridViewKnownNodes.SelectedRows[0].DataBoundItem as BmsProc.BmsNode;
            }

            if (selNode == null)
            {
                selectedDevType = null;
                listBoxCmds.Items.Clear();
            }
            else
            {
                // Only update cmds if different dev type selected
                if (selNode.Type == selectedDevType)
                    return;
                selectedDevType = selNode.Type;
                BmsProc.Cmd[] cmds = selectedDevType.Cmds.Values.ToArray();
                listBoxCmds.Items.Clear();
                listBoxCmds.Items.AddRange(cmds);
            }
        }

        private void buttonRun_Click(object sender, EventArgs e)
        {
            if (_comms == null)
                return;
            BmsProc.Cmd cmd = listBoxCmds.SelectedItem as BmsProc.Cmd;
            if (cmd == null)
                return;

            byte addr = BmsMaster.BMS_BROADCAST;
            BmsProc.BmsNode selNode = null;
            if (dataGridViewKnownNodes.SelectedRows.Count != 0)
            {
                selNode = dataGridViewKnownNodes.SelectedRows[0].DataBoundItem as BmsProc.BmsNode;
                if (selNode != null)
                    addr = selNode.Address;
            }
            byte[] expectedResps;
            /*if (forwarding)
                expectedResps = BmsProc.ExpectedForwardingAddresses(addr);
            else*/
                expectedResps = new byte[] { addr };

            _comms.AddCmd(new BmsCmdItem(cmd, addr, null, expectedResps, null));
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
#if false
            if (_c != null)
            {
                _c.Close();
                _c = null;
            }
#endif
        }

 #if true
        private void _twAmp_DoneGetIncrementingValue(TWAmpDev.CmdRespState respState, object state, string sender, TimeSpan timespan, byte val)
        {
            if (respState == TWAmpDev.CmdRespState.Successful)
            {
                sender = (sender == null) ? "[Us]" : sender;
                Log("Sender " + sender + " got incrementing val: " + val.ToString());
            }
            else
                MessageBox.Show("GetIncrementingVal not successful: " + respState.ToString());
        }
#endif

        private async void buttonTest1_Click(object sender, EventArgs e)
        {
            byte addr = BmsMaster.BMS_BROADCAST;
            BmsProc.BmsNode selNode = null;
            if (dataGridViewKnownNodes.SelectedRows.Count != 0)
            {
                selNode = dataGridViewKnownNodes.SelectedRows[0].DataBoundItem as BmsProc.BmsNode;
                if (selNode != null)
                    addr = selNode.Address;
            }

#if false
            if (!_twAmp.SendGetIncrementingVal(selNode, false, _twAmp_DoneGetIncrementingValue, this))
                MessageBox.Show("Couldn't send message!");
#else
            GetIncCommsRes res = await GetIncrementingVal(selNode, false);
            if (res.Sent == false)
                MessageBox.Show("Couldn't send message!");
            else
            {

            }
#endif
        }

        private void _twAmp_DoneGetParam(TWAmpDev.CmdRespState respState, object state, string sender, TimeSpan timespan, UInt16 idx, float val, BmsProc.ParamTypes type)
        {
            if (respState == TWAmpDev.CmdRespState.Successful)
            {
                sender = (sender == null) ? "[Us]" : sender;
                Log("Sender " + sender + " got param idx " + idx.ToString() + ", val: " + val.ToString());
            }
            else
                MessageBox.Show("GetParam not successful: " + respState.ToString());
        }

        private void buttonTest2_Click(object sender, EventArgs e)
        {
            byte addr = BmsMaster.BMS_BROADCAST;
            BmsProc.BmsNode selNode = null;
            if (dataGridViewKnownNodes.SelectedRows.Count != 0)
            {
                selNode = dataGridViewKnownNodes.SelectedRows[0].DataBoundItem as BmsProc.BmsNode;
                if (selNode != null)
                    addr = selNode.Address;
            }
            UInt16 index = 0;
            //if (!_twAmp.SendGetParam(selNode, false, this, index))
                MessageBox.Show("Couldn't send message!");
        }

        private void commsConfigToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ClientConfig config = new ClientConfig();
            config.ClientComms = Connection;
            config.ShowDialog();
        }

        private void connectOnStartupToolStripMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            if (!formLoaded)
                return;
            TWClient.ConnectOnStartup = connectOnStartupToolStripMenuItem.Checked;
        }

        protected void Log(string str)
        {
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            bool con = TWClient.ConnectOnStartup;
            connectOnStartupToolStripMenuItem.Checked = con;
            if (con)
            {
                Connect();
            }
            formLoaded = true;
        }

        protected class CommsRes
        {
            public bool Sent { get; protected set; }
            public string Sender { get; protected set; }
            public TWAmpDev.CmdRespState RespState { get; protected set; }
            public TimeSpan TimeSpan { get; protected set; }
            public CommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan)
            { Sent = sent; Sender = sender; RespState = respState; TimeSpan = timespan; }
        }

        protected class GetIncCommsRes : CommsRes
        {
            public byte Val { get; protected set; }
            public GetIncCommsRes(bool sent, string sender, TWAmpDev.CmdRespState respState, TimeSpan timespan, byte val)
                : base(sent, sender, respState, timespan)
            { Val = val; }
        }

        protected Task<GetIncCommsRes> GetIncrementingVal(BmsProc.BmsNode node, bool forward)
        {
            return Task.Run(() =>
                {
                    var t = new TaskCompletionSource<GetIncCommsRes>();
                    if (!_twAmp.SendGetIncrementingVal(node, forward, (respState, callerState, sender, timespan, val) =>
                        {
                            t.TrySetResult(new GetIncCommsRes(true, sender, respState, timespan, val));
                        }, this))
                        t.TrySetResult(new GetIncCommsRes(false, "Us", TWAmpDev.CmdRespState.ServerNoRecognise, TimeSpan.MinValue, 0));
                    return t.Task;
                });
        }

    }
}
