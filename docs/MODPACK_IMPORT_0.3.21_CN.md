# 0.3.21 手动实时诊断包导入说明

## 安装前

1. 保留 0.3.19 托管基线 ZIP 作为回退包。
2. 在 BepInEx Launcher 中先禁用 0.3.19 / 0.3.18 / 0.3.17 等旧 AOC Modern Warfare 插件。各版本使用相同 Plugin GUID，不要同时启用。
3. 导入 `AOC_ModernWarfare_0.3.21_ManualLiveDiagnostic_Modpack.zip`，启用本版。

## 进入游戏后的顺序

1. 启动游戏，确认面板显示 `Plugin: ACTIVE` 和 `Unity Update: OK`。
2. 此时原生加载仍为 OFF。先正常进入一个测试存档。
3. 在面板上手动点击 `START READ-ONLY DIAGNOSTIC`。这是唯一会触发原生 sidecar 加载的操作；插件不会自动重试。
4. 如果未崩溃，观察状态文字和 `Nations / Wars / Fronts` 摘要。
5. 点击 `REFRESH GAME DATA` 更新 Nation、War、TroopManager 摘要。此操作不扫描整张地图。
6. 先保存测试存档，再点击 `SCAN MAP GRAPH`。该按钮会扫描 Nation.tiles / occupiedTiles 与 LandTile 四向邻接，地图较大时可能短暂卡顿。地图扫描后的包围候选计算每次最多评估 8 组“战争—参战国家”组合，面板会标出跳过数量；这仍不是最终包围判定。

## 面板数据如何理解

- `CE` = 游戏 combatEfficiency 原始分值，不是士兵数量。
- `unitsCount` / `marchersCount` = 游戏 TroopManager 全局可视化计数，不是前线兵力。
- `unitsByTile` = 只显示运行时字段类型；未确认其元素含义之前，不把它换算成人数。
- 地图节点和封闭候选只用于诊断，不会自动扣减兵力或消灭单位。

## 崩溃/回退

如果游戏在点击 `START READ-ONLY DIAGNOSTIC` 后闪退，立即在 Launcher 中禁用 0.3.21，重新启用 0.3.19 托管基线。不要重复点击诊断按钮，也不要同时启用多个 AOC Modern Warfare 版本。

## 版本状态

本包是 0.3.21 手动只读诊断候选版，不是最终玩法版。尚未完成真实兵力字段确认、动态 HUD 设备验证和游戏状态写入验证。
