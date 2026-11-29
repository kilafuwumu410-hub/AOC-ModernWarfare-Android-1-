# AOC Modern Warfare 0.3.17 候选测试包导入说明

## 包结构

```
AOC_ModernWarfare_0.3.17/
  modpack.json
  README_CN.txt
  plugins/
    AOC.ModernWarfare.HostProbe.dll
    AOC.ModernWarfare.Core.dll
    libaoc_readonly_runtime.so
```

## 本版修复

0.3.14/0.3.15 的实机测试已确认插件和 Unity Update 正常运行，但原生初始化被 JNI 目录查询卡住。0.3.17 删除 AndroidJavaObject.Call<T> 反射查找，改用 Unity 的 Application.temporaryCachePath 获取应用缓存路径。程序要求它位于 `/data/` 下，且匹配游戏包名；随后进行写入探测、复制 sidecar 并校验 SHA-256。它不会回退到共享存储路径。

## 导入前

- 关闭旧的 AOC Modern Warfare 候选包。
- 保留 0.3.14/0.3.15/0.3.16 包作为回退，不必删除。
- 导入 0.3.17 ZIP 并只启用一个 AOC Modern Warfare 版本，避免同 GUID 重复加载。

## 运行时行为

诊断面板仍然只报告：
- 插件和 Unity Update 状态。
- Native 只读运行时是否初始化成功。
- 帧数、Update 次数和最近错误。

它不会改写游戏国家、战争、地图，不会自动操作 AI。包围圈损耗和现代战线仍属尚未接入游戏状态的 Core 模拟层。

## 验收目标

- 首先确认面板标题为 `AOC Modern Warfare 0.3.17 — DIAGNOSTICS`。
- 确认状态达到 `READONLY_RUNTIME_READY`。
- 再检查是否出现 `[AOC-MW-LIVE-SNAPSHOT]` 及 GameData/TroopManager 读取状态。

`READONLY_RUNTIME_READY` 不等于 Nation/War 已成功快照；需要继续检查实际 snapshot 输出。若显示失败，把完整面板截图发回，不要清除 BepInEx 文件或 .NET 数据。


## CI 验证结果

- GitHub Actions run #46238391057：四个 jobs 全部成功。
- Core 行为测试：9/9。
- HostProbe 候选编译：通过。
- Android NDK r27c ARM64 库：构建通过，所有 LOAD 段 16 KiB 对齐。
- 候选 ZIP：CRC PASS，清单有效，文件齐全。
- ZIP SHA-256：`caa65820f34c3aca9058e415751a9a3046069d043135ab9e167c13f22e955ad5`

这些是 CI/文件验证结果，不代表手机已通过 native 加载测试。
