# -*- coding: utf-8 -*-
"""字段参数说明文案（写入 lang 的 help 段；与使用说明语义对齐）。"""

from __future__ import annotations

from typing import Any, Dict

# 变更 help 正文时递增；ensure_lang_files 发现不一致则整段覆盖 help
HELP_CONTENT_VERSION = 3

# 左侧列表顺序：先列，后枚举（按组）；missingPolicy 在 missingFill 前
HELP_TOPIC_ORDER = [
    ("col", "name"),
    ("col", "type"),
    ("col", "offset"),
    ("col", "length"),
    ("col", "scale"),
    ("col", "rounding"),
    ("col", "overflow"),
    ("col", "overflowFill"),
    ("col", "align"),
    ("col", "padFill"),
    ("col", "missingPolicy"),
    ("col", "missingFill"),
    ("enum", "type.Numeric"),
    ("enum", "type.Chars"),
    ("enum", "type.Reserved"),
    ("enum", "rounding.Truncate"),
    ("enum", "rounding.Round"),
    ("enum", "overflow.Error"),
    ("enum", "overflow.Truncate"),
    ("enum", "overflow.FillChar"),
    ("enum", "align.ByType"),
    ("enum", "align.Left"),
    ("enum", "align.Right"),
    ("enum", "missingPolicy.TreatAsMissing"),
    ("enum", "missingPolicy.EmptyIsValue"),
]

