using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Windows.Forms;
using EVLibs.ParamVars;

namespace EVLibs.GUI
{
    public class SdiCmdBrowser : SdiBrowserBase
    {
        protected CommandMgr _cmdMgr;
        protected DataGridViewButtonColumn _runColumn = null;

        public SdiCmdBrowser(SdiMgr sdiMgr)
            : base(sdiMgr)
        {
            _cmdMgr = sdiMgr.CommandMgr;
            this.dataGridView1.CellContentClick += new DataGridViewCellEventHandler(dataGridView1_CellContentClick);
            Load += new EventHandler(SdiCmdBrowser_Load);
        }

        private void SdiCmdBrowser_Load(object sender, EventArgs e)
        {
            ReadAllPressed();
        }

        protected override void ReadAllPressed()
        {
            this.dataGridView1.DataSource = null;
            this.dataGridView1.Columns.Clear();
            DataTable allCmds = _cmdMgr.CmdDataTable(_cmdMgr.AllParamVars);
            _runColumn = new DataGridViewButtonColumn();
            _runColumn.Text = "Run";
            _runColumn.UseColumnTextForButtonValue = true;
            this.dataGridView1.DataSource = allCmds;
            this.dataGridView1.Columns.Add(_runColumn);
            this.dataGridView1.AutoResizeColumns();
            this.toolStripStatusLabel1.Text = "Read " + allCmds.Rows.Count.ToString() + " commands from device";
        }

        protected void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_runColumn == null)
                return;
            if (e.ColumnIndex == _runColumn.Index)
            {
                string name = this.dataGridView1["Name", e.RowIndex].Value as string;
                if (name == null)
                    return;
                ((CommandMgr.Command)_cmdMgr[name]).RunCommand(new UInt16[] { });
            }
        }
    }
}
