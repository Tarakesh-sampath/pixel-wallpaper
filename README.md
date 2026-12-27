# PixelDesk

Original pixel-art wallpapers for Windows. They move only when the desktop is empty and the PC is quiet; otherwise they stay as a still picture.

- Start: desktop at least 90% visible, and other programs under 20% CPU and 20% GPU, for 10 seconds in a row.
- Freeze: a window covers more than 10%, the PC is busy for 3 checks in a row, it is locked, the screen is off, or battery saver is on.
- While frozen, each check doubles the wait before the next: 1, 2, 4, 8, 16, 32, then 60 seconds. Refreshing the desktop checks again at once. When the PC is locked or the screen is off, there are no checks until Windows reports a change.
- The bar at the top of the desktop shows the song Windows reports (Spotify, a browser or another player), clock, battery and a to-do list. It redraws when the song or battery changes, on a click, and once a minute. The list is kept in `todo.txt` beside the program, at most 10 items.
- Tray icon: choose a scene, pause, or exit. The Windows wallpaper setting is never changed.

Build: `powershell -ExecutionPolicy Bypass -File build.ps1`

| File | Job |
|---|---|
| `src/QuietGate.cs` | The 10-second rule and its limits |
| `src/DesktopView.cs`, `src/LoadMeter.cs`, `src/SystemSignals.cs`, `src/RefreshSignal.cs` | What the rule looks at |
| `src/WallpaperWindow.cs` | The window under the icons |
| `src/DesktopBar.cs`, `src/BarView.cs`, `src/Sheet.cs` | The bar: its window, its layout, and the small picture it is drawn on |
| `src/MediaLink.cs`, `src/TodoList.cs` | Song and buttons through Windows; the to-do file |
| `src/DesktopApp.cs` | Joins the parts and runs the checks |
| `src/Window.cs`, `src/TrayIcon.cs` | Plain Windows windows, timers and tray menu. Windows Forms did the same but cost about 12 MB |
| `src/Canvas.cs`, `src/Scene.cs` | Drawing tools, 480 x 270 pixels |
| `src/Kit.cs` | Pieces that scenes share: sky, stars, smoke, water, palms |
| The other files in `src` | One scene each, 12 in all; they are listed in `src/Program.cs` |

`PixelDesk.exe --render DIR` saves pictures of every scene and of the bar. `PixelDesk.exe --log FILE` records each start, freeze and wait.
