// OhmDeskside - 天氣：挪威氣象局（MET Norway）的公開預報，不用金鑰。只送出選定地區的座標
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace OhmDeskside {
  public class Place { public string name { get; set; } public double lat { get; set; } public double lon { get; set; } }
  public class WeatherData { public Place place { get; set; } public string at { get; set; } public double now { get; set; } public double low { get; set; } public double high { get; set; } public string sky { get; set; } public string rain { get; set; } public List<DayWeather> days { get; set; } public List<HourWeather> hours { get; set; } }
  public class HourWeather { public string t { get; set; } public double c { get; set; } public string sky { get; set; } public double mm { get; set; } }
  public class DayWeather { public string d { get; set; } public double low { get; set; } public double high { get; set; } public string sky { get; set; } }

  static class Sky {
    const string Ua = "OhmDeskside/1.8 (https://github.com/junglin830/ohm-deskside)";
    static Place P(string n, double a, double o) { return new Place { name = n, lat = a, lon = o }; }
    public static Place[] Known() {
      if (!Lang.Zh) return new[] { P("Taipei", 25.04, 121.56), P("Tokyo", 35.68, 139.69), P("Seoul", 37.57, 126.98), P("Singapore", 1.35, 103.82), P("Sydney", -33.87, 151.21), P("London", 51.51, -.13), P("Paris", 48.86, 2.35), P("Berlin", 52.52, 13.41), P("New York", 40.71, -74.01), P("Los Angeles", 34.05, -118.24) };
      return new[] { P("台北", 25.04, 121.56), P("新北", 25.01, 121.47), P("基隆", 25.13, 121.74), P("桃園", 24.99, 121.30), P("新竹", 24.80, 120.97), P("苗栗", 24.56, 120.82), P("台中", 24.15, 120.67), P("彰化", 24.08, 120.54), P("南投", 23.91, 120.69), P("雲林", 23.71, 120.54), P("嘉義", 23.48, 120.45), P("台南", 22.99, 120.21), P("高雄", 22.63, 120.30), P("屏東", 22.67, 120.49), P("宜蘭", 24.75, 121.75), P("花蓮", 23.99, 121.60), P("台東", 22.76, 121.14), P("澎湖", 23.57, 119.58), P("金門", 24.43, 118.32), P("馬祖", 26.16, 119.95) };
    }
    static string Get(string url) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; using (WebClient c = new WebClient { Encoding = Encoding.UTF8 }) { c.Headers.Add("User-Agent", Ua); return c.DownloadString(url); } }
    static string N(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
    static Dictionary<string, object> D(object o, string k) { object v; Dictionary<string, object> d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
    public static WeatherData Read(string json, Place p, DateTime now) {
      Dictionary<string, object> root = new JavaScriptSerializer { MaxJsonLength = 9000000 }.Deserialize<Dictionary<string, object>>(json); System.Collections.IEnumerable list = (System.Collections.IEnumerable)D(root, "properties")["timeseries"];
      WeatherData w = new WeatherData { place = p, at = now.ToString("yyyy-MM-dd HH:mm"), low = 99, high = -99, hours = new List<HourWeather>() }; bool first = true, wet = false;
      foreach (object o in list) {
        Dictionary<string, object> d = (Dictionary<string, object>)o, data = D(d, "data"), hour = D(data, "next_1_hours"); DateTime t = DateTime.Parse((string)d["time"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal).ToLocalTime(); if (t.AddHours(1) <= now) continue; if (t > now.AddHours(24)) break;
        double c = Convert.ToDouble(D(D(data, "instant"), "details")["air_temperature"], CultureInfo.InvariantCulture); w.low = Math.Min(w.low, c); w.high = Math.Max(w.high, c); string s = hour == null ? null : (string)D(hour, "summary")["symbol_code"];
        if (s != null && w.hours.Count < 25) { Dictionary<string, object> more = D(hour, "details"); object mm; w.hours.Add(new HourWeather { t = t.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), c = c, sky = s, mm = more != null && more.TryGetValue("precipitation_amount", out mm) ? Convert.ToDouble(mm, CultureInfo.InvariantCulture) : 0 }); }
        if (first) { first = false; w.now = c; w.sky = s ?? "cloudy"; wet = Wet(w.sky); } else if (!wet && w.rain == null && s != null && Wet(s) && t < now.AddHours(12)) w.rain = t.ToString("yyyy-MM-dd HH:mm");
      }
      if (first) throw new Exception("no data"); w.days = Days(list, now); return w;
    }
    // 之後九天：每天最低、最高，天氣取最靠近中午的那一筆
    static List<DayWeather> Days(System.Collections.IEnumerable list, DateTime now) {
      List<DayWeather> r = new List<DayWeather>(); DayWeather w = null; double near = 99; int n = 0;
      foreach (object o in list) {
        Dictionary<string, object> d = (Dictionary<string, object>)o, data = D(d, "data"), next = D(data, "next_1_hours") ?? D(data, "next_6_hours"); DateTime t = DateTime.Parse((string)d["time"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal).ToLocalTime(); if (t.Date <= now.Date) continue; string k = t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (w == null || w.d != k) { if (w != null && n < 3) r.Remove(w); w = new DayWeather { d = k, low = 99, high = -99 }; near = 99; n = 0; r.Add(w); } n++; double c = Convert.ToDouble(D(D(data, "instant"), "details")["air_temperature"], CultureInfo.InvariantCulture); w.low = Math.Min(w.low, c); w.high = Math.Max(w.high, c); double far = Math.Abs(t.Hour - 12); if (next != null && far < near) { near = far; w.sky = ((string)D(next, "summary")["symbol_code"]).Replace("_night", "_day"); }
      }
      if (w != null && n < 3) r.Remove(w); r.RemoveAll(delegate(DayWeather x) { return x.sky == null; }); return r;
    }
    public static WeatherData Fetch(Place p) { return Read(Get("https://api.met.no/weatherapi/locationforecast/2.0/compact?lat=" + N(p.lat) + "&lon=" + N(p.lon)), p, DateTime.Now); }
    // 其他地方：打地名，用 OpenStreetMap 找座標
    public static List<Place> Find(string q) {
      List<Place> r = new List<Place>(); foreach (object o in (System.Collections.IEnumerable)new JavaScriptSerializer().DeserializeObject(Get("https://nominatim.openstreetmap.org/search?format=json&limit=6&accept-language=" + (Lang.Zh ? "zh-TW" : "en") + "&q=" + Uri.EscapeDataString(q)))) {
        Dictionary<string, object> d = (Dictionary<string, object>)o; double a = double.Parse((string)d["lat"], CultureInfo.InvariantCulture), b = double.Parse((string)d["lon"], CultureInfo.InvariantCulture); if (r.Any(delegate(Place x) { return Math.Abs(x.lat - a) < .05 && Math.Abs(x.lon - b) < .05; })) continue; string n = (string)d["name"]; r.Add(new Place { name = string.IsNullOrEmpty(n) || n.Length > 12 ? q : n, lat = a, lon = b }); if (r.Count == 3) break;
      }
      return r;
    }
    public static bool Wet(string s) { return s.Contains("rain") || s.Contains("sleet") || s.Contains("snow"); }
    public static string Name(string s) {
      if (s.Contains("thunder")) return Lang.T("雷雨", "Storm"); if (s.Contains("sleet")) return Lang.T("雨夾雪", "Sleet"); if (s.Contains("snow")) return Lang.T("下雪", "Snow"); if (s.Contains("showers")) return Lang.T("陣雨", "Showers"); if (s.StartsWith("lightrain")) return Lang.T("小雨", "Light rain"); if (s.StartsWith("heavyrain")) return Lang.T("大雨", "Heavy rain"); if (s.Contains("rain")) return Lang.T("下雨", "Rain");
      if (s.StartsWith("fog")) return Lang.T("有霧", "Fog"); if (s.StartsWith("clear")) return Lang.T("晴", "Clear"); if (s.StartsWith("fair")) return Lang.T("晴時多雲", "Fair"); if (s.StartsWith("partly")) return Lang.T("多雲", "Partly cloudy"); return Lang.T("陰", "Cloudy");
    }
  }

  // 天氣圖示：太陽、月亮、雲、雨、雷、雪、霧，直接畫
  class SkyIcon : FrameworkElement {
    string s = "cloudy"; public string Code { set { s = value; InvalidateVisual(); } } public SkyIcon() { Width = Height = 50; IsHitTestVisible = false; }
    static Brush G(string a, string b) { LinearGradientBrush g = new LinearGradientBrush(Look.C(a), Look.C(b), 90); g.Freeze(); return g; }
    static readonly Brush Sun = G("#FFE49A", "#FFA84A"), Moon = G("#FFF6DC", "#D9CDA6"), White = G("#FFFFFF", "#C4D0E2"), Dark = G("#C3CCDA", "#808CA2"), Glow = new RadialGradientBrush(Look.C("#66FFC56A"), Look.C("#00FFC56A"));
    static Pen Line(string c, double w) { Pen p = new Pen(Look.B(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    static readonly Pen Ray = Line("#FFC868", 2.4), Wetty = Line("#7FC4FF", 2.6), Mist = Line("#D5DEEB", 2.8);
    static void Cloud(DrawingContext d, double x, double y, double k, Brush b) { GeometryGroup g = new GeometryGroup { FillRule = FillRule.Nonzero }; g.Children.Add(new EllipseGeometry(new Point(x + 10 * k, y + 15 * k), 8 * k, 8 * k)); g.Children.Add(new EllipseGeometry(new Point(x + 20 * k, y + 10 * k), 10 * k, 10 * k)); g.Children.Add(new EllipseGeometry(new Point(x + 31 * k, y + 15 * k), 8 * k, 8 * k)); g.Children.Add(new RectangleGeometry(new Rect(x + 10 * k, y + 13 * k, 21 * k, 10 * k))); d.DrawGeometry(b, null, g); }
    static void Orb(DrawingContext d, double x, double y, double r, bool night) {
      if (night) { Geometry m = new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(x, y), r, r), new EllipseGeometry(new Point(x + r * .5, y - r * .38), r * .88, r * .88)); d.DrawGeometry(Moon, null, m); return; }
      d.DrawEllipse(Glow, null, new Point(x, y), r * 2.1, r * 2.1); d.DrawEllipse(Sun, null, new Point(x, y), r, r); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4, c = Math.Cos(a), q = Math.Sin(a); d.DrawLine(Ray, new Point(x + c * (r + 4), y + q * (r + 4)), new Point(x + c * (r + 7), y + q * (r + 7))); }
    }
    protected override void OnRender(DrawingContext d) { Draw(d, s); }
    public static void Small(DrawingContext d, string s, double x, double y, double size) { d.PushTransform(new MatrixTransform(size / 50, 0, 0, size / 50, x, y)); Draw(d, s); d.Pop(); }
    static void Draw(DrawingContext d, string s) {
      bool night = s.EndsWith("night"), wet = Sky.Wet(s), storm = s.Contains("thunder"), snow = s.Contains("snow");
      if (s.StartsWith("clear")) { Orb(d, 25, 25, night ? 16 : 12, night); return; }
      if (s.StartsWith("fog")) { Cloud(d, 5, 5, 1, Dark); d.DrawLine(Mist, new Point(8, 35), new Point(42, 35)); d.DrawLine(Mist, new Point(14, 42), new Point(36, 42)); return; }
      if (s.StartsWith("fair")) { Orb(d, 22, 21, night ? 14 : 11, night); Cloud(d, 20, 24, .7, White); return; }
      if (s.StartsWith("partly") || s.Contains("showers")) Orb(d, 32, 15, night ? 11 : 9, night); double y = wet ? 7 : 15; if (s.StartsWith("cloudy")) Cloud(d, 14, 8, .8, Dark); Cloud(d, 2, y, 1.02, storm || s.StartsWith("heavy") ? Dark : White); if (!wet) return;
      for (int i = 0; i < 3; i++) { double x = 13 + i * 9.5; if (storm && i == 1) { StreamGeometry b = new StreamGeometry(); using (StreamGeometryContext c = b.Open()) { c.BeginFigure(new Point(24, 31), true, true); c.PolyLineTo(new[] { new Point(17, 41), new Point(22, 41), new Point(20, 49), new Point(28, 38), new Point(23, 38), new Point(27, 31) }, true, true); } d.DrawGeometry(Sun, null, b); } else if (snow) { d.DrawEllipse(Brushes.White, null, new Point(x, 38 + (i % 2) * 5), 2.2, 2.2); } else d.DrawLine(Wetty, new Point(x, 35 + (i % 2) * 2), new Point(x - 2.6, 42 + (i % 2) * 2)); }
    }
  }

  // 天氣卡的底色：跟著天氣和日夜走
  class SkyCard : FrameworkElement {
    public string Code = "cloudy"; public int Time;   // 0 白天、1 日出日落前後、2 夜裡
    protected override void OnRender(DrawingContext d) {
      double w = ActualWidth, h = ActualHeight; if (w < 1) return; bool wet = Sky.Wet(Code), storm = Code.Contains("thunder"), snow = Code.Contains("snow"), grey = wet || Code.StartsWith("fog") || Code.StartsWith("cloudy"); string a, b;
      if (Time == 2) { a = grey ? "#F0131A31" : "#F0101740"; b = grey ? "#E62B3753" : "#E63A3B7B"; } else if (grey) { a = storm ? "#F02B3650" : "#F037506B"; b = storm ? "#E64F5D7A" : "#E6607E9A"; } else if (Time == 1) { a = "#F0433F88"; b = "#E6C46F58"; } else { a = "#F01F68B4"; b = "#E6559DD3"; }
      LinearGradientBrush g = new LinearGradientBrush(Look.C(a), Look.C(b), 65); g.Freeze(); RectangleGeometry box = new RectangleGeometry(new Rect(0, 0, w, h), 15, 15); box.Freeze(); d.DrawGeometry(g, null, box); d.PushClip(box); Random r = new Random(5);
      if (Time == 2 && !grey) for (int i = 0; i < 46; i++) { double z = .5 + Math.Pow(r.NextDouble(), 3) * .9; d.DrawEllipse(Look.A(Colors.White, .2 + r.NextDouble() * .5), null, new Point(r.NextDouble() * w, r.NextDouble() * h * .6), z, z); }
      if (Time < 2 && !grey) { RadialGradientBrush q = new RadialGradientBrush(Look.C(Time == 1 ? "#80FFC27A" : "#73FFE9A8"), Look.C("#00FFE9A8")); q.Freeze(); d.DrawEllipse(q, null, new Point(33, 30), 120, 95); }
      if (wet) { Pen p = new Pen(Look.B("#2EFFFFFF"), 1); p.Freeze(); for (int i = 0; i < 44; i++) { double x = r.NextDouble() * (w + 16), y = r.NextDouble() * h; if (snow) d.DrawEllipse(Look.B("#66FFFFFF"), null, new Point(x, y), 1.2, 1.2); else d.DrawLine(p, new Point(x, y), new Point(x - 3, y + 10)); } }
      d.Pop(); LinearGradientBrush e = new LinearGradientBrush(Look.C("#66FFFFFF"), Look.C("#1AFFFFFF"), 90); e.Freeze(); d.DrawRoundedRectangle(null, new Pen(e, 1), new Rect(.5, .5, w - 1, h - 1), 14.5, 14.5);
    }
  }
  // 下半部：接下來 24 小時的溫度曲線，或之後七天
  class SkyChart : FrameworkElement {
    public List<HourWeather> Hours; public List<DayWeather> Days; public bool Week; public DateTime? On; public Action<DateTime> Pick; public double Rise = 6, Set = 18; int over = -1; public const double H = 78;
    static readonly Typeface Face = new Typeface(Look.Num, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), Bold = new Typeface(Look.Num, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    public SkyChart() { Height = H; MouseMove += delegate(object o, MouseEventArgs e) { int k = At(e.GetPosition(this)); if (k != over) { over = k; Cursor = k >= 0 ? Cursors.Hand : null; InvalidateVisual(); } }; MouseLeave += delegate { over = -1; InvalidateVisual(); }; MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { int k = At(e.GetPosition(this)); if (k >= 0 && Pick != null) { e.Handled = true; Pick(D(Days[k].d)); } }; }
    static DateTime D(string s) { DateTime d; DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d); return d; }
    int N { get { return Days == null ? 0 : Math.Min(7, Days.Count); } } int At(Point p) { if (!Week || N == 0 || p.X < 0 || p.X >= ActualWidth) return -1; return Math.Min(N - 1, (int)(p.X / (ActualWidth / N))); }
    static void Word(DrawingContext d, string s, double x, double y, double size, string color, bool bold) { FormattedText t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold ? Bold : Face, size, Look.B(color), 1.25); d.DrawText(t, new Point(x - t.Width / 2, y)); }
    protected override void OnRender(DrawingContext d) {
      double w = ActualWidth; if (w < 10) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, H)); if (Week) { Seven(d, w); return; } if (Hours == null || Hours.Count < 6) return;
      int n = Math.Min(25, Hours.Count); double lo = 99, hi = -99; for (int i = 0; i < n; i++) { lo = Math.Min(lo, Hours[i].c); hi = Math.Max(hi, Hours[i].c); } double span = Math.Max(4, hi - lo), x0 = 13, dx = (w - 26) / (n - 1); Point[] p = new Point[n]; for (int i = 0; i < n; i++) p[i] = new Point(x0 + i * dx, 52 - (Hours[i].c - lo) / span * 17);
      int from = -1; for (int i = 0; i <= n; i++) { bool dark = false; if (i < n) { DateTime t = D(Hours[i].t); double h = t.Hour + .5; dark = h < Rise || h > Set; } if (dark && from < 0) from = i; if (!dark && from >= 0) { double a = Math.Max(0, p[from].X - dx / 2), b = Math.Min(w, p[i - 1].X + dx / 2); d.DrawRoundedRectangle(Look.B("#29050A1E"), null, new Rect(a, 0, b - a, H), 9, 9); from = -1; } }   // 天黑的時段
      for (int i = 0; i < n; i++) if (Hours[i].mm > .04) { double h = Math.Min(15, 3 + Hours[i].mm * 4); d.DrawRoundedRectangle(Look.B("#D98FD0FF"), null, new Rect(p[i].X - 3.4, 61 - h, 6.8, h), 2, 2); }
      StreamGeometry line = new StreamGeometry(), fill = new StreamGeometry(); foreach (StreamGeometry g in new[] { line, fill }) using (StreamGeometryContext c = g.Open()) { bool f = g == fill; c.BeginFigure(f ? new Point(p[0].X, 61) : p[0], f, f); if (f) c.LineTo(p[0], false, false); for (int i = 0; i + 1 < n; i++) { Point a = p[Math.Max(0, i - 1)], b = p[i], e = p[i + 1], z = p[Math.Min(n - 1, i + 2)]; c.BezierTo(new Point(b.X + (e.X - a.X) / 6, b.Y + (e.Y - a.Y) / 6), new Point(e.X - (z.X - b.X) / 6, e.Y - (z.Y - b.Y) / 6), e, true, true); } if (f) c.LineTo(new Point(p[n - 1].X, 61), false, false); }
      line.Freeze(); fill.Freeze(); LinearGradientBrush wash = new LinearGradientBrush(Look.C("#47FFFFFF"), Look.C("#05FFFFFF"), 90); wash.Freeze(); d.DrawGeometry(wash, null, fill); Pen pen = new Pen(Look.B("#FFFFFFFF"), 1.9) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; pen.Freeze(); d.DrawGeometry(null, pen, line);
      for (int i = 0; i < n; i += 3) { if (i > n - 2 && n < 25) break; DateTime t = D(Hours[i].t); SkyIcon.Small(d, Hours[i].sky, p[i].X - 9.5, 0, 19); Word(d, Math.Round(Hours[i].c) + "°", p[i].X + 1.5, p[i].Y - 16.5, 11.5, "#FFFFFF", true); Word(d, i == 0 ? Lang.T("現在", "Now") : t.Hour + Lang.T("時", "h"), p[i].X, 63, 10.5, i == 0 ? "#FFE3B0" : "#CCFFFFFF", false); }
      d.DrawEllipse(Look.B("#59FFD08A"), null, p[0], 6.5, 6.5); d.DrawEllipse(Look.B("#FFD08A"), null, p[0], 3.3, 3.3);
    }
    void Seven(DrawingContext d, double w) {
      int n = N; if (n == 0) return; double cw = w / n, lo = Days.Take(n).Min(delegate(DayWeather x) { return x.low; }), hi = Days.Take(n).Max(delegate(DayWeather x) { return x.high; }), span = Math.Max(4, hi - lo); string[] wk = Lang.Zh ? new[] { "日", "一", "二", "三", "四", "五", "六" } : new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
      for (int i = 0; i < n; i++) {
        DateTime t = D(Days[i].d); double x = cw * (i + .5); bool on = On != null && On.Value.Date == t.Date, off = t.DayOfWeek == DayOfWeek.Saturday || t.DayOfWeek == DayOfWeek.Sunday; if (on || over == i) d.DrawRoundedRectangle(Look.B(on ? "#40FFFFFF" : "#1FFFFFFF"), null, new Rect(cw * i + 1.5, -1, cw - 3, H + 1), 10, 10);
        Word(d, wk[(int)t.DayOfWeek] + (cw > 38 && Lang.Zh ? " " + t.Day : ""), x, 2, 11, off ? "#FFE0B8" : "#E6FFFFFF", on); SkyIcon.Small(d, Days[i].sky, x - 11.5, 17, 23); Word(d, Math.Round(Days[i].high) + "°", x + 1.5, 42, 12, "#FFFFFF", true); Word(d, Math.Round(Days[i].low) + "°", x + 1.5, 61.5, 11, "#CCFFFFFF", false);
        double a = x - 11 + (Days[i].low - lo) / span * 22, b = x - 11 + (Days[i].high - lo) / span * 22; d.DrawRoundedRectangle(Look.B("#33FFFFFF"), null, new Rect(x - 11, 58, 22, 3), 1.5, 1.5); LinearGradientBrush g = new LinearGradientBrush(Look.C("#9AD8FF"), Look.C("#FFC06A"), 0); g.Freeze(); d.DrawRoundedRectangle(g, null, new Rect(a, 58, Math.Max(4, b - a), 3), 1.5, 1.5);
      }
    }
  }

  // 天氣卡：上面是現在，下面是 24 小時或七天；按地名換地區，按某一天就跳到那天
  class WeatherView : Grid {
    WeatherData data; readonly bool live; readonly SkyIcon icon = new SkyIcon { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 9, 0, 0) }; readonly TextBlock big, line, small, name, flip; readonly SkyCard card = new SkyCard(); readonly SkyChart chart = new SkyChart { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 10, 7) };
    public readonly Border Picker = new Border { Visibility = Visibility.Collapsed, Margin = new Thickness(18, 4, 8, 6) }, Town, Flip; readonly DispatcherTimer t = new DispatcherTimer(); bool busy, week; Place want; DateTime? other; public Action Got; public Action<DateTime> DayPicked; public Place Here { get { return want; } } public bool Week { get { return chart.Week; } }
    public WeatherView(bool on) {
      live = on; Height = 150; Margin = new Thickness(14, 5, 14, 4);
      data = Store.LoadWeather() ?? new WeatherData(); want = data.place ?? Sky.Known()[0]; big = Look.Text("", 37, "#FFFFFF", FontWeights.Light); big.FontFamily = Look.Num; big.LineHeight = 42; big.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; line = Look.Text("", 14.5, "#FFFFFF", FontWeights.Medium); small = Look.Text("", 12.5, "#D9FFFFFF", FontWeights.Normal); small.Margin = new Thickness(0, 2, 0, 0); line.TextTrimming = small.TextTrimming = TextTrimming.CharacterEllipsis;
      Children.Add(card); Children.Add(icon); StackPanel say = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0) }; say.Children.Add(line); say.Children.Add(small); StackPanel a = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Height = 50, Margin = new Thickness(66, 9, 74, 0), IsHitTestVisible = false }; a.Children.Add(big); a.Children.Add(say); Children.Add(a); Children.Add(chart);
      name = Look.Text("", 13, "#FFFFFF", FontWeights.Medium); name.MaxWidth = 74; name.TextTrimming = TextTrimming.CharacterEllipsis; StackPanel np = new StackPanel { Orientation = Orientation.Horizontal }; np.Children.Add(name); System.Windows.Shapes.Path dn = Look.Glyph("M6,9 L12,15 L18,9", 8, "#CCFFFFFF", 1.8); dn.Margin = new Thickness(5, 1, 0, 0); np.Children.Add(dn); Town = Small(np, Lang.T("按一下換地區（天氣資料：MET Norway）", "Click to change the place (weather data: MET Norway)"), 9, delegate { Pick(Picker.Visibility != Visibility.Visible); });
      flip = Look.Text("", 12.5, "#F2FFFFFF", FontWeights.Medium); Flip = Small(flip, null, 36, delegate { if (other != null && DayPicked != null) { week = false; DayPicked(DateTime.Now.Date); } else { week = !week; Show(false); } }); Children.Add(Town); Children.Add(Flip);
      chart.Pick = delegate(DateTime d) { week = true; if (DayPicked != null) DayPicked(d); }; Show(false); t.Tick += delegate { Go(); }; if (live) { t.Interval = TimeSpan.FromSeconds(2); t.Start(); }
    }
    public void Seven() { week = true; Show(false); }
    static Border Small(UIElement c, string tip, double top, Action a) { Border b = new Border { Child = c, Height = 23, CornerRadius = new CornerRadius(11.5), Padding = new Thickness(10, 0, 10, 1), Margin = new Thickness(0, top, 10, 0), Background = Look.B("#2E000000"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Cursor = Cursors.Hand, ToolTip = tip }; b.MouseEnter += delegate { b.Background = Look.B("#40FFFFFF"); }; b.MouseLeave += delegate { b.Background = Look.B("#2E000000"); }; b.MouseLeftButtonUp += delegate { a(); }; return b; }
    public static string Rain(WeatherData w, DateTime now) { DateTime r; if (w.rain == null || !DateTime.TryParse(w.rain, out r) || r <= now) return null; return Lang.T((r.Date > now.Date && r.Hour > 5 ? "明早 " : "") + r.Hour + " 點有雨", "rain at " + r.Hour + ":00"); }
    // 某一天的預報；太遠或還沒抓到就沒有
    DayWeather Of(DateTime d) { string k = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); return data.days == null || data.place == null || data.place.name != want.name ? null : data.days.FirstOrDefault(delegate(DayWeather x) { return x.d == k; }); }
    public string Code(DateTime d, DateTime today) { if (d != today) { DayWeather w = Of(d); return w == null ? null : w.sky; } DateTime at; return data.sky != null && data.place != null && data.place.name == want.name && DateTime.TryParse(data.at, out at) && (DateTime.Now - at).TotalHours < 6 ? data.sky : null; }
    public string Line(DateTime d, DateTime today) { DayWeather w = d == today ? null : Of(d); return w == null ? null : Sky.Name(w.sky) + "　" + Math.Round(w.low) + "–" + Math.Round(w.high) + "°"; }
    public void Day(DateTime? d) { other = d; Show(false); }
    void Show(bool fail) {
      DateTime now = DateTime.Now, at; double rise, set, h = now.Hour + now.Minute / 60.0; Almanac.Sun(now, want.lat, want.lon, out rise, out set); bool same = data.place != null && data.place.name == want.name, old = data.at == null || !DateTime.TryParse(data.at, out at) || (now - at).TotalHours > 6; name.Text = want.name; string code; small.Visibility = Visibility.Visible;
      chart.Rise = rise; chart.Set = set; chart.On = other; chart.Week = week || other != null; chart.Days = same ? data.days : null; chart.Hours = old || !same || data.hours == null ? null : data.hours.Where(delegate(HourWeather x) { DateTime q; return DateTime.TryParse(x.t, out q) && q.AddHours(1) > now; }).ToList(); flip.Text = other != null ? Lang.T("回今天", "Today") : week ? Lang.T("24 小時", "24 h") : Lang.T("七天", "7 days");
      if (other != null) { DayWeather f = Of(other.Value); code = f == null ? "cloudy" : f.sky; card.Time = 0; icon.Visibility = f == null ? Visibility.Hidden : Visibility.Visible; icon.Code = code; big.Text = f == null ? "" : Math.Round(f.high) + "°"; line.Text = f == null ? (other.Value < now.Date ? Lang.T("過去的日子", "In the past") : Lang.T("還沒有預報", "No forecast yet")) : Sky.Name(f.sky); small.Text = f == null ? Lang.T("預報只到九天後", "Up to nine days ahead") : Lang.T("最低 ", "Low ") + Math.Round(f.low) + "°"; if (f == null && other.Value < now.Date) small.Visibility = Visibility.Collapsed; }
      else if (old || !same) { code = "cloudy"; card.Time = h < rise || h > set ? 2 : 0; icon.Visibility = Visibility.Hidden; big.Text = ""; line.Text = fail ? Lang.T("連不上天氣", "Weather is offline") : Lang.T("讀取中", "Loading"); small.Visibility = Visibility.Collapsed; }
      else { code = data.sky; card.Time = Math.Abs(h - rise) < .7 || Math.Abs(h - set) < .7 ? 1 : h < rise || h > set ? 2 : 0; icon.Visibility = Visibility.Visible; icon.Code = code; big.Text = Math.Round(data.now) + "°"; line.Text = Sky.Name(code); small.Text = Rain(data, now) ?? Math.Round(data.low) + "° – " + Math.Round(data.high) + "°"; }
      card.Code = code; card.InvalidateVisual(); chart.InvalidateVisual(); card.ToolTip = Lang.T("日出 ", "Sunrise ") + Hm(rise) + Lang.T("　日落 ", "   Sunset ") + Hm(set) + Lang.T("\n天氣資料：MET Norway", "\nWeather data: MET Norway"); if (Got != null) Got();
    }
    static string Hm(double h) { int m = (int)Math.Round(h * 60); return (m / 60).ToString("00") + ":" + (m % 60).ToString("00"); }
    // 早安播報用的一句話；資料太舊就不說
    public string Speak(DateTime now) {
      DateTime at; if (data.at == null || data.sky == null || !DateTime.TryParse(data.at, out at) || (now - at).TotalHours > 3) return ""; DateTime r; bool rain = data.rain != null && DateTime.TryParse(data.rain, out r) && r > now; DateTime.TryParse(data.rain, out r);
      if (!Lang.Zh) return want.name + " is " + Math.Round(data.now) + " degrees, " + Sky.Name(data.sky).ToLowerInvariant() + ". The next 24 hours: " + Math.Round(data.low) + " to " + Math.Round(data.high) + (rain ? ", with rain around " + r.ToString("h tt", CultureInfo.InvariantCulture) : "") + ".";
      return want.name + "現在" + Math.Round(data.now) + "度，天氣" + Sky.Name(data.sky) + "，接下來最低" + Math.Round(data.low) + "度，最高" + Math.Round(data.high) + "度" + (Sky.Wet(data.sky) ? "，出門記得帶傘" : rain ? "，" + Clock.Speak(r, now).Replace("今天", "") + "左右會下雨，記得帶傘" : "") + "。";
    }
    public void Go() {
      if (busy) return; busy = true; t.Stop(); Place p = want; System.Threading.ThreadPool.QueueUserWorkItem(delegate { WeatherData w = null; try { w = Sky.Fetch(p); } catch { } Dispatcher.BeginInvoke(new Action(delegate { busy = false; if (p != want) { Go(); return; } if (w != null) { data = w; Store.Save(w); } Show(w == null); t.Interval = TimeSpan.FromMinutes(w == null ? 3 : 30); if (live) t.Start(); })); });
    }
    public void Now() { try { data = Sky.Fetch(want); Store.Save(data); } catch { } Show(true); }   // 離屏檢查圖用
    public void Choose(Place p) { want = p; data = new WeatherData { place = p }; if (live) Store.Save(data); Show(false); Pick(false); if (live) Go(); }
    static Border Chip(string s, bool on, Action a) { TextBlock x = Look.Text(s, 13.5, on ? "#12202A" : "#E6FFFFFF", FontWeights.Medium); x.HorizontalAlignment = HorizontalAlignment.Center; Border b = new Border { Child = x, MinWidth = 54, Height = 28, CornerRadius = new CornerRadius(14), Padding = new Thickness(8, 0, 8, 1), Margin = new Thickness(0, 0, 6, 6), Background = Look.B(on ? "#9CCBFF" : "#1FFFFFFF"), Cursor = Cursors.Hand }; b.MouseLeftButtonUp += delegate { a(); }; return b; }
    public void Pick(bool open) {
      Picker.Visibility = open ? Visibility.Visible : Visibility.Collapsed; if (!open) { Picker.Child = null; return; }
      StackPanel s = new StackPanel(); WrapPanel w = new WrapPanel(); foreach (Place p0 in Sky.Known()) { Place p = p0; w.Children.Add(Chip(p.name, p.name == want.name, delegate { Choose(p); })); } s.Children.Add(w); WrapPanel found = new WrapPanel();
      TextBox box = new TextBox { ToolTip = Lang.T("地名資料：OpenStreetMap", "Places: © OpenStreetMap contributors"), FontSize = 14, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center }; TextBlock hint = Look.Text(Lang.T("其他地方，打地名按 Enter", "Another place, press Enter"), 14, "#80FFFFFF", FontWeights.Normal); hint.IsHitTestVisible = false; box.TextChanged += delegate { hint.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; };
      box.KeyDown += delegate(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { Pick(false); return; } string q = box.Text.Trim(); if (e.Key != Key.Enter || q == "") return; found.Children.Clear(); found.Children.Add(Look.Text(Lang.T("找一下", "Searching"), 13, "#B3FFFFFF", FontWeights.Normal));
        System.Threading.ThreadPool.QueueUserWorkItem(delegate { List<Place> r = null; try { r = Sky.Find(q); } catch { } Dispatcher.BeginInvoke(new Action(delegate { found.Children.Clear(); if (r == null || r.Count == 0) found.Children.Add(Look.Text(r == null ? Lang.T("連不上，等一下再試", "Offline, try later") : Lang.T("找不到這個地方", "Nothing found"), 13, "#B3FFFFFF", FontWeights.Normal)); else if (r.Count == 1) Choose(r[0]); else foreach (Place p0 in r) { Place p = p0; Border c = Chip(p.name, false, delegate { Choose(p); }); c.ToolTip = N1(p); found.Children.Add(c); } })); });
      };
      Grid g = new Grid(); g.Children.Add(hint); g.Children.Add(box); s.Children.Add(new Border { Height = 32, CornerRadius = new CornerRadius(16), Background = Look.B("#1FFFFFFF"), Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 2, 6, 6), Child = g }); s.Children.Add(found); Picker.Child = s;
    }
    static string N1(Place p) { return p.lat.ToString("0.0") + ", " + p.lon.ToString("0.0"); }
    public void Bye() { t.Stop(); }
  }
}
