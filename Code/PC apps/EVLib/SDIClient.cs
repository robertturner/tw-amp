using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using EVLibs.Transports;

namespace EVLibs
{
    public class SDIClient : SDI
    {
        protected int _timeout;
        private byte _index = 1;
        private List<CommandJob> _jobs = new List<CommandJob>();
        protected AsyncFastVarHandler _asyncFastVarCallback = null;

        public delegate void AsyncFastVarHandler(UInt16 fastVarGroup, UInt16[] addresses, UInt16[] vars);

        public SDIClient(IPacketTransport transport, int timeout)
            : base(transport)
        { _timeout = timeout; }

        public override void Dispose()
        {
            base.Dispose();
            if (_jobs != null)
            {
                lock (_jobs)
                {
                    foreach (CommandJob job in _jobs)
                        job.Dispose();
                    _jobs = null;
                }
            }
        }

        public AsyncFastVarHandler AsyncFastVarCallback
        {
            set { _asyncFastVarCallback = value; }
            get { return _asyncFastVarCallback; }
        }

        protected class CommandJob
        {
            public byte Index;
            public Commands Command;
            private Timer timer = null;
            public object Callback, Response = null;
            private TimedOutHandler timeOutCallback;
            public System.Threading.ManualResetEvent SleepingThread = null;
            public delegate void TimedOutHandler(CommandJob obj);
            public CommandJob() { }
            public CommandJob(byte index, Commands command, object callback, TimedOutHandler timeout)
            {
                this.Index = index; this.Command = command; this.Callback = callback; this.timeOutCallback = timeout;
                this.timer = new Timer(timedOut, this, Timeout.Infinite, Timeout.Infinite);
                //this.timer = new Timer();
                //this.timer.AutoReset = false;
                //this.timer.Elapsed += new ElapsedEventHandler(timedOut);
            }

            public void StartTimeout(int timeout)
            {
                if (this.timer == null)
                    throw new Exception("Tried starting timer again! Must be major bug!");
                //this.timer.Interval = timeout;
                //this.timer.Start();
                this.timer.Change(timeout, 0);
            }

            private void timedOut(object state)
            {
                Dispose();
                if (this.timeOutCallback != null)
                    this.timeOutCallback(this);
            }

            public void Dispose()
            {
                if (this.timer != null)
                {
                    //this.timer.Stop();
                    //this.timer.Elapsed -= timedOut;
                    //this.timer.Close();
                    this.timer.Dispose();
                    this.timer = null;
                }
            }
            ~CommandJob() { Dispose(); }
        }

        private Status StartAndSaveJob(Commands command, CmdResponseHandler callback, UInt16[] packet, out object resp)
        {
            //bool ret = true;
            Status status = Status.Successful;
            byte newIndex = _index++;
            if (_index == 0)
                _index = 1;
            lock (_jobs)
            {
                if (_jobs.Count >= 255)
                    throw new Exception("Queue's full! Slow down");

                // check every job that this index hasn't already been used
                for (int i = 0, len = _jobs.Count; i < len; i++)
                {
                    CommandJob j = _jobs[i];
                    if (j.Index == newIndex)
                    {
                        newIndex = _index++;
                        if (_index == 0)
                            _index = 1;
                        // start counting at beginning of list again
                        i = -1;
                    }
                }
            }
            CommandJob job = new CommandJob(newIndex, command, callback, this.TimerExpire);

            // finish packet
            packet[0] = (UInt16)((UInt16)command | ((UInt16)newIndex << 8));

            SendLogMessage(new LogMessage(command, LogMessage.Status.StartJob, newIndex, "", packet.Length, 0));

            lock (_jobs)
            {
                _jobs.Add(job);
            }
            if (callback == null)
            {
                job.Callback = Status.TimedOut;
                job.SleepingThread = new System.Threading.ManualResetEvent(false);
            }
            else
                job.StartTimeout(_timeout);

            // send packet
            _transport.SendPacket(packet);

            if (callback == null)
            {
                job.SleepingThread.WaitOne(_timeout, false);
                //job.SleepingThread.WaitOne(this.timeout);
                lock (_jobs)
                {
                    _jobs.Remove(job);
                }
                job.SleepingThread.Close();
                job.Dispose();
                resp = job.Response;
                status = (Status)job.Callback;
            }
            resp = job.Response;
            return status;
        }

