using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gmam
{
    public static class SchemaLoader
    {
        public static string ApplicationDir()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
            return baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        public static string ResolveSchemaPath(string pathOrRelative)
        {
            var trimmed = (pathOrRelative ?? "").Trim();
            if (trimmed.Length == 0)
                return trimmed;
            if (Path.IsPathRooted(trimmed))
                return Path.GetFullPath(trimmed);
            var baseDir = ApplicationDir();
            if (baseDir.Length == 0)
                return Path.GetFullPath(trimmed);
            return Path.GetFullPath(Path.Combine(baseDir, trimmed));
        }

        public static bool TryLoadDataSchemaFile(
            string pathOrRelative,
            out IList<FieldDetail> schema,
            out IList<string> errors)
        {
            schema = new List<FieldDetail>();
            errors = new List<string>();

            var path = ResolveSchemaPath(pathOrRelative);
            if (path.Length == 0)
            {
                errors.Add("路径为空");
                return false;
            }
            if (ApplicationDir().Length == 0)
            {
                errors.Add("applicationDir 为空");
                return false;
            }
            if (!File.Exists(path))
            {
                errors.Add(string.Format("无法打开文件：{0}", path));
                return false;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                errors.Add(string.Format("无法打开文件：{0}（{1}）", path, ex.Message));
                return false;
            }

            JObject root;
            try
            {
                root = JObject.Parse(text);
            }
            catch (JsonException ex)
            {
                errors.Add(string.Format("JSON 解析失败：{0}", ex.Message));
                return false;
            }

            if (root == null)
            {
                errors.Add("顶层必须是对象");
                return false;
            }

            var versionToken = root["version"];
            if (versionToken == null
                || (versionToken.Type != JTokenType.Integer && versionToken.Type != JTokenType.Float))
            {
                errors.Add("缺少或非法 version");
                return false;
            }
            int version = versionToken.Value<int>();
            if (version != 1)
            {
                errors.Add(string.Format("不支持的 version={0}（本版仅 1）", version));
                return false;
            }

            string kind = root.Value<string>("kind") ?? "";
            if (kind != "data")
            {
                errors.Add(string.Format("本版仅支持 kind=data（当前为 '{0}'）", kind));
                return false;
            }

            var fieldsToken = root["fields"] as JArray;
            if (fieldsToken == null)
            {
                errors.Add("缺少 fields 数组");
                return false;
            }

            var parsed = new List<FieldDetail>();
            var names = new HashSet<string>();

            for (int i = 0; i < fieldsToken.Count; i++)
            {
                var item = fieldsToken[i] as JObject;
                if (item == null)
                {
                    errors.Add(string.Format("fields[{0}] 须为对象", i));
                    continue;
                }
                FieldDetail f;
                if (!TryParseFieldObject(item, i, out f, errors))
                    continue;
                if (names.Contains(f.Name))
                {
                    errors.Add(string.Format("fields[{0}]：name 重复 '{1}'", i, f.Name));
                    continue;
                }
                names.Add(f.Name);
                parsed.Add(f);
            }

            if (errors.Count > 0)
            {
                schema = new List<FieldDetail>();
                return false;
            }

            schema = parsed;
            return true;
        }

        private static bool TryParseFieldObject(JObject obj, int idx, out FieldDetail f, IList<string> errors)
        {
            f = new FieldDetail();
            string name, typeStr, roundingStr, overflowStr, alignStr, missingStr;
            string overflowFillStr, padFillStr, missingFillStr;
            int length, scale;

            bool ok = true;
            ok = RequireString(obj, "name", idx, out name, errors) && ok;
            ok = RequireString(obj, "type", idx, out typeStr, errors) && ok;
            ok = RequireInt(obj, "length", idx, out length, errors) && ok;
            ok = RequireInt(obj, "scale", idx, out scale, errors) && ok;
            ok = RequireString(obj, "rounding", idx, out roundingStr, errors) && ok;
            ok = RequireString(obj, "overflow", idx, out overflowStr, errors) && ok;
            ok = RequireString(obj, "overflowFill", idx, out overflowFillStr, errors) && ok;
            ok = RequireString(obj, "align", idx, out alignStr, errors) && ok;
            ok = RequireString(obj, "padFill", idx, out padFillStr, errors) && ok;
            ok = RequireString(obj, "missingFill", idx, out missingFillStr, errors) && ok;
            ok = RequireString(obj, "missingPolicy", idx, out missingStr, errors) && ok;
            if (!ok)
                return false;

            f.Name = (name ?? "").Trim();
            if (f.Name.Length == 0)
            {
                errors.Add(string.Format("fields[{0}]：name 不能为空", idx));
                return false;
            }
            if (length <= 0)
            {
                errors.Add(string.Format("fields[{0}]：length 必须为正整数", idx));
                return false;
            }
            if (scale < 0)
            {
                errors.Add(string.Format("fields[{0}]：scale 不能为负", idx));
                return false;
            }

            FieldType type;
            Rounding rounding;
            OverflowPolicy overflow;
            FieldAlign align;
            MissingPolicy missing;
            if (!TryParseEnumType(typeStr, out type))
            {
                errors.Add(string.Format("fields[{0}]：type 非法 '{1}'", idx, typeStr));
                return false;
            }
            if (!TryParseEnumRounding(roundingStr, out rounding))
            {
                errors.Add(string.Format("fields[{0}]：rounding 非法 '{1}'", idx, roundingStr));
                return false;
            }
            if (!TryParseEnumOverflow(overflowStr, out overflow))
            {
                errors.Add(string.Format("fields[{0}]：overflow 非法 '{1}'", idx, overflowStr));
                return false;
            }
            if (!TryParseEnumAlign(alignStr, out align))
            {
                errors.Add(string.Format("fields[{0}]：align 非法 '{1}'", idx, alignStr));
                return false;
            }
            if (!TryParseEnumMissing(missingStr, out missing))
            {
                errors.Add(string.Format("fields[{0}]：missingPolicy 非法 '{1}'", idx, missingStr));
                return false;
            }

            byte overflowFill, padFill, missingFill;
            string reason;
            if (!TryDecodeCharCell(overflowFillStr, out overflowFill, out reason))
            {
                errors.Add(string.Format("fields[{0}]：overflowFill {1}", idx, reason));
                return false;
            }
            if (!TryDecodeCharCell(padFillStr, out padFill, out reason))
            {
                errors.Add(string.Format("fields[{0}]：padFill {1}", idx, reason));
                return false;
            }
            if (!TryDecodeCharCell(missingFillStr, out missingFill, out reason))
            {
                errors.Add(string.Format("fields[{0}]：missingFill {1}", idx, reason));
                return false;
            }

            f.Type = type;
            f.Length = length;
            f.Scale = scale;
            f.Rounding = rounding;
            f.Overflow = overflow;
            f.OverflowFill = overflowFill;
            f.Align = align;
            f.PadFill = padFill;
            f.MissingFill = missingFill;
            f.MissingPolicy = missing;
            return true;
        }

        private static bool RequireString(JObject obj, string key, int idx, out string value, IList<string> errors)
        {
            value = null;
            var t = obj[key];
            if (t == null || t.Type == JTokenType.Null)
            {
                errors.Add(string.Format("fields[{0}] 缺少键 '{1}'", idx, key));
                return false;
            }
            if (t.Type != JTokenType.String)
            {
                errors.Add(string.Format("fields[{0}].{1} 须为字符串", idx, key));
                return false;
            }
            value = t.Value<string>();
            return true;
        }

        private static bool RequireInt(JObject obj, string key, int idx, out int value, IList<string> errors)
        {
            value = 0;
            var t = obj[key];
            if (t == null || t.Type == JTokenType.Null)
            {
                errors.Add(string.Format("fields[{0}] 缺少键 '{1}'", idx, key));
                return false;
            }
            if (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)
            {
                errors.Add(string.Format("fields[{0}].{1} 须为数字", idx, key));
                return false;
            }
            double d = t.Value<double>();
            if (d != Math.Floor(d))
            {
                errors.Add(string.Format("fields[{0}].{1} 须为整数", idx, key));
                return false;
            }
            value = (int)d;
            return true;
        }

        private static bool TryDecodeCharCell(string cell, out byte outByte, out string reason)
        {
            outByte = 0;
            reason = "";
            var s = (cell ?? "").Trim();
            if (s == "\\0")
            {
                outByte = 0;
                return true;
            }
            if (s == "\\s")
            {
                outByte = (byte)' ';
                return true;
            }
            if (s == "\\\\")
            {
                outByte = (byte)'\\';
                return true;
            }
            if (s.Length == 1)
            {
                outByte = (byte)s[0];
                return true;
            }
            if (s.StartsWith("\\x", StringComparison.Ordinal) && s.Length == 4)
            {
                int v;
                if (!int.TryParse(s.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out v)
                    || v < 0 || v > 255)
                {
                    reason = "非法 \\xNN";
                    return false;
                }
                outByte = (byte)v;
                return true;
            }
            reason = "字符列非法（请用单字符或 \\0 \\s \\\\)";
            return false;
        }

        private static bool TryParseEnumType(string s, out FieldType outVal)
        {
            outVal = FieldType.Reserved;
            if (s == "Numeric") { outVal = FieldType.Numeric; return true; }
            if (s == "Chars") { outVal = FieldType.Chars; return true; }
            if (s == "Reserved") { outVal = FieldType.Reserved; return true; }
            return false;
        }

        private static bool TryParseEnumRounding(string s, out Rounding outVal)
        {
            outVal = Rounding.Truncate;
            if (s == "Truncate") { outVal = Rounding.Truncate; return true; }
            if (s == "Round") { outVal = Rounding.Round; return true; }
            return false;
        }

        private static bool TryParseEnumOverflow(string s, out OverflowPolicy outVal)
        {
            outVal = OverflowPolicy.Error;
            if (s == "Error") { outVal = OverflowPolicy.Error; return true; }
            if (s == "Truncate") { outVal = OverflowPolicy.Truncate; return true; }
            if (s == "FillChar") { outVal = OverflowPolicy.FillChar; return true; }
            return false;
        }

        private static bool TryParseEnumAlign(string s, out FieldAlign outVal)
        {
            outVal = FieldAlign.ByType;
            if (s == "ByType") { outVal = FieldAlign.ByType; return true; }
            if (s == "Left") { outVal = FieldAlign.Left; return true; }
            if (s == "Right") { outVal = FieldAlign.Right; return true; }
            return false;
        }

        private static bool TryParseEnumMissing(string s, out MissingPolicy outVal)
        {
            outVal = MissingPolicy.TreatAsMissing;
            if (s == "TreatAsMissing") { outVal = MissingPolicy.TreatAsMissing; return true; }
            if (s == "EmptyIsValue") { outVal = MissingPolicy.EmptyIsValue; return true; }
            return false;
        }
    }
}
