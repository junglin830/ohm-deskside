// OhmDeskside - 喇叭上的實體按鍵：凹槽、金屬鍵帽、背光圖示，按下去會沉
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace OhmDeskside {
  class MetalKey : Grid {
    static Brush G(params object[] s) { LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; for (int i = 0; i < s.Length; i += 2) g.GradientStops.Add(new GradientStop(Look.C((string)s[i]), Convert.ToDouble(s[i + 1]))); g.Freeze(); return g; }
    static readonly Brush Steel = G("#77797E", 0, "#54565B", .1, "#3C3E42", .55, "#2B2C30", 1), SteelDown = G("#1F2023", 0, "#2C2D31", .35, "#36383C", 1), SteelEdge = G("#A6FFFFFF", 0, "#24FFFFFF", .3, "#0DFFFFFF", 1);
    static readonly Brush Gold0 = G("#F6D6AC", 0, "#DDA973", .12, "#B97D4A", .6, "#8E5930", 1), GoldDown = G("#7E4E2A", 0, "#A06A3D", .4, "#B47A48", 1), GoldEdge = G("#D9FFF4E0", 0, "#40FFE9CC", .3, "#1AFFE9CC", 1), Well = G("#F2050506", 0, "#E60E0E10", 1), Lip = G("#99000000", 0, "#33FFFFFF", 1);
    static readonly Brush[] Golds = { Gold0, G("#FBE9A8", 0, "#D9B55A", .12, "#AE8534", .6, "#7C5A1C", 1), G("#FF8A7C", 0, "#E2382B", .12, "#B31B14", .6, "#7A0D0A", 1) }; int tone; Brush Gold { get { return Golds[tone]; } }
    public void Tone(int t) { tone = t; if (gold && !down) Look1(false); }   // 播放鍵的顏色：0 銅、1 黃銅、2 紅
    readonly Border cap; readonly bool gold; readonly Path face, glow; readonly Ellipse dot; bool down; readonly Action act; public static bool Testing;
    public MetalKey(double w, double h, string glyph, string text, bool copper, string tip, Action a) {
      gold = copper; act = a; if (w > 0) Width = w; Height = h; Cursor = Cursors.Hand; ToolTip = tip; Background = Brushes.Transparent; double r = Math.Min(12, h * .34);
      Children.Add(new Border { CornerRadius = new CornerRadius(r), Background = Well, BorderBrush = Lip, BorderThickness = new Thickness(1) });
      cap = new Border { CornerRadius = new CornerRadius(r - 1.6), BorderThickness = new Thickness(1) }; Grid g = new Grid(); string ink = gold ? "#2B1809" : "#FFEBD3";
      if (glyph != null) { glow = Look.Glyph(glyph, h * .5, gold ? "#40FFF0DC" : "#30FFB070", 5); face = Look.Glyph(glyph, h * .5, ink, gold ? 2 : 1.7); if (gold) face.Fill = Look.B(ink); g.Children.Add(glow); g.Children.Add(face); }
      if (text != null) { TextBlock t = Look.Text(text, h > 40 ? 17 : 13.5, ink, FontWeights.Medium); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(h * .5, 0, h * .5, 1); g.Children.Add(t); }
      dot = new Ellipse { Width = 4, Height = 4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 5, 0), Visibility = Visibility.Collapsed }; g.Children.Add(dot); cap.Child = g; Children.Add(cap); Look1(false);
      MouseEnter += delegate { if (glow != null) glow.Opacity = 2; cap.Opacity = 1; if (face != null) face.Opacity = 1; }; MouseLeave += delegate { if (face != null) face.Opacity = .86; }; if (face != null) face.Opacity = .86;
      MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; down = true; Look1(true); CaptureMouse(); };
      MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (!down) return; down = false; Look1(false); ReleaseMouseCapture(); Point p = e.GetPosition(this); if (Testing || p.X >= -6 && p.Y >= -6 && p.X <= ActualWidth + 6 && p.Y <= ActualHeight + 6) act(); };
      LostMouseCapture += delegate { if (down) { down = false; Look1(false); } };
    }
    void Look1(bool on) { cap.Background = gold ? (on ? GoldDown : Gold) : (on ? SteelDown : Steel); cap.BorderBrush = on ? Brushes.Transparent : gold ? GoldEdge : SteelEdge; cap.Margin = on ? new Thickness(2, 3, 2, 1.2) : new Thickness(1.6, 1.4, 1.6, 2.8); }
    public void Draw(string glyph) { Geometry g = Geometry.Parse(glyph); face.Data = g; glow.Data = g; }
    public void Lamp(string color) { if (color == null) { dot.Visibility = Visibility.Collapsed; if (!gold) face.Stroke = Look.B("#FFEBD3"); return; } dot.Visibility = Visibility.Visible; dot.Fill = Look.B(color); face.Stroke = Look.B(color); }
  }
}
