using System;
using System.Collections.Generic;
using System.Text;
using System.Data;
using System.Windows.Forms;

namespace EVLibs.ParamVars
{
    public class CommandMgr : SdiMgr.Mgr<CommandMgr.Command>
    {

        internal CommandMgr(SdiMgr parent)
            : base(parent, SdiMgr.MgrType.Command)
        { }

        public class Command : SdiMgr.ParamVarCmd<Command>
        {
            public UInt16[] RunCommand(UInt16[] txData)
            {
                return ((CommandMgr)_parent).RunCommand(this, txData);
            }
        }

        public UInt16[] RunCommand(Command command, UInt16[] txData)
        {
            SDIClient.RunCommandResponse resp;
            SDI.Status status = _parent._sdi.RunCommand(command.Id, txData, null, out resp);
            if (status != SDI.Status.Successful)
                return null;
            else
                return resp.ResponseData;
        }

        public DataTable CmdDataTable(Command[] commands)
        {
            DataTable table = new DataTable("Commands");
            table.Columns.AddRange(DataColumns);
            for (int i = 0; i < commands.Length; i++)
                table.Rows.Add(commands[i].Name, commands[i].Id);
            /*DataTable table = new DataTable("Commands");
            table.Columns.AddRange(DataColumns);
            Int16[] rawVals;
            float[] vals = ReadRawValues(paramVars, out rawVals);
            for (int i = 0; i < paramVars.Length; i++)
                table.Rows.Add(paramVars[i].Name, paramVars[i].Id, paramVars[i].QType, vals[i], rawVals[i]);
            return table;*/
            
            return table;
        }

        public static DataColumn[] DataColumns
        {
            get
            {
                /*DataGridViewColumn[] columns = new DataGridViewColumn[] {
                        new DataGridViewColumn(),
                        new DataGridViewColumn(),
                        new DataGridViewButtonColumn() };
                columns[0].Name = "Name";
                columns[0].ValueType = typeof(string);
                columns[1].Name = "Address";
                columns[1].ValueType = typeof(UInt16);
                columns[2].Name = "Run";
                for (int i = 0; i < 2; i++)
                    columns[i].ReadOnly = true;*/
                DataColumn[] columns = new DataColumn[] {
                        new DataColumn("Name", typeof(string)),
                        new DataColumn("Address", typeof(UInt16)) };
                for (int i = 0; i < 2; i++)
                    columns[i].ReadOnly = true;
                return columns;
            }
        }
    }
}
