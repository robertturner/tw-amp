using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using EVLibs.ParamVars;
using EVLibs.ParamVars.Apps;

namespace EVLibs.GUI
{
    public partial class SdiBatMon : Form
    {
        protected SdiMgr _sdiMgr;
        protected SdiBms _bmsMgr = null;
        //protected DataGridViewColumn _cellNumColumn = null, _cellVoltColumn = null;
        protected DataGridViewButtonColumn _cellUpdateColumn = null;
        protected DataGridViewCheckBoxColumn _cellBalancingColumn = null;

        public SdiBatMon(SdiMgr sdiMgr)
        {
            InitializeComponent();
            _sdiMgr = sdiMgr;
        }

        private void SdiBatMon_Load(object sender, EventArgs e)
        {
            this.dataGridViewVoltages.DataSource = null;
            this.dataGridViewVoltages.Columns.Clear();
            this.dataGridViewTemps.DataSource = null;
            this.dataGridViewTemps.Columns.Clear();

            _bmsMgr = new SdiBms(_sdiMgr);
            if (!_bmsMgr.Init())
            {
                this.toolStripStatusLabel1.Text = "Couldn't initialise SdiBms!!!!";
                return;
            }
            UInt16 numCells = (UInt16)_bmsMgr.NumCells;
            this.toolStripStatusLabel1.Text = "Found " + numCells.ToString() + " cells, BMS override is " + (_bmsMgr.OverrideBmsBalancing ? "on" : "off");
            DataTable t = new DataTable();
            DataColumn c = new DataColumn("Cell num", typeof(string));
            t.Columns.Add(c);
            c = new DataColumn("Voltage", typeof(float));
            t.Columns.Add(c);
            this.dataGridViewVoltages.DataSource = t;
            for (int i = 0; i < numCells; i++)
            {
                //this.dataGridView1.Rows.Add(paramVars[i].Name, paramVars[i].Id, (SDI.QTypes)paramVars[i].QType, vals[i], rawVals[i]);
                t.Rows.Add(i.ToString(), (float)-1);
            }
            _cellUpdateColumn = new DataGridViewButtonColumn();
            _cellUpdateColumn.Text = "Update";
            _cellUpdateColumn.Name = "Update";
            _cellUpdateColumn.UseColumnTextForButtonValue = true;
            this.dataGridViewVoltages.Columns.Add(_cellUpdateColumn);
            _cellBalancingColumn = new DataGridViewCheckBoxColumn();
            _cellBalancingColumn.FalseValue = false;
            _cellBalancingColumn.TrueValue = true;
            //_cellBalancingColumn.DefaultCellStyle.DataSourceNullValue = false;
            _cellBalancingColumn.HeaderText = "Balance enabled";
            this.dataGridViewVoltages.Columns.Add(_cellBalancingColumn);
            this.dataGridViewVoltages.Columns["Voltage"].ReadOnly = true;
            this.dataGridViewVoltages.Columns[3].ReadOnly = true;

            t = new DataTable();
            c = new DataColumn("Temp Id", typeof(string));
            t.Columns.Add(c);
            c = new DataColumn("Temp (C)", typeof(float));
            t.Columns.Add(c);
            this.dataGridViewTemps.DataSource = t;
            this.dataGridViewTemps.Columns[0].ReadOnly = true;
            this.dataGridViewTemps.Columns[1].ReadOnly = true;

            numericUpDownTestRate_ValueChanged(this, null);
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_bmsMgr == null || e.RowIndex >= _bmsMgr.NumCells)
                return;
            if (e.ColumnIndex == 2) // Update button
            {
                MessageBox.Show("Not implemented yet...");
            }
            else if (e.ColumnIndex == 3) // Balance res checkbox
            {
                UInt16 address = UInt16.Parse(this.dataGridViewVoltages[0, e.RowIndex].Value.ToString());
                bool balanceOn = !((bool)((DataGridViewCheckBoxCell)this.dataGridViewVoltages[3, e.RowIndex]).FormattedValue);
                ((DataGridViewCheckBoxCell)this.dataGridViewVoltages[3, e.RowIndex]).Value = balanceOn;
                if (_bmsMgr.SetBalanceResistor(new SDI.BatMonBalanceParam(address, balanceOn)))
                    this.toolStripStatusLabel1.Text = "Successfully set cell " + address.ToString() + " balance res " + (balanceOn ? "on" : "off");
                else
                    this.toolStripStatusLabel1.Text = "FAILED setting cell " + address.ToString() + " balance res to " + (balanceOn ? "on" : "off") + "!!!!!";
                //_bmsMgr.SetBalanceResistors(new SDI.BatMonBalanceParam[] { new SDI.BatMonBalanceParam(address, balanceOn), new SDI.BatMonBalanceParam(address, balanceOn)} );

                /*SDI.BatMonBalanceParam[] cells = new SDI.BatMonBalanceParam[_bmsMgr.NumCells];
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i].CellAddress = (UInt16)i;
                    cells[i].ResistorEnabled = false;
                }
                cells[address].ResistorEnabled = balanceOn;
                _bmsMgr.SetBalanceResistors(cells);*/
            }
        }

