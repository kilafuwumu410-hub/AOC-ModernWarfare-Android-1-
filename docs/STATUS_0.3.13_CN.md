# AOC Modern Warfare 0.3.13 状态

## 本版目标

使用目标 APK 内真实的 ARM64 `libil2cpp.so` 验证原生 API 合同，而不是只依赖 mock 库。

## 已由目标 APK 二进制验证的内容

- ELF 类型：ELF64 / AArch64 shared object。
- 四个 `PT_LOAD` 段均按 `0x4000`（16 KiB）对齐。
- 当前只读运行时通过 `dlsym` 需要的 42 个 IL2CPP API 符号全部导出：42/42，缺失 0。
- 目标库 SHA-256：`cad04cb0b944fd3dcba3909d0b0a94ac6af4660d6e2fdf7d623dd0d963ceea72`。
- ELF Build ID：`5faf4f40e70bb8bc213060970da7143f5902df89`。

本轮验证关闭的是目标 APK 的导出符号合同不确定性；它不证明 sidecar 已能在 Android 进程内加载，也不证明 C# 插件已针对用户安装的 Launcher 编译成功。

## 本分支已导入的真实源码

目前从 0.3.13 源码包中导入了纯领域模型和前线逻辑子集：

- Core 项目文件与领域模型
- 多国家前线兵力汇总
- 预备役动员、补充与战损模拟
- 基于领土邻接图的包围圈检测
- 前线战斗态势、战损与封闭口袋递增损耗
- 前线逻辑静态合同检查脚本

本分支的核心逻辑检查结果：7/7 通过。这是静态源码检查，不是 C# 编译，也不是游戏实机测试。

## 尚未完成的构建与运行时工作

- 当前环境缺少 .NET 10 SDK、Android NDK r27c+，以及与 BepInEx Android Launcher `v1.0.0-ci.2` 匹配的程序集引用。
- HostProbe、完整 Core 运行时适配器和 native sidecar 尚未全部导入本分支。
- 尚未生成可确认的 `HostProbe.dll`、`Core.dll`、Android ARM64 `libaoc_readonly_runtime.so` 或可导入 modpack。
- 尚无设备端 `PLUGIN_LOAD`、`UNITY_UPDATE_FIRST`、`READONLY_RUNTIME_READY` 和 `[AOC-MW-LIVE-SNAPSHOT]` 日志。
- Nation / War 实例发现、真实集合读取与 HUD 仍未完成实机验证。

## 设备验收门槛

在启用 HUD、游戏状态写入或 AI 修改之前，先取得只读探针的真实设备日志，确认插件加载、Unity 主线程回调、native API 初始化和 live snapshot 均成功。
