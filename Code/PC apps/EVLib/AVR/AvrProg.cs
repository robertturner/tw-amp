using System;
using System.Collections.Generic;
using System.Text;
using EVLibs.ParamVars;
using System.Threading;

namespace EVLibs.AVR
{
    public class AvrProg
    {
        private UInt16 _pageSize = 0, _flashSize = 0;
        protected SDIClient _sdiClient;
        protected DebugLevel _debugLevel;

        protected SdiMgr _sdiMgr = null;
        protected ParamMgr _paramMgr = null;
        protected VarMgr _varMgr = null;
        protected CommandMgr _cmdMgr = null;
        protected bool e2CmdExists = false;

        public enum DebugLevel
        {
            None = 0,
            Default,
            Full
        }

        const string VarStrPageSize = "Q00_AVRB_V_PAGE_SIZE",
            VarStrFlashSize = "Q00_AVRB_V_FLASH_SIZE",
            VarStrPageCrc = "Q00_AVRB_V_PAGE_CRC",
            ParamStrPageIndex = "Q00_AVRB_P_PAGE_INDEX",
            ParamStrWriteCrc = "Q00_AVRB_P_PAGE_WRITE_CRC",
            ParamStrProgramming = "Q00_AVRB_P_PROGRAMMING",
            CommandStrPageWrite = "Q00_AVRB_C_PAGE_WRITE",
            CommandStrRunApp = "Q00_AVRB_C_RUN_APP",
            CommandStrSetE2 = "Q00_AVRB_C_SET_E2";
        string[] ParamStrings = { ParamStrPageIndex, ParamStrWriteCrc, ParamStrProgramming },
            VarStrings = { VarStrFlashSize, VarStrPageCrc, VarStrPageSize },
            CommandStrings = { CommandStrPageWrite, CommandStrRunApp };


        public AvrProg(SDIClient client, DebugLevel debugLevel)
        { _sdiClient = client; _debugLevel = debugLevel; }

        public UInt16 PageSize { get { return _pageSize; } }

        public UInt16 FlashSize { get { return _flashSize; } }

        private void WriteLineDebug(string text)
        {
            if (_debugLevel == DebugLevel.Full)
                Console.WriteLine("AvrBoot: " + text);
        }

        private void WriteLine(string text)
        {
            switch (_debugLevel)
            {
                case DebugLevel.None:
                    return;
                case DebugLevel.Default:
                case DebugLevel.Full:
                    Console.WriteLine("AvrBoot: " + text);
                    break;
            }
        }

        public bool StartBootloader()
        {
            WriteLineDebug("Doing bootloader init");
            if (_paramMgr != null || _varMgr != null)
            {
                WriteLineDebug("Existing param and or var managers already exist!");
                return false;
            }

            SDIClient.ReadConfigResponse resp;
            SDI.Status s = _sdiClient.ReadConfig(null, out resp);
            if (resp == null)
                return false;
            
            WriteLineDebug("Read config: HW: \"" + resp.Hardware.ToString() + "\", Params ver = " + resp.ParamsVer.ToString() +
                    ", Num params = " + resp.NumParams.ToString() + ", Num vars = " + resp.NumVars + ", Num commands = " + resp.NumCommands);
            if (resp.Hardware != SDI.HardwareType.HwBoot)
                return false;

            WriteLineDebug("Creating sdi mgr");
            _sdiMgr = new SdiMgr(_sdiClient, true);

            WriteLineDebug("Creating var mgr");
            _varMgr = _sdiMgr.VarMgr;

            WriteLineDebug("Creating param mgr");
            _paramMgr = _sdiMgr.ParamMgr;

            WriteLineDebug("Creating command mgr");
            _cmdMgr = _sdiMgr.CommandMgr;

            //Thread.Sleep(10);

            // Check that all the required params/var/commands are present in the device
            string[] devStrings = _varMgr.IdNames;
            foreach (string s1 in VarStrings)
            {
                bool found = false;
                foreach (string s2 in devStrings)
                {
                    if (s2.Equals(s1))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    WriteLineDebug("Bootloader device doesn't have var " + s1);
                    return false;
                }
            }
            //Thread.Sleep(10);
            devStrings = _paramMgr.IdNames;
            foreach (string s1 in ParamStrings)
            {
                bool found = false;
                foreach (string s2 in devStrings)
                {
                    if (s2.Equals(s1))
                        found = true;
                }
                if (!found)
                {
                    WriteLineDebug("Bootloader device doesn't have param " + s1);
                    return false;
                }
            }
            //Thread.Sleep(10);
            devStrings = _cmdMgr.IdNames;
            foreach (string s1 in CommandStrings)
            {
                bool found = false;
                foreach (string s2 in devStrings)
                {
                    if (s2.Equals(s1))
                        found = true;
                    else if (!e2CmdExists && s2.Equals(CommandStrSetE2))
                        e2CmdExists = true;
                }
                if (!found)
                {
                    WriteLineDebug("Bootloader device doesn't have command " + s1);
                    return false;
                }
            }
            WriteLineDebug("All var/params/commands found");

            //Thread.Sleep(20);
            _pageSize = (UInt16)_varMgr.ReadRawVal(VarStrPageSize);
            //Thread.Sleep(10);
            _flashSize = (UInt16)_varMgr.ReadRawVal(VarStrFlashSize);

            WriteLineDebug("Page size: " + _pageSize.ToString() + " bytes, Flash size: " + _flashSize.ToString() + " bytes.");


            /*this.port.DiscardInBuffer();
            if (!WaitForCommand(Commands.StartBootload, null))
                return false;
            this.pageSize = (byte)this.port.ReadByte();
            byte[] temp = new byte[2] { (byte)this.port.ReadByte(), (byte)this.port.ReadByte() };
            this.flashSize = Endian8to16(temp);
            WriteLineDebug("Page size: " + this.pageSize.ToString() + " bytes, Flash size: " + this.flashSize.ToString() + " bytes.");*/
            return true;
        }

