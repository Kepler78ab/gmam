using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;

namespace ModuleTcp
{
    /// <summary>
    /// 工作线程：socket、队列泵、重连、心跳、wait-ack、拆帧。事件在本线程触发（E1）。
    /// </summary>
    internal sealed class TcpClientWorker : IDisposable
    {
        private readonly ConcurrentQueue<Action> _cmds = new ConcurrentQueue<Action>();
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private readonly SendQueue _sendQueue = new SendQueue(100);
        private readonly FrameAssembler _assembler = new FrameAssembler();
        private Thread _thread;
        private volatile bool _running;
        private volatile bool _connected;
        private TcpClientConfig _config = TcpClientConfig.Defaults();
        private Socket _socket;

        private bool _userDisconnect;
        private bool _wantConnected;
        private bool _connecting;
        private int _nextReconnectTick;
        private int _nextHeartbeatTick;
        private int _ackDeadlineTick;
        private int _sendGapUntilTick;
        private int _lastSendTick;
        private bool _lastSendValid;

        private TcpFrameMatcher _ackPositive;
        private TcpFrameMatcher _ackNegative;
        private TcpFrameMatcher _heartbeatIgnore;
        private TcpHeartbeatFrameProvider _heartbeatProvider;

        private bool _inFlight;
        private byte[] _inFlightFrame;
        private int _inFlightSendCount;
        private bool _highWaterEmitted;

        public SendQueue SendQueue { get { return _sendQueue; } }
        public bool IsConnected { get { return _connected; } }
        public int ReceiveBufferSize { get { return _assembler.BufferSize; } }

        public event Action Connected;
        public event Action Disconnected;
        public event Action<string> ErrorOccurred;
        public event Action<byte[]> BytesReceived;
        public event Action<byte[]> FrameReceived;
        public event Action QueueHighWater;
        public event Action QueueLowWater;
        public event Action SendAccepted;
        public event Action<string> SendRejected;

        public void Start()
        {
            if (_running)
                return;
            _running = true;
            _thread = new Thread(ThreadMain) { IsBackground = true, Name = "module.tcp.worker" };
            _thread.Start();
        }

        public void Post(Action action)
        {
            if (action == null)
                return;
            _cmds.Enqueue(action);
            _wake.Set();
        }

        public void SetAckMatchers(TcpFrameMatcher positive, TcpFrameMatcher negative,
            TcpFrameMatcher heartbeatIgnore)
        {
            _ackPositive = positive;
            _ackNegative = negative;
            _heartbeatIgnore = heartbeatIgnore;
        }

        public void SetHeartbeatProvider(TcpHeartbeatFrameProvider provider)
        {
            _heartbeatProvider = provider;
        }

        public void SetCustomSplitter(TcpCustomFrameSplitter splitter)
        {
            _assembler.SetCustomSplitter(splitter);
        }

        public void ApplyConfig(TcpClientConfig config)
        {
            if (config == null)
                config = TcpClientConfig.Defaults();
            config = config.Clone();

            if (config.AckEnabled && (_ackPositive == null || _ackNegative == null))
            {
                RaiseError("ackEnabled=true 但未设置 A/N matcher，已关闭 ack");
                config.AckEnabled = false;
            }

            if (config.FrameMode == TcpFrameMode.PesAscii)
            {
                config.FrameMode = TcpFrameMode.LengthPrefix;
                config.LengthPrefixOffset = 0;
                config.LengthPrefixSize = 6;
                config.LengthPrefixEncoding = TcpLengthPrefixEncoding.DecimalAscii;
                config.HasFrameTerminator = true;
                config.FrameTerminator = 0x0A;
            }

            _config = config;
            _sendQueue.SetMaxSize(config.SendQueueMaxSize);
            _assembler.SetConfig(config);
            if (!config.AckEnabled)
                ClearInFlight();
            UpdateHeartbeatSchedule();
        }

        public void RequestConnect()
        {
            _userDisconnect = false;
            _wantConnected = true;
            _nextReconnectTick = 0;
            BeginConnect();
        }

        public void RequestDisconnect(bool userRequested)
        {
            _userDisconnect = userRequested;
            if (userRequested)
                _wantConnected = false;
            _connecting = false;
            ClearInFlight();
            CloseSocket(false);
        }

        public void ClearReceiveBuffer()
        {
            _assembler.Clear();
        }

        public void PumpSend()
        {
            if (!_connected || _socket == null)
                return;

            int now = Environment.TickCount;
            if (_config.SendIntervalMs > 0 && _lastSendValid)
            {
                int elapsed = unchecked(now - _lastSendTick);
                if (elapsed < _config.SendIntervalMs)
                {
                    _sendGapUntilTick = unchecked(_lastSendTick + _config.SendIntervalMs);
                    return;
                }
            }

            if (_config.AckEnabled)
                PumpWithAck();
            else
                PumpPassThrough();
        }

