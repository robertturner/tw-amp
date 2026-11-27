using System;
using System.Collections.Generic;
using System.Text;

namespace EVLibs.ParamVars
{
    public class VarMgr : SdiMgr.ParamVarMgr<VarMgr.Var>
    {
        internal VarMgr(SdiMgr parent)
            : base(parent, SdiMgr.MgrType.Var)
        { }

        public class Var : SdiMgr.ParamVarCmd<Var>
        {
            internal VarVal CloneWithVal(Int16 val, float scaledVal)
            {
                VarVal v = new VarVal(val, scaledVal);
                v.Init(_id, _qType, _name, _parent);
                return v;
            }
        }

        public class VarVal : Var
        {
            protected Int16 _val;
            protected float _scaledVal;
            internal VarVal(Int16 val, float scaledVal)
            { _val = val; _scaledVal = scaledVal; }
            public Int16 RawVal { get { return _val; } }
            public float Val { get { return _scaledVal; } }
            public override bool Equals(object obj)
            {
                if (obj.GetType() == typeof(VarVal) || obj.GetType() == typeof(Var))
                    return false;
                return (Id == ((Var)obj).Id);
            }
            public override int GetHashCode()
            {
                return typeof(Var).GetHashCode() ^ _id;
            }
        }
    }
}
