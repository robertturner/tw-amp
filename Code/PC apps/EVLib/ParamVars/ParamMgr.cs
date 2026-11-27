using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs.ParamVars
{
    public class ParamMgr : SdiMgr.ParamVarMgr<ParamMgr.Param>
    {
        internal ParamMgr(SdiMgr parent)
            : base(parent, SdiMgr.MgrType.Param)
        { }

        public class Param : SdiMgr.ParamVarCmd<Param>
        {
            public bool WriteParam(float value)
            {
                return ((ParamMgr)_parent).WriteParam(this, value);
            }

            public bool WriteRaw(UInt16 value)
            {
                return ((ParamMgr)_parent).WriteParamRaw(this, value);
            }

            public UInt16 ReadRaw()
            {
                return ((ParamMgr)_parent).ReadRawVal(this);
            }
        }

        public bool WriteParamRaw(Param paramVar, UInt16 value)
        {
            SDI.Status status = _parent._sdi.WriteParams(new UInt16[] { paramVar.Id }, new UInt16[] { value }, null);
            return status == SDI.Status.Successful;
        }

        public bool WriteParamRaw(string index, UInt16 value)
        {
            Param p = (Param)this[index];
            return WriteParamRaw(p, value);
        }

        public bool WriteParam(string index, float value)
        {
            Param p = (Param)this[index];
            return WriteParam(p, value);
        }
        public bool WriteParam(Param paramVar, float value)
        {
            //UInt16 v = (UInt16)FixedPoint.FtoQ(value, paramVar.QType);
            UInt16 v = (UInt16)SdiMgr.UnscaleVal(value, paramVar.QType);
            return WriteParamRaw(paramVar, v);
        }
    }
}
