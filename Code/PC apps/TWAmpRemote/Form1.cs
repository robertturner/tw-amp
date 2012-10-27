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

        protected bool formLoaded = false;


        public Form1()
        {
            InitializeComponent();
            menuStrip1.Items.Add(_configMenu);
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

#if false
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

            }
        }


        private void _twAmp_CmdDone(object sender, DevProcBase.CmdEventArgs args)
        {

        }

        

        protected void Log(string str)
        {
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _configMenu.Load(Connection);
            formLoaded = true;
        }


        

    }
}
