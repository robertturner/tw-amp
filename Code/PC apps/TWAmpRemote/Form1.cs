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
            _c = new TWClient();
            Dictionary<byte, BmsProc.Cmd[]> devs = new Dictionary<byte, BmsProc.Cmd[]>();
            List<BmsProc.Cmd> cmds = new List<BmsProc.Cmd>(Enum.GetValues(typeof(TWAmpComms.TWAMP_CMDS)).Length);
            foreach (TWAmpComms.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpComms.TWAMP_CMDS)))
            {
                cmds.Add(new BmsProc.Cmd(cmd.ToString(), (byte)cmd));
            }
            devs.Add((byte)TWAmpComms.Devs.TYPE_TWAMP, cmds.ToArray());
            if (!_c.Connect(textBoxServer.Text, devs))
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
