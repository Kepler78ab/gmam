# GMAM v0.0.4 计划包 — Schema 文件化（JSON）

> 状态：**已结束**（S0–S4 已实现；棒材 txt→json **由人工另做**，不纳入本版交付）  
> 目标：人机共用的 **JSON schema 文件**；生成器可读写；`module_gmam` 可按 **exe 旁路径** 加载为 `QVector<FieldDetail>`；自测改为读文件。

| 文档 | 说明 |
|------|------|
| [设计说明.md](./设计说明.md) | JSON 约定、双端职责、路径规则、分阶段与风险 |
| [计划清单.md](./计划清单.md) | 分阶段勾选（审查通过后按阶段执行） |
| [变更记录.md](./变更记录.md) | 实现后填写 |

相关现有文档：

- 文本格式（人读）：[`src_gmam_schema_gen_py/docs/文件格式说明.md`](../../../src_gmam_schema_gen_py/docs/文件格式说明.md)
- 模块调用：[`../使用说明.md`](../使用说明.md)
- 生成器版本规划：[`src_gmam_schema_gen_py/docs/版本规划.md`](../../../src_gmam_schema_gen_py/docs/版本规划.md)

---

## 一句话

`.gmam.txt` 继续适合人手改；程序侧统一用 **`.gmam.json`**。Python 工具编辑/存盘 JSON；C++ 只负责 **读 JSON → schema**，路径相对 **可执行文件目录**，不相对 cwd。
