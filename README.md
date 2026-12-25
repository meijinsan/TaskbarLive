# Taskbar Live

A pixel concert above your Windows taskbar. Play music and a tiny idol steps onto a street corner to perform. Build a five-member band, pick their parts and take the show all the way to an arena.

**[Download Taskbar Live 1.2.0 for Windows](https://github.com/meijinsan/TaskbarLive/releases/download/v1.2.0/TaskbarLive.exe)** · [Optional YouTube helper](#optional-youtube-helper) · [Release notes and checksums](https://github.com/meijinsan/TaskbarLive/releases/tag/v1.2.0) · [Player guide](docs/Guide.md)

[![Download the 60-second Taskbar Live trailer in 1080p](docs/taskbar-live-trailer.png)](https://github.com/meijinsan/TaskbarLive/releases/download/v1.0.1/TaskbarLive-1.0-Emily-Pixel.mp4)

**60-second trailer** · [1080p MP4](https://github.com/meijinsan/TaskbarLive/releases/download/v1.0.1/TaskbarLive-1.0-Emily-Pixel.mp4) · [720p MP4](https://github.com/meijinsan/TaskbarLive/releases/download/v1.0.1/TaskbarLive-1.0-Emily-Pixel-720p.mp4) · [“Emily” by Ronan, chiptune arrangement (WAV)](https://github.com/meijinsan/TaskbarLive/releases/download/v1.0.1/Emily-Taskbar-Live-Pixel.wav)

Play a track in your usual app and watch the show follow the beat. The trailer uses an illustrated desktop and a simulated player. On your PC, the stage and crowd have a transparent background. Taskbar Live plays no sound of its own.

## First show

1. Run **TaskbarLive.exe** on Windows 10 or 11 with .NET Framework 4.8. The app is unsigned. Windows may show an unknown publisher warning.
2. Play a song through your default speakers or headphones. Look just above the taskbar. Right-click the headphones icon near the clock to choose **Display**, **Position** and **Pixel size**.
3. Open **Lineup** to name your idol, edit her look and choose her part. Open **Backstage** to spend Fan Points on **Performance**, **Style** or **Leadership**. [Leadership level 1](docs/Guide.md#add-members-and-choose-stages) opens a second slot for 1,000 FP.
4. Hover over the front row and click a sign to control the active media player. Double-click the tray icon to hide or show the stage. Choose **Exit Taskbar Live** to quit.

![The crowd raises previous, pause and next signs over an illustrated Windows taskbar](docs/taskbar-live-signs.png)

**Fans now follow the audio.** Whenever Taskbar Live detects sustained sound on your default Windows output with the stage visible, you earn fans. YouTube, local files and players without track details all count. So do videos and other sustained desktop sounds. See [when listening earns fans](docs/Guide.md#when-listening-earns-fans).

![A trio performs, waves through a pause and bows to full applause](docs/taskbar-live-lull.gif)

## Optional YouTube helper

**TaskbarLive.exe** is all you need to play and earn fans, including on YouTube. The optional helper adds labels in Backstage for recognized songs and uploads in the Music category. It has no effect on rewards.

1. Look for **TaskbarLive-With-YouTube.zip** under **Assets** on the [releases page](https://github.com/meijinsan/TaskbarLive/releases). It includes the same app and the helper for Chrome, Edge and Firefox. For v1.2.0, use the manual steps below.
2. Exit any running copy from the tray. Right-click the ZIP, choose **Extract All**, and select a folder you plan to keep.
3. Run **TaskbarLive.exe** from that folder. Keep the `browser` folder beside it, then [connect your browser](#connect-your-browser).

<details>
<summary>Manual setup for v1.2.0, which predates the bundle</summary>

1. Extract the [1.2.0 source files](https://github.com/meijinsan/TaskbarLive/archive/refs/tags/v1.2.0.zip). Copy the whole `music\browser` folder next to `TaskbarLive.exe`.
2. Save [TaskbarLive.YouTube.exe](https://github.com/meijinsan/TaskbarLive/releases/download/v1.2.0/TaskbarLive.YouTube.exe) inside `browser\host`, next to the two JSON files.
3. For Firefox, also save [TaskbarLive-Firefox.xpi](https://github.com/meijinsan/TaskbarLive/releases/download/v1.2.0/TaskbarLive-Firefox.xpi) directly inside `browser`.

</details>

### Connect your browser

Right-click the tray icon, choose **YouTube helper** and enable the host for your browser. This registers the local host for your Windows account. The same menu can open the extension or Firefox package folder for you.

- **Chrome or Edge** — Open `chrome://extensions` or `edge://extensions`, turn on Developer mode, choose **Load unpacked** and select `browser\extension`.
- **Firefox 140 or newer** — Open `about:debugging#/runtime/this-firefox`, choose **Load Temporary Add-on** and select `browser\TaskbarLive-Firefox.xpi`. Repeat after restarting Firefox.

Reload open YouTube tabs and play a song in a normal window. To disconnect, remove the extension and disable the host in the tray menu before moving or deleting the files.

## What stays on your PC

Taskbar Live analyzes the default audio output locally using Windows loopback capture. It does not use your microphone or save recordings. The optional helper shares the current title, playback position, duration, browser and type of music evidence locally. It keeps no listening history.

Your lineup, preferences and progress are stored in `%LOCALAPPDATA%\TaskbarLive`. Exit the app before copying that folder for a backup. The regular edition and the developer build use separate profiles.

## Build from source

Use PowerShell on Windows with the .NET Framework 4.8 compiler and Windows Runtime metadata. From the repository root, run

```powershell
.\music\Build.ps1 -Test
.\music\TaskbarLive.exe
```

The build creates the app, browser host and Firefox package. It leaves browser settings alone. If Node.js is on the path, the tests also exercise the browser scripts with simulated player data.

- Run `.\music\Build.ps1 -Test -Bundle` to prepare both Windows downloads in `dist` and verify the ZIP contents against the build. If you run the regular build locally, you can [connect your browser](#connect-your-browser) directly.
- Run `.\music\Build.ps1 -DesktopTest` on an unlocked desktop to check the overlay, tray, editor and playback hit targets with temporary windows.
- Run `.\music\Build.ps1 -Dev -Test` to build the unlocked `music\TaskbarLive.Dev.exe` for testing.
- Run `.\music\TaskbarLive.exe --demo` for a silent show that returns to live listening when it finishes.

Exit the running copy before rebuilding it or switching editions. Launching a second copy opens the existing tray menu.

![A solo concert over an illustrated taskbar](docs/taskbar-live-audience.png)

## Render the trailer

From the current `main` branch, run `.\music\Trailer.ps1 -Pixel` on Windows with Python 3, NumPy and FFmpeg on your path. Add `-Proof` for a storyboard. The full render writes both MP4s, the cover and a continuous music track to `dist`. The [score](music/trailer/soundtrack/emily_pixel.py) synthesizes every note and player cue locally.
