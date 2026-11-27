using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;
using EVLibs.ParamVars;

namespace EVLibs.GUI
{
    public class SdiVarBrowser : SdiBrowserBase
    {
        protected VarMgr _varMgr;
        protected DataGridViewButtonColumn _readColumn = null;
        protected DataGridViewCheckBoxColumn _checkColumn = null;

        public SdiVarBrowser(SdiMgr sdiMgr)
            : base(sdiMgr)
        {
            _varMgr = sdiMgr.VarMgr;
            this.dataGridView1.CellContentClick += new DataGridViewCellEventHandler(dataGridView1_CellContentClick);
            Load += new EventHandler(SdiVarBrowser_Load);
        }

        private void SdiVarBrowser_Load(object sender, EventArgs e)
        {
            ReadAllPressed();
        }

        protected override void ReadAllPressed()
        {
            DataTable allVars = null;
            try
            {
                allVars = _varMgr.ParamVarDataTable(_varMgr.AllParamVars);
            }
            catch (Exception e)
            {
                MessageBox.Show("Comms error: " + e.Message);
                return;
            }
            this.dataGridView1.DataSource = null;
            this.dataGridView1.Columns.Clear();
            allVars.Columns["Value"].ReadOnly = false;
            allVars.Columns["RawVal"].ReadOnly = false;
            _readColumn = new DataGridViewButtonColumn();
            _readColumn.Text = "Read";
            _readColumn.UseColumnTextForButtonValue = true;
            _checkColumn = new DataGridViewCheckBoxColumn();
            _checkColumn.Name = "Update";
            this.dataGridView1.DataSource = allVars;
            this.dataGridView1.Columns.Add(_readColumn);
            this.dataGridView1.Columns.Add(_checkColumn);
            this.dataGridView1.Columns["Value"].ReadOnly = true;
            this.dataGridView1.Columns["RawVal"].ReadOnly = true;
            this.dataGridView1.AutoResizeColumns();
            this.toolStripStatusLabel1.Text = "Read " + allVars.Rows.Count.ToString() + " vars from device";
        }

        protected void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_readColumn == null || _checkColumn == null)
                return;
            if (e.ColumnIndex == _readColumn.Index)
            {
                string name = this.dataGridView1["Name", e.RowIndex].Value as string;
                if (name == null)
                    return;
                float scaledVal;
                UInt16 rawVal = _varMgr.ReadRawVal(name, out scaledVal);
                //this.dataGridView1.Rows[e.RowIndex].Cells["Value"].ReadOnly = false;
                this.dataGridView1.Rows[e.RowIndex].Cells["Value"].Value = scaledVal;
                //this.dataGridView1.Rows[e.RowIndex].Cells["RawVal"].ReadOnly = false;
                this.dataGridView1.Rows[e.RowIndex].Cells["RawVal"].Value = rawVal;
            }
        }

    }
}
