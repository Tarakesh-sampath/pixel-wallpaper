# Pixel Wallpaper

Thirteen original pixel-art wallpapers for Windows, and one small bar at the top for music, clock, battery and to-dos.

The wallpaper moves only when you can see the desktop and the PC is quiet. When you work or play, it becomes a still picture and gets out of the way.

**[See it move on the website](https://tarakesh-sampath.github.io/pixel-wallpaper/)**

![The thirteen scenes](preview/all-13.png)

## What you get

- **13 scenes:** tea hills, night harbour, city rooftop, monsoon street, temple tank, palm backwaters, desert camp, snowy hut, coral reef, space station, night train, developer desk and maple hill.
- **1 to 6 screens:** each scene is one large picture, 3 screens wide and 2 high, and every screen shows the part where it stands.
- **A desktop bar:** the song playing in Spotify, a browser or another player, with previous, play and next buttons; clock and date; battery; and a to-do list.
- **The Windows taskbar can slide away:** one click in the menu switches Windows' own auto-hide on or off.
- **Pixel-art desktop icons:** gives the shortcuts on your desktop pixel-art icons. Copies of the old shortcuts are kept in `icons\originals`.
- **Light use:** about 25 MB of memory reserved, and about 2 MB of RAM in use while frozen. Measured on one Windows 11 laptop.
- **Nothing to install:** it builds with the C# compiler that comes with Windows. It makes no internet requests by itself, and changes your Windows wallpaper only if you switch on "Scene while Windows starts".

![The bar, and the bar with its to-do list open](preview/bar.png)

## Download

Get [PixelDesk.zip](https://github.com/Tarakesh-sampath/pixel-wallpaper/releases/latest/download/PixelDesk.zip), unzip it into a folder that you will keep, and open `PixelDesk.exe`. Windows may show a notice the first time, because the program is not signed.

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
| Change the scene, pause, or exit | Right-click the bar, or click the PixelDesk icon near the Windows clock |
| Show the scene on the lock screen, as a still picture | Right-click the bar, then "Scene on the lock screen". Choose it again to put your own picture back |
| See the scene from the first moment after signing in | Right-click the bar, then "Scene while Windows starts". It makes a still picture of the scene your Windows wallpaper. Choose it again to put your own back |
| Open PixelDesk when you sign in | Right-click the bar, then "Start with Windows". Switch it off there or in Task Manager. If you move the folder, switch it on again |
| Let the Windows taskbar slide away | Right-click the bar, then "Automatically hide the taskbar". Move the mouse to the bottom of the screen to see the taskbar. Choose it again to keep the taskbar in view |
| Change the desktop icons, or put the old ones back | Right-click the bar, then "Pixel-art desktop icons". Shortcuts shared by all users change for everyone; if Windows refuses, they are left alone |
| Open the to-do list | Click the tick on the bar |
| Add a to-do | Click "Click here to add", type, press Enter (10 at most) |
| Make a frozen wallpaper check again now | Refresh the desktop |

Your scene is saved in `scene.txt` and your to-dos in `todo.txt`, beside the program.

## When it moves

| | Rule |
|---|---|
| Start | At least 10% of a screen is visible, and other programs use under 20% CPU and 20% GPU, for 10 seconds in a row |
| Freeze | Windows cover more than 90% of every screen, the PC is busy for 3 checks in a row, it is locked, the screen is off, or battery saver is on |
| While frozen | Each check doubles the wait before the next: 1, 2, 4, 8, 16, 32, then 60 seconds |
| Locked or screen off | No checks until Windows reports a change |

With more than one screen, the scene shows on all of them, and only a screen that is more than 90% covered stands still.

## Which part each screen shows

Trains, boats and planes cross from one screen to the next, because all screens look at the same large picture. PixelDesk reads how your screens stand, and draws only the parts that they show.

| Your screens | What they show |
|---|---|
| One | The middle of the lower row |
| Two side by side | The middle on the main screen, and the left or right part on the other |
| Three in a row | The whole lower row |
| A second row on top, also with a gap | The upper row above those screens |

More than 3 screens in a row, or more than 2 rows, show some parts twice. It has been used on two screens; the other arrangements were tested without real screens.

## When the bar shows

With more than one screen, the bar is on the one where you last clicked the desktop or a window. The other screens have the three dots too: click them to call the bar there.

| On that screen | The bar |
|---|---|
| Empty desktop | Open. Click the gap above it to collapse it. It then stays collapsed on that screen until you click the three dots |
| Any window open | Collapsed. Move the cursor to the middle of the top edge and three dots appear. Click them, or the gap beside them, to open it; click the gap again to collapse it |
| Something fullscreen | Off |

While open, the bar redraws when the song or battery changes, when you click it, and once a minute. While collapsed or off, it draws nothing and has no timer. Without a music player, the bar shows only the clock, battery and to-do list.

## Code

| File in `src` | Job |
|---|---|
| `Program.cs` | Start, and the list of scenes |
| `DesktopApp.cs` | Joins the parts and runs the checks |
| `QuietGate.cs` | The 10-second rule and its limits |
| `DesktopView.cs`, `LoadMeter.cs`, `SystemSignals.cs`, `RefreshSignal.cs` | What the rule looks at |
| `WallpaperWindow.cs` | The window under the desktop icons |
| `EdgePanel.cs`, `EdgeStrip.cs`, `ScreenDots.cs` | How the bar floats, collapses and opens; the invisible strip at the edge; the dots on the other screens |
| `DesktopBar.cs` | The bar |
| `PanelView.cs`, `BarView.cs`, `Sheet.cs` | Its layout, and the small picture it is drawn on |
| `DesktopIcons.cs`, `PixelIcon.cs` | Changes the desktop shortcuts' icons, and undoes it; icons to pixel art |
| `PixelMenu.cs`, `Flyout.cs` | The right-click menu; opening it, taking the keyboard, and closing |
| `StillPicture.cs` | The still picture on the lock screen and as the Windows wallpaper, and putting the old ones back |
| `StartUp.cs` | The start-with-Windows switch |
| `Taskbar.cs` | Switches Windows' own taskbar auto-hide |
| `WindowWatch.cs` | Tells the bar when other windows open, close or change size |
| `MediaLink.cs`, `TodoList.cs` | Song and buttons through Windows; the to-do file |
| `Window.cs`, `TrayIcon.cs`, `Native.cs` | Plain Windows windows, timers, tray icon and system calls. Windows Forms did the same but cost about 12 MB |
| `Canvas.cs`, `Scene.cs`, `Kit.cs` | Drawing tools, 480 x 270 pixels for each screen, and pieces that scenes share |
| `Layout.cs` | Which part of the large picture each screen shows |
| `PictureScene.cs`, `HeroRoulette.cs` | Your own pictures from a folder `pictures`, if there is one, and a menu choice that picks one by chance |
| The other files | One scene each |

`PixelDesk.exe --render DIR` saves pictures of every scene and of the bar. `PixelDesk.exe --log FILE` records each start, freeze and wait. `PixelDesk.exe --sign-in` is for a scheduled task that opens it at sign-in, earlier than Windows opens its startup apps: it waits for the desktop, and does nothing if "Start with Windows" is off.

## License

The code and the thirteen scenes are under the [MIT License](LICENSE).
