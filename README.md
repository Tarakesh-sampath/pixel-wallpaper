# Pixel Wallpaper

Twelve original pixel-art wallpapers for Windows, and a desktop to match: a bar for music, clock, battery and to-dos, and a dock with its own Start menu and panels that can replace the Windows taskbar.

The wallpaper moves only when you can see the desktop and the PC is quiet. When you work or play, it becomes a still picture and gets out of the way.

![The twelve scenes](preview/all-12.png)

## What you get

- **12 scenes:** tea hills, night harbour, city rooftop, monsoon street, temple tank, palm backwaters, desert camp, snowy hut, coral reef, space station, night train and developer desk.
- **A desktop bar:** the song playing in Spotify, a browser or another player, with previous, play and next buttons; clock and date; battery; and a to-do list.
- **A dock:** the apps pinned to your Windows taskbar, in the same order, with their own icons turned into pixel art. Click to open or switch, right-click for the app's windows and Close. A dot marks running apps. Rest the cursor on an icon for a live picture of each of the app's windows; click one to switch, or its x to close it.
- **It can replace the Windows taskbar:** then it also has Start, Search, Task View, your other open apps, tray icons, quick settings and notifications.
- **A Start menu:** all your apps with pixel-art icons. Type to search, press Enter to open; Lock, Sleep, Sign out, Restart and Shut down at the bottom. It opens from the dock or with Ctrl+Alt+S. The Windows key still opens Windows' own Start.
- **Search:** apps, and files and folders by name from the index that Windows keeps. The last line searches the web in your browser; nothing is sent unless you choose it.
- **Task View:** a card with a live picture for each open window, up to 20. Click one to switch, or its x to close it. Windows draws the pictures, so PixelDesk never sees what they show. Virtual desktops stay in Windows' own Task View (Win+Tab).
- **Quick settings:** volume, brightness, Wi-Fi with its networks, Bluetooth, and battery.
- **Notifications and calendar:** what Windows keeps in its list, with a month below. Texts are only shown; they are not saved, logged or sent. Windows' own pop-ups stay as they are.
- **Pixel-art desktop icons:** gives the shortcuts on your desktop pixel-art icons. Copies of the old shortcuts are kept in `icons\originals`.
- **Light use:** about 18 MB of memory reserved at the start, and about 30 MB after all panels have been used. RAM in use drops to about 5 MB while frozen. While the dock replaces the taskbar, a sleeping safety copy reserves another 9 MB. Measured on one Windows 11 laptop.
- **Nothing to install:** it builds with the C# compiler that comes with Windows. It makes no internet requests by itself and never changes your Windows wallpaper setting.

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
| Change the scene, pause, or exit | Right-click the bar or dock, or click the PixelDesk icon near the Windows clock |
| Show the scene on the lock screen, as a still picture | Right-click the bar or dock, then "Scene on the lock screen". Choose it again to put your own picture back |
| Open PixelDesk when you sign in | Right-click the bar or dock, then "Start with Windows". Switch it off there or in Task Manager. If you move the folder, switch it on again |
| Let the dock replace the Windows taskbar | Right-click the bar or dock, then "Dock replaces the taskbar". Choose it again, or exit, to get the taskbar back |
| Change the desktop icons, or put the old ones back | Right-click the bar or dock, then "Pixel-art desktop icons". Shortcuts shared by all users change for everyone; if Windows refuses, they are left alone |
| Open the Start menu | Click the grid on the dock (when it replaces the taskbar), or press Ctrl+Alt+S |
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

## When the bar and dock show

| On the main screen | The bar and the dock |
|---|---|
| Empty desktop | Open |
| Any window open | Collapsed. Move the cursor to the middle of the top edge for the bar, or the bottom edge for the dock, and three dots appear. Click them, or the gap beside them, to open it; click the gap again to collapse it. The dock also collapses by itself 3.5 seconds after the cursor leaves it |
| Something fullscreen | Off |

While open, the bar redraws when the song or battery changes, when you click it, and once a minute. The dock redraws when one of its apps opens or closes. While collapsed or off, they draw nothing and have no timer. Without a music player, the bar shows only the clock, battery and to-do list.

## Replacing the taskbar

