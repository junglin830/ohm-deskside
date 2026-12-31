// OhmDeskside - 螢幕邊的小把手：收起來的那幾塊，從這裡叫回來
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OhmDeskside {
  class EdgeView : Border {
    public Action<string> Call; public double Wide, Tall;
    public static string Title(string k) { return k == "L" ? Lang.T("左邊收納", "Files") : k == "S" ? Lang.T("鬧鐘喇叭", "Speaker") : Lang.T("日曆和便利貼", "Calendar and notes"); }
    public static string Key(string k) { return "Ctrl+Alt+" + (k == "L" ? "1" : k == "S" ? "2" : "3"); }
    public void Build(List<string> off, bool roomy, DateTime now) {   // roomy：右邊是空的，把手可以大一點
      Resources.MergedDictionaries.Clear(); Resources.MergedDictionaries.Add(Look.Res()); Wide = roomy ? 46 : 23; double h = roomy ? 54 : 48; StackPanel p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; int n = 0;
      foreach (string k0 in new[] { "L", "S", "R" }) {
        if (!off.Contains(k0)) continue; string k = k0; n++; Grid g = new Grid(); if (k == "R") { TextBlock d = Look.Text(now.Day.ToString(), roomy ? 17 : 12.5, "#FFFFFF", FontWeights.SemiBold); d.FontFamily = Look.Num; d.HorizontalAlignment = HorizontalAlignment.Center; d.Margin = new Thickness(0, roomy ? 5 : 4, 0, 0); double w = roomy ? 27 : 18; Border page = new Border { Width = w, Height = w, CornerRadius = new CornerRadius(roomy ? 6 : 4), BorderBrush = Look.B("#E6FFFFFF"), BorderThickness = new Thickness(roomy ? 1.5 : 1.1) }; g.Children.Add(page); g.Children.Add(new Border { Width = w, Height = roomy ? 7 : 4.5, CornerRadius = new CornerRadius(3, 3, 0, 0), Background = Look.B("#F0A070"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, w - (roomy ? 7 : 4.5)) }); g.Children.Add(d); }
        else g.Children.Add(Look.Glyph(k == "S" ? "M12,3.5 A8.5,8.5 0 1 1 11.99,3.5 M12,7.5 V12 L15,14" : "M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z", roomy ? 24 : 15, "#FFFFFF", roomy ? 1.7 : 1.3));
        Border b = new Border { Width = Wide - 2, Height = h, CornerRadius = new CornerRadius(roomy ? 13 : 8), Background = Brushes.Transparent, Child = g, Cursor = Cursors.Hand, ToolTip = Lang.T("叫回", "Show ") + Title(k) + Lang.T("（", " (") + Key(k) + Lang.T("）", ")"), Tag = k }; b.MouseEnter += delegate { b.Background = Look.B("#33FFFFFF"); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; }; b.MouseLeftButtonUp += delegate { if (Call != null) Call(k); }; p.Children.Add(b);
      }
      Tall = n * h + 8; Width = Wide; Height = Tall; CornerRadius = new CornerRadius(roomy ? 17 : 11, 0, 0, roomy ? 17 : 11); Background = Look.B("#D9171D30"); BorderBrush = Look.B("#59FFFFFF"); BorderThickness = new Thickness(1, 1, 0, 1); Child = p;
    }
  }
}
