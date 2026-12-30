# OhmDeskside

**Your desktop files on the left, your notes on the right, a speaker with an LED clock in between. For Windows.**
桌面左邊整理檔案，右邊記事情，中間一台會報時、播歌、當鬧鐘的喇叭。免安裝。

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
- **A speaker that is also an alarm clock.** Plays your music and video files and YouTube links. Double-click a video for full screen. Alarms ring with a chime or a song, once or on chosen days. Drag the speaker anywhere on the screen.
  喇叭可以播音樂、影片檔和 YouTube，影片連按兩下全螢幕；鬧鐘可以選鐘聲或歌；整台可以拖著走。
- **Voice control in Mandarin, off by default.** "嗨歐姆，明天早上七點放歌". It runs on your computer and nothing is recorded.
  聲控預設關閉，在自己電腦上辨識，不錄音。目前只聽得懂中文（台灣）。
- **Dictate notes.** The microphone on each note opens Windows voice typing.
  紙條上的麥克風會叫出 Windows 語音輸入。
- **Weather next to the date.** Temperature, the next 24 hours, and when rain starts.
  日期旁邊有天氣，可以換地區。
- **Light.** About 100 MB of memory and almost no CPU while idle, opens in one to two seconds (measured on a 4K desktop). Playing a video adds roughly 600 MB, which is released when it stops.
  放著不動幾乎不吃 CPU；播影片時約多用 600 MB，關掉就還回去。

![The speaker playing a video, and setting an alarm](docs/speaker.jpg)

![Choose a desktop picture](docs/picture.jpg)

## Run / 使用

Needs Windows 10 or 11, 64-bit. It uses the .NET Framework 4.8 that Windows already includes.
Tested on Windows 11 only. Videos use the WebView2 runtime that comes with Windows 11 and Edge. Voice control needs the Chinese (Taiwan) speech pack.

Download the zip from Releases, unzip everything into one folder, and run `OhmDeskside.exe`.
The exe is not code-signed, so Windows SmartScreen may warn you the first time. You can also build it yourself.

| Action | How |
|---|---|
| Open a file | Double-click |
| Put an icon in another tab | Drag it onto the tab name, or right-click |
| Add music or videos | Drop files on the speaker, or paste a YouTube link in its list |
| Full-screen video | Double-click it. `Esc` to leave |
| Move the speaker | Drag its body. Double-click it to send it back |
| Change the weather place | Click the weather |
| Hide / show everything | `Ctrl+Alt+D` |
| Other screen, start with Windows, quit | Tray icon menu |

While it runs, the normal desktop icons are hidden. They come back when you quit.
If the program was killed and the icons are missing, start it again and quit normally, or run `OhmDeskside.exe --restore`.
Changing the picture turns off Windows Spotlight, because Windows allows only one of the two.

Alarms ring only while the program is running and the computer is awake. When an alarm is set, OhmDeskside keeps the computer from sleeping; you can turn that off in the alarm list.

Settings and notes are plain JSON in `%APPDATA%\OhmDeskside`.

## Privacy / 連網說明

No account and no telemetry. Your files and notes stay on your computer. It goes online only for:

- **Weather**, every 30 minutes: the coordinates of the chosen place go to [MET Norway](https://api.met.no/). The default place is Taipei.
- **Place search**, only when you type a place name: [OpenStreetMap Nominatim](https://nominatim.openstreetmap.org/).
- **YouTube**, only when you play a link, through its official player.
- **Voice typing** is a Windows feature. Microsoft processes that speech online.

除了天氣、找地名、播 YouTube 和 Windows 語音輸入，其他功能都不連網。

## Build / 自己編譯

No SDK, no NuGet, no Visual Studio. The script uses the C# compiler that ships with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
dist\OhmDeskside.exe --selftest result.txt   # sorting and saving
dist\OhmDeskside.exe --uitest result.txt     # clicks and typing, off-screen
dist\OhmDeskside.exe --soundtest result.txt  # alarms, playback, voice commands (plays sound quietly)
dist\OhmDeskside.exe --bench result.txt      # redraw time, frame rate, memory
```

`--shot out.png` draws the layout to a picture without opening a window.

## Not included / 沒有做的

Moving files between tabs on disk, the full Explorer right-click menu, and virtual-desktop support.
If you want fences you can place freely, look at [PecoFence](https://github.com/DayuanJiang/PecoFence).

## License

Code: MIT. The WebView2 files in `lib/` are from Microsoft, under `lib/WebView2-LICENSE.txt`. Weather data: MET Norway, CC BY 4.0. Place data: © OpenStreetMap contributors, ODbL.
The characters and channel picture shown in the screenshots belong to 歐姆 AI 電腦工作室 and are not covered by the MIT license. The four pictures in `wallpapers/` were made with ChatGPT image generation and upscaled with Real-ESRGAN; you may use them freely.
