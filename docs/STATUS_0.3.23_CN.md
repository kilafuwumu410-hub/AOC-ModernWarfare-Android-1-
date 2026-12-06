# AOC Modern Warfare 0.3.23 — 缓存阶段隔离候选版

## 设备反馈与判断边界

用户报告 0.3.22 在点击 `PREPARE PRIVATE CACHE`（阶段 0）后闪退。0.3.22 阶段 0 将以下动作放在一起：访问 Unity `Application.temporaryCachePath`、目录/文件操作、SHA-256 复制校验以及注册 `NativeLibrary.SetDllImportResolver`。

因此，只能确认退出发生在这个组合阶段；尚不能确定 Unity 缓存属性、文件操作或 resolver 注册中哪一项导致进程退出。不能将其归因于 IL2CPP 初始化，因为此前尚未执行阶段 3 之后的操作。

用户已确认 0.3.19 恢复后可正常进入游戏，保留其作为回退版本。

## 0.3.23 的变化

0.3.23 将 0.3.22 的复合阶段 0 再拆分，变成九个独立阶段：

| 阶段 | 唯一动作 | 明确不做 |
|---|---|---|
| 0 | 检查插件目录、sidecar 是否存在及文件大小 | 不调用 Unity API、不复制文件、不加载原生库、不注册 resolver |
| 1 | 读取并验证 Unity 私有缓存路径 | 不创建目录、不写文件 |
| 2 | 将 sidecar 复制到私有缓存并校验 SHA-256 | 不调用 Unity API、不加载原生库 |
| 3 | 注册 Core DllImport resolver | 不加载原生库 |
| 4 | 单独加载 sidecar | 不调用导出函数 |
| 5 | 检查 ABI 和 Build ID | 不打开 libil2cpp |
| 6 | dlopen libil2cpp 并 dlsym 所需导出 | 不调用 IL2CPP API 函数 |
| 7 | 初始化只读桥接 | 不查找任何场景对象 |
| 8 | 单独检查/注册当前 Unity / IL2CPP VM 线程 | 不读取游戏数据 |

- 每按一次按钮只执行一个阶段。
- 阶段异常被托管代码捕获后会锁住后续阶段。
- 原生 SIGSEGV 仍可能直接终止进程，不能被 C# 异常处理捕获。
- 0.3.23 仍不搜索 GameData/Nation/War，不读取地图或兵力，不修改游戏状态和存档。

## CI 与设备状态

本分支必须通过 Core、HostProbe、Android ARM64 sidecar 和 ZIP 打包四组 CI 才能形成候选安装包。CI 通过不代表手机端验证。0.3.23 尚未在目标设备测试。

## 回退

如果任何阶段再次闪退，禁用 0.3.23，恢复 0.3.19；记下最后点击的阶段编号。不要重复触发失败阶段。
