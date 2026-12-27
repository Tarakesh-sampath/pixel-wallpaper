# Pixel Wallpaper

Twelve original pixel-art wallpapers for Windows, with a small bar for music, clock, battery and to-dos.

The wallpaper moves only when you can see the desktop and the PC is quiet. When you work or play, it becomes a still picture and gets out of the way.

![The twelve scenes](preview/all-12.png)

## What you get

- **12 scenes:** tea hills, night harbour, city rooftop, monsoon street, temple tank, palm backwaters, desert camp, snowy hut, coral reef, space station, night train and developer desk.
- **A desktop bar:** the song playing in Spotify, a browser or another player, with previous, play and next buttons; clock and date; battery; and a to-do list.
- **Light use:** about 19 MB of memory reserved. RAM in use drops to 3-5 MB while frozen. Measured on one Windows 11 laptop.
- **Nothing to install:** it builds with the C# compiler that comes with Windows. It makes no internet requests and never changes your Windows wallpaper setting.

![The bar, and the bar with its to-do list open](preview/bar.png)

## Build and run

Needs 64-bit Windows 10 or 11. It has been tested on Windows 11 only.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
.\PixelDesk.exe
```

To build again, exit the program first.

## Use

| To do this | Do this |
|---|---|
| Change the scene, pause, or exit | Click the PixelDesk icon near the Windows clock |
| Open the to-do list | Click the tick on the bar |
| Add a to-do | Click "Click here to add", type, press Enter (10 at most) |
| Make a frozen wallpaper check again now | Refresh the desktop |

Your scene is saved in `scene.txt` and your to-dos in `todo.txt`, beside the program.

## When it moves

| | Rule |
|---|---|
| Start | At least 90% of the desktop is visible, and other programs use under 20% CPU and 20% GPU, for 10 seconds in a row |
| Freeze | A window covers more than 10%, the PC is busy for 3 checks in a row, it is locked, the screen is off, or battery saver is on |
| While frozen | Each check doubles the wait before the next: 1, 2, 4, 8, 16, 32, then 60 seconds |
| Locked or screen off | No checks until Windows reports a change |

## When the bar shows

| On the main screen | The bar |
|---|---|
| Empty desktop | Always shown |
| Normal windows open | Hidden. Touch the top edge of the screen, in the middle, to open it over your windows. It hides about half a second after the cursor leaves, or when you click its three dots. It stays while the to-do list is open |
| A maximized or fullscreen window | Off |

While shown, it redraws when the song or battery changes, when you click it, and once a minute. While hidden, it draws nothing.

## Code

| File in `src` | Job |
|---|---|
| `Program.cs` | Start, and the list of scenes |
| `DesktopApp.cs` | Joins the parts and runs the checks |
| `QuietGate.cs` | The 10-second rule and its limits |
| `DesktopView.cs`, `LoadMeter.cs`, `SystemSignals.cs`, `RefreshSignal.cs` | What the rule looks at |
| `WallpaperWindow.cs` | The window under the desktop icons |
| `DesktopBar.cs`, `BarView.cs`, `Sheet.cs` | The bar: its window, its layout, and the small picture it is drawn on |
| `WindowWatch.cs` | Tells the bar when other windows open, close or change size |
| `MediaLink.cs`, `TodoList.cs` | Song and buttons through Windows; the to-do file |
| `Window.cs`, `TrayIcon.cs`, `Native.cs` | Plain Windows windows, timers, tray menu and system calls. Windows Forms did the same but cost about 12 MB |
| `Canvas.cs`, `Scene.cs`, `Kit.cs` | Drawing tools, 480 x 270 pixels, and pieces that scenes share |
| The other files | One scene each |

`PixelDesk.exe --render DIR` saves pictures of every scene and of the bar. `PixelDesk.exe --log FILE` records each start, freeze and wait.
