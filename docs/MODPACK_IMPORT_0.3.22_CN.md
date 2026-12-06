# 0.3.22 分阶段诊断包导入与测试说明

## 安装前

1. 确认 0.3.19 托管版 ZIP 已保存。
2. 在 BepInEx Launcher 中禁用所有旧 AOC Modern Warfare 版本，包括 0.3.19 和 0.3.21。
3. 导入 `AOC_ModernWarfare_0.3.22_StagedNativeDiagnostic_Modpack.zip`，只启用 0.3.22。

## 测试原则

**每次只点一次，观察面板状态后再决定下一步。** 不要连续快速点击，不要在同一轮测试中跳过阶段。

| 阶段 | 面板动作 | 预期结果 |
|---|---|---|
| 0 | PREPARE PRIVATE CACHE | 显示私有缓存路径与 sidecar 字节数 |
| 1 | LOAD SIDECAR ONLY | 显示 sidecar loaded |
| 2 | CHECK ABI AND BUILD ID | 显示 ABI=1，版本 0.3.22，arm64-v8a |
| 3 | PREFLIGHT libil2cpp SYMBOLS | 显示 libil2cpp opened / exports resolved |
| 4 | INITIALIZE READ-ONLY BRIDGE | 显示 bridge initialized |
| 5 | CHECK UNITY / IL2CPP THREAD | 显示 VM-thread check passed |

每个阶段按钮只执行当前一个阶段。若某阶段显示失败，会锁住后续阶段。若游戏闪退，记住刚刚点击的阶段编号，并禁用 0.3.22，恢复 0.3.19。不要重复点击那个阶段。

## 0.3.22 不会做什么

- 不查找场景中的 GameData、Nation、War 或 TroopManager 对象。
- 不读取国家、战争、地块或兵力字段。
- 不进行地图扫描或包围圈检测。
- 不修改游戏数据、部队、国家 AI 或存档。

只有六个阶段都通过后，才有足够证据设计下一版的独立游戏对象发现测试；本版不会自动继续进入那一步。
