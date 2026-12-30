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
  public class WeatherData { public Place place { get; set; } public string at { get; set; } public double now { get; set; } public double low { get; set; } public double high { get; set; } public string sky { get; set; } public string rain { get; set; } }

  static class Sky {
    const string Ua = "OhmDeskside/1.3 (https://github.com/junglin830/ohm-deskside)";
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
      WeatherData w = new WeatherData { place = p, at = now.ToString("yyyy-MM-dd HH:mm"), low = 99, high = -99 }; bool first = true, wet = false;
      foreach (object o in list) {
        Dictionary<string, object> d = (Dictionary<string, object>)o, data = D(d, "data"), hour = D(data, "next_1_hours"); DateTime t = DateTime.Parse((string)d["time"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal).ToLocalTime(); if (t.AddHours(1) <= now) continue; if (t > now.AddHours(24)) break;
        double c = Convert.ToDouble(D(D(data, "instant"), "details")["air_temperature"], CultureInfo.InvariantCulture); w.low = Math.Min(w.low, c); w.high = Math.Max(w.high, c); string s = hour == null ? null : (string)D(hour, "summary")["symbol_code"];
        if (first) { first = false; w.now = c; w.sky = s ?? "cloudy"; wet = Wet(w.sky); } else if (!wet && w.rain == null && s != null && Wet(s) && t < now.AddHours(12)) w.rain = t.ToString("yyyy-MM-dd HH:mm");
      }
      if (first) throw new Exception("no data"); return w;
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
    void Orb(DrawingContext d, double x, double y, double r, bool night) {
      if (night) { Geometry m = new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(x, y), r, r), new EllipseGeometry(new Point(x + r * .5, y - r * .38), r * .88, r * .88)); d.DrawGeometry(Moon, null, m); return; }
      d.DrawEllipse(Glow, null, new Point(x, y), r * 2.1, r * 2.1); d.DrawEllipse(Sun, null, new Point(x, y), r, r); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4, c = Math.Cos(a), q = Math.Sin(a); d.DrawLine(Ray, new Point(x + c * (r + 4), y + q * (r + 4)), new Point(x + c * (r + 7), y + q * (r + 7))); }
    }
    protected override void OnRender(DrawingContext d) {
      bool night = s.EndsWith("night"), wet = Sky.Wet(s), storm = s.Contains("thunder"), snow = s.Contains("snow");
      if (s.StartsWith("clear")) { Orb(d, 25, 25, night ? 16 : 12, night); return; }
      if (s.StartsWith("fog")) { Cloud(d, 5, 5, 1, Dark); d.DrawLine(Mist, new Point(8, 35), new Point(42, 35)); d.DrawLine(Mist, new Point(14, 42), new Point(36, 42)); return; }
      if (s.StartsWith("fair")) { Orb(d, 22, 21, night ? 14 : 11, night); Cloud(d, 20, 24, .7, White); return; }
      if (s.StartsWith("partly") || s.Contains("showers")) Orb(d, 32, 15, night ? 11 : 9, night); double y = wet ? 7 : 15; if (s.StartsWith("cloudy")) Cloud(d, 14, 8, .8, Dark); Cloud(d, 2, y, 1.02, storm || s.StartsWith("heavy") ? Dark : White); if (!wet) return;
      for (int i = 0; i < 3; i++) { double x = 13 + i * 9.5; if (storm && i == 1) { StreamGeometry b = new StreamGeometry(); using (StreamGeometryContext c = b.Open()) { c.BeginFigure(new Point(24, 31), true, true); c.PolyLineTo(new[] { new Point(17, 41), new Point(22, 41), new Point(20, 49), new Point(28, 38), new Point(23, 38), new Point(27, 31) }, true, true); } d.DrawGeometry(Sun, null, b); } else if (snow) { d.DrawEllipse(Brushes.White, null, new Point(x, 38 + (i % 2) * 5), 2.2, 2.2); } else d.DrawLine(Wetty, new Point(x, 35 + (i % 2) * 2), new Point(x - 2.6, 42 + (i % 2) * 2)); }
    }
  }

  // 日期右邊那一塊，按一下換地區
  class WeatherView : StackPanel {
    WeatherData data; readonly bool live; readonly SkyIcon icon = new SkyIcon { Margin = new Thickness(0, 0, 8, 0) }; readonly TextBlock big, range, line; public readonly Border Picker = new Border { Visibility = Visibility.Collapsed, Margin = new Thickness(14, 2, 8, 8) }; readonly DispatcherTimer t = new DispatcherTimer(); bool busy; Place want;
    public WeatherView(bool on) {
      live = on; Orientation = Orientation.Horizontal; HorizontalAlignment = HorizontalAlignment.Right; Background = Brushes.Transparent; Cursor = Cursors.Hand; ToolTip = Lang.T("按一下換地區（天氣資料：MET Norway）", "Click to change the place (weather data: MET Norway)");
      data = Store.LoadWeather() ?? new WeatherData(); want = data.place ?? Sky.Known()[0]; big = Look.Text("", 31, "#FFFFFF", FontWeights.Light); big.FontFamily = Look.Num; big.LineHeight = 34; big.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; range = Look.Text("", 13, "#BFFFFFFF", FontWeights.Normal); range.FontFamily = Look.Num; range.VerticalAlignment = VerticalAlignment.Bottom; range.Margin = new Thickness(7, 0, 0, 4); line = Look.Text("", 13.5, "#D9FFFFFF", FontWeights.Medium); line.MaxWidth = 128; line.TextTrimming = TextTrimming.CharacterEllipsis;
      StackPanel a = new StackPanel { Orientation = Orientation.Horizontal }; a.Children.Add(big); a.Children.Add(range); StackPanel b = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; b.Children.Add(a); b.Children.Add(line); Children.Add(icon); Children.Add(b); Show(false);
      MouseLeftButtonUp += delegate { Pick(Picker.Visibility != Visibility.Visible); }; t.Tick += delegate { Go(); }; if (live) { t.Interval = TimeSpan.FromSeconds(2); t.Start(); }
    }
    public static string Rain(WeatherData w, DateTime now) { DateTime r; if (w.rain == null || !DateTime.TryParse(w.rain, out r) || r <= now) return null; return Lang.T((r.Date > now.Date && r.Hour > 5 ? "明早 " : "") + r.Hour + " 點有雨", "rain at " + r.Hour + ":00"); }
    void Show(bool fail) {
      DateTime at; bool old = data.at == null || !DateTime.TryParse(data.at, out at) || (DateTime.Now - at).TotalHours > 6; bool same = data.place != null && data.place.name == want.name; if (old || !same) { icon.Visibility = Visibility.Collapsed; big.Text = ""; range.Text = ""; line.Text = want.name + "　" + (fail ? Lang.T("連不上天氣", "offline") : Lang.T("讀取中", "loading")); return; }
      icon.Visibility = Visibility.Visible; icon.Code = data.sky; big.Text = Math.Round(data.now) + "°"; range.Text = Math.Round(data.low) + "–" + Math.Round(data.high); range.ToolTip = Lang.T("未來 24 小時的最低和最高", "Low and high, next 24 hours"); line.Text = want.name + "　" + (Rain(data, DateTime.Now) ?? Sky.Name(data.sky));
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
