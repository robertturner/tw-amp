using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace EVLibs.ParamVars
{
    /// <summary>
    /// Class to parse auto-generated param and var files
    /// </summary>
    public static class ParamVarParse
    {
        public class ParamVar
        {
            private string name;
            private int index;

            internal ParamVar(string name, int index)
            { this.name = name; this.index = index; }

            public string Name { get { return this.name; } }
            internal int Index { get { return this.index; } }
        }

        public class ParamVarCollection
        {
            internal uint version = 0;
            private ParamVar[] paramList;

            internal ParamVarCollection(uint version, ParamVar[] paramList)
            { this.version = version; this.paramList = paramList; }

            public uint Version { get { return this.version; } }
            public ParamVar[] Params { get { return this.paramList; } }
        }

        
    }
}
