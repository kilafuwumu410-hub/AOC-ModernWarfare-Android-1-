# AOC Modern Warfare 0.3.13 状态

## 本轮已导入到 GitHub 分支的源码

分支：`integration/aocmw-0.3.12`  
PR：[#1 — AOC Modern Warfare 0.3.13 Core and read-only runtime integration](https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/pull/1)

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
- Android ARM64 NDK 构建目标，包含 16 KiB 最大/常规页对齐、RELRO 和立即绑定选项。
- 该构建目标是 no-root 路径，不包含 Magisk/Zygisk loader。

## 已完成的自动验证

### GitHub Actions Core / 行为测试

- Core `.NET 10` Release 编译：通过。
- Core 行为测试：**9/9** 通过。
- C++17 syntax checks（只读 runtime / APK probe / Unity dispatcher）：通过。
- 前线逻辑静态合同：7/7。
- Host/Native runtime source-contract 检查：通过。

Core 行为测试覆盖：多国前线兵力汇总、双方预备役分池、供应线连通区域不误判为包围圈、孤立敌占边界包围区检测、敌方邻接国识别、封闭口袋损耗、开放口袋不损耗、局部优势下攻击态势、兵力与补给不足时重组态势。

### GitHub Actions HostProbe 候选编译

- 固定公开 NextBep Android BepInEx 源码提交 `9d35aae70b48b4f014202d80569e550e37d13e49`，构建候选框架参考程序集。
- 候选 checkout 仅在 CI 临时应用 detour-provider 方法签名适配，未改写仓库内用户 MOD 源码。
- 补齐 `Il2Cppmscorlib.dll` 引用后，`AOC.ModernWarfare.HostProbe.csproj` Release 编译成功。
- HostProbe 与 Core DLL 已上传为 CI artifact：`aoc-modern-warfare-0.3.13-hostprobe-candidate`。

**兼容性界限：** 这是一个针对公开 NextBep 候选框架编译通过的 DLL，不等于已经用设备安装的 BepInEx Android Launcher `v1.0.0-ci.2` 的原始程序集编译。用户设备上的确切 BepInEx / Il2CppInterop API 版本仍未核验，不能据此宣称设备兼容。

### GitHub Actions Android ARM64 NDK 构建

使用 Android NDK r27c（27.2.12479018）在 GitHub runner 上完成三个 ARM64 shared libraries 构建：

- `libaoc_readonly_runtime.so`
- `libaoc_il2cpp_probe.so`
- `libaoc_unity_main_thread.so`

构建后的 artifact 已下载并复核：

- 三个文件均为 ELF64 / AArch64。
- 每个 ELF 的所有 PT_LOAD segment 均为 `0x4000`（16 KiB）对齐。
- 只读 runtime 导出了 managed bridge 所需 18 个 `aoc_rt_*` ABI 函数；与 Core 的 18 个 DllImport EntryPoint 逐项核对，18/18 匹配。
- CI artifact 名称：`aoc-modern-warfare-0.3.13-arm64-native-ci`（临时保留 7 天）。

这证明 Android ARM64 native 部分已经实际交叉编译并完成 ELF/导出符号核验。

### 候选 modpack 打包

- 已将 HostProbe/Core 候选 DLL 与 `libaoc_readonly_runtime.so` 组装为 `AOC_ModernWarfare_0.3.13_Candidate_Modpack.zip`。
- ZIP 具有 `modpack.json` 和 `plugins/` 层级，CRC 检查成功。
- 包含的 sidecar 再次核验为 ELF64/AArch64，所有 LOAD 段均为 `0x4000` 对齐。
- 此 ZIP 是候选兼容性测试包，不是已在设备上验证的发行包。

### 0.3.13 原始源码包中的本地回归

在导入前，对用户上传的完整 0.3.13 ZIP 原始源码执行：

- native read-only runtime mock：42/42。
- IL2CPP probe mock：7/7。
- Zygisk loader mock：18/18。
- Zygisk ABI / C++ syntax harness：11/11。
- Unity main-thread dispatcher host test：通过。
- Runtime binding gate、metadata schema、线程生命周期、live data discovery、bootstrap、release hardening 等脚本验证：全部通过。

**范围说明：** 上述 42/42、7/7、18/18 是上传的原始 ZIP 源码包测试结果，不是 GitHub 当前重建分支副本执行的同一套完整 mock 回归。当前分支最新 CI 的验证项目是 Core build/behavior、C++ syntax 和 NDK ARM64 build/ELF check。

## APK 原生合同审计

对目标 APK 中的 `libil2cpp.so` 记录的审计结果：

- ELF64 / AArch64 shared object。
- 4 个 PT_LOAD 段按 16 KiB 对齐。
- 只读 runtime 需要的 42 个 IL2CPP 导出符号：42/42。
- 该审计只验证 APK 库的 ELF/导出符号，不验证 MOD sidecar 已加载到游戏进程。

## 尚未完成（不能标记为设备兼容/实机通过）

1. HostProbe 已用公开 NextBep 候选框架编译成功，但尚未用设备实际安装的 BepInEx Android Launcher `v1.0.0-ci.2` 的原始程序集编译或验证。该版本的 `BepInEx.Core.dll`、`BepInEx.Unity.IL2CPP.dll`、`Il2CppInterop.Runtime.dll`、`UnityEngine.CoreModule.dll` 和 Il2Cppmscorlib 运行时配套关系仍待确认。
2. 已生成候选 modpack ZIP，但它尚未在用户手机的 Launcher 中导入、激活或运行。
3. 尚无目标手机上的 `PLUGIN_LOAD`、`UNITY_UPDATE_FIRST`、`READONLY_RUNTIME_READY` 或 `[AOC-MW-LIVE-SNAPSHOT]` 日志。
4. Nation / War 实际对象、参战名单和 TroopManager 视觉单位数量仍未在游戏进程中得到设备端实测快照。
5. 游戏中尚未确认存在可直接读取的每国实际士兵人数。本版读取到参战方身份，并将 TroopManager 视觉计数与人力模型分开；`combatEfficiency` 也只作为原始数值，不冒充士兵总数。
6. 包围圈地图图算法、兵力损耗和 AI 决策模型仍是 Core 模拟层，尚未连接到游戏地图状态写入或 HUD。当前 runtime binding gate 仍禁止游戏方法调用和游戏状态写入。

## 下一道验收门槛

下一步是将候选 ZIP 导入用户实际 Launcher，验证插件加载和日志。如果出现程序集绑定或初始化错误，必须换成 v1.0.0-ci.2 对应引用程序集重新编译；若通过，再验证 Unity 主线程标记和只读 live snapshot。只有取得设备日志后才考虑接 HUD。游戏状态写入和 AI 自动操作在该验证之前保持关闭。
