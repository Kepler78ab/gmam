# GMAM C#（net472）

对齐 Qt `module_gmam` 的组报核心。文档见 [`docs_cs/module_gmam/0.1/`](../docs_cs/module_gmam/0.1/README.md)。

## 目录

```text
src_gmam_cs/
  Gmam.sln
  module.gmam/     # 组报：命名空间 Gmam
  module.tcp/      # TCP 客户端：命名空间 ModuleTcp，门面 GmamTcpClient
  moduletest/      # 冒烟：gmam + tcp
```

命名空间扁平。模块间普通 `ProjectReference`（`module.tcp` 不依赖 `module.gmam`）。

## 编译与运行

```powershell
msbuild "src_gmam_cs\Gmam.sln" /restore /p:Configuration=Debug /p:Platform="Any CPU" /v:m
& "src_gmam_cs\moduletest\bin\Debug\net472\moduletest.exe"
```

- 使用说明：[说明_01_使用说明.md](../docs_cs/module_gmam/0.1/说明_01_使用说明.md)  
- MSBuild：`.cursor/rules/gmam-cs-msbuild.mdc`（PATH 中直接 `msbuild`）  
- 文档命名：`.cursor/rules/docs-cs-naming.mdc`  