        public void NotifyQueueSize(int size)
        {
            int high = _config.HighWaterMark;
            int low = _config.LowWaterMark;
            if (high > 0 && size >= high)
            {
                if (!_highWaterEmitted)
                {
                    _highWaterEmitted = true;
                    var h = QueueHighWater;
                    if (h != null) h();
                }
            }
            else if (_highWaterEmitted && low >= 0 && size <= low)
            {
                _highWaterEmitted = false;
                var l = QueueLowWater;
                if (l != null) l();
            }
        }

        public void Shutdown()
        {
            _wantConnected = false;
            _userDisconnect = true;
            ClearInFlight();
            CloseSocket(false);
            _sendQueue.Clear();
            _assembler.Clear();
            _running = false;
            _wake.Set();
        }

        public void Dispose()
        {
            Shutdown();
            if (_thread != null && _thread.IsAlive)
                _thread.Join(3000);
            _wake.Dispose();
        }

        private void ThreadMain()
        {
            var readBuf = new byte[8192];
            while (_running)
            {
                Action cmd;
                while (_cmds.TryDequeue(out cmd))
                {
                    try { cmd(); }
                    catch (Exception ex) { RaiseError(ex.Message); }
                }

                int now = Environment.TickCount;
                TickTimers(now);

                if (_connected && _socket != null)
                {
                    try
                    {
                        while (_socket.Poll(0, SelectMode.SelectRead))
                        {
                            int n = _socket.Receive(readBuf);
                            if (n <= 0)
                            {
                                OnSocketDisconnected();
                                break;
                            }
                            var chunk = new byte[n];
                            Buffer.BlockCopy(readBuf, 0, chunk, 0, n);
                            OnBytes(chunk);
                        }
                    }
                    catch (SocketException ex)
                    {
                        RaiseError(ex.Message);
                        OnSocketDisconnected();
                    }
                    catch (ObjectDisposedException)
                    {
                        OnSocketDisconnected();
                    }
                }

                _wake.WaitOne(20);
            }
            CloseSocket(false);
        }

        private void TickTimers(int now)
        {
            if (_wantConnected && !_connected && !_connecting && !_userDisconnect
                && _config.AutoReconnect && _nextReconnectTick != 0
                && unchecked(now - _nextReconnectTick) >= 0)
            {
                BeginConnect();
            }

            if (_config.HeartbeatEnabled && _connected
                && unchecked(now - _nextHeartbeatTick) >= 0)
            {
                OnHeartbeat();
                ScheduleNextHeartbeat(now);
            }

            if (_inFlight && _ackDeadlineTick != 0 && unchecked(now - _ackDeadlineTick) >= 0)
                OnAckTimeout();

            if (_sendGapUntilTick != 0 && unchecked(now - _sendGapUntilTick) >= 0)
            {
                _sendGapUntilTick = 0;
                PumpSend();
            }
        }

