// OhmDeskside - 日曆取景器：小圓窗裡的湖景跟著真實的時間、天氣、月相變；點日期看那天的預報和行程
// 靈感：抖音 P.p「把日曆組件做成動態的風景取景器」。風景、配色、互動都是自己重做的
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OhmDeskside {
  // 日出日落、月相、農曆、節日
  static class Almanac {
    public static void Sun(DateTime d, double lat, double lon, out double rise, out double set) {   // 當地時間的小時
      double n = d.DayOfYear, b = 2 * Math.PI * (n - 81) / 364, eq = 9.87 * Math.Sin(2 * b) - 7.53 * Math.Cos(b) - 1.5 * Math.Sin(b), dec = 23.45 * Math.PI / 180 * Math.Sin(2 * Math.PI * (284 + n) / 365), la = lat * Math.PI / 180;
      double c = (Math.Sin(-.833 * Math.PI / 180) - Math.Sin(la) * Math.Sin(dec)) / (Math.Cos(la) * Math.Cos(dec)); if (c >= 1) { rise = 11.9; set = 12.1; return; } if (c <= -1) { rise = .1; set = 23.9; return; }
      double h = Math.Acos(c) * 12 / Math.PI, noon = 12 - lon / 15 - eq / 60 + TimeZoneInfo.Local.GetUtcOffset(d).TotalHours; while (noon < 6) noon += 24; while (noon > 18) noon -= 24; rise = Math.Max(.5, noon - h); set = Math.Min(23.5, noon + h);
    }
    public static double Moon(DateTime d) { double a = (d.ToUniversalTime() - new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc)).TotalDays / 29.530588853; return a - Math.Floor(a); }   // 0 新月、0.5 滿月
    static readonly ChineseLunisolarCalendar L = new ChineseLunisolarCalendar(); static readonly string[] M = { "正", "二", "三", "四", "五", "六", "七", "八", "九", "十", "十一", "十二" }, N = { "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };
    static bool Lunar(DateTime d, out int m, out int day, out bool leap) { m = day = 0; leap = false; try { int y = L.GetYear(d), k = L.GetLeapMonth(y); m = L.GetMonth(d); day = L.GetDayOfMonth(d); if (k > 0 && m >= k) { leap = m == k; m--; } return true; } catch { return false; } }
    public static string LunarName(DateTime d) { int m, x; bool leap; if (!Lunar(d, out m, out x, out leap)) return ""; string s = x == 10 ? "初十" : x == 20 ? "二十" : x == 30 ? "三十" : (x < 10 ? "初" : x < 20 ? "十" : "廿") + N[(x - 1) % 10]; return (leap ? "閏" : "") + M[m - 1] + "月" + s; }
    public static string Feast(DateTime d) {
      if (d.Month == 12 && d.Day == 31) return Lang.T("跨年夜", "New Year's Eve"); if (d.Month == 1 && d.Day == 1) return Lang.T("元旦", "New Year"); if (d.Month == 12 && d.Day == 25) return Lang.T("聖誕節", "Christmas"); if (!Lang.Zh) return null;
      int m, x, a, b; bool leap, q; if (!Lunar(d, out m, out x, out leap) || leap) return null; if (m == 1 && x == 1) return "春節"; if (m == 1 && x == 15) return "元宵節"; if (m == 5 && x == 5) return "端午節"; if (m == 7 && x == 7) return "七夕"; if (m == 8 && x == 15) return "中秋節"; if (Lunar(d.AddDays(1), out a, out b, out q) && a == 1 && b == 1 && !q) return "除夕"; return null;
    }
    // 二十四節氣：算太陽走到哪裡（2024～2044 和天文曆逐日核對過）
    static readonly string[] Terms = { "春分", "清明", "穀雨", "立夏", "小滿", "芒種", "夏至", "小暑", "大暑", "立秋", "處暑", "白露", "秋分", "寒露", "霜降", "立冬", "小雪", "大雪", "冬至", "小寒", "大寒", "立春", "雨水", "驚蟄" };
    static double Lon(DateTime u) { double t = ((u - new DateTime(2000, 1, 1, 12, 0, 0)).TotalSeconds + 70) / 86400 / 36525, l = 280.46646 + 36000.76983 * t + .0003032 * t * t, m = (357.52911 + 35999.05029 * t - .0001537 * t * t) * Math.PI / 180, c = (1.914602 - .004817 * t) * Math.Sin(m) + (.019993 - .000101 * t) * Math.Sin(2 * m) + .000289 * Math.Sin(3 * m), o = (125.04 - 1934.136 * t) * Math.PI / 180, x = (l + c - .00569 - .00478 * Math.Sin(o)) % 360; return x < 0 ? x + 360 : x; }
    public static string Term(DateTime d) { DateTime a = d.Date.AddHours(-8); int i = (int)(Lon(a) / 15), j = (int)(Lon(a.AddDays(1)) / 15); return i == j ? null : Terms[j % 24]; }
    // 日期下面那行小字。kind：0 農曆、1 節氣、2 節日
    public static string Mark(DateTime d, out int kind) {
      kind = 2; string f = Feast(d); if (!Lang.Zh) { kind = 0; return ""; } if (f != null) return f == "春節" || f == "除夕" || f == "七夕" || f == "元旦" || f.Length > 3 ? f : f == "聖誕節" || f == "跨年夜" ? f : f.Replace("節", "");
      int k = d.Month * 100 + d.Day; string h = k == 228 ? "二二八" : k == 404 ? "兒童節" : k == 501 ? "勞動節" : k == 928 ? "教師節" : k == 1010 ? "國慶日" : k == 1025 ? "光復節" : null; if (h != null) return h; string t = Term(d); if (t == "清明") return t; int m, x; bool leap; if (t != null) { kind = 1; return t; } kind = 0; if (!Lunar(d, out m, out x, out leap)) return ""; return x == 1 ? (leap ? "閏" : "") + M[m - 1] + "月" : LunarName(d).Substring(LunarName(d).IndexOf('月') + 1);
    }
    public static bool Party(string f) { return f == "跨年夜" || f == "New Year's Eve" || f == "除夕" || f == "元旦" || f == "New Year" || f == "春節"; }   // 放煙火的日子
    public static bool Night(string f) { return Party(f) || f == "元宵節" || f == "中秋節" || f == "七夕"; }
  }

  // 湖景：天空、太陽或月亮、三層山、湖心亭、小船、倒影、雲雨雪霧、煙火。全部即時畫，只在有變化時重畫
  class Scene : FrameworkElement {
    public const double SW = 312, SH = 86, Cx = 142, R = 37, Sea = 53;
    public static readonly DependencyProperty HourProperty = DependencyProperty.Register("Hour", typeof(double), typeof(Scene), new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender)), WideProperty = DependencyProperty.Register("Wide", typeof(double), typeof(Scene), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Hour { get { return (double)GetValue(HourProperty); } set { SetValue(HourProperty, value); } } public double Wide { get { return (double)GetValue(WideProperty); } set { SetValue(WideProperty, value); } }
    public double Rise = 6.5, Set = 17.5, Phase = .5, Spark = .55; public string Code = "clearsky_day"; public bool Fire, Lanterns;
    public Scene() { Width = SW; Height = SH; SnapsToDevicePixels = false; }
    static readonly double[] At = { -1.7, -.6, .25, 1.7 };   // 夜→破曉→日出→早上（以日出為 0；日落那邊左右對稱）
    static readonly Color[][] K = new[] {   // 天頂、天中、天邊、水、遠山、近景
      P("#050A20", "#121D47", "#2B3769", "#0D1737", "#1A2450", "#060A1A"), P("#2A2A60", "#7C5593", "#F2A47C", "#5D4C7C", "#5A4678", "#1D1936"), P("#5A8DCF", "#FFC48A", "#FF9859", "#DD885E", "#8B5C72", "#38293C"), P("#5DA6E6", "#A4D3F2", "#E6F1F1", "#6CAECF", "#7C9FB8", "#2C5855"),
      P("#2C83DA", "#79BEF1", "#CFECF6", "#3C99C6", "#6B9AB3", "#22584A"), P("#4D8AC9", "#F3CB91", "#FFB469", "#C99569", "#897383", "#3A3940"), P("#49398A", "#DB567A", "#FF8849", "#C45B5B", "#6B3B63", "#2A1933"), P("#1D1A52", "#5F3B84", "#C2628C", "#4B356A", "#3A2A5D", "#110E29") };
    static Color[] P(params string[] s) { return s.Select(delegate(string x) { return Look.C(x); }).ToArray(); }
    static Color Mix(Color a, Color b, double t) { t = Math.Max(0, Math.Min(1, t)); return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t)); }
    static Color[] Mix(Color[] a, Color[] b, double t) { Color[] c = new Color[a.Length]; for (int i = 0; i < c.Length; i++) c[i] = Mix(a[i], b[i], t); return c; }
    Color[] Palette(double h) {
      double[] at = { Rise + At[0], Rise + At[1], Rise + At[2], Rise + At[3], (Rise + Set) / 2, Set - 1.6, Set - .2, Set + .6, Set + 1.7 }; if (h <= at[0] || h >= at[8]) return K[0];
      for (int i = 0; i < 8; i++) if (h < at[i + 1]) return Mix(K[i], i == 7 ? K[0] : K[i + 1], (h - at[i]) / Math.Max(.01, at[i + 1] - at[i])); return K[0];
    }
    static Brush F(Brush b) { b.Freeze(); return b; }
    static Brush S(Color c, double a) { return F(new SolidColorBrush(Color.FromArgb((byte)Math.Max(0, Math.Min(255, a * 255)), c.R, c.G, c.B))); }
    static Pen Pn(Brush b, double w) { Pen p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }
    static Brush Down(params object[] s) { LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; for (int i = 0; i < s.Length; i += 2) g.GradientStops.Add(new GradientStop((Color)s[i], (double)s[i + 1])); return F(g); }
    static Brush Halo(Color c, double a) { RadialGradientBrush g = new RadialGradientBrush(); g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a * 255), c.R, c.G, c.B), 0)); g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a * 90), c.R, c.G, c.B), .4)); g.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1)); return F(g); }
    static Geometry Hill(double b, double a, double f, double p, double q) {
      StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(0, Sea + 1), true, true); for (double x = 0; x <= SW; x += 3) c.LineTo(new Point(x, b - a * (.5 + .5 * Math.Sin(x * f + p)) * (.65 + .35 * Math.Sin(x * f * 2.3 + q)) - 1.2 * Math.Sin(x * .31 + q)), true, true); c.LineTo(new Point(SW, Sea + 1), true, true); } g.Freeze(); return g;
    }
    static readonly Geometry H1 = Hill(47, 21, .031, .9, 2.1), H2 = Hill(50, 14, .047, 3.4, .6), H3 = Hill(53, 9, .069, 5.2, 1.7);
    static Geometry G(string s) { Geometry g = Geometry.Parse(s); g.Freeze(); return g; }
    // 湖心亭（原點在亭子腳下中央）：兩層翹角屋頂
    static readonly Geometry Roof1 = G("M-14,-9.2 C-10.5,-9.6 -7.5,-11.6 -5.6,-14.6 L5.6,-14.6 C7.5,-11.6 10.5,-9.6 14,-9.2 L12.8,-7.8 L-12.8,-7.8 Z"), Roof2 = G("M-9.4,-16.4 C-6.8,-16.9 -3.4,-19.2 -1,-23.4 L1,-23.4 C3.4,-19.2 6.8,-16.9 9.4,-16.4 L8.4,-15.1 L-8.4,-15.1 Z"), Posts = G("M-9,-8 H-7.4 V0 H-9 Z M-3.4,-8 H-2 V0 H-3.4 Z M2,-8 H3.4 V0 H2 Z M7.4,-8 H9 V0 H7.4 Z M-11,-1.4 H11 V.4 H-11 Z M-5.4,-15 H5.4 V-14.2 H-5.4 Z");
    static readonly Geometry Boat = G("M-7,-1.6 C-4,-.2 4,-.2 7,-1.8 L5,1.2 L-4.6,1.2 Z M-3.6,-1.4 C-3.4,-5 3,-5 3.2,-1.4 Z"), Shore = G("M0,86 L0,69 C14,64 24,70 36,72 C52,75 60,80 74,82 C120,86 180,85 214,81 C240,77 250,72 268,71 C286,69 300,63 312,66 L312,86 Z");
    static void Puff(DrawingContext d, double x, double y, double k, Brush b) { GeometryGroup g = new GeometryGroup { FillRule = FillRule.Nonzero }; g.Children.Add(new EllipseGeometry(new Point(x, y), 11 * k, 4 * k)); g.Children.Add(new EllipseGeometry(new Point(x - 5 * k, y - 2.6 * k), 5.4 * k, 4.4 * k)); g.Children.Add(new EllipseGeometry(new Point(x + 3 * k, y - 4 * k), 6.4 * k, 5.4 * k)); g.Freeze(); d.DrawGeometry(b, null, g); }
    static double Ease(double t) { return t < 0 ? 0 : t > 1 ? 1 : t; }

    protected override void OnRender(DrawingContext d) {
      double w = Wide, h = Hour % 24; if (h < 0) h += 24; double l = (Cx - R) * (1 - w), r = Cx + R + (SW - Cx - R) * w, t = (SH / 2 - R) * (1 - w), b = SH / 2 + R + (SH / 2 - R) * w, rad = R + (15 - R) * w; Rect box = new Rect(l, t, Math.Max(1, r - l), Math.Max(1, b - t));
      RectangleGeometry clip = new RectangleGeometry(box, rad, rad); clip.Freeze();
      d.DrawRoundedRectangle(S(Colors.Black, .3), null, new Rect(box.X - 2, box.Y - .5, box.Width + 4, box.Height + 5), rad + 2, rad + 2);
      d.PushClip(clip); Paint(d, h, w); 
      if (w > .02) { LinearGradientBrush a = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; byte x = (byte)(150 * w); foreach (double[] q in new[] { new[] { 0, 1.0 }, new[] { .3, .25 }, new[] { .42, 0 }, new[] { .56, 0 }, new[] { .72, .45 }, new[] { 1, 1.0 } }) a.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(x * q[1]), 5, 9, 22), q[0])); d.DrawRectangle(F(a), null, new Rect(0, 0, SW, SH)); }
      d.Pop();
      LinearGradientBrush ring = new LinearGradientBrush(Look.C("#F2FFFFFF"), Look.C("#59FFFFFF"), 60); d.DrawRoundedRectangle(null, Pn(F(ring), 2.2), box, rad, rad); Rect inn = box; inn.Inflate(-1.8, -1.8); d.DrawRoundedRectangle(null, Pn(S(Colors.Black, .28), 1), inn, Math.Max(1, rad - 1.8), Math.Max(1, rad - 1.8));
    }
    void Paint(DrawingContext d, double h, double w) {
      bool wet = Sky.Wet(Code), snow = Code.Contains("snow"), fog = Code.StartsWith("fog"), storm = Code.Contains("thunder"); double grey = Fire ? 0 : fog ? .6 : storm ? .72 : wet ? .58 : Code.StartsWith("cloudy") ? .46 : Code.StartsWith("partly") ? .14 : 0;
      Color[] c = Palette(h); double night = 1 - Ease((h - (Rise - 1.4)) / 1.3) + Ease((h - (Set + .4)) / 1.2); night = Math.Min(1, night); if (grey > 0) { Color dull = Mix(Look.C("#8A97A8"), Look.C("#1A2136"), night); Color[] g = c.Select(delegate(Color x) { return Mix(x, dull, grey); }).ToArray(); g[5] = Mix(c[5], dull, grey * .35); c = g; }
      Rect all = new Rect(0, 0, SW, SH); d.DrawRectangle(Down(c[0], 0.0, c[1], .36, c[2], Sea / SH), null, all);
      Random dice = new Random(7); double starry = night * (1 - grey * 1.25);
      if (starry > .02) {
        d.PushOpacity(Math.Min(1, starry)); d.PushTransform(new RotateTransform(-14, SW / 2, 22)); d.DrawEllipse(Halo(Look.C("#8FA6FF"), .3), null, new Point(SW / 2 + 26, 16), 150, 15); d.Pop();   // 銀河
        for (int i = 0; i < 120; i++) { double x = dice.NextDouble() * SW, y = Math.Pow(dice.NextDouble(), 1.3) * 44, z = .35 + Math.Pow(dice.NextDouble(), 4) * .95; d.DrawEllipse(S(i % 6 == 0 ? Look.C("#FFE3BC") : Look.C("#E4ECFF"), .35 + dice.NextDouble() * .65), null, new Point(x, y), z, z); } d.Pop();
      }
      // 太陽、月亮：小圓窗裡走小弧，展開後走大弧
      double p = (h - Rise) / Math.Max(.5, Set - Rise), span = 27 + 70 * w, sx = Cx + (p - .5) * 2 * span, sy = Sea + 3 - Math.Sin(Math.Max(0, Math.Min(1, p)) * Math.PI) * 38; bool sun = p > -.06 && p < 1.06; double low = 1 - Math.Sin(Math.Max(0, Math.Min(1, p)) * Math.PI);
      double nl = 24 - Set + Rise, np = ((h >= Set ? h - Set : h + 24 - Set)) / nl, mx = Cx + (np - .5) * 2 * (span * .8), my = Sea - 9 - Math.Sin(np * Math.PI) * 25; if (Fire) { mx = Cx - 14; my = 17; }
      if (sun) { Color warm = Mix(Look.C("#FFF6D8"), Look.C("#FFB25A"), low); double see = grey > .4 ? 0 : 1 - grey * .95; if (p < 0) sy += -p * 90; if (p > 1) sy += (p - 1) * 90; d.DrawEllipse(Halo(warm, .85 * see), null, new Point(sx, sy), 40 + 26 * low, 34 + 14 * low); d.DrawEllipse(S(Mix(Look.C("#FFFDF2"), Look.C("#FFE3A8"), low), see), null, new Point(sx, sy), 6.6 + 1.6 * low, 6.6 + 1.6 * low); }
      else if (night > .5) {
        double see = grey > .5 ? 0 : 1 - grey * .8, mr = 6.4; d.DrawEllipse(Halo(Look.C("#DCE6FF"), .5 * see * (.35 + .65 * Math.Sin(Phase * Math.PI))), null, new Point(mx, my), 30, 26); d.DrawEllipse(S(Look.C("#5A6890"), .35 * see), null, new Point(mx, my), mr, mr);
        StreamGeometry m = new StreamGeometry(); double k = Math.Cos(Phase * 2 * Math.PI); bool wax = Phase < .5; using (StreamGeometryContext g = m.Open()) { g.BeginFigure(new Point(mx, my - mr), true, true); g.ArcTo(new Point(mx, my + mr), new Size(mr, mr), 0, false, wax ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true); g.ArcTo(new Point(mx, my - mr), new Size(Math.Max(.01, Math.Abs(k) * mr), mr), 0, false, wax == (k > 0) ? SweepDirection.Counterclockwise : SweepDirection.Clockwise, true, true); } m.Freeze(); d.DrawGeometry(S(Look.C("#FFF7E0"), see), null, m);   // 真的月相
      }
      if (Fire) Bursts(d);
      double cl = fog ? 0 : wet || Code.StartsWith("cloudy") ? 1 : Code.StartsWith("partly") ? .75 : Code.StartsWith("fair") ? .5 : 0; if (Fire) cl = 0;
      if (cl > 0) { Brush q = Down(Mix(Mix(Colors.White, c[1], .15 + grey * .6), Look.C("#2A3350"), night * .7), 0.0, Mix(Mix(Colors.White, c[2], .5), Look.C("#1A2240"), night * .75), 1.0); d.PushOpacity(.9); double[][] pos = { new double[] { Cx - 19, 19, .95 }, new double[] { Cx + 24, 13, .7 }, new double[] { 44, 15, 1.1 }, new double[] { 246, 20, 1.2 }, new double[] { Cx + 2, 9, 1.15 }, new double[] { 204, 11, 1 }, new double[] { 88, 10, 1 }, new double[] { 292, 11, .9 } }; for (int i = 0; i < (int)Math.Round(pos.Length * cl); i++) Puff(d, pos[i][0], pos[i][1], pos[i][2], q); d.Pop(); }
      d.DrawGeometry(Down(Mix(c[4], c[2], .5), 0.0, Mix(c[4], c[2], .74), 1.0), null, H1); d.DrawGeometry(Down(Mix(c[4], c[2], .16), 0.0, Mix(c[4], c[2], .45), 1.0), null, H2); d.DrawGeometry(S(Mix(c[4], c[5], .42), 1), null, H3);
      // 湖
      d.DrawRectangle(Down(Mix(c[2], c[3], .45), 0.0, c[3], .3, Mix(c[3], c[5], .55), 1.0), null, new Rect(0, Sea, SW, SH - Sea)); d.PushOpacity(.26); d.PushTransform(new ScaleTransform(1, -.62, 0, Sea)); d.DrawGeometry(S(Mix(c[4], c[5], .4), 1), null, H2); d.Pop(); d.Pop();
      double gx = sun ? sx : mx, shine = sun ? 1 - grey : night > .5 ? .62 * (1 - grey) : 0; Color gc = sun ? Mix(Look.C("#FFFFFF"), Look.C("#FFD08A"), low) : Look.C("#DCE6FF"); Random rip = new Random(3);
      for (int i = 0; i < 15 && shine > .03; i++) { double y = Sea + 1.4 + i * 2.05, spread = 2 + i * .75, x = gx + (rip.NextDouble() - .5) * spread * 1.6; d.DrawEllipse(S(gc, shine * (.8 - i * .045)), null, new Point(x, y), spread * (.6 + rip.NextDouble() * .7), .55); }
      for (int i = 0; i < 26; i++) { double y = Sea + 3 + rip.NextDouble() * 28, x = rip.NextDouble() * SW, z = 4 + rip.NextDouble() * 9; d.DrawLine(Pn(S(Mix(c[2], Colors.White, .4), .16), .7), new Point(x, y), new Point(x + z, y)); }
      // 湖心亭、曲橋、小船
      double ax = Cx + 13, ay = Sea + 4.5; Color red = Mix(Look.C("#C64F35"), c[5], night * .62 + grey * .25), wood = Mix(Look.C("#7A3324"), c[5], night * .6), dark = Mix(c[5], Look.C("#0A0D18"), .2); bool lit = night > .35 || wet || storm;
      d.PushOpacity(.3); d.PushTransform(new TranslateTransform(ax, ay + 1.4)); d.PushTransform(new ScaleTransform(1, -.72)); d.DrawGeometry(S(red, 1), null, Roof1); d.DrawGeometry(S(red, 1), null, Roof2); d.DrawGeometry(S(wood, 1), null, Posts); d.Pop(); d.Pop(); d.Pop();
      Pen deck = Pn(S(wood, 1), 1.1), leg = Pn(S(dark, .8), .7); Point[] z0 = { new Point(ax + 11, ay - .8), new Point(ax + 34, ay + 1.4), new Point(ax + 48, ay - 2.2), new Point(ax + 74, ay + .4), new Point(ax + 92, ay - 3), new Point(SW, ay - 1) }; for (int i = 0; i + 1 < z0.Length; i++) { d.DrawLine(deck, z0[i], z0[i + 1]); for (double q = .2; q < 1; q += .3) { Point m = z0[i] + (z0[i + 1] - z0[i]) * q; d.DrawLine(leg, m, new Point(m.X, m.Y + 2.6)); } }
      if (lit) { double g = Math.Max(.55, night); d.DrawEllipse(Halo(Look.C("#FFB45A"), .75 * g), null, new Point(ax, ay - 5), 22, 13); d.DrawRectangle(S(Look.C("#FFDFA0"), .92 * g), null, new Rect(ax - 7.4, ay - 7.8, 14.8, 6.6)); for (int i = 0; i < z0.Length; i++) { d.DrawEllipse(Halo(Look.C("#FFB45A"), .7 * g), null, new Point(z0[i].X, z0[i].Y - 2.4), 5, 4.4); d.DrawEllipse(S(Look.C("#FFE3A6"), g), null, new Point(z0[i].X, z0[i].Y - 2.4), .9, 1.1); } for (int i = 0; i < 6; i++) d.DrawEllipse(S(Look.C("#FFC97A"), .42 * g), null, new Point(ax + (rip.NextDouble() - .5) * 9, ay + 3 + i * 2), 4 + rip.NextDouble() * 3, .5); }
      d.DrawEllipse(S(dark, 1), null, new Point(ax, ay + .6), 15, 1.7); d.PushTransform(new TranslateTransform(ax, ay)); d.DrawGeometry(S(wood, 1), null, Posts); d.DrawGeometry(Down(Mix(red, Colors.White, .16 * (1 - night)), 0.0, red, 1.0), null, Roof1); d.DrawGeometry(Down(Mix(red, Colors.White, .2 * (1 - night)), 0.0, red, 1.0), null, Roof2); d.DrawLine(Pn(S(Mix(Look.C("#E9B27C"), c[5], night * .5), 1), 1.1), new Point(0, -23), new Point(0, -26)); d.Pop();
      double bx = Cx - 19; d.PushTransform(new TranslateTransform(bx, Sea + 13)); d.DrawGeometry(S(Mix(Look.C("#5A4636"), c[5], .3 + night * .5), 1), null, Boat); if (lit) { d.DrawEllipse(Halo(Look.C("#FFB45A"), .8), null, new Point(6, -3), 6, 5); d.DrawEllipse(S(Look.C("#FFE3A6"), 1), null, new Point(6, -3), .9, .9); } d.Pop();
      if (Lanterns) { Random sk = new Random(11); for (int i = 0; i < 16; i++) { double x = 10 + sk.NextDouble() * 292, y = 5 + sk.NextDouble() * 34, s = .8 + sk.NextDouble() * .9; if (i < 4) { x = Cx - 26 + i * 15; y = 10 + (i * 13) % 24; } d.DrawEllipse(Halo(Look.C("#FF9A48"), .75), null, new Point(x, y), 7 * s, 7 * s); d.DrawRoundedRectangle(S(Look.C("#FFC46E"), 1), null, new Rect(x - 1.7 * s, y - 2.3 * s, 3.4 * s, 4.4 * s), 1.2, 1.2); } }   // 元宵天燈
      if (!wet && !fog && night < .3 && !storm) { Pen bird = Pn(S(c[5], .75), .9); foreach (double[] q in new[] { new double[] { Cx - 10, 24, 1.0 }, new double[] { Cx - 2, 20, .8 }, new double[] { Cx - 16, 29, .7 }, new double[] { 226, 22, 1 }, new double[] { 234, 26, .8 } }) { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext e = g.Open()) { e.BeginFigure(new Point(q[0] - 3.4 * q[2], q[1] - 1.2 * q[2]), false, false); e.QuadraticBezierTo(new Point(q[0] - 1.4 * q[2], q[1] - 2.2 * q[2]), new Point(q[0], q[1]), true, true); e.QuadraticBezierTo(new Point(q[0] + 1.4 * q[2], q[1] - 2.2 * q[2]), new Point(q[0] + 3.4 * q[2], q[1] - 1.2 * q[2]), true, true); } g.Freeze(); d.DrawGeometry(null, bird, g); } }
      if (fog) for (int i = 0; i < 5; i++) d.DrawRectangle(Down(Color.FromArgb(0, 226, 232, 240), 0.0, Color.FromArgb((byte)(150 - night * 80), 226, 232, 240), .5, Color.FromArgb(0, 226, 232, 240), 1.0), null, new Rect(0, 22 + i * 9, SW, 17));
      d.DrawGeometry(Down(Mix(c[5], c[3], .12), 0.0, dark, 1.0), null, Shore); Pen reed = Pn(S(dark, 1), .9); Random rd = new Random(5); for (int i = 0; i < 22; i++) { double x = i < 11 ? rd.NextDouble() * 46 : 258 + rd.NextDouble() * 52, y = i < 11 ? 72 : 71, q = 6 + rd.NextDouble() * 9; d.DrawLine(reed, new Point(x, y + 4), new Point(x + 2.4, y - q)); }
      if (wet) { Random rn = new Random(9); int n = storm || Code.StartsWith("heavy") ? 95 : Code.StartsWith("light") ? 40 : 65; Pen drop = Pn(S(Look.C("#DDEBFF"), .5), .8); for (int i = 0; i < n; i++) { double x = rn.NextDouble() * (SW + 10), y = rn.NextDouble() * SH; if (snow) d.DrawEllipse(S(Colors.White, .9), null, new Point(x, y), .7 + rn.NextDouble() * .7, .7 + rn.NextDouble() * .7); else d.DrawLine(drop, new Point(x, y), new Point(x - 1.8, y + 6)); } }
      if (storm) d.DrawGeometry(null, Pn(S(Look.C("#FFF3C4"), .95), 1.3), Geometry.Parse("M" + (Cx - 14) + ",12 l-4,9 l5,0 l-5,11"));
    }
    void Bursts(DrawingContext d) {   // Spark：0～1 一輪
      double[][] b = { new[] { Cx + 13, 17, 15, 0 }, new[] { Cx - 25, 27, 10, .35 }, new[] { 212, 15, 16, .6 }, new[] { 66, 17, 15, .2 }, new[] { 262, 25, 12, .8 }, new[] { 104, 11, 10, .72 } }; Color[] k = { Look.C("#FFD27A"), Look.C("#FF7E9A"), Look.C("#8CD8FF"), Look.C("#C6A2FF"), Look.C("#9DF0B8"), Look.C("#FFB06A") };
      for (int i = 0; i < b.Length; i++) {
        double t = Spark + b[i][3]; t -= Math.Floor(t); double g = 1 - Math.Pow(1 - Math.Min(1, t * 1.7), 3), a = t < .55 ? 1 : (1 - t) / .45, r = b[i][2] * g; if (a <= 0) continue; d.DrawEllipse(Halo(k[i], .42 * a), null, new Point(b[i][0], b[i][1]), r * 1.6 + 3, r * 1.6 + 3); int n = 16;
        for (int j = 0; j < n; j++) { double q = j * 2 * Math.PI / n + i, s = j % 2 == 0 ? 1 : .68, cs = Math.Cos(q), sn = Math.Sin(q), fall = t * t * 5; Point e = new Point(b[i][0] + cs * r * s, b[i][1] + sn * r * s + fall), m = new Point(b[i][0] + cs * r * s * .55, b[i][1] + sn * r * s * .55 + fall * .5); d.DrawLine(Pn(S(k[i], .55 * a), .8), m, e); d.DrawEllipse(S(Mix(k[i], Colors.White, .55), a), null, e, .95, .95); }
        d.DrawEllipse(S(k[i], .22 * a), null, new Point(b[i][0], Sea + 9 + i % 3 * 5), r * .9, 1.6);   // 水面上的倒影
      }
    }
  }

  class CalView : StackPanel {
    const double RH = 38, CW = 42; readonly Notes data; readonly bool live; readonly WeatherView sky; public readonly Scene View = new Scene(); Grid names; Border back; bool picking; public Action<string> Drag; public Border Hide, Size1;  TextBlock sizeText; public Action HideMe;
    readonly TextBlock day, week, sub, title; readonly Canvas grid = new Canvas { ClipToBounds = true }; readonly StackPanel agenda = new StackPanel { Margin = new Thickness(18, 2, 16, 0) }; readonly Grid bar; readonly Border fold; readonly System.Windows.Shapes.Path foldMark;
    DateTime today = DateTime.Now.Date, sel = DateTime.Now.Date, at = DateTime.Now.Date; int row, rows; readonly List<Grid> lines = new List<Grid>(); bool month; bool? wide; public Action Picked; public DateTime Selected { get { return sel; } } public bool Other { get { return sel != today; } } public bool Month { get { return month; } } public int Rows { get { return rows; } }
    readonly DispatcherTimer beat = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) }, fire = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) }; int fired;
    public static readonly DependencyProperty SpreadProperty = DependencyProperty.Register("Spread", typeof(double), typeof(CalView), new PropertyMetadata(0.0, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { ((CalView)o).Lay(); }));
    double Spread { get { return (double)GetValue(SpreadProperty); } set { SetValue(SpreadProperty, value); } }

    public CalView(Notes n, bool on, WeatherView w) {
      data = n; live = on; sky = w; month = !n.week;
      day = Look.Text("", 58, "#FFFFFF", FontWeights.Light); day.FontFamily = Look.Num; day.LineHeight = 58; day.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; day.Margin = new Thickness(9, 0, 0, 2); day.IsHitTestVisible = false;
      week = Look.Text("", 18, "#FFFFFF", FontWeights.Medium); week.HorizontalAlignment = HorizontalAlignment.Right; sub = Look.Text("", 13, "#D9FFFFFF", FontWeights.Normal); sub.HorizontalAlignment = HorizontalAlignment.Right; sub.Margin = new Thickness(0, 3, 0, 0);
      StackPanel right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 11, 0), IsHitTestVisible = false }; right.Children.Add(week); right.Children.Add(sub);
      Grid head = new Grid { Width = Scene.SW, Height = Scene.SH, Margin = new Thickness(14, 13, 14, 8), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = Lang.T("按一下展開風景；抓著它可以把整塊搬走，連按兩下回原位", "Click to open the view. Drag to move this side, double-click to put it back") }; ToolTipService.SetInitialShowDelay(head, 900);
      head.Children.Add(View); head.Children.Add(day); head.Children.Add(right); Look.Grip(head, null, delegate(string k) { if (Drag != null) Drag(k); }, delegate { wide = !Wide; Open(true); if (Wide) Fire(); }); Children.Add(head);
      Hide = Look.Tool(Look.GHide, 11, Lang.T("收起右邊（要叫回來：按螢幕邊的小把手，或 Ctrl+Alt+3）", "Hide this side (bring it back with the tab at the screen edge, or Ctrl+Alt+3)"), delegate { if (HideMe != null) HideMe(); }); Hide.Width = Hide.Height = 22; Hide.HorizontalAlignment = HorizontalAlignment.Right; Hide.VerticalAlignment = VerticalAlignment.Top; Hide.Margin = new Thickness(0, 2, 3, 0); Hide.Opacity = 0; head.Children.Add(Hide); MouseEnter += delegate { Hide.BeginAnimation(OpacityProperty, Look.To(1, 140)); }; MouseLeave += delegate { Hide.BeginAnimation(OpacityProperty, Look.To(0, 200)); };
      // 週／月
      string[] nm = Lang.Zh ? new[] { "一", "二", "三", "四", "五", "六", "日" } : new[] { "M", "T", "W", "T", "F", "S", "S" }; bar = new Grid { Height = 30, Margin = new Thickness(0, 1, 0, 0) }; title = Look.Text("", 15.5, "#FFFFFF", FontWeights.SemiBold); title.Margin = new Thickness(9, 0, 9, 1); Border tb = new Border { Child = title, Height = 26, CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand, ToolTip = Lang.T("按一下直接挑月份", "Click to jump to a month") }; tb.MouseEnter += delegate { tb.Background = Look.B("#1FFFFFFF"); }; tb.MouseLeave += delegate { tb.Background = Brushes.Transparent; }; tb.MouseLeftButtonUp += delegate { Months(!picking); }; bar.Children.Add(tb);
      StackPanel tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; back = new Border { Child = Look.Text(Lang.T("今天", "Today"), 12.5, "#FFD9B0", FontWeights.Medium), Padding = new Thickness(10, 0, 10, 1), Height = 24, CornerRadius = new CornerRadius(12), Background = Look.B("#1FFFFFFF"), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center }; back.MouseLeftButtonUp += delegate { picking = false; Pick(today); }; tools.Children.Add(back); sizeText = Look.Text("", 12.5, "#F2F5FA", FontWeights.Medium); Size1 = new Border { Child = sizeText, Padding = new Thickness(10, 0, 10, 1), Margin = new Thickness(5, 0, 2, 0), Height = 24, CornerRadius = new CornerRadius(12), Background = Look.B("#1FFFFFFF"), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center }; Size1.MouseEnter += delegate { Size1.Background = Look.B("#38FFFFFF"); }; Size1.MouseLeave += delegate { Size1.Background = Look.B("#1FFFFFFF"); }; Size1.MouseLeftButtonUp += delegate { Flip(); }; tools.Children.Add(Size1); tools.Children.Add(Look.Tool("M6,14.5 L12,8.5 L18,14.5", 12, Lang.T("往前", "Back"), delegate { Turn(-1); })); tools.Children.Add(Look.Tool("M6,9.5 L12,15.5 L18,9.5", 12, Lang.T("往後", "Forward"), delegate { Turn(1); })); bar.Children.Add(tools);
      names = new Grid { Height = 20, Width = CW * 7 }; for (int i = 0; i < 7; i++) { TextBlock t = Look.Text(nm[i], 12, i > 4 ? "#F0A070" : "#99FFFFFF", FontWeights.Normal); t.Width = CW; t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(i * CW, 0, 0, 0); names.Children.Add(t); }
      grid.Width = CW * 7; foldMark = Look.Glyph("M6,10 L12,15 L18,10", 11, "#99FFFFFF", 1.8); fold = new Border { Height = 16, Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = foldMark }; fold.MouseLeftButtonUp += delegate { Flip(); };
      StackPanel s = new StackPanel(); s.Children.Add(bar); s.Children.Add(names); s.Children.Add(grid); s.Children.Add(fold);
      LinearGradientBrush edge = new LinearGradientBrush(Look.C("#8C000000"), Look.C("#3DFFFFFF"), 90); edge.Freeze(); LinearGradientBrush fill = new LinearGradientBrush(Look.C("#52000000"), Look.C("#24000000"), 90); fill.Freeze();
      Border inset = new Border { Margin = new Thickness(14, 0, 14, 4), CornerRadius = new CornerRadius(15), Background = fill, BorderBrush = edge, BorderThickness = new Thickness(1), Padding = new Thickness(8, 3, 8, 0), Child = s }; inset.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { e.Handled = true; Turn(e.Delta > 0 ? -1 : 1); }; Children.Add(inset);
      Children.Add(sky); Children.Add(sky.Picker); Children.Add(agenda); sky.DayPicked = Pick;
      sky.Got = delegate { Look1(false); }; beat.Tick += delegate { if (!Other) Look1(false); }; if (live) beat.Start(); fire.Tick += delegate { View.Spark = (View.Spark + .017) % 1; View.InvalidateVisual(); if (--fired <= 0 || !View.IsVisible) { fire.Stop(); View.Spark = .4; View.InvalidateVisual(); } };
      Spread = month ? 1 : 0; Build(); Tell(false); Look1(false); Open(false); if (live) Loaded += delegate { Fire(); };
    }
    public void Bye() { beat.Stop(); fire.Stop(); }
    public void Today(DateTime d) { bool follow = sel == today; today = d.Date; if (follow) { sel = at = today; wide = null; } Build(); Tell(false); Look1(false); Open(false); Fire(); if (Picked != null) Picked(); }
    static DateTime Mon(DateTime d) { return d.AddDays(-(((int)d.DayOfWeek + 6) % 7)); }

    // ---- 風景 ----
    bool Wide { get { return wide ?? Almanac.Feast(sel) != null; } }
    void Open(bool move) { double to = Wide ? 1 : 0; if (move && Look.Motion) View.BeginAnimation(Scene.WideProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(620 * Look.Slow)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } }); else { View.BeginAnimation(Scene.WideProperty, null); View.Wide = to; } }
    void Fire() { if (!live || !View.Fire || !Look.Motion) return; fired = 260; fire.Start(); }   // 放 12 秒就停，平常不耗電
    void Look1(bool travel) {
      string f = Almanac.Feast(sel); Place p = sky.Here; double rise, set; Almanac.Sun(sel, p.lat, p.lon, out rise, out set); View.Rise = rise; View.Set = set; DateTime now = DateTime.Now; double h = now.Hour + now.Minute / 60.0; string code = sky.Code(sel, today);
      if (Other) { KeyValuePair<DateTime, Due> e = On(sel).FirstOrDefault(); h = e.Value != null ? e.Key.Hour + e.Key.Minute / 60.0 : (rise + set) / 2 - 1.5; } if (Almanac.Night(f)) h = 21.5; View.Phase = Almanac.Moon(sel.AddHours(h)); bool was = View.Fire; View.Fire = Almanac.Party(f); View.Lanterns = f == "元宵節"; View.Code = f == "中秋節" ? "clearsky_night" : code ?? "fair_day";
      if (travel && Look.Motion) { double from = View.Hour % 24, to = h + (sel >= from0 ? 24 : -24); from0 = sel; DoubleAnimation a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(1150 * Look.Slow)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop }; View.Hour = h; View.BeginAnimation(Scene.HourProperty, a); if (View.Fire && !was) Fire(); }   // 換日期：太陽月亮快轉一圈
      else { View.BeginAnimation(Scene.HourProperty, null); View.Hour = h; View.InvalidateVisual(); from0 = sel; }
    }
    DateTime from0;

    // ---- 行程 ----
    public List<KeyValuePair<DateTime, Due>> On(DateTime d) {
      List<KeyValuePair<DateTime, Due>> r = new List<KeyValuePair<DateTime, Due>>();
      foreach (Due u in data.todos.Where(delegate(Todo t) { return !t.done || t.every != null; }).Cast<Due>().Concat(data.cards.Cast<Due>())) { if (u.when == null || u.mute) continue; DateTime x = u.every == null ? u.At() : d < DateTime.Now.Date ? DateTime.MaxValue : Remind.Next(u.every, d.AddSeconds(-1)); if (x.Date == d) r.Add(new KeyValuePair<DateTime, Due>(x, u)); }
      return r.OrderBy(delegate(KeyValuePair<DateTime, Due> x) { return x.Key; }).ToList();
    }
    public void Refresh() { Build(); Agenda(); }
    void Agenda() {
      agenda.Children.Clear(); List<KeyValuePair<DateTime, Due>> l = On(sel); if (!Other) l = l.Where(delegate(KeyValuePair<DateTime, Due> x) { return x.Key > DateTime.Now; }).ToList();
      foreach (KeyValuePair<DateTime, Due> e in l.Take(3)) {
        Grid g = new Grid { Height = 26 }; g.Children.Add(new Border { Width = 3, Height = 15, CornerRadius = new CornerRadius(1.5), Background = Look.B("#F0A070"), HorizontalAlignment = HorizontalAlignment.Left }); TextBlock a = Look.Text(e.Key.ToString("HH:mm"), 13.5, "#FFD9B0", FontWeights.Medium), b = Look.Text(Remind.Bare(e.Value).Replace("\n", " "), 14, "#F2F5FA", FontWeights.Normal); a.FontFamily = Look.Num; a.Margin = new Thickness(11, 0, 0, 0); b.Margin = new Thickness(58, 0, 0, 0); b.TextTrimming = TextTrimming.CharacterEllipsis; g.Children.Add(a); g.Children.Add(b); agenda.Children.Add(g);
      }
      if (l.Count > 3) { TextBlock m = Look.Text(Lang.T("還有 " + (l.Count - 3) + " 件", (l.Count - 3) + " more"), 12.5, "#99FFFFFF", FontWeights.Normal); m.Margin = new Thickness(58, 0, 0, 4); agenda.Children.Add(m); }
      if (l.Count == 0 && Other) { TextBlock m = Look.Text(sel < today ? Lang.T("這天沒有記事", "Nothing noted that day") : Lang.T("這天還沒有事，下面打字就記在這天", "Free. Type below to add to this day"), 13, "#A6FFFFFF", FontWeights.Normal); m.Margin = new Thickness(0, 1, 0, 5); agenda.Children.Add(m); }
    }

    // ---- 換日期、換頁 ----
    public void Pick(DateTime d) { d = d.Date; bool same = d == sel; sel = at = d; wide = null; picking = false; Build(); Tell(!same); sky.Day(Other ? (DateTime?)sel : null); Look1(!same); Open(true); if (Picked != null) Picked(); }
    public void SetMonth(bool on, bool move) { month = on; data.week = !on; if (Saved != null) Saved(); Build(); if (move && Look.Motion) BeginAnimation(SpreadProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(300 * Look.Slow)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } }); else { BeginAnimation(SpreadProperty, null); Spread = on ? 1 : 0; } } public Action Saved;
    // 一週／整月：縮起來一定回到今天這一週
    public void Flip() { if (picking) { Months(false); return; } if (month) { if (Other || Mon(at) != Mon(today)) Pick(today); SetMonth(false, true); } else SetMonth(true, true); }
    public void Turn(int k) { if (picking) at = at.AddYears(k); else at = month ? new DateTime(at.Year, at.Month, 1).AddMonths(k) : at.AddDays(7 * k); if (month && at.Year == sel.Year && at.Month == sel.Month) at = sel; Build(); Slide(k); }
    // 翻月：整頁往上或往下滑進來
    void Slide(int k) { if (!Look.Motion || !live) return; TranslateTransform t = new TranslateTransform(0, k * 30); grid.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, Look.To(0, 260)); grid.Opacity = .1; grid.BeginAnimation(OpacityProperty, Look.To(1, 240)); }
    public void Months(bool on) { picking = on; Build(); Slide(on ? -1 : 1); }
    void Year12() {
      names.Visibility = Visibility.Hidden; double tall = Math.Max(4, rows) * RH, step = tall / 3; grid.Height = tall; for (int i = 0; i < 12; i++) {
        DateTime m = new DateTime(at.Year, i + 1, 1); bool on = at.Month == i + 1, now = today.Year == at.Year && today.Month == i + 1; TextBlock t = Look.Text(Lang.Zh ? (i + 1) + " 月" : m.ToString("MMM", CultureInfo.InvariantCulture), 16, on ? "#2A1C10" : now ? "#FFC98F" : "#F2F5FA", on || now ? FontWeights.SemiBold : FontWeights.Normal); t.HorizontalAlignment = HorizontalAlignment.Center; Border b = new Border { Width = 67, Height = step - 7, CornerRadius = new CornerRadius(13), Child = t, Cursor = Cursors.Hand, Background = on ? Gold : Look.B("#12FFFFFF"), BorderBrush = Look.B(now && !on ? "#8CE9B27C" : "#00FFFFFF"), BorderThickness = new Thickness(1), Tag = "m" + (i + 1) };
        b.MouseEnter += delegate { if (!on) b.Background = Look.B("#2EFFFFFF"); }; b.MouseLeave += delegate { if (!on) b.Background = Look.B("#12FFFFFF"); }; b.MouseLeftButtonUp += delegate { at = m.Year == sel.Year && m.Month == sel.Month ? sel : m; if (!month) SetMonth(true, false); Months(false); }; Canvas.SetLeft(b, 3 + i % 4 * 73.5); Canvas.SetTop(b, 2 + i / 4 * step); grid.Children.Add(b);
      }
    }
    static readonly Brush Gold = Warm(); static Brush Warm() { LinearGradientBrush g = new LinearGradientBrush(Look.C("#FFDDB3"), Look.C("#E2A469"), 90); g.Freeze(); return g; }
    void Tell(bool move) {
      string[] w = { "日", "一", "二", "三", "四", "五", "六" }; string f = Almanac.Feast(sel); day.Text = sel.Day.ToString(); week.Text = Lang.Zh ? "星期" + w[(int)sel.DayOfWeek] : sel.ToString("dddd", CultureInfo.InvariantCulture); sub.Text = Lang.Zh ? sel.Month + "月　" + (f ?? Almanac.Term(sel) ?? "農曆" + System.Text.RegularExpressions.Regex.Replace(Almanac.LunarName(sel), "^.*月", "")) : f ?? sel.ToString("MMMM", CultureInfo.InvariantCulture); sub.Foreground = Look.B(f != null ? "#FFD9A0" : "#D9FFFFFF");
      if (move && Look.Motion) { TranslateTransform t = new TranslateTransform(0, 14); day.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, Look.To(0, 320)); day.Opacity = 0; day.BeginAnimation(OpacityProperty, Look.To(1, 260)); } Agenda();
    }
    void Build() {
      grid.Children.Clear(); lines.Clear(); title.Text = picking ? (Lang.Zh ? at.Year + " 年" : at.Year.ToString()) : Lang.Zh ? at.Year + " 年 " + at.Month + " 月" : at.ToString("MMMM yyyy", CultureInfo.InvariantCulture); back.Visibility = Other || at.Year != today.Year || at.Month != today.Month || !month && Mon(at) != Mon(today) ? Visibility.Visible : Visibility.Collapsed;
      foldMark.Data = Geometry.Parse(month || picking ? "M6,15 L12,10 L18,15" : "M6,10 L12,15 L18,10"); fold.ToolTip = picking ? Lang.T("回到日曆", "Back") : month ? Lang.T("月曆縮成這一週", "Show this week only") : Lang.T("展開整個月", "Show the whole month"); sizeText.Text = picking ? Lang.T("回日曆", "Back") : month ? Lang.T("縮成一週", "One week") : Lang.T("展開", "Open"); Size1.ToolTip = fold.ToolTip; if (picking) { Year12(); return; } names.Visibility = Visibility.Visible;
      DateTime first = Mon(new DateTime(at.Year, at.Month, 1)); rows = ((new DateTime(at.Year, at.Month, 1).AddMonths(1) - first).Days + 6) / 7; row = (Mon(at) - first).Days / 7;
      for (int i = 0; i < rows; i++) {
        Grid g = new Grid { Width = CW * 7, Height = RH }; if (first.AddDays(i * 7) == Mon(today)) g.Children.Add(new Border { CornerRadius = new CornerRadius(12), Background = Look.B("#14FFFFFF"), Margin = new Thickness(1, 0, 1, 0) });   // 這一週
        for (int j = 0; j < 7; j++) g.Children.Add(Cell1(first.AddDays(i * 7 + j), j)); lines.Add(g); if (i != row) grid.Children.Add(g);
      }
      grid.Children.Add(lines[row]); Lay();
    }
    UIElement Cell1(DateTime d, int col) {
      bool on = d == sel, now = d == today, dim = d.Month != at.Month && month, off = col > 4; int n = d >= today.AddDays(-60) ? On(d).Count(delegate(KeyValuePair<DateTime, Due> x) { return x.Value.every == null || !x.Value.every.StartsWith("w127@") && !x.Value.every.StartsWith("w62@"); }) : 0; string f = Almanac.Feast(d);
      int kind; string mark = Almanac.Mark(d, out kind);
      TextBlock t = Look.Text(d.Day.ToString(), 16, on ? "#2A1C10" : now ? "#FFC98F" : dim ? "#61FFFFFF" : off ? "#FFC9A8" : "#FFFFFF", on || now ? FontWeights.SemiBold : FontWeights.Normal), u = Look.Text(mark, 10, on ? (kind > 0 ? "#8A3A12" : "#99402A14") : kind == 2 ? "#FFC46B" : kind == 1 ? "#86E0BE" : "#99FFFFFF", kind > 0 ? FontWeights.Medium : FontWeights.Normal); t.FontFamily = Look.Num; t.HorizontalAlignment = u.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = u.VerticalAlignment = VerticalAlignment.Top; t.Margin = new Thickness(0, mark == "" ? 8 : 1.5, 0, 0); u.Margin = new Thickness(0, 21, 0, 0); if (dim) u.Opacity = kind == 0 ? .5 : .6; t.IsHitTestVisible = u.IsHitTestVisible = false;
      Border b = new Border { Width = 38, Height = 36, CornerRadius = new CornerRadius(11), Background = on ? Gold : Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; if (now && !on) { b.BorderBrush = Look.B("#B3E9B27C"); b.BorderThickness = new Thickness(1.2); }
      StackPanel dots = new StackPanel { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 5.5, 0) }; for (int i = 0; i < Math.Min(3, n); i++) dots.Children.Add(new System.Windows.Shapes.Ellipse { Width = 4.4, Height = 4.4, Margin = new Thickness(0, 0, 0, 1.2), Fill = Look.B(on ? "#A8420F" : "#FF9E5E") }); if (!Lang.Zh && f != null && n == 0) dots.Children.Add(new System.Windows.Shapes.Ellipse { Width = 4.4, Height = 4.4, Fill = Look.B("#FFD27A") });
      Grid c = new Grid { Width = CW, Height = RH, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(col * CW, 0, 0, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand, Tag = d }; if (on) c.Children.Add(new Shade(11, 4, 2, .45) { Width = 38, Height = 36 }); c.Children.Add(b); c.Children.Add(t); c.Children.Add(u); c.Children.Add(dots); string tip = Lang.Zh ? d.Month + "/" + d.Day + "　" + (f ?? Almanac.LunarName(d)) : f; string fc = sky.Line(d, today); if (fc != null) tip += (tip == null ? "" : "\n") + fc; c.ToolTip = tip; ToolTipService.SetInitialShowDelay(c, 500);
      c.MouseEnter += delegate { if (!on) b.Background = Look.B("#1FFFFFFF"); }; c.MouseLeave += delegate { if (!on) b.Background = Brushes.Transparent; }; c.MouseLeftButtonUp += delegate { Pick(d); }; return c;
    }
    void Lay() { if (picking) return; double s = Spread; grid.Height = RH * (1 + (rows - 1) * s); for (int i = 0; i < lines.Count; i++) { Canvas.SetTop(lines[i], i * RH * s); lines[i].Opacity = i == row ? 1 : Math.Max(0, s * 1.4 - .4); lines[i].Visibility = i == row || s > .02 ? Visibility.Visible : Visibility.Hidden; } }
  }
}
