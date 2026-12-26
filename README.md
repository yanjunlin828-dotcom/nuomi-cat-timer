# 奶桃猫 · Nuomi Cat Timer

[English](docs/README.en.md) · [Windows 试用版](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/releases) · [macOS 构建](docs/build.md) · [反馈问题](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/issues)

奶桃猫是一只住在屏幕边缘的**小猫桌宠**。你专注时，它趴在抱枕上睡觉。时间到了，它会跑出来，邀你抬头看看远处。

A cute desktop pet, Pomodoro-style focus timer and eye break reminder for Windows and macOS. The interface is in Simplified Chinese.

![奶桃猫举着小鱼，右侧的专注计时面板设置为专注 25 分钟、休息 5 分钟](docs/social-preview.png)

## 先叫它出来玩

点一下屏幕边缘的小猫，选 **「立即提醒」**。等它跑出来，试试轻点、长按，或者连拍三下，看看它藏了什么。

| 设置休息时长 | 拍一下暂停 | 连拍三下，再一起休息 |
| :---: | :---: | :---: |
| ![休息时长可选 1、2、5、10 分钟，这里选了 5 分钟](docs/choose.png) | ![暂停时小猫睡着，倒计时和猫爪保留进度](docs/paused.png) | ![小猫小跑过来，伸懒腰，举起一条鱼，最后抱着抱枕睡觉](docs/cat-break.gif) |

## 把它当番茄钟用

1. 点侧边小猫，打开「提醒间隔」。点数字输入 **25**，点「确定」。
2. 打开「休息时长」，选择 **5 分钟**，点「确定」。面板里可以看到倒计时和猫爪进度。
3. 到点后，点气泡里的 **「休息 5 分钟」** 开始休息。还差几行没写完，可以选「5 分钟后」。

休息需要你点一下才开始。没有互动时，小猫会等 15 秒，然后回到屏幕边缘，开始下一轮计时。休息结束后，等它归位也会自动开始下一轮。

| 想做什么 | 怎么做 |
| --- | --- |
| 暂停或继续 | 拍一下倒计时上方的小猫，再拍一下继续。暂停后关闭面板或重启应用仍保留进度。 |
| 关闭自动提醒 | 点「取消提醒」清除本轮进度。点「恢复提醒」从完整间隔重新开始。 |
| 改成自己的节奏 | 提醒间隔为 1–180 分钟。休息可选 1、2、5、10 分钟，也可输入 5–600 秒。 |
| 摸摸小猫 | 提醒时按住小猫，或按住鼠标来回摸。睡着时也可以摸，休息倒计时照常走。 |
| 调整位置或换猫 | 拖动侧边小猫换边或换屏。右键可切换奶桃猫和三花猫、设置全屏免打扰或退出。 |

全屏免打扰默认开启。全屏时遇到自动提醒，会等到退出全屏约一分钟后再出现。找不到小猫时，再次启动应用，或从菜单栏、系统托盘打开设置。

## 下载与运行

- **Windows 10/11 x64** 在 [Releases](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/releases) 找到 `Nuomi_Windows_x64_0.5.3.zip`，完整解压，双击 `Nuomi.Desktop.exe`。内置 .NET 运行时。试用包从 Mac 交叉构建，尚未在 Windows 真机验证，也没有发行商签名。如遇系统拦截，请保留提示信息，无需关闭安全防护。
- **macOS** 当前提供[源码构建步骤](docs/build.md)。本地生成的应用名为「悄悄来」，默认主题是奶桃猫。暂未提供经 Developer ID 签名和 Apple 公证的下载包。

无需登录。设置保存在本机，Windows 和 macOS 各自保存。上图的 25 + 5 是配置示例，初次运行时可自行调整。

## 开发与反馈

两端共用 C#、.NET 10 和 Avalonia。查看[构建、测试和素材说明](docs/build.md)，或直接阅读[计时逻辑](src/Nuomi.Desktop/Core/Clock.cs)和[猫咪动作](src/Nuomi.Desktop/Animation/PeachMotion.cs)。

遇到问题时，请在 [Issues](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/issues) 提供系统版本、应用版本、复现步骤和预期结果。涉及多屏或全屏时，附上缩放比例和窗口状态即可。截图前请遮住个人信息。
