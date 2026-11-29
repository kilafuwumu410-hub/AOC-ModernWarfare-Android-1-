# AOC Modern Warfare 0.3.14 — 游戏内诊断候选版

## 版本变化

本版在 0.3.13 候选只读探针基础上加入游戏内诊断面板，目标是在 Launcher 没有日志查看入口时，直接从游戏画面显示加载阶段。

- BepInEx 插件版本：`0.3.14.0`
- Native bridge build identity：`AOCMW-0.3.14;abi=1`
- 目标游戏：`com.JoySparkGames.AgesofConflict` / 4.5.2
- Unity：`6000.3.8f1`
- Android：ARM64-v8a
- 目标 Launcher：用户报告的 `v1.0.0-ci.2`，但候选构建使用固定公开 NextBep 框架源构建，尚未证明 ABI 完全相同。

## 新增游戏内诊断面板

HostProbe 的 Unity `OnGUI` 面板显示：

- 插件组件是否已运行。
- Unity Update 是否进入。
- 只读运行时状态（等待、初始化失败或 READONLY_RUNTIME_READY）。
- 帧数和 Update 次数。
- 最近一次 native 初始化错误。

面板是只读诊断，不修改 Nation、War、Map，也不执行国家 AI 命令。

## 本版构建修正

首次 0.3.14 HostProbe 编译发现缺少 `UnityEngine.IMGUIModule.dll` 引用，导致 `GUI` 符号未解析。已在 HostProbe 项目增加该引用，并在 CI 中从锁定的 IL2CPP reference-libs 缓存定位与暂存此程序集；source-contract validator 也加入面板、引用和版本标识检查。

## 已验证的基础能力

0.3.13 的基础构建路径曾经通过 GitHub Actions：
- Core .NET 10 Release 编译。
- Core 行为测试 9/9。
- Android NDK r27c ARM64 native 构建。
- 3 个 native 库 ELF64/AArch64 与 16 KiB LOAD 对齐检查。
- 18 个 managed/native ABI 导出匹配。
- HostProbe 候选 DLL 编译及候选 modpack 打包。

0.3.14 正在重新跑完整 CI；只有最新 0.3.14 的 Core、HostProbe、NDK 和打包 jobs 全部成功，才可使用新版包。

## 已知兼容性边界

- Candidate HostProbe 是针对固定公开 NextBep BepInEx 框架源码构建的候选产物；不能据此保证它和手机上的 Launcher `v1.0.0-ci.2` 完全兼容。
- Android NDK sidecar 是 ARM64 编译产物，不等同于手机运行成功。
- 尚无目标手机日志证明插件加载、Unity Update、native 运行时初始化或 live snapshot 成功。
- Nation / War 参战方快照与 TroopManager 视觉单位计数不是每国真实士兵人数。
- 包围圈损耗、战损和 AI 态势仍是 Core 模拟层；尚未连接到游戏状态写入或 HUD。
- Runtime 仍保持只读 fail-closed；不调用玩法方法、不写入游戏状态。

## 设备测试方法

导入 0.3.14 candidate modpack 后进入游戏。若 HostProbe 和 Unity 组件加载，画面应出现 `AOC Modern Warfare 0.3.14 — DIAGNOSTICS` 面板。读取面板上的 Runtime 状态：

- `UNITY_UPDATE_OK`：插件组件已进入 Unity Update。
- `READONLY_RUNTIME_READY`：Native bridge 初始化成功并标记主线程。
- `RUNTIME_INIT_FAILED`：面板会显示最近一次初始化错误。
- 面板完全不出现：优先怀疑 HostProbe 未加载、Unity 组件未挂载，或 UI 模块回调未运行。

不要把面板出现等同于 Nation/War 快照成功；还需看到日志/快照状态。首次测试只启用只读探针。如果游戏异常退出，停用候选包并恢复原有包。
