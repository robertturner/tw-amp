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
        protected CommsConfigMenu _configMenu = new CommsConfigMenu();
        private LogViewer _logViewer = new LogViewer();

        protected TWAmpManager _devMan = null;

        protected bool formLoaded = false;


        public Form1()
        {
            InitializeComponent();
            menuStrip1.Items.Add(_configMenu);
            _configMenu.SelectedNodeChanged += _configMenu_SelectedNodeChanged;
            _logViewer.FormClosing += _logViewer_FormClosing;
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
                    _comms.ServerClosed += serverClosed;
                    _twAmp.Proc = _comms;
                    _twAmp.CmdDone += _twAmp_CmdDone;
                }
                return _comms;
            }
        }


        private void serverClosed()
        {
            _comms = null;
            Invoke((Action)delegate()
            {
                Log("Server closed!");
            });
        }

        protected BmsProc.DevType selectedDevType = null;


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

        private void _configMenu_SelectedNodeChanged(BmsProc.BmsNode node)
        {
            if (_devMan != null)
            {
                _devMan.Dispose();
                _devMan = null;
            }
            _devMan = new TWAmpManager(_twAmp, node);
            _devMan.Log += Log;
            _devMan.ParamNumChanged += _devMan_ParamNumChanged;
            _devMan.ParamChanged += _devMan_ParamChanged;
            _devMan.Init();
        }

        private async void buttonTest1_Click(object sender, EventArgs e)
        {
            BmsProc.BmsNode selNode = _configMenu.SelectedNode;
            if (selNode == null)
                MessageBox.Show("No node selected");

            TWAmpDev.GetIncCmdEventArgs res = await _twAmp.GetIncrementingVal(selNode, false);
            if (res.Sent == false)
                MessageBox.Show("Couldn't send message!");
            else
            {
                Log("Got incrementing val: " + res.Val.ToString());
            }
        }


        private void _twAmp_CmdDone(BmsProc.BmsNode node, DevProcBase.CmdEventArgs args)
        {

        }

        private void _devMan_ParamNumChanged(TWAmpManager sender, BmsProc.BmsNode node, int numParams, bool allFound)
        {
            _devMan.InitParam(TWAmpManager.Params.VOLUME_DB);
        }

        private void _devMan_ParamChanged(TWAmpManager sender, BmsProc.BmsNode node, TWAmpManager.Params param, float value)
        {
            switch (param)
            {
                case TWAmpManager.Params.VOLUME_DB:
                    {

                    }
                    break;
                case TWAmpManager.Params.AMP_BASS:
                    break;
            }
        }

        private void numericUpDownVol_ValueChanged(object sender, EventArgs e)
        {

        }

        protected void Log(string text) { Log(text, null); }

        protected void Log(string text, params object[] args)
        {
            if (args != null && args.Length > 0)
                text = String.Format(text, args);
            _logViewer.AppendText(text);
        }

        private void viewLogToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _logViewer.Show();
        }

        private void _logViewer_FormClosing(object sender, EventArgs e)
        {
            LogViewer oldLogger = _logViewer;
            _logViewer = new LogViewer();
            _logViewer.Lines = oldLogger.Lines;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _configMenu.Load(Connection);
            formLoaded = true;
        }


        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private async void buttonI2Ctx_Click(object sender, EventArgs e)
        {
            string[] split = textBoxTxData.Text.Split(',').Select(sVal => sVal.Trim()).ToArray();
            byte[] txData;
            try
            {
                txData = split.Select(byte.Parse).ToArray();
            }
            catch
            {
                txData = new byte[0];
            }

            BmsProc.BmsNode selNode = _configMenu.SelectedNode;
            if (selNode == null)
                MessageBox.Show("No node selected");

            TWAmpDev.I2CTransferArgs res = await _twAmp.I2CTransfer(selNode, false, 
                (byte)numericUpDownAddr.Value,
                txData,
                (byte)numericUpDownRxLen.Value);
            if (res.Sent == false)
                MessageBox.Show("Couldn't send message!");
            else
            {
                if (res.DevStatus == TWAmpDev.I2CTransferArgs.I2CDevStatus.NotRunning)
                {
                    Log("I2C resp: 0x{0:X}, resp: {1}", 
                        res.DevAddress, 
                        BmsProc.ByteArrayToString(res.RxData));
                }
                else
                    Log("I2C transer failed. Status: {0}", res.DevStatus);
            }
        }


        private void devCmdToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }






        

    }
}
