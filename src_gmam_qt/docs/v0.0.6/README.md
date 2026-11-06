# GMAM v0.0.6 计划包 — 帮助窗 / 文案 / 敏感列扩展

> 状态：✅ **已实现**（生成器侧）  
> 承接：[`../v0.0.5/`](../v0.0.5/) 任务 1（type 禁用）+ 任务 2（参数说明窗）

| 文档 | 说明 |
|------|------|
| [设计说明_审查.md](./设计说明_审查.md) | 关闭键、文案审查、overflow/missing 敏感列、列序 |
| [计划清单.md](./计划清单.md) | 定案表 + 实现勾选 |

## 实现摘要

1. **帮助窗**：去掉 `transient`，恢复系统边框与关闭钮；窗内「关闭」；关闭用 `destroy`。  
2. **文案**：区分 `Rounding::Truncate` / `OverflowPolicy::Truncate`；`help._version` L1 覆盖。  
3. **敏感列**：`overflow ≠ FillChar` → 禁用 `overflowFill`（与 type 禁用合成）。  
4. **列序**：UI / 样例 / 文档为 `missingPolicy` → `missingFill`（旧文件按表头名读，不受影响）。
