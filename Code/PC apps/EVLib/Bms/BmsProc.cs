using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.ComponentModel;
using EVLibs.Transports;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace EVLibs.Bms
{
    public class BmsProc : ICommsProc, IDisposable
    {
        protected SynchronizationContext syncContext;
        protected BindingList<BmsCmdItem> pendingCommands = new BindingList<BmsCmdItem>();
        protected BindingList<BmsNode> knownNodes = new BindingList<BmsNode>();
        protected BmsMaster bms;
        protected Dictionary<byte, DevType> devs_m = new Dictionary<byte, DevType>();

        private Timer timer_m = null;
        protected System.Diagnostics.Stopwatch stopwatch_m = null;

        public delegate bool CmdHandler(object sender, BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan);
        public delegate bool UnexpectedCmdHandler(object sender, BmsNode node, Cmd cmd, byte[] rxData);
        public delegate bool FailedCmdHandler(object sender, BmsNode node, BmsCmdItem sentItem, Cmd receivedCmd, byte[] rxData, TimeSpan timespan);


        public delegate DevType PopulateDevCmdsHandler(byte devID);
        protected PopulateDevCmdsHandler PopulateDevCmdsCallback;

        protected byte[] bmsMasterCmdsByte;
        protected Dictionary<byte, Cmd> bmsMasterCmds;

        public class DevType
        {
            public byte ID;
            public string Name;
            public Dictionary<byte, Cmd> Cmds = new Dictionary<byte, Cmd>();
            public CmdHandler CmdCallback;
            public UnexpectedCmdHandler UnexpectedCmdCallback;
            public FailedCmdHandler FailedCmdHandler;
            public DevType(string name, byte id, CmdHandler cmdCallback, UnexpectedCmdHandler unexpectedHandler, FailedCmdHandler failedCallback) 
            {
                Name = name; ID = id; CmdCallback = cmdCallback; UnexpectedCmdCallback = unexpectedHandler; FailedCmdHandler = failedCallback;
            }
            public DevType(string name, byte id, CmdHandler cmdCallback, UnexpectedCmdHandler unexpectedHandler)
                : this(name, id, cmdCallback, unexpectedHandler, null)
            { }
            public DevType(string name, byte id, CmdHandler cmdCallback)
                : this(name, id, cmdCallback, null, null)
            { }
            public bool IsBootType { get { return (ID & (int)BmsProc.TYPE_IDS.TYPE_BOOT_MASK) != 0; } }
            public override string ToString() { return Name; }
        }

        [DataContract]
        public class Cmd : IEquatable<Cmd>, IComparable<Cmd>
        {
            [DataMember]
            public string Name;
            [DataMember]
            public byte CmdID;
            [DataMember]
            public bool Response = false;
            public Cmd(string name, byte cmd) { Name = name; CmdID = cmd; }

            public Cmd WithResponse { get { Cmd c = new Cmd(Name, CmdID); c.Response = true; return c; } }
            public void SetForward() { CmdID = (byte)(CmdID | (int)BmsMaster.BaseCMDS.CMDS_FORWARD); }
            public void ClearForward() { CmdID = (byte)(CmdID & ~(int)BmsMaster.BaseCMDS.CMDS_FORWARD); }
            public override string ToString() { return Name; }
            public bool Equals(Cmd other) { return Name.Equals(other.Name); }
            public int CompareTo(Cmd other) { return Name.CompareTo(other.Name); }
            public override bool Equals(object obj)
            {
                Cmd other = obj as Cmd;
                return other != null && Equals(other);
            }
            public override int GetHashCode()
            {
                return Name.GetHashCode();
            }
        }

        protected DevType PopulateCmd(TYPE_IDS id)
        {
            DevType dev = new DevType(id.ToString(), (byte)id, new CmdHandler(BmsCmdHandler));
            devs_m[(byte)id] = dev;
            return dev;
        }

        public BmsProc(ITransport transport, PopulateDevCmdsHandler populateDevCmdsCallback)
        {
            Timeout = 1500;
            TxTime = 500;
            ChunkSize = 240;
            syncContext = SynchronizationContext.Current;
            if (syncContext == null)
                syncContext = new SynchronizationContext();
            PopulateDevCmdsCallback = populateDevCmdsCallback;

            bmsMasterCmds = new Dictionary<byte, Cmd>(Enum.GetValues(typeof(BmsMaster.BaseCMDS)).Length);
            foreach (BmsMaster.BaseCMDS cmd in Enum.GetValues(typeof(BmsMaster.BaseCMDS)))
            {
                bmsMasterCmds.Add((byte)cmd, BmsMasterCmdAsCmd(cmd));
            }
            bmsMasterCmdsByte = bmsMasterCmds.Keys.ToArray();

            this.bms = new BmsMaster(transport, new BmsMaster.ProcessMsgHandler(msgHandler), 1000, BmsMaster.BMS_MASTER_ADDRESS);

            // Populate known devices and commands:
            PopulateCmd(TYPE_IDS.TYPE_BMS_BOOT);
            PopulateCmd(TYPE_IDS.TYPE_BMS_DEVEL1_BOOT);
            DevType d1 = PopulateCmd(TYPE_IDS.TYPE_BMS);
            DevType d2 = PopulateCmd(TYPE_IDS.TYPE_BMS_DEVEL1);
            foreach (BmsCMDS cmd in Enum.GetValues(typeof(BmsCMDS)))
            {
                d1.Cmds.Add((byte)cmd, new Cmd(cmd.ToString(), (byte)cmd));
                d2.Cmds.Add((byte)cmd, new Cmd(cmd.ToString(), (byte)cmd));
            }
        }

        public enum TYPE_IDS : byte // Known IDs
        {
            TYPE_MASTER = 0x00,
            TYPE_BMS = 0x01,
            TYPE_BMS_DEVEL1 = 0x21,
            TYPE_MASTER_BOOT = 0x40,
            TYPE_BMS_BOOT = 0x41,
            TYPE_BMS_DEVEL1_BOOT = 0x61,

            TYPE_BOOT_MASK = 0x40
        };

        public enum BmsCMDS // Known BMS cmds
        {
            CMDS_START_READ_VOLTAGE = BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS + 0x10,
            CMDS_GET_INCREMENTING_VAL,
            CMDS_SET_INCREMENTING_VAL,
            CMDS_GET_USER_DATA,
            CMDS_GET_PARAM,
            CMDS_SET_PARAM,
            CMDS_GET_NUM_PARAMS,
            CMDS_GET_VAR,
            CMDS_GET_NUM_VARS,
            CMDS_SET_BALANCE,
            CMDS_READ_RAM
        };

        public enum ParamTypes
        {
            q0 = 0,
            q12 = 12,
            q15 = 15,
            qHex = 32
        };

        [DataContract]
        public class BmsNode
        {
            [DataMember]
            public byte Address { get; protected set; }
            [DataMember]
            public DevType Type { get; protected set; }
            [DataMember]
            public UInt32 Signature { get; protected set; }
            [DataMember]
            protected bool sigSet = false;
            public BmsNode(byte address, DevType type) { Address = address; Type = type; }
            public BmsNode(byte address, DevType type, UInt32 signature) { Address = address; Type = type; Signature = signature; sigSet = true; }
            public string SignatureString { get { return sigSet ? string.Format("0x{0:X}", Signature) : "Unknown Sig"; } }
        }

        public Dictionary<byte, DevType> Devs { get { return devs_m; } }

        public BindingList<BmsCmdItem> RunningCommands { get { return pendingCommands; } }

        public BindingList<BmsNode> KnownNodes { get { return knownNodes; } }

        public event Action<bool> PausedChanged;

        private bool _pause = false, _inPaused = false;
        public bool Pause 
        { 
            get { return _pause; }
            set
            {
                _pause = value;
                if (!_inPaused && PausedChanged != null)
                {
                    _inPaused = true;
                    PausedChanged(_pause);
                    _inPaused = false;
                }
                NextCmdInQueue();
            }
        }

        public bool VerboseLogging { get; set; }

        public int Timeout { get; set; }

        public int TxTime { get; set; }

        public int ChunkSize { get; set; }

        public event Action<string> Logger;

        public static string ByteArrayToString(byte[] data)
        {
            if (data == null)
                return "0";
            else
            {
                string res = data.Length.ToString();
                if (data.Length > 0)
                {
                    for (int i = 0; i < data.Length; i++)
                        res += String.Format(", [{0}]=0x{1:X}", i, data[i]);
                }
                return res;
            }
        }

        public void Dispose()
        {
            BmsMaster m = bms;
            PausedChanged = null;
            bms = null;
            m.Dispose();
            Logger = null;
            pendingCommands = null;
            knownNodes = null;
        }

        public void logVerbose(string text, params object[] args)
        {
            if (VerboseLogging)
                log(text, args);
        }

        public void log(string text, params object[] args)
        {
            if (Logger == null)
                return;
            if (args != null && args.Length > 0)
                text = String.Format(text, args);
            string t = DateTime.Now.ToString();
            if ((stopwatch_m != null) && (stopwatch_m.ElapsedMilliseconds > 0))
                t += ", in " + Duration;
            text = t + ": " + text;
            Logger(text);
        }

        public static Cmd BmsMasterCmdAsCmd(BmsMaster.BaseCMDS cmd)
        {
            return new Cmd(cmd.ToString(), (byte)cmd);
        }

        /* Commands */
        public bool AddCmd(BmsCmdItem item)
        {
            lock (pendingCommands)
            {
                pendingCommands.Add(item);
            }
            NextCmdInQueue();
            return true;
        }

        public void ResetAddress(byte destAddr)
        {
            AddCmd(new BmsCmdItem(BmsMasterCmdAsCmd(BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS), destAddr, null, (BmsMaster.BMS_BROADCAST != destAddr) ? (new byte[] { destAddr }) : null, null));
        }

        public void StartProgApp(byte[] destAddresses, byte[] binData, bool asForwardedCmd)
        {
            StartProg(true, destAddresses, binData, asForwardedCmd);
        }

        public void StartProgBoot(byte[] destAddresses, byte[] binData, bool asForwardedCmd)
        {
            StartProg(false, destAddresses, binData, asForwardedCmd);
        }

        public void StartProg(bool app, byte[] destAddresses, byte[] binData, bool asForwardedCmd)
        {
            if (destAddresses == null || destAddresses.Length < 1)
            {
                log("No addresses!");
                return;
            }
            if (binData == null)
            {
                log("Empty data!");
                return;
            }
            if (asForwardedCmd && destAddresses.Length > 1)
            {
                log("Only expect top address for forwarded write!");
                return;
            }

            AppProgrammerGroup progGroup = new AppProgrammerGroup(destAddresses, binData);

            uint size = (uint)binData.Length;
            uint crc = progGroup.Crc;
            byte[] txData = new byte[8];
            Array.Copy(BmsMaster.wordToBytes(size), txData, 4);
            Array.Copy(BmsMaster.wordToBytes(crc), 0, txData, 4, 4);

            string appOrBootStr = app ? "App" : "Boot";
            Cmd cmd = BmsMasterCmdAsCmd(app ? BmsMaster.BaseCMDS.CMDS_PROG_START_APP : BmsMaster.BaseCMDS.CMDS_PROG_START_BOOT);

            if (destAddresses.Length > 1)
            {
                log("Programming {0} to {1} nodes, size={2}, crc=0x{3:X}", appOrBootStr, destAddresses.Length, size, crc);
                foreach (byte nodeAddr in destAddresses)
                    AddCmd(new BmsCmdItem(cmd, nodeAddr, txData, new byte[] { nodeAddr }, progGroup));
            }
            else
            {
                log("Starting {0} update. Dest={1}, size={2}, crc=0x{3:X}", appOrBootStr, destAddresses[0], size, crc);
                if (asForwardedCmd) cmd.SetForward();
                byte[] expectedResps = asForwardedCmd ? ExpectedForwardingAddresses(destAddresses[0]) : (new byte[] { destAddresses[0] });
                AddCmd(new BmsCmdItem(cmd, destAddresses[0], txData, expectedResps, progGroup));
            }
        }

        public void RunApp(bool app, byte[] addresses)
        {
            Array.Sort<byte>(addresses);
            byte addr = addresses[addresses.Length - 1];
            byte[] remaining = (addresses.Length > 1) ? addresses.SubArray(0, addresses.Length - 1) : null;
            byte[] data = new byte[] { app ? (byte)BmsMaster.APP_STATE.APP_APP : (byte)BmsMaster.APP_STATE.APP_BOOT };
            AddCmd(new BmsCmdItem(BmsMasterCmdAsCmd(BmsMaster.BaseCMDS.CMDS_RUN), addr, data, new byte[] { addr }, remaining));
        }

        public static byte[] ExpectedForwardingAddresses(byte topAddress)
        {
            return Enumerable.Range(1, topAddress).Select<int, byte>((x) => (byte)x).ToArray();
        }

        /* Protected members */

        protected class AppProgrammerGroup
        {
            public Dictionary<byte, bool> Addresses { get; protected set; }
            public byte[] Data { get; protected set; }
            public UInt32 Crc { get; protected set; }

            public AppProgrammerGroup(byte[] addresses, byte[] data)
            {
                Addresses = new Dictionary<byte, bool>(addresses.Length);
                foreach (byte b in addresses)
                    Addresses.Add(b, false);
                Data = data;
                Crc = BmsMaster.CalcCRC32(data);
            }

            public void AddressDone(byte address)
            {
                Addresses[address] = true;
            }

            public int NumAddresses { get { return Addresses.Count; } }

            public bool AllDone
            {
                get
                {
                    return !Addresses.ContainsValue(false);
                }
            }
        }

        protected class AppProgrammerState
        {
            public int Index { get; set; }
            public byte[] Data { get; protected set; }
            public int ChunkSize { get; protected set; }
            public int LastChunkSize { get; protected set; }
            public int LastChunkIndex { get; protected set; }
            public byte[] DestAddresses { get; protected set; }

            public AppProgrammerState(byte[] data, int chunkSize, byte[] destAddresses) { this.Data = data; Index = 0; this.ChunkSize = chunkSize; LastChunkSize = 0; LastChunkIndex = 0; DestAddresses = destAddresses; }
            public byte[] NextChunk()
            {
                if (Index >= Data.Length)
                    return null;
                int size = ChunkSize, spaceLeft = Data.Length - Index;
                if (spaceLeft < size)
                    size = spaceLeft;
                byte[] chunk = Data.SubArray(Index, size);
                LastChunkIndex = Index;
                LastChunkSize = size;
                Index += size;
                return chunk;
            }
        }

        protected string Duration
        {
            get
            {
                if (stopwatch_m == null)
                    return "?";
                TimeSpan ts = stopwatch_m.Elapsed;
                return string.Format("{0:00}.{1:000}", ts.Seconds, ts.Milliseconds);
            }
        }

        private System.Threading.ManualResetEvent _sync = new System.Threading.ManualResetEvent(false);

        protected bool msgHandler(BmsMaster master, byte dest, byte src, byte cmdByte, byte msgId, byte[] rxData)
        {
            bool res = false;
            syncContext.Post(delegate { res = internalMsgHandler(master, dest, src, cmdByte, msgId, rxData); }, null);
            return res;
        }

        private bool internalMsgHandler(BmsMaster master, byte dest, byte src, byte cmdByte, byte msgId, byte[] rxData)
        {
            _sync.WaitOne();

            bool handled = false;
            try
            {
                if (this.bms == null)
                    return false;

                bool resp = (msgId & BmsMaster.ID_RESPONSE) != 0;
                msgId = (byte)(msgId & ~BmsMaster.ID_RESPONSE);

                BmsNode node = null;
                if (src < knownNodes.Count)
                {
                    node = knownNodes[src];
                    if (node.Address != src)
                        throw new Exception("Known nodes list index is meant to match node address!!");
                }

                DevType dev = (node != null) ? node.Type : new DevType("Unknown (" + src.ToString() + ")", src, null);

                if (!dev.Cmds.ContainsKey(cmdByte) && !bmsMasterCmdsByte.Contains(cmdByte))
                {
                    StopTimer();
                    log("Unknown dev cmd: Src dev={0}({1}), cmd={2}, id={3}", dev.Name, src.ToString(), cmdByte.ToString(), msgId);
                    return false;
                }
                Cmd command;
                if (dev.Cmds.ContainsKey(cmdByte))
                    command = dev.Cmds[cmdByte];
                else
                    command = bmsMasterCmds[cmdByte];

                BmsCmdItem item;
                lock (pendingCommands)
                {
                    if (pendingCommands.Count < 1 || (item = pendingCommands[0]) == null)
                    {
                        if (dev.UnexpectedCmdCallback == null || !dev.UnexpectedCmdCallback(this, node, command, rxData))
                        {
                            StopTimer();
                            log("Unexpected resp: dest=" + dest.ToString() + ", src=" + src.ToString() + ", cmd=" + BmsCmdItem.CmdToString(command) + ", id=" + msgId.ToString() + ", n=" + ByteArrayToString(rxData));
                            return false;
                        }
                        return true;
                    }
                }

                // See if we can't resolve src any further...
                if (node != null && node.Address == (byte)TYPE_IDS.TYPE_MASTER)
                {
                    byte destAddr = item.DestAddr;
                    if (destAddr < knownNodes.Count)
                    {
                        BmsNode newNode = knownNodes[destAddr];
                        if (newNode.Address != destAddr)
                            throw new Exception("Known nodes list index is meant to match node address!!");
                        if (newNode.Type.Cmds.ContainsKey(cmdByte))
                        {
                            node = newNode;
                            dev = node.Type;
                            command = dev.Cmds[cmdByte];
                        }
                    }
                }

                logVerbose((resp ? "Resp" : "Cmd (not resp)") + ": dest=" + dest.ToString() + ", sent to " + item.DestAddr.ToString() + ", src=" + src.ToString() + ", cmd=" + BmsCmdItem.CmdToString(command) + ", id=" + msgId.ToString() + ", n=" + ByteArrayToString(rxData));

                bool timedOut = command.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT;
                if ((item.TxID != msgId) && !timedOut)
                {
                    StopTimer();
                    log("ERROR: Handled msg ID doesn't align with queue! Pausing");
                    Pause = true;
                    return false;
                }
                
                bool expectingThisAddr = item.ExpectingThisAddr(src);
                if (!expectingThisAddr && !timedOut)
                {
                    StopTimer();
                    log("ERROR: Wasn't expecting a response from this address (" + src.ToString() + ")! Pausing");
                    //Pause = true;
                    return false;
                }
                if (item.ExpectResp)
                    item.GotResp(src);
                bool commandFinished = !item.ExpectResp || item.GotAllExpectedResps || timedOut;
                if (commandFinished)
                {
                    StopTimer();
                    lock (pendingCommands)
                    {
                        if (pendingCommands.Count > 0)
                            pendingCommands.RemoveAt(0);
                    }
                }
                TimeSpan timespan = stopwatch_m.Elapsed;

                if (!timedOut)
                {
                    if (expectingThisAddr || item.DestAddr == BmsMaster.BMS_BROADCAST || item.DestAddr == BmsMaster.BMS_NEXT_NODE)
                    {
                        log("Resp " + command.ToString() + " from " + src.ToString());
                    }
                    else
                    {
                        log("Resp, src={0} doesn't match expected!", src);
                    }
                }

                if (rxData == null)
                    rxData = new byte[0];
                handled = true;

                if (cmdByte != item.Cmd.CmdID && dev.FailedCmdHandler != null)
                {
                    handled = dev.FailedCmdHandler(this, node, item, command, rxData, timespan);
                }
                else if (dev.CmdCallback != null && dev.Cmds.ContainsKey(cmdByte))
                {
                    handled = dev.CmdCallback(this, node, item, rxData, timespan);
                }
                else
                {
                    switch (command.CmdID)
                    {
                        case (byte)BmsMaster.BaseCMDS.CMDS_ENUM_NEXT_ADDRESS:
                            if (rxData == null || (rxData.Length != 1 && rxData.Length < 5))
                                log("--> BAD RESPONSE LENGTH");
                            else
                            {
                                byte type = rxData[0];
                                if (!devs_m.ContainsKey(type))
                                {
                                    if (PopulateDevCmdsCallback == null ||
                                        (dev = PopulateDevCmdsCallback(type)) == null)
                                    {
                                        dev = new DevType(string.Format("Unknown (0x{0:X})", type), src, null);
                                    }
                                    devs_m[type] = dev;
                                }
                                else
                                    dev = devs_m[type];

                                string logStr = "--> Node addr= " + src.ToString() + ", type=" + dev.ToString();
                                BmsNode newNode;
                                if (rxData.Length >= 5)
                                {
                                    UInt32 sig = BmsMaster.bytesToWord(rxData.SubArray(1, 4));
                                    newNode = new BmsNode(src, dev, sig);
                                    logStr += ", sig=" + newNode.SignatureString;
                                    if (rxData.Length > 5)
                                    {
                                        if ((rxData[5] & (uint)BmsMaster.ENUM_DEV_PROPS.ENUM_SUPPORT_RETRY) != 0)
                                        {
                                            logStr += ", supports Retry";
                                        }
                                    }
                                }
                                else
                                    newNode = new BmsNode(src, dev);
                                knownNodes.Add(newNode);
                                log(logStr);
                                AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_ENUM_NEXT_ADDRESS, BmsMaster.BMS_NEXT_NODE, new byte[] { src, (byte)(src + 1) }, new byte[] { (byte)(src + 1) }, null));
                            }
                            break;

                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_START_APP:
                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_START_BOOT:
                            {
                                if (rxData == null && rxData.Length != 0)
                                {
                                    log("--> BAD RESPONSE LENGTH");
                                    break;
                                }
                                if (commandFinished)
                                {
                                    AppProgrammerGroup group = item.State as AppProgrammerGroup;
                                    if (group == null)
                                        throw new Exception("Wrong data type!");
                                    group.AddressDone(item.DestAddr);
                                    if (group.AllDone)
                                    {
                                        byte[] addresses = group.Addresses.Keys.ToArray();
                                        bool multiple = addresses.Length > 1;
                                        log("All node" + (multiple ? "s" : "") + "  ready. Starting upload to " + (multiple ? "all" : ("dev " + item.DestAddr.ToString())));
                                        AppProgrammerState state = new AppProgrammerState(group.Data, ChunkSize, addresses);
                                        bool forwarding = (item.Cmd.CmdID & (int)BmsMaster.BaseCMDS.CMDS_FORWARD) != 0;
                                        BmsMaster.BaseCMDS newCmd = (command.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_PROG_START_APP) ? BmsMaster.BaseCMDS.CMDS_PROG_APP : BmsMaster.BaseCMDS.CMDS_PROG_BOOTLOADER;
                                        AddCmd(new BmsCmdItem((BmsMaster.BaseCMDS)(newCmd | (forwarding ? BmsMaster.BaseCMDS.CMDS_FORWARD : 0)),
                                            multiple ? BmsMaster.BMS_BROADCAST : item.DestAddr, state.NextChunk(),
                                            multiple ? null : item.ExpectedAddresses,
                                            state));
                                    }
                                }
                            }
                            break;
                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_APP:
                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_BOOTLOADER:
                            {
                                if (rxData == null && rxData.Length != 0)
                                {
                                    log("--> BAD RESPONSE LENGTH");
                                    break;
                                }
                                if (commandFinished)
                                {
                                    AppProgrammerState state = item.State as AppProgrammerState;
                                    if (state == null)
                                        throw new Exception("Wrong data type!");

                                    int index = state.Index;
                                    byte[] data = state.NextChunk();
                                    bool app = command.CmdID == (byte)BmsMaster.BaseCMDS.CMDS_PROG_APP;
                                    if (data == null)
                                    {
                                        // Finished
                                        log("Sending App finished. Checking crc...");
                                        byte[] destAddresses = (state.DestAddresses.Length > 1) ? state.DestAddresses : item.ExpectedAddresses;
                                        foreach (byte addr in destAddresses)
                                            AddCmd(new BmsCmdItem(app ? BmsMaster.BaseCMDS.CMDS_PROG_READ_CRC_APP : BmsMaster.BaseCMDS.CMDS_PROG_READ_CRC_BOOT, addr, null, new byte[] { addr }, state.Data));
                                    }
                                    else
                                    {
                                        bool forwarding = (item.Cmd.CmdID & (int)BmsMaster.BaseCMDS.CMDS_FORWARD) != 0;
                                        log("Sending chunk index=0x{0:X}, size={1}", index, data.Length);
                                        BmsMaster.BaseCMDS newCmd = app ? BmsMaster.BaseCMDS.CMDS_PROG_APP : BmsMaster.BaseCMDS.CMDS_PROG_BOOTLOADER;
                                        AddCmd(new BmsCmdItem((BmsMaster.BaseCMDS)(newCmd | (forwarding ? BmsMaster.BaseCMDS.CMDS_FORWARD : 0)), item.DestAddr, data, item.ExpectedAddresses, state));
                                    }
                                }
                            }
                            break;

                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_READ_CRC_APP:
                        case (byte)BmsMaster.BaseCMDS.CMDS_PROG_READ_CRC_BOOT:
                            {
                                if (rxData == null || rxData.Length != 12)
                                    log("--> BAD RESPONSE LENGTH");
                                else
                                {
                                    uint size = BmsMaster.bytesToWord(rxData.SubArray(0, 4));
                                    uint crcExpected = BmsMaster.bytesToWord(rxData.SubArray(4, 4));
                                    uint crc = BmsMaster.bytesToWord(rxData.SubArray(8, 4));
                                    byte[] sentData = item.State as byte[];
                                    bool match = size > 0;
                                    if (match)
                                    {
                                        if (sentData != null)
                                        {
                                            uint sentCrc = BmsMaster.CalcCRC32(sentData);
                                            if (sentData.Length != size || crc != crcExpected || crcExpected != sentCrc)
                                            {
                                                match = false;
                                                log("--> Sent size={0}, stored size={1}, crc sent=0x{2:X}, crc expected=0x{3:X}, crc actual=0x{3:X}", sentData.Length, size, sentCrc, crcExpected, crc);
                                            }
                                        }
                                        else
                                        {
                                            if (crc != crcExpected)
                                            {
                                                match = false;
                                                log("--> App size={0}, crc expected=0x{1:X}, crc actual=0x{2:X}", size, crcExpected, crc);
                                            }
                                        }
                                    }
                                    else
                                        log("--> Expected size is 0: nothing there");
                                    if (match)
                                        log("--> App size={0}, crc=0x{1:X} match", size, crc);
                                }
                            }
                            break;

                        case (byte)BmsMaster.BaseCMDS.CMDS_RUN:
                            {
                                if (rxData.Length != 1)
                                    log("--> BAD RESPONSE LENGTH");
                                else
                                {
                                    byte[] remainingAddresses = item.State as byte[];
                                    if (item.TxData == null || item.TxData.Length == 0)
                                    {
                                        log("--> Dev {0} prog is running in {1}", src, ((BmsMaster.APP_STATE)rxData[0]).ToString());
                                    }
                                    else if (item.TxData.Length == 1)
                                    {
                                        bool successful = rxData[0] == 1;
                                        log("--> Run {0} {1}", ((BmsMaster.APP_STATE)item.TxData[0]).ToString(), successful ? "was successful" : "failed!");
                                        if (remainingAddresses != null)
                                        {
                                            byte addr = remainingAddresses[remainingAddresses.Length - 1];
                                            byte[] remaining = (remainingAddresses.Length > 1) ? remainingAddresses.SubArray(0, remainingAddresses.Length - 1) : null;
                                            AddCmd(new BmsCmdItem(BmsMaster.BaseCMDS.CMDS_RUN, addr, item.TxData, new byte[] { addr }, remaining));
                                        }
                                        if (successful)
                                        {
                                            knownNodes.Remove(node);
                                        }
                                    }
                                    else
                                        log("--> UNKNOWN TX DATA LEN!");
                                }
                            }
                            break;

                        case (byte)BmsMaster.BaseCMDS.CMDS_FAIL:
                            if (rxData != null)
                            {
                                BmsMaster.FAIL_RESPONSES r = (BmsMaster.FAIL_RESPONSES)rxData[0];
                                log("--> Failed: " + r.ToString());
                            }
                            else
                                log("-->FAILED no reason");
                            break;
                        case (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT:
                            if (item.DestAddr != BmsMaster.BMS_BROADCAST)
                            {
                                log("TIMEOUT");
                            }
                            else
                            {
                                switch ((BmsMaster.BaseCMDS)(item.Cmd.CmdID))
                                {
#if false
                                case (byte)BmsMaster.BaseCMDS.CMDS_PROG_APP:
                                    {
                                        AppProgrammerState state = item.State as AppProgrammerState;
                                        if (state == null)
                                            throw new Exception("Wrong data type!");

                                        int index = state.Index;
                                        byte[] data = state.NextChunk();
                                        if (data == null)
                                        {
                                            // Finished
                                            log("Sending App finished. Checking crc...");
                                            foreach (byte nodeAddr in state.DestAddresses)
                                                AddCmd(new BmsCmdItem(BmsMaster.CMDS.CMDS_PROG_READ_CRC_APP, nodeAddr, null, new byte[] { nodeAddr }, null));
                                        }
                                        else
                                        {
                                            log("Sending chunk index={0:X}, size={1}", index, data.Length);
                                            AddCmd(new BmsCmdItem(BmsMaster.CMDS.CMDS_PROG_APP, item.DestAddr, data, null, state));
                                        }
                                    }
                                    break;
#endif
                                    default:
                                        log("Broadcast Timeout on unknown command: " + BmsCmdItem.CmdToString(item.Cmd));
                                        break;
                                }
                            }
                            break;

                        default:
                            {
                                handled = false;
                                log("--> Unrecognised cmd response: " + BmsCmdItem.CmdToString(command));
                            }
                            break;
                    }
                }

                NextCmdInQueue();
            }
            catch (Exception e)
            {
                log("!!! Got exception: " + e.Message);
            }
            return handled;
        }

        public bool BmsCmdHandler(object sender, BmsNode node, BmsCmdItem item, byte[] rxData, TimeSpan timespan)
        {
            bool handled = true;

            switch ((BmsCMDS)(item.Cmd.CmdID))
            {
                case BmsCMDS.CMDS_GET_INCREMENTING_VAL:
                    {
                        if (rxData == null || rxData.Length != 1)
                            log("--> BAD RESPONSE LENGTH");
                        else
                            log("--> Val = " + rxData[0].ToString());
                    }
                    break;

                case BmsCMDS.CMDS_START_READ_VOLTAGE:
                    {
                        if (rxData.Length != 2)
                            log("--> BAD RESPONSE LENGTH");
                        else
                        {
                            ushort res = BmsMaster.bytesToShort(rxData);
                            if ((short)res < 0)
                            {
                                log("--> Read failed!");
                            }
                            else
                            {
                                log("--> Got V: {0}", (float)res / (1L << 12));
                            }
                        }
                    }
                    break;

                case BmsCMDS.CMDS_GET_USER_DATA:
                    {
                        if (rxData.Length != 4)
                            log("--> BAD RESPONSE LENGTH");
                        else
                        {
                            if (item.State.GetType() != typeof(UInt16))
                                throw new Exception("Wrong data type!");
                            UInt16 addr = (UInt16)item.State;
                            UInt32 data = BmsMaster.bytesToWord(rxData);
                            log("--> Data @ 0x{0:X} is: 0x{1:X}", addr, data);
                        }
                    }
                    break;

                case BmsCMDS.CMDS_GET_PARAM:
                    {
                        if (rxData.Length != 8)
                            log("--> BAD RESPONSE LENGTH: {0}", rxData.Length);
                        else
                        {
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
                        }
                    }
                    break;

                case BmsCMDS.CMDS_SET_PARAM:
                    {
                        if (rxData != null && rxData.Length != 0)
                            log("--> BAD RESPONSE LENGTH");
                        else
                        {
                            byte[] sentData = item.State as byte[];
                            if (sentData == null)
                                throw new Exception("Wrong data type!");
                            Int32 val = (Int32)BmsMaster.bytesToWord(sentData);
                            UInt16 valIdx = BmsMaster.bytesToShort(sentData.SubArray(4, 2));
                            log("--> Successfully wrote param {0} as 0x{1:X}", valIdx, val);
                        }
                    }
                    break;

                case BmsCMDS.CMDS_GET_NUM_PARAMS:
                    {
                        if (rxData.Length != 2)
                            log("--> BAD RESPONSE LENGTH");
                        else
                        {
                            UInt16 val = BmsMaster.bytesToShort(rxData);
                            log("--> There are {0} params", val);
                        }
                    }
                    break;

                case BmsCMDS.CMDS_GET_VAR:
                    {
                        if (rxData.Length != 8)
                            log("--> BAD RESPONSE LENGTH: {0}", rxData.Length);
                        else
                        {
                            if (item.State.GetType() != typeof(UInt16))
                                throw new Exception("Wrong data type!");
                            UInt16 index = (UInt16)item.State;
                            Int32 val = (Int32)BmsMaster.bytesToWord(rxData);
                            UInt16 valIdx = BmsMaster.bytesToShort(rxData.SubArray(4, 2));
                            ParamTypes type = (ParamTypes)(BmsMaster.bytesToShort(rxData.SubArray(6, 2)));
                            string valStr;
                            if ((int)type < 32)
                            {
                                float v = (float)val / (1L << ((int)type));
                                valStr = v.ToString();
                            }
                            else
                                valStr = string.Format("0x{0:X}", val);
                            if (valIdx != index)
                                log("--> Requested index ({0}) is not what got back ({1}). Val is {2}.", index, valIdx, valStr);
                            else
                                log("--> Var type {0} @ idx {1} is {2}", type.ToString(), index, valStr);
                        }
                    }
                    break;

                case BmsCMDS.CMDS_GET_NUM_VARS:
                    {
                        if (rxData.Length != 2)
                            log("--> BAD RESPONSE LENGTH");
                        else
                        {
                            UInt16 val = BmsMaster.bytesToShort(rxData);
                            log("--> There are {0} vars", val);
                        }
                    }
                    break;

                case BmsCMDS.CMDS_SET_BALANCE:
                    {
                        if (rxData.Length != 0)
                            log("--> BAD RESPONSE LENGTH");
                    }
                    break;

                case BmsCMDS.CMDS_READ_RAM:
                    {
                        if (item.State.GetType() != typeof(UInt16[]))
                            throw new Exception("Wrong data type!");
                        UInt16[] state = (UInt16[])item.State;
                        if (state == null || state.Length != 2)
                            throw new Exception("Wrong data type!");
                        UInt16 addr = state[0];
                        UInt16 num = state[1];
                        if (rxData.Length != num * 4)
                            log("--> BAD RESPONSE LENGTH (got " + rxData + ")");
                        else
                        {
                            var str = "";
                            for (int i = 0; i < num; ++i)
                            {
                                str += string.Format("0x{0:X} ", BmsMaster.bytesToWord(rxData.SubArray(i * 4, 4)));
                            }
                            log("--> At word {0} read: " + str);
                        }
                    }
                    break;

                default:
                    handled = false;
                    break;
            }

            return handled;
        }

        private void StartTimer(int timeout)
        {
            if (stopwatch_m != null)
            {
                stopwatch_m.Stop();
                stopwatch_m = null;
            }
            stopwatch_m = new System.Diagnostics.Stopwatch();
            stopwatch_m.Start();
            if (timer_m != null)
                timer_m.Dispose();
            timer_m = new Timer(timedOut, this, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
            timer_m.Change(timeout, 0);
        }


        private void StopTimer()
        {
            stopwatch_m.Stop();
            if (timer_m != null)
            {
                timer_m.Dispose();
                timer_m = null;
            }
        }

        private void timedOut(object state)
        {
            StopTimer();
            if (bms != null)
            {
                byte id = bms.ProcID;
                bms.Reset();
                this.msgHandler(bms, 0, 0, (byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT, id, null);
            }
            else
                log("TIMED OUT BUT BMS INSTANCE IS NULL!");
        }

        private bool NextCmdInQueue()
        {
            lock (pendingCommands)
            {
                byte id;
                BmsCmdItem item;
                lock (bms)
                {
                    if (Pause ||
                        bms == null ||
                        bms.Busy ||
                        pendingCommands.Count < 1)
                        return false;

                    item = pendingCommands[0];

                    if (item.Sent)
                        return false;

                    // Set up anything before sending the command:
                    switch (item.Cmd.CmdID)
                    {
                        case (byte)BmsMaster.BaseCMDS.CMDS_RESET_ADDRESS:
                            knownNodes.Clear();
                            BmsNode n = new BmsNode((byte)TYPE_IDS.TYPE_MASTER, new DevType("Master", 0, null), 0);
                            n.Type.Cmds.Clear();
                            n.Type.Cmds.Add((byte)BmsMaster.BaseCMDS.CMDS_TIMEOUT, BmsMasterCmdAsCmd(BmsMaster.BaseCMDS.CMDS_TIMEOUT));
                            knownNodes.Add(n);
                            break;
                    }

                    id = bms.SendCmd(item.Cmd.CmdID, item.DestAddr, item.TxData);
                }
                StartTimer(item.ExpectResp ? Timeout : TxTime);
                item.Sent = true;
                if (id == 0)
                {
                    log("Master busy! id:" + bms.ProcID.ToString());
                }
                else
                {
                    item.TxID = id;
                    string text = "Sent: dest=" + item.DestAddr.ToString() + ", cmd=" + BmsCmdItem.CmdToString(item.Cmd) + ", id=" + id.ToString() + ", n=";
                    if (item.TxData == null)
                        text += "0";
                    else
                    {
                        text += item.TxData.Length.ToString();
                        if (item.TxData.Length > 0)
                        {
                            for (int i = 0; i < item.TxData.Length; i++)
                                text += String.Format(", [{0}]=0x{1:X}", i, item.TxData[i]);
                        }
                    }
                    log("Sent " + BmsCmdItem.CmdToString(item.Cmd) + " to " + item.DestAddr.ToString());
                    logVerbose(text);
                }

                _sync.Set();
                return id != 0;
            }
        }



    }

    public static class ArrayExtender
    {
        public static T[] SubArray<T>(this T[] array, int startIndex, int len)
        {
            T[] res = new T[len];
            Array.Copy(array, startIndex, res, 0, len);
            return res;
        }
    }

}
