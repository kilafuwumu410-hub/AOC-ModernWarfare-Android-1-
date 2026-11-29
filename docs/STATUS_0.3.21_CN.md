# AOC Modern Warfare 0.3.21 — 手动实时诊断候选版

## 本版目的

0.3.19 托管基线已由用户确认可以进入游戏游玩。本版在保留托管启动路径的前提下，加入隔离的、由玩家手动触发的只读原生诊断入口。

## 新增内容

- 插件启动、Awake、Update 均不加载原生 sidecar，也不初始化 IL2CPP 桥。
- 游戏内面板提供 `START READ-ONLY DIAGNOSTIC` 按钮。只有玩家手动点击后才尝试加载原生 sidecar。
- 原生库从插件目录复制到 Unity `Application.temporaryCachePath` 对应的应用私有缓存目录，再通过 `NativeLibrary` resolver 加载。
- 初始化只在 Unity GUI 回调中执行，并立即标记当前线程为 Unity 主线程。
- 初始化尝试是单次的；失败后不会在同一进程中盲目重试。
- `REFRESH GAME DATA` 读取 Nation / War / TroopManager 摘要，默认不扫描整个地图。
- `SCAN MAP GRAPH` 才会执行完整 LandTile 邻接图读取，可能造成短暂卡顿。
- 当前只显示国家/战争数量、参战国家 ID、combatEfficiency 原始分值、WarBorder 的 `unitsByTile` 字段运行时类型，以及地图图结构诊断结果。

## 重要边界

- 此候选版仍然是**只读诊断版**，没有修改国家、战争、地块、存档或游戏单位。
- `combatEfficiency` 是战斗效率分值，不是士兵人数；UI 明确标注 CE score，不会伪称兵力。
- `TroopManager.unitsCount` / `marchersCount` 是全局可视化对象计数，不是国家/前线士兵人数。
- `WarBorder.unitsByTile` 只报告运行时字段类型，尚未读取字典元素或验证其含义。
- 当前包围圈识别仍是候选检测，最大连通陆地块排除法尚未被真实首都/补给网络取代。
- 没有游戏内兵力扣减、补给断绝、歼灭或 AI 战术修改。
- 原生崩溃可能直接终止游戏进程，托管层无法捕获 SIGSEGV。手动开关降低自动触发风险，但不等于保证不会崩溃。

## CI / 设备状态

- 该分支的 GitHub Actions 将分别构建 Core/HostProbe 与 Android ARM64 原生 sidecar，再打包 0.3.21。
- CI 成功只代表构建和静态检查通过。
- 0.3.21 尚未在目标手机上验证原生加载、IL2CPP 数据读取或地图扫描。
- 用户已确认 0.3.19 可以进入游戏游玩；长时间稳定性和重复冷启动尚未单独记录。

## 回退

如 0.3.21 启动托管插件本身就异常，禁用本版并恢复 0.3.19 托管基线。若仅在手动点击诊断按钮后崩溃，也应立即禁用 0.3.21；不要反复点击测试。
