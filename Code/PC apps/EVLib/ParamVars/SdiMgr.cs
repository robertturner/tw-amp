using System;
using System.Collections.Generic;
using System.Text;
using System.Data;

namespace EVLibs.ParamVars
{
    public class SdiMgr : IDisposable
    {
        internal SDIClient _sdi;
        protected SDI.HardwareType _hardware = SDI.HardwareType.Unknown;
        protected UInt16 _paramsVer = 0, _nParams = 0, _nVars = 0, _nCommands = 0;

        internal enum MgrType
        {
            Param,
            Var,
            Command
        };

        public SdiMgr(SDIClient sdi) 
        {
            _sdi = sdi;
        }

        public SdiMgr(SDIClient sdi, bool doInit)
            : this(sdi)
        {
            Init();
        }

        public void Dispose()
        {
            if (_sdi != null)
                _sdi = null;
        }

        public SDI.HardwareType HardwareType { get { return _hardware; } }
        public UInt16 ParamsVer { get { return _paramsVer; } }
        public UInt16 NumParams { get { return _nParams; } }
        public UInt16 NumVars { get { return _nVars; } }
        public UInt16 NumCmds { get { return _nCommands; } }

        public abstract class ParamVarMgr<T> : Mgr<T>
            where T : ParamVarCmd<T>, new()
        {
            internal ParamVarMgr(SdiMgr parent, MgrType type)
                : base(parent, type) { }

            public float[] ReadValues(ParamVarCmd<T>[] paramVars)
            {
                Int16[] rawVals;
                return ReadRawValues(paramVars, out rawVals);
            }

            public float ReadValue(string id) { return ReadValues(new string[] { id })[0]; }

            public UInt16 ReadRawVal(string id)
            {
                ParamVarCmd<T> pv = this[id];
                /*Int16[] rawVal;
                ReadRawValues(new ParamVarCmd<T>[] { pv }, out rawVal);
                return (UInt16)rawVal[0];*/
                return ReadRawVal(pv);
            }

            public UInt16 ReadRawVal(ParamVarCmd<T> paramVar)
            {
                Int16[] rawVal;
                ReadRawValues(new ParamVarCmd<T>[] { paramVar }, out rawVal);
                // Don't need to check result as if it didn't work ReadRawValues will throw Exception
                return (UInt16)rawVal[0];
            }

            public UInt16 ReadRawVal(string id, out float scaledVal)
            {
                ParamVarCmd<T> pv = this[id];
                Int16[] rawVal;
                float[] vals = ReadRawValues(new ParamVarCmd<T>[] { pv }, out rawVal);
                scaledVal = vals[0];
                return (UInt16)rawVal[0];
            }

            private float[] ReadRawValues(ParamVarCmd<T>[] paramVars, out Int16[] rawVals)
            {
                var numItems = paramVars.Length;
                float[] vals = new float[numItems];
                rawVals = new Int16[numItems];
                const int maxNum = SDI.MaxValueRead;
                for (var i = 0; i < numItems; )
                {
                    var num = (i + maxNum) > numItems ? numItems - i : maxNum;

                    var addresses = new UInt16[num];
                    var qTypes = new Int16[num];
                    for (var j = 0; j < num; j++)
                    {
                        ParamVarCmd<T> pv = paramVars[i + j];
                        addresses[j] = pv.Id;
                        qTypes[j] = pv.QType;
                    }
                    SDIClient.ReadResponse resp;
                    SDI.Status status;
                    for (; ; )
                    {
                        if (_type == MgrType.Param)
                            status = _parent._sdi.ReadParams(addresses, null, out resp);
                        else if (_type == MgrType.Var)
                            status = _parent._sdi.ReadVars(addresses, null, out resp);
                        else
                            throw new ParamVarMgrException("Not supported for commands!");
                        if (status != SDI.Status.Successful)
                        {
                            throw new ParamVarMgrException("Couldn't read param/vars: " + status.ToString());
                        }
                        else
                            break;
                    }
                    if (resp.Vals.Length != num)
                        throw new ParamVarMgrException("Number of param/vars received was not same as requested!");
                    for (var j = 0; j < num; j++)
                    {
                        Int16 rawVal = (Int16)resp.Vals[j];
                        rawVals[i + j] = rawVal;
                        vals[i + j] = ScaleVal(rawVal, qTypes[j]);
                    }
                    i += num;
                }
                return vals;
            }

            public float[] ReadValues(string[] ids)
            {
                int num = ids.Length;
                ParamVarCmd<T>[] paramVars = new ParamVarCmd<T>[num];
                for (int i = 0; i < num; i++)
                    paramVars[i] = this[ids[i]];
                return ReadValues(paramVars);
            }

            public DataTable ParamVarDataTable(ParamVarCmd<T>[] paramVars)
            {
                DataTable table = new DataTable((_type == MgrType.Param) ? "Params" : "Vars");
                table.Columns.AddRange(DataColumns);
                Int16[] rawVals;
                float[] vals = ReadRawValues(paramVars, out rawVals);
                for (int i = 0; i < paramVars.Length; i++)
                    table.Rows.Add(paramVars[i].Name, paramVars[i].Id, (SDI.QTypes)paramVars[i].QType, vals[i], rawVals[i]);
                return table;
            }

            public static DataColumn[] DataColumns
            {
                get
                {
                    DataColumn[] columns = new DataColumn[] {
                        new DataColumn("Name", typeof(string)),
                        new DataColumn("Address", typeof(UInt16)),
                        new DataColumn("QType", typeof(SDI.QTypes)),
                        new DataColumn("Value", typeof(float)),
                        new DataColumn("RawVal", typeof(Int16)) };
                    for (int i = 0; i < 5; i++)
                        columns[i].ReadOnly = true;
                    return columns;
                }
            }
        }

