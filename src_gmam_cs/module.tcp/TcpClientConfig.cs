namespace ModuleTcp
{
    public sealed class TcpClientConfig
    {
        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 9000;
        public bool AutoReconnect { get; set; } = true;
        public int ReconnectIntervalMs { get; set; } = 3000;
        public int ConnectTimeoutMs { get; set; } = 3000;

        public bool SendQueueEnabled { get; set; } = true;
        public int SendQueueMaxSize { get; set; } = 100;
        public TcpQueueOverflowPolicy SendQueueOverflowPolicy { get; set; } =
            TcpQueueOverflowPolicy.Reject;

        public TcpFrameMode FrameMode { get; set; } = TcpFrameMode.Raw;
        public TcpWorkerThreadMode WorkerThreadMode { get; set; } =
            TcpWorkerThreadMode.Dedicated;

        public int SendIntervalMs { get; set; }
        public int HighWaterMark { get; set; } = 100;
        public int LowWaterMark { get; set; } = 50;

        public bool HeartbeatEnabled { get; set; }
        public int HeartbeatIntervalMs { get; set; } = 5000;
        public byte[] HeartbeatFrame { get; set; }
        public bool HeartbeatExpectReply { get; set; }
        public bool HeartbeatOccupyAckWindow { get; set; }
        public int HeartbeatMissLimit { get; set; }

        public bool AckEnabled { get; set; }
        public int AckTimeoutMs { get; set; } = 2000;
        public int AckMaxRetry { get; set; } = 5;
        public int AckWindow { get; set; } = 1;

        public int LengthPrefixOffset { get; set; }
        public int LengthPrefixSize { get; set; } = 6;
        public TcpLengthPrefixEncoding LengthPrefixEncoding { get; set; } =
            TcpLengthPrefixEncoding.DecimalAscii;
        public bool LengthIncludesHeader { get; set; } = true;
        public byte FrameTerminator { get; set; } = 0x0A;
        public bool HasFrameTerminator { get; set; } = true;
        public int MaxFrameSize { get; set; } = 8192;

        public static TcpClientConfig Defaults()
        {
            return new TcpClientConfig();
        }

        public TcpClientConfig Clone()
        {
            return new TcpClientConfig
            {
                Host = Host,
                Port = Port,
                AutoReconnect = AutoReconnect,
                ReconnectIntervalMs = ReconnectIntervalMs,
                ConnectTimeoutMs = ConnectTimeoutMs,
                SendQueueEnabled = SendQueueEnabled,
                SendQueueMaxSize = SendQueueMaxSize,
                SendQueueOverflowPolicy = SendQueueOverflowPolicy,
                FrameMode = FrameMode,
                WorkerThreadMode = WorkerThreadMode,
                SendIntervalMs = SendIntervalMs,
                HighWaterMark = HighWaterMark,
                LowWaterMark = LowWaterMark,
                HeartbeatEnabled = HeartbeatEnabled,
                HeartbeatIntervalMs = HeartbeatIntervalMs,
                HeartbeatFrame = HeartbeatFrame == null ? null : (byte[])HeartbeatFrame.Clone(),
                HeartbeatExpectReply = HeartbeatExpectReply,
                HeartbeatOccupyAckWindow = HeartbeatOccupyAckWindow,
                HeartbeatMissLimit = HeartbeatMissLimit,
                AckEnabled = AckEnabled,
                AckTimeoutMs = AckTimeoutMs,
                AckMaxRetry = AckMaxRetry,
                AckWindow = AckWindow,
                LengthPrefixOffset = LengthPrefixOffset,
                LengthPrefixSize = LengthPrefixSize,
                LengthPrefixEncoding = LengthPrefixEncoding,
                LengthIncludesHeader = LengthIncludesHeader,
                FrameTerminator = FrameTerminator,
                HasFrameTerminator = HasFrameTerminator,
                MaxFrameSize = MaxFrameSize
            };
        }
    }
}
