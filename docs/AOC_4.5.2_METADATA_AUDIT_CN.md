# Ages of Conflict 4.5.2 — APK 元数据结构审计

## 审计目标

- 游戏：Ages of Conflict: World War Simulator 4.5.2
- Unity：6000.3.8f1
- IL2CPP：Android ARM64-v8a
- global-metadata.dat：metadata version 39
- 目标程序集：Assembly-CSharp.dll
- 目标程序集类型数：418

本审计直接读取用户提供的 APK 中的 `global-metadata.dat`，按 metadata v39 的表布局解析类型、字段和方法名称。它是静态元数据审计，不等于实机 IL2CPP 读取成功。

## 已确认的类型与字段名称

### NationBase / Nation

`NationBase` 提供国家基础字段：

- `id`
- `name`
- `destroyed`
- `combatEfficiency`
- 以及国家颜色、经济、傀儡关系等字段

`Nation` 继承 `NationBase`，另有：

- `wars`
- `tiles`
- `occupiedTiles`
- `cities`
- `neighbours`
- `nlogic`
- `tiles_land`、`tiles_forest` 等地形统计字段

`combatEfficiency` 是游戏战斗效率/能力评级字段，不能直接当成士兵人数。当前方案把国家 ID、名称、毁灭状态、战斗效率和领土块数量分别保存，不会伪造每国真实兵力。

### War

`War` 有以下参战方字段：

- `attackers`
- `attackersLeft`
- `defenders`
- `defendersLeft`

还有 `GetInvolvedNations`、`GetAttackers`、`GetDefenders` 等方法名。现有只读读取器优先读取参战字段，并在运行时核对列表元素类型；不会调用这些游戏方法。

### GameData

`GameData` 的相关字段：

- `width`、`height`
- `nations`
- `wars`
- `owner`、`terrain`
- `owner2`、`terrain2`
- `occupations`

数组/网格数据尚未接入，因为当前原生桥读取 API 还没有安全的托管数组快照路径。

### LandTile

地图领土图的关键对象是全局命名空间下的 `LandTile`：

- 坐标：`x`、`y`
- 地块属性：`<isLand>k__BackingField`、`<isOwnable>k__BackingField`
- 四向邻接：`pright`、`pleft`、`pup`、`pdown`
- 当前所有者：`_owner`
- 法理所有者：`<rightfulOwner>k__BackingField`
- 还包含 `city`、`attackTarget`、`health`、`traversal` 等字段

它还存在 `isTheCapital()` 和 `GetNeighbours()` 等方法名，但当前读取器不调用它们。资本/补给根尚未在运行时验证，因此本阶段不会把 largest connected component 的近似值伪装成真实补给网络。

### 战斗效率与原版部队显示链

额外检查到以下方法名称和元数据签名：

- `Nation.GetDisplayCE()`：返回整数显示值。
- `Nation.DisplayCEtoInternal(int ce)`：单参数转换方法。
- `Nation.ModifyCE(int amount)`：单参数修改方法。
- `Nation.IncreaseCE(...)` / `Nation.DecreaseCE(...)`：单参数调整方法。
- `TroopManager.CEToStep(Nation)`：接收 Nation，返回整数。
- `TroopManager.UpdateWarBorder(Nation, Nation)`：按双方国家更新 WarBorder。
- 还存在 `CreateUnitGO`、`MakeReinforcementUnit`、`AddReinforcements`、`TryReinforceSide` 和 `SendReinforcements` 等视觉部队/增援路径。

这表明原版至少存在一条“国家 CE → CEToStep → WarBorder/单位图像与增援”的显示逻辑线。具体换算公式、CE 的量纲及每个 `unitsByTile` 项目代表什么，仍须通过目标设备的运行时类型和行为验证；仅凭方法名称不能推断它等于士兵人数。

0.3.20 因此增加了**每个 War 的双方 CombatEfficiency 原始分值合计**，供只读前线摘要使用。该值必须标注为 Combat Efficiency Score（战斗效率分值），不能标注为人头、士兵数或真实兵力。当前不调用 `ModifyCE`、`IncreaseCE`、`DecreaseCE` 或 TroopManager 的游戏方法，也不改写游戏状态。

### TroopManager / WarBorder

`TroopManager` 提供：

- `warBorders`
- `movingUnits`
- `marches`
- `sectionsCount`
- `unitsCount`
- `spawnQueueCount`
- `marchersCount`
- `poolCount`

`WarBorder` 提供 `nation`、`enemy`、`unitsByTile`。

重要边界：

- `unitsCount`、`marchersCount` 是 TroopManager 级别的全局视觉/移动对象计数，不是每国士兵人数。
- `unitsByTile` 的具体运行时泛型类型及内部值结构仍需目标设备实测。
- 只有在确认每个 WarBorder 的数据结构后，才可能按前线显示其视觉部队规模；即使如此也要标注为视觉单位，不直接标记成士兵头数。

## 0.3.20 新增的只读地图探针

新增 `AocTerritoryGraphSnapshotReader`，尝试从每个 Nation 的 `tiles` 和 `occupiedTiles` 收集：

1. 运行时列表元素类型是否确实为 `LandTile`；
2. 每块地的坐标、land/ownable 状态和当前所有者 ID；
3. `pright/pleft/pup/pdown` 四个邻接对象；
4. 邻接边缺失、所有者冲突、无法读取的边界数量；
5. 每国 tiles/occupiedTiles 列表计数（这是领土数量，不是兵力）。

运行时类型不匹配、字段无法读取或所有者冲突时，图会被标记为不可用于包围圈判断。空邻接被视为未知边界，而不是敌方控制。

## 包围圈判定边界

由于目前还没有验证资本/补给核心位置，0.3.20 先提供诊断性的候选检测：

- 以本国最大连通陆地区块作为“主陆地区块”参考；
- 只检查其余较小连通区块；
- 必须能解析所有外露邻接；
- 每一条外部边都必须指向当前 War 对侧的已确认参战国家；
- 中立、无主、海洋/不可占有地块、未捕获对象、null 邻接和未知边都会阻止“完全合围”判定。

这个方法仍然是启发式诊断，并不替代真实资本/补给网络。当前没有任何包围圈损耗或游戏状态写入。

## 数据来源与验收层级

| 数据 | 当前证据 | 可否当作真实士兵人数 |
|---|---|---|
| Nation ID / name / destroyed | APK 元数据字段；运行时待验 | 否 |
| Nation combatEfficiency | APK 元数据字段；运行时待验 | 否，战斗效率评级 |
| Nation tiles / occupiedTiles | 字段存在；List<LandTile> 类型待运行时验 | 否，领土块数 |
| War participants | 字段存在；列表元素类型待运行时验 | 否，参战方身份 |
| LandTile owner / adjacency | 字段存在；只读探针待设备验 | 否，地图拓扑 |
| TroopManager counters | 全局运行时字段已设计读取器，设备验收待做 | 否，全局视觉对象计数 |
| WarBorder.unitsByTile | 字段存在，具体字典类型待运行时验 | 未知 |

**定义：**只有确认某一运行时字段/集合确实代表国家的实际兵力，并且与游戏 UI/保存数据交叉核对后，才能把它接入动态兵力 HUD。当前没有满足这一标准的每国士兵头数字段。

## 安全限制

- Native bridge 仍然是只读接口。
- 不调用未核实的游戏玩法方法。
- 不按静态元数据字段名或偏移直接写 IL2CPP 内存。
- 不修改 Nation、War、LandTile、TroopManager 或存档。
- 0.3.19 托管稳定基线与 0.3.20 地图探针分支相互隔离。
