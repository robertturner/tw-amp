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


        private void button1_Click(object sender, EventArgs e)
        {
            string[] split = textBoxDevs.Text.Split(',').Select(sVal => sVal.Trim()).ToArray();
            byte[] txDevs;
            try
            {
                txDevs = split.Select(byte.Parse).ToArray();
            }
            catch
            {
                MessageBox.Show("No devs!");
                return;
            }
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
            BmsProc.DevType dev = new BmsProc.DevType(TWAmpComms.Devs.TYPE_TWAMP.ToString(), (byte)TWAmpComms.Devs.TYPE_TWAMP, null);
            foreach (TWAmpComms.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpComms.TWAMP_CMDS)))
            {
                dev.Cmds.Add((byte)cmd, new BmsProc.Cmd(cmd.ToString(), (byte)cmd));
            }
            BmsProc.DevType[] devs = new BmsProc.DevType[] { dev };

            _c = new TWClient(devs);
            dataGridViewKnownNodes.DataSource = _c.KnownNodes;
            if (!_c.Connect(textBoxServer.Text))
            {
                MessageBox.Show("Couldn't connect");
                _c.Close();
                _c = null;
                return;
            }
            _c.Log = true;

            if (!_c.Config(textBoxCommPort.Text, int.Parse(textBoxBaud.Text)))
            {
                _c.Close();
                _c = null;
                MessageBox.Show("Config (enumerate) failed");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            _c.Do();

        }
    }
}
