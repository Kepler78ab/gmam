# -*- coding: utf-8 -*-
"""从 棒材PES_schemas/*.gmam.txt 重生成 棒材PES报文Schema.md 的 §7 C++ 代码块。

通讯表未标注「大小」的字段，在可粘贴 C++ 中用行注释标出。
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src_gmam_schema_gen_py"))
from gmam_schema_gen.cpp_export import _cpp_char, _qstring  # type: ignore
from gmam_schema_gen.format_io import parse_text

DOCS = Path(__file__).resolve().parent
ROOT = DOCS / "棒材PES_schemas"
DOC = DOCS / "棒材PES报文Schema.md"
COMM_TABLE = DOCS / "棒材 PES 与二级跟踪通讯表.md"

# stem → 通讯表章节标题（用于解析「大小」是否为空）
ITEMS = [
    ("pes_external_header", "pesExternalHeaderSchema", "PES 外部头 22B", None),
    ("BXL3BXL201_轧制计划", "schemaBXL3BXL201_RollingPlan", "轧制计划 BXL3BXL201", "轧制计划"),
    ("BXL2BXL301_入炉实绩", "schemaBXL2BXL301_ChargeActual", "入炉实绩 BXL2BXL301", "入炉实绩"),
    ("BXL2BXL302_出炉实绩", "schemaBXL2BXL302_DischargeActual", "出炉实绩 BXL2BXL302", "出炉实绩"),
    ("BXL2BXL303_轧制实绩", "schemaBXL2BXL303_RollingActual", "轧制实绩 BXL2BXL303", "轧制实绩"),
    ("BXL2BXL304_轧制异常实绩", "schemaBXL2BXL304_RollingAbnormal", "轧制异常实绩 BXL2BXL304", "轧制异常实绩"),
    ("BXL3BXL202_称重计划", "schemaBXL3BXL202_WeighPlan", "称重计划 BXL3BXL202", "称重计划"),
    ("BXL2BXL305_称重实绩", "schemaBXL2BXL305_WeighActual", "称重实绩 BXL2BXL305", "称重实绩"),
    ("BXL2BXL306_记名入库", "schemaBXL2BXL306_NamedInbound", "记名入库 BXL2BXL306", "记名入库"),
]

LENGTH_UNMARKED_COMMENT = "// 暂定长度：通讯表未标注大小，对接前请确认"


def parse_unmarked_lengths(md_text: str) -> dict[str, set[str]]:
    """返回 {章节名: 未标注大小的字段名集合}。"""
    sections: dict[str, set[str]] = {}
    current: str | None = None
    in_table = False

    for raw in md_text.splitlines():
        line = raw.strip()
        m = re.match(r"^##\s+(.+)$", line)
        if m:
            current = m.group(1).strip()
            in_table = False
            if current != "总则":
                sections.setdefault(current, set())
            continue
        if current is None or current == "总则":
            continue
        if line.startswith("| 字段名"):
            in_table = True
            continue
        if in_table and line.startswith("|---"):
            continue
        if in_table and line.startswith("|"):
            cells = [c.strip() for c in line.strip("|").split("|")]
            if len(cells) < 4:
                continue
            name, _zh, _typ, size = cells[0], cells[1], cells[2], cells[3]
            if not name or name == "字段名":
                continue
            # 多字段行：STAND1、2、3...n_ROLL_FORCE_ACT
            if "STAND" in name and "ROLL_FORCE" in name:
                # schema 里展开为 STAND1..STAND8
                for i in range(1, 9):
                    sections[current].add(f"STAND{i}_ROLL_FORCE_ACT")
                continue
            if size == "":
                sections[current].add(name)
        elif in_table and not line.startswith("|"):
            in_table = False

    return sections


def export_data_with_comments(doc, unmarked: set[str] | None) -> list[str]:
    """生成函数体内 return QVector... 的各行（已缩进）。"""
    lines = ["    return QVector<FieldDetail>{"]
    unmarked = unmarked or set()
    for row in doc.rows:
        name = str(row["name"]).strip()
        if name in unmarked:
            lines.append(f"        {LENGTH_UNMARKED_COMMENT}")
        entry = (
            "        {{ {}, FieldType::{}, {}, {}, Rounding::{},\n"
            "          OverflowPolicy::{}, {},\n"
            "          FieldAlign::{}, {}, {}, MissingPolicy::{} }},".format(
                _qstring(name),
                row["type"],
                int(row["length"]),
                int(row["scale"]),
                row["rounding"],
                row["overflow"],
                _cpp_char(str(row["overflowFill"])),
                row["align"],
                _cpp_char(str(row["padFill"])),
                _cpp_char(str(row["missingFill"])),
                row["missingPolicy"],
            )
        )
        lines.append(entry)
    lines.append("    };")
    return lines


def build_section7(unmarked_by_section: dict[str, set[str]]) -> str:
    parts: list[str] = []
    parts.append("## 7. 可粘贴 C++ schema（`QVector<FieldDetail>`）")
    parts.append("")
    parts.append(
        "> 与 [`棒材PES_schemas/`](./棒材PES_schemas/) 中 `.gmam.txt` 同步；"
        "由 schema 工具导出规则生成。"
    )
    parts.append(
        "> 依赖：`#include \"GmamTypes.h\"`（及使用处的 `DataContentBuilder.h`）。"
        "整段复制到 `.cpp` 即可。"
    )
    parts.append(
        "> 通讯表「大小」为空的字段，在对应行前标注："
        f"`{LENGTH_UNMARKED_COMMENT}`。"
    )
    parts.append("")
    parts.append("| 小节 | 函数名 | 对应电文 |")
    parts.append("|------|--------|----------|")
    for i, (_, fname, title, _) in enumerate(ITEMS, start=1):
        parts.append(f"| 7.{i} | `{fname}()` | {title} |")
    parts.append("")

    for i, (stem, fname, title, section) in enumerate(ITEMS, start=1):
        p = ROOT / f"{stem}.gmam.txt"
        doc = parse_text(p.read_text(encoding="utf-8"))
        unmarked = unmarked_by_section.get(section, set()) if section else set()
        body = export_data_with_comments(doc, unmarked)
        parts.append(f"### 7.{i} {title}")
        parts.append("")
        parts.append("```cpp")
        parts.append(f"static QVector<FieldDetail> {fname}()")
        parts.append("{")
        parts.extend(body)
        parts.append("}")
        parts.append("```")
        parts.append("")
    return "\n".join(parts).rstrip() + "\n"


def main() -> None:
    unmarked = parse_unmarked_lengths(COMM_TABLE.read_text(encoding="utf-8"))
    # 简要校验
    for _stem, _fn, _title, section in ITEMS:
        if section and section not in unmarked:
            print("warn: section missing in table parse:", section)

    text = DOC.read_text(encoding="utf-8")
    marker = "## 7. 可粘贴 C++ schema"
    idx = text.find(marker)
    if idx < 0:
        raise SystemExit(f"未找到 §7 标题: {marker}")
    prefix = text[:idx].rstrip() + "\n\n"
    DOC.write_text(prefix + build_section7(unmarked), encoding="utf-8")

    # 统计
    total = sum(len(v) for k, v in unmarked.items() if k != "总则")
    print("updated", DOC)
    print("unmarked fields by section:")
    for k in sorted(unmarked):
        print(f"  {k}: {len(unmarked[k])}")
    print("total unmarked names:", total)


if __name__ == "__main__":
    main()
