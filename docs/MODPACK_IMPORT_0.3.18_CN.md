# AOC Modern Warfare 0.3.18 SAFE MODE 候选包导入说明

## 这版的目的

0.3.17 在手机主菜单出现前闪退；禁用 MOD 后，原版游戏可以正常进入。因此 0.3.18 不是继续尝试加载原生库，而是先隔离原生初始化，验证托管插件本身能否稳定启动。

## 整合包内容

```
AOC_ModernWarfare_0.3.18/
  modpack.json
  README_CN.txt
  plugins/
    AOC.ModernWarfare.HostProbe.dll
    AOC.ModernWarfare.Core.dll
```

**此版本不包含任何 .so 原生共享库。** 打包脚本会检查并拒绝意外的 .so / .dylib 文件。

## 导入与启用

1. 在 Launcher 中先禁用旧版 AOC Modern Warfare 0.3.14–0.3.17。
2. 不需要卸载游戏，也不要清理 BepInEx 文件或 .NET 数据。
3. 导入 0.3.18 SAFE MODE ZIP。
4. 只启用 0.3.18，避免同一插件 GUID 的多个版本同时运行。
5. 启动游戏并等待进入主菜单。

## 预期诊断面板

标题：`AOC Modern Warfare 0.3.18 — SAFE MODE`

预期状态：
- Plugin component: ACTIVE
- Unity Update: OK
- Runtime: `SAFE_MODE_NATIVE_DISABLED`

本版刻意跳过 native sidecar、libil2cpp 和实时快照。它只验证托管插件能否在不触碰原生初始化的情况下稳定运行。

## 失败处理

若游戏再次在主菜单前闪退：
- 禁用 0.3.18，恢复原版启动。
- 保留崩溃现象和发生阶段截图。
- 不要清除 BepInEx / .NET 缓存。

若成功进入主菜单，请截取诊断面板。只有确认这版稳定后，才会制作单独的 delayed native-loader 诊断版。

## 功能范围说明

0.3.18 SAFE MODE 不是动态兵力 MOD 的完整版本。它不会读取 Nation/War 实时数据、不会显示真正兵力、不会修改地图，也不会执行 AI 命令。包围圈、战损和 AI 当前仍是 Core 模拟逻辑。