        private CommandJob GetAndStopJob(byte index)
        {
            CommandJob job = null;

            Predicate<CommandJob> d = delegate(CommandJob j) { return j.Index == index; };

            // lock jobs
            lock (_jobs)
            {
                int ind = _jobs.FindIndex(d);
                /*for (int i = 0, len = this.jobs.Count; i < len; i++)
                {
                    CommandJob j = jobs[i];
                    if (j.Index == index)
                    {
                        j.Dispose();
                        job = j;
                        this.jobs.RemoveAt(i);
                        break;
                    }
                }*/
                if (ind >= 0)
                {
                    job = _jobs[ind];
                    _jobs.RemoveAt(ind);
                    job.Dispose();
                }
            }
            return job;
        }

        private void TimerExpire(CommandJob job)
        {
            // lock and remove job
            lock (_jobs)
            {
                _jobs.Remove(job);
            }
            SendLogMessage(new LogMessage(job.Command, LogMessage.Status.JobTimeout, job.Index, "", 0, 0));
            job.Dispose();
            if (job.SleepingThread == null)
                ((CmdResponseHandler)job.Callback)(Status.TimedOut, job.Command, null);
            else
            {
                throw new Exception("Shouldn't be here!");
                /*job.Dispose();
                job.Callback = false;
                job.SleepingThread.Set();*/
            }
        }

        protected override void ProcessPacket(UInt16[] packet)
        {
            int len = packet.Length;
            if (len < 1)
                return;
            byte index = ByteUtils.HighByte(packet[0]);
            Commands receivedCommand = (Commands)ByteUtils.LowByte(packet[0]);
            if (receivedCommand == Commands.AsycnFastRead)
            {
                if (_asyncFastVarCallback != null)
                {
                    int num = (len - 2) / 2;
                    UInt16[] addresses = new UInt16[num];
                    UInt16[] vals = new UInt16[num];
                    for (int i = 0; i < num; i++)
                    {
                        addresses[i] = packet[i * 2 + 2];
                        vals[i] = packet[i * 2 + 3];
                    }
                    _asyncFastVarCallback(packet[1], addresses, vals);
                }
                return;
            }
            CommandJob job = GetAndStopJob(index);
            if (job == null)
            {
                SendLogMessage(new LogMessage(receivedCommand, LogMessage.Status.JobNotFound, index, "", 0, packet.Length));
                return;
            }
            Commands sentCommand = job.Command;
            Status status = Status.Error;
            object res = null;

            if ((byte)receivedCommand != ((byte)sentCommand | 0x80))
            {
                switch (receivedCommand)
                {
                    case Commands.NotInitialised:
                        status = Status.NotInitialised;
                        break;
                    case Commands.FailedResponse:
                        status = Status.UnknownResponse;
                        break;
                    default:
                        status = Status.UnexpectResponseReceived;
                        break;
                }
                SendLogMessage(new LogMessage(job.Command, LogMessage.Status.JobNotFound, job.Index, "", 0, packet.Length));
                //return;
                //throw new Exception("Got response for something not expected!");
            }
            else
            {
                SendLogMessage(new LogMessage(job.Command, LogMessage.Status.EndJob, job.Index, "", 0, packet.Length));
                status = Status.Successful;
                switch (sentCommand)
                {
                    case Commands.WriteParams:
                        break;
                    case Commands.ReadParams:
                    case Commands.ReadVars:
                        {
                            int num = (len - 1) / 2;
                            UInt16[] addresses = new UInt16[num];
                            UInt16[] vals = new UInt16[num];
                            for (int i = 0; i < num; i++)
                            {
                                addresses[i] = packet[i * 2 + 1];
                                vals[i] = packet[i * 2 + 2];
                            }
                            res = new ReadResponse(addresses, vals);
                        }
                        break;
                    case Commands.SetFastRead:
                        {
                            if (packet.Length == 2)
                                res = new SetupFastVarReadResponse(packet[1]);
                            else
                                status = Status.Error;
                        }
                        break;
                    case Commands.ReadParamStrings:
                    case Commands.ReadVarStrings:
                    case Commands.ReadCommandStrings:
                        {
                            List<UInt16> addresses = new List<ushort>();
                            List<string> names = new List<string>();
                            List<Int16> qTypes = new List<short>();
                            for (int i = 1; i < len; )
                            {
                                addresses.Add(packet[i++]);
                                qTypes.Add((Int16)packet[i++]);
                                UInt16 w = packet[i++];
                                byte strLen = ByteUtils.LowByte(w);
                                byte[] strBytes = new byte[strLen];
                                if (strLen > 0)
                                {
                                    strBytes[0] = ByteUtils.HighByte(w);
                                    for (int j = 1; j < strLen; j++)
                                    {
                                        w = packet[i++];
                                        strBytes[j++] = (byte)(w & 0xFF);
                                        if (j >= strLen)
                                            break;
                                        strBytes[j] = (byte)((w >> 8) & 0xFF);
                                    }
                                }
                                if (strBytes[strLen - 1] == '\0')
                                    strLen--;
                                string str = Encoding.ASCII.GetString(strBytes, 0, strLen);
                                names.Add(str);
                            }
                            res = new ReadStringsResponse(addresses.ToArray(), names.ToArray(), qTypes.ToArray());
                        }
                        break;
                    case Commands.ReadConfig:
                        if (packet.Length == 5)
                            res = new ReadConfigResponse(packet[1], packet[2], packet[3], packet[4]);
                        else if (packet.Length == 6) // forwarding capability
                            res = new ReadConfigResponse(packet[1], packet[2], packet[3], packet[4], (Int16)packet[5]);
                        else
                            status = Status.Error;
                        break;
                    case Commands.RunCommand:
                        {
                            UInt16[] respData = new UInt16[packet.Length - 2];
                            Array.Copy(packet, 2, respData, 0, respData.Length);
                            res = new RunCommandResponse(packet[1], respData);
                        }
                        break;
                    case Commands.SetupAsyncFastRead:
                        {
                            if (packet.Length == 2)
                                res = new SetupAsyncFastVarReadResponse(packet[1]);
                            else
                                status = Status.Error;
                        }
                        break;
                    case Commands.ForwardData:
                        {
                            // deal with forwarded command response by decoding again.
                        }
                        break;
                    default:
                        //throw new Exception("Not implemented yet!");
                        status = Status.UnknownResponse;
                        break;
                }
            }

            // Either callback or resume sleeping thread
            if (job.SleepingThread != null)
            {
                job.Callback = status;
                job.Response = res;
                job.SleepingThread.Set();
            }
            else
            {
                ((CmdResponseHandler)job.Callback)(status, sentCommand, res);
            }
        }

