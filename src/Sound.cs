// OhmDeskside - 喇叭的內在：歌單、播放、鬧鐘、鐘聲、聽懂一句話
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace OhmDeskside {
  public class Track { public string id { get; set; } public string name { get; set; } public string path { get; set; } public string tube { get; set; } public string list { get; set; } public string tag { get; set; }   // tag：華語、韓語、日語、西洋
    public string date { get; set; }   // 出品日 yyyy-MM-dd，排序用；不知道就空著
    public string Who() { int i = (name ?? "").LastIndexOf(" - "); return i < 1 ? "" : name.Substring(i + 3); }   // 「歌名 - 歌手」後面那段
    public bool Is(string t) { return tag == t || Who() == t; }
    public static readonly string[] Films = { ".mp4", ".m4v", ".mov", ".webm", ".mkv" };   // 自己的 MV 檔
    public bool Film() { return tube == null && path != null && Films.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant()); }
    public bool Seen() { return tube != null || Film(); }   // 有畫面的：用影片小螢幕播
  }   // path 是檔案，tube 是 YouTube 影片代號
  public class Alarm {
    public string id { get; set; } public int h { get; set; } public int m { get; set; } public int days { get; set; }   // 位元 0=週日…6=週六；0 表示只響一次
    public string date { get; set; } public bool on { get; set; } public string sound { get; set; } public string name { get; set; }
  }
  public class SoundData { public bool mini { get; set; } public bool fixedSkin { get; set; } public string skinDay { get; set; } public List<int> bag { get; set; } public List<Track> tracks { get; set; } public List<Alarm> alarms { get; set; } public double volume { get; set; } public bool voice { get; set; } public bool awake { get; set; } public string last { get; set; }
    public string tag { get; set; }      // 現在只播哪一種：語言或歌手（空的＝全部）
    public int order { get; set; }       // 依出品時間：0 舊到新、1 新到舊
    // 清單和播放順序共用：同一支 YouTube 只出現一次，照出品時間排，沒有日期的留在最後
    public List<Track> In(string list) { HashSet<string> seen = new HashSet<string>(); List<Track> l = tracks.Where(delegate(Track t) { return (string.IsNullOrEmpty(list) || t.list == list) && (t.tube == null || seen.Add(t.tube)); }).ToList(); IEnumerable<Track> a = l.Where(delegate(Track t) { return !string.IsNullOrEmpty(t.date); }), b = l.Where(delegate(Track t) { return string.IsNullOrEmpty(t.date); }); a = order == 1 ? a.OrderByDescending(delegate(Track t) { return t.date; }, StringComparer.Ordinal) : a.OrderBy(delegate(Track t) { return t.date; }, StringComparer.Ordinal); return a.Concat(b).ToList(); }
    public int mode { get; set; }        // 0 全部重複、1 單曲重複、2 隨機
    public int size { get; set; }        // 影片大小：0 中、1 大、2 小
    public bool nobrief { get; set; }    // 關掉早安播報
    public List<string> lists { get; set; } public string cur { get; set; }   // 歌單名稱；現在播哪一個（空的＝全部）
    public int work { get; set; } public string focusDay { get; set; } public int focusCount { get; set; }   // 番茄鐘
    public int skin { get; set; }        // 外觀：0 黑、1 米白、2 胡桃木
  }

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
  class Order { public string Do = ""; public Alarm Alarm; public DateTime When; public Track Track; public string List; }
  static class Hear {
    const string N = "[零〇一二兩三四五六七八九十0-9]+";
    static readonly Regex At = new Regex("(今天|明天|後天|每天|平日|週末|(?:每個?)?(?:週|星期|禮拜)[一二三四五六日天]+)?(?:的|都要|都是|都|要|在)?(凌晨|清晨|早上|上午|中午|下午|傍晚|晚上)?(" + N + ")(?:點|:|：)(半|整|" + N + "分?)?"), In = new Regex("(半|" + N + ")個?(小時|分鐘)(半)?(?:之)?後");
    public static int Num(string s) {
      int v; if (int.TryParse(s, out v)) return v; s = s.Replace("〇", "零").Replace("兩", "二"); const string d = "零一二三四五六七八九"; int i = s.IndexOf('十');
      if (i < 0) { v = 0; foreach (char c in s) v = v * 10 + d.IndexOf(c); return v; }
      int hi = i == 0 ? 1 : d.IndexOf(s[i - 1]), lo = i + 1 < s.Length ? d.IndexOf(s[s.Length - 1]) : 0; return hi * 10 + lo;
    }
    static bool Has(string s, params string[] w) { return w.Any(delegate(string x) { return s.Contains(x); }); }
    public static Track Find(string s, List<Track> l) { return l.Where(delegate(Track t) { string n = Clean(t.name); return n.Length > 1 && s.Contains(n); }).OrderByDescending(delegate(Track t) { return t.name.Length; }).FirstOrDefault(); }
    public static string Clean(string s) { return Regex.Replace(s ?? "", "[\\s　,，。.!！?？、「」()（）\\-_|｜]", ""); }
    // 「星期1 3 5」「星期一、星期三和星期五」「週一到週五」都整理成「星期一三五」
    static string Days(string s) {
      s = Regex.Replace(s ?? "", "((?:星期|禮拜|週)\\s*)([1-7](?:[\\s、,，和跟]*[1-7])*)(?=[\\s、,，]|都|要|的|早|上|中|下|晚|凌|$)", delegate(Match m) { return m.Groups[1].Value.Trim() + new string(m.Groups[2].Value.Where(char.IsDigit).Select(delegate(char c) { return "一二三四五六日"[c - '1']; }).ToArray()); });
      s = Regex.Replace(s, "(星期|禮拜|週)([一二三四五六])[到至](?:星期|禮拜|週)?([二三四五六日天])", delegate(Match m) { const string w = "一二三四五六日"; int a = w.IndexOf(m.Groups[2].Value), b = w.IndexOf(m.Groups[3].Value.Replace("天", "日")); return a < b ? m.Groups[1].Value + w.Substring(a, b - a + 1) : m.Value; });
      for (int i = 0; i < 7; i++) s = Regex.Replace(s, "((?:星期|禮拜|週)[一二三四五六日天]+)[\\s、,，]*(?:和|跟|還有)?[\\s、,，]*(?:每個?)?(?:星期|禮拜|週)?([一二三四五六日天])(?![點分十])", "$1$2"); return s;
    }
    public static Order Parse(string text, DateTime now, List<Track> tracks) { return Parse(text, now, tracks, null); }
    public static Order Parse(string text, DateTime now, List<Track> tracks, List<string> lists) {
      string s = Clean(Days(text)).Replace("嗨歐姆", "").Replace("歐姆鬧鐘", ""); Order o = new Order(); o.Track = Find(s, tracks); bool song = o.Track != null || Has(s, "放歌", "音樂", "播歌", "播放"); if (lists != null && s.Contains("歌單")) { o.List = lists.Where(delegate(string x) { return s.Contains(Clean(x) + "歌單"); }).OrderByDescending(delegate(string x) { return x.Length; }).FirstOrDefault(); if (o.List == null && s.Contains("全部歌單")) o.List = ""; } string sound = !string.IsNullOrEmpty(o.List) ? "list:" + o.List : o.Track != null ? o.Track.id : song ? "song" : "bell";
      Match m = In.Match(s);
      if (m.Success) {
        double min = (m.Groups[1].Value == "半" ? .5 : Num(m.Groups[1].Value)) + (m.Groups[3].Success ? .5 : 0); if (m.Groups[2].Value == "小時") min *= 60; if (min <= 0 || min > 1440) return o;
        DateTime t = now.AddMinutes(min); if (t.Second > 0) t = t.AddSeconds(60 - t.Second); o.When = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
        if (Has(s, "關掉", "停止", "關音樂")) { o.Do = "sleep"; o.When = now.AddMinutes(min); return o; }
        o.Do = Has(s, "再睡") ? "snooze" : "set"; o.Alarm = New(o.When.Hour, o.When.Minute, 0, o.When.ToString("yyyy-MM-dd"), sound); return o;
      }
      if (Has(s, "番茄鐘", "專注")) { o.Do = Has(s, "停止", "結束", "取消", "關掉") ? "focusoff" : Has(s, "暫停", "繼續") ? "focushold" : Has(s, "開始", "番茄鐘") ? "focus" : ""; return o; }
      if (Has(s, "取消定時", "不要定時", "取消定時關")) { o.Do = "sleepoff"; return o; }
      if (Has(s, "換顏色", "換外觀")) { o.Do = "skin"; return o; }
      if (Has(s, "再睡", "貪睡")) { o.Do = "snooze"; Match k = Regex.Match(s, "(" + N + ")分"); o.When = now.AddMinutes(k.Success ? Math.Max(1, Math.Min(60, Num(k.Groups[1].Value))) : 5); return o; }
      if (Has(s, "取消", "關掉", "刪") && Has(s, "鬧鐘", "提醒")) { o.Do = Has(s, "全部", "所有") ? "cancelall" : "cancel"; return o; }
      if (Has(s, "幾點")) { o.Do = Has(s, "鬧鐘", "叫我") ? "next" : "time"; return o; }
      if (Has(s, "早安", "播報") || Regex.IsMatch(s, "^(今天)?天氣(如何|怎樣|怎麼樣)?$")) { o.Do = "brief"; return o; }
      if (Has(s, "重複", "重播", "循環", "隨機")) { o.Do = Has(s, "隨機") ? "mode2" : Has(s, "單曲", "這首", "這一首") ? "mode1" : "mode0"; return o; }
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
        string wd = new string(day.Where(delegate(char c) { return "一二三四五六日天".IndexOf(c) >= 0; }).ToArray()); if (mask == 0 && wd != "" && (day.StartsWith("每") || wd.Length > 1)) foreach (char c in wd) mask |= 1 << Dow("" + c); if (mask != 0 && add == 1) mask = (mask << 1 | mask >> 6) & 127;
        if (mask == 0) {
          if (day == "明天") d0 = d0.AddDays(1); else if (day == "後天") d0 = d0.AddDays(2); else if (day != "" && day != "今天") { int k = (Dow(day) - (int)now.DayOfWeek + 7) % 7; d0 = d0.AddDays(k); if (k == 0 && d0.AddDays(add).AddHours(h).AddMinutes(mi) <= now) d0 = d0.AddDays(7); }
          d0 = d0.AddDays(add); if (d0.AddHours(h).AddMinutes(mi) <= now) d0 = d0.AddDays(1); date = d0.ToString("yyyy-MM-dd");
        }
        o.Do = "set"; o.Alarm = New(h, mi, mask, date, sound); o.When = Clock.Next(o.Alarm, now); return o;
      }
      if (o.List != null) { o.Do = "play"; return o; }
      if (Has(s, "下一首", "換一首")) o.Do = "nextsong";
      else if (Has(s, "停止", "停下", "關掉", "好了", "起床了", "暫停", "不要播")) o.Do = "stop"; else if (Has(s, "繼續")) o.Do = "resume";
      else if (Has(s, "YouTube", "youtube", "油土伯")) { o.Do = "play"; if (o.Track == null) o.Track = tracks.FirstOrDefault(delegate(Track t) { return t.tube != null; }); }
      else if (Has(s, "MV", "影片")) { o.Do = "play"; if (o.Track == null) o.Track = tracks.FirstOrDefault(delegate(Track t) { return t.Film(); }) ?? tracks.FirstOrDefault(delegate(Track t) { return t.Seen(); }); }
      else if (song) o.Do = "play";
      return o;
    }
    static int Dow(string s) { return Math.Max(0, "日一二三四五六".IndexOf(s.Substring(s.Length - 1).Replace("天", "日"))); }
    static Alarm New(int h, int m, int days, string date, string sound) { return new Alarm { id = Store.NewId(), h = h, m = m, days = days, date = date, on = true, sound = sound, name = "" }; }
    public static string TubeId(string s) { Match m = Regex.Match(s ?? "", "(?:youtu\\.be/|v=|/shorts/|/live/|/embed/)([A-Za-z0-9_-]{11})"); return m.Success ? m.Groups[1].Value : null; }
  }

  // 三種鐘聲：開機後第一次用到才算出來，存成檔案
  static class Chime {
    public static readonly string[] Ids = { "bell", "wood", "glass", "twin" };
    public static string Name(string id) { return id == "twin" ? Lang.T("雙鈴", "Twin bell") : id == "wood" ? Lang.T("木琴", "Marimba") : id == "glass" ? Lang.T("水晶", "Crystal") : Lang.T("鐘聲", "Bell"); }
    public static string FileOf(string id) {
      string d = Path.Combine(Store.Dir, "sounds"), f = Path.Combine(d, id + ".wav"); if (File.Exists(f)) return f; Directory.CreateDirectory(d); if (id == "twin") { using (Stream a = typeof(Chime).Assembly.GetManifestResourceStream("bell_twin.wav")) using (Stream b = File.Create(f + ".tmp")) a.CopyTo(b); File.Move(f + ".tmp", f); return f; }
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
    readonly MediaPlayer mp = new MediaPlayer(), chime = new MediaPlayer(); readonly Random dice = new Random(); readonly SoundData data; double gain = 1, fade = 1; string range; bool loop; int fails;
    public Track Now; public string Title = ""; public bool Playing; public Action Changed; public Action<string> Trouble; public Action<Track> OpenTube; public Action<string, double> Tube; public double TubePos, TubeLen;
    public Radio(SoundData d) {
      data = d; mp.MediaEnded += delegate { if (loop) { mp.Position = TimeSpan.Zero; mp.Play(); } else Done(); };
      chime.MediaEnded += delegate { chime.Close(); }; mp.MediaOpened += delegate { fails = 0; };
      mp.MediaFailed += delegate(object s, ExceptionEventArgs e) { string n = Title; if (ringing) { Ring("bell"); return; } if (Trouble != null) Trouble(Lang.T("播不出來：", "Cannot play: ") + n); if (++fails < 3 && Songs().Count > 1) Next(); else Stop(); };
    }
    bool ringing; void Tell() { if (Changed != null) Changed(); }
    public bool Loud; double push = 1; public double Push { set { push = value; if (Loud) Vol(); } }   // 圓鐘叫醒：不管平常音量多小，三秒內到最大
    void Vol() { double v = (Loud && ringing ? push : data.volume * gain * fade) * rest; mp.Volume = v; if (Tube != null) Tube("volume", v); }
    public double Volume { get { return data.volume; } set { data.volume = Math.Max(0, Math.Min(1, value)); Vol(); Tell(); } }
    public double Gain { set { gain = value; Vol(); } } double rest = 1; public double Rest { get { return rest; } set { if (rest == value) return; rest = value; Vol(); } }   // 響鈴中停一下聽人說話
    public double Fade { get { return fade; } set { if (fade == value) return; fade = value; Vol(); } }   // 定時關用的漸小聲
    static bool Has(Track t) { return t.tube != null || File.Exists(t.path); }
    List<Track> Of(string list) { return data.In(list); }
    public List<Track> Songs() { List<Track> l = Of(range ?? data.cur); if (range == null && !string.IsNullOrEmpty(data.tag) && l.Any(delegate(Track t) { return t.Is(data.tag); })) l = l.Where(delegate(Track t) { return t.Is(data.tag); }).ToList(); return ringing ? l.Where(Has).ToList() : l; }   // 現在輪著播的範圍
    public void Play(Track t) {
      if (t == null) return; if (t.Film() && !File.Exists(t.path)) { if (Trouble != null) Trouble(Lang.T("找不到檔案：", "File not found: ") + t.name); return; }
      if (Now != null && Now.Seen() && t.Seen()) { } else Quiet(); loop = false;   // 影片接影片：小螢幕不關，全螢幕連播不會縮回來
      Now = t; data.last = t.id; Title = t.name; Playing = true;
      if (t.Seen()) { TubePos = TubeLen = 0; if (OpenTube != null) OpenTube(t); } else { mp.Open(new Uri(t.path)); Vol(); mp.Play(); } Tell();
    }
    void Quiet() { mp.Stop(); mp.Close(); if (Now != null && Now.Seen() && Tube != null) Tube("close", 0); }
    public double Now1 { get { return mp.Volume; } }
    public void Ring(string sound) { if (Loud && (sound == null || Chime.Ids.Contains(sound))) sound = "twin"; ringing = true;   // 鬧鐘：找不到歌就用鐘聲，一定要響
      range = sound != null && sound.StartsWith("list:") ? sound.Substring(5) : null; Track t = Pick(sound); ringing = true; if (t != null && Has(t)) { Play(t); ringing = true; loop = range == null; return; }   // 指定歌單就一首接一首
      range = null; Quiet(); Now = null; if (!Chime.Ids.Contains(sound)) sound = Loud ? "twin" : "bell"; Title = Chime.Name(sound); loop = true; Playing = true; mp.Open(new Uri(Chime.FileOf(sound))); Vol(); mp.Play(); Tell();
    }
    public Track Pick(string sound) { Track t = data.tracks.FirstOrDefault(delegate(Track x) { return x.id == sound; }); if (t == null && sound == "song") { List<Track> l = Songs(); if (l.Count == 0) l = data.tracks; t = l.FirstOrDefault(delegate(Track x) { return x.id == data.last; }) ?? l.FirstOrDefault(); } if (t == null && sound != null && sound.StartsWith("list:")) { List<Track> l = Of(sound.Substring(5)).Where(Has).ToList(); if (l.Count > 0) t = l[data.mode == 2 ? dice.Next(l.Count) : 0]; } return t; }
    public void Toggle() {
      if (Now == null && !Playing) { Play(Pick("song")); return; }
      Playing = !Playing; if (Now != null && Now.Seen()) { if (Tube != null) Tube(Playing ? "play" : "pause", 0); } else if (Playing) mp.Play(); else mp.Pause(); Tell();
    }
    public void Stop() { Quiet(); Now = null; Title = ""; Playing = loop = ringing = Loud = false; range = null; gain = fade = 1; Tell(); }
    // 紙條提醒用的一聲鐘響，不打斷正在播的歌
    public void Bell(string id) { try { chime.Stop(); chime.Open(new Uri(Chime.FileOf(id))); chime.Volume = Math.Max(.25, data.volume); chime.Play(); } catch { } }
    public void Hush() { chime.Stop(); chime.Close(); }
    void Again() { if (Now != null && Now.Seen()) { if (Tube != null) Tube("restart", 0); } else { mp.Position = TimeSpan.Zero; mp.Play(); } }
    void Done() { List<Track> s = Songs(); if (data.mode == 1 || s.Count == 1 && Now != null && s[0].id == Now.id) Again(); else Next(); }   // 自己播完：看重複方式
    public void Next() { List<Track> s = Songs(); if (s.Count == 0) s = data.tracks; if (s.Count == 0) { Stop(); return; }
      if (data.mode == 2 && s.Count > 1) { List<Track> l = s.Where(delegate(Track t) { return Now == null || t.id != Now.id; }).ToList(); Play(l[dice.Next(l.Count)]); return; } int i = s.FindIndex(delegate(Track t) { return Now != null && t.id == Now.id; }); Play(s[(i + 1) % s.Count]); }
    public bool Video { get { return Now != null && Now.Seen(); } }
    public void Full(int v) { if (Video && Tube != null) Tube("full", v); }   // 0 切換、1 放大、-1 還原
    public void TubeOk() { fails = 0; }
    public void TubeFailed() { if (ringing) { Ring("bell"); return; } if (++fails < 4 && Songs().Count > 1) Next(); else Stop(); }   // 影片下架或不給播：自動跳下一首；鬧鐘就改用鐘聲
    public void TubeEnded() { if (loop) { if (Tube != null) Tube("restart", 0); } else Done(); }
    public double Part { get { if (Now != null && Now.Seen()) return TubeLen > 0 ? TubePos / TubeLen : 0; return mp.NaturalDuration.HasTimeSpan && mp.NaturalDuration.TimeSpan.TotalSeconds > 0 ? mp.Position.TotalSeconds / mp.NaturalDuration.TimeSpan.TotalSeconds : 0; } set { if (Now == null) return; if (Now.Seen()) { if (Tube != null) Tube("seek", value); } else if (mp.NaturalDuration.HasTimeSpan) mp.Position = TimeSpan.FromSeconds(mp.NaturalDuration.TimeSpan.TotalSeconds * value); } }
    public double Seconds { get { return Now != null && Now.Seen() ? TubePos : mp.Position.TotalSeconds; } }
  }
}
