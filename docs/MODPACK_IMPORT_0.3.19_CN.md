# 0.3.19 MANAGED BASELINE 导入与验收

## 包含内容

```
AOC_ModernWarfare_0.3.19/
  modpack.json
  README_CN.txt
  plugins/
    AOC.ModernWarfare.HostProbe.dll
```

整合包只包含一个托管插件 DLL，不含 Core.dll、任何 .so / .dylib，也不加载 IL2CPP 原生桥。

## 导入步骤

1. 保留 0.3.18 SAFE MODE 作为回退版本。
2. 禁用旧版 AOC Modern Warfare 0.3.14–0.3.18，避免同一 GUID 的插件重复加载。
3. 导入 0.3.19 MANAGED BASELINE。
4. 只启用 0.3.19。
5. 启动游戏，确认进入主菜单并看到诊断面板。

## 预期面板

标题：`AOC Modern Warfare 0.3.19 — MANAGED BASELINE`

- Plugin component: ACTIVE
- Unity Update: OK
- Runtime: `MANAGED_ONLY_NATIVE_DISABLED`
- Native loader: OFF
- IL2CPP: untouched

## 验收要求

不能只凭“进入主菜单”就称为稳定。请在游戏内保持运行至少 10 分钟，确认帧数与 Update 计数持续增长；再进入一次游戏、返回主菜单，并完整重启游戏两次。整个过程无闪退、无插件失活，才通过托管启动稳定性验收。

## 失败时

禁用 0.3.19，恢复 0.3.18 SAFE MODE 或原版游戏。不要清理 BepInEx 或 .NET 缓存。记录崩溃发生阶段和面板状态。

## 下一阶段边界

只有 0.3.19 通过上述实机验收，才会发布另一份手动/延迟原生加载诊断包。0.3.19 本身永远保持无原生加载。
