using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;

namespace EVLibs.Bms
{
    public interface ICommsProc
    {
        bool AddCmd(BmsCmdItem item);

        BindingList<BmsProc.BmsNode> KnownNodes { get; }

        Dictionary<byte, BmsProc.DevType> Devs { get; }


    }
}
