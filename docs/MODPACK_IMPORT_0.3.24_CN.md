# AOC Modern Warfare 0.3.24 导入和测试

## 安装
1. 保留 0.3.19 托管稳定版 ZIP。
2. 禁用所有旧 AOC Modern Warfare 插件，确保只启用一个版本。
3. 导入 `AOC_ModernWarfare_0.3.24_AndroidPrivateCache_Modpack.zip`。
4. 启动游戏，确认面板显示 Plugin ACTIVE / Unity Update OK。

## 九阶段测试

每次只点击一次，停下来观察结果。不要连续点击。

| 阶段 | 按钮 | 成功时应该看到 |
|---|---|---|
| 0 | CHECK PLUGIN FOLDER ONLY | 插件目录与 sidecar 文件存在，显示文件字节数 |
| 1 | RESOLVE ANDROID PRIVATE CACHE | 显示目标游戏包名对应的私有缓存目录 |
| 2 | COPY SIDECAR TO PRIVATE CACHE | 显示复制成功、SHA-256 校验成功 |
| 3 | REGISTER DLL RESOLVER | 显示 resolver 注册成功 |
| 4 | LOAD SIDECAR ONLY | 显示 sidecar 已加载 |
| 5 | CHECK ABI AND BUILD ID | 显示 ABI 1、0.3.24、arm64-v8a |
| 6 | PREFLIGHT libil2cpp SYMBOLS | 显示 libil2cpp 和导出符号预检通过 |
| 7 | INITIALIZE READ-ONLY BRIDGE | 显示只读桥接初始化成功 |
| 8 | CHECK UNITY / IL2CPP THREAD | 显示 VM-thread 检查通过 |

**阶段 1 不再调用 Unity `Application.temporaryCachePath`。** 它只用托管文件属性检查目标包名的几个 Android 私有缓存目录候选路径，不写文件、不调用 Unity/Java/JNI，也不访问共享存储。

如果阶段 1 报告所有候选路径都不可访问，先停在这里并把错误详情发回；不要尝试手动创建 `/data/user/0` 路径或更改权限。

若任一步骤使游戏闪退，禁用 0.3.24 并恢复 0.3.19。记录最后按下的阶段数字，不要继续后面的阶段。

## 玩法边界

0.3.24 仅诊断缓存路径与后续原生加载边界，不查找游戏对象，不读取国家/战争/地图/士兵数量，不执行兵力系统或包围歼灭逻辑。