        public static float ScaleVal(Int16 val, SDI.QTypes qx)
        {
            return ScaleVal(val, (Int16)qx);
        }
        public static float ScaleVal(Int16 val, short qx)
        {
            if (qx <= 16)
                return FixedPoint.QtoF(val, qx);
            SDI.QTypes qType = (SDI.QTypes)qx;
            return (float)((double)val * qType.QTypeScaler());
        }

        public static Int16 UnscaleVal(float val, SDI.QTypes qx)
        {
            return UnscaleVal(val, (short)qx);
        }
        public static Int16 UnscaleVal(float val, short qx)
        {
            if (qx <= 16)
                return FixedPoint.FtoQ(val, qx);
            SDI.QTypes qType = (SDI.QTypes)qx;
            return (Int16)(val / qType.QTypeScaler());
        }

        public static string QTypeId(SDI.QTypes qx)
        {
            return QTypeId((Int16)qx);
        }
        public static string QTypeId(Int16 qx)
        {
            if (qx < 32)
                return qx.ToString();
            return ((SDI.QTypes)qx).ToString();
        }

#if false
        public static SDI.QTypes QxFromTypeId(string id)
        {
            try
            {
                Int16 qx = Int16.Parse(id);
                return (SDI.QTypes)qx;
            }
            catch
            {
                throw new Exception("Custom QTypes not implemented yet!");
            }
            /*Type t = typeof(SDI.QTypes);
            System.Reflection.FieldInfo[] fields = t.GetFields();*/

            return (SDI.QTypes)0;
        }
#endif

        public abstract class Mgr<T> where T : ParamVarCmd<T>, new()
        {
            protected SdiMgr _parent;
            internal MgrType _type;
            private Dictionary<string, T> _paramVars = null;

            internal Mgr(SdiMgr parent, MgrType type)
            { _parent = parent; _type = type; }

            protected int NumItems
            {
                get
                {
                    if (_parent._hardware == SDI.HardwareType.Unknown)
                        _parent.Init();
                    return (_type == MgrType.Param) ? _parent._nParams : ((_type == MgrType.Var) ? _parent._nVars : _parent._nCommands);
                }
            }

            public void Dispose()
            {
                if (_paramVars != null)
                {
                    _paramVars.Clear();
                    _paramVars = null;
                }
                _parent = null;
            }

            ~Mgr() { Dispose(); }

