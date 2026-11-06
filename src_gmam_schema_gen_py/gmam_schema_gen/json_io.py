# -*- coding: utf-8 -*-
"""读写 / 校验 .gmam.json（与 v0.0.4 设计说明 §4 对齐）。"""

from __future__ import annotations

import json
from typing import Any, Dict, List, Optional

from .format_io import SchemaFormatError, decode_char_cell, validate_document_with_warnings
from .model import DATA_COLUMNS, HEADER_COLUMNS, SchemaDocument

JSON_VERSION = 1
CHAR_KEYS = ("overflowFill", "padFill", "missingFill")
INT_KEYS = ("length", "scale", "offset")


def _field_keys(kind: str) -> List[str]:
    return list(HEADER_COLUMNS if kind == "header" else DATA_COLUMNS)


def _normalize_char_cell(value: Any, key: str, idx: int, errors: List[str]) -> str:
    """JSON 字符列 → 文件单元格字符串（\\0 / \\s / 单字符）。"""
    if value is None:
        errors.append(f"fields[{idx}].{key} 不能为 null")
        return r"\0"
    if not isinstance(value, str):
        errors.append(f"fields[{idx}].{key} 须为字符串")
        return r"\0"
    s = value.strip()
    try:
        decode_char_cell(s)
    except ValueError as e:
        errors.append(f"fields[{idx}].{key} {e}")
    return s


def _row_from_json_obj(obj: Any, kind: str, idx: int, errors: List[str]) -> dict:
    if not isinstance(obj, dict):
        errors.append(f"fields[{idx}] 须为对象")
        return {}
    keys = _field_keys(kind)
    row: Dict[str, str] = {}
    for key in keys:
        if key not in obj:
            errors.append(f"fields[{idx}] 缺少键 '{key}'")
            continue
        val = obj[key]
        if key in CHAR_KEYS:
            row[key] = _normalize_char_cell(val, key, idx, errors)
        elif key in INT_KEYS:
            if isinstance(val, bool) or not isinstance(val, (int, float)):
                # bool 是 int 子类，排除
                if isinstance(val, str) and val.strip().lstrip("-").isdigit():
                    row[key] = str(int(val.strip()))
                else:
                    errors.append(f"fields[{idx}].{key} 须为数字")
                    row[key] = "0"
                    continue
            else:
                if isinstance(val, float) and not val.is_integer():
                    errors.append(f"fields[{idx}].{key} 须为整数")
                row[key] = str(int(val))
        else:
            if not isinstance(val, str):
                errors.append(f"fields[{idx}].{key} 须为字符串")
                row[key] = str(val) if val is not None else ""
            else:
                row[key] = val
    return row


def parse_json_text(text: str) -> SchemaDocument:
    errors: List[str] = []
    try:
        data = json.loads(text)
    except json.JSONDecodeError as e:
        raise SchemaFormatError([f"JSON 解析失败：{e}"]) from e

    if not isinstance(data, dict):
        raise SchemaFormatError(["顶层必须是对象"])

    if "version" not in data:
        errors.append("缺少 version")
        version = JSON_VERSION
    else:
        ver = data["version"]
        if isinstance(ver, bool) or not isinstance(ver, (int, float)) or int(ver) != ver:
            errors.append("version 须为整数")
            version = JSON_VERSION
        else:
            version = int(ver)
            if version != JSON_VERSION:
                errors.append(f"不支持的 version={version}（本版仅 {JSON_VERSION}）")

    kind = data.get("kind")
    if kind not in ("data", "header"):
        errors.append("kind 非法（须为 data|header）")
        kind = "data"

    fields = data.get("fields")
    if fields is None:
        errors.append("缺少 fields")
        fields = []
    elif not isinstance(fields, list):
        errors.append("fields 须为数组")
        fields = []

    rows: List[dict] = []
    for i, item in enumerate(fields):
        rows.append(_row_from_json_obj(item, kind, i, errors))

    if errors:
        raise SchemaFormatError(errors)

    doc = SchemaDocument(kind=kind, version=version, rows=rows)  # type: ignore[arg-type]
    errs, _warns = validate_document_with_warnings(doc)
    if errs:
        raise SchemaFormatError(errs)
    return doc


def document_to_json_dict(doc: SchemaDocument, comment: Optional[str] = None) -> dict:
    """SchemaDocument → 可 json.dump 的 dict（数字列用 number）。"""
    keys = doc.columns()
    fields: List[dict] = []
    for row in doc.rows:
        obj: Dict[str, Any] = {}
        for key in keys:
            raw = row.get(key, "")
            if key in INT_KEYS:
                try:
                    obj[key] = int(str(raw).strip())
                except ValueError:
                    obj[key] = raw
            else:
                obj[key] = str(raw)
        fields.append(obj)
    out: Dict[str, Any] = {
        "version": int(doc.version),
        "kind": doc.kind,
    }
    if comment:
        out["comment"] = comment
    out["fields"] = fields
    return out


def dump_json(doc: SchemaDocument, comment: Optional[str] = None, indent: int = 2) -> str:
    errs, _ = validate_document_with_warnings(doc)
    if errs:
        raise SchemaFormatError(errs)
    payload = document_to_json_dict(doc, comment=comment)
    return json.dumps(payload, ensure_ascii=False, indent=indent) + "\n"


def load_json_file(path: str) -> SchemaDocument:
    with open(path, "r", encoding="utf-8") as f:
        doc = parse_json_text(f.read())
    doc.path = path
    return doc


def save_json_file(doc: SchemaDocument, path: str, comment: Optional[str] = None) -> None:
    text = dump_json(doc, comment=comment)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    doc.path = path


def is_json_schema_path(path: str) -> bool:
    lower = path.replace("\\", "/").lower()
    return lower.endswith(".gmam.json") or lower.endswith(".json")
