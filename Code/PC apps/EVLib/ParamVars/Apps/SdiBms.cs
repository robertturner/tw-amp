using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EVLibs.ParamVars.Apps
{
    public class SdiBms : IDisposable
    {
        public readonly string VarNameNumCells = "Q00_AVR_V_NUMCELLS",
            CommandNameReadCells = "Q34_AVR_C_BATMON_READ_CELLS",
            CommandNameSetManualBalance = "Q35_AVR_C_BATMON_SET_MANUAL_BALANCE",
            CommandNameReadBalance = "Q35_AVR_C_BATMON_READ_BALANCE",
            CommandNameReadTemps = "Q35_AVR_C_BATMON_READ_TEMPS",
            ParamNameBalanceOverride = "Q00_AVR_P_BATMON_BAL_OVERRIDE";

        protected SdiMgr _sdiMgr;
        protected CommandMgr _cmdMgr = null;
        protected ParamMgr _paramMgr = null;
        protected ParamMgr.Param _paramBalOverride = null;
        protected CommandMgr.Command _cmdReadCells = null, _cmdSetBalanceRes = null, _cmdReadBalance = null, _cmdReadTemps = null;
        protected UInt16 _numCells;
        protected bool _initialised = false;

        public SdiBms(SdiMgr sdi)
        {
            _sdiMgr = sdi;
        }

        public void Dispose()
        {
            ClearLocals();
            _sdiMgr = null;
        }

        private void ClearLocals()
        {
            _paramBalOverride = null;
            _cmdReadCells = null;
            _cmdSetBalanceRes = null;
            _cmdReadBalance = null;
            if (_cmdMgr != null)
            {
                _cmdMgr.Dispose();
                _cmdMgr = null;
            }
            if (_paramMgr != null)
            {
                _paramMgr.Dispose();
                _paramMgr = null;
            }
            _initialised = false;
        }

        public bool Init()
        {
            ClearLocals();
            if (_sdiMgr.HardwareType != SDI.HardwareType.AuxIo) // Only Aux IO has BMS (this class could be made more general by removing this but meh
                return _initialised;
            _cmdMgr = _sdiMgr.CommandMgr;
            _paramMgr = _sdiMgr.ParamMgr;
            _cmdReadTemps = null;
            VarMgr varMgr = _sdiMgr.VarMgr;
            UInt16 numCells;
            try
            {
                 numCells = varMgr.ReadRawVal(VarNameNumCells);
            }
            catch
            {
                return _initialised;
            }
            _numCells = numCells;
            try
            {
                _paramBalOverride = (ParamMgr.Param)((ParamMgr)_paramMgr)[ParamNameBalanceOverride];
            }
            catch
            {
                return _initialised;
            }
            try
            {
                _cmdReadCells = (CommandMgr.Command)((CommandMgr)_cmdMgr)[CommandNameReadCells];
                _cmdSetBalanceRes = (CommandMgr.Command)((CommandMgr)_cmdMgr)[CommandNameSetManualBalance];
                _cmdReadBalance = (CommandMgr.Command)((CommandMgr)_cmdMgr)[CommandNameReadBalance];
            }
            catch
            {
                return _initialised;
            }
            try
            {
                _cmdReadTemps = (CommandMgr.Command)((CommandMgr)_cmdMgr)[CommandNameReadTemps];
            }
            catch
            {
                _initialised = true;
                return _initialised;
            }
            _initialised = true;
            return _initialised;
        }

        public int NumCells
        {
            get
            {
                if (_initialised)
                    return _numCells;
                else
                {
                    if (Init())
                        return _numCells;
                    else
                        return -1;
                }
            }
        }

        public SDI.BatMonBalanceParam[] ReadCellInfos(UInt16[] cellAddresses)
        {
            if (!_initialised)
                throw new Exception("Not initialised");

            // This call can throw an Exception:
            UInt16[] rawInfos = _cmdReadBalance.RunCommand(cellAddresses);
            int num = rawInfos.Length;
            SDI.BatMonBalanceParam[] cellInfos = new SDI.BatMonBalanceParam[num];
            for (int i = 0; i < num; i++)
                cellInfos[i] = SDI.QTypes.BatMonBalanceRes.BatMonBalanceRes(rawInfos[i]);
            return cellInfos;
        }

        public SDI.BatMonBalanceParam[] AllCellInfos { get { return ReadCellInfos(AllCellAddresses); } }

        public bool SetBalanceResistors(SDI.BatMonBalanceParam[] cells)
        {
            int num = cells.Length;
            UInt16[] rawCells = new UInt16[num];
            for (int i = 0; i < num; i++)
                rawCells[i] = SDI.QTypes.BatMonBalanceRes.BatMonBalanceResToInt(cells[i]);
            UInt16[] resp = _cmdSetBalanceRes.RunCommand(rawCells);
            if ((resp == null) || (resp.Length < 1))
                return false;
            return resp[0] != 0;
        }

        public bool SetBalanceResistor(SDI.BatMonBalanceParam cell) { return SetBalanceResistors(new SDI.BatMonBalanceParam[] { cell }); }

        public SDI.BatMonCellVoltage[] ReadCellVoltages(UInt16[] cellAddresses)
        {
            if (!_initialised)
                throw new Exception("Not initialised");
            UInt16[] rawVals = _cmdReadCells.RunCommand(cellAddresses);
            int num = rawVals.Length;
            SDI.BatMonCellVoltage[] voltages = new SDI.BatMonCellVoltage[num];
            for (int i = 0; i < num; i++)
            {
                voltages[i].CellVoltage = SdiMgr.ScaleVal((Int16)rawVals[i], SDI.QTypes.Ltc6802CellVoltage);
                voltages[i].CellAddress = cellAddresses[i];
            }
            return voltages;
        }

        public SDI.BatMonCellVoltage[] AllCellVoltages { get { return ReadCellVoltages(AllCellAddresses); } }

        public SDI.BatMonBatteryTemperature[] ReadTemperatures(UInt16[] tempAddresses)
        {
            if (!_initialised || _cmdReadTemps == null)
                throw new Exception("Not initialised or ReadTempsCmd doesn't exist");
            UInt16[] rawVals = _cmdReadTemps.RunCommand(tempAddresses);
            int num = rawVals.Length;
            SDI.BatMonBatteryTemperature[] temps = new SDI.BatMonBatteryTemperature[num];
            for (int i = 0; i < num; i++)
            {
                UInt16 address = tempAddresses[i];
                temps[i].Temperature = SdiMgr.ScaleVal((Int16)rawVals[i], SDI.QTypes.Ltc6802Temp);
                temps[i].DeviceIndex = (byte)(address / 3);
                temps[i].TemperatureId = (SDI.BatMonBatteryTemperature.TemperatureIds)((byte)(address % 3));
            }
            return temps;
        }

        public SDI.BatMonBatteryTemperature[] AllTemps { get { return ReadTemperatures(AllTemperatureAddresses); } }

        public UInt16[] AllCellAddresses
        {
            get
            {
                if (!_initialised)
                    throw new Exception("Not initialised");
                UInt16[] addresses = new UInt16[_numCells];
                for (int i = 0; i < _numCells; i++)
                    addresses[i] = (UInt16)i;
                return addresses;
            }
        }

        public UInt16[] AllTemperatureAddresses
        {
            get
            {
                if (!_initialised)
                    throw new Exception("Not initialised");
                int n = (_numCells / 12) * 3;
                UInt16[] addresses = new UInt16[n];
                for (int i = 0; i < n; i++)
                    addresses[i] = (UInt16)i;
                return addresses;
            }
        }

        public bool OverrideBmsBalancing
        {
            get
            {
                if (!_initialised)
                    throw new Exception("Not initialised");
                return _paramBalOverride.ReadRaw() != 0;
            }
            set
            {
                if (!_initialised)
                    throw new Exception("Not initialised");
                _paramBalOverride.WriteRaw(value ? (UInt16)1 : (UInt16)0);
            }
        }


    }
}
