# AOC Modern Warfare 0.3.12 状态记录

> 本文用于区分源码验证、工具链构建和真实设备验证。没有设备日志的项目不会标记为实机通过。

## 目标环境

- 游戏包名：`com.JoySparkGames.AgesofConflict`
- 已检查游戏版本：`4.5.2` / version code `111`
- Unity：`6000.3.8f1`
- 后端：IL2CPP
- ABI：Android `arm64-v8a`
- 目标加载器：BepInEx Android Launcher `v1.0.0-ci.2`

## 0.3.12 已完成的源码侧工作

- Native ABI 版本与 build identity 校验；拒绝不匹配的游戏包、游戏版本、Unity 版本、metadata 版本和 ABI。
- HostProbe 初始化顺序加固：先完成 native build identity 检查，再建立 snapshot coordinator，最后提交静态初始化状态。
- BepInEx 插件加载早期日志初始化。
- 插件文件日志脱敏、单行长度限制和日志轮转。
- Android ARM64 与 16 KiB page-size 构建配置及构建前预检脚本。
- 增加设备验收、验证记录和 live-build preflight 文档。

## 已完成的自动化验证

此前源码工作区记录的自动检查结果：

| 检查项 | 结果 |
|---|---:|
| Native read-only mock | 42/42 |
| IL2CPP probe mock | 7/7 |
| Host + two-stage bootstrap | 45/45 |
| Live data discovery | 21/21 |
| Frontline model | 7/7 |
| 0.3.12 release hardening | 12/12 |

这些结果仅代表源码工作区中的自动化检查，不等同于 Android 游戏实机运行结果。

## 当前构建阻塞

当前可用构建环境缺少以下组件，因此不能据此宣称已产出可安装插件：

- .NET 10 SDK
- Android NDK r27 或更高版本
- 与用户安装的 BepInEx Android Launcher 完全匹配的程序集引用

因此目前没有可确认的以下二进制产物：

- `AOC.ModernWarfare.HostProbe.dll`
- `AOC.ModernWarfare.Core.dll`
- Android ARM64 `libaoc_readonly_runtime.so`

## 真实设备验证状态

尚未获得目标手机上的以下证据：

- `READONLY_RUNTIME_READY`
- Nation / War live snapshot
- 真实前线兵力汇总结果
- 兵力显示与包围圈损耗的游戏内表现

在拿到这些证据前，动态兵力系统仍未标记为游戏实机接入完成。

## 接下来必须完成的顺序

1. 将完整 0.3.12 源码树导入本仓库，而不只保留项目说明。
2. 配齐并锁定匹配的 BepInEx / Il2CppInterop 引用。
3. 生成 HostProbe 与 Core 程序集，并构建 ARM64 native library。
4. 在目标 Launcher 中确认插件加载与 Unity 主线程回调。
5. 通过只读方式发现并验证 Nation / War 实例与集合。
6. 输出实时参战国家兵力快照，确认数据口径后再接入战线 UI。
7. 在真实设备上验证包围圈损耗与前线推进机制。

## 本分支说明

当前 `integration/aocmw-0.3.12` 分支用于恢复 GitHub 写入和建立项目文档入口。本次 README 与状态文档提交成功，但**完整源代码尚未随这次文档提交导入**；本分支也不是 modpack ZIP 或可安装 APK。
