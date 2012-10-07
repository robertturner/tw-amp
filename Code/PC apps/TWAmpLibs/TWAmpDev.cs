using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EVLibs.Transports;
using EVLibs.Bms;
using System.Threading;

namespace TWAmpLibs
{
    public class TWAmpDev : DevProcBase
    {

        public enum Devs : byte
        {
            TYPE_TWAMP = 0x09,
        };

        public enum TWAMP_CMDS : byte
        {
            CMDS_GET_INCREMENTING_VAL = BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS + 0x10,
            CMDS_SET_INCREMENTING_VAL,
            CMDS_GET_USER_DATA,
            CMDS_GET_PARAM,
            CMDS_SET_PARAM,
            CMDS_GET_NUM_PARAMS,
            CMDS_GET_VAR,
            CMDS_GET_NUM_VARS,
            CMDS_I2C_TRANSFER,
            CMDS_CLEAR_ERRORS,
            CMDS_FORCE_IO,
        };

        public TWAmpDev()
        {

        }


        private class TWAmpProcDev : BmsProc.DevType
        {
            public TWAmpDev Parent { get; protected set; }
            public TWAmpProcDev(TWAmpDev parent, string name, byte id, BmsProc.CmdHandler cmdCallback, BmsProc.UnexpectedCmdHandler unexpectedHandler, BmsProc.FailedCmdHandler failedCallback)
                : base(name, id, cmdCallback, unexpectedHandler, failedCallback)
            { Parent = parent; }
        }

        protected BmsProc.Cmd[] _cmds = null;
        protected BmsProc.Cmd[] Cmds
        {
            get
            {
                if (_cmds == null)
                {
                    List<BmsProc.Cmd> cmdList = new List<BmsProc.Cmd>(Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)).Length);
                    foreach (TWAmpDev.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)))
                    {
                        cmdList.Add(ToCmd(cmd));
                    }
                    cmdList.Add(new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT));
                    cmdList.Add(new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_FAIL.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_FAIL));
                    _cmds = cmdList.ToArray();
                }
                return _cmds;
            }
        }

        public BmsProc.Cmd ToCmd(TWAmpDev.TWAMP_CMDS cmd)
        {
            return new BmsProc.Cmd(cmd.ToString(), (byte)cmd);
        }

        public BmsProc.DevType Dev
        {
            get
            {
                TWAmpProcDev dev = new TWAmpProcDev(this, TWAmpDev.Devs.TYPE_TWAMP.ToString(), (byte)TWAmpDev.Devs.TYPE_TWAMP, cmdHandler, unexpectedCmdHandler, failedCmdHandler);
                foreach (TWAmpDev.TWAMP_CMDS cmd in Enum.GetValues(typeof(TWAmpDev.TWAMP_CMDS)))
                {
                    dev.Cmds.Add((byte)cmd, new BmsProc.Cmd(cmd.ToString(), (byte)cmd));
                }
                dev.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT, new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT));
                dev.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_FAIL, new BmsProc.Cmd(BmsMaster.BaseCMDS.CMDS_FAIL.ToString(), (byte)BmsMaster.BaseCMDS.CMDS_FAIL));
                return dev;
            }
        }

        protected override bool finishedCmdProcess(BmsProc.BmsNode node, BmsCmdItem sentItem, BmsProc.Cmd receivedCmd, byte[] rxData, TimeSpan timeSpan, string sender, object callerState)
        {
            if (sentItem == null)
            {
                // Probably an event



                return false;
            }
            else
            {
#if false
                if (sentItem.Cmd != receivedCmd) // What we got back wasn't what we sent!
                {
                    return false;
                }
#endif
                if (receivedCmd.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT)
                {
                    if (CmdTimeout == null)
                        return false;
                    CmdTimeout((TWAMP_CMDS)sentItem.Cmd.CmdID, callerState, sender, timeSpan);
                    return true;
                }
                bool handled = true;
                switch ((TWAMP_CMDS)sentItem.Cmd.CmdID)
                {
                    case TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL:
                        {
                            if (DoneGetIncrementingValue == null)
                                return false;
                            bool successful = (sentItem.Cmd == receivedCmd) && (rxData != null) && (rxData.Length == 1);
                            if (!successful && receivedCmd.CmdID != (byte)BmsMaster.BaseCMDS.CMDS_FAIL)
                                return false;
                            DoneGetIncrementingValue(successful, callerState, sender, timeSpan, rxData[0]);
                        }
                        break;
                    case TWAMP_CMDS.CMDS_GET_PARAM:
                        {
                            if (rxData != null && rxData.Length != 8)
                            {
#if false
                                if (item.State.GetType() != typeof(UInt16))
                                    throw new Exception("Wrong data type!");
                                UInt16 index = (UInt16)item.State;
                                Int32 val = (Int32)BmsMaster.bytesToWord(rxData);
                                UInt16 valIdx = BmsMaster.bytesToShort(rxData.SubArray(4, 2));
                                ParamTypes type = (ParamTypes)(BmsMaster.bytesToShort(rxData.SubArray(6, 2)));
                                string valStr;
                                if ((int)type <= 32)
                                {
                                    float v = (float)val / (1L << ((int)type));
                                    valStr = v.ToString();
                                }
                                else
                                    valStr = string.Format("0x{0:X}", val);
                                if (valIdx != index)
                                    log("--> Requested index ({0}) is not what got back ({1}). Val is {2}.", index, valIdx, valStr);
                                else
                                    log("--> Param type {0} @ idx {1} is {2}", type.ToString(), index, valStr);
#endif
                            }
                        }
                        break;
                    default:
                        handled = false;
                        break;
                }
                return handled;
            }
        }

        public delegate void CmdTimeoutHandler(TWAMP_CMDS cmd, object state, string sender, TimeSpan timespan);
        public event CmdTimeoutHandler CmdTimeout;

        public delegate void GetIncrementingValHandler(bool successful, object state, string sender, TimeSpan timespan, byte val);
        public event GetIncrementingValHandler DoneGetIncrementingValue;

        public bool SendGetIncrementingVal(BmsProc.BmsNode destNode, bool forward, object state)
        {
            return SendCmd(ToCmd(TWAMP_CMDS.CMDS_GET_INCREMENTING_VAL), destNode, null, forward, state);
        }


    }
}
