using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;
using EVLibs.ParamVars;

namespace EVLibs.GUI
{
    public class SdiParamBrowser : SdiBrowserBase 
    {
        protected ParamMgr _paramMgr;

        public SdiParamBrowser(SdiMgr sdiMgr)
            : base(sdiMgr)
        {
            _paramMgr = sdiMgr.ParamMgr;
            Load += new EventHandler(SdiParamBrowser_Load);
        }

        private void SdiParamBrowser_Load(object sender, EventArgs e)
        {
            ReadAllPressed();
        }

        protected override void ReadAllPressed()
        {
            this.dataGridView1.DataSource = null;
            this.dataGridView1.Columns.Clear();
            DataTable allParams = _paramMgr.ParamVarDataTable(_paramMgr.AllParamVars);
            DataGridViewButtonColumn c = new DataGridViewButtonColumn();
            c.Text = "Update";
            c.UseColumnTextForButtonValue = true;
            /*DataColumn c = new DataColumn("Update?", typeof(bool));
            c.DefaultValue = false;
            allParams.Columns.Add(c);
            allParams.Columns["Value"].ReadOnly = false;*/
            this.dataGridView1.DataSource = allParams;
            this.dataGridView1.Columns.Add(c);
            this.dataGridView1.AutoResizeColumns();
            this.toolStripStatusLabel1.Text = "Read " + allParams.Rows.Count.ToString() + " params from device";
        }

    }
}