        public Status WriteParams(UInt16[] addresses, UInt16[] vals, CmdResponseHandler callback)
        {
            int len = addresses.Length;
            if (len != vals.Length)
                throw new Exception("Number of addresses and number of vals don't match!");

            UInt16[] packet = new UInt16[len * 2 + 1];
            for (int i = 0; i < len; i++)
            {
                packet[1 + i * 2] = addresses[i];
                packet[2 + i * 2] = vals[i];
            }
            object resp;
            return StartAndSaveJob(Commands.WriteParams, callback, packet, out resp);
        }

        public Status ReadParams(UInt16[] addresses, CmdResponseHandler callback, out ReadResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 1];
            Array.Copy(addresses, 0, packet, 1, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadParams, callback, packet, out resp);
            response = (ReadResponse)resp;
            return ret;
        }

        public class ReadResponse
        {
            public UInt16[] Addresses;
            public UInt16[] Vals;
            public ReadResponse(UInt16[] addresses, UInt16[] vals) { Addresses = addresses; Vals = vals; }
        }

        public Status ReadVars(UInt16[] addresses, CmdResponseHandler callback, out ReadResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 1];
            Array.Copy(addresses, 0, packet, 1, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadVars, callback, packet, out resp);
            response = resp as ReadResponse;
            return ret;
        }

        public class SetupFastVarReadResponse
        {
            public UInt16 VarGroupIndex;
            public SetupFastVarReadResponse(UInt16 varGroupIndex) { VarGroupIndex = varGroupIndex; }
        }

        public Status SetupFastVarRead(UInt16 varGroupIndex, UInt16[] addresses, CmdResponseHandler callback, out SetupFastVarReadResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 2];
            packet[1] = varGroupIndex;
            Array.Copy(addresses, 0, packet, 2, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.SetFastRead, callback, packet, out resp);
            response = resp as SetupFastVarReadResponse;
            return ret;
        }

        public class SetupAsyncFastVarReadResponse
        {
            public UInt16 VarGroupIndex;
            public SetupAsyncFastVarReadResponse(UInt16 varGroupIndex) { VarGroupIndex = varGroupIndex; }
        }

        public Status SetupAsyncFastVarRead(UInt16 varGroupIndex, UInt16 intervalMs, CmdResponseHandler callback, out SetupAsyncFastVarReadResponse response)
        {
            UInt16[] packet = new UInt16[] { 0, varGroupIndex, intervalMs };
            object resp;
            Status ret = StartAndSaveJob(Commands.SetupAsyncFastRead, callback, packet, out resp);
            response = resp as SetupAsyncFastVarReadResponse;
            return ret;
        }

        public class RunCommandResponse
        {
            public UInt16 Address;
            public UInt16[] ResponseData;
            public RunCommandResponse(UInt16 address, UInt16[] responseData) { Address = address; ResponseData = responseData; }
        }

        public Status RunCommand(UInt16 address, UInt16[] data, CmdResponseHandler callback, out RunCommandResponse response)
        {
            object resp;
            int len = data.Length;
            UInt16[] packet = new UInt16[len + 2];
            Array.Copy(data, 0, packet, 2, len);
            packet[1] = address;
            Status ret = StartAndSaveJob(Commands.RunCommand, callback, packet, out resp);
            response = resp as RunCommandResponse;
            return ret;
        }

        public class ReadConfigResponse
        {
            public UInt16 ParamsVer;
            public HardwareType Hardware;
            public UInt16 NumParams, NumVars, NumCommands;
            public Int16 NumForwardingDevs;
            internal ReadConfigResponse(UInt16 info, UInt16 nParams, UInt16 nVars, UInt16 nCommands)
            {
                ParamsVer = ByteUtils.LowByte(info); Hardware = (HardwareType)ByteUtils.HighByte(info);
                this.NumParams = nParams; this.NumVars = nVars; this.NumCommands = nCommands; this.NumForwardingDevs = -1;
            }
            internal ReadConfigResponse(UInt16 info, UInt16 nParams, UInt16 nVars, UInt16 nCommands, Int16 nForwardingDevs)
                : this(info, nParams, nVars, nCommands)
            {
                this.NumForwardingDevs = nForwardingDevs;
            }
        }

        public Status ReadConfig(CmdResponseHandler callback, out ReadConfigResponse response)
        {
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadConfig, callback, new UInt16[1], out resp);
            response = resp as ReadConfigResponse;
            return ret;
        }

        public class ReadStringsResponse
        {
            public UInt16[] addresses;
            public string[] names;
            public Int16[] qTypes;
            internal ReadStringsResponse(UInt16[] addresses, string[] names, Int16[] qTypes)
            { this.addresses = addresses; this.names = names; this.qTypes = qTypes; }
        }

        public Status ReadParamStrings(UInt16[] addresses, CmdResponseHandler callback, out ReadStringsResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 1];
            Array.Copy(addresses, 0, packet, 1, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadParamStrings, callback, packet, out resp);
            response = resp as ReadStringsResponse;
            return ret;
        }

        public Status ReadVarStrings(UInt16[] addresses, CmdResponseHandler callback, out ReadStringsResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 1];
            Array.Copy(addresses, 0, packet, 1, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadVarStrings, callback, packet, out resp);
            response = resp as ReadStringsResponse;
            return ret;
        }

        public Status ReadCommandStrings(UInt16[] addresses, CmdResponseHandler callback, out ReadStringsResponse response)
        {
            int len = addresses.Length;
            UInt16[] packet = new UInt16[len + 1];
            Array.Copy(addresses, 0, packet, 1, len);
            object resp;
            Status ret = StartAndSaveJob(Commands.ReadCommandStrings, callback, packet, out resp);
            response = resp as ReadStringsResponse;
            return ret;
        }
    }


}