        private void buttonReadAll_Click(object sender, EventArgs e)
        {
            // Read cell infos, voltages and if manual balance on
            if (_bmsMgr == null)
                return;

            this.toolStripStatusLabel1.Text = "Reading override flag...";
            bool balanceOverride = _bmsMgr.OverrideBmsBalancing;
            this.toolStripStatusLabel1.Text = "Reading voltages...";
            SDI.BatMonCellVoltage[] voltages = _bmsMgr.AllCellVoltages;
            this.toolStripStatusLabel1.Text = "Reading balancing infos...";
            SDI.BatMonBalanceParam[] infos = _bmsMgr.AllCellInfos;
            this.toolStripStatusLabel1.Text = "Read voltages and balance infos. BMS override is " + (balanceOverride ? "on" : "off");

            this.checkBoxManualMode.Checked = balanceOverride;
            if (voltages.Length != _bmsMgr.NumCells || infos.Length != _bmsMgr.NumCells)
            {
                MessageBox.Show("Didn't get same num voltages or balance infos back as there is cells. Got " + voltages.Length.ToString() + " voltages and " + infos.Length.ToString() + " infos");
                return;
            }
            this.dataGridViewVoltages.Columns["Voltage"].ReadOnly = false;
            this.dataGridViewVoltages.Columns[3].ReadOnly = false;
            for (int i = 0; i < _bmsMgr.NumCells; i++)
            {
                float voltage = voltages[i].CellVoltage;
                bool balanceEnabled = infos[i].ResistorEnabled;
                //this.dataGridView1[1, i].Value = voltage;
                //this.dataGridView1.Rows[i].Cells["Voltage"].Value = voltage;
                this.dataGridViewVoltages["Voltage", i].Value = voltage;
                this.dataGridViewVoltages[3, i].Value = balanceEnabled;
            }
            this.dataGridViewVoltages.Columns["Voltage"].ReadOnly = true;
            this.dataGridViewVoltages.Columns[3].ReadOnly = true;

            buttonReadTemps_Click(this, null);
        }

        private void checkBoxManualMode_CheckedChanged(object sender, EventArgs e)
        {
            if (_bmsMgr == null)
            {
                MessageBox.Show("No bmsMgr!");
                return;
            }
            try
            {
                _bmsMgr.OverrideBmsBalancing = this.checkBoxManualMode.Checked;
            }
            catch
            {
                MessageBox.Show("Couldn't set balance override!");
            }
        }

        private void checkBoxTestSequence_CheckedChanged(object sender, EventArgs e)
        {
            if (_bmsMgr == null)
            {
                //this.checkBoxTestSequence.Checked = false; INFINITE LOOP?
                this.toolStripStatusLabel1.Text = "THERE'S NO BMS!!!";
                return;
            }
            this.timer1.Enabled = this.checkBoxTestSequence.Checked;
            if (this.checkBoxTestSequence.Checked)
                this.checkBoxManualMode.Checked = true;
        }

        private void numericUpDownTestRate_ValueChanged(object sender, EventArgs e)
        {
            this.timer1.Interval = (int)this.numericUpDownTestRate.Value;
        }

        bool toggler = true;
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (_bmsMgr == null)
            {
                this.checkBoxTestSequence.Checked = false;
                this.timer1.Enabled = false;
                this.toolStripStatusLabel1.Text = "No BMS";
                return;
            }
            int numCells = _bmsMgr.NumCells;
            SDI.BatMonBalanceParam[] cells = new SDI.BatMonBalanceParam[numCells];
            for (int i = 0; i < numCells; i++)
            {
                cells[i].CellAddress = (UInt16)i;
                cells[i].ResistorEnabled = toggler;
                toggler = !toggler;
            }
            toggler = !toggler;
            _bmsMgr.SetBalanceResistors(cells);
        }

        private void buttonReadTemps_Click(object sender, EventArgs e)
        {
            this.toolStripStatusLabel1.Text = "Reading battery temps...";
            SDI.BatMonBatteryTemperature[] temps;
            try
            {
                temps = _bmsMgr.AllTemps;
            }
            catch
            {
                this.toolStripStatusLabel1.Text = "Couldn't get temps.";
                return;
            }
            this.toolStripStatusLabel1.Text = "Read " + temps.Length.ToString() + " temps";

            //this.dataGridViewTemps.
            DataTable t = (DataTable)this.dataGridViewTemps.DataSource;
            t.Rows.Clear();
            /*if (this.dataGridViewTemps.Rows.Count > 0)
                this.dataGridViewTemps.Rows.Clear();*/
            for (int i = 0; i < temps.Length; i++)
            {
                SDI.BatMonBatteryTemperature temp = temps[i];
                //this.dataGridViewTemps.Rows.Add(new object[] { "Dev " + temp.DeviceIndex.ToString() + ' ' + temp.TemperatureId.ToString(), temp.Temperature });
                t.Rows.Add(new object[] { "Dev " + temp.DeviceIndex.ToString() + ' ' + temp.TemperatureId.ToString(), temp.Temperature });
            }
            this.dataGridViewTemps.DataSource = t;

        }

        private void buttonTurnOffBalance_Click(object sender, EventArgs e)
        {
            if (_bmsMgr == null)
            {
                this.toolStripStatusLabel1.Text = "No BMS";
                return;
            }
            int numCells = _bmsMgr.NumCells;
            SDI.BatMonBalanceParam[] cells = new SDI.BatMonBalanceParam[numCells];
            for (int i = 0; i < numCells; i++)
            {
                cells[i].CellAddress = (UInt16)i;
                cells[i].ResistorEnabled = false;
            }
            _bmsMgr.SetBalanceResistors(cells);
            this.toolStripStatusLabel1.Text = "All balance resistors turned off.";
        }
    }
}
