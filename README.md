# OhmDeskside

**Your desktop files on the left, your notes on the right. One small exe for Windows.**
桌面左邊整理檔案，右邊記事情。一個小執行檔，免安裝。

![OhmDeskside in use](docs/demo.webp)

Most desktops end up as a wall of icons, and sticky-note apps end up forgotten behind other windows.
OhmDeskside puts both on the desktop itself, where you already look.

![The same files before and after](docs/before-after.jpg)

## What it does / 功能

- **Sorts your desktop into tabs.** Apps, documents, pictures and folders. Turn the wheel over the tabs to switch.
  自動把桌面分成程式、檔案、資料夾，滾輪換頁。
- **Never touches your files.** It only reads and opens them. Nothing is moved, renamed or deleted.
  只讀取和開啟，不搬、不改名、不刪除。
- **To-dos and paper notes.** Type, press Enter, done. Deleting can be undone.
  待辦和便利貼，刪錯可以復原。
- **Stays on the desktop.** Always behind your windows, on the first or second screen, each with its own scaling.
  固定在桌面，不蓋住其他視窗，可以切換到第二螢幕。
- **Change the desktop picture in one click.** Each picture shows whether it is sharp enough for your screen.
  點一張圖就換桌面圖，會標示夠不夠清楚。
- **Light.** One 140 KB exe. About 100 MB of memory, no CPU while idle, opens in about a second (measured on a 4K desktop).
  放著不動不吃 CPU，約一秒打開。
- **Local only.** No account, no network access, no telemetry.
  不連網、不用帳號，資料都在自己電腦裡。

![Choose a desktop picture](docs/picture.jpg)

## Run / 使用

Needs Windows 10 or 11, 64-bit. It uses the .NET Framework 4.8 that Windows already includes.
Tested on Windows 11 only.

Download the zip from Releases, unzip, and run `OhmDeskside.exe`.
The exe is not code-signed, so Windows SmartScreen may warn you the first time. You can also build it yourself.

| Action | How |
|---|---|
| Open a file | Double-click |
| Put an icon in another tab | Drag it onto the tab name, or right-click |
| Hide / show everything | `Ctrl+Alt+D` |
| Other screen, start with Windows, quit | Tray icon menu |

While it runs, the normal desktop icons are hidden. They come back when you quit.
If the program was killed and the icons are missing, start it again and quit normally, or run `OhmDeskside.exe --restore`.
Changing the picture turns off Windows Spotlight, because Windows allows only one of the two.

Settings and notes are plain JSON in `%APPDATA%\OhmDeskside`.

## Build / 自己編譯

No SDK, no NuGet, no Visual Studio. The script uses the C# compiler that ships with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
dist\OhmDeskside.exe --selftest result.txt   # sorting and saving
dist\OhmDeskside.exe --uitest result.txt     # clicks and typing, off-screen
dist\OhmDeskside.exe --bench result.txt      # redraw time, frame rate, memory
```

`--shot out.png` draws the layout to a picture without opening a window.

## Not included / 沒有做的

Moving files between tabs on disk, the full Explorer right-click menu, and virtual-desktop support.
If you want fences you can place freely, look at [PecoFence](https://github.com/DayuanJiang/PecoFence).

## License

Code: MIT. The four pictures in `wallpapers/` were made with ChatGPT image generation and upscaled with Real-ESRGAN; you may use them freely.
