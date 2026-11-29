# AOC Modern Warfare 0.3.14 — 游戏内诊断候选版

## 版本变化

本版在 0.3.13 候选只读探针基础上加入游戏内诊断面板，解决目标 Launcher 没有日志查看入口时无法直接确认 HostProbe 运行阶段的问题。

- BepInEx 插件版本：`0.3.14.0`
- Native bridge build identity：`AOCMW-0.3.14;abi=1`
- 目标游戏：`com.JoySparkGames.AgesofConflict` / 4.5.2
- Unity：`6000.3.8f1`
- Android：ARM64-v8a
- 用户报告的目标 Launcher：`v1.0.0-ci.2`
- 候选 BepInEx 编译参考来自固定公开 NextBep 源码提交，并非用户设备上 Launcher 的原始程序集，因此还不能保证完全 ABI 兼容。

## 新增游戏内诊断面板

HostProbe 的 Unity `OnGUI` 面板显示：

- 插件组件是否运行。
- Unity Update 是否进入。
- 只读运行时状态（等待、初始化失败或 READONLY_RUNTIME_READY）。
- 帧数和 Update 次数。
- 最近一次 native 初始化错误。

为了避免编译依赖包缺失 IMGUI 模块，本版通过反射解析 Unity GUI API：先检查已加载程序集，再尝试载入 `UnityEngine.IMGUIModule`，最后反射调用 `UnityEngine.GUI.Box` 和 `UnityEngine.GUI.Label`。若运行时 GUI 模块不可用，会记录 `IMGUI_API_UNAVAILABLE` 或 `IMGUI_DRAW_FAILED`，不会因此修改游戏状态。

### 目标 APK 的 IMGUI 模块核验

本轮重新检查了目标 APK `Ages-of-Conflict-v4.5.2-unlocked-apkvision.apk` 的 IL2CPP metadata v39：

- APK SHA-256：`ac46caad386c762ebc19e21f2fec7353eecd921fe1ee34ef5c29541eba66cf76`
- global-metadata.dat SHA-256：`af9eaafe316602b7923743a0b2af0bddf68a964aab9b55ecd4c4e8f8ec5c0a54`
- metadata image 明确包含 `UnityEngine.IMGUIModule.dll`，该 image 有 53 个类型。
- 同一 image 包含 `UnityEngine.GUI` 类型，metadata 中有 `Box` 两个重载和 `Label` 两个重载。

该核验确认目标游戏的 metadata 包含所需 Unity GUI 类型与方法名；它不等于已在手机运行时成功反射调用，实际可用性仍需设备面板验证。详细记录见 `UNITY_IMGUI_MODULE_AUDIT_0.3.14.json`。

## 0.3.14 GitHub Actions 完整构建结果

<badge>注意：以下是 CI 构建验证，不是设备实测。</badge>

- Core .NET 10 Release 编译：成功。
- Core 行为测试：9/9 通过。
- Native C++17 syntax checks：通过。
- Frontline source-contract：7/7。
- Runtime source-contract（含反射式面板、版本标记）：通过。
- 固定 NextBep 候选框架构建：成功。
- HostProbe 候选 DLL 编译：成功。
- Android NDK r27c ARM64 三个 native 库构建：成功。
- 所有 PT_LOAD 段均按 `0x4000`（16 KiB）对齐。
- 18 个 managed P/Invoke EntryPoint 与 native 只读 runtime exports 匹配。
- 候选整合包打包：成功。

完整 CI：  
`https://github.com/kilafuwumu410-hub/AOC-ModernWarfare-Android-1-/actions/runs/46235092751`

## 候选包内容与校验

文件：`AOC_ModernWarfare_0.3.14_Candidate_Modpack.zip`

- ZIP CRC：PASS。
- `modpack.json`：可解析。
- `modCount=2`，对应两个托管 DLL。
- `plugins/AOC.ModernWarfare.HostProbe.dll`
- `plugins/AOC.ModernWarfare.Core.dll`
- `plugins/libaoc_readonly_runtime.so`
- 内含 README_CN.txt。
- ZIP SHA-256：`d4cd6d4565e1bec52573355840607c3c42bbdb9221d05376ceef4fd6de8c35c2`

包结构采用单一顶层目录 `AOC_ModernWarfare_0.3.14/`。Launcher 的导入代码会在唯一顶层目录中递归查找 `modpack.json`，并将 metadata 所在目录作为整合包内容根目录。

native sidecar 单独抽检：
- ELF64 / AArch64。
- 所有 PT_LOAD 均为 `0x4000` 对齐。
- build identity 为 `AOCMW-0.3.14;abi=1`，与 managed bridge 所需前缀一致。

## 已知兼容性边界（仍未通过设备验证）

1. HostProbe 使用公开 NextBep 候选框架程序集编译，不代表它与用户设备 Launcher `v1.0.0-ci.2` 完全相同。
2. 用户手机尚未导入/运行 0.3.14，因此没有真实的 `PLUGIN_LOAD`、`UNITY_UPDATE_FIRST`、`READONLY_RUNTIME_READY` 或 live snapshot 屏幕证据。
3. 游戏国家/战争对象的实时读取还未在手机运行时验证。TroopManager 的视觉单位数不是各国实际士兵人数。
4. 包围圈损耗、战损和 AI 态势仍是 Core 模拟层；尚未接入游戏状态写入或 HUD。
5. Runtime 仍保持只读 fail-closed；不调用玩法方法，不写入 Nation / War / Map，不自动下达 AI 命令。

## 设备测试步骤

1. 在 BepInEx Launcher 导入 `AOC_ModernWarfare_0.3.14_Candidate_Modpack.zip`。
2. 保留旧包，先启用 0.3.14 候选包。
3. 启动游戏，等待进入主菜单。
4. 观察屏幕上方的 `AOC Modern Warfare 0.3.14 — DIAGNOSTICS` 面板。
5. 截图发回，以确认插件组件、Unity Update、Runtime 状态和最近初始化错误。

状态解释：
- `UNITY_UPDATE_OK`：组件已经进入 Unity Update。
- `READONLY_RUNTIME_READY`：native bridge 初始化成功并标记 Unity 主线程。
- `RUNTIME_INIT_FAILED`：面板显示最近一次失败原因。
- `IMGUI_API_UNAVAILABLE`：运行时未找到 IMGUI API，面板无法绘制。
- 面板完全不出现：优先怀疑插件未加载、组件未挂载或 Unity GUI 回调未运行。

**面板出现不等于 GameData / Nation / War 快照成功。** 需要继续观察 Runtime 状态和后续快照；若游戏异常退出，立即停用候选包并恢复原有模组包。
