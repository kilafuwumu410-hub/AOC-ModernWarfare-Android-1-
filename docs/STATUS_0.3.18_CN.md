# AOC Modern Warfare 0.3.18 SAFE MODE 状态

## 设备证据

用户确认：
- 启用 0.3.17 后，游戏在主菜单出现前闪退。
- 禁用 MOD 后，原版游戏能够正常进入主菜单。

这把问题范围缩小到 MOD 启动链路，但还不能仅凭此确认具体是原生库加载、JNI、运行时初始化还是其他启动副作用。

## 0.3.18 安全隔离

- HostProbe 版本：`0.3.18.0`。
- 保留托管 BepInEx 插件和 Unity 诊断面板。
- Unity `Update` 不调用 `TryInitializeLiveRuntime`。
- 不调用 `AocNativeLibraryBootstrap.Configure`。
- 不复制、不校验、不加载 `libaoc_readonly_runtime.so`。
- 不获取 `libil2cpp.so`。
- 不创建 live snapshot coordinator，不执行实时快照。
- 面板显示 `SAFE_MODE_NATIVE_DISABLED`。
- 0.3.18 ZIP 只包含 HostProbe.dll 和 Core.dll，**不包含任何 .so**。

注意：Native bootstrap 的 C# 源码和原生库构建目标仍保留在仓库以供后续研究，但从 0.3.18 的活动 Update 路径不可达，且 safe-mode ZIP 不带 native sidecar。

## 0.3.18 CI 调整

上一轮代码任务成功，但检查中暴露了发布一致性问题：工作流/打包脚本仍然使用 0.3.17 文件名，并继续把原生 .so 放入 candidate ZIP。

本轮修正：
- HostProbe artifact 名称统一为 0.3.18。
- native CI artifact 名称统一为 0.3.18（仅保留作未来构建基线，不加入 safe-mode ZIP）。
- safe-mode packaging job 只依赖 HostProbe build，不再下载/传入 native artifact。
- packager 改为仅从 HostProbe artifact 提取 HostProbe.dll 和 Core.dll。
- manifest version 为 `0.3.18-safe-mode`。
- ZIP 校验要求不包含 .so / .dylib。
- runtime source-contract validator 检查 Update 方法中没有 native initialize、resolver configure 或 live snapshot 调用。

## 验收门槛

1. Core build / behavior tests 成功。
2. Runtime source-contract 对 0.3.18 SAFE MODE 通过。
3. HostProbe candidate DLL 成功编译。
4. Android ARM64 native build 可继续通过独立基线检查，但 native 文件不进入 safe-mode 包。
5. managed-only ZIP CRC、manifest 和无 .so 检查成功。
6. 用户实机确认可进入主菜单，面板显示 SAFE_MODE_NATIVE_DISABLED。

## 仍未完成

- 精确 BepInEx Android Launcher v1.0.0-ci.2 的程序集 ABI 兼容尚未独立确认。
- 0.3.18 还没有实机验收截图。
- 原生加载必须在安全模式验收后，另行通过延迟/手动诊断路径引入。
- Nation/War 实时快照、真实国家兵力、包围圈游戏内效果、AI 和 HUD 均未实机完成。

本版本是启动稳定性隔离测试，不是动态兵力系统正式版。