The Windows taskbar is hidden, not removed. A second, sleeping copy of PixelDesk brings it back if the program stops for any reason. If the taskbar is ever missing, start PixelDesk and exit it, or restart Windows Explorer from Task Manager.

Windows' own Start, Search and quick settings keep running, asleep. While the wallpaper is frozen, PixelDesk makes them give back their memory (about 90 MB down to 3 MB on the test PC). Windows loads them again when they are used.

The arrow opens our own panel with the hidden tray icons; left and right clicks go to the real icons. Windows gives this list only while its own panel is shown, so that panel is shown outside the screen, by a second copy of the program that ends when ours closes. Icons set to always show on the Windows taskbar are not in the list. If Windows has no list yet, the arrow shows the real taskbar for a moment instead. Not included: badges and progress on icons, pinning from the dock, pinned Microsoft Store apps (they do appear while open), and taskbars on other screens.

## Code

| File in `src` | Job |
|---|---|
| `Program.cs` | Start, and the list of scenes |
| `DesktopApp.cs` | Joins the parts and runs the checks |
| `QuietGate.cs` | The 10-second rule and its limits |
| `DesktopView.cs`, `LoadMeter.cs`, `SystemSignals.cs`, `RefreshSignal.cs` | What the rule looks at |
| `WallpaperWindow.cs` | The window under the desktop icons |
| `EdgePanel.cs`, `EdgeStrip.cs` | How the bar and dock float, collapse and open; the invisible strip at the edge |
| `DesktopBar.cs`, `Dock.cs` | The bar and the dock |
| `PanelView.cs`, `BarView.cs`, `DockView.cs`, `Sheet.cs` | Their layouts, and the small pictures they are drawn on |
| `DockApps.cs`, `PixelIcon.cs`, `IconCache.cs` | The pinned and open apps and their windows; icons to pixel art; the file that keeps the dock's icons (`dock.cache`), without those of removed apps |
| `DesktopIcons.cs` | Changes the desktop shortcuts' icons, and undoes it |
| `StartMenu.cs`, `StartView.cs`, `AppList.cs` | The Start menu, its layout, and the list of apps. A second copy of the program makes the icons and ends, so that Windows' icon code does not stay in memory |
| `TrayPanel.cs`, `TrayView.cs`, `TrayReader.cs` | The hidden apps panel, its layout, and the second copy that reads and clicks the real icons |
| `SearchPanel.cs`, `SearchView.cs`, `FileFinder.cs` | Search, its layout, and the second copy that asks Windows' index |
| `QuickSettings.cs`, `QuickView.cs`, `Controls.cs` | Quick settings, its layout, and the sound, brightness, Wi-Fi and Bluetooth controls |
| `NoticePanel.cs`, `NoticeView.cs`, `Notices.cs` | Notifications and calendar, their layout, and reading Windows' list |
| `TaskPanel.cs`, `TaskView.cs` | Task View and its layout |
| `Preview.cs`, `WindowCards.cs` | What appears when the cursor rests on the dock; the window cards and live pictures that it shares with Task View |
| `PixelMenu.cs` | The right-click menus |
| `Flyout.cs` | What these panels and menus share: opening, taking the keyboard, and closing |
| `LockPicture.cs` | The still picture on the lock screen, and putting the old one back |
| `WindowsParts.cs` | Makes the replaced parts of Windows give back their memory |
| `WindowsLook.cs` | The switch for PixelSkin, a separate program that is not included here |
| `StartUp.cs` | The start-with-Windows switch |
| `Taskbar.cs` | Hides the Windows taskbar and brings it back |
| `WindowWatch.cs` | Tells the bar and dock when other windows open, close or change size |
| `MediaLink.cs`, `TodoList.cs` | Song and buttons through Windows; the to-do file |
| `Window.cs`, `TrayIcon.cs`, `Native.cs` | Plain Windows windows, timers, tray icon and system calls. Windows Forms did the same but cost about 12 MB |
| `Canvas.cs`, `Scene.cs`, `Kit.cs` | Drawing tools, 480 x 270 pixels, and pieces that scenes share |
| The other files | One scene each |

`PixelDesk.exe --render DIR` saves pictures of every scene and of the bar. `PixelDesk.exe --log FILE` records each start, freeze and wait.