            protected SDI.Status PopulateNames()
            {
                const int maxNum = SDI.MaxStringsRead;
                int numItems = NumItems;
                Dictionary<string, T> items = new Dictionary<string, T>(numItems);
                for (var i = 0; i < numItems; )
                {
                    var num = (i + maxNum) > numItems ? numItems - i : maxNum;
                    var addrReq = new UInt16[num];
                    SDI.Status status;
                    for (int j = 0; j < num; j++)
                        addrReq[j] = (UInt16)(i + j);
                    SDIClient.ReadStringsResponse resp;
                    for (; ; )
                    {
                        if (_type == MgrType.Param)
                            status = _parent._sdi.ReadParamStrings(addrReq, null, out resp);
                        else if (_type == MgrType.Var)
                            status = _parent._sdi.ReadVarStrings(addrReq, null, out resp);
                        else
                            status = _parent._sdi.ReadCommandStrings(addrReq, null, out resp);
                        if (status != SDI.Status.Successful)
                            return status;
                        else
                            break;
                    }
                    for (var j = 0; j < num; j++)
                    {
                        if (!resp.names[j].Equals(string.Empty))
                        {
                            T pv = new T();
                            pv.Init(resp.addresses[j], resp.qTypes[j], resp.names[j], this);
                            items.Add(resp.names[j], pv);
                        }
                    }
                    i += num;
                }

                _paramVars = items;
                return SDI.Status.Successful;
            }

            /// <summary>
            /// Get list of id name strings. Is responsibility of caller to ensure _paramVars exists!
            /// </summary>
            protected string[] ItemNames
            {
                get
                {
                    if (_paramVars == null)
                        PopulateNames();
                    ICollection<string> keys = _paramVars.Keys;
                    string[] names = new string[keys.Count];
                    keys.CopyTo(names, 0);
                    return names;
                }
            }

            public string[] IdNames
            {
                get
                {
                    if (_paramVars == null)
                        PopulateNames();
                    return ItemNames;
                }
            }

            /// <summary>
            /// Get all param/var ids
            /// </summary>
            /// <param name="ids"></param>
            /// <returns></returns>
            public T[] AllParamVars
            {
                get
                {
                    if (_paramVars == null)
                        PopulateNames();
                    ICollection<T> items = _paramVars.Values;
                    T[] paramVars = new T[items.Count];
                    items.CopyTo(paramVars, 0);
                    return paramVars;
                }
            }

            public ParamVarCmd<T> this[string item]
            {
                get
                {
                    if (_paramVars == null)
                        PopulateNames();
                    return _paramVars[item];
                }
            }
        } // Mgr

        public class ParamVarCmd<T> where T : ParamVarCmd<T>, new()
        {
            protected UInt16 _id;
            protected Int16 _qType;
            protected string _name;
            protected Mgr<T> _parent = null;
            internal ParamVarCmd() { }
            internal void Init(UInt16 id, Int16 qType, string name, Mgr<T> parent)
            { _id = id; _qType = qType; _name = name; _parent = parent; }
            public UInt16 Id { get { return _id; } }
            public Int16 QType { get { return _qType; } }
            public string Name { get { return _name; } }
            public override string ToString() { return _name; }
            public override bool Equals(object obj)
            {
                if (obj.GetType() != this.GetType())
                    return false;
                return (Id == ((ParamVarCmd<T>)obj).Id);
            }
            public override int GetHashCode() { return this.GetType().GetHashCode() ^ _id; }
        }

        internal void Init()
        {
            _hardware = SDI.HardwareType.Unknown;
            _paramsVer = 0;
            _nParams = 0;
            _nVars = 0;
            _nCommands = 0;
            SDIClient.ReadConfigResponse resp;
            SDI.Status s = _sdi.ReadConfig(null, out resp);
            if (s != SDI.Status.Successful)
                throw new ParamVarMgrException("Could not start SDICmd init");
            _hardware = resp.Hardware;
            _paramsVer = resp.ParamsVer;
            _nParams = resp.NumParams;
            _nVars = resp.NumVars;
            _nCommands = resp.NumCommands;
        }

        public SDIClient SDIClient { get { return _sdi; } }

        public class ParamVarMgrException : Exception
        {
            public ParamVarMgrException(string message) : base(message) { }
            public ParamVarMgrException() : base() { }
        }

        public VarMgr VarMgr { get { return new VarMgr(this); } }

        public ParamMgr ParamMgr { get { return new ParamMgr(this); } }

        public CommandMgr CommandMgr { get { return new CommandMgr(this); } }
    }
}
