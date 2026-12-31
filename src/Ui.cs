// OhmDeskside - 外觀：玻璃、字體、小圖示、共用零件
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OhmDeskside {
  static class Look {
    public static readonly FontFamily Sans = new FontFamily("Noto Sans TC, Microsoft JhengHei UI, Segoe UI");
    public static readonly FontFamily Num = new FontFamily("Segoe UI Variable Display, Segoe UI, Noto Sans TC");
    public static Color C(string h) { return (Color)ColorConverter.ConvertFromString(h); }
    public static SolidColorBrush B(string h) { SolidColorBrush b = new SolidColorBrush(C(h)); b.Freeze(); return b; }
    public static SolidColorBrush A(Color c, double a) { SolidColorBrush b = new SolidColorBrush(Color.FromArgb((byte)(a * 255), c.R, c.G, c.B)); b.Freeze(); return b; }
    public static bool Motion { get { return SystemParameters.ClientAreaAnimation; } }
    public static TextBlock Text(string s, double size, string color, FontWeight w) {
      return new TextBlock { Text = s, FontSize = size, FontFamily = Sans, FontWeight = w, Foreground = B(color), VerticalAlignment = VerticalAlignment.Center };
    }
    public static double Slow = 1;   // 拍影片時放慢，平常是 1
    public static DoubleAnimation To(double v, int ms) {
      DoubleAnimation a = new DoubleAnimation(v, TimeSpan.FromMilliseconds(Motion ? ms * Slow : 0)); a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }; return a;
    }

    // 線條小圖示（24 格）
    public static Path Glyph(string data, double size, string color, double w) {
      return new Path { Data = Geometry.Parse(data), Stroke = B(color), StrokeThickness = w, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = size, Height = size, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }
    public const string GScreen = "M3,5 H21 V16 H3 Z M9,20 H15 M12,16 V20";
    public const string GPicture = "M3,5 H21 V19 H3 Z M3,16 L9,11 L13,14.5 L16,12 L21,16 M15.5,8.6 H15.6";
    public const string GHide = "M5,12 H19";
    public const string GPlus = "M12,5 V19 M5,12 H19";
    public const string GX = "M6,6 L18,18 M18,6 L6,18";
    public const string GTick = "M5,12.5 L10,17.5 L19,7";

    public static Border Tool(string glyph, double size, string tip, Action click) {
      Path p = Glyph(glyph, size, "#D9FFFFFF", 1.6);
      Border b = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Child = p, Cursor = Cursors.Hand, ToolTip = tip, VerticalAlignment = VerticalAlignment.Center };
      b.MouseEnter += delegate { b.Background = B("#26FFFFFF"); };
      b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
      b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; click(); };
      return b;
    }

    // 抓著搬：移動超過 6 點才算搬，沒動就當作點一下；連按兩下回原位
    public static void Grip(FrameworkElement a, Func<MouseButtonEventArgs, bool> ok, Action<string> drag, Action click) {
      bool hold = false, moved = false; System.Drawing.Point from = new System.Drawing.Point();
      a.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (e.Handled || ok != null && !ok(e)) return; e.Handled = true; if (e.ClickCount == 2) { drag("home"); return; } hold = true; moved = false; from = System.Windows.Forms.Cursor.Position; drag("start"); a.CaptureMouse(); };
      a.MouseMove += delegate { if (!hold) return; System.Drawing.Point p = System.Windows.Forms.Cursor.Position; if (!moved && Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 6) return; moved = true; drag("move"); };
      a.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { bool was = hold; if (!hold) return; a.ReleaseMouseCapture(); if (was && !moved && click != null) click(); }; a.LostMouseCapture += delegate { if (hold) { hold = false; drag("end"); } };
    }
    static ResourceDictionary res;
    public static ResourceDictionary Res() {
      if (res != null) return res;
      res = (ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style TargetType='ToolTip'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='#F2181C28' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='8' Padding='10,6'><ContentPresenter TextElement.Foreground='#F2F5FA' TextElement.FontSize='13' TextElement.FontFamily='Noto Sans TC, Microsoft JhengHei UI'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ContextMenu'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'><Border Background='#F7191D2A' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='12' Padding='6'><StackPanel IsItemsHost='True'/></Border></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Separator' x:Key='{x:Static MenuItem.SeparatorStyleKey}'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Border Height='1' Background='#26FFFFFF' Margin='8,5'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='MenuItem'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border x:Name='b' CornerRadius='8' Padding='12,7,18,7' Background='Transparent' MinWidth='150'><ContentPresenter ContentSource='Header' TextElement.Foreground='#F2F5FA' TextElement.FontSize='14' TextElement.FontFamily='Noto Sans TC, Microsoft JhengHei UI'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#2EFFFFFF'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollViewer'><Setter Property='VerticalScrollBarVisibility' Value='Hidden'/><Setter Property='HorizontalScrollBarVisibility' Value='Disabled'/><Setter Property='Focusable' Value='False'/></Style>
<Style TargetType='TextBox'><Setter Property='OverridesDefaultStyle' Value='True'/><Setter Property='BorderThickness' Value='0'/><Setter Property='Background' Value='Transparent'/><Setter Property='FontFamily' Value='Noto Sans TC, Microsoft JhengHei UI'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><ScrollViewer x:Name='PART_ContentHost' Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>");
      return res;
    }
  }

  // 一個螢幕的模糊桌布：每塊玻璃從這裡取自己那一塊
  class Backdrop {
    public ImageSource Image; public Color Tint = Look.C("#10141F"); public string Source;
    public static Backdrop For(System.Drawing.Rectangle mon) {
      Backdrop b = new Backdrop(); b.Source = Native.WallpaperFor(mon);
      int w = 480, h = Math.Max(1, (int)Math.Round(480.0 * mon.Height / mon.Width));
      BitmapSource src = null;
      if (b.Source != null) try {
        BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreImageCache | BitmapCreateOptions.IgnoreColorProfile; i.DecodePixelWidth = 640; i.UriSource = new Uri(b.Source); i.EndInit(); src = i;
      } catch { }
      DrawingVisual v = new DrawingVisual();
      using (DrawingContext d = v.RenderOpen()) {
        if (src == null) d.DrawRectangle(new LinearGradientBrush(Look.C("#23345E"), Look.C("#5B3D63"), 60), null, new Rect(0, 0, w, h));
        else {
          double k = Math.Max((double)w / src.PixelWidth, (double)h / src.PixelHeight), iw = src.PixelWidth * k, ih = src.PixelHeight * k;
          d.DrawImage(src, new Rect((w - iw) / 2, (h - ih) / 2, iw, ih));
        }
      }
      RenderTargetBitmap rt = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); rt.Render(v);
      byte[] p = new byte[w * h * 4]; rt.CopyPixels(p, w * 4, 0);
      for (int n = 0; n < 3; n++) { Blur(p, w, h, 9, true); Blur(p, w, h, 9, false); }
      double r = 0, g = 0, bl = 0; int c = w * h;
      for (int i = 0; i < p.Length; i += 4) {
        double y = p[i] * .11 + p[i + 1] * .59 + p[i + 2] * .3;
        for (int k = 0; k < 3; k++) p[i + k] = (byte)Math.Max(0, Math.Min(255, y + (p[i + k] - y) * 1.3));
        bl += p[i]; g += p[i + 1]; r += p[i + 2];
      }
      b.Tint = Color.FromRgb((byte)(14 + r / c * .13), (byte)(17 + g / c * .13), (byte)(27 + bl / c * .15));
      BitmapSource o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, p, w * 4); o.Freeze(); b.Image = o;
      return b;
    }
    static void Blur(byte[] p, int w, int h, int r, bool hz) {
      int len = hz ? w : h, lines = hz ? h : w, step = hz ? 4 : w * 4; byte[] line = new byte[len];
      for (int l = 0; l < lines; l++) for (int c = 0; c < 3; c++) {
        int o = (hz ? l * w * 4 : l * 4) + c, sum = 0;
        for (int i = 0; i < len; i++) line[i] = p[o + i * step];
        for (int i = -r; i <= r; i++) sum += line[Math.Max(0, Math.Min(len - 1, i))];
        for (int i = 0; i < len; i++) { p[o + i * step] = (byte)(sum / (2 * r + 1)); sum += line[Math.Min(len - 1, i + r + 1)] - line[Math.Max(0, i - r)]; }
      }
    }
  }

  // 影子：先算好一張小圖，再切九宮格拉開。即時模糊在 4K 螢幕上重畫一次要一秒多，這樣幾乎不用時間
  class Shade : FrameworkElement {
    static readonly Dictionary<string, ImageSource[]> made = new Dictionary<string, ImageSource[]>();
    readonly int pad, cut; readonly double drop; readonly ImageSource[] nine;
    public Shade(int radius, int blur, double down, double dark) {
      pad = blur * 2; cut = pad + radius + blur; drop = down; IsHitTestVisible = false; RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
      string k = radius + "," + blur + "," + dark; if (made.TryGetValue(k, out nine)) return;
      int n = cut * 2 + 1; double[] a = new double[n * n];
      for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
        double dx = Math.Max(0, Math.Max(pad + radius - x, x - (n - 1 - pad - radius))), dy = Math.Max(0, Math.Max(pad + radius - y, y - (n - 1 - pad - radius)));
        a[y * n + x] = Math.Max(0, Math.Min(1, radius - Math.Sqrt(dx * dx + dy * dy) + .5));
      }
      int h = Math.Max(1, blur / 2); double[] b = new double[n];
      for (int pass = 0; pass < 3; pass++) for (int dir = 0; dir < 2; dir++) for (int l = 0; l < n; l++) {
        for (int i = 0; i < n; i++) { double s = 0; for (int j = -h; j <= h; j++) { int q = Math.Max(0, Math.Min(n - 1, i + j)); s += dir == 0 ? a[l * n + q] : a[q * n + l]; } b[i] = s / (2 * h + 1); }
        for (int i = 0; i < n; i++) if (dir == 0) a[l * n + i] = b[i]; else a[i * n + l] = b[i];
      }
      byte[] p = new byte[n * n * 4]; for (int i = 0; i < n * n; i++) p[i * 4 + 3] = (byte)Math.Round(a[i] * dark * 255);
      BitmapSource all = BitmapSource.Create(n, n, 96, 96, PixelFormats.Pbgra32, null, p, n * 4); all.Freeze(); nine = new ImageSource[9]; int[] at = { 0, cut, cut + 1 }, sz = { cut, 1, cut };
      for (int i = 0; i < 9; i++) { CroppedBitmap c = new CroppedBitmap(all, new Int32Rect(at[i % 3], at[i / 3], sz[i % 3], sz[i / 3])); c.Freeze(); nine[i] = c; }
      made[k] = nine;
    }
    protected override void OnRender(DrawingContext d) {
      double w = ActualWidth + pad * 2, h = ActualHeight + pad * 2, cx = Math.Min(cut, w / 2), cy = Math.Min(cut, h / 2);
      double[] x = { -pad, cx - pad, w - cx - pad, w - pad }, y = { -pad + drop, cy - pad + drop, h - cy - pad + drop, h - pad + drop };
      for (int i = 0; i < 9; i++) { int a = i % 3, b = i / 3; if (i != 4 && x[a + 1] > x[a] && y[b + 1] > y[b]) d.DrawImage(nine[i], new Rect(x[a], y[b], x[a + 1] - x[a], y[b + 1] - y[b])); }
    }
  }

  // 玻璃板：模糊桌布 + 深色 + 上緣高光 + 影子
  class Glass : Grid {
    readonly Border back = new Border(), tint = new Border(), edge = new Border();
    public readonly Border Body = new Border();
    public Glass() {
      CornerRadius r = new CornerRadius(18);
      Shade shade = new Shade(18, 11, 5, .55);
      back.CornerRadius = r; tint.CornerRadius = r; edge.CornerRadius = r; edge.BorderThickness = new Thickness(1);
      LinearGradientBrush e = new LinearGradientBrush(Look.C("#6BFFFFFF"), Look.C("#1FFFFFFF"), 90); e.Freeze(); edge.BorderBrush = e; edge.IsHitTestVisible = false;
      Children.Add(shade); Children.Add(back); Children.Add(tint); Children.Add(Body); Children.Add(edge);
    }
    public void Paint(Backdrop b, Rect mine, Size mon) {
      ImageBrush i = new ImageBrush(b.Image); i.Stretch = Stretch.Fill;
      i.Viewbox = new Rect(Math.Max(0, mine.X / mon.Width), Math.Max(0, mine.Y / mon.Height), Math.Min(1, mine.Width / mon.Width), Math.Min(1, mine.Height / mon.Height));
      i.Freeze(); back.Background = i;
      LinearGradientBrush g = new LinearGradientBrush(); g.StartPoint = new Point(0, 0); g.EndPoint = new Point(.25, 1);
      Color t = b.Tint; g.GradientStops.Add(new GradientStop(Color.FromArgb(138, t.R, t.G, t.B), 0)); g.GradientStops.Add(new GradientStop(Color.FromArgb(188, t.R, t.G, t.B), 1)); g.Freeze(); tint.Background = g;
    }
  }
}
