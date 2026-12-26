# 从源码构建奶桃猫

[返回首页](../README.md) · [English quick start](README.en.md)

仓库根目录包含 `global.json`。两端都需要 .NET 10 SDK，首次还原依赖需要访问 NuGet。应用用 Avalonia 12.2.2 绘制，界面和计时逻辑共用，原生窗口与系统事件适配在 [Platforms](../src/Nuomi.Desktop/Platforms) 中。

## macOS

安装 .NET 10 SDK 和 Apple Command Line Tools。先退出已有的桌宠，再在仓库根目录运行下列命令。

```bash
dotnet --version
bash tools/mac-dev.sh
open "artifacts/悄悄来.app"
```

脚本会编译 AppKit 桥接库和当前架构的应用。用系统 SDK 构建的应用依赖本机的 .NET 10 运行时，适合在开发机上使用。小猫在屏幕边缘，菜单在系统菜单栏。当前测试环境是 Apple Silicon。

运行计时与界面检查可执行 `bash tools/check.sh`。界面检查使用真实 Avalonia 控件、模拟输入与 Skia 渲染，输出在 `artifacts/checks`。

## Windows

安装 .NET 10 SDK 后重新打开终端。在项目根目录双击 `tools\windows-check.cmd`，脚本会检查 SDK、还原依赖、构建、运行测试，并在通过后启动应用。也可以用 PowerShell 单独执行。

```powershell
dotnet restore tests/Nuomi.Checks --locked-mode
dotnet run --project tests/Nuomi.ClockChecks -- live
dotnet run --project tests/Nuomi.Checks --no-restore
dotnet run --project src/Nuomi.Desktop --no-restore
```

要构建 Windows x64 自包含程序，在任一平台的仓库根目录运行以下命令。

```sh
dotnet publish src/Nuomi.Desktop -c Release -r win-x64 -p:PublishProfile=Windows-x64 -o artifacts/windows-x64
```

可执行文件为 `artifacts/windows-x64/Nuomi.Desktop.exe`。发布配置和依赖锁位于 [PublishProfiles](../src/Nuomi.Desktop/Properties/PublishProfiles)。0.5.3 试用包使用 .NET SDK 10.0.405、运行时 10.0.16。分发包另附使用说明和第三方声明。

## 测试桌面行为

将提醒间隔设成 1 分钟，休息时长设成 5 秒，完成后恢复原设置。

- 在编辑器中输入文字，确认自动提醒出现时不会抢走焦点，透明区域仍能点到底下的窗口。
- 点面板中的小猫暂停，关闭面板再打开，确认剩余时间保留。再次点猫继续，点「取消提醒」后应清除进度。
- 试试多屏拖动、切换全屏、锁屏及唤醒。全屏免打扰按系统报告的窗口范围判断，部分播放器和分屏可能会有差异。
- 休息时摸摸小猫，确认它没有重新开始倒计时。

## 配置与素材

应用将配置保存在 .NET 的 `LocalApplicationData` 下的 `NuomiCalico/settings.json`。在 Windows 首次启动时，如存在旧版 `EyeBreakCalico` 配置，会优先读取旧设置。计时中的周期在重启后重新开始，已暂停的周期保留剩余时间。

[美术素材](../src/Nuomi.Desktop/Assets/Art)随应用嵌入。奶桃猫的四张图集由设计参考图经图像模型生成，三花猫沿用原项目素材。运行时直接播放本地图集。界面截图和动图由本版控件渲染，示例使用 25 分钟专注、5 分钟休息。

本仓库尚未指定项目许可证。第三方依赖各自的许可证仅适用于对应组件。
