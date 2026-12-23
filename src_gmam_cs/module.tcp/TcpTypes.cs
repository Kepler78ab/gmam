namespace ModuleTcp
{
    public enum TcpFrameMode
    {
        Raw = 0,
        LengthPrefix = 1,
        Custom = 2,
        PesAscii = 3
    }

    public enum TcpQueueOverflowPolicy
    {
        Reject = 0,
        DropOldest = 1
    }

    public enum TcpWorkerThreadMode
    {
        Dedicated = 0,
        Caller = 1
    }

    public enum TcpLengthPrefixEncoding
    {
        DecimalAscii = 0,
        BinaryBE = 1,
        BinaryLE = 2
    }

    /// <summary>完整帧判定（正/负应答、心跳忽略等）。</summary>
    public delegate bool TcpFrameMatcher(byte[] frame);

    /// <summary>
    /// 自定义拆帧：buffer 已含新数据；须删除已消费字节，半包留下。
    /// 返回本轮完整帧（可空、可多帧）。
    /// </summary>
    public delegate System.Collections.Generic.IList<byte[]> TcpCustomFrameSplitter(
        System.Collections.Generic.List<byte> buffer);

    /// <summary>动态心跳帧；空则本拍不发。</summary>
    public delegate byte[] TcpHeartbeatFrameProvider();
}
