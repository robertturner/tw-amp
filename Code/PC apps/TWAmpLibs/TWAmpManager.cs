using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EVLibs.Transports;
using EVLibs.Bms;

namespace TWAmpLibs
{
    public class TWAmpManager : IDisposable
    {
        protected int _numParamsFound = -1;
        protected int _numVarsFound = -1;
        protected bool _disposed = false;

        protected Dictionary<Params, BmsProc.ParamTypes> _paramTypes = new Dictionary<Params, BmsProc.ParamTypes>();
        protected Dictionary<Vars, BmsProc.ParamTypes> _varTypes = new Dictionary<Vars, BmsProc.ParamTypes>();

        public TWAmpManager(TWAmpDev dev, BmsProc.BmsNode node)
        {
            DevNode = node;
            AmpDev = dev;
            AmpDev.CmdDone += AmpDev_CmdDone;
        }

        public TWAmpDev AmpDev { get; protected set; }
        public BmsProc.BmsNode DevNode { get; protected set; }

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

        public enum FeedbackUpdates : ushort
        {
            UpdateInput = 0,
            UpdateVol,
            UpdateBass,
            UpdateTreble
        };

        [Flags]
        public enum UIEvents : ushort
        {
            VolUpdate = 0x1,
            BassUpdate = 0x2,
            TrebleUpdate = 0x4,
            ButtonPress = 0x8,
            EncFwd = 0x10,
            EncBack = 0x20,
        };

        protected int NumParams { get { return Enum.GetValues(typeof(Params)).Length; } }

        protected int NumVars { get { return Enum.GetValues(typeof(Vars)).Length; } }

        public void Init()
        {
            AmpDev.SendGetNumParams(DevNode, false, this, null);
            AmpDev.SendGetNumVars(DevNode, false, this, null);
        }

        private void AmpDev_CmdDone(BmsProc.BmsNode node, DevProcBase.CmdEventArgs args)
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
                        if (VarNumChanged != null)
                            VarNumChanged(this, node, _numVarsFound, _numVarsFound >= NumVars);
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

