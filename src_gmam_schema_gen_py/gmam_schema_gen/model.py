# -*- coding: utf-8 -*-
"""Schema 文档与字段行数据模型。"""

from __future__ import annotations

from dataclasses import dataclass, field
from typing import List, Literal, Optional

Kind = Literal["data", "header"]

FIELD_TYPES = ("Numeric", "Chars", "Reserved")
ROUNDINGS = ("Truncate", "Round")
OVERFLOWS = ("Error", "Truncate", "FillChar")
ALIGNS = ("ByType", "Left", "Right")
MISSING_POLICIES = ("TreatAsMissing", "EmptyIsValue")

# type → 编码侧无效列（UI 禁用+×；存盘仍保留原值）
TYPE_INACTIVE_COLS = {
    "Numeric": frozenset(),
    "Chars": frozenset({"scale", "rounding"}),
    "Reserved": frozenset(
        {
            "scale",
            "rounding",
            "overflow",
            "overflowFill",
            "align",
            "padFill",
            "missingFill",
            "missingPolicy",
        }
    ),
}


def inactive_columns_for_type(field_type: str) -> frozenset:
    """返回该 FieldType 下 UI 应禁用的列名集合。"""
    return TYPE_INACTIVE_COLS.get(str(field_type).strip(), frozenset())


def inactive_columns_for_overflow(overflow: str) -> frozenset:
    """overflow ≠ FillChar 时禁用 overflowFill（仍可能被 type 禁用叠加）。"""
    if str(overflow).strip() == "FillChar":
        return frozenset()
    return frozenset({"overflowFill"})


def inactive_columns_for_row(field_type: str, overflow: str) -> frozenset:
    """最终禁用列 = type 禁用 ∪ overflow 依赖禁用。"""
    return inactive_columns_for_type(field_type) | inactive_columns_for_overflow(overflow)


DATA_COLUMNS = [
    "name",
    "type",
    "length",
    "scale",
    "rounding",
    "overflow",
    "overflowFill",
    "align",
    "padFill",
    "missingPolicy",
    "missingFill",
]

HEADER_COLUMNS = [
    "name",
    "type",
    "offset",
    "length",
    "scale",
    "rounding",
    "overflow",
    "overflowFill",
    "align",
    "padFill",
    "missingPolicy",
    "missingFill",
]


def default_row(kind: Kind = "data") -> dict:
    row = {
        "name": "",
        "type": "Chars",
        "length": "1",
        "scale": "0",
        "rounding": "Truncate",
        "overflow": "Error",
        "overflowFill": "9",
        "align": "ByType",
        "padFill": r"\0",
        "missingPolicy": "TreatAsMissing",
        "missingFill": r"\0",
    }
    if kind == "header":
        row["offset"] = "0"
    return row


@dataclass
class SchemaDocument:
    kind: Kind = "data"
    version: int = 1
    rows: List[dict] = field(default_factory=list)
    path: Optional[str] = None

    def columns(self) -> List[str]:
        return HEADER_COLUMNS if self.kind == "header" else DATA_COLUMNS

    def estimated_total_length(self) -> int:
        total = 0
        for r in self.rows:
            try:
                n = int(str(r.get("length", "0")).strip())
                if n > 0:
                    total += n
            except ValueError:
                pass
        return total
