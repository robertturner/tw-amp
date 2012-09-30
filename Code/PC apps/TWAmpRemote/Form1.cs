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
        TWClient _c = null;

        public Form1()
        {
            InitializeComponent();
            dataGridViewKnownNodes.AutoGenerateColumns = false;
        }

        TWAmpDev twAmp = null;

        private void button1_Click(object sender, EventArgs e)
        {
            if (_c != null)
            {
                MessageBox.Show("Already open!");
                return;
            }

            /*
                        dev = new BmsProc.DevType(((Devs)devID).ToString(), devID, TWAmpCmdHandler);
                        foreach (TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAMP_CMDS)))
                        {
                            dev.Cmds.Add((byte)cmd, new BmsProc.Cmd(cmd.ToString(), (byte)cmd));
                        }

*/
            twAmp = new TWAmpDev();

            BmsProc.DevType[] devs = new BmsProc.DevType[] { twAmp.Dev };

            _c = new TWClient(devs);
            dataGridViewKnownNodes.DataSource = _c.KnownNodes;
            _c.ServerClosed = serverClosed;
            if (!_c.Connect(textBoxServer.Text))
            {
                MessageBox.Show("Couldn't connect");
                _c.Close();
                _c = null;
                return;
            }
            _c.ServerLog = true;

            if (!_c.Config(textBoxCommPort.Text, int.Parse(textBoxBaud.Text)))
            {
                _c.Close();
                _c = null;
                MessageBox.Show("Config (enumerate) failed");
            }
            twAmp.Proc = _c;
        }

        private void serverClosed()
        {
            _c = null;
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
            if (_c == null)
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

            _c.AddCmd(new BmsCmdItem(cmd, addr, null, expectedResps, null));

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

        private void asyncCallback(IAsyncResult ar)
        {
            byte res;
            bool ok = twAmp.EndGetIncrementingValue(ar, out res);
            if (ok)
            {
                Invoke((Action)delegate() { this.textBox2.Text += @"
Res: " + res.ToString(); });
            }
        }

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
            byte[] expectedResps;
            /*if (forwarding)
                expectedResps = BmsProc.ExpectedForwardingAddresses(addr);
            else*/
                expectedResps = new byte[] { addr };


            twAmp.BeginGetIncrementingValue(selNode, asyncCallback, this);
        }
    }
}
