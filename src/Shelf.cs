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
    public Action SwitchScreen, HideAll, Picture, Find; public Action<string> Drag; public Action<List<Item>> Tidy; public Action<string> UsePicture; public bool Live;
    public List<Item> Items = new List<Item>();
    public ShelfView(Settings s) {
      set = s; Width = W; Resources.MergedDictionaries.Add(Look.Res());
      for (int i = 0; i < s.panels.Count; i++) {
        PanelView p = new PanelView(this, s, s.panels[i], i == 0); if (i > 0) p.Margin = new Thickness(0, Gap, 0, 0);
        views.Add(p); Children.Add(p);
      }
    }
    public string[] Roots = Store.Roots(); public List<Item> Top() { return Kits.Items(set).Concat(Often.Top(Items, Roots, 18)).ToList(); }
    public void Changed() { Save(); foreach (PanelView v in views) v.Fill(); }
    public void Used(Item i) { if (!Live || i.Special) return; Often.Hit(i.Path, Roots); views[0].Fill(); }
    public void Load(List<Item> items) { Items = items; foreach (PanelView v in views) v.Fill(); }
    public void Paint(Backdrop b, Point at, Size mon, double k) {
      foreach (PanelView v in views) { Point p = v.TranslatePoint(new Point(0, 0), this); v.Glass.Paint(b, new Rect(at.X + p.X * k, at.Y + p.Y * k, v.ActualWidth * k, v.ActualHeight * k), mon); }
    }
    public void Pin(string file, string tab) { set.pinned[file] = tab; Save(); foreach (PanelView v in views) v.Fill(); }
    public void Unpin(string file) { set.pinned.Remove(file); Save(); foreach (PanelView v in views) v.Fill(); }
    public void Save() { if (Live) Store.Save(set); }
    public void Say(string s) { views[0].Say(s); }
    public void OpenKit(string k) { Kits.Open(k, this, set); }
  }

  class PanelView : Grid {
    public readonly Glass Glass = new Glass();
    readonly ShelfView shelf; readonly Settings set; readonly Panel panel; readonly Color accent;
    readonly StackPanel heads = new StackPanel { Orientation = Orientation.Horizontal };
    readonly WrapPanel grid = new WrapPanel(); readonly ScrollViewer scroll = new ScrollViewer { Height = 2 * Cell.H, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
    readonly TextBlock empty; readonly Border mark; readonly Border names; readonly TranslateTransform slide = new TranslateTransform(); readonly TranslateTransform markAt = new TranslateTransform();
    int cur, wheel;
    public PanelView(ShelfView sv, Settings s, Panel p, bool tools) {
      shelf = sv; set = s; panel = p; accent = Look.C(p.accent);
      string l; if (s.last.TryGetValue(p.id, out l)) cur = Math.Max(0, p.tabs.FindIndex(delegate(Tab t) { return t.id == l; }));
      Children.Add(Glass);
      Grid head = new Grid { Height = 42, Background = Brushes.Transparent }; head.Margin = new Thickness(10, 4, 10, 0); head.Cursor = Cursors.SizeAll; Look.Grip(head, delegate(MouseButtonEventArgs e) { return e.OriginalSource == head; }, delegate(string k) { if (shelf.Drag != null) shelf.Drag(k); }, null);   // 抓標題列空白的地方，整塊搬走
      mark = new Border { Height = 3, Width = 20, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(accent), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = markAt, IsHitTestVisible = false, Margin = new Thickness(0, 0, 0, 3) };
      head.Children.Add(heads); head.Children.Add(mark);
      if (tools) {
        StackPanel t = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        t.Children.Add(Look.Tool("M10.5,4 A6.5,6.5 0 1 1 10.49,4 M15.5,15.5 L20,20", 16, Lang.T("找檔案（Ctrl+Alt+F）", "Find files (Ctrl+Alt+F)"), delegate { if (shelf.Find != null) shelf.Find(); }));
        t.Children.Add(Look.Tool(Look.GPicture, 16, Lang.T("換桌面圖", "Change the desktop picture"), delegate { if (shelf.Picture != null) shelf.Picture(); }));
        t.Children.Add(Look.Tool(Look.GScreen, 16, Lang.T("搬到另一個螢幕", "Move to the other screen"), delegate { if (shelf.SwitchScreen != null) shelf.SwitchScreen(); }));
        t.Children.Add(Look.Tool(Look.GHide, 14, Lang.T("全部收起（Ctrl+Alt+D）", "Hide all (Ctrl+Alt+D)"), delegate { if (shelf.HideAll != null) shelf.HideAll(); }));
        head.Children.Add(t);
      }
      TextBlock nt = Look.Text(Lang.T("幫我取名字", "Name them"), 13, "#D8F7EA", FontWeights.Medium); names = new Border { Child = nt, Height = 28, CornerRadius = new CornerRadius(14), Padding = new Thickness(13, 0, 13, 1), Background = Look.A(accent, .28), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.Hand, Visibility = Visibility.Collapsed, ToolTip = Lang.T("讀內容幫「新增 文字文件」取名字，你看過才改", "Suggest names from the contents") }; names.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (shelf.Tidy != null) shelf.Tidy(Of(cur).Where(delegate(Item x) { return !x.Folder && Store.Untitled(x.Name); }).ToList()); }; head.Children.Add(names);
      // 從別的資料夾拖檔案進來：放到桌面（和 Windows 一樣，同一顆硬碟是搬移，按住 Ctrl 是複製）
      AllowDrop = true; DragOver += delegate(object o, DragEventArgs e) { if (e.Handled) return; e.Handled = true; e.Effects = Outside(e) ? (DragDropEffects)Explorer.Give(shelf.Roots[0], e.Data.GetData(DataFormats.FileDrop) as string[], (int)e.KeyStates, false) & e.AllowedEffects : DragDropEffects.None; }; Drop += delegate(object o, DragEventArgs e) { if (e.Handled || !Outside(e)) return; e.Handled = true; Explorer.Give(shelf.Roots[0], e.Data.GetData(DataFormats.FileDrop) as string[], (int)e.KeyStates, true); };
      grid.RenderTransform = slide; scroll.Content = grid; scroll.Margin = new Thickness(10, 2, 10, 10);
      empty = Look.Text("", 14, "#99FFFFFF", FontWeights.Normal); empty.HorizontalAlignment = HorizontalAlignment.Center;
      Grid body = new Grid(); body.Children.Add(scroll); body.Children.Add(empty);
      DockPanel d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(body); Glass.Body.Child = d;
      Glass.Body.Background = Brushes.Transparent;
      PreviewMouseWheel += OnWheel; head.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { overHead = true; };
      head.SizeChanged += delegate { Mark(false); };
    }
    bool overHead;
    static bool Outside(DragEventArgs e) { return !e.Data.GetDataPresent("OhmDeskside") && e.Data.GetDataPresent(DataFormats.FileDrop); }
    void OnWheel(object o, MouseWheelEventArgs e) {
      Point m = e.GetPosition(this); overHead = m.Y < 46; e.Handled = true;
      bool more = scroll.ScrollableHeight > .5;
      if (more && !overHead) { scroll.ScrollToVerticalOffset(scroll.VerticalOffset - Math.Sign(e.Delta) * Cell.H * Math.Min(1, Math.Abs(e.Delta) / 120.0)); return; }
      if (panel.tabs.Count < 2) return;
      wheel += e.Delta; int n = wheel / 120; wheel -= n * 120;
      if (n != 0) Go(Math.Max(0, Math.Min(panel.tabs.Count - 1, cur - n)));
    }
    List<Item> Of(int t) { if (panel.tabs[t].id == Often.Tab) return shelf.Top(); return shelf.Items.Where(delegate(Item i) { return Store.TabOf(i, set) == panel.tabs[t].id; }).ToList(); }
    public void Fill() {
      if (!set.last.ContainsKey(panel.id) && Of(cur).Count == 0) { int k0 = Enumerable.Range(0, panel.tabs.Count).FirstOrDefault(delegate(int x) { return Of(x).Count > 0; }); cur = k0; }   // 第一次打開，停在有東西的分頁
      heads.Children.Clear();
      for (int k = 0; k < panel.tabs.Count; k++) {
        int me = k; int n = Of(k).Count;
        TextBlock t = Look.Text(panel.tabs[k].name, 15, "#FFFFFF", FontWeights.Medium);
        if (panel.tabs[k].id != Often.Tab) t.Inlines.Add(new System.Windows.Documents.Run("  " + n) { FontSize = 12, FontFamily = Look.Num, Foreground = Look.B("#8CFFFFFF") });
        Border b = new Border { Child = t, Padding = new Thickness(panel.tabs.Count > 4 ? 8 : 11, 0, panel.tabs.Count > 4 ? 8 : 11, 1), CornerRadius = new CornerRadius(10), Height = 32, Background = Brushes.Transparent, Cursor = Cursors.Hand, AllowDrop = true, VerticalAlignment = VerticalAlignment.Center };
        b.MouseEnter += delegate { if (me != cur) b.Background = Look.B("#17FFFFFF"); };
        b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
        b.MouseLeftButtonDown += delegate { Go(me); };
        b.DragOver += delegate(object o, DragEventArgs e) { e.Effects = e.Data.GetDataPresent("OhmDeskside") && panel.tabs[me].id != Often.Tab ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; if (e.Effects != DragDropEffects.None) b.Background = Look.A(accent, .45); };
        b.DragLeave += delegate { b.Background = Brushes.Transparent; };
        b.Drop += delegate(object o, DragEventArgs e) { string f = e.Data.GetData("OhmDeskside") as string; e.Handled = true; if (f != null && !f.StartsWith("::kit:") && panel.tabs[me].id != Often.Tab) shelf.Pin(f, panel.tabs[me].id); };
        heads.Children.Add(b);
      }
      Show(false, 0);
    }
    void Go(int to) { if (to == cur) return; int dir = to > cur ? 1 : -1; cur = to; set.last[panel.id] = panel.tabs[cur].id; shelf.Save(); Show(true, dir); }
    void Show(bool move, int dir) {
      grid.Children.Clear();
      foreach (Item i in Of(cur)) grid.Children.Add(new Cell(i, shelf, set, accent));
      empty.Text = grid.Children.Count == 0 ? Lang.T("這一頁是空的，把圖示拖到分頁名稱上就會放進來", "Empty. Drag an icon onto the tab name to put it here") : ""; names.Visibility = panel.tabs[cur].id == "new" && Of(cur).Any(delegate(Item x) { return !x.Folder && Store.Untitled(x.Name); }) ? Visibility.Visible : Visibility.Collapsed; if (panel.tabs[cur].id == Often.Tab && grid.Children.Count == 0) empty.Text = Lang.T("開過的程式和檔案會自動排在這裡", "What you open often shows up here");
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
      double x = h.TranslatePoint(new Point(0, 0), heads).X + (panel.tabs.Count > 4 ? 8 : 11), w = Math.Max(12, h.ActualWidth - (panel.tabs.Count > 4 ? 16 : 22));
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
    readonly ScaleTransform zoom = new ScaleTransform(1, 1); Point down; bool armed; static Cell picked; Action Rest;
    void Choose() { Cell was = picked; picked = this; if (was != null && was != this) was.Rest(); Rest(); }   // 點一下選起來，和桌面一樣
    static void Right(Item i, ShelfView shelf, Settings set) {
      List<Explorer.Extra> l = new List<Explorer.Extra>(); string now = Store.TabOf(i, set);
      foreach (Panel p in set.panels) foreach (Tab t in p.tabs) { string id = t.id; if (id == Often.Tab) continue; l.Add(new Explorer.Extra { Name = t.name, On = id == now, Group = Lang.T("放到分頁", "Put in tab"), Do = delegate { shelf.Pin(i.File, id); } }); }
      if (!i.Special) { string kg = Lang.T("加到一鍵開", "Open together"); foreach (string k0 in set.kits.Keys) { string k = k0; l.Add(new Explorer.Extra { Name = k, On = Kits.Has(set, k, i.Path), Group = kg, Do = delegate { Kits.Flip(set, k, i.Path); shelf.Changed(); } }); } l.Add(new Explorer.Extra { Name = Lang.T("新的一鍵開…", "New…"), Group = kg, Do = delegate { Explorer.Ask("", Lang.T("一鍵開的名稱（例如：做片），按 Enter", "Name, press Enter"), delegate(string n) { if (set.kits.ContainsKey(n)) return Lang.T("已經有同名的了", "That name is taken"); Kits.Flip(set, n, i.Path); shelf.Changed(); shelf.Say(Lang.T("做好了，在「常用」頁的最前面", "Done. It is first in Often")); return null; }); } }); }
      if (set.last.ContainsKey("apps") && set.last["apps"] == Often.Tab && !i.Special) l.Add(new Explorer.Extra { Name = Lang.T("從「常用」拿掉", "Remove from Often"), Do = delegate { Often.Drop(i.Path, shelf.Roots); shelf.Changed(); } });
      if (set.pinned.ContainsKey(i.File)) l.Add(new Explorer.Extra { Name = Lang.T("恢復自動分類", "Back to automatic"), Do = delegate { shelf.Unpin(i.File); } });
      if (!i.Special && !i.Folder && Pictures.Is(i.Path)) l.Add(new Explorer.Extra { Name = Lang.T("設成桌面圖", "Use as desktop picture"), Do = delegate { if (shelf.UsePicture != null) shelf.UsePicture(i.Path); } });
      if (!Explorer.Menu(i.Path, l, delegate { Open(i, shelf); }, i.Special ? (Action)null : delegate { Explorer.Rename(i, shelf, set); })) { ContextMenu c = Menu(i, shelf, set); c.IsOpen = true; }
    }
    public Cell(Item i, ShelfView shelf, Settings set, Color accent) {
      Width = Wd; Height = H; CornerRadius = new CornerRadius(12); Background = Brushes.Transparent; Padding = new Thickness(3, 6, 3, 0); Cursor = Cursors.Hand; ToolTip = i.Special ? i.Name : i.File; ToolTipService.SetInitialShowDelay(this, 700);
      Image im = new Image { Width = 46, Height = 46, RenderTransform = zoom, RenderTransformOrigin = new Point(.5, .6), HorizontalAlignment = HorizontalAlignment.Center, SnapsToDevicePixels = true };
      RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
      TextBlock t = Look.Text(i.Name, 12.5, "#F4F7FC", FontWeights.Normal);
      t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.LineHeight = 15.5; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.Height = 36; t.Margin = new Thickness(0, 3, 0, 0); t.HorizontalAlignment = HorizontalAlignment.Stretch;
      StackPanel s = new StackPanel(); s.Children.Add(im); s.Children.Add(t); Child = s;
      BitmapSource b; string key = i.Path; if (i.Kit != null && !cache.ContainsKey(key)) cache[key] = Kits.Icon(i);
      if (i.Kit != null) ToolTip = Lang.T("點兩下全部打開", "Double-click to open all");
      if (cache.TryGetValue(key, out b)) im.Source = b;
      else if (!shelf.Live) { b = Native.Icon(i.Path, 128, i.Picture); cache[key] = b; im.Source = b; }
      else IconQueue.Ask(i, delegate(BitmapSource r) { cache[key] = r; im.Source = r; });

      Rest = delegate { Background = IsMouseOver ? Look.A(accent, .2) : picked == this ? Look.A(accent, .3) : Brushes.Transparent; BorderBrush = picked == this ? Look.A(accent, .75) : Brushes.Transparent; }; BorderThickness = new Thickness(1); BorderBrush = Brushes.Transparent;
      MouseEnter += delegate { Rest(); Zoom(1.07); };
      MouseLeave += delegate { Rest(); Zoom(1); };
      MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) {
        down = e.GetPosition(null); armed = true; Zoom(.95); Choose();
        if (e.ClickCount == 2) { armed = false; Open(i, shelf); }
      };
      MouseLeftButtonUp += delegate { armed = false; Zoom(1.07); };
      MouseMove += delegate(object o, MouseEventArgs e) {
        if (!armed || e.LeftButton != MouseButtonState.Pressed) return;
        Vector v = e.GetPosition(null) - down;
        if (Math.Abs(v.X) < 6 && Math.Abs(v.Y) < 6) return;
        armed = false; DataObject d = new DataObject(); d.SetData("OhmDeskside", i.File);
        if (i.Kit != null) return; if (!i.Special) { System.Collections.Specialized.StringCollection c = new System.Collections.Specialized.StringCollection(); c.Add(i.Path); d.SetFileDropList(c); }
        try { DragDrop.DoDragDrop(this, d, DragDropEffects.Copy | DragDropEffects.Link | DragDropEffects.Move); } catch { }   // 和 Windows 桌面一樣：拖到哪裡就照那裡的規則
        Zoom(1); Rest();
      };
      // 別的檔案拖到這個圖示上
      AllowDrop = true; Func<DragEventArgs, string[]> got = delegate(DragEventArgs e) { string[] f = e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null; return f == null || f.Contains(i.Path, StringComparer.OrdinalIgnoreCase) ? null : f; }; uint say = 0; string asked = null;
      DragOver += delegate(object o, DragEventArgs e) { string[] f = got(e); if (f == null) { if (e.Data.GetDataPresent("OhmDeskside")) { e.Effects = DragDropEffects.None; e.Handled = true; } return; } string k = string.Join("|", f) + (int)e.KeyStates; if (k != asked) { asked = k; say = i.Kit != null ? 4 : Explorer.Give(i.Path, f, (int)e.KeyStates, false); } DragDropEffects can = (DragDropEffects)say & e.AllowedEffects; if (can == DragDropEffects.None && !e.Data.GetDataPresent("OhmDeskside")) return; e.Effects = can; e.Handled = true; if (can != DragDropEffects.None) { Background = Look.A(accent, .5); Zoom(1.12); } };
      DragLeave += delegate { asked = null; Rest(); Zoom(1); };
      Drop += delegate(object o, DragEventArgs e) { string[] f = got(e); Rest(); Zoom(1); if (f == null || say == 0) return; e.Handled = true; asked = null; if (i.Kit != null) { foreach (string x in f) if (!Kits.Has(set, i.Kit, x)) Kits.Flip(set, i.Kit, x); Dispatcher.BeginInvoke(new Action(shelf.Changed)); return; } int keys = (int)e.KeyStates; Dispatcher.BeginInvoke(new Action(delegate { Explorer.Give(i.Path, f, keys, true); })); };
      ContextMenuOpening += delegate(object o, ContextMenuEventArgs e) { Choose(); if (i.Kit != null) { ContextMenu = Kits.Menu(i, shelf, set); return; } if (shelf.Live) { e.Handled = true; Dispatcher.BeginInvoke(new Action(delegate { Right(i, shelf, set); })); } else ContextMenu = Menu(i, shelf, set); };
      ContextMenu = new ContextMenu();
    }
    void Zoom(double v) { zoom.BeginAnimation(ScaleTransform.ScaleXProperty, Look.To(v, 130)); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, Look.To(v, 130)); }
    public static void Open(Item i, ShelfView shelf) {
      if (i.Kit != null) { shelf.OpenKit(i.Kit); return; } shelf.Dispatcher.BeginInvoke(new Action(delegate { shelf.Used(i); }), DispatcherPriority.Background);
      Thread t = new Thread(delegate() {   // 開大程式要好幾秒，放背景，桌面不卡
        string bad = null;
        if (Explorer.Start(i.Path, i.Special)) return;   // 請檔案總管開，和點原本的桌面一樣；不行才自己開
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
      foreach (Panel p in set.panels) foreach (Tab t in p.tabs) { string id = t.id; if (id == Often.Tab) continue; c.Items.Add(M((id == now ? "●  " : "○  ") + t.name, delegate { shelf.Pin(i.File, id); })); }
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
