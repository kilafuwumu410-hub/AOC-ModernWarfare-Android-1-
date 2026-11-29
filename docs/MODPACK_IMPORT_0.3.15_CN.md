# 0.3.15 候选测试包导入说明

## 包结构

候选 ZIP 按 BepInEx Android Launcher 的 modpack 形式组织：

```
AOC_ModernWarfare_0.3.15/
  modpack.json
  README_CN.txt
  plugins/
    AOC.ModernWarfare.HostProbe.dll
    AOC.ModernWarfare.Core.dll
    libaoc_readonly_runtime.so
```

清单含 `name`、`packageName`、`createdAt`、`modCount` 等字段；`plugins/` 放两个 managed DLL 和紧邻 HostProbe 的 native sidecar。Launcher 的 mod list 只按 DLL 计数，native SO 是同目录的运行时依赖，不算一个普通 mod。

## 重要兼容性说明

本次 HostProbe DLL 是通过 CI 对一个固定提交的公开 NextBep Android BepInEx 源码构建的候选程序集。候选上游编译过程中使用了临时的 detour-provider API 适配补丁。此候选框架未证明与设备上的 BepInEx Android Launcher `v1.0.0-ci.2` 具有完全相同的程序集 ABI、Il2CppInterop 版本和运行时加载行为。

因此此 ZIP 是**候选兼容性测试包**，不是正式 release，不应标记为实机兼容。HostProbe 的诊断面板通过反射解析目标 APK 中存在的 UnityEngine.GUI API，不要求在 CI 中提供 UnityEngine.IMGUIModule 编译引用。

## 0.3.15 原生库加载修复\n\n0.3.14 的设备截图确认插件与 Unity Update 正常，但原生 sidecar 从 Launcher 插件共享存储目录直接加载失败。0.3.15 改为通过 Unity AndroidJava bridge 获取 app-private code cache（getCodeCacheDir，失败时 getCacheDir），复制 .so 并校验 SHA-256，再从私有绝对路径加载；不再从共享存储直接 dlopen。\n\n## 运行时行为边界

- HostProbe 仅尝试记录插件加载、Unity Update 线程和只读 IL2CPP 初始化。
- 成功后周期性尝试读取 GameData 的 Nation/War 参战信息和 TroopManager 视觉计数。
- 当前不会调用游戏玩法方法，也不会写入 Nation/War/Map，不会自动下达 AI 命令。
- 参战国家身份与游戏的视觉单位数不是每国实际士兵人数。
- 包围圈损耗、兵力模型和 AI 决策目前仍为独立 Core 模拟逻辑，尚未接入游戏状态写入或 HUD。

## 首次设备验收

导入前保留当前可用模组包。首次运行若游戏无法启动、BepInEx 报程序集加载错误或出现崩溃，应立即停用此候选包，恢复原模组包。验收目标只看日志标记：

1. `PLUGIN_LOAD`
2. `UNITY_UPDATE_FIRST`
3. `READONLY_RUNTIME_READY`
4. `[AOC-MW-LIVE-SNAPSHOT]`

只有前三项连续出现，才算 HostProbe/sidecar 基本加载成功；有 live snapshot 才算读取路径进入游戏场景。没有这些设备日志，不得称为实机通过。
