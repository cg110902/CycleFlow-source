# 轮换流程 CycleFlow 0.2

可编辑的循环键盘流程。每步有 0–2 个并行动作，每个动作独立设置点按一次、连续点按或长按；全部动作完成后执行额外等待，再顺位执行下一步。末步后无限回环。

## 直接运行

完整解压发布包，打开 **CycleFlow.exe**，不用自行编译。主程序自带 .NET 10 Windows 桌面运行库。

- Windows 10 22H2 / Windows 11 x64。
- F8 直接启停，Pause 固定急停；停止后再次开始从首个启用步骤重来。
- 预置用户的 F5+P 10秒 → C点按+等待5秒 → W长按3秒 → 0点按50ms → P点按50ms。
- 所有步骤都可编辑、启用/禁用、复制、删除与移动；修改后保存才能执行。
- 无驱动时可明确选择标准输入；Interception 需要在真实 Windows 上确认安装并重启。
- 不保证目标软件接受输入，不提供反作弊绕过，不需要也不建议关闭系统安全设置。
- 应用没有联网、上传、登录或自动更新代码。

完整说明见 `docs/使用说明.txt`。

## 源码

- `src/Core.cs`：流程模型、参数校验、双通道调度引擎。
- `src/Native.cs`：独立线程的全局键盘钩子、线程安全物理键状态、双通道按键归属、SendInput / Interception 输出。
- `src/App.cs`：步骤列表、并行按键编辑、方案管理、浮窗、输入/目标保护。
- `src/Store.cs`：配置、备份及日志。v0.2 独立目录 `%LOCALAPPDATA%\CycleFlow-v02`，不覆盖上一版。
- `src/Tests.cs`：47 项引擎及校验测试。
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

`--selftest` 执行逻辑测试，退出码 0 表示通过。GUI 子系统 EXE 的输出可通过 PowerShell Start-Process 重定向收集。

Linux / Mono 测试构建：

```bash
mcs -target:winexe -platform:x64 -out:Flow-tests.exe \
  -r:System.Windows.Forms -r:System.Drawing -r:System.Web.Extensions src/*.cs
mono Flow-tests.exe --selftest
```

正式构建用 System.Text.Json；Mono 测试构建仅在配置编解码处使用旧版序列化器；流程引擎来自相同源码。

## 验证边界

47 项逻辑测试通过；实际 Windows 自包含 EXE 在 Wine 10 环境启动并进行标准输入集成测试。验证了双键并行、顺序与等待、三轮回环、停止，以及编辑保存。

**尚未在真实 Windows 上安装驱动或实测驱动发键、物理移动键保护、目标游戏兼容性。** 详见开发记录与用户说明。

## 许可与来源

自写代码 MIT；Interception 和 .NET 有独立许可。Interception 的非商业分发权不等同于商业使用许可。

上游：
- https://github.com/oblitum/Interception
- https://github.com/oblitum/Interception/releases/tag/v1.0.1
- https://github.com/oblitum/Interception/releases/download/v1.0.1/Interception.zip

DLL 与安装器未修改；对应源码和许可随包提供，DLL 可自行替换。请在商业使用前核查上游授权要求。
