using System.Text;

namespace Gmam
{
    public static class GmamError
    {
        public static string FieldTypeName(FieldType t)
        {
            switch (t)
            {
                case FieldType.Numeric: return "Numeric";
                case FieldType.Chars: return "Chars";
                case FieldType.Reserved: return "Reserved";
                default: return "Unknown";
            }
        }

        public static string FormatFieldError(int index, string typeName, string name, string reason)
        {
            return string.Format("字段 {0}（第 {1} 个，{2}）：{3}", name, index, typeName, reason);
        }

        public static string FormatFieldError(int index, FieldType type, string name, string reason)
        {
            return FormatFieldError(index, FieldTypeName(type), name, reason);
        }

        public static byte[] FailurePlaceholder(FieldDetail f)
        {
            if (f == null || f.Length <= 0)
                return new byte[0];
            var style = FieldStyle.Resolve(f);
            var buf = new byte[f.Length];
            for (int i = 0; i < buf.Length; i++)
                buf[i] = style.MissingFill;
            return buf;
        }

        public static byte[] MissingPlaceholder(FieldDetail f)
        {
            return FailurePlaceholder(f);
        }

        public static string ToHex(byte[] data)
        {
            if (data == null || data.Length == 0)
                return "";
            var sb = new StringBuilder(data.Length * 2);
            for (int i = 0; i < data.Length; i++)
                sb.Append(data[i].ToString("x2"));
            return sb.ToString();
        }
    }
}
