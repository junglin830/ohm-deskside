// OhmDeskside - 換桌面圖：點一張就換
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OhmDeskside {
  static class Pictures {
    public static readonly string[] Types = { ".jpg", ".jpeg", ".jfif", ".png", ".bmp" };
    public static bool Is(string f) { return Types.Contains(System.IO.Path.GetExtension(f).ToLowerInvariant()); }
    public static string Mine { get { return Path.Combine(Store.Dir, "wallpapers"); } }
    public static string Original { get { return Path.Combine(Store.Dir, "original"); } }
    static IEnumerable<string> In(string d, SearchOption o) { try { return Directory.Exists(d) ? Directory.GetFiles(d, "*", o).Where(Is) : new string[0]; } catch { return new string[0]; } }
    public static List<string> OwnList() {   // 隨程式附的 + 自己加的，新的在前
      string pack = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wallpapers");
      return In(Mine, SearchOption.TopDirectoryOnly).OrderByDescending(delegate(string f) { return File.GetLastWriteTimeUtc(f); }).Concat(In(pack, SearchOption.TopDirectoryOnly).OrderBy(delegate(string f) { return f; })).ToList();
    }
    public static List<string> WindowsList() {
      return In(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Wallpaper"), SearchOption.AllDirectories).Where(delegate(string f) { return new FileInfo(f).Length > 200000; }).OrderBy(delegate(string f) { return f; }).ToList();
    }
    public static string Add(string file) {   // 收一份進來，原檔搬走或刪掉也不影響
      Directory.CreateDirectory(Mine); string to = Path.Combine(Mine, Path.GetFileName(file));
      if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) return to;
      if (File.Exists(to) && new FileInfo(to).Length != new FileInfo(file).Length) to = Path.Combine(Mine, Path.GetFileNameWithoutExtension(file) + "-" + Store.NewId() + Path.GetExtension(file));
      File.Copy(file, to, true); File.SetLastWriteTimeUtc(to, DateTime.UtcNow); return to;
    }
    // 畫質：和要放的螢幕比。2 清楚、1 可用、0 會模糊
    public static int Grade(int w, int h, int sw, int sh) { double k = Math.Min((double)w / sw, (double)h / sh); return k >= .99 ? 2 : k >= .66 ? 1 : 0; }
    public static Size Measure(string f) { try { using (FileStream s = File.OpenRead(f)) { BitmapFrame b = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; return new Size(b.PixelWidth, b.PixelHeight); } } catch { return new Size(0, 0); } }
    public static BitmapSource Thumb(string f) {
      try { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; i.DecodePixelWidth = 400; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); return i; } catch { return null; }
    }
    public static void KeepOriginal(System.Drawing.Rectangle[] mons) {   // 第一次換之前，先把現在的桌面圖留一份
      if (Directory.Exists(Original)) return; Directory.CreateDirectory(Original);
      for (int i = 0; i < mons.Length; i++) { string f = Native.WallpaperFor(mons[i]); if (f != null) File.Copy(f, Path.Combine(Original, mons[i].Left + "_" + mons[i].Top + (Path.GetExtension(f) == "" ? ".jpg" : Path.GetExtension(f))), true); }
    }
    public static string OriginalFor(System.Drawing.Rectangle m) { return In(Original, SearchOption.TopDirectoryOnly).FirstOrDefault(delegate(string f) { return Path.GetFileNameWithoutExtension(f) == m.Left + "_" + m.Top; }); }
  }

  class GalleryView : Border {
    public const double W = 760, Th = 129; public bool All;
    public Func<string, bool, string> Use; public Func<string> Back; public Action Close;   // 回傳錯誤訊息，成功是 null
    readonly int sw, sh; readonly bool live; string now; readonly StackPanel list = new StackPanel(); readonly TextBlock say; readonly ScrollViewer scroll;
    public GalleryView(int screenW, int screenH, string current, bool async) {
      sw = screenW; sh = screenH; now = current; live = async; Width = W; Resources.MergedDictionaries.Add(Look.Res());
      CornerRadius = new CornerRadius(20); Background = Look.B("#F5151925"); BorderBrush = Look.B("#3DFFFFFF"); BorderThickness = new Thickness(1); Padding = new Thickness(22, 14, 22, 18); AllowDrop = true;
      DockPanel d = new DockPanel();
      Grid head = new Grid { Height = 40 }; head.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Left, Child = Look.Text(Lang.T("換桌面圖", "Desktop picture"), 20, "#FFFFFF", FontWeights.Medium) });
      Border x = Look.Tool(Look.GX, 11, Lang.T("關閉", "Close"), delegate { if (Close != null) Close(); }); x.HorizontalAlignment = HorizontalAlignment.Right; head.Children.Add(x);
      say = Look.Text(Lang.T("點一張就換。最適合這個螢幕的尺寸：" + sw + " × " + sh, "Click one to use it. Best size for this screen: " + sw + " × " + sh), 14, "#B3FFFFFF", FontWeights.Normal); say.Margin = new Thickness(0, 0, 0, 12); say.TextWrapping = TextWrapping.Wrap;
      Grid foot = new Grid { Height = 36, Margin = new Thickness(0, 14, 0, 0) };
      StackPanel l = new StackPanel { Orientation = Orientation.Horizontal }; l.Children.Add(Pill(Lang.T("從電腦選圖", "Choose a file"), true, Pick)); l.Children.Add(Pill(Lang.T("回到原來的圖", "Back to the original"), false, delegate { Tell(Back == null ? null : Back(), Lang.T("已回到原來的圖", "Original restored")); }));
      TextBlock at = Look.Text("", 14, "#FFFFFF", FontWeights.Normal); Border both = new Border { Child = at, Cursor = Cursors.Hand, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Right };
      Action name = delegate { at.Text = All ? Lang.T("換：所有螢幕", "On: all screens") : Lang.T("換：這個螢幕", "On: this screen"); }; name(); both.MouseLeftButtonUp += delegate { All = !All; name(); }; both.ToolTip = Lang.T("按一下切換", "Click to change");
      foot.Children.Add(l); foot.Children.Add(both);
      scroll = new ScrollViewer { Content = list, Height = 470 };
      DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(say, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); d.Children.Add(head); d.Children.Add(say); d.Children.Add(foot); d.Children.Add(scroll); Child = d;
      Drop += delegate(object o, DragEventArgs e) { string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) { string p = f.FirstOrDefault(Pictures.Is); if (p != null) Take(p); } };
      Fill();
    }
    static Border Pill(string t, bool main, Action a) {
      Border b = new Border { Child = Look.Text(t, 14, main ? "#14202C" : "#F2F5FA", FontWeights.Medium), Background = Look.B(main ? "#7DB4FF" : "#1FFFFFFF"), CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 0, 18, 1), Margin = new Thickness(0, 0, 10, 0), Cursor = Cursors.Hand };
      b.MouseEnter += delegate { b.Opacity = .85; }; b.MouseLeave += delegate { b.Opacity = 1; }; b.MouseLeftButtonUp += delegate { a(); }; return b;
    }
    void Fill() { list.Children.Clear(); Part(Lang.T("我的圖", "My pictures"), Pictures.OwnList()); Part(Lang.T("Windows 內建", "From Windows"), Pictures.WindowsList()); }
    void Part(string name, List<string> files) {
      if (files.Count == 0) return;
      TextBlock t = Look.Text(name, 14, "#B3FFFFFF", FontWeights.Medium); t.Margin = new Thickness(2, 2, 0, 8); list.Children.Add(t);
      WrapPanel w = new WrapPanel { Margin = new Thickness(0, 0, -10, 10) }; foreach (string f in files) w.Children.Add(Tile(f)); list.Children.Add(w);
    }
    UIElement Tile(string f) {
      Border pic = new Border { CornerRadius = new CornerRadius(12), Height = Th, Background = Look.B("#14FFFFFF") };
      TextBlock tag = Look.Text("", 12, "#FFFFFF", FontWeights.Normal);
      Border tagBox = new Border { Child = tag, Background = Look.B("#B8101420"), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 2, 8, 3), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(7), Visibility = Visibility.Hidden };
      bool on = now != null && string.Equals(now, f, StringComparison.OrdinalIgnoreCase);
      Border ring = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(on ? 3 : 1), BorderBrush = Look.B(on ? "#7DB4FF" : "#26FFFFFF"), IsHitTestVisible = false };
      Grid g = new Grid { Width = Math.Floor((W - 46 + 10) / 3) - 10, Margin = new Thickness(0, 0, 10, 10), Cursor = Cursors.Hand, ToolTip = Path.GetFileName(f) }; g.Children.Add(pic); g.Children.Add(tagBox); g.Children.Add(ring);
      g.MouseEnter += delegate { if (!on) ring.BorderBrush = Look.B("#CCFFFFFF"); }; g.MouseLeave += delegate { if (!on) ring.BorderBrush = Look.B("#26FFFFFF"); };
      g.MouseLeftButtonUp += delegate { Set(f); };
      Action<BitmapSource, Size> show = delegate(BitmapSource b, Size z) {
        if (b == null) { g.Visibility = Visibility.Collapsed; return; }
        pic.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; int q = Pictures.Grade((int)z.Width, (int)z.Height, sw, sh);
        tag.Text = z.Width + " × " + z.Height + "　" + (q == 2 ? Lang.T("清楚", "Sharp") : q == 1 ? Lang.T("可用", "OK") : Lang.T("會模糊", "Blurry")); tag.Foreground = Look.B(q == 2 ? "#8FF0C8" : q == 1 ? "#FFE28A" : "#FFB09A"); tagBox.Visibility = Visibility.Visible;
      };
      if (live) { Size z = new Size(); IconQueue.Do(delegate { z = Pictures.Measure(f); return Pictures.Thumb(f); }, delegate(BitmapSource b) { show(b, z); }); } else show(Pictures.Thumb(f), Pictures.Measure(f));
      return g;
    }
    void Tell(string err, string ok) { say.Text = err ?? ok; say.Foreground = Look.B(err == null ? "#8FF0C8" : "#FFB09A"); }
    void Set(string f) { string e = Use == null ? null : Use(f, All); if (e == null) { now = f; double at = scroll.VerticalOffset; Fill(); scroll.ScrollToVerticalOffset(at); } Tell(e, Lang.T("已換上", "Done")); }
    public void Take(string f) {
      try { Size z = Pictures.Measure(f); if (z.Width < 1) { Tell(Lang.T("這張圖讀不出來", "Cannot read this picture"), ""); return; } string to = Pictures.Add(f); Set(to); if (Pictures.Grade((int)z.Width, (int)z.Height, sw, sh) == 0) { say.Text = Lang.T("已換上，但這張只有 " + z.Width + " × " + z.Height + "，放在這個螢幕會模糊", "Done, but this picture is only " + z.Width + " × " + z.Height + " and will look blurry"); say.Foreground = Look.B("#FFE28A"); } }
      catch (Exception e) { Tell(e.Message, ""); }
    }
    public bool Asking;
    void Pick() {
      Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Title = Lang.T("選一張桌面圖", "Choose a picture"), Filter = Lang.T("圖片", "Pictures") + "|*.jpg;*.jpeg;*.jfif;*.png;*.bmp" };
      Asking = true; bool? r; try { r = o.ShowDialog(Window.GetWindow(this)); } finally { Asking = false; } if (r == true) Take(o.FileName);
    }
  }
}