                case TWAmpDev.TWAMP_CMDS.CMDS_GET_VAR:
                    {
                        TWAmpDev.GetParamVarArgs ar = args as TWAmpDev.GetParamVarArgs;
                        if (ar == null)
                            throw new Exception("Some processing bug here!");
                        if (ar.Index >= NumVars)
                        {
                            logInt("Received Var index ({0}) exceeds list len ({1})! Stopping.", ar.Index, NumVars);
                            return;
                        }
                        Vars var = (Vars)ar.Index;
                        _varTypes[var] = ar.Type;
                        logInt("Read var idx {0} q{1}, val: {2}", ar.Index, (uint)ar.Type, ar.Val);
                        if (VarChanged != null)
                            VarChanged(this, node, var, ar.Val);
                    }
                    break;

            }
        }

        public delegate void ParamChangedHandler(TWAmpManager sender, BmsProc.BmsNode node, Params param, float value);
        public event ParamChangedHandler ParamChanged;

        public delegate void VarChangedHandler(TWAmpManager sender, BmsProc.BmsNode node, Vars var, float value);
        public event VarChangedHandler VarChanged;

        public delegate void ParamVarNumChangedHandler(TWAmpManager sender, BmsProc.BmsNode node, int numParams, bool allFound);
        public event ParamVarNumChangedHandler ParamNumChanged;
        public event ParamVarNumChangedHandler VarNumChanged;

        public enum Resps
        {
            Successful,
            NotInitialised,
            IndexExceedsFound,
            CouldNotSend,
            CommsFailed,
            Disposed
        };

        public Resps InitParam(Params param)
        {
            if (_disposed)
                return Resps.Disposed;
            if ((int)param >= _numParamsFound)
                return Resps.IndexExceedsFound;
            if (!AmpDev.SendGetParam(DevNode, false, this, null, (UInt16)param))
                return Resps.CouldNotSend;
            return Resps.Successful;
        }

        public Resps InitVar(Vars var)
        {
            if (_disposed)
                return Resps.Disposed;
            if ((int)var >= _numVarsFound)
                return Resps.IndexExceedsFound;
            if (!AmpDev.SendGetVar(DevNode, false, this, null, (UInt16)var))
                return Resps.CouldNotSend;
            return Resps.Successful;
        }

        public Resps SetParam(Params param, float value)
        {
            if (_disposed)
                return Resps.Disposed;
            if (!_paramTypes.ContainsKey(param))
                return Resps.NotInitialised;
            if (!AmpDev.SendSetParam(DevNode, false, this, null, (UInt16)param, TWAmpDev.SetParamScale(value, _paramTypes[param])))
                return Resps.CouldNotSend;
            return Resps.Successful;
        }

        public class GetParamVarRes
        {
            public Resps Result { get; protected set; }
            public float Val { get; protected set; }
            public GetParamVarRes(Resps res, float val)
            { Result = res; Val = val; }
        }

        public async Task<GetParamVarRes> GetParamAsync(Params param)
        {
            if (_disposed)
                return new GetParamVarRes(Resps.Disposed, 0);
            else if ((int)param >= _numParamsFound)
                return new GetParamVarRes(Resps.IndexExceedsFound, 0);
            else
            {
                var res1 = await AmpDev.GetParamAsync(DevNode, false, (UInt16)param);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return new GetParamVarRes(Resps.Successful, res1.Val);
                else
                    return new GetParamVarRes(Resps.CommsFailed, 0);
            }
        }

        public async Task<GetParamVarRes> GetVarAsync(Vars var)
        {
            if (_disposed)
                return new GetParamVarRes(Resps.Disposed, 0);
            else if ((int)var >= _numVarsFound)
                return new GetParamVarRes(Resps.IndexExceedsFound, 0);
            else
            {
                var res1 = await AmpDev.GetVarAsync(DevNode, false, (UInt16)var);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return new GetParamVarRes(Resps.Successful, res1.Val);
                else
                    return new GetParamVarRes(Resps.CommsFailed, 0);
            }
        }

        public async Task<Resps> SetParamAsync(Params param, float val)
        {
            if (_disposed)
                return Resps.Disposed;
            else if ((int)param >= _numParamsFound)
                return Resps.IndexExceedsFound;
            else if (!_paramTypes.ContainsKey(param))
                return Resps.NotInitialised;
            else
            {
                Int32 v = TWAmpDev.SetParamScale(val, _paramTypes[param]);
                var res1 = await AmpDev.SetParamAsync(DevNode, false, (UInt16)param, v);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return Resps.Successful;
                else
                    return Resps.CommsFailed;
            }
        }

        public class ForceUIEventRes
        {
            public Resps Result { get; protected set; }
            public UIEvents EventsPending { get; protected set; }
            public UIEvents EventSent { get; protected set; }
            public ForceUIEventRes(Resps res, UIEvents eventsPending, UIEvents eventsSent)
            { Result = res; EventsPending = eventsPending; EventSent = eventsSent; }
            public ForceUIEventRes(Resps res)
            { Result = res; EventsPending = 0; EventSent = 0; }
        }

        public async Task<ForceUIEventRes> ForceUIEventAsync(UIEvents eventToForce)
        {
            if (_disposed)
                return new ForceUIEventRes(Resps.Disposed);
            else
            {
                var res1 = await AmpDev.ForceUIEventAsync(DevNode, false, (byte)eventToForce);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return new ForceUIEventRes(Resps.Successful, (UIEvents)res1.EventsPending, (UIEvents)res1.SentEvents);
                else
                    return new ForceUIEventRes(Resps.CommsFailed);
            }
        }

        public class UpdateEventsRes
        {
            public Resps Result { get; protected set; }
            public UIEvents Events { get; protected set; }
            public UInt16 UpdateRate { get; protected set; }
            public UpdateEventsRes(Resps res, UIEvents events, UInt16 updateRate)
            { Result = res; Events = events; UpdateRate = updateRate; }
            public UpdateEventsRes(Resps res)
            { Result = res; Events = 0; UpdateRate = 0; }
        }

        public async Task<UpdateEventsRes> GetEventsAsync()
        {
            if (_disposed)
                return new UpdateEventsRes(Resps.Disposed);
            else
            {
                var res1 = await AmpDev.GetUpdateEventsAsync(DevNode, false);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return new UpdateEventsRes(Resps.Successful, (UIEvents)res1.AllFeedbacks, res1.EventRate);
                else
                    return new UpdateEventsRes(Resps.CommsFailed);
            }
        }

        public async Task<UpdateEventsRes> UpdateEventsAsync(UIEvents eventsToSet, UInt16 eventRate)
        {
            if (_disposed)
                return new UpdateEventsRes(Resps.Disposed);
            else
            {
                var res1 = await AmpDev.UpdateEventsAsync(DevNode, false, (UInt16)eventsToSet, eventRate);
                if (res1.RespState == DevProcBase.CmdRespState.Successful)
                    return new UpdateEventsRes(Resps.Successful, (UIEvents)res1.AllFeedbacks, res1.EventRate);
                else
                    return new UpdateEventsRes(Resps.CommsFailed);
            }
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
            if (AmpDev != null)
            {
                AmpDev.CmdDone -= AmpDev_CmdDone;
                AmpDev = null;
            }
            if (DevNode != null)
            {
                DevNode = null;
            }
            _numParamsFound = -1;
            _numVarsFound = -1;
            Log = null;
            ParamNumChanged = null;
            ParamChanged = null;
        }

    }
}