        public void WriteFlash(byte[] data)
        {
            byte[] pageData = new byte[_pageSize];
            int pages = data.Length / _pageSize;//, progressCursor = 0;
            if (data.Length % _pageSize != 0)
                pages++;
            WriteLine("Writing " + data.Length.ToString() + " bytes of data to flash over " + pages.ToString() + " pages (max pages: " + (_flashSize / _pageSize).ToString() + ")");

            _paramMgr.WriteParamRaw(ParamStrProgramming, 1);
            for (UInt16 i = 0, j = 0; i < pages; i++)
            {
                if (data.Length - j < _pageSize)
                {
                    Array.ConstrainedCopy(data, j, pageData, 0, data.Length - j);
                    for (int k = data.Length - j; k < _pageSize; k++)
                        pageData[k] = 0xFF;
                }
                else
                    Array.ConstrainedCopy(data, j, pageData, 0, _pageSize);
                WritePage(pageData, i);
                j += _pageSize;
                if (_debugLevel == DebugLevel.Default)
                {
                    try
                    {
                        //Console.CursorLeft = progressCursor + (ProgressBarWidth * i) / pages;
                    }
                    catch { }
                    Console.Write('#');
                }
            }
            _paramMgr.WriteParamRaw(ParamStrProgramming, 0);
            if (_debugLevel == DebugLevel.Default)
                Console.WriteLine("");
            WriteLine(pages.ToString() + " pages written successfully");
        }


        public void WritePage(byte[] pageData, UInt16 pageNum)
        {
            WriteLineDebug("PageWrite started. Page " + pageNum.ToString() + ", length = " + pageData.Length.ToString());
            if (_pageSize == 0 || _pageSize != pageData.Length)
                throw new Exception("data length and page size are not the same!");

            UInt16 dataCrc = CrcCCITT(pageData);

            //Thread.Sleep(100);
            _paramMgr.WriteParamRaw(ParamStrPageIndex, pageNum);
            //Thread.Sleep(100);
            _paramMgr.WriteParamRaw(ParamStrWriteCrc, dataCrc);

            //Thread.Sleep(100);
            UInt16 a = _paramMgr.ReadRawVal(ParamStrPageIndex);
            //Thread.Sleep(100);
            UInt16 b = _paramMgr.ReadRawVal(ParamStrWriteCrc);
            if (a != pageNum || b != dataCrc)
            {
                WriteLineDebug("Written page num and crc didn't return correctly!");
                return;
            }

            UInt16[] packet = new UInt16[_pageSize / 2];
            for (int i = 0; i < packet.Length; i++)
            {
                packet[i] = (UInt16)(pageData[i * 2] | ((UInt16)pageData[i * 2 + 1] << 8));
            }
            //Thread.Sleep(100);
            bool successful = false;
            for (int i = 0; i < 10; i++)
            {
                UInt16[] res = ((CommandMgr.Command)_cmdMgr[CommandStrPageWrite]).RunCommand(packet);
                if (res == null)
                {
                    //throw new Exception("Send error");
                    WriteLineDebug("Timed out on " + (i+1).ToString() + " go");
                }
                else
                {
                    successful = true;
                    break;
                }
            }
            if (!successful)
                throw new Exception("Fail!");
            //Thread.Sleep(100);
        }

        public void WriteE2(UInt16[] addresses, Int16[] values)
        {
            WriteLineDebug("WriteE2 started. " + addresses.Length.ToString() + " entries");
            if (addresses.Length != values.Length)
                throw new Exception("E2 addresses and entries length aren't the same!!!");
            if (!e2CmdExists)
            {
                WriteLineDebug("E2 cmd string doesn't exist in device!");
                return;
            }

            UInt16[] txData = new UInt16[addresses.Length * 2];
            for (int i = 0; i < addresses.Length; i++)
            {
                txData[i*2] = addresses[i];
                txData[i*2+1] = (UInt16)values[i];
            }
            UInt16[] res = ((CommandMgr.Command)_cmdMgr[CommandStrSetE2]).RunCommand(txData);
            if (res == null)
                WriteLineDebug("Timed out");
            else
                WriteLineDebug("WriteE2 finished. Wrote " + addresses.Length.ToString() + " entries");
        }

        public void RunApp()
        {
            ((CommandMgr.Command)_cmdMgr[CommandStrRunApp]).RunCommand(new UInt16[] { });
        }

        public static UInt16 CrcCCITT(byte[] data)
        {
            UInt16 crc = 0xFFFF;
            foreach (byte d in data)
                crc = crc_ccitt_update(crc, d);
            return crc;
        }

        public static UInt16 crc_ccitt_update(UInt16 crc, byte data)
        {
            data ^= lo8(crc);
            data ^= (byte)(data << 4);
            return (UInt16)((((UInt16)data << 8) | hi8(crc)) ^ (byte)(data >> 4)
                ^ ((UInt16)data << 3));
        }

        public static byte lo8(UInt16 d) { return (byte)(d & 0xFF); }

        public static byte hi8(UInt16 d) { return (byte)(d >> 8); }

    }
}
