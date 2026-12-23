namespace Gmam
{
    public enum FieldType
    {
        Numeric,
        Chars,
        Reserved
    }

    public enum Rounding
    {
        Truncate,
        Round
    }

    public enum OverflowPolicy
    {
        Error,
        Truncate,
        FillChar
    }

    public enum FieldAlign
    {
        ByType,
        Left,
        Right
    }

    public enum MissingPolicy
    {
        TreatAsMissing,
        EmptyIsValue
    }

    public sealed class FieldDetail
    {
        public string Name { get; set; } = "";
        public FieldType Type { get; set; } = FieldType.Reserved;
        public int Length { get; set; }
        public int Scale { get; set; }
        public Rounding Rounding { get; set; } = Rounding.Truncate;
        public OverflowPolicy Overflow { get; set; } = OverflowPolicy.Error;
        public byte OverflowFill { get; set; } = (byte)'9';
        public FieldAlign Align { get; set; } = FieldAlign.ByType;
        public byte PadFill { get; set; }
        public byte MissingFill { get; set; }
        public MissingPolicy MissingPolicy { get; set; } = MissingPolicy.TreatAsMissing;
    }

    public struct ResolvedFieldStyle
    {
        public FieldAlign Align;
        public byte PadFill;
        public byte MissingFill;
    }

    public static class FieldStyle
    {
        public static ResolvedFieldStyle Resolve(FieldType type, FieldAlign align, byte padFill, byte missingFill)
        {
            var r = new ResolvedFieldStyle();
            if (align == FieldAlign.ByType)
                r.Align = type == FieldType.Numeric ? FieldAlign.Right : FieldAlign.Left;
            else
                r.Align = align;

            if (padFill == 0)
                r.PadFill = type == FieldType.Numeric ? (byte)'0' : (byte)' ';
            else
                r.PadFill = padFill;

            if (missingFill == 0)
                r.MissingFill = type == FieldType.Numeric ? (byte)'0' : (byte)' ';
            else
                r.MissingFill = missingFill;

            return r;
        }

        public static ResolvedFieldStyle Resolve(FieldDetail f)
        {
            return Resolve(f.Type, f.Align, f.PadFill, f.MissingFill);
        }

        public static bool ShouldUseMissingFill(MissingPolicy policy, bool keyPresent, string value)
        {
            if (!keyPresent)
                return true;
            if (policy == MissingPolicy.TreatAsMissing
                && string.IsNullOrWhiteSpace(value ?? ""))
                return true;
            return false;
        }

        public static FieldDetail MakeNumericField(
            string name,
            int length,
            int scale = 0,
            Rounding rounding = Rounding.Truncate,
            OverflowPolicy overflow = OverflowPolicy.FillChar,
            byte overflowFill = (byte)'9')
        {
            return new FieldDetail
            {
                Name = name,
                Type = FieldType.Numeric,
                Length = length,
                Scale = scale,
                Rounding = rounding,
                Overflow = overflow,
                OverflowFill = overflowFill
            };
        }

        public static FieldDetail MakeCharsField(
            string name,
            int length,
            OverflowPolicy overflow = OverflowPolicy.Error,
            byte overflowFill = (byte)'9')
        {
            return new FieldDetail
            {
                Name = name,
                Type = FieldType.Chars,
                Length = length,
                Overflow = overflow,
                OverflowFill = overflowFill
            };
        }

        public static FieldDetail MakeReservedField(string name, int length)
        {
            return new FieldDetail
            {
                Name = name,
                Type = FieldType.Reserved,
                Length = length
            };
        }
    }
}
