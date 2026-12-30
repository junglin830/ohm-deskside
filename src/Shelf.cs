// OhmDeskside - 左邊：桌面收納
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OhmDeskside {
  class ShelfView : StackPanel {
    public const double W = 548, Gap = 14;
    readonly Settings set; readonly List<PanelView> views = new List<PanelView>();
    public Action SwitchScreen, HideAll, Picture; public Action<string> UsePicture; public bool Live;
    public List<Item> Items = new List<Item>();
    public ShelfView(Settings s) {
      set = s; Width = W; Resources.MergedDictionaries.Add(Look.Res());
      for (int i = 0; i < s.panels.Count; i++) {
        PanelView p = new PanelView(this, s, s.panels[i], i == 0); if (i > 0) p.Margin = new Thickness(0, Gap, 0, 0);
        views.Add(p); Children.Add(p);
      }
    }
    public void Load(List<Item> items) { Items = items; foreach (PanelView v in views) v.Fill(); }
    public void Paint(Backdrop b, Point at, Size mon, double k) {
      foreach (PanelView v in views) { Point p = v.TranslatePoint(new Point(0, 0), this); v.Glass.Paint(b, new Rect(at.X + p.X * k, at.Y + p.Y * k, v.ActualWidth * k, v.ActualHeight * k), mon); }
    }
    public void Pin(string file, string tab) { set.pinned[file] = tab; Save(); foreach (PanelView v in views) v.Fill(); }
    public void Unpin(string file) { set.pinned.Remove(file); Save(); foreach (PanelView v in views) v.Fill(); }
    public void Save() { if (Live) Store.Save(set); }
    public void Say(string s) { views[0].Say(s); }
  }

  class PanelView : Grid {
    public readonly Glass Glass = new Glass();
    readonly ShelfView shelf; readonly Settings set; readonly Panel panel; readonly Color accent;
    readonly StackPanel heads = new StackPanel { Orientation = Orientation.Horizontal };
    readonly WrapPanel grid = new WrapPanel(); readonly ScrollViewer scroll = new ScrollViewer { Height = 2 * Cell.H, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
    readonly TextBlock empty; readonly Border mark; readonly TranslateTransform slide = new TranslateTransform(); readonly TranslateTransform markAt = new TranslateTransform();
    int cur, wheel;
    public PanelView(ShelfView sv, Settings s, Panel p, bool tools) {
      shelf = sv; set = s; panel = p; accent = Look.C(p.accent);
      string l; if (s.last.TryGetValue(p.id, out l)) cur = Math.Max(0, p.tabs.FindIndex(delegate(Tab t) { return t.id == l; }));
      Children.Add(Glass);
      Grid head = new Grid { Height = 42, Background = Brushes.Transparent }; head.Margin = new Thickness(10, 4, 10, 0);
      mark = new Border { Height = 3, Width = 20, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(accent), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = markAt, IsHitTestVisible = false, Margin = new Thickness(0, 0, 0, 3) };
      head.Children.Add(heads); head.Children.Add(mark);
      if (tools) {
        StackPanel t = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        t.Children.Add(Look.Tool(Look.GPicture, 16, Lang.T("換桌面圖", "Change the desktop picture"), delegate { if (shelf.Picture != null) shelf.Picture(); }));
        t.Children.Add(Look.Tool(Look.GScreen, 16, Lang.T("搬到另一個螢幕", "Move to the other screen"), delegate { if (shelf.SwitchScreen != null) shelf.SwitchScreen(); }));
        t.Children.Add(Look.Tool(Look.GHide, 14, Lang.T("全部收起（Ctrl+Alt+D）", "Hide all (Ctrl+Alt+D)"), delegate { if (shelf.HideAll != null) shelf.HideAll(); }));
        head.Children.Add(t);
      }
      grid.RenderTransform = slide; scroll.Content = grid; scroll.Margin = new Thickness(10, 2, 10, 10);
      empty = Look.Text("", 14, "#99FFFFFF", FontWeights.Normal); empty.HorizontalAlignment = HorizontalAlignment.Center;
      Grid body = new Grid(); body.Children.Add(scroll); body.Children.Add(empty);
      DockPanel d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(body); Glass.Body.Child = d;
      Glass.Body.Background = Brushes.Transparent;
      PreviewMouseWheel += OnWheel; head.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { overHead = true; };
      head.SizeChanged += delegate { Mark(false); };
    }
    bool overHead;
    void OnWheel(object o, MouseWheelEventArgs e) {
      Point m = e.GetPosition(this); overHead = m.Y < 46; e.Handled = true;
      bool more = scroll.ScrollableHeight > .5;
      if (more && !overHead) { scroll.ScrollToVerticalOffset(scroll.VerticalOffset - Math.Sign(e.Delta) * Cell.H * Math.Min(1, Math.Abs(e.Delta) / 120.0)); return; }
      if (panel.tabs.Count < 2) return;
      wheel += e.Delta; int n = wheel / 120; wheel -= n * 120;
      if (n != 0) Go(Math.Max(0, Math.Min(panel.tabs.Count - 1, cur - n)));
    }
    List<Item> Of(int t) { return shelf.Items.Where(delegate(Item i) { return Store.TabOf(i, set) == panel.tabs[t].id; }).ToList(); }
    public void Fill() {
      if (!set.last.ContainsKey(panel.id) && Of(cur).Count == 0) { int k0 = Enumerable.Range(0, panel.tabs.Count).FirstOrDefault(delegate(int x) { return Of(x).Count > 0; }); cur = k0; }   // 第一次打開，停在有東西的分頁
      heads.Children.Clear();
      for (int k = 0; k < panel.tabs.Count; k++) {
        int me = k; int n = Of(k).Count;
        TextBlock t = Look.Text(panel.tabs[k].name, 15, "#FFFFFF", FontWeights.Medium);
        t.Inlines.Add(new System.Windows.Documents.Run("  " + n) { FontSize = 12, FontFamily = Look.Num, Foreground = Look.B("#8CFFFFFF") });
        Border b = new Border { Child = t, Padding = new Thickness(11, 0, 11, 1), CornerRadius = new CornerRadius(10), Height = 32, Background = Brushes.Transparent, Cursor = Cursors.Hand, AllowDrop = true, VerticalAlignment = VerticalAlignment.Center };
        b.MouseEnter += delegate { if (me != cur) b.Background = Look.B("#17FFFFFF"); };
        b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        b.MouseLeftButtonDown += delegate { Go(me); };
        b.DragOver += delegate(object o, DragEventArgs e) { e.Effects = e.Data.GetDataPresent("OhmDeskside") ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; if (e.Effects != DragDropEffects.None) b.Background = Look.A(accent, .45); };
        b.DragLeave += delegate { b.Background = Brushes.Transparent; };
        b.Drop += delegate(object o, DragEventArgs e) { string f = e.Data.GetData("OhmDeskside") as string; if (f != null) shelf.Pin(f, panel.tabs[me].id); };
        heads.Children.Add(b);
      }
      Show(false, 0);
    }
    void Go(int to) { if (to == cur) return; int dir = to > cur ? 1 : -1; cur = to; set.last[panel.id] = panel.tabs[cur].id; shelf.Save(); Show(true, dir); }
    void Show(bool move, int dir) {
      grid.Children.Clear();
      foreach (Item i in Of(cur)) grid.Children.Add(new Cell(i, shelf, set, accent));
      empty.Text = grid.Children.Count == 0 ? Lang.T("這一頁是空的，把圖示拖到分頁名稱上就會放進來", "Empty. Drag an icon onto the tab name to put it here") : "";
      if (move) scroll.ScrollToTop();
      for (int k = 0; k < heads.Children.Count; k++) ((TextBlock)((Border)heads.Children[k]).Child).Opacity = k == cur ? 1 : .68;
      if (move && Look.Motion) {
        slide.X = dir * 22; grid.Opacity = 0; slide.BeginAnimation(TranslateTransform.XProperty, Look.To(0, 190)); grid.BeginAnimation(OpacityProperty, Look.To(1, 150));
      }
      Mark(move);
    }
    void Mark(bool move) {
      if (cur >= heads.Children.Count) return;
      heads.UpdateLayout(); FrameworkElement h = (FrameworkElement)heads.Children[cur];
      double x = h.TranslatePoint(new Point(0, 0), heads).X + 11, w = Math.Max(12, h.ActualWidth - 22);
      if (h.ActualWidth <= 0) return;
      if (move && Look.Motion) { markAt.BeginAnimation(TranslateTransform.XProperty, Look.To(x, 190)); mark.BeginAnimation(WidthProperty, Look.To(w, 190)); }
      else { markAt.BeginAnimation(TranslateTransform.XProperty, null); mark.BeginAnimation(WidthProperty, null); markAt.X = x; mark.Width = w; }
    }
    public void Say(string s) {
      empty.Text = s;
      DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) }; t.Tick += delegate { t.Stop(); empty.Text = ""; }; t.Start();
    }
  }

  class Cell : Border {
    public const double H = 92, Wd = 88;
    static readonly Dictionary<string, BitmapSource> cache = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
    readonly ScaleTransform zoom = new ScaleTransform(1, 1); Point down; bool armed;
    public Cell(Item i, ShelfView shelf, Settings set, Color accent) {
      Width = Wd; Height = H; CornerRadius = new CornerRadius(12); Background = Brushes.Transparent; Padding = new Thickness(4, 7, 4, 0); Cursor = Cursors.Hand; ToolTip = i.Special ? i.Name : i.File; ToolTipService.SetInitialShowDelay(this, 700);
      Image im = new Image { Width = 46, Height = 46, RenderTransform = zoom, RenderTransformOrigin = new Point(.5, .6), HorizontalAlignment = HorizontalAlignment.Center, SnapsToDevicePixels = true };
      RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
      TextBlock t = Look.Text(i.Name, 12.5, "#F4F7FC", FontWeights.Normal);
      t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.LineHeight = 15.5; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.Height = 36; t.Margin = new Thickness(0, 3, 0, 0); t.HorizontalAlignment = HorizontalAlignment.Stretch;
      StackPanel s = new StackPanel(); s.Children.Add(im); s.Children.Add(t); Child = s;
      BitmapSource b; string key = i.Path;
      if (cache.TryGetValue(key, out b)) im.Source = b;
      else if (!shelf.Live) { b = Native.Icon(i.Path, 128, i.Picture); cache[key] = b; im.Source = b; }
      else IconQueue.Ask(i, delegate(BitmapSource r) { cache[key] = r; im.Source = r; });

      MouseEnter += delegate { Background = Look.A(accent, .2); Zoom(1.07); };
      MouseLeave += delegate { Background = Brushes.Transparent; Zoom(1); };
      MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) {
        down = e.GetPosition(null); armed = true; Zoom(.95);
        if (e.ClickCount == 2) { armed = false; Open(i, shelf); }
      };
      MouseLeftButtonUp += delegate { armed = false; Zoom(1.07); };
      MouseMove += delegate(object o, MouseEventArgs e) {
        if (!armed || e.LeftButton != MouseButtonState.Pressed) return;
        Vector v = e.GetPosition(null) - down;
        if (Math.Abs(v.X) < 6 && Math.Abs(v.Y) < 6) return;
        armed = false; DataObject d = new DataObject(); d.SetData("OhmDeskside", i.File);
        if (!i.Special) { System.Collections.Specialized.StringCollection c = new System.Collections.Specialized.StringCollection(); c.Add(i.Path); d.SetFileDropList(c); }
        try { DragDrop.DoDragDrop(this, d, DragDropEffects.Copy | DragDropEffects.Link); } catch { }   // 只給複製與連結，檔案不會被搬走
        Zoom(1); Background = Brushes.Transparent;
      };
      ContextMenuOpening += delegate { ContextMenu = Menu(i, shelf, set); };
      ContextMenu = new ContextMenu();
    }
    void Zoom(double v) { zoom.BeginAnimation(ScaleTransform.ScaleXProperty, Look.To(v, 130)); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, Look.To(v, 130)); }
    static void Open(Item i, ShelfView shelf) {
      Thread t = new Thread(delegate() {   // 開大程式要好幾秒，放背景，桌面不卡
        string bad = null;
        try { if (i.Special) Process.Start("explorer.exe", i.Path); else Process.Start(new ProcessStartInfo(i.Path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(i.Path) }); }
        catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) bad = e.Message; }
        catch (Exception e) { bad = e.Message; }
        if (bad != null) shelf.Dispatcher.BeginInvoke(new Action(delegate { shelf.Say(Lang.T("打不開「" + i.Name + "」：", "Cannot open " + i.Name + ": ") + bad); }));
      });
      t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    static MenuItem M(string h, Action a) { MenuItem m = new MenuItem { Header = h }; if (a == null) m.IsEnabled = false; else m.Click += delegate { a(); }; return m; }
    static ContextMenu Menu(Item i, ShelfView shelf, Settings set) {
      ContextMenu c = new ContextMenu(); c.Resources.MergedDictionaries.Add(Look.Res());
      c.Items.Add(M(Lang.T("開啟", "Open"), delegate { Open(i, shelf); }));
      if (!i.Special) c.Items.Add(M(Lang.T("在資料夾中顯示", "Show in folder"), delegate { Process.Start("explorer.exe", "/select,\"" + i.Path + "\""); }));
      if (!i.Special && !i.Folder && Pictures.Is(i.Path)) c.Items.Add(M(Lang.T("設成桌面圖", "Use as desktop picture"), delegate { if (shelf.UsePicture != null) shelf.UsePicture(i.Path); }));
      c.Items.Add(new Separator()); c.Items.Add(M(Lang.T("放到分頁", "Put in tab"), null));
      string now = Store.TabOf(i, set);
      foreach (Panel p in set.panels) foreach (Tab t in p.tabs) { string id = t.id; c.Items.Add(M((id == now ? "●  " : "○  ") + t.name, delegate { shelf.Pin(i.File, id); })); }
      if (set.pinned.ContainsKey(i.File)) { c.Items.Add(new Separator()); c.Items.Add(M(Lang.T("恢復自動分類", "Back to automatic"), delegate { shelf.Unpin(i.File); })); }
      return c;
    }
    public static void Forget(string path) { cache.Remove(path); }
  }

  // 圖示在背景讀，畫面不會卡
  static class IconQueue {
    static readonly Queue<Action> q = new Queue<Action>(); static Thread th;
    public static void Ask(Item i, Action<BitmapSource> done) { Do(delegate { return Native.Icon(i.Path, 128, i.Picture); }, done); }
    public static void Do(Func<BitmapSource> job, Action<BitmapSource> done) {
      Dispatcher ui = Dispatcher.CurrentDispatcher;
      lock (q) {
        q.Enqueue(delegate { BitmapSource b = job(); ui.BeginInvoke(new Action(delegate { done(b); })); });
        if (th == null) { th = new Thread(Run); th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start(); }
        Monitor.Pulse(q);
      }
    }
    static void Run() { while (true) { Action a; lock (q) { while (q.Count == 0) Monitor.Wait(q); a = q.Dequeue(); } try { a(); } catch { } } }
  }
}
