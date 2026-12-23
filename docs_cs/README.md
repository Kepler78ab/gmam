# docs_cs — C# 模块文档总索引

> 命名与目录规范：`.cursor/rules/docs-cs-naming.mdc`  
> 格式：`{说明|分析|方案|交接}_{序号}_{主题}.md`  
> 编译约定：`.cursor/rules/gmam-cs-msbuild.mdc`（PATH 上直接 `msbuild`）

## 目录结构

```text
docs_cs/
  README.md
  module_gmam/
    0.1/          # 组报模块（已有实现）
  module_tcp/
    0.1/          # TCP 客户端复刻（方案审查中）
```

根目录**只保留本索引**；模块正文一律放在 `docs_cs/<module>/<version>/`。

## 模块入口

| 模块 | 版本 | 索引 | 代码 |
|------|------|------|------|
| module.gmam | [0.1](./module_gmam/0.1/README.md) | 使用说明 / 方案 / 计划 | `src_gmam_cs/module.gmam/` |
| module.tcp | [0.1](./module_tcp/0.1/README.md) | 使用说明 / 分析 / 方案 | `src_gmam_cs/module.tcp/` |

## 快速链接

- GMAM 使用：[module_gmam/0.1/说明_01_使用说明.md](./module_gmam/0.1/说明_01_使用说明.md)  
- TCP 复刻方案：[module_tcp/0.1/方案_01_复刻方案.md](./module_tcp/0.1/方案_01_复刻方案.md)  
- TCP 确认清单：[module_tcp/0.1/方案_02_计划清单.md](./module_tcp/0.1/方案_02_计划清单.md)  
