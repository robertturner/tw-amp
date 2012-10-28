using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.Bms;

namespace TWAmpLibs
{
    public class TWAmpManager : IDisposable
    {
        protected TWAmpDev _dev;
        protected BmsProc.BmsNode _node;
        protected int _numParamsFound = -1;
        protected int _numVarsFound = -1;
        protected bool _disposed = false;

        protected Dictionary<Params, BmsProc.ParamTypes> _paramTypes = new Dictionary<Params, BmsProc.ParamTypes>();

        public TWAmpManager(TWAmpDev dev, BmsProc.BmsNode node)
        {
            _node = node;
            _dev = dev;
            _dev.CmdDone += _dev_CmdDone;
        }

        public enum Params : ushort
        {
            INPUT_SRC = 0,
            VOLUME_DB,
            AMP_BASS,
            AMP_TREBLE,
            UI_TONE_TIMEOUT_MS,
            DEBOUNCE_MS,
            VOL_DB_STEP,
            VOL_STEP_OFFSET,
        };

        public enum Vars : ushort
        {
            ERR_COMMS_CNT = 0,
            ERR_SOFT_CNT,
            AMPCTRL_STATE,
            UICTRL_STATE,
            AMPCTRL_DELAY,
            UICTRL_DELAY,
        };

        protected int NumParams { get { return Enum.GetValues(typeof(Params)).Length; } }

        protected int NumVars { get { return Enum.GetValues(typeof(Vars)).Length; } }

        public void Init()
        {
            _dev.SendGetNumParams(_node, false, this, null);
            _dev.SendGetNumVars(_node, false, this, null);
        }

        private void _dev_CmdDone(BmsProc.BmsNode node, DevProcBase.CmdEventArgs args)
        {
            if (_disposed || !args.Sent || args.RespState != DevProcBase.CmdRespState.Successful)
                return;
            switch ((TWAmpDev.TWAMP_CMDS)args.SentCmd.Cmd.CmdID)
            {
                case TWAmpDev.TWAMP_CMDS.CMDS_GET_NUM_PARAMS:
                    {
                        TWAmpDev.GetNumParamVarsArgs ar = args as TWAmpDev.GetNumParamVarsArgs;
                        if (ar == null)
                            throw new Exception("Some processing bug here!");
                        _numParamsFound = ar.Num;
                        logInt("Found {0} params and expected {1}", _numParamsFound, NumParams);
                        if (ParamNumChanged != null)
                            ParamNumChanged(this, node, _numParamsFound, _numParamsFound >= NumParams);
                    }
                    break;

                case TWAmpDev.TWAMP_CMDS.CMDS_GET_NUM_VARS:
                    {
                        TWAmpDev.GetNumParamVarsArgs ar = args as TWAmpDev.GetNumParamVarsArgs;
                        if (ar == null)
                            throw new Exception("Some processing bug here!");
                        _numVarsFound = ar.Num;
                        logInt("Found {0} vars and expected {1}", _numVarsFound, NumVars);
                    }
                    break;

                case TWAmpDev.TWAMP_CMDS.CMDS_GET_PARAM:
                    {
                        TWAmpDev.GetParamVarArgs ar = args as TWAmpDev.GetParamVarArgs;
                        if (ar == null)
                            throw new Exception("Some processing bug here!");
                        if (ar.Index >= NumParams)
                        {
                            logInt("Received Param index ({0}) exceeds list len ({1})! Stopping.", ar.Index, NumParams);
                            return;
                        }
                        Params param = (Params)ar.Index;
                        _paramTypes[param] = ar.Type;
                        logInt("Read param idx {0} q{1}, val: {2}", ar.Index, (uint)ar.Type, ar.Val);
                        if (ParamChanged != null)
                            ParamChanged(this, node, param, ar.Val);
                    }
                    break;

            }
        }

        public delegate void ParamChangedHandler(TWAmpManager sender, BmsProc.BmsNode node, Params param, float value);
        public event ParamChangedHandler ParamChanged;

        public delegate void ParamVarNumChangedHandler(TWAmpManager sender, BmsProc.BmsNode node, int numParams, bool allFound);
        public event ParamVarNumChangedHandler ParamNumChanged;

        public enum Resps
        {
            Successful,
            NotInitialised,
            IndexExceedsFound,
            CouldNotSend,
            Disposed
        };

        public Resps InitParam(Params param)
        {
            if (_disposed)
                return Resps.Disposed;
            if ((int)param >= _numParamsFound)
                return Resps.IndexExceedsFound;
            if (!_dev.SendGetParam(_node, false, this, null, (UInt16)param))
                return Resps.CouldNotSend;
            return Resps.Successful;
        }

        public Resps SetParam(Params param, float value)
        {
            if (_disposed)
                return Resps.Disposed;
            if (!_paramTypes.ContainsKey(param))
                return Resps.NotInitialised;
            if (!_dev.SendSetParam(_node, false, this, null, (UInt16)param, TWAmpDev.SetParamScale(value, _paramTypes[param])))
                return Resps.CouldNotSend;
            return Resps.Successful;
        }

        protected void logInt(string text, params object[] args)
        {
            if (Log == null)
                return;
            if (args != null && args.Length > 0)
                text = String.Format(text, args);
            Log(text);
        }

        public event Action<string> Log;

        public void Dispose()
        {
            _disposed = true;
            if (_dev != null)
            {
                _dev.CmdDone -= _dev_CmdDone;
                _dev = null;
            }
            if (_node != null)
            {
                _node = null;
            }
            _numParamsFound = -1;
            _numVarsFound = -1;
            Log = null;
            ParamNumChanged = null;
            ParamChanged = null;
        }

    }
}
