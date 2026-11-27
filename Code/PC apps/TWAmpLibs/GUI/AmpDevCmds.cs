using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TWAmpLibs;
using TWAmpLibs.GUI;
using EVLibs.Bms;

namespace TWAmpLibs.GUI
{
    public partial class AmpDevCmds : Form
    {
        public AmpDevCmds()
        {
            InitializeComponent();
            foreach (TWAmpManager.Params param in Enum.GetValues(typeof(TWAmpManager.Params)))
            {
                comboBoxParams.Items.Add(param);
                comboBoxSetParams.Items.Add(param);
            }
            comboBoxParams.SelectedIndex = 0;
            comboBoxSetParams.SelectedIndex = 0;
            foreach (TWAmpManager.Vars var in Enum.GetValues(typeof(TWAmpManager.Vars)))
            {
                comboBoxVars.Items.Add(var);
            }
            comboBoxVars.SelectedIndex = 0;
            foreach (TWAmpManager.UIEvents ev in Enum.GetValues(typeof(TWAmpManager.UIEvents)))
            {
                checkBoxComboBoxEvents.Items.Add(ev);
                comboBoxForceEvent.Items.Add(ev);
            }
            comboBoxForceEvent.SelectedIndex = 0;
        }

        protected override void OnClosed(EventArgs e)
        {
            Log = null;
            base.OnClosed(e);
        }

        public TWAmpManager AmpDev { get; set; }

        private async void buttonI2Ctx_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");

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

            TWAmpDev.I2CTransferArgs res = await AmpDev.AmpDev.I2CTransferAsync(AmpDev.DevNode, false,
                (byte)numericUpDownAddr.Value,
                txData,
                (byte)numericUpDownRxLen.Value);
            if (res.Sent == false)
                MessageBox.Show("Couldn't send message!");
            else
            {
                if (res.DevStatus == TWAmpDev.I2CTransferArgs.I2CDevStatus.NotRunning)
                {
                    LogInt("I2C resp: 0x{0:X}, resp: {1}",
                        res.DevAddress,
                        BmsProc.ByteArrayToString(res.RxData));
                }
                else
                    LogInt("I2C transer failed. Status: {0}", res.DevStatus);
            }
        }

        public event Action<string> Log;

        protected void LogInt(string text, params object[] args)
        {
            if (args != null && args.Length > 0)
                text = String.Format(text, args);
            textBoxLog.AppendText(text + @"
");
            if (Log != null)
                Log(text);
        }

        private void buttonClearLog_Click(object sender, EventArgs e)
        {
            textBoxLog.Clear();
        }

        private async void buttonGetParam_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");

            if (comboBoxParams.SelectedIndex < 0 || comboBoxParams.SelectedItem == null)
                return;

            TWAmpManager.Params param = (TWAmpManager.Params)comboBoxParams.SelectedItem;

            TWAmpManager.GetParamVarRes res = await AmpDev.GetParamAsync(param);
            if (res.Result == TWAmpManager.Resps.Successful)
                LogInt("Got param \"{0}\": {1}", param, res.Val);
            else
                LogInt("Failed to get param \"{0}\": {1}", param, res.Result);
        }

        private async void buttonGetVar_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");

            if (comboBoxVars.SelectedIndex < 0 || comboBoxVars.SelectedItem == null)
                return;

            TWAmpManager.Vars var = (TWAmpManager.Vars)comboBoxVars.SelectedItem;

            TWAmpManager.GetParamVarRes res = await AmpDev.GetVarAsync(var);
            if (res.Result == TWAmpManager.Resps.Successful)
                LogInt("Got var \"{0}\": {1}", var, res.Val);
            else
                LogInt("Failed to get var \"{0}\": {1}", var, res.Result);
        }

        private async void buttonSetParam_Click(object sender, EventArgs e)
        {
            float val = (float)numericUpDownSetParamVal.Value;
            if (AmpDev == null)
                throw new Exception("Not initialised!");

            if (comboBoxSetParams.SelectedIndex < 0 || comboBoxSetParams.SelectedItem == null)
                return;

            TWAmpManager.Params param = (TWAmpManager.Params)comboBoxSetParams.SelectedItem;
            TWAmpManager.Resps res = await AmpDev.SetParamAsync(param, val);
            if (res == TWAmpManager.Resps.Successful)
                LogInt("Set param \"{0}\" to {1}", param, val);
            else
                LogInt("Failed to set param \"{0}\": {1}", param, res);
        }

        private async void buttonGetUser_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");
            UInt16 addr = (UInt16)numericUpDownUserAddr.Value;
            TWAmpDev.GetUserDataArgs res = await AmpDev.AmpDev.GetUserDataAsync(AmpDev.DevNode, false, addr);
            if (res.RespState == DevProcBase.CmdRespState.Successful)
                LogInt("Get user data 0x{0:X}: 0x{1:X}", addr, res.Data);
            else
                LogInt("Failed to get user data addr 0x{0:X}: {1}", addr, res.RespState);
        }

        private async void buttonGetEvents_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");
            TWAmpManager.UpdateEventsRes res = await AmpDev.GetEventsAsync();
            if (res.Result == TWAmpManager.Resps.Successful)
                LogInt("Got events: 0x{0:X}, update rate: {1}", res.Events, res.UpdateRate);
            else
                LogInt("Failed to get events: {0}", res.Result);
        }

        private async void buttonSetEvents_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");
            TWAmpManager.UIEvents ev = 0;
            var items = checkBoxComboBoxEvents.CheckBoxItems.Where(cb => (cb.CheckState == CheckState.Checked)).ToArray();
            foreach (PresentationControls.CheckBoxComboBoxItem cb in items)
                ev |= (TWAmpManager.UIEvents)cb.ComboBoxItem;
            TWAmpManager.UpdateEventsRes res = await AmpDev.UpdateEventsAsync(ev, (UInt16)numericUpDownEventRate.Value);
            if (res.Result == TWAmpManager.Resps.Successful)
                LogInt("Set events: 0x{0:X}, update rate: {1}", res.Events, res.UpdateRate);
            else
                LogInt("Failed to set events: {0}", res.Result);
        }

        private async void buttonForceEvent_Click(object sender, EventArgs e)
        {
            if (AmpDev == null)
                throw new Exception("Not initialised!");
            if (comboBoxForceEvent.SelectedIndex < 0 || comboBoxForceEvent.SelectedItem == null)
                return;

            TWAmpManager.UIEvents ev = (TWAmpManager.UIEvents)comboBoxForceEvent.SelectedItem;
            TWAmpManager.ForceUIEventRes res = await AmpDev.ForceUIEventAsync(ev);
            if (res.Result == TWAmpManager.Resps.Successful)
                LogInt("Forced event: {0}, pending: {1}", res.EventSent, res.EventsPending);
            else
                LogInt("Failed to force event: {0}", res.Result);
        }
    }
}
