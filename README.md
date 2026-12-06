# 轮换流程 CycleFlow 0.7

可编辑的循环键盘流程 + 连点器。每步有 0–2 个并行动作，每个动作独立设置点按一次、连续点按或长按；全部动作完成后执行额外等待，再顺位执行下一步，末步后无限回环。连点器跟随启停键：开始循环即按设定间隔无限连点，支持两个连点按键（默认 C 和 0，各每 200ms 一次），停止即停，不占用流程步骤。

## 直接运行

完整解压发布包，打开 **CycleFlow.exe**，不用自行编译。主程序自带 .NET 10 Windows 桌面运行库。

- Windows 10 22H2 / Windows 11 x64。
- 流程启停键默认 F8：开始/停止流程，同时开始/停止连点器；Pause 固定急停；停止后再次开始从首个启用步骤重来。
- 预置用户的 F5+P 10秒 → C点按+等待5秒 → W长按3秒 → 0点按50ms → P点按50ms。
- 所有步骤都可编辑、启用/禁用、复制、删除与移动；修改后保存才能执行。
- 无驱动时可明确选择标准输入；Interception 需要在真实 Windows 上确认安装并重启。
- 不保证目标软件接受输入，不提供反作弊绕过，不需要也不建议关闭系统安全设置。
- 应用没有联网、上传、登录或自动更新代码。

## 0.7 后台窗口模式（实验性）

"输入 / 安全"新增**输出模式**：前台焦点模式（默认，行为同旧版）/ **后台窗口模式**。后台模式把按键以窗口消息（PostMessage WM_KEYDOWN/WM_KEYUP）直接发到绑定的目标窗口，目标窗口不必在前台，失焦不再停止（窗口关闭才停止）。

**诚实的能力边界**（Windows 系统限制，不是本程序实现问题）：
- 后台按键只对**直接读取窗口消息**的程序有效：记事本、多数普通窗口程序、部分老游戏。对使用 DirectInput / Raw Input / GetAsyncKeyState 的现代游戏**通常无效**——它们不读消息队列，用户态没有绕过办法；
- 通过 GetKeyState 读取修饰键状态的程序，后台模式下 Ctrl/Alt/Shift 组合键可能识别不到；
- Interception 驱动输出无法后台定向（驱动注入永远进前台焦点），后台模式强制走 PostMessage；
- 后台模式同样必须先"捕获目标窗口"绑定（目标只在本次运行有效）；对管理员权限目标，本程序也需要管理员权限。

## 0.6 方案导入 / 导出

- 左侧新增"导入方案 / 导出方案"：导出把当前方案（含未保存修改）存为 `.json` 文件；导入支持单方案、多方案打包文件，也兼容程序自己的 `profiles.json` 备份。导入自动查重命名、逐项校验，并自动解决与连点器按键的冲突。配置主体仍在 `%LOCALAPPDATA%\CycleFlow-v02\profiles.json`。

## 0.5 连点器（跟随启停键，双按键）

- 启停键开始循环时连点器同时开始：两个按键（默认 **C** 与 **0**）按各自设定间隔全程无限循环点击；停止或 Pause 时一起停止。
- 每个按键都有独立的按键、间隔（2–1000ms，默认 200ms）、按住时长（默认 50ms）；在"连点器设置"里修改；不需要第二个按键时可在设置里停用它；左侧"启用连点器"开关可整体停用。
- 按住时长超过间隔一半时自动缩短，保证松开间隙。
- 连点按键不能与流程启停键相同、两个连点按键不能相同；目标窗口保护（失焦停止）同样生效。

## 0.4 管理员权限（彻底解决游戏内启停键收不到）

"输入 / 安全"里新增**"每次启动自动请求管理员权限"**开关：开启后每次打开程序都会弹出 Windows 管理员确认（UAC），以管理员身份运行，可向管理员权限的游戏窗口发送按键、也不会丢失启停键。也可随时点击"立即以管理员身份重启"。

热键仍是三层检测（RegisterHotKey 系统热键 → 低层键盘钩子 → GetAsyncKeyState 轮询），任一路可用即可启停；配合管理员权限运行可覆盖绝大多数游戏场景。反作弊内核级拦截无法从用户态绕过，可尝试 Interception 驱动输出。

## 启停提示音

0.4 使用独立蜂鸣音：开始 = 高音短鸣，停止 = 低音短鸣；不再依赖系统声音方案（之前系统声音方案被关闭时会无声）。可在左侧"启停提示音"开关。

## 源码

- `src/Core.cs`：流程模型、参数校验、双通道调度引擎、连点器引擎（ClickerEngine）。
- `src/Native.cs`：独立线程的全局键盘钩子、线程安全物理键状态、双通道按键归属、SendInput / Interception 输出、系统热键注册、GetAsyncKeyState 轮询、权限检测。
- `src/App.cs`：步骤列表、并行按键编辑、方案管理、连点器设置、浮窗、输入/目标保护、三层热键分发、启动提权。
- `src/Store.cs`：配置、备份及日志。配置目录 `%LOCALAPPDATA%\CycleFlow-v02`。
- `src/Tests.cs`：67 项引擎及校验测试（含导入导出往返测试）。后台 PostMessage 路径依赖真实窗口，属于真机人工验收项。
- `vendor`：未修改的 Interception v1.0.1 发布包和对应源码。

## 自行构建

只有自行构建时才需要官方 .NET 10 SDK。Windows PowerShell：

```powershell
.\build.ps1
```

或使用 .NET 10 SDK 交叉发布：

```text
dotnet publish CycleFlow.csproj -c Release -r win-x64 --self-contained true -o release
```

后一条仅构建 EXE；要使用驱动，需同时分发官方 `interception.dll` 和 `Drivers/install-interception.exe`，以及第三方许可和说明。

本仓库附带 `.github/workflows/build.yml`：推送即会在 GitHub 的 Windows 真机上构建发布包、运行 67 项自测并上传构建产物。

`--selftest` 执行逻辑测试，退出码 0 表示通过。GUI 子系统 EXE 的输出可通过 PowerShell Start-Process 重定向收集。

## 验证边界

67 项逻辑测试通过；GitHub Actions 的 Windows 真机（windows-latest）实际运行自包含 EXE 的 `--selftest` 作为构建门禁。0.2 曾在 Wine 10 环境验证界面与标准输入路径。

**尚未在真实 Windows 上实测驱动发键、物理移动键保护、管理员权限目标、反作弊游戏兼容性。** 详见开发记录与用户说明。

## 许可与来源

自写代码 MIT；Interception 和 .NET 有独立许可。Interception 的非商业分发权不等同于商业使用许可。

上游：
- https://github.com/oblitum/Interception
- https://github.com/oblitum/Interception/releases/tag/v1.0.1
- https://github.com/oblitum/Interception/releases/download/v1.0.1/Interception.zip

DLL 与安装器未修改；对应源码和许可随包提供，DLL 可自行替换。请在商业使用前核查上游授权要求。