        private void BeginConnect()
        {
            CloseSocket(false);
            _connecting = true;
            _assembler.Clear();
            int timeout = Math.Max(100, _config.ConnectTimeoutMs);
            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IAsyncResult ar = _socket.BeginConnect(_config.Host, _config.Port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeout))
                {
                    try { _socket.Close(); } catch { /* ignore */ }
                    _socket = null;
                    _connecting = false;
                    RaiseError("连接超时");
                    MaybeScheduleReconnect(Environment.TickCount);
                    return;
                }
                _socket.EndConnect(ar);
                _socket.Blocking = false;
                _connecting = false;
                _connected = true;
                _nextReconnectTick = 0;
                _assembler.Clear();
                var c = Connected;
                if (c != null) c();
                UpdateHeartbeatSchedule();
                PumpSend();
            }
            catch (Exception ex)
            {
                _connecting = false;
                _connected = false;
                CloseSocket(false);
                RaiseError(ex.Message);
                MaybeScheduleReconnect(Environment.TickCount);
            }
        }

        private void OnBytes(byte[] data)
        {
            var br = BytesReceived;
            if (br != null) br(data);

            IList<byte[]> frames = _assembler.Feed(data);
            string ferr = _assembler.TakeLastError();
            if (!string.IsNullOrEmpty(ferr))
                RaiseError(ferr);

            for (int i = 0; i < frames.Count; i++)
            {
                byte[] f = frames[i];
                var fr = FrameReceived;
                if (fr != null) fr(f);
                DispatchFrame(f);
            }
        }

        private void DispatchFrame(byte[] frame)
        {
            if (_heartbeatIgnore != null && _heartbeatIgnore(frame))
                return;
            if (!_config.AckEnabled || !_inFlight)
                return;
            if (_ackPositive != null && _ackPositive(frame))
            {
                OnAckPositive();
                return;
            }
            if (_ackNegative != null && _ackNegative(frame))
                OnAckNegative("负应答");
        }

        private void PumpPassThrough()
        {
            byte[] frame;
            while (_sendQueue.TryDequeue(out frame))
            {
                WriteOne(frame);
                if (_config.SendIntervalMs > 0)
                {
                    _lastSendTick = Environment.TickCount;
                    _lastSendValid = true;
                    _sendGapUntilTick = unchecked(_lastSendTick + _config.SendIntervalMs);
                    break;
                }
            }
            NotifyQueueSize(_sendQueue.Size);
        }

        private void PumpWithAck()
        {
            if (_inFlight)
                return;
            byte[] frame;
            if (!_sendQueue.TryPeek(out frame))
                return;

            _inFlight = true;
            _inFlightFrame = frame;
            _inFlightSendCount = 1;
            WriteOne(_inFlightFrame);
            _lastSendTick = Environment.TickCount;
            _lastSendValid = true;
            _ackDeadlineTick = unchecked(Environment.TickCount + Math.Max(100, _config.AckTimeoutMs));
        }

        private void OnAckPositive()
        {
            byte[] dummy;
            _sendQueue.TryDequeue(out dummy);
            ClearInFlight();
            var a = SendAccepted;
            if (a != null) a();
            NotifyQueueSize(_sendQueue.Size);
            PumpSend();
        }

        private void OnAckNegative(string reason)
        {
            byte[] dummy;
            _sendQueue.TryDequeue(out dummy);
            ClearInFlight();
            var r = SendRejected;
            if (r != null) r(reason);
            NotifyQueueSize(_sendQueue.Size);
            PumpSend();
        }

        private void OnAckTimeout()
        {
            if (!_inFlight)
                return;
            int maxSend = Math.Max(1, _config.AckMaxRetry);
            if (_inFlightSendCount < maxSend)
            {
                _inFlightSendCount++;
                WriteOne(_inFlightFrame);
                _ackDeadlineTick = unchecked(Environment.TickCount + Math.Max(100, _config.AckTimeoutMs));
                return;
            }
            byte[] dummy;
            _sendQueue.TryDequeue(out dummy);
            ClearInFlight();
            var r = SendRejected;
            if (r != null) r("应答超时，已达最大发送次数");
            NotifyQueueSize(_sendQueue.Size);
            PumpSend();
        }

        private void OnHeartbeat()
        {
            if (!_connected || !_config.HeartbeatEnabled)
                return;
            byte[] frame = _config.HeartbeatFrame;
            if (_heartbeatProvider != null)
                frame = _heartbeatProvider();
            if (frame == null || frame.Length == 0)
                return;
            WriteOne(frame);
        }

        private void UpdateHeartbeatSchedule()
        {
            if (_config.HeartbeatEnabled && _connected)
                ScheduleNextHeartbeat(Environment.TickCount);
            else
                _nextHeartbeatTick = int.MaxValue / 2;
        }

        private void ScheduleNextHeartbeat(int now)
        {
            _nextHeartbeatTick = unchecked(now + Math.Max(100, _config.HeartbeatIntervalMs));
        }

        private void ClearInFlight()
        {
            _inFlight = false;
            _inFlightFrame = null;
            _inFlightSendCount = 0;
            _ackDeadlineTick = 0;
        }

        private void WriteOne(byte[] frame)
        {
            if (_socket == null || frame == null || frame.Length == 0 || !_connected)
                return;
            try
            {
                _socket.Send(frame);
            }
            catch (Exception ex)
            {
                RaiseError(ex.Message);
                OnSocketDisconnected();
            }
        }

        private void OnSocketDisconnected()
        {
            bool was = _connected;
            _connected = false;
            _connecting = false;
            ClearInFlight();
            CloseSocket(false);
            if (was)
            {
                var d = Disconnected;
                if (d != null) d();
            }
            MaybeScheduleReconnect(Environment.TickCount);
        }

        private void MaybeScheduleReconnect(int now)
        {
            if (_wantConnected && _config.AutoReconnect && !_userDisconnect)
                _nextReconnectTick = unchecked(now + Math.Max(100, _config.ReconnectIntervalMs));
            else
                _nextReconnectTick = 0;
        }

        private void CloseSocket(bool raiseDisconnect)
        {
            if (_socket != null)
            {
                try { _socket.Shutdown(SocketShutdown.Both); } catch { /* ignore */ }
                try { _socket.Close(); } catch { /* ignore */ }
                _socket = null;
            }
            if (raiseDisconnect && _connected)
            {
                _connected = false;
                var d = Disconnected;
                if (d != null) d();
            }
        }

        private void RaiseError(string message)
        {
            var e = ErrorOccurred;
            if (e != null) e(message ?? "");
        }
    }
}