HELP_ZH: Dict[str, Any] = {
    "_version": HELP_CONTENT_VERSION,
    "window.title": "字段参数说明",
    "list.title": "主题",
    "body.title": "说明",
    "btn.close": "关闭",
    "intro": (
        "下列说明对应 schema 各列及枚举取值（与 C++ FieldDetail 一致）。\n"
        "同名 Truncate 请看前缀：Rounding::… 管小数；OverflowPolicy::… 管超长。\n"
        "表格中标 × 并禁用的列：当前条件下编码不生效，存盘仍保留原值。\n"
        "本窗口为非模态，可边编辑边查阅。"
    ),
    "section.col": "【列】",
    "section.enum": "【枚举】",
    "col.name": (
        "字段名，与业务传入的 values[name] 对应；错误信息里也会带上。\n"
        "同文件内建议唯一。"
    ),
    "col.type": (
        "字段类型，决定编码路径：Numeric / Chars / Reserved。\n"
        "切换 type 后，部分列会禁用（标 ×）。\n"
        "例如 Chars 下 scale、rounding 无效；Reserved 下多数策略列无效。"
    ),
    "col.offset": (
        "仅 kind=header：字段在定长头缓冲中的起始字节偏移。\n"
        "kind=data 无此列（顺序拼接，无空洞 offset）。"
    ),
    "col.length": (
        "固定占位字节数；编码后该字段长度恒等于 length，并计入 totalLength。\n"
        "须为正整数；Numeric 建议 ≤ 18。"
    ),
    "col.scale": (
        "仅 Numeric：小数放大位数。真实值按字符串解析后按 10^scale 放大，"
        "小数点不写入报文。\n"
        "Chars / Reserved 下不生效（UI 会禁用）。"
    ),
    "col.rounding": (
        "仅 Numeric：scale 之后多余小数位如何处理。\n"
        "取值见 Rounding::Truncate（丢掉多余小数）与 Rounding::Round（四舍五入）。\n"
        "注意：这与 OverflowPolicy::Truncate（编码结果超 length 时截断）不是一回事。\n"
        "Chars / Reserved 下不生效。"
    ),
    "col.overflow": (
        "编码结果字节长度 > length 时的策略：\n"
        "OverflowPolicy::Error 报错；"
        "OverflowPolicy::Truncate 按 align 截断超长部分；"
        "OverflowPolicy::FillChar 整段填 overflowFill。\n"
        "Reserved 编码固定空格，本列不生效。\n"
        "仅 FillChar 时 overflowFill 参与编码（其它取值下 UI 可禁用 overflowFill）。"
    ),
    "col.overflowFill": (
        "仅当 overflow = OverflowPolicy::FillChar 时使用的填充字符（常用 9）。\n"
        "Error / Truncate 时本列不参与编码。\n"
        "可用单字符或转义 \\0 \\s \\\\。"
    ),
    "col.align": (
        "不足 length 时的对齐：ByType（Numeric 右、Chars 左）、Left、Right。\n"
        "当 overflow = OverflowPolicy::Truncate 时，还决定超长截断保留左侧还是右侧。\n"
        "与 Rounding::Truncate（小数截断）无关。\n"
        "Reserved 不生效。"
    ),
    "col.padFill": (
        "字段有值且编码后不足 length 时，用什么字符补齐。\n"
        "\\0 为哨兵：Numeric→'0'，Chars→空格。\n"
        "缺值走 missingFill，不看 padFill。\n"
        "Reserved 固定空格，本列不生效。"
    ),
    "col.missingPolicy": (
        "何时算「缺值」从而整段填 missingFill、不调用正常 encode：\n"
        "TreatAsMissing：无 key，或 trim 后空串。\n"
        "EmptyIsValue：仅无 key；空串仍按正常值编码（Chars 常得到全 padFill）。\n"
        "两种策略在「无 key」时都会用到 missingFill。\n"
        "Reserved 下不生效。"
    ),
    "col.missingFill": (
        "缺值时整段填充的字符；编码失败时的失败占位也用 resolve 后的 missingFill。\n"
        "\\0 哨兵：Numeric→'0'，Chars→空格。\n"
        "先看 missingPolicy 判定是否缺值，再使用本列。\n"
        "Reserved 不读 values，实质可忽略。"
    ),
    "enum.type.Numeric": (
        "数值型：解析数字串（拒负数等），按 scale / Rounding 放大，再 align+pad。\n"
        "超长走 OverflowPolicy。"
    ),
    "enum.type.Chars": (
        "字符型：Latin1 字节，按 align+pad；超长走 OverflowPolicy。\n"
        "scale / Rounding 无效（表格会打 ×）。"
    ),
    "enum.type.Reserved": (
        "预留：忽略 values，输出 length 个空格。\n"
        "scale / rounding / overflow / align / missing 等均不参与编码（表格会打 ×）。"
    ),
    "enum.rounding.Truncate": (
        "Rounding::Truncate（小数）：scale 之后多余小数位直接丢掉（Numeric 默认）。\n"
        "例：值 1.239、scale=2 → 按放大规则得到小数两位后截断，与 OverflowPolicy::Truncate 无关。"
    ),
    "enum.rounding.Round": (
        "Rounding::Round（小数）：看第 scale+1 位，≥5 则向 scale 位进位。\n"
        "仅作用于 Numeric 小数处理，不是超长截断。"
    ),
    "enum.overflow.Error": (
        "OverflowPolicy::Error：编码后长度 > length 时记入 errors，该字段失败（结构体默认）。\n"
        "不使用 overflowFill。"
    ),
    "enum.overflow.Truncate": (
        "OverflowPolicy::Truncate（超长）：按 resolve 后的 align 截到 length"
        "（左对齐保留左侧，右对齐保留右侧）。\n"
        "不是 Rounding::Truncate；不使用 overflowFill。"
    ),
    "enum.overflow.FillChar": (
        "OverflowPolicy::FillChar：整字段填 overflowFill（协议数值溢出常填 9），"
        "不再保留原数字/字符内容。\n"
        "此时 overflowFill 列生效。"
    ),
    "enum.align.ByType": "跟随类型默认：Numeric→Right，Chars→Left。",
    "enum.align.Left": (
        "左对齐，右侧补 padFill。\n"
        "当 overflow = OverflowPolicy::Truncate 时，超长截断保留左侧。\n"
        "与 Rounding::Truncate（小数）无关。"
    ),
    "enum.align.Right": (
        "右对齐，左侧补 padFill。\n"
        "当 overflow = OverflowPolicy::Truncate 时，超长截断保留右侧。\n"
        "与 Rounding::Truncate（小数）无关。"
    ),
    "enum.missingPolicy.TreatAsMissing": (
        "无 key，或 trim 后空串 → 整段 missingFill，不调用 encode（默认）。"
    ),
    "enum.missingPolicy.EmptyIsValue": (
        "仅无 key → missingFill；空串按正常值走 encode（Chars 常得全 padFill）。\n"
        "无 key 时仍需要 missingFill，故 UI 不因本策略禁用 missingFill。"
    ),
}

