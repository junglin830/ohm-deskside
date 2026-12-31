// OhmDeskside - 紙條和待辦裡的時間：寫「明天三點開會」，到點就提醒
using System;
using System.Text.RegularExpressions;

namespace OhmDeskside {
  // when 是算好的提醒時間，key 是當初看到的那幾個字；字沒變就不重算，「明天」才不會每天往後跑
  public class Due {
    public string id { get; set; } public string text { get; set; } public string when { get; set; } public string key { get; set; } public bool mute { get; set; } public bool fired { get; set; } public string every { get; set; }   // 重複："w位元@09:00"、"m日@09:00"
    public DateTime At() { DateTime d; return when != null && DateTime.TryParseExact(when, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) ? d : DateTime.MaxValue; }
    public void Set(DateTime d) { when = d.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); fired = false; }
    public bool Read(DateTime now) {   // 字改了就重看一次，有變化回 true
      string k, e = Remind.Repeat(text, now, out k); DateTime d = DateTime.MaxValue; if (e == null) d = Remind.Find(text, now, out k); if (k == key && e == every) return false; key = k; every = e; mute = fired = false; if (k == null) when = null; else if (e != null) Roll(now); else Set(d); return true;
    }
    public void Roll(DateTime now) { Set(Remind.Next(every, now)); }   // 排下一次
  }
  static class Remind {
    const string N = "[零〇一二兩三四五六七八九十]{1,3}|[0-9]{1,2}";
    static readonly Regex Zh = new Regex(@"(?<day>今天|今日|今早|今晚|明天|明日|明早|明晚|後天|(?<mo>[0-9]{1,2})\s*(?:/|月)\s*(?<dd>[0-9]{1,2})\s*[日號]?|(?<next>下)?(?:個)?(?:週|周|星期|禮拜)(?<wd>[一二三四五六日天]))?\s*[,，的]?\s*(?<p>凌晨|清晨|早上|上午|中午|下午|傍晚|晚上)?\s*(?:(?<h>" + N + @")\s*點\s*(?<m>半|整|(?:" + N + @")\s*分?(?!鐘))?|(?<![0-9:：.])(?<h2>[0-9]{1,2})[:：](?<m2>[0-9]{2})(?![0-9:：])\s*(?<ap>[aApP]\.?[mM])?)");
    static readonly Regex In = new Regex(@"(?<n>半|[零〇一二兩三四五六七八九十]{1,3}|[0-9]{1,3})\s*個?\s*(?<u>小時|分鐘)(?<half>半)?\s*(?:之|以)?後");
    static readonly Regex En = new Regex(@"(?:(?<day>today|tonight|tomorrow)\s*,?\s*(?:at\s+)?)?\b(?<h>[0-9]{1,2})(?::(?<m>[0-9]{2}))?\s*(?<ap>am|pm)\b", RegexOptions.IgnoreCase);
    public static DateTime Find(string text, DateTime now, out string key) {
      key = null; if (string.IsNullOrEmpty(text)) return DateTime.MaxValue;
      foreach (string line in text.Split('\n')) {
        Match m = In.Match(line);
        if (m.Success) { double min = (m.Groups["n"].Value == "半" ? .5 : Hear.Num(m.Groups["n"].Value)) + (m.Groups["half"].Success ? .5 : 0); if (m.Groups["u"].Value == "小時") min *= 60; if (min >= 1 && min <= 2880) { DateTime t = now.AddMinutes(min); key = m.Value; return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0).AddMinutes(t.Second > 30 ? 1 : 0); } }
        m = En.Match(line);
        if (m.Success) { int h = int.Parse(m.Groups["h"].Value), mi = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value) : 0; if (h >= 1 && h <= 12 && mi < 60) { h = h % 12 + (m.Groups["ap"].Value.ToLowerInvariant() == "pm" ? 12 : 0); DateTime t = now.Date.AddHours(h).AddMinutes(mi); string d = m.Groups["day"].Value.ToLowerInvariant(); if (d == "tomorrow") t = t.AddDays(1); else if (t <= now) { if (d != "") continue; t = t.AddDays(1); } key = m.Value.Trim(); return t; } }
        for (m = Zh.Match(line); m.Success; m = m.NextMatch()) { DateTime t = One(m, line, now); if (t == DateTime.MaxValue) continue; key = m.Value.Trim(); return t; }
      }
      return DateTime.MaxValue;
    }
    // ---- 重複：每週三、每週一三五、每週一到五、每天、平日、每月 5 號 ----
    static readonly Regex Rep = new Regex(@"(?<all>每天|每日|天天)|每?個?(?<wk>平日|工作日)|每個?(?<we>週末|周末)|每個?(?:週|周|星期|禮拜)(?<wd>[一二三四五六日天](?:(?:\s*[、,，和及]\s*)?(?:週|周|星期|禮拜)?[一二三四五六日天])*)(?!\s*點)(?:\s*[到至~－-]\s*(?:週|周|星期|禮拜)?(?<to>[一二三四五六日天]))?|每個?月(?:的)?\s*(?<md>" + N + @")\s*[日號]|\bevery\s*(?:(?<all>day)|(?<wk>weekday)|(?<we>weekend)|(?<en>sun|mon|tue|wed|thu|fri|sat)[a-z]*)\b", RegexOptions.IgnoreCase);
    static int Bit(char c) { return Math.Max(0, "日一二三四五六".IndexOf(c == '天' ? '日' : c)); }
    public static string Repeat(string text, DateTime now, out string key) {
      key = null; if (string.IsNullOrEmpty(text)) return null;
      foreach (string line in text.Split('\n')) {
        Match m = Rep.Match(line); if (!m.Success) continue; string k, rest = line.Remove(m.Index, m.Length).Insert(m.Index, " "); DateTime t = Find(rest, now.Date, out k); bool timed = k != null; string at = timed ? t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "09:00", r;
        if (!timed && (m.Groups["all"].Success || m.Groups["wk"].Success || m.Groups["we"].Success)) continue;   // 「每天都很累」不是提醒，要寫時間才算
        if (m.Groups["md"].Success) { int d = Hear.Num(m.Groups["md"].Value); if (d < 1 || d > 31) continue; r = "m" + d; }
        else {
          int mask = 0; if (m.Groups["all"].Success) mask = 127; else if (m.Groups["wk"].Success) mask = 62; else if (m.Groups["we"].Success) mask = 65; else if (m.Groups["en"].Success) mask = 1 << Array.IndexOf(new[] { "sun", "mon", "tue", "wed", "thu", "fri", "sat" }, m.Groups["en"].Value.ToLowerInvariant());
          else { int end = 0; foreach (char c in m.Groups["wd"].Value) if ("一二三四五六日天".IndexOf(c) >= 0) mask |= 1 << (end = Bit(c)); if (m.Groups["to"].Success) for (int z = Bit(m.Groups["to"].Value[0]), n = 0; end != z && n < 7; n++) { end = (end + 1) % 7; mask |= 1 << end; } }
          r = "w" + mask;
        }
        key = m.Value.Trim() + (timed ? "\u0001" + k : ""); return r + "@" + at;
      }
      return null;
    }
    static void Split(string e, out int n, out TimeSpan at) { string[] p = e.Substring(1).Split('@'); n = int.Parse(p[0]); string[] h = p[1].Split(':'); at = new TimeSpan(int.Parse(h[0]), int.Parse(h[1]), 0); }
    public static DateTime Next(string e, DateTime after) {
      int n; TimeSpan at; try { Split(e, out n, out at); } catch { return DateTime.MaxValue; }
      for (int i = 0; i < 63; i++) { DateTime d = after.Date.AddDays(i); if ((e[0] == 'w' ? (n >> (int)d.DayOfWeek & 1) == 1 : d.Day == Math.Min(n, DateTime.DaysInMonth(d.Year, d.Month))) && d + at > after) return d + at; }   // 31 號遇到小月就用最後一天
      return DateTime.MaxValue;
    }
    public static string Name(string e) {
      int n; TimeSpan at; try { Split(e, out n, out at); } catch { return ""; } string t = " " + at.Hours.ToString("00") + ":" + at.Minutes.ToString("00"); if (e[0] == 'm') return Lang.T("每月" + n + "日", "Day " + n) + t;
      string s = Clock.Days(new Alarm { days = n }); if (Lang.Zh && s.StartsWith("週") && n != 65) { s = s.Replace("、", ""); s = s.Length == 2 ? "每" + s : s.Substring(1); } return s + t;
    }
    static DateTime One(Match m, string line, DateTime now) {
      DateTime no = DateTime.MaxValue; bool dot = m.Groups["h"].Success; string day = m.Groups["day"].Value, p = m.Groups["p"].Value, hs = dot ? m.Groups["h"].Value : m.Groups["h2"].Value, ms = m.Groups["m"].Value.Replace(" ", ""); int h = Hear.Num(hs), mi = !dot ? int.Parse(m.Groups["m2"].Value) : ms == "半" ? 30 : ms == "" || ms == "整" ? 0 : Hear.Num(ms.TrimEnd('分').Trim()); if (h > 24 || mi > 59) return no;
      if (day == "" && p == "" && dot) {   // 「便宜一點」「以下三點」「三點建議」不是時間
        int at = m.Index; while (at < line.Length && char.IsWhiteSpace(line[at])) at++; if (at > 0 && !char.IsWhiteSpace(line[at - 1]) && !char.IsPunctuation(line[at - 1])) return no;
        string rest = line.Substring(m.Index + m.Length).TrimStart(); if (rest.Length > 0 && "建原重注要想意理心問結小說東數共".IndexOf(rest[0]) >= 0) return no;
      }
      if (day == "今晚" || day == "明晚") p = "晚上"; if (day == "明早" || day == "今早") p = "早上"; string ap = m.Groups["ap"].Value.ToLowerInvariant().Replace(".", ""); if (ap == "am") p = "早上"; if (ap == "pm") p = "下午";
      DateTime d = now.Date; bool some = day != "";
      if (day.StartsWith("明")) d = d.AddDays(1); else if (day == "後天") d = d.AddDays(2);
      else if (m.Groups["mo"].Success) { int mo = int.Parse(m.Groups["mo"].Value), dd = int.Parse(m.Groups["dd"].Value); if (mo < 1 || mo > 12 || dd < 1 || dd > DateTime.DaysInMonth(now.Year, mo)) return no; d = new DateTime(now.Year, mo, dd); if ((now.Date - d).TotalDays > 90) { if (mo == 2 && dd == 29) return no; d = d.AddYears(1); } }
      else if (m.Groups["wd"].Success) { int w = "日一二三四五六".IndexOf(m.Groups["wd"].Value.Replace("天", "日")), mon = ((int)now.DayOfWeek + 6) % 7, want = (w + 6) % 7; d = d.AddDays(want - mon + (m.Groups["next"].Success ? 7 : want < mon ? 7 : 0)); }
      bool fixedHour = h > 12 || !dot && hs.Length == 2 && hs[0] == '0'; if (h == 24) { h = 0; d = d.AddDays(1); }
      if (p != "") { if (p == "凌晨" || p == "清晨" || p == "早上" || p == "上午") { if (h == 12) h = 0; } else if (p == "中午") { if (h < 4) h += 12; } else if (h == 12 && p == "晚上") { h = 0; d = d.AddDays(1); } else if (h < 12) h += 12; }
      else if (!fixedHour) { if (h < 7) h += 12; else if (h < 12 && d == now.Date && d.AddHours(h).AddMinutes(mi) <= now && d.AddHours(h + 12).AddMinutes(mi) > now) h += 12; }
      DateTime t = d.AddHours(h).AddMinutes(mi); if (t > now) return t; if (m.Groups["wd"].Success && !m.Groups["next"].Success) return t.AddDays(7); return some ? no : t.AddDays(1);
    }
    // 給朗讀和小窗：把時間那幾個字拿掉，只留要做的事
    public static string Bare(Due d) { string s = d.text ?? ""; if (!string.IsNullOrEmpty(d.key)) { foreach (string k in d.key.Split('\u0001')) { int i = s.IndexOf(k); if (i >= 0) s = s.Remove(i, k.Length); } } s = Regex.Replace(s, @"^[\s,，、:：的]+|[\s,，、]+$", ""); s = Regex.Replace(s, "[ \t]{2,}", " "); return s == "" ? (d.text ?? "").Trim() : s; }
  }
}
