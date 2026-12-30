// OhmDeskside - 喇叭檢查：--soundtest 結果.txt。鬧鐘時間、聽懂句子、用電腦聲音念給辨識器聽、靜音播放、YouTube
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace OhmDeskside {
  static class SoundTest {
    static int bad; static readonly StringBuilder o = new StringBuilder(); static void Ok(string n, bool v) { if (!v) bad++; o.AppendLine((v ? "ok    " : "FAIL  ") + n); }
    static void Wait(int ms, Func<bool> stop) { DispatcherFrame f = new DispatcherFrame(); int n = 0; DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) }; t.Tick += delegate { n += 100; if (n >= ms || stop != null && stop()) { t.Stop(); f.Continue = false; } }; t.Start(); Dispatcher.PushFrame(f); }
    public static int Run(string outFile, string tubeId, string mv) {
      Lang.Zh = true; string keep = Store.Dir, tmp = Path.Combine(Path.GetTempPath(), "deskside-snd-" + Store.NewId()); Store.Dir = tmp; Directory.CreateDirectory(tmp);
      try {
        DateTime now = new DateTime(2026, 12, 30, 18, 4, 20); List<Track> tr = new List<Track> { new Track { id = "a", name = "晨光", path = "x" }, new Track { id = "y", name = "YouTube 測試", tube = "aaaaaaaaaaa" } };   // 週三
        string[][] c = { new[] { "明天早上七點叫我起床", "set 12-31 07:00 bell" }, new[] { "嗨歐姆 明天早上 六點 半 放歌", "set 12-31 06:30 song" }, new[] { "七點叫我起床", "set 12-31 07:00 bell" }, new[] { "七點叫我", "set 12-30 19:00 bell" }, new[] { "六點叫我", "set 12-31 06:00 bell" }, new[] { "晚上十點十五分播放晨光", "set 12-30 22:15 a" }, new[] { "晚上十二點提醒我", "set 12-31 00:00 bell" }, new[] { "下午兩點零五提醒我", "set 12-31 14:05 bell" }, new[] { "中午十二點放音樂", "set 12-31 12:00 song" }, new[] { "二十三點五十九分的鬧鐘", "set 12-30 23:59 bell" }, new[] { "星期五早上八點叫我", "set 01-01 08:00 bell" }, new[] { "星期三早上八點叫我", "set 01-06 08:00 bell" }, new[] { "後天下午三點提醒我", "set 01-01 15:00 bell" }, new[] { "每天早上七點放歌", "days127 12-31 07:00 song" }, new[] { "平日早上六點四十五分叫我", "days62 12-31 06:45 bell" }, new[] { "每週日上午九點放歌", "days1 01-03 09:00 song" }, new[] { "十分鐘後叫我", "set 12-30 18:15 bell" }, new[] { "一個半小時後提醒我", "none" }, new[] { "半小時後放歌", "set 12-30 18:35 song" }, new[] { "兩小時後叫我", "set 12-30 20:05 bell" }, new[] { "再睡五分鐘", "snooze" }, new[] { "停止", "stop" }, new[] { "取消鬧鐘", "cancel" }, new[] { "取消全部鬧鐘", "cancelall" }, new[] { "現在幾點", "time" }, new[] { "鬧鐘設幾點", "next" }, new[] { "播放晨光", "play a" }, new[] { "播放YouTube", "play y" }, new[] { "放歌", "play" }, new[] { "下一首", "nextsong" }, new[] { "大聲一點", "louder" }, new[] { "今天天氣很好", "" } };
        foreach (string[] x in c) { if (x[1] == "none") continue; Order r = Hear.Parse(x[0], now, tr); string g = r.Do; if (r.Do == "set") g = (r.Alarm.days != 0 ? "days" + r.Alarm.days : "set") + " " + Clock.Next(r.Alarm, now).ToString("MM-dd HH:mm") + " " + r.Alarm.sound; else if (r.Do == "play" && r.Track != null) g += " " + r.Track.id; Ok("聽懂「" + x[0] + "」" + (g == x[1] ? "" : " 要 " + x[1] + " 得到 " + g), g == x[1]); }
        Ok("YouTube 網址", Hear.TubeId("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=3") == "dQw4w9WgXcQ" && Hear.TubeId("https://youtu.be/dQw4w9WgXcQ?si=1") == "dQw4w9WgXcQ" && Hear.TubeId("https://www.youtube.com/shorts/dQw4w9WgXcQ") == "dQw4w9WgXcQ" && Hear.TubeId("https://example.com/") == null);
        // 鬧鐘會響、只響一次、再睡、停止（音量 0）
        SoundData d = Store.LoadSound(); d.volume = .2; SpeakerView v = new SpeakerView(d, false); d.volume = .2; v.Radio.Volume = 0.16; int rang = 0, over = 0; v.Rang = delegate { rang++; }; v.RingOver = delegate { over++; }; DateTime t0 = DateTime.Now.AddDays(1).Date.AddHours(6).AddMinutes(59).AddSeconds(58);
        d.alarms.Add(new Alarm { id = "1", h = 7, m = 0, days = 0, date = t0.ToString("yyyy-MM-dd"), on = true, sound = "bell" }); v.Beat(t0); v.Beat(t0.AddSeconds(1)); Ok("時間沒到不響", rang == 0); v.Radio.Volume = .0; v.Beat(t0.AddSeconds(2)); v.Radio.Volume = 0; Ok("時間到會響", rang == 1 && v.Ringing != null); Wait(2500, null); Ok("鐘聲真的在播", v.Radio.Playing && v.Radio.Seconds > .5); v.Radio.Volume = 0; v.Beat(t0.AddSeconds(3)); Ok("只響一次", rang == 1 && !d.alarms[0].on);
        v.Snooze(5); Ok("再睡五分鐘", over == 1 && v.Ringing == null && d.alarms.Any(delegate(Alarm a) { return a.name == "snooze" && a.on; }) && !v.Radio.Playing); v.Ring(new Alarm { sound = "missing", h = 1 }, DateTime.Now); v.Radio.Volume = 0; Ok("歌不見了改用鐘聲", v.Radio.Title == "鐘聲"); v.StopRing(); Ok("停止", !v.Radio.Playing && over == 2);
        // 播檔案、暫停、下一首、播完接下一首
        v.AddFiles(new[] { Chime.FileOf("wood"), Chime.FileOf("glass"), Path.Combine(tmp, "x.txt") }); Ok("加歌，不是音樂的略過", d.tracks.Count == 2); Ok("認得 MV 檔", new Track { path = @"C:\a\b.MP4" }.Film() && !new Track { path = "c.mp3" }.Seen() && Hear.Parse("嗨歐姆播放MV", now, new List<Track> { new Track { id = "m", path = @"C:\a.mp4", name = "x" } }).Track.id == "m"); v.Radio.Play(d.tracks[0]); Wait(1800, null); Ok("播歌", v.Radio.Seconds > .5); v.Radio.Part = .97; Wait(2500, delegate { return v.Radio.Now == d.tracks[1]; }); Ok("播完接下一首", v.Radio.Now == d.tracks[1]); v.Radio.Toggle(); double s1 = v.Radio.Seconds; Wait(700, null); Ok("暫停", Math.Abs(v.Radio.Seconds - s1) < .3); v.Radio.Stop();
        // 聲控：用三種電腦聲音念，存成音檔給辨識器聽
        if (Voice.Can) {
          string[] say = { "嗨歐姆，明天早上七點放歌", "嗨歐姆，十分鐘後叫我", "嗨歐姆，每天早上六點半叫我起床", "停止", "再睡五分鐘", "嗨歐姆，下一首", "嗨歐姆，現在幾點", "嗨歐姆，取消鬧鐘", "嗨歐姆，晚上九點四十五分提醒我" }; int hit = 0, all = 0; StringBuilder miss = new StringBuilder();
          using (SpeechSynthesizer m = new SpeechSynthesizer()) foreach (InstalledVoice iv in m.GetInstalledVoices().Where(delegate(InstalledVoice z) { return z.VoiceInfo.Culture.Name == "zh-TW"; })) { m.SelectVoice(iv.VoiceInfo.Name); foreach (string s in say) { string w = Path.Combine(tmp, "v" + all + ".wav"); m.SetOutputToWaveFile(w); m.Speak(s); m.SetOutputToNull(); all++; using (Voice e = new Voice()) { float sure = 0; string got = e.Start(tr, w) ? e.Once(out sure) : "打不開 " + e.Error; Order a = Hear.Parse(got, now, tr), b = Hear.Parse(s, now, tr); if (a.Do == b.Do && (a.Do != "set" || a.When == b.When) && sure > .5) hit++; else miss.AppendLine("      " + iv.VoiceInfo.Name + " 念「" + s + "」聽成「" + got + "」" + sure.ToString("0.00")); } } }
          Ok("聲控聽對 " + hit + "／" + all, hit >= all * .85); o.Append(miss);
          string noise = Path.Combine(tmp, "n.wav"); using (SpeechSynthesizer m = new SpeechSynthesizer()) { m.SelectVoiceByHints(VoiceGender.NotSet, VoiceAge.NotSet, 0, new System.Globalization.CultureInfo("zh-TW")); m.SetOutputToWaveFile(noise); m.Speak("今天的影片要介紹三種預算怎麼配電腦，大家記得訂閱"); m.SetOutputToNull(); } using (Voice e = new Voice()) { float sure; e.Start(tr, noise); string got = e.Once(out sure); Ok("平常講話不會被當成指令（" + got + " " + sure.ToString("0.00") + "）", !(got.Contains("歐姆") && sure >= .6)); }
        } else o.AppendLine("這台沒有中文語音，跳過聲控");
        if (tubeId != null) {
          TubeWindow.Quiet = true; string err = null; bool on = false; TubeWindow w = new TubeWindow(tubeId, 0); w.Trouble = delegate(string s) { err = s; }; double pos = 0; w.Tick = delegate(double a, double b) { pos = a; }; w.State = delegate(bool x) { if (x) on = true; }; w.Show(); Wait(35000, delegate { return pos > 3 || err != null; }); Ok("YouTube 播放到第 " + pos.ToString("0.0") + " 秒 " + err, on && pos > 1);
          System.Drawing.Rectangle big = new System.Drawing.Rectangle(-31000, -31000, 1920, 1080); w.Resized = delegate { w.Put(-31000, -31000, 440, 248, big, true); }; int small = (int)w.ActualWidth;
          w.Do("full", 0); Wait(2500, null); Ok("喇叭的鍵：放大", w.Big && w.ActualWidth > small * 1.7); System.Threading.Tasks.Task sn = w.Snap(outFile + ".full.png"); Wait(4000, delegate { return sn.IsCompleted; }); w.Do("full", 0); Wait(800, null); Ok("再按一次還原", !w.Big && w.ActualWidth <= small + 2);
          w.Press(); Wait(1500, null); Ok("在影片上連按兩下：放大", w.Big); w.Press(); Wait(1500, null); Ok("再按還原", !w.Big); w.Do("full", 1); Wait(500, null); w.Press(); Wait(1500, null); Ok("用喇叭放大後，連按兩下影片也能還原", !w.Big); w.Press(); Wait(1200, null); w.Do("full", -1); Wait(1200, null); Ok("連按兩下放大後，喇叭或聲控也能還原", !w.Big); double p0 = pos; Wait(2500, null); Ok("切換後還在播", pos > p0);
          if (mv != null) {
            double len = 0; bool ended = false; string trouble = null; on = false; pos = 0; w.Trouble = delegate(string s) { trouble = s; }; w.Ended = delegate { ended = true; }; w.Tick = delegate(double a, double b) { pos = a; len = b; }; System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); w.Do("full", 1); w.Load(mv); Wait(15000, delegate { return on && pos > .5 || trouble != null; }); Ok("從 YouTube 換成 MV 檔，" + sw.ElapsedMilliseconds + " 毫秒開始播，長度 " + (int)len + " 秒 " + trouble, on && len > 1); Ok("連播時保持全螢幕", w.Big); System.Threading.Tasks.Task s3 = w.Snap(outFile + ".mv.png"); Wait(4000, delegate { return s3.IsCompleted; });
            w.Do("seek", .5); Wait(2500, null); Ok("拉到一半", Math.Abs(pos - len / 2) < 5); w.Do("pause", 0); Wait(1200, null); double p1 = pos; Wait(1500, null); Ok("暫停", Math.Abs(pos - p1) < .1); w.Do("play", 0); Wait(1500, null); Ok("繼續", pos > p1 + .5); w.Press(); Wait(1200, null); Ok("MV 連按兩下還原", !w.Big); w.Press(); Wait(1200, null); Ok("MV 連按兩下放大", w.Big); w.Do("seek", .995); Wait(9000, delegate { return ended; }); Ok("播完會接下一個", ended);
            string bad1 = Path.Combine(tmp, "壞掉 #1.mp4"); File.WriteAllText(bad1, "x"); trouble = null; w.Load(bad1); Wait(5000, delegate { return trouble != null; }); Ok("壞檔會說明：" + trouble, trouble != null); string odd = Path.Combine(tmp, "it's 100% 我的歌 #2.mp4"); File.Copy(mv, odd); pos = 0; on = false; w.Load(odd); Wait(8000, delegate { return on && pos > .5; }); Ok("檔名有特殊符號也能播", on && pos > .5); w.Load(tubeId); on = false; pos = 0; Wait(20000, delegate { return on && pos > 1; }); Ok("再換回 YouTube", on);
          }
          w.Bye(); Wait(1500, null); w.Do("pause", 0); Wait(800, null); w.Bye(); Wait(500, null);
        }
      } catch (Exception e) { bad++; o.AppendLine("FAIL  " + e); }
      finally { Store.Dir = keep; try { Directory.Delete(tmp, true); } catch { } }
      o.AppendLine(bad == 0 ? "全部通過" : bad + " 項沒過"); File.WriteAllText(outFile, o.ToString(), new UTF8Encoding(true)); return bad;
    }
  }
}
