using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using TWAmpLibs;
using TWAmpLibs.CommsService;
using EVLibs.Bms;

namespace TWAmpLibs.GUI
{
    public class CommsConfigMenu : ToolStripMenuItem
    {
        protected ToolStripMenuItem _commsConfigToolStripMenuItem = new ToolStripMenuItem();
        protected ToolStripMenuItem _connectOnStartupToolStripMenuItem = new ToolStripMenuItem();
        protected ToolStripMenuItem _selectDevToolStripMenuItem = new ToolStripMenuItem();
        protected TWClient _client = null;

        public static readonly string ConfigDefaultDevName = "ClientDevName";
        public static readonly string DefaultDefaultDevName = "TYPE_TWAMP";
        public static readonly string ConfigDefaultDevID = "ClientDevID";
        public static readonly int DefaultDefaultDevID = 1;


        public CommsConfigMenu()
        {
            Text = "&Comms";
            Name = "configToolStripMenuItem";

            DropDownItems.AddRange(new ToolStripItem[] {
                _commsConfigToolStripMenuItem,
                _connectOnStartupToolStripMenuItem,
                _selectDevToolStripMenuItem});

            _commsConfigToolStripMenuItem.Name = "commsConfigToolStripMenuItem";
            _commsConfigToolStripMenuItem.Text = "Comms Config";
            _commsConfigToolStripMenuItem.Click += commsConfigToolStripMenuItem_Click;

            _connectOnStartupToolStripMenuItem.CheckOnClick = true;
            _connectOnStartupToolStripMenuItem.Name = "connectOnStartupToolStripMenuItem";
            _connectOnStartupToolStripMenuItem.Text = "Connect On Startup";
            _connectOnStartupToolStripMenuItem.CheckedChanged += connectOnStartupToolStripMenuItem_CheckedChanged;

            _selectDevToolStripMenuItem.Name = "selectDevToolStripMenuItem";
            _selectDevToolStripMenuItem.Text = "Select Dev";
        }

        protected bool Connect()
        {
            if (_client == null)
                return false;
            TWClient.FailCodes status = _client.Connect(TWClient.DefaultServer);
            if (status == TWClient.FailCodes.None)
            {
                if (Log != null) Log("Connected to " + TWClient.DefaultServer);
                _client.ClientLog = TWClient.ClientLogConfig;
                if (!_client.Enumerate())
                    if (Log != null) Log("Couldn't enumerate devices!");
                else
                    return true;
            }
            else
                if (Log != null) Log("Couldn't connect: \"" + status.ToString() + "\"");
            return false;
        }

        public event Action<string> Log;

        public static string DefaultDevName
        {
            get
            {
                string val;
                if (!TWConfig.ReadString(ConfigDefaultDevName, out val))
                {
                    val = DefaultDefaultDevName;
                    TWConfig.WriteString(ConfigDefaultDevName, val);
                }
                return val;
            }
            set
            {
                TWConfig.WriteString(ConfigDefaultDevName, value);
            }
        }

        public static int DefaultDevID
        {
            get
            {
                int val;
                if (!TWConfig.ReadInt(ConfigDefaultDevID, out val))
                {
                    val = DefaultDefaultDevID;
                    TWConfig.WriteInt(ConfigDefaultDevID, val);
                }
                return val;
            }
            set
            {
                TWConfig.WriteInt(ConfigDefaultDevID, value);
            }
        }

        public event Action<BmsProc.BmsNode> SelectedNodeChanged;

        protected bool _loaded = false;
        public void Load(TWClient client)
        {
            _client = client;
            _client.KnownNodes.ListChanged += KnownNodes_ListChanged;
            bool con = TWClient.ConnectOnStartup;
            _connectOnStartupToolStripMenuItem.Checked = con;
            if (con)
            {
                Connect();
            }
            _loaded = true;
        }

        private void commsConfigToolStripMenuItem_Click(object sender, EventArgs args)
        {
            ClientConfig config = new ClientConfig();
            config.ClientComms = _client;
            config.ShowDialog();
        }

        private void connectOnStartupToolStripMenuItem_CheckedChanged(object sender, EventArgs args)
        {
            if (!_loaded)
                return;
            TWClient.ConnectOnStartup = _connectOnStartupToolStripMenuItem.Checked;
        }

        private void KnownNodes_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (_client == null)
                return;
            _selectDevToolStripMenuItem.DropDownItems.Clear();
            foreach (BmsProc.BmsNode n in _client.KnownNodes)
            {
                ToolStripMenuItem i = new ToolStripMenuItem(n.Address.ToString() + ": " + n.Type.ToString() + " (" + n.SignatureString + ")");
                i.Tag = n;
                //i.CheckOnClick = true;
                if (n.Address == DefaultDevID && n.Type.ToString() == DefaultDevName)
                {
                    i.Checked = true;
                    if (SelectedNodeChanged != null)
                        SelectedNodeChanged(n);
                }
                i.Click += selectedDevChanged;
                _selectDevToolStripMenuItem.DropDownItems.Add(i);
            }

        }

        public BmsProc.BmsNode SelectedNode
        {
            get
            {
                foreach (ToolStripMenuItem mi in _selectDevToolStripMenuItem.DropDownItems)
                {
                    if (mi.Checked)
                        return mi.Tag as BmsProc.BmsNode;
                }
                return null;
            }
        }

        bool _updating = false;
        private void selectedDevChanged(object sender, EventArgs args)
        {
            if (_updating)
                return;
            ToolStripMenuItem i = sender as ToolStripMenuItem;
            BmsProc.BmsNode n = i.Tag as BmsProc.BmsNode;
            if (i == null || n == null)
                throw new Exception("Bug!");
            _updating = true;
            if (!i.Checked)
            {
                foreach (ToolStripMenuItem mi in _selectDevToolStripMenuItem.DropDownItems)
                    mi.Checked = false;
                i.Checked = true;
                DefaultDevID = n.Address;
                DefaultDevName = n.Type.ToString();
                if (SelectedNodeChanged != null)
                    SelectedNodeChanged(n);
            }
            _updating = false;
        }
    }
}
