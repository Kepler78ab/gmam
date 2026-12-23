using System.Collections.Generic;

namespace Gmam
{
    public sealed class DataContentBuilder
    {
        private readonly IList<FieldDetail> _schema;
        private readonly int _totalLength;
        private readonly int _maxLength;

        public DataContentBuilder(IList<FieldDetail> schema, int maxLength = 8162)
        {
            _schema = schema ?? new List<FieldDetail>();
            _maxLength = maxLength;
            int total = 0;
            for (int i = 0; i < _schema.Count; i++)
            {
                if (_schema[i] != null && _schema[i].Length > 0)
                    total += _schema[i].Length;
            }
            _totalLength = total;
        }

        public int TotalLength { get { return _totalLength; } }
        public int MaxLength { get { return _maxLength; } }

        public byte[] Build(IDictionary<string, string> values, ICollection<string> errors)
        {
            if (errors != null)
                errors.Clear();
            else
                errors = new List<string>();

            if (_totalLength <= 0)
            {
                errors.Add("数据内容总长度为 0");
                return new byte[0];
            }
            if (_totalLength > _maxLength)
            {
                errors.Add(string.Format("数据内容超长：{0} > {1}", _totalLength, _maxLength));
                return new byte[0];
            }

            var buffer = new List<byte>(_totalLength);
            var map = values ?? new Dictionary<string, string>();

            for (int i = 0; i < _schema.Count; i++)
            {
                FieldDetail f = _schema[i];
                if (f == null || f.Length <= 0)
                {
                    errors.Add(GmamError.FormatFieldError(i, f != null ? f.Type : FieldType.Reserved,
                        f != null ? f.Name : "", "长度非法"));
                    continue;
                }

                if (f.Type == FieldType.Reserved)
                {
                    AppendRepeat(buffer, (byte)' ', f.Length);
                    continue;
                }

                string value;
                bool keyPresent = map.TryGetValue(f.Name, out value);
                if (!keyPresent)
                    value = "";

                if (FieldStyle.ShouldUseMissingFill(f.MissingPolicy, keyPresent, value))
                {
                    AppendBytes(buffer, GmamError.MissingPlaceholder(f));
                    continue;
                }

                byte[] fieldBytes;
                string reason;
                if (!FieldCodec.TryEncodeField(value, f, out fieldBytes, out reason))
                {
                    errors.Add(GmamError.FormatFieldError(i, f.Type, f.Name, reason));
                    AppendBytes(buffer, GmamError.FailurePlaceholder(f));
                    continue;
                }
                AppendBytes(buffer, fieldBytes);
            }

            if (errors.Count > 0)
                return new byte[0];
            return buffer.ToArray();
        }

        private static void AppendRepeat(List<byte> buffer, byte b, int length)
        {
            for (int i = 0; i < length; i++)
                buffer.Add(b);
        }

        private static void AppendBytes(List<byte> buffer, byte[] data)
        {
            if (data == null)
                return;
            for (int i = 0; i < data.Length; i++)
                buffer.Add(data[i]);
        }
    }
}
