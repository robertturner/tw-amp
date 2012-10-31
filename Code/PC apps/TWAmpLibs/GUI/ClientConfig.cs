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

namespace TWAmpLibs.GUI
{
    public partial class ClientConfig : Form
    {
        public ClientConfig()
        {
            InitializeComponent();
            textBoxServer.Text = TWClient.DefaultServer;
            checkBoxClientLog.Checked = TWClient.ClientLogConfig;
        }

        public TWClient ClientComms { get; set; }

        protected override void OnShown(EventArgs e)
        {
            toolStripStatusLabelStatus.Text = IsConnected ? ("Connected to " + textBoxServer.Text) : "Not Connected";
            ConnectedChanged();
            base.OnShown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (ClientComms != null)
                ClientComms.ServerClosed -= ClientComms_ServerClosed;
            base.OnFormClosed(e);
        }

        protected bool IsConnected { get { return ClientComms != null && !ClientComms.Closed; } }

        protected void ConnectedChanged()
        {
            ConnectedChanged(IsConnected);
        }

        protected bool _noUpdate = false;

        protected void ConnectedChanged(bool connected)
        {
            textBoxServer.Text = (connected && ClientComms.ServerAddress != null) ? 
                ClientComms.ServerAddress : TWClient.DefaultServer;
            buttonConnect.Enabled = !connected;
            buttonLoadDefault.Enabled = !connected;
            buttonDisconnect.Enabled = connected;
            comboBoxPorts.Items.Clear();
            if (connected)
            {
                ClientComms.ServerClosed += ClientComms_ServerClosed;
                ClientComms.ClientLog = TWClient.ClientLogConfig;
                UpdatePorts();
                int baud = ClientComms.GetBaud();
                if (baud > 0)
                {
                    _noUpdate = true;
                    numericUpDownBaud.Value = baud;
                    _noUpdate = false;
                }
                else
                    toolStripStatusLabelStatus.Text = "Couldn't get host baud!";
                checkBoxLogVerbose.Checked = ClientComms.LogVerbose;
                checkBoxServerLog.Checked = ClientComms.ServerLog;
            }
            else 
            {
                if (ClientComms != null)
                    ClientComms.ServerClosed -= ClientComms_ServerClosed;
            }
            groupBoxServer.Enabled = connected;
        }

        private void ClientComms_ServerClosed()
        {
            ConnectedChanged(false);
            if (!IsConnected)
                toolStripStatusLabelStatus.Text = "Disconnected";
        }

        private void buttonConnect_Click(object sender, EventArgs e)
        {
            if (IsConnected)
            {
                toolStripStatusLabelStatus.Text = "Already connected!";
            }
            else if (ClientComms != null)
            {
                TWClient.FailCodes status = ClientComms.Connect(textBoxServer.Text);
                if (status == TWClient.FailCodes.None)
                {
                    toolStripStatusLabelStatus.Text = "Connected to " + textBoxServer.Text;
                    ConnectedChanged();
                }
                else
                    toolStripStatusLabelStatus.Text = "Couldn't connect: \"" + status.ToString() + "\"";
            }
            else
            {
                toolStripStatusLabelStatus.Text = "No CommsProc to connect to!";
            }
        }

        private void buttonDisconnect_Click(object sender, EventArgs e)
        {
            if (!IsConnected)
            {
                toolStripStatusLabelStatus.Text = "Not connected!";
            }
            else if (ClientComms != null)
            {
                ClientComms.Close();
                toolStripStatusLabelStatus.Text = "Connection closed";
                ConnectedChanged();
            }
            else
            {
                toolStripStatusLabelStatus.Text = "No CommsProc to disconnect!";
            }
        }

        private void buttonLoadDefault_Click(object sender, EventArgs e)
        {
            textBoxServer.Text = TWClient.DefaultServer;
        }

        private void buttonSaveDefault_Click(object sender, EventArgs e)
        {
            TWClient.DefaultServer = textBoxServer.Text;
        }

        private bool updatingPortList = false;
        private void UpdatePorts()
        {
            string[] availablePorts = ClientComms.GetAvailableCommPorts();
            if (availablePorts == null)
            {
                toolStripStatusLabelStatus.Text = "Couldn't get list of available ports";
                return;
            }
            if (availablePorts.Length < 0)
            {
                toolStripStatusLabelStatus.Text = "No serial ports on host!";
                return;
            }
            string currentPort = ClientComms.GetCommPort();
            if (currentPort == null)
            {
                toolStripStatusLabelStatus.Text = "Couldn't get current port!";
                return;
            }

            comboBoxPorts.SuspendLayout();
            updatingPortList = true;
            {
                comboBoxPorts.Items.Clear();
                comboBoxPorts.Items.AddRange(availablePorts);

                if (availablePorts.Contains(currentPort))
                {
                    comboBoxPorts.SelectedItem = currentPort;
                    toolStripStatusLabelStatus.Text = "Current port is " + currentPort;
                }
                else
                {
                    comboBoxPorts.SelectedIndex = 0;
                    toolStripStatusLabelStatus.Text = "Current port (" + currentPort + ") is not in available list!";
                }
            }
            updatingPortList = false;
            comboBoxPorts.ResumeLayout();
        }

        private void numericUpDownBaud_ValueChanged(object sender, EventArgs e)
        {
            if (_noUpdate)
                return;
            if (!ClientComms.SetBaud((int)numericUpDownBaud.Value))
            {
                toolStripStatusLabelStatus.Text = "Couldn't update host baud rate";
            }
        }

        private void comboBoxPorts_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingPortList || comboBoxPorts.SelectedIndex < 0)
                return;
            if (!ClientComms.SetCommPort((string)comboBoxPorts.SelectedItem))
            {
                toolStripStatusLabelStatus.Text = "Couldn't update host comm port";
            }
        }

        private void buttonUpdatePorts_Click(object sender, EventArgs e)
        {
            UpdatePorts();
        }

        private void buttonEnumerate_Click(object sender, EventArgs e)
        {
            if (comboBoxPorts.SelectedIndex > 0 &&
                ClientComms.SetCommPort((string)comboBoxPorts.SelectedValue) &&
                ClientComms.SetBaud((int)numericUpDownBaud.Value) && 
                ClientComms.Enumerate())
                toolStripStatusLabelStatus.Text = "Successfully opened host port";
            else
                toolStripStatusLabelStatus.Text = "Couldn't open host port";
        }

        private void buttonClosePort_Click(object sender, EventArgs e)
        {
            if (ClientComms.ClosePort())
                toolStripStatusLabelStatus.Text = "Port successfully closed";
            else
                toolStripStatusLabelStatus.Text = "Couldn't close host port!";
        }

        private void checkBoxLogVerbose_CheckedChanged(object sender, EventArgs e)
        {
            ClientComms.LogVerbose = checkBoxLogVerbose.Checked;
        }

        private void checkBoxServerLog_CheckedChanged(object sender, EventArgs e)
        {
            ClientComms.ServerLog = checkBoxServerLog.Checked;
        }

        private void checkBoxClientLog_CheckedChanged(object sender, EventArgs e)
        {
            if (IsConnected)
                ClientComms.ClientLog = checkBoxClientLog.Checked;
            TWClient.ClientLogConfig = checkBoxClientLog.Checked;
        }

    }
}
