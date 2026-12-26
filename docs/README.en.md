# Nuomi Cat Timer · 奶桃猫

[中文](../README.md) · [Windows preview](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/releases) · [Report an issue](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/issues)

A little desktop cat that naps while you focus and comes out to remind you to look away from the screen. It runs locally on Windows and macOS. The interface is in Simplified Chinese.

![The desktop cat and its timer set for 25 minutes of focus and a five-minute break](social-preview.png)

## Try it

Click the cat at the edge of your screen to open the panel. Choose **立即提醒** to meet the cat right away. Hold to pet it, or tap it three times for a fish.

| Choose a break | Pause the clock | Take a break |
| :---: | :---: | :---: |
| ![Five minutes selected](choose.png) | ![Paused with time remaining](paused.png) | ![The cat brings a fish and settles down for a nap](cat-break.gif) |

## Set up a Pomodoro-style session

1. Open **提醒间隔** and type **25** for the focus interval. Select **确定** to save.
2. Open **休息时长**, choose **5 分钟** and confirm. The presets are 1, 2, 5 and 10 minutes. Custom values use seconds.
3. When the cat visits, select **休息 5 分钟** to start the break or **5 分钟后** to snooze. If left alone for 15 seconds, the cat leaves and a new focus interval starts.

Tap the cat **above the countdown** to pause or resume. **取消提醒** turns reminders off and clears the current interval. **恢复提醒** starts a fresh interval. Drag the edge cat to move it, or right-click for themes, full-screen suppression and exit.

## Run

- **Windows 10/11 x64** — Extract `Nuomi_Windows_x64_0.5.3.zip` from [Releases](https://github.com/yanjunlin828-dotcom/nuomi-cat-timer/releases) and run `Nuomi.Desktop.exe`. The runtime is bundled. This unsigned preview was cross-built on macOS and has yet to be tested on Windows hardware.
- **macOS** — Install the .NET 10 SDK and Apple Command Line Tools. From the repository root, run `bash tools/mac-dev.sh`, then `open "artifacts/悄悄来.app"`. This is a local development build. No notarized macOS download is provided.

Settings stay on each device. No account is needed. See [build and test notes](build.md) for the shared .NET and Avalonia codebase.
