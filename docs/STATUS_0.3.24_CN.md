# AOC Modern Warfare 0.3.24 — Android 私有缓存路径候选版

## 设备反馈与定位

用户在 0.3.23 上确认：
- Stage 0 `CHECK PLUGIN FOLDER ONLY` 通过。
- Stage 1 `READ UNITY PRIVATE CACHE PATH` 失败。
- 异常为 `UnityEngine.Application::get_temporaryCachePath_Injected was not resolved`。

因此，失败点是 Unity 缓存路径属性的 IL2CPP 方法解析；当前证据不支持将其归因于存储权限、缓存目录不存在、文件复制或原生库加载。

## 0.3.24 修改

- 完全移除 `Application.temporaryCachePath` 调用。
- 不改用另一条 Unity 或 AndroidJavaObject 桥接调用，避免重复依赖未验证的 Unity IL2CPP 包装层。
- Stage 1 只检查目标包名对应的 Android 私有缓存目录候选路径：
  - `/data/user/0/com.JoySparkGames.AgesofConflict/cache`
  - `/data/data/com.JoySparkGames.AgesofConflict/cache`
  - `/data/user_de/0/com.JoySparkGames.AgesofConflict/cache`
- Stage 1 使用托管 `System.IO.File.GetAttributes` 读取目录属性，不创建目录、不写文件、不调用 Unity API、JNI 或 NativeLibrary。
- 仅接受目标游戏包名的私有目录；不会回退到共享存储。
- 如果候选路径均不可访问，显示经过检查的路径并锁住后续阶段。

## 九个手动阶段

| 阶段 | 唯一动作 |
|---|---|
| 0 | 检查插件目录、sidecar 存在性和文件大小 |
| 1 | 解析并验证 Android 游戏包私有缓存目录 |
| 2 | 复制 sidecar 并验证 SHA-256 |
| 3 | 注册 DllImport resolver，不加载原生库 |
| 4 | 单独加载 sidecar |
| 5 | 检查 ABI 和 Build ID |
| 6 | 打开 libil2cpp 并解析符号，不调用 IL2CPP API |
| 7 | 初始化只读桥，不查找场景对象 |
| 8 | 检查/注册 Unity / IL2CPP VM 主线程 |

每次按键只运行一个阶段。托管异常会锁住后续阶段；原生崩溃仍可能直接终止进程。

## 验证边界

CI 通过仅能证明源码检查、托管候选构建、ARM64 sidecar 构建和 ZIP 结构通过，不代表目标手机运行通过。0.3.24 仍须逐阶段在手机上测试。

本版不查找 GameData/Nation/War，不读取地图/兵力，不修改游戏状态或存档，也没有启用动态兵力、AI 修改或包围歼灭玩法。

## 回退

如果任一阶段使游戏闪退，禁用 0.3.24，恢复已确认可以正常启动的 0.3.19。记录最后点击的阶段号，不重复触发失败阶段。
