// 關於：公司 LOGO、版本、授權、GitHub 連結（系統匣選單打開）
using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OhmDeskside {
  static class About {
    public const string Home = "https://github.com/junglin830/ohm-deskside";
    static Window win;
    public static Border View(Action close) {
      BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"); b.EndInit(); b.Freeze();
      Image logo = new Image { Source = b, Width = 332, Height = 66.5, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
      Version v = Assembly.GetExecutingAssembly().GetName().Version;
      TextBlock name = Look.Text(Lang.T("歐姆桌邊", "OhmDeskside") + "　V" + v.Major + "." + v.Minor + "." + v.Build, 19, "#F4F7FC", FontWeights.SemiBold); name.Margin = new Thickness(0, 26, 0, 0);
      TextBlock info = Look.Text(Lang.T("免費、開源（MIT 授權）。可以自己用，也可以改；\n轉發時請留著授權檔裡的作者名稱。", "Free and open source under the MIT license.\nPlease keep the copyright notice when you share it."), 14, "#B9C4D8", FontWeights.Normal); info.LineHeight = 23; info.Margin = new Thickness(0, 8, 0, 0);
      TextBlock go = Look.Text(Lang.T("到 GitHub 看原始碼", "View the source on GitHub"), 14, "#14203A", FontWeights.SemiBold);
      Border link = new Border { Child = go, Background = Look.B("#A9C8FF"), CornerRadius = new CornerRadius(9), Padding = new Thickness(16, 9, 16, 9), Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left }; link.MouseLeftButtonUp += delegate { try { System.Diagnostics.Process.Start(Home); } catch { } close(); };
      Border shut = new Border { Child = Look.Text(Lang.T("關閉", "Close"), 14, "#DCE5F5", FontWeights.Normal), Background = Look.A(Colors.White, .10), CornerRadius = new CornerRadius(9), Padding = new Thickness(16, 9, 16, 9), Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand }; shut.MouseLeftButtonUp += delegate { close(); };
      StackPanel keys = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 0) }; keys.Children.Add(link); keys.Children.Add(shut);
      StackPanel p = new StackPanel(); p.Children.Add(logo); p.Children.Add(name); p.Children.Add(info); p.Children.Add(keys);
      return new Border { Child = p, Padding = new Thickness(34, 32, 34, 30), CornerRadius = new CornerRadius(18), Background = Look.B("#10182E"), BorderBrush = Look.A(Colors.White, .16), BorderThickness = new Thickness(1), UseLayoutRounding = true };
    }
    public static void Show(System.Drawing.Rectangle m, double s) {
      if (win != null) { win.Activate(); return; }
      Window w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Title = Lang.T("關於歐姆桌邊", "About OhmDeskside"), SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Left = m.Left / s + 40, Top = m.Top / s + 40, Opacity = 0 };
      bool closing = false; w.Content = View(delegate { if (!closing) w.Close(); }); win = w; w.Closing += delegate { closing = true; }; w.Closed += delegate { win = null; }; w.Deactivated += delegate { if (!closing) w.Close(); };
      w.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape) w.Close(); };
      w.ContentRendered += delegate { Native.SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, m.Left + (m.Width - (int)(w.ActualWidth * s)) / 2, m.Top + (m.Height - (int)(w.ActualHeight * s)) / 2, 0, 0, 0x15); w.BeginAnimation(UIElement.OpacityProperty, Look.To(1, 150)); };
      w.Show(); w.Activate();
    }
    public static int Shot(string file) {   // 不開視窗，直接畫成圖檢查
      Border v = View(delegate { }); v.Measure(new Size(900, 900)); v.Arrange(new Rect(v.DesiredSize)); v.UpdateLayout(); RenderTargetBitmap r = new RenderTargetBitmap((int)(v.ActualWidth * 2), (int)(v.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32); r.Render(v); PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (System.IO.FileStream f = System.IO.File.Create(file)) p.Save(f); return 0;
    }
  }
}
