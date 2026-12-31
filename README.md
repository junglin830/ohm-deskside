![歐姆 AI 電腦工作室 Ohm AI Computer Studio](docs/logo.png)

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
- **Your files stay where they are.** Tabs only change how things are shown. Double-click and right-click work as they do on the normal desktop, so a file moves, gets renamed or is deleted only when you do it yourself.
  分頁只改變顯示，檔案留在原位。點兩下、右鍵選單和原本的桌面一樣，只有你自己動手才會搬移、改名或刪除。
- **Finds, opens and names.** `Ctrl+Alt+F` finds files. A "most used" tab, one-click groups that open several things at once, and name suggestions for files called "New Text Document".
  找檔案、常用、一鍵開一組，還會幫「新增文字文件」建議名字（只在自己電腦讀內容）。
- **To-dos and paper notes.** Type, press Enter, done. Write "call Amy at 3pm tomorrow" and it reminds you then. Repeats by day, week or month. Deleting can be undone.
  待辦和便利貼，寫到時間就會提醒，可以每天、每週、每月重複，刪錯可以復原。
- **Stays on the desktop.** Always behind your windows, on the first or second screen, each with its own scaling.
  固定在桌面，不蓋住其他視窗，可以切換到第二螢幕。
- **Change the desktop picture in one click.** Each picture shows whether it is sharp enough for your screen.
  點一張圖就換桌面圖，會標示夠不夠清楚。
- **A calendar you want to look at.** Lunar dates, solar terms and Taiwan holidays, with a small landscape that follows the real time, weather and moon. Fold it to one week.
  月曆有農曆、節氣和節日，上面的風景跟著時間、天氣和月相改變，可以縮成一週。
- **Weather.** Now, the next 24 hours, seven days, and when rain starts, for any place.
  現在、24 小時、七天，地區自己選。
- **A speaker that is also an alarm clock.** Plays your music and video files and YouTube links, in lists you can sort. Eight looks, a sleep timer, a focus timer, and a slim mode. Double-click a video for full screen.
  喇叭可以播音樂、影片檔和 YouTube，有八款外觀、定時關、番茄鐘和簡單模式，影片連按兩下全螢幕。
- **A twin-bell clock for hard mornings.** It rocks side to side and rings at full volume, then puts your volume back.
  雙鈴圓鐘會左右搖、開到最大聲，關掉後音量會還原。
- **Set alarms by talking, stop them by talking.** Click the microphone and say 「明天早上七點叫我起床」 or 「每週一三五十點二十分」. While it rings, say 「停止」. Mandarin only. See "Better voice recognition" below.
  按麥克風用說的設鬧鐘，響的時候說「停止」就停。只聽得懂中文。
- **Dictate notes.** The microphone on each note opens Windows voice typing.
  紙條上的麥克風會叫出 Windows 語音輸入。
- **Put it where you like.** Drag any part, or hide it and call it back from the edge of the screen.
  每一塊都能拖，也能收起來，從螢幕邊的小把手叫回。
- **Light.** About 180 MB of memory and almost no CPU while idle, opens in one to two seconds (measured on a 4K desktop). Playing a video adds roughly 600 MB, which is released when it stops.
  記憶體約 180 MB，放著不動幾乎不吃 CPU；播影片時約多用 600 MB，關掉就還回去。

![The speaker playing a video, and setting an alarm](docs/speaker.jpg)

![The twin-bell clock standing on the speaker](docs/clock.jpg)

![Choose a desktop picture](docs/picture.jpg)

## Run / 使用

Needs Windows 10 or 11, 64-bit. It uses the .NET Framework 4.8 that Windows already includes.
Tested on Windows 11 only. Videos use the WebView2 runtime that comes with Windows 11 and Edge. Built-in voice control needs the Chinese (Taiwan) speech pack.

Download the zip from Releases, unzip everything into one folder, and run `OhmDeskside.exe`.
The exe is not code-signed, so Windows SmartScreen may warn you the first time. You can also build it yourself.

| Action | How |
|---|---|
| Open a file | Double-click |
| Put an icon in another tab | Drag it onto the tab name, or right-click |
| Add music or videos | Drop files on the speaker, or paste a YouTube link in its list |
| Full-screen video | Double-click it. `Esc` to leave |
| Move a part | Drag the empty tab bar, the landscape, or the speaker body. Double-click to send it back |
| Find a file | `Ctrl+Alt+F` |
| Bring the left side, speaker or notes to the front | `Ctrl+Alt+1`, `2`, `3` |
| Change the weather place | Click the weather |
| Hide / show everything | `Ctrl+Alt+D` |
| Other screen, start with Windows, about, quit | Tray icon menu |

While it runs, the normal desktop icons are hidden. They come back when you quit.
If the program was killed and the icons are missing, start it again and quit normally, or run `OhmDeskside.exe --restore`.
Changing the picture turns off Windows Spotlight, because Windows allows only one of the two.

### Better voice recognition (optional) / 讓它聽得更準

The speech engine in Windows can only pick from fixed sentences, and it often gets times wrong. If [faster-whisper](https://github.com/SYSTRAN/faster-whisper) is installed, OhmDeskside uses that instead. It runs on the processor, offline, only while listening, and keeps no recordings. Saying "stop" to a ringing alarm needs this.

Install Python 3 from [python.org](https://www.python.org/) for the current user (the default choice), then:

```powershell
pip install faster-whisper sounddevice pypinyin opencc-python-reimplemented
python -c "from faster_whisper import WhisperModel; WhisperModel('small')"
```

The second line downloads the speech model once. Restart OhmDeskside afterwards.
沒有裝也能用，只是會用 Windows 內建的語音，比較容易聽錯，也不能用說的關鬧鐘。

Alarms ring only while the program is running and the computer is awake. When an alarm is set, OhmDeskside keeps the computer from sleeping; you can turn that off in the alarm list.

Settings and notes are plain JSON in `%APPDATA%\OhmDeskside`.

## Privacy / 連網說明

No account and no telemetry. Your files and notes stay on your computer. It goes online only for:

- **Weather**, every 30 minutes: the coordinates of the chosen place go to [MET Norway](https://api.met.no/). The default place is Taipei.
- **Place search**, only when you type a place name: [OpenStreetMap Nominatim](https://nominatim.openstreetmap.org/).
- **YouTube**, only when you play a link, through its official player.
- **Voice typing** is a Windows feature. Microsoft processes that speech online.

除了天氣、找地名、播 YouTube 和 Windows 語音輸入，其他功能都不連網。

The microphone is off until you click it. If the optional speech model is installed, it also opens while an alarm rings, so you can say "stop", and closes right after.
麥克風平常是關的，按了才開；有裝語音模型時，鬧鐘響的期間也會開，停了就關。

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

Virtual-desktop support, and voice in languages other than Mandarin.
If you want fences you can place freely, look at [PecoFence](https://github.com/DayuanJiang/PecoFence).

## License

Code: MIT. The WebView2 files in `lib/` are from Microsoft, under `lib/WebView2-LICENSE.txt`. Weather data: MET Norway, CC BY 4.0. Place data: © OpenStreetMap contributors, ODbL.
The characters and channel picture shown in the screenshots belong to 歐姆 AI 電腦工作室 and are not covered by the MIT license. The four pictures in `wallpapers/` were made with ChatGPT image generation and upscaled with Real-ESRGAN; you may use them freely.