HELP_EN: Dict[str, Any] = {
    "_version": HELP_CONTENT_VERSION,
    "window.title": "Field parameter help",
    "list.title": "Topics",
    "body.title": "Description",
    "btn.close": "Close",
    "intro": (
        "Schema columns and enum values (same as C++ FieldDetail).\n"
        "Same name Truncate: Rounding::… = fraction digits; OverflowPolicy::… = over-length.\n"
        "Columns marked × are inactive under current rules; values are still saved.\n"
        "This window is modeless — keep editing while reading."
    ),
    "section.col": "[Column]",
    "section.enum": "[Enum]",
    "col.name": (
        "Field name; matches values[name]. Also appears in error text.\n"
        "Prefer unique names in one file."
    ),
    "col.type": (
        "Field type: Numeric / Chars / Reserved — selects the encode path.\n"
        "Changing type may disable some columns (×).\n"
        "e.g. Chars: scale/rounding unused; Reserved: most policy columns unused."
    ),
    "col.offset": (
        "header kind only: start offset in the fixed header buffer.\n"
        "data kind has no offset (sequential append)."
    ),
    "col.length": (
        "Fixed width in bytes; encoded field length always equals length.\n"
        "Must be > 0; Numeric preferably ≤ 18."
    ),
    "col.scale": (
        "Numeric only: decimal scale. Value is scaled by 10^scale; no '.' on the wire.\n"
        "Inactive for Chars / Reserved."
    ),
    "col.rounding": (
        "Numeric only: how to handle fraction digits beyond scale.\n"
        "See Rounding::Truncate vs Rounding::Round.\n"
        "Not the same as OverflowPolicy::Truncate (cut when longer than length).\n"
        "Inactive for Chars / Reserved."
    ),
    "col.overflow": (
        "When encoded byte length > length:\n"
        "OverflowPolicy::Error; OverflowPolicy::Truncate (by align); "
        "OverflowPolicy::FillChar (fill overflowFill).\n"
        "Inactive for Reserved.\n"
        "overflowFill applies only when FillChar (UI may disable it otherwise)."
    ),
    "col.overflowFill": (
        "Fill byte only when overflow = OverflowPolicy::FillChar (often '9').\n"
        "Unused for Error / Truncate.\n"
        "Single char or escapes \\0 \\s \\\\."
    ),
    "col.align": (
        "Padding side when short: ByType (N right, C left), Left, or Right.\n"
        "If overflow = OverflowPolicy::Truncate, also chooses which side to keep when cutting.\n"
        "Unrelated to Rounding::Truncate.\n"
        "Inactive for Reserved."
    ),
    "col.padFill": (
        "Pad byte when the encoded value is shorter than length.\n"
        "\\0 sentinel: Numeric→'0', Chars→space.\n"
        "Missing values use missingFill, not padFill.\n"
        "Inactive for Reserved."
    ),
    "col.missingPolicy": (
        "When to treat as missing (whole field → missingFill, skip normal encode):\n"
        "TreatAsMissing: absent key or blank after trim.\n"
        "EmptyIsValue: only absent key; empty string encodes normally (Chars often all padFill).\n"
        "Both policies use missingFill when the key is absent.\n"
        "Inactive for Reserved."
    ),
    "col.missingFill": (
        "Byte used for missing whole-field fill; also used for failed-encode placeholders.\n"
        "\\0 sentinel: Numeric→'0', Chars→space.\n"
        "Decide with missingPolicy first, then this fill.\n"
        "Mostly irrelevant for Reserved."
    ),
    "enum.type.Numeric": (
        "Parse digits, apply scale / Rounding, then align+pad; over-length uses OverflowPolicy."
    ),
    "enum.type.Chars": (
        "Latin1 bytes with align+pad; over-length uses OverflowPolicy.\n"
        "scale / Rounding unused (× in the grid)."
    ),
    "enum.type.Reserved": (
        "Ignore values; emit length spaces.\n"
        "scale/rounding/overflow/align/missing unused (× in the grid)."
    ),
    "enum.rounding.Truncate": (
        "Rounding::Truncate (fraction): drop digits beyond scale (Numeric default).\n"
        "Not OverflowPolicy::Truncate."
    ),
    "enum.rounding.Round": (
        "Rounding::Round (fraction): round half up at digit scale+1.\n"
        "Numeric fraction only — not over-length cutting."
    ),
    "enum.overflow.Error": (
        "OverflowPolicy::Error: length > length → errors, field fails (struct default).\n"
        "Does not use overflowFill."
    ),
    "enum.overflow.Truncate": (
        "OverflowPolicy::Truncate (over-length): keep left or right side per resolved align.\n"
        "Not Rounding::Truncate; does not use overflowFill."
    ),
    "enum.overflow.FillChar": (
        "OverflowPolicy::FillChar: fill entire field with overflowFill (often '9').\n"
        "overflowFill column is active."
    ),
    "enum.align.ByType": "Numeric→Right, Chars→Left.",
    "enum.align.Left": (
        "Left align; pad on the right.\n"
        "If overflow = OverflowPolicy::Truncate, keep the left when cutting.\n"
        "Unrelated to Rounding::Truncate."
    ),
    "enum.align.Right": (
        "Right align; pad on the left.\n"
        "If overflow = OverflowPolicy::Truncate, keep the right when cutting.\n"
        "Unrelated to Rounding::Truncate."
    ),
    "enum.missingPolicy.TreatAsMissing": (
        "Absent key or blank → whole missingFill, skip encode (default)."
    ),
    "enum.missingPolicy.EmptyIsValue": (
        "Only absent key → missingFill; empty string encodes normally.\n"
        "missingFill stays enabled because absent keys still need it."
    ),
}


def help_catalog_for_lang(lang_code: str) -> Dict[str, Any]:
    if lang_code.startswith("en"):
        return dict(HELP_EN)
    return dict(HELP_ZH)
