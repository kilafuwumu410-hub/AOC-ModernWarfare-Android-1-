# AOC Modern Warfare 0.3.13 状态

## 本轮已导入到 GitHub 分支的源码

分支：`integration/aocmw-0.3.12`  
PR：[#1 — AOC Modern Warfare 0.3.13 core/runtime source import](https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/pull/1)

### Core 逻辑与运行时层

- Core 项目配置与领域模型。
- 多国前线参战方兵力汇总、预备役调动、补充和战损模拟。
- 领土邻接图包围圈识别与孤立部队损耗模型。
- 运行时类型/字段/方法 schema 检查与静态根候选发现。
- IL2CPP 元数据 inventory、只读 P/Invoke bridge、GC handle 包装。
- Nation / War / Map 只读适配器。
- GameData 与 TroopManager 快照读取器。
- 前线作战态势、实时快照协调和 Unity 主线程 dispatcher。
- 原生只读运行时 ABI 头文件与 C++ 实现。

### HostProbe / Native 层

- BepInEx HostProbe 项目、插件入口与 Unity `Update` 诊断组件。
- native sidecar 动态库解析器、日志轮转与路径脱敏。
- IL2CPP 导出符号探针。
- Unity 主线程任务队列。
- Android CMake ARM64 目标，带 16 KiB 最大/常规页对齐、RELRO 和立即绑定选项。

## 已完成的自动验证

### GitHub Actions（最新已验证提交）

- Core `.NET 10` Release 编译：通过。
- `native/aoc_readonly_runtime.cpp` C++17 syntax-only：通过。
- `native/aoc_il2cpp_probe.cpp` C++17 syntax-only：通过。
- `native/unity/aoc_unity_main_thread.cpp` C++17 syntax-only：通过。
- 前线逻辑静态合同：7/7。
- Host/Native runtime source contract：通过。

### 0.3.13 原始源码包中的本地回归

在本次导入前，对上传的完整 0.3.13 ZIP 原始源码执行：

- native read-only runtime mock：42/42。
- IL2CPP probe mock：7/7。
- Zygisk loader mock：18/18。
- Zygisk ABI / C++ syntax harness：11/11。
- Unity main-thread dispatcher host test：通过。
- Runtime binding gate、metadata schema、线程生命周期、live data discovery、bootstrap、release hardening 等脚本验证：全部通过。

**重要范围说明：** 上述 42/42、7/7、18/18 是上传的原始 ZIP 源码包测试结果，不是 GitHub 当前分支重建版 native 文件的同一套 mock 回归结果。GitHub 分支当前执行的是 .NET Core 编译、C++ syntax-only 和 source-contract 检查。

## APK 原生合同审计

对目标 APK 中的 `libil2cpp.so` 记录的审计结果：

- ELF64 / AArch64 shared object。
- 4 个 PT_LOAD 段按 16 KiB 对齐。
- 只读 runtime 需要的 42 个 IL2CPP 导出符号：42/42。
- 该审计只验证 APK 库的 ELF/导出符号，不验证 native sidecar 是否已加载到游戏进程。

## 尚未完成（不能标记为已构建/已实机）

1. HostProbe 项目依赖与你实际安装的 BepInEx Android Launcher `v1.0.0-ci.2` 匹配的 `BepInEx.Core.dll`、`BepInEx.Unity.IL2CPP.dll`、`Il2CppInterop.Runtime.dll` 和 `UnityEngine.CoreModule.dll`。这些引用当前没有放入 CI，HostProbe 尚未完成真实 Launcher 参考程序集编译。
2. 当前本地环境没有 .NET 10 SDK、Android NDK r27c+ 和 Launcher 引用程序集；GitHub CI 只编译 game-independent Core 和执行 native syntax checks。
3. 尚未生成可安装的 `AOC.ModernWarfare.HostProbe.dll`、`AOC.ModernWarfare.Core.dll` 对应 launcher-ready 发布包及 Android ARM64 `libaoc_readonly_runtime.so`。
4. 尚无目标手机上的 `PLUGIN_LOAD`、`UNITY_UPDATE_FIRST`、`READONLY_RUNTIME_READY` 或 `[AOC-MW-LIVE-SNAPSHOT]` 日志。
5. Nation / War 真实对象、参战名单、TroopManager 视觉单位数量仍未在游戏进程中得到实测快照。视觉单位计数不等同于真实士兵兵力。

## 下一道验收门槛

先获得精确 Launcher 引用程序集并完成 HostProbe 编译；再用 Android NDK 交叉编译 ARM64 sidecar、校验 ELF 页对齐和符号；最后在手机上通过 BepInEx 验证插件加载、Unity 主线程与只读 live snapshot。通过这些门槛之前，不启用任何游戏状态写入或 AI 自动操作。
