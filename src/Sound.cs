// OhmDeskside - 喇叭的內在：歌單、播放、鬧鐘、鐘聲、聽懂一句話
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace OhmDeskside {
  public class Track { public string id { get; set; } public string name { get; set; } public string path { get; set; } public string tube { get; set; }
    public static readonly string[] Films = { ".mp4", ".m4v", ".mov", ".webm", ".mkv" };   // 自己的 MV 檔
    public bool Film() { return tube == null && path != null && Films.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant()); }
    public bool Seen() { return tube != null || Film(); }   // 有畫面的：用影片小螢幕播
  }   // path 是檔案，tube 是 YouTube 影片代號
  public class Alarm {
    public string id { get; set; } public int h { get; set; } public int m { get; set; } public int days { get; set; }   // 位元 0=週日…6=週六；0 表示只響一次
    public string date { get; set; } public bool on { get; set; } public string sound { get; set; } public string name { get; set; }
  }
  public class SoundData { public List<Track> tracks { get; set; } public List<Alarm> alarms { get; set; } public double volume { get; set; } public bool voice { get; set; } public bool awake { get; set; } public string last { get; set; } }

  static class Clock {
    static readonly string[] W = { "日", "一", "二", "三", "四", "五", "六" }; static readonly string[] E = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    public static DateTime Next(Alarm a, DateTime now) {   // 比 now 晚的下一次；沒有就回 MaxValue
      if (!a.on) return DateTime.MaxValue; DateTime d;
      if (a.days == 0) {
        if (a.date != null && DateTime.TryParseExact(a.date, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d)) { d = d.AddHours(a.h).AddMinutes(a.m); return d > now ? d : DateTime.MaxValue; }
        d = now.Date.AddHours(a.h).AddMinutes(a.m); return d > now ? d : d.AddDays(1);
      }
      for (int i = 0; i < 8; i++) { d = now.Date.AddDays(i).AddHours(a.h).AddMinutes(a.m); if (d > now && (a.days >> (int)d.DayOfWeek & 1) == 1) return d; }
      return DateTime.MaxValue;
    }
    public static void Once(Alarm a, DateTime now) { a.days = 0; a.date = null; DateTime d = now.Date.AddHours(a.h).AddMinutes(a.m); if (d <= now) d = d.AddDays(1); a.date = d.ToString("yyyy-MM-dd"); }
    public static string Say(DateTime t, DateTime now) {
      int n = (t.Date - now.Date).Days; string day = n == 0 ? Lang.T("今天", "Today") : n == 1 ? Lang.T("明天", "Tomorrow") : n < 7 ? Lang.T("週" + W[(int)t.DayOfWeek], E[(int)t.DayOfWeek]) : t.ToString("M/d");
      return day + " " + t.ToString("HH:mm");
    }
    public static string Speak(DateTime t, DateTime now) {   // 給朗讀用
      int n = (t.Date - now.Date).Days; string day = n == 0 ? "今天" : n == 1 ? "明天" : "星期" + W[(int)t.DayOfWeek]; int h = t.Hour, k = h % 12 == 0 ? 12 : h % 12;
      return day + (h < 5 ? "凌晨" : h < 11 ? "早上" : h < 13 ? "中午" : h < 18 ? "下午" : "晚上") + k + "點" + (t.Minute == 0 ? "" : t.Minute == 30 ? "半" : t.Minute + "分");
    }
    public static string Days(Alarm a) {
      if (a.days == 0) return Lang.T("只響一次", "Once"); if (a.days == 127) return Lang.T("每天", "Every day"); if (a.days == 62) return Lang.T("平日", "Weekdays"); if (a.days == 65) return Lang.T("週末", "Weekend");
      List<string> l = new List<string>(); for (int i = 1; i <= 7; i++) if ((a.days >> (i % 7) & 1) == 1) l.Add(Lang.Zh ? W[i % 7] : E[i % 7]); return Lang.T("週", "") + string.Join(Lang.T("、", ", "), l.ToArray());
    }
  }

  // 一句話 -> 要做什麼
  class Order { public string Do = ""; public Alarm Alarm; public DateTime When; public Track Track; }
  static class Hear {
    const string N = "[零〇一二兩三四五六七八九十0-9]+";
    static readonly Regex At = new Regex("(今天|明天|後天|每天|平日|週末|每?(?:週|星期|禮拜)[一二三四五六日天])?(?:的)?(凌晨|清晨|早上|上午|中午|下午|傍晚|晚上)?(" + N + ")(?:點|:|：)(半|整|" + N + "分?)?"), In = new Regex("(半|" + N + ")個?(小時|分鐘)(半)?(?:之)?後");
    public static int Num(string s) {
      int v; if (int.TryParse(s, out v)) return v; s = s.Replace("〇", "零").Replace("兩", "二"); const string d = "零一二三四五六七八九"; int i = s.IndexOf('十');
      if (i < 0) { v = 0; foreach (char c in s) v = v * 10 + d.IndexOf(c); return v; }
      int hi = i == 0 ? 1 : d.IndexOf(s[i - 1]), lo = i + 1 < s.Length ? d.IndexOf(s[s.Length - 1]) : 0; return hi * 10 + lo;
    }
    static bool Has(string s, params string[] w) { return w.Any(delegate(string x) { return s.Contains(x); }); }
    public static Track Find(string s, List<Track> l) { return l.Where(delegate(Track t) { string n = Clean(t.name); return n.Length > 1 && s.Contains(n); }).OrderByDescending(delegate(Track t) { return t.name.Length; }).FirstOrDefault(); }
    public static string Clean(string s) { return Regex.Replace(s ?? "", "[\\s　,，。.!！?？、「」()（）\\-_|｜]", ""); }
    public static Order Parse(string text, DateTime now, List<Track> tracks) {
      string s = Clean(text).Replace("嗨歐姆", "").Replace("歐姆鬧鐘", ""); Order o = new Order(); o.Track = Find(s, tracks); bool song = o.Track != null || Has(s, "放歌", "音樂", "播歌", "播放");
      Match m = In.Match(s);
      if (m.Success) {
        double min = (m.Groups[1].Value == "半" ? .5 : Num(m.Groups[1].Value)) + (m.Groups[3].Success ? .5 : 0); if (m.Groups[2].Value == "小時") min *= 60; if (min <= 0 || min > 1440) return o;
        DateTime t = now.AddMinutes(min); if (t.Second > 0) t = t.AddSeconds(60 - t.Second); o.When = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
        o.Do = Has(s, "再睡") ? "snooze" : "set"; o.Alarm = New(o.When.Hour, o.When.Minute, 0, o.When.ToString("yyyy-MM-dd"), song, o.Track); return o;
      }
      if (Has(s, "再睡", "貪睡")) { o.Do = "snooze"; Match k = Regex.Match(s, "(" + N + ")分"); o.When = now.AddMinutes(k.Success ? Math.Max(1, Math.Min(60, Num(k.Groups[1].Value))) : 5); return o; }
      if (Has(s, "取消", "關掉", "刪掉") && Has(s, "鬧鐘", "提醒")) { o.Do = Has(s, "全部", "所有") ? "cancelall" : "cancel"; return o; }
      if (Has(s, "幾點")) { o.Do = Has(s, "鬧鐘", "叫我") ? "next" : "time"; return o; }
      if (Has(s, "全螢幕")) { o.Do = Has(s, "離開", "關掉", "退出", "取消") ? "small" : "full"; return o; }
      if (Has(s, "大聲", "小聲")) { o.Do = Has(s, "大聲") ? "louder" : "softer"; return o; }
      m = At.Match(s);
      if (m.Success) {
        int h = Num(m.Groups[3].Value), mi = 0; string x = m.Groups[4].Value, day = m.Groups[1].Value, p = m.Groups[2].Value; if (x == "半") mi = 30; else if (x != "" && x != "整") mi = Num(x.TrimEnd('分')); if (h > 24 || mi > 59) return o;
        int add = 0; if (h == 24) h = 0;
        if (p != "") { if (Has(p, "凌晨", "清晨", "早上", "上午")) { if (h == 12) h = 0; } else if (p == "中午") { if (h < 4) h += 12; } else if (h == 12 && p == "晚上") { h = 0; add = 1; } else if (h < 12) h += 12; }
        else if (h <= 12) {
          if (Has(s, "起床")) h = h % 12; else if (day != "") { if (h < 6) h += 12; }
          else { DateTime a = now.Date.AddHours(h % 12).AddMinutes(mi), b = a.AddHours(12); h = a > now ? a.Hour : b > now ? b.Hour : a.Hour; }
        }
        int mask = day == "每天" ? 127 : day == "平日" ? 62 : day == "週末" ? 65 : 0; string date = null; DateTime d0 = now.Date;
        if (day.StartsWith("每") && mask == 0) mask = 1 << Dow(day); if (mask != 0 && add == 1) mask = (mask << 1 | mask >> 6) & 127;
        if (mask == 0) {
          if (day == "明天") d0 = d0.AddDays(1); else if (day == "後天") d0 = d0.AddDays(2); else if (day != "" && day != "今天") { int k = (Dow(day) - (int)now.DayOfWeek + 7) % 7; d0 = d0.AddDays(k); if (k == 0 && d0.AddDays(add).AddHours(h).AddMinutes(mi) <= now) d0 = d0.AddDays(7); }
          d0 = d0.AddDays(add); if (d0.AddHours(h).AddMinutes(mi) <= now) d0 = d0.AddDays(1); date = d0.ToString("yyyy-MM-dd");
        }
        o.Do = "set"; o.Alarm = New(h, mi, mask, date, song, o.Track); o.When = Clock.Next(o.Alarm, now); return o;
      }
      if (Has(s, "下一首", "換一首")) o.Do = "nextsong";
      else if (Has(s, "停止", "停下", "關掉", "好了", "起床了", "暫停", "不要播")) o.Do = "stop"; else if (Has(s, "繼續")) o.Do = "resume";
      else if (Has(s, "YouTube", "youtube", "油土伯")) { o.Do = "play"; if (o.Track == null) o.Track = tracks.FirstOrDefault(delegate(Track t) { return t.tube != null; }); }
      else if (Has(s, "MV", "影片")) { o.Do = "play"; if (o.Track == null) o.Track = tracks.FirstOrDefault(delegate(Track t) { return t.Film(); }) ?? tracks.FirstOrDefault(delegate(Track t) { return t.Seen(); }); }
      else if (song) o.Do = "play";
      return o;
    }
    static int Dow(string s) { return Math.Max(0, "日一二三四五六".IndexOf(s.Substring(s.Length - 1).Replace("天", "日"))); }
    static Alarm New(int h, int m, int days, string date, bool song, Track t) { return new Alarm { id = Store.NewId(), h = h, m = m, days = days, date = date, on = true, sound = t != null ? t.id : song ? "song" : "bell", name = "" }; }
    public static string TubeId(string s) { Match m = Regex.Match(s ?? "", "(?:youtu\\.be/|v=|/shorts/|/live/|/embed/)([A-Za-z0-9_-]{11})"); return m.Success ? m.Groups[1].Value : null; }
  }

  // 三種鐘聲：開機後第一次用到才算出來，存成檔案
  static class Chime {
    public static readonly string[] Ids = { "bell", "wood", "glass" };
    public static string Name(string id) { return id == "wood" ? Lang.T("木琴", "Marimba") : id == "glass" ? Lang.T("水晶", "Crystal") : Lang.T("鐘聲", "Bell"); }
    public static string FileOf(string id) {
      string d = Path.Combine(Store.Dir, "sounds"), f = Path.Combine(d, id + ".wav"); if (File.Exists(f)) return f; Directory.CreateDirectory(d);
      const int R = 44100; double[] s = new double[R * 8]; double[][] p = id == "wood" ? new[] { new[] { 1, 1, .5 }, new[] { 3.93, .28, .16 }, new[] { 9.2, .08, .05 } } : id == "glass" ? new[] { new[] { 1, .8, 2.2 }, new[] { 2.76, .34, 1.3 }, new[] { 5.4, .18, .7 }, new[] { 8.93, .07, .35 } } : new[] { new[] { .5, .32, 3.2 }, new[] { 1, .8, 2.4 }, new[] { 1.19, .4, 1.7 }, new[] { 2, .42, 1.3 }, new[] { 2.74, .2, .8 }, new[] { 3.76, .12, .5 } };
      double[][] tune = id == "wood" ? new[] { new[] { 0, 523.25 }, new[] { .22, 659.26 }, new[] { .44, 783.99 }, new[] { .66, 1046.5 }, new[] { 1.1, 783.99 }, new[] { 1.32, 1046.5 }, new[] { 3.2, 523.25 }, new[] { 3.42, 659.26 }, new[] { 3.64, 880 }, new[] { 3.86, 1046.5 }, new[] { 4.3, 880 }, new[] { 4.52, 783.99 } } : id == "glass" ? new[] { new[] { 0, 880.0 }, new[] { .5, 1318.5 }, new[] { 1, 1174.7 }, new[] { 1.5, 1760 }, new[] { 4.0, 880 }, new[] { 4.5, 1318.5 }, new[] { 5, 1567.98 } } : new[] { new[] { 0, 659.26 }, new[] { .8, 523.25 }, new[] { 1.6, 587.33 }, new[] { 2.4, 392.0 }, new[] { 4.4, 392.0 }, new[] { 5.2, 587.33 }, new[] { 6, 659.26 }, new[] { 6.8, 523.25 } };
      foreach (double[] n in tune) for (int i = (int)(n[0] * R), k = 0; i < s.Length + R * 3; i++, k++) { double t = (double)k / R; if (t > 4) break; double v = 0; foreach (double[] q in p) v += q[1] * Math.Exp(-t / q[2] * 2.2) * Math.Sin(2 * Math.PI * n[1] * q[0] * t); s[i % s.Length] += v * Math.Min(1, t * 400) * Math.Min(1, (4 - t) * 5); }   // 尾音繞回開頭，循環時不斷
      double mx = s.Max(delegate(double x) { return Math.Abs(x); });
      using (BinaryWriter w = new BinaryWriter(File.Create(f + ".tmp"))) { w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + s.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(R); w.Write(R * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(s.Length * 2); foreach (double v in s) w.Write((short)(v / mx * 27000)); }
      File.Move(f + ".tmp", f); return f;
    }
  }

  // 播放：檔案用 Windows 內建播放器，YouTube 用官方播放器視窗
  class Radio {
    readonly MediaPlayer mp = new MediaPlayer(); readonly SoundData data; double gain = 1; bool loop; int fails;
    public Track Now; public string Title = ""; public bool Playing; public Action Changed; public Action<string> Trouble; public Action<Track> OpenTube; public Action<string, double> Tube; public double TubePos, TubeLen;
    public Radio(SoundData d) {
      data = d; mp.MediaEnded += delegate { if (loop) { mp.Position = TimeSpan.Zero; mp.Play(); } else Next(); };
      mp.MediaOpened += delegate { fails = 0; };
      mp.MediaFailed += delegate(object s, ExceptionEventArgs e) { string n = Title; if (loop && ringing) { Ring("bell"); return; } if (Trouble != null) Trouble(Lang.T("播不出來：", "Cannot play: ") + n); if (++fails < 3 && data.tracks.Count > 1) Next(); else Stop(); };
    }
    bool ringing; void Tell() { if (Changed != null) Changed(); }
    void Vol() { double v = data.volume * gain; mp.Volume = v; if (Tube != null) Tube("volume", v); }
    public double Volume { get { return data.volume; } set { data.volume = Math.Max(0, Math.Min(1, value)); Vol(); Tell(); } }
    public double Gain { set { gain = value; Vol(); } }
    public void Play(Track t) {
      if (t == null) return; if (t.Film() && !File.Exists(t.path)) { if (Trouble != null) Trouble(Lang.T("找不到檔案：", "File not found: ") + t.name); return; }
      if (Now != null && Now.Seen() && t.Seen()) { } else Quiet(); loop = false;   // 影片接影片：小螢幕不關，全螢幕連播不會縮回來
      Now = t; data.last = t.id; Title = t.name; Playing = true;
      if (t.Seen()) { TubePos = TubeLen = 0; if (OpenTube != null) OpenTube(t); } else { mp.Open(new Uri(t.path)); Vol(); mp.Play(); } Tell();
    }
    void Quiet() { mp.Stop(); mp.Close(); if (Now != null && Now.Seen() && Tube != null) Tube("close", 0); }
    public void Ring(string sound) {   // 鬧鐘：找不到歌就用鐘聲，一定要響
      Track t = Pick(sound); ringing = true; if (t != null && (t.tube != null || File.Exists(t.path))) { Play(t); ringing = true; loop = true; return; }
      Quiet(); Now = null; Title = Chime.Name(Chime.Ids.Contains(sound) ? sound : "bell"); loop = true; Playing = true; mp.Open(new Uri(Chime.FileOf(Chime.Ids.Contains(sound) ? sound : "bell"))); Vol(); mp.Play(); Tell();
    }
    public Track Pick(string sound) { Track t = data.tracks.FirstOrDefault(delegate(Track x) { return x.id == sound; }); if (t == null && sound == "song") t = data.tracks.FirstOrDefault(delegate(Track x) { return x.id == data.last; }) ?? data.tracks.FirstOrDefault(); return t; }
    public void Toggle() {
      if (Now == null && !Playing) { Play(Pick("song")); return; }
      Playing = !Playing; if (Now != null && Now.Seen()) { if (Tube != null) Tube(Playing ? "play" : "pause", 0); } else if (Playing) mp.Play(); else mp.Pause(); Tell();
    }
    public void Stop() { Quiet(); Now = null; Title = ""; Playing = loop = ringing = false; gain = 1; Tell(); }
    public void Next() { if (data.tracks.Count == 0) { Stop(); return; } int i = data.tracks.FindIndex(delegate(Track t) { return Now != null && t.id == Now.id; }); Play(data.tracks[(i + 1) % data.tracks.Count]); }
    public bool Video { get { return Now != null && Now.Seen(); } }
    public void Full(int v) { if (Video && Tube != null) Tube("full", v); }   // 0 切換、1 放大、-1 還原
    public void TubeEnded() { if (loop) { if (Tube != null) Tube("restart", 0); } else Next(); }
    public double Part { get { if (Now != null && Now.Seen()) return TubeLen > 0 ? TubePos / TubeLen : 0; return mp.NaturalDuration.HasTimeSpan && mp.NaturalDuration.TimeSpan.TotalSeconds > 0 ? mp.Position.TotalSeconds / mp.NaturalDuration.TimeSpan.TotalSeconds : 0; } set { if (Now == null) return; if (Now.Seen()) { if (Tube != null) Tube("seek", value); } else if (mp.NaturalDuration.HasTimeSpan) mp.Position = TimeSpan.FromSeconds(mp.NaturalDuration.TimeSpan.TotalSeconds * value); } }
    public double Seconds { get { return Now != null && Now.Seen() ? TubePos : mp.Position.TotalSeconds; } }
  }
}
