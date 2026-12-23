using System.Text;

namespace Gmam
{
    public static class FieldCodec
    {
        private static readonly Encoding Latin1 = Encoding.GetEncoding("ISO-8859-1");

        public static bool TryParseNumericString(
            string input,
            int scale,
            Rounding rounding,
            out string digitsStr,
            out string reason)
        {
            digitsStr = "";
            reason = "";

            if (scale < 0)
            {
                reason = "scale 非法";
                return false;
            }

            var s = (input ?? "").Trim();
            if (s.Length == 0)
            {
                reason = "数值为空";
                return false;
            }
            if (s[0] == '-')
            {
                reason = "不支持负数";
                return false;
            }
            if (s[0] == '+')
                s = s.Substring(1);

            int dotPos = s.IndexOf('.');
            string intPart = dotPos < 0 ? s : s.Substring(0, dotPos);
            string fracPart = dotPos < 0 ? "" : s.Substring(dotPos + 1);
            if (intPart.Length == 0)
                intPart = "0";

            for (int i = 0; i < intPart.Length; i++)
            {
                if (intPart[i] < '0' || intPart[i] > '9')
                {
                    reason = "含非法字符";
                    return false;
                }
            }
            for (int i = 0; i < fracPart.Length; i++)
            {
                if (fracPart[i] < '0' || fracPart[i] > '9')
                {
                    reason = "含非法字符";
                    return false;
                }
            }

            string scaledFrac;
            if (fracPart.Length >= scale)
            {
                scaledFrac = fracPart.Substring(0, scale);
                if (rounding == Rounding.Round
                    && scale < fracPart.Length
                    && fracPart[scale] >= '5')
                {
                    var whole = new StringBuilder(intPart + scaledFrac);
                    int i = whole.Length - 1;
                    while (i >= 0)
                    {
                        if (whole[i] < '9')
                        {
                            whole[i] = (char)(whole[i] + 1);
                            break;
                        }
                        whole[i] = '0';
                        i--;
                    }
                    if (i < 0)
                        whole.Insert(0, '1');
                    digitsStr = whole.ToString();
                    return true;
                }
            }
            else
            {
                scaledFrac = fracPart + new string('0', scale - fracPart.Length);
            }

            digitsStr = intPart + scaledFrac;
            while (digitsStr.Length > 1 && digitsStr[0] == '0')
                digitsStr = digitsStr.Substring(1);
            return true;
        }

        public static bool TryEncodeField(
            string value,
            FieldDetail f,
            out byte[] output,
            out string reason)
        {
            output = new byte[0];
            reason = "";
            if (f == null || f.Length <= 0)
            {
                reason = "长度非法";
                return false;
            }

            var style = FieldStyle.Resolve(f);

            switch (f.Type)
            {
                case FieldType.Numeric:
                {
                    if (f.Length > 18)
                    {
                        reason = string.Format("数值长度超限（{0} > 18）", f.Length);
                        return false;
                    }
                    string digitsStr;
                    if (!TryParseNumericString(value, f.Scale, f.Rounding, out digitsStr, out reason))
                        return false;
                    byte[] raw = Latin1.GetBytes(digitsStr);
                    if (raw.Length > f.Length)
                    {
                        switch (f.Overflow)
                        {
                            case OverflowPolicy.FillChar:
                                output = Repeat(f.OverflowFill, f.Length);
                                return true;
                            case OverflowPolicy.Truncate:
                                raw = TruncateToLength(raw, f.Length, style.Align);
                                break;
                            case OverflowPolicy.Error:
                                reason = string.Format("数值溢出（{0} > {1}）", raw.Length, f.Length);
                                return false;
                        }
                    }
                    output = PadToLength(raw, f.Length, style.Align, style.PadFill);
                    return true;
                }
                case FieldType.Chars:
                {
                    byte[] raw = Latin1.GetBytes(value ?? "");
                    if (raw.Length > f.Length)
                    {
                        switch (f.Overflow)
                        {
                            case OverflowPolicy.FillChar:
                                output = Repeat(f.OverflowFill, f.Length);
                                return true;
                            case OverflowPolicy.Truncate:
                                raw = TruncateToLength(raw, f.Length, style.Align);
                                break;
                            case OverflowPolicy.Error:
                                reason = string.Format("字符超长（{0} > {1}）", raw.Length, f.Length);
                                return false;
                        }
                    }
                    output = PadToLength(raw, f.Length, style.Align, style.PadFill);
                    return true;
                }
                case FieldType.Reserved:
                    output = Repeat((byte)' ', f.Length);
                    return true;
                default:
                    reason = "未知字段类型";
                    return false;
            }
        }

        private static byte[] Repeat(byte b, int length)
        {
            var buf = new byte[length];
            for (int i = 0; i < length; i++)
                buf[i] = b;
            return buf;
        }

        private static byte[] PadToLength(byte[] raw, int length, FieldAlign align, byte padFill)
        {
            if (raw.Length >= length)
                return raw;
            int n = length - raw.Length;
            var buf = new byte[length];
            if (align == FieldAlign.Left)
            {
                System.Buffer.BlockCopy(raw, 0, buf, 0, raw.Length);
                for (int i = raw.Length; i < length; i++)
                    buf[i] = padFill;
            }
            else
            {
                for (int i = 0; i < n; i++)
                    buf[i] = padFill;
                System.Buffer.BlockCopy(raw, 0, buf, n, raw.Length);
            }
            return buf;
        }

        private static byte[] TruncateToLength(byte[] raw, int length, FieldAlign align)
        {
            if (raw.Length <= length)
                return raw;
            var buf = new byte[length];
            if (align == FieldAlign.Left)
                System.Buffer.BlockCopy(raw, 0, buf, 0, length);
            else
                System.Buffer.BlockCopy(raw, raw.Length - length, buf, 0, length);
            return buf;
        }
    }
}
