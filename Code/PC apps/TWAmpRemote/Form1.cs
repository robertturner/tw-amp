using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TWAmpLibs;
using TWAmpLibs.CommsService;
using EVLibs.Bms;

namespace TWAmpRemote
{
    public partial class Form1 : Form
    {
        private TWClient _comms = null;
        private TWAmpDev _twAmp = null;

        public Form1()
        {
            InitializeComponent();
            dataGridViewKnownNodes.AutoGenerateColumns = false;
        }


        private void button1_Click(object sender, EventArgs e)
        {
            if (_comms != null)
            {
                MessageBox.Show("Already open!");
                return;
            }

            _twAmp = new TWAmpDev();
            _twAmp.DoneGetIncrementingValue += _twAmp_DoneGetIncrementingValue;

            BmsProc.DevType[] devs = new BmsProc.DevType[] { _twAmp.Dev };

            _comms = new TWClient(devs);
            dataGridViewKnownNodes.DataSource = _comms.KnownNodes;
            _comms.ServerClosed = serverClosed;
            TWClient.FailCodes res = _comms.Connect(textBoxServer.Text);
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

            if (!_comms.Config(textBoxCommPort.Text, int.Parse(textBoxBaud.Text)))
            {
                _comms.Close();
                _comms = null;
                MessageBox.Show("Config (enumerate) failed");
            }
            _twAmp.Proc = _comms;
        }

        private void serverClosed()
        {
            _comms = null;
            Invoke((Action)delegate()
            {
                this.textBox2.Text += @"
Server closed!";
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
        private void _twAmp_DoneGetIncrementingValue(bool successful, object state, string sender, TimeSpan timespan, byte val)
        {
            if (successful)
            {
                this.textBox2.Text += @"
Res: " + val.ToString();
            }
        }
#endif

        private void buttonTest1_Click(object sender, EventArgs e)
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
            _twAmp.BeginGetIncrementingValue(selNode, asyncCallback, this);
#else
            if (!_twAmp.SendGetIncrementingVal(selNode, false, this))
                MessageBox.Show("Couldn't send message!");
#endif
        }
    }
}
