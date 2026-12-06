# 轮换流程 CycleFlow 0.3

可编辑的循环键盘流程 + 独立连点器。每步有 0–2 个并行动作，每个动作独立设置点按一次、连续点按或长按；全部动作完成后执行额外等待，再顺位执行下一步，末步后无限回环。连点器是独立功能：指定一个按键（默认 C）全程无限循环点击，可用自己的快捷键随时开关，不占用流程步骤。

## 直接运行

完整解压发布包，打开 **CycleFlow.exe**，不用自行编译。主程序自带 .NET 10 Windows 桌面运行库。

- Windows 10 22H2 / Windows 11 x64。
- 流程启停键默认 F8 直接启停，连点器切换键默认 F9，Pause 固定急停（同时停掉流程和连点器）；停止后再次开始从首个启用步骤重来。
- 预置用户的 F5+P 10秒 → C点按+等待5秒 → W长按3秒 → 0点按50ms → P点按50ms。
- 所有步骤都可编辑、启用/禁用、复制、删除与移动；修改后保存才能执行。
- 无驱动时可明确选择标准输入；Interception 需要在真实 Windows 上确认安装并重启。
- 不保证目标软件接受输入，不提供反作弊绕过，不需要也不建议关闭系统安全设置。
- 应用没有联网、上传、登录或自动更新代码。

## 0.3 新增：连点器（独立功能）

- 一个按键按设定频率全程无限循环点击，与流程互不影响。
- 默认连按 **C**、切换键 **F9**、10 Hz、每次按住 50ms，全部可在“连点器设置”里修改并录制。
- 连点器按键和快捷键不能与流程启停键相同；快捷键不能与流程中启用的动作按键相同。
- 按住时长超过点击周期一半时自动缩短，保证有松开间隙。
- 目标窗口保护（失焦停止）对连点器同样生效；Pause 同时急停两者。

## 0.3 改进：游戏内启停键收不到的问题

0.2 只依赖一个低层键盘钩子（SetWindowsHookEx WH_KEYBOARD_LL），部分游戏环境（管理员权限目标、反作弊拦截钩子回调、钩子线程被卡）会收不到启停键。0.3 改为三层检测，任一可用即可生效，并用防抖保证一次按键只触发一次：

1. **RegisterHotKey 系统级热键**（最可靠，按键会被系统占用并消费）；
2. **低层键盘钩子**（热键被其他程序占用时的备用路径）；
3. **GetAsyncKeyState 物理键轮询**（钩子被拦截时的最后兜底）。

若目标程序以管理员权限运行而本程序没有，任何普通权限程序都收不到按键——请在“输入 / 安全”里点击**以管理员身份重启**。反作弊游戏若拦截 SendInput，可安装 Interception 驱动改走驱动输出。

## 源码

- `src/Core.cs`：流程模型、参数校验、双通道调度引擎、独立连点器引擎（ClickerEngine）。
- `src/Native.cs`：独立线程的全局键盘钩子、线程安全物理键状态、双通道按键归属、SendInput / Interception 输出、系统热键注册、GetAsyncKeyState 轮询、权限检测。
- `src/App.cs`：步骤列表、并行按键编辑、方案管理、连点器设置界面、浮窗、输入/目标保护、三层热键分发。
- `src/Store.cs`：配置、备份及日志。配置目录仍为 `%LOCALAPPDATA%\CycleFlow-v02`（0.3 与 0.2 结构兼容，直接互通）。
- `src/Tests.cs`：57 项引擎及校验测试（含 10 项连点器测试）。
- `vendor`：未修改的 Interception v1.0.1 发布包和对应源码。

## 自行构建

只有自行构建时才需要官方 .NET 10 SDK。Windows PowerShell：

```powershell
.\build.ps1
```

或在 Windows/Linux 使用 .NET 10 SDK 交叉发布：

```text
dotnet publish CycleFlow.csproj -c Release -r win-x64 --self-contained true -o release
```

后一条仅构建 EXE；要使用驱动，需同时分发官方 `interception.dll` 和 `Drivers/install-interception.exe`，以及第三方许可和说明。

本仓库附带 `.github/workflows/build.yml`：推送到仓库即会在 GitHub 的 Windows 真机上构建发布包、运行 57 项自测并上传构建产物。

`--selftest` 执行逻辑测试，退出码 0 表示通过。GUI 子系统 EXE 的输出可通过 PowerShell Start-Process 重定向收集。

## 验证边界

57 项逻辑测试通过；GitHub Actions 的 Windows 真机（windows-latest）会实际运行自包含 EXE 的 `--selftest` 并作为构建门禁。0.2 已在 Wine 10 环境验证过双键并行、顺序与等待、三轮回环、停止及编辑保存；0.3 的连点器与热键分层逻辑已进入同一套自测。

**尚未在真实 Windows 上实测驱动发键、物理移动键保护、管理员权限目标、反作弊游戏兼容性。** 详见开发记录与用户说明。

## 许可与来源

自写代码 MIT；Interception 和 .NET 有独立许可。Interception 的非商业分发权不等同于商业使用许可。

上游：
- https://github.com/oblitum/Interception
- https://github.com/oblitum/Interception/releases/tag/v1.0.1
- https://github.com/oblitum/Interception/releases/download/v1.0.1/Interception.zip

DLL 与安装器未修改；对应源码和许可随包提供，DLL 可自行替换。请在商业使用前核查上游授权要求。
