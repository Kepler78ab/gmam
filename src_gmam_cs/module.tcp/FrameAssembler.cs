using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ModuleTcp
{
    public sealed class FrameAssembler
    {
        private TcpClientConfig _config = TcpClientConfig.Defaults();
        private TcpCustomFrameSplitter _custom;
        private readonly List<byte> _buffer = new List<byte>();
        private string _lastError = "";

        public void SetConfig(TcpClientConfig config)
        {
            _config = config ?? TcpClientConfig.Defaults();
        }

        public void SetCustomSplitter(TcpCustomFrameSplitter splitter)
        {
            _custom = splitter;
        }

        public void Clear()
        {
            _buffer.Clear();
            _lastError = "";
        }

        public int BufferSize
        {
            get { return _buffer.Count; }
        }

        public string TakeLastError()
        {
            var e = _lastError;
            _lastError = "";
            return e;
        }

        public IList<byte[]> Feed(byte[] chunk)
        {
            if (_config.FrameMode == TcpFrameMode.Raw)
                return FeedRaw(chunk);

            if (chunk != null && chunk.Length > 0)
                _buffer.AddRange(chunk);

            if (_config.FrameMode == TcpFrameMode.Custom)
            {
                if (_custom == null)
                    return new List<byte[]>();
                return _custom(_buffer) ?? new List<byte[]>();
            }

            return FeedLengthPrefix();
        }

        private static IList<byte[]> FeedRaw(byte[] chunk)
        {
            var outList = new List<byte[]>();
            if (chunk != null && chunk.Length > 0)
                outList.Add(chunk);
            return outList;
        }

        private int ParseLengthField(out bool ok)
        {
            ok = false;
            int off = _config.LengthPrefixOffset;
            int sz = _config.LengthPrefixSize;
            if (off < 0 || sz <= 0 || _buffer.Count < off + sz)
                return -1;

            if (_config.LengthPrefixEncoding == TcpLengthPrefixEncoding.DecimalAscii)
            {
                var field = Encoding.ASCII.GetString(_buffer.GetRange(off, sz).ToArray()).Trim();
                if (field.Length == 0)
                    return -1;
                int v;
                if (!int.TryParse(field, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) || v <= 0)
                    return -1;
                ok = true;
                return v;
            }

            if (_config.LengthPrefixEncoding == TcpLengthPrefixEncoding.BinaryBE)
            {
                uint v = 0;
                for (int i = 0; i < sz; i++)
                    v = (v << 8) | _buffer[off + i];
                ok = true;
                return (int)v;
            }

            {
                uint v = 0;
                for (int i = sz - 1; i >= 0; i--)
                    v = (v << 8) | _buffer[off + i];
                ok = true;
                return (int)v;
            }
        }

        private IList<byte[]> FeedLengthPrefix()
        {
            var outList = new List<byte[]>();
            int maxSz = _config.MaxFrameSize > 0 ? _config.MaxFrameSize : 8192;
            int hdrNeed = _config.LengthPrefixOffset + _config.LengthPrefixSize;

            while (true)
            {
                if (_buffer.Count < hdrNeed)
                    break;

                bool ok;
                int lenField = ParseLengthField(out ok);
                if (!ok || lenField <= 0)
                {
                    _buffer.RemoveAt(0);
                    continue;
                }

                int totalLen = lenField;
                if (!_config.LengthIncludesHeader)
                {
                    totalLen = hdrNeed + lenField;
                    if (_config.HasFrameTerminator)
                        totalLen++;
                }

                if (totalLen > maxSz)
                {
                    _lastError = string.Format("帧长度超过 maxFrameSize（{0} > {1}）", totalLen, maxSz);
                    _buffer.Clear();
                    break;
                }
                if (_buffer.Count < totalLen)
                    break;

                var frame = _buffer.GetRange(0, totalLen).ToArray();
                if (_config.HasFrameTerminator)
                {
                    if (frame.Length == 0 || frame[frame.Length - 1] != _config.FrameTerminator)
                    {
                        _lastError = "帧结束符不匹配";
                        _buffer.RemoveAt(0);
                        continue;
                    }
                }
                _buffer.RemoveRange(0, totalLen);
                outList.Add(frame);
            }
            return outList;
        }
    }
}
