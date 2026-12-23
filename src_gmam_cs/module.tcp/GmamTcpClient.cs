using System;

namespace ModuleTcp
{
    /// <summary>
    /// TCP 客户端门面（对齐 Qt TcpClient）。组报不在本模块；传入已组好的 byte[]。
    /// 事件在工作线程触发（E1），调用方自行封送。
    /// </summary>
    public sealed class GmamTcpClient : IDisposable
    {
        private readonly object _lock = new object();
        private TcpClientConfig _config = TcpClientConfig.Defaults();
        private TcpClientWorker _worker;
        private bool _started;
        private bool _disposed;

        private TcpFrameMatcher _ackPositive;
        private TcpFrameMatcher _ackNegative;
        private TcpFrameMatcher _heartbeatIgnore;
        private TcpHeartbeatFrameProvider _heartbeatProvider;
        private TcpCustomFrameSplitter _customSplitter;

        public event Action Connected;
        public event Action Disconnected;
        public event Action<string> ErrorOccurred;
        public event Action<byte[]> BytesReceived;
        public event Action<byte[]> FrameReceived;
        public event Action QueueRejected;
        public event Action QueueHighWater;
        public event Action QueueLowWater;
        public event Action SendAccepted;
        public event Action<string> SendRejected;

        public void SetConfig(TcpClientConfig config)
        {
            lock (_lock)
            {
                _config = (config ?? TcpClientConfig.Defaults()).Clone();
                if (_started && _worker != null)
                {
                    var c = _config.Clone();
                    _worker.Post(() => _worker.ApplyConfig(c));
                }
            }
        }

        public TcpClientConfig Config
        {
            get { lock (_lock) return _config.Clone(); }
        }

        public void ConnectToHost()
        {
            EnsureWorkerStarted();
            PushMatchers();
            PushProvider();
            PushSplitter();
            var c = Config;
            _worker.Post(() =>
            {
                _worker.ApplyConfig(c);
                _worker.RequestConnect();
            });
        }

        public void DisconnectFromHost()
        {
            if (!_started || _worker == null)
                return;
            _worker.Post(() => _worker.RequestDisconnect(true));
        }

        public bool IsConnected
        {
            get { return _worker != null && _worker.IsConnected; }
        }

        public bool Enqueue(byte[] frame)
        {
            if (frame == null || frame.Length == 0)
                return false;

            EnsureWorkerStarted();

            TcpClientConfig cfg;
            lock (_lock) cfg = _config;

            if (!cfg.SendQueueEnabled && !IsConnected)
                return false;

            bool ok;
            if (cfg.SendQueueOverflowPolicy == TcpQueueOverflowPolicy.DropOldest)
                ok = _worker.SendQueue.TryEnqueueDropOldest(frame);
            else
                ok = _worker.SendQueue.TryEnqueue(frame);

            if (!ok)
            {
                var rj = QueueRejected;
                if (rj != null) rj();
                _worker.Post(() => _worker.PumpSend());
                return false;
            }

            int sz = _worker.SendQueue.Size;
            _worker.Post(() =>
            {
                _worker.NotifyQueueSize(sz);
                _worker.PumpSend();
            });
            return true;
        }

        public void SetHeartbeatFrame(byte[] frame)
        {
            lock (_lock)
            {
                _config.HeartbeatFrame = frame == null ? null : (byte[])frame.Clone();
                if (_started && _worker != null)
                {
                    var c = _config.Clone();
                    _worker.Post(() => _worker.ApplyConfig(c));
                }
            }
        }

        public void SetHeartbeatFrameProvider(TcpHeartbeatFrameProvider provider)
        {
            _heartbeatProvider = provider;
            if (_started)
                PushProvider();
        }

        public void SetAckMatchers(TcpFrameMatcher positive, TcpFrameMatcher negative,
            TcpFrameMatcher heartbeatIgnore = null)
        {
            _ackPositive = positive;
            _ackNegative = negative;
            _heartbeatIgnore = heartbeatIgnore;
            if (_started)
                PushMatchers();
        }

        public void SetCustomFrameSplitter(TcpCustomFrameSplitter splitter)
        {
            _customSplitter = splitter;
            if (_started)
                PushSplitter();
        }

        public void ClearReceiveBuffer()
        {
            if (_worker == null)
                return;
            _worker.Post(() => _worker.ClearReceiveBuffer());
        }

        public int ReceiveBufferSize
        {
            get { return _worker == null ? 0 : _worker.ReceiveBufferSize; }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            if (_worker != null)
            {
                _worker.Post(() => _worker.Shutdown());
                _worker.Dispose();
                _worker = null;
            }
        }

        private void EnsureWorkerStarted()
        {
            lock (_lock)
            {
                if (_started)
                    return;
                _worker = new TcpClientWorker();
                _worker.Connected += () => { var h = Connected; if (h != null) h(); };
                _worker.Disconnected += () => { var h = Disconnected; if (h != null) h(); };
                _worker.ErrorOccurred += m => { var h = ErrorOccurred; if (h != null) h(m); };
                _worker.BytesReceived += b => { var h = BytesReceived; if (h != null) h(b); };
                _worker.FrameReceived += b => { var h = FrameReceived; if (h != null) h(b); };
                _worker.QueueHighWater += () => { var h = QueueHighWater; if (h != null) h(); };
                _worker.QueueLowWater += () => { var h = QueueLowWater; if (h != null) h(); };
                _worker.SendAccepted += () => { var h = SendAccepted; if (h != null) h(); };
                _worker.SendRejected += m => { var h = SendRejected; if (h != null) h(m); };
                _worker.Start();
                _started = true;
                var c = _config.Clone();
                _worker.Post(() => _worker.ApplyConfig(c));
            }
        }

        private void PushMatchers()
        {
            if (_worker == null)
                return;
            var a = _ackPositive;
            var b = _ackNegative;
            var c = _heartbeatIgnore;
            _worker.Post(() => _worker.SetAckMatchers(a, b, c));
        }

        private void PushProvider()
        {
            if (_worker == null)
                return;
            var p = _heartbeatProvider;
            _worker.Post(() => _worker.SetHeartbeatProvider(p));
        }

        private void PushSplitter()
        {
            if (_worker == null)
                return;
            var s = _customSplitter;
            _worker.Post(() => _worker.SetCustomSplitter(s));
        }
    }
}
