// OhmDeskside - 主程式：兩個貼在桌面的視窗、系統匣、熱鍵、離屏檢查圖
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

[assembly: AssemblyTitle("OhmDeskside")]
[assembly: AssemblyProduct("OhmDeskside")]
[assembly: AssemblyDescription("Files on the left, notes on the right, on your Windows desktop")]
[assembly: AssemblyCompany("Ohm AI Computer Studio")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace OhmDeskside {
  class DeskWindow : Window {
    readonly bool keys; public IntPtr Handle; public Action<int> Hot; public Action Lost, Woke;
    static readonly uint Reborn = Native.RegisterWindowMessage("TaskbarCreated");
    public DeskWindow(UIElement view, bool takesKeys) {
      keys = takesKeys; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
      WindowStartupLocation = WindowStartupLocation.Manual; Title = "OhmDeskside"; UseLayoutRounding = true; Content = view;
      TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
    }
    protected override void OnSourceInitialized(EventArgs e) {
      base.OnSourceInitialized(e); Handle = new WindowInteropHelper(this).Handle;
      long ex = Native.GetLong(Handle, -20).ToInt64() | 0x80; if (!keys) ex |= 0x08000000;
      Native.SetLong(Handle, -20, new IntPtr(ex));
      IntPtr shell = Native.GetShellWindow(); if (shell != IntPtr.Zero) Native.SetLong(Handle, -8, shell);   // 桌面當主人：按 Win+D 也還在
      HwndSource.FromHwnd(Handle).AddHook(Hook);
    }
    IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool done) {
      if (m == 0x46) {   // WM_WINDOWPOSCHANGING：永遠待在最底層，不會蓋到別的視窗
        Native.WINDOWPOS p = (Native.WINDOWPOS)System.Runtime.InteropServices.Marshal.PtrToStructure(l, typeof(Native.WINDOWPOS));
        if ((p.flags & 4) == 0) { p.after = new IntPtr(1); System.Runtime.InteropServices.Marshal.StructureToPtr(p, l, false); }
      }
      else if (m == 0x21 && !keys) { done = true; return new IntPtr(3); }   // 點它不搶鍵盤
      else if (m == 0x6 && Woke != null) Dispatcher.BeginInvoke(Woke);
      else if (m == 0x312 && Hot != null) Hot(w.ToInt32());
      else if ((m == 0x2 || (uint)m == Reborn) && Lost != null) Lost();   // 檔案總管重開了
      return IntPtr.Zero;
    }
    public void Place(int x, int y, double w, double h) {
      double s = Native.ScaleAt(x, y);
      Native.SetWindowPos(Handle, new IntPtr(1), x, y, (int)Math.Ceiling(w * s), (int)Math.Ceiling(h * s), 0x10);
    }
  }

  class Desk {
    public const double Edge = 24, Top = 22;
    public Settings Set; public Notes Data; public ShelfView Shelf; public NotesView Note; public SpeakerView Box; public WF.Screen Screen; public double Scale, K = 1; public Size Mon; public double Tall;
    public Desk(bool live) {
      Set = Store.LoadSettings(); Data = Store.LoadNotes(); Shelf = new ShelfView(Set); Note = new NotesView(Data, live); Box = new SpeakerView(Store.LoadSound(), live); Shelf.Live = live; Note.Live = live; Pick();
    }
    public void Pick() {
      WF.Screen[] all = WF.Screen.AllScreens; Screen = WF.Screen.PrimaryScreen;
      if (Set.screen == 1) foreach (WF.Screen s in all) if (!s.Primary) { Screen = s; break; }
      Scale = Native.ScaleAt(Screen.Bounds.X + 10, Screen.Bounds.Y + 10); Mon = new Size(Screen.Bounds.Width / Scale, Screen.Bounds.Height / Scale);
    }
    public void Arrange() {
      Shelf.LayoutTransform = Transform.Identity; Shelf.Measure(new Size(ShelfView.W, double.PositiveInfinity)); Tall = Shelf.DesiredSize.Height;
      double room = Screen.WorkingArea.Height / Scale - Top - 18, wide = Mon.Width - Edge * 3;
      K = Math.Min(1, Math.Min(room / Tall, wide / (ShelfView.W + NotesView.W))); ScaleTransform t = new ScaleTransform(K, K); t.Freeze();
      Shelf.LayoutTransform = t; Note.LayoutTransform = t; Note.Height = Tall; Box.LayoutTransform = t; Box.Height = SpeakerView.H; Box.Sheet.LayoutTransform = t;
    }
    public Point ShelfAt { get { return new Point((Screen.WorkingArea.X - Screen.Bounds.X) / Scale + Edge, (Screen.WorkingArea.Y - Screen.Bounds.Y) / Scale + Top); } }
    public Point NoteAt { get { return new Point((Screen.WorkingArea.Right - Screen.Bounds.X) / Scale - Edge - NotesView.W * K, ShelfAt.Y); } }
    // 喇叭：原位在左右中間、底邊和左邊收納對齊；搬過就記住（每個螢幕各記一個，用比例記，換解析度也不會跑掉）
    public Point BoxHome { get { double a = ShelfAt.X + ShelfView.W * K, b = NoteAt.X; return new Point(a + (b - a - SpeakerView.W * K) / 2, ShelfAt.Y + (Tall - SpeakerView.H) * K); } }
    public Rect Room { get { Point s = ShelfAt; return new Rect(s.X, s.Y, Math.Max(1, NoteAt.X + NotesView.W * K - s.X - SpeakerView.W * K), Math.Max(1, Screen.WorkingArea.Height / Scale - Top * 2 - SpeakerView.H * K)); } }
    string Side { get { return Screen.Primary ? "0" : "1"; } }
    static double In(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
    public Point BoxAt { get { string v; double x, y; if (Set.box != null && Set.box.TryGetValue(Side, out v)) { string[] p = v.Split(','); System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture; if (p.Length == 2 && double.TryParse(p[0], System.Globalization.NumberStyles.Float, c, out x) && double.TryParse(p[1], System.Globalization.NumberStyles.Float, c, out y)) { Rect r = Room; return new Point(r.X + In(x, 0, 1) * r.Width, r.Y + In(y, 0, 1) * r.Height); } } return BoxHome; } }
    public void MoveBox(Point p) {
      Rect r = Room; Point h = BoxHome; p.X = In(p.X, r.X, r.Right); p.Y = In(p.Y, r.Y, r.Bottom); if (Math.Abs(p.X - h.X) < 9) p.X = h.X; if (Math.Abs(p.Y - h.Y) < 9) p.Y = h.Y; if (Set.box == null) Set.box = new Dictionary<string, string>();
      if (p == h) Set.box.Remove(Side); else Set.box[Side] = ((p.X - r.X) / r.Width).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture) + "," + ((p.Y - r.Y) / r.Height).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
    }
    // 面板和 YouTube 小螢幕：先疊在喇叭上面，放不下就放下面，再不行放旁邊
    public Rect[] Around(params double[] tall) {
      Point b = BoxAt; double up = b.Y, w = SpeakerView.W * K, gap = 12 * K, down = b.Y + SpeakerView.H * K, end = Room.Bottom + SpeakerView.H * K; int side = 0; Rect[] o = new Rect[tall.Length];
      for (int i = 0; i < tall.Length; i++) { double h = tall[i] * K; if (h <= 0) continue; if (up - gap - h >= ShelfAt.Y - 1) { up -= gap + h; o[i] = new Rect(b.X, up, w, h); } else if (down + gap + h <= end + 1) { o[i] = new Rect(b.X, down + gap, w, h); down += gap + h; } else { bool right = b.X + w * 2 + gap <= Mon.Width - 8; if (side++ > 0 && b.X - gap - w >= 8) right = !right; o[i] = new Rect(right ? b.X + w + gap : b.X - w - gap, In(b.Y + SpeakerView.H * K - h, ShelfAt.Y, end - h), w, h); } }
      return o;
    }
    public Rect Sheet { get { return Around(SpeakerView.PanelH)[0]; } }
    public Rect Video { get { return Around(Box.Open ? SpeakerView.PanelH : 0, SpeakerView.W * 9 / 16)[1]; } }
    public void Paint(Backdrop b) { if (Box.Open) Box.Paint(b, Sheet.TopLeft, Mon, K); Shelf.Paint(b, ShelfAt, Mon, K); Note.Paint(b, NoteAt, Mon, K); }
  }

  class Program {
    static Desk desk; static DeskWindow left, right, mid, pan; static DeskWindow[] All { get { return new[] { left, right, mid, pan }; } } static TubeBox tube; static RingWindow ringing; static WF.NotifyIcon tray; static Application app; static bool shown = true, quitting; static readonly List<FileSystemWatcher> eyes = new List<FileSystemWatcher>();
    static DispatcherTimer again; static string wall; static int today;

    static string Arg(string[] a, string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static int tick = Environment.TickCount;
    static void Slow(string s) { int n = Environment.TickCount; if (n - tick > 700) Log("slow " + s + " " + (n - tick) + " ms"); tick = n; }   // 只有慢的時候才記
    static void Log(string s) { try { File.AppendAllText(Path.Combine(Store.Dir, "deskside.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n"); } catch { } }

    [STAThread] static int Main(string[] a) {
      Store.Dir = Arg(a, "--data") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OhmDeskside");
      string lang = Arg(a, "--lang"); if (lang != null) Lang.Zh = lang.StartsWith("zh");
      try { Directory.CreateDirectory(Store.Dir); } catch { }
      if (a.Contains("--restore")) { Native.ShowDesktopIcons(true); return 0; }
      if (!a.Contains("--hw")) RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;   // 畫面小、少動，不佔顯示卡，記憶體也省很多
      if (a.Contains("--selftest")) return Test.Run(Arg(a, "--selftest"));
      try { System.Runtime.ProfileOptimization.SetProfileRoot(Store.Dir); System.Runtime.ProfileOptimization.StartProfile("start.prof"); } catch { }   // 記住開啟過程，下次開更快
      app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
      if (a.Contains("--shot")) return Shot(a);
      if (a.Contains("--soundtest")) return SoundTest.Run(Arg(a, "--soundtest"), Arg(a, "--tube"), Arg(a, "--mv"));
      if (a.Contains("--bench")) return UiTest.Bench(Arg(a, "--bench"));
      if (a.Contains("--uitest")) return UiTest.Run(Arg(a, "--uitest"));
      bool mine; Mutex one = new Mutex(true, "OhmDeskside.One", out mine);
      EventWaitHandle bell = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Switch"), bye = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Quit"), tog = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Toggle"), again1 = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Show");
      if (!mine) { if (a.Contains("--quit")) bye.Set(); else if (a.Contains("--switch")) bell.Set(); else if (a.Contains("--toggle")) tog.Set(); else again1.Set(); return 0; }
      if (a.Contains("--quit")) return 0;
      ThreadPool.RegisterWaitForSingleObject(bell, delegate { app.Dispatcher.BeginInvoke(new Action(Switch)); }, null, -1, false);
      ThreadPool.RegisterWaitForSingleObject(tog, delegate { app.Dispatcher.BeginInvoke(new Action(Toggle)); }, null, -1, false);
      ThreadPool.RegisterWaitForSingleObject(again1, delegate { app.Dispatcher.BeginInvoke(new Action(delegate { if (!shown) Toggle(); })); }, null, -1, false);
      ThreadPool.RegisterWaitForSingleObject(bye, delegate { app.Dispatcher.BeginInvoke(new Action(Quit)); }, null, -1, false);
      AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log("" + e.ExceptionObject); Native.ShowDesktopIcons(true); };
      app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Log("" + e.Exception); e.Handled = true; };
      app.SessionEnding += delegate { if (desk != null) desk.Note.Flush(); };
      for (int n = 0; n < 120 && Native.GetShellWindow() == IntPtr.Zero; n++) Thread.Sleep(250);   // 剛開機，桌面還沒好就等一下
      desk = new Desk(true); Slow("load"); System.Drawing.Rectangle first = desk.Screen.Bounds;
      Thread early = new Thread(delegate() { try { Behind(first); } catch { } }); early.SetApartmentState(ApartmentState.STA); early.IsBackground = true; early.Start();
      Open(); Slow("open"); Tray(); Slow("tray"); Watch(); Slow("watch"); string pl = Arg(a, "--play"); if (pl != null) { if (Hear.TubeId(pl) != null) desk.Box.AddTube(pl); else desk.Box.AddFiles(new[] { pl }); desk.Box.Radio.Play(desk.Box.Data.tracks.LastOrDefault()); }
      Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate { app.Dispatcher.BeginInvoke(new Action(Later)); };
      Microsoft.Win32.SystemEvents.UserPreferenceChanged += delegate(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e) { if (e.Category == Microsoft.Win32.UserPreferenceCategory.Desktop || e.Category == Microsoft.Win32.UserPreferenceCategory.General) app.Dispatcher.BeginInvoke(new Action(CheckWall)); };
      DispatcherTimer slow = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; slow.Tick += delegate { if (today != DateTime.Now.DayOfYear) { today = DateTime.Now.DayOfYear; desk.Note.Today(DateTime.Now); } CheckWall(); }; slow.Start(); today = DateTime.Now.DayOfYear;
      DispatcherTimer tidy = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; tidy.Tick += delegate { tidy.Stop(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }; tidy.Start();
      Log("start " + (int)(DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalMilliseconds + " ms"); app.Run(); GC.KeepAlive(one); return 0;
    }

    static void Open() {
      left = new DeskWindow(desk.Shelf, false); right = new DeskWindow(desk.Note, true); mid = new DeskWindow(desk.Box, true); pan = new DeskWindow(desk.Box.Sheet, true); mid.Woke = pan.Woke = Low; Sound();
      desk.Shelf.SwitchScreen = Switch; desk.Shelf.HideAll = Toggle; desk.Shelf.Picture = Gallery; desk.Shelf.UsePicture = delegate(string f) { Gallery(); gallery.Take(f); };
      desk.Shelf.Load(Store.Scan(Store.Roots())); desk.Arrange();
      foreach (DeskWindow w in All) { w.Left = -32000; w.Top = -32000; w.Width = 10; w.Height = 10; w.Opacity = 0; w.Show(); w.Lost = Lost; }
      if (!Native.RegisterHotKey(left.Handle, 1, 0x4003, 0x44)) Log("hotkey taken"); left.Hot = delegate { Toggle(); };
      Put(); HideIcons();
      if (!desk.Box.Open) pan.Hide(); foreach (DeskWindow w in All) w.BeginAnimation(UIElement.OpacityProperty, Look.To(1, 260));
    }
    static void HideIcons() {   // 剛開機時桌面圖示會晚一點才出現，連看 15 秒
      if (!desk.Set.hideIcons) return; Native.ShowDesktopIcons(false); int n = 0;
      DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += delegate { if (++n > 15 || quitting || !desk.Set.hideIcons) { t.Stop(); return; } if (Native.DesktopIconsShown()) Native.ShowDesktopIcons(false); }; t.Start();
    }
    static readonly object gate = new object(); static Backdrop behind; static string behindKey;
    static Backdrop Behind(System.Drawing.Rectangle m) {   // 桌布和螢幕沒變就不重算
      lock (gate) { string k = m + "|" + Stamp(Native.WallpaperFor(m)); if (behind == null || k != behindKey) { behind = Backdrop.For(m); behindKey = k; } return behind; }
    }
    static void Put() {
      desk.Pick(); desk.Arrange();
      for (int n = 0; n < 2; n++) {   // 第二次是跨螢幕、縮放比例換過之後
        System.Drawing.Rectangle m = desk.Screen.Bounds; Point l = desk.ShelfAt, r = desk.NoteAt; double s = desk.Scale;
        left.Place(m.X + (int)(l.X * s), m.Y + (int)(l.Y * s), ShelfView.W * desk.K, desk.Tall * desk.K);
        right.Place(m.X + (int)(r.X * s), m.Y + (int)(r.Y * s), NotesView.W * desk.K, desk.Tall * desk.K);
        PlaceBox();
        app.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.Loaded);
      }
      Low(); PlaceTube();
      Backdrop b = Behind(desk.Screen.Bounds); wall = Stamp(b.Source); desk.Paint(b);
    }
    static void At(DeskWindow w, Rect r) { double s = desk.Scale; w.Place(desk.Screen.Bounds.X + (int)Math.Round(r.X * s), desk.Screen.Bounds.Y + (int)Math.Round(r.Y * s), r.Width, r.Height); }
    static void PlaceBox() { Point p = desk.BoxAt; At(mid, new Rect(p.X, p.Y, SpeakerView.W * desk.K, SpeakerView.H * desk.K)); if (desk.Box.Open) At(pan, desk.Sheet); }
    static void Low() { if (quitting || left == null) return; foreach (DeskWindow w in new[] { left, right }) Native.SetWindowPos(w.Handle, new IntPtr(1), 0, 0, 0, 0, 0x13); }   // 喇叭疊在左右兩塊上面
    static System.Drawing.Point grab; static Point grabBox; static bool dragged;
    static void DragBox(string k) {
      if (k == "start") { grab = WF.Cursor.Position; grabBox = desk.BoxAt; dragged = false; return; } if (k == "home") { desk.MoveBox(desk.BoxHome); Store.Save(desk.Set); }
      if (k == "move") { System.Drawing.Point c = WF.Cursor.Position; if (!dragged && Math.Abs(c.X - grab.X) + Math.Abs(c.Y - grab.Y) < 6) return; dragged = true; desk.MoveBox(new Point(grabBox.X + (c.X - grab.X) / desk.Scale, grabBox.Y + (c.Y - grab.Y) / desk.Scale)); }
      if (k == "end") { if (dragged) Store.Save(desk.Set); return; }
      PlaceBox(); PlaceTube(); if (desk.Box.Open) desk.Box.Paint(Behind(desk.Screen.Bounds), desk.Sheet.TopLeft, desk.Mon, desk.K);
    }
    // ---- 換桌面圖 ----
    static GalleryView gallery; static Window galleryWin;
    static void Gallery() {
      if (galleryWin != null) { galleryWin.Activate(); return; }
      gallery = new GalleryView(desk.Screen.Bounds.Width, desk.Screen.Bounds.Height, Native.WallpaperFor(desk.Screen.Bounds), true);
      gallery.Use = Use; gallery.Back = Back; double s = desk.Scale; System.Drawing.Rectangle m = desk.Screen.WorkingArea;
      Window w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Title = Lang.T("換桌面圖", "Desktop picture"), SizeToContent = SizeToContent.WidthAndHeight, UseLayoutRounding = true, Content = gallery, WindowStartupLocation = WindowStartupLocation.Manual, Left = m.Left / s + 40, Top = m.Top / s + 40 };
      galleryWin = w; gallery.Close = delegate { w.Close(); }; bool closing = false; w.Closing += delegate { closing = true; }; w.Closed += delegate { galleryWin = null; };
      w.PreviewKeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };
      w.Deactivated += delegate { if (!closing && !gallery.Asking) w.Close(); };
      w.ContentRendered += delegate { IntPtr h = new WindowInteropHelper(w).Handle; int pw = (int)(w.ActualWidth * s), ph = (int)(w.ActualHeight * s); Native.SetWindowPos(h, IntPtr.Zero, m.Left + (m.Width - pw) / 2, m.Top + Math.Max(0, (m.Height - ph) / 2), 0, 0, 0x15); };
      w.Show(); w.Activate();
    }
    static string Use(string file, bool all) {
      try {
        Pictures.KeepOriginal(WF.Screen.AllScreens.Select(delegate(WF.Screen x) { return x.Bounds; }).ToArray());
        foreach (WF.Screen x in all ? WF.Screen.AllScreens : new[] { desk.Screen }) Native.SetWallpaper(x.Bounds, file);
        Put(); return null;
      } catch (Exception e) { Log("wallpaper " + e); return Lang.T("沒有換成功：", "Could not change it: ") + e.Message; }
    }
    static string Back() {
      try { int n = 0; foreach (WF.Screen x in WF.Screen.AllScreens) { string f = Pictures.OriginalFor(x.Bounds); if (f != null) { Native.SetWallpaper(x.Bounds, f); n++; } } if (n == 0) return Lang.T("還沒換過，現在就是原來的圖", "Nothing to restore yet"); Put(); return null; }
      catch (Exception e) { return e.Message; }
    }
    // ---- 喇叭：YouTube 小螢幕、鬧鐘小窗 ----
    static void Sound() {
      Radio r = desk.Box.Radio; desk.Box.Drag = DragBox; desk.Box.Moved = delegate { if (desk.Box.Open) { desk.Box.Paint(Behind(desk.Screen.Bounds), desk.Sheet.TopLeft, desk.Mon, desk.K); PlaceBox(); pan.Show(); PlaceBox(); Low(); } else pan.Hide(); PlaceTube(); };
      r.OpenTube = delegate(Track t) { if (tube == null) { try { tube = new TubeBox(t.tube ?? t.path, r); } catch (Exception e) { Log("youtube " + e.Message); r.Stop(); desk.Box.Tell(t.Film() ? Lang.T("改用電腦的播放器", "Opened in your player") : Lang.T("改用瀏覽器播放", "Opened in the browser"), 5); System.Diagnostics.Process.Start(t.Film() ? t.path : "https://www.youtube.com/watch?v=" + t.tube); return; } tube.Resized = PlaceTube; tube.Trouble = delegate(string s) { Log("youtube " + s); desk.Box.Tell(s, 8); }; } else tube.Load(t.tube ?? t.path); PlaceTube(); };
      r.Tube = delegate(string k, double v) { if (tube == null) return; if (k == "close") { tube.Bye(); tube = null; } else tube.Do(k, v); };
      desk.Box.Rang = delegate(Alarm a) { if (!shown) Toggle(); if (ringing != null) ringing.Close(); ringing = new RingWindow(desk.Box, a); ringing.Show(); }; desk.Box.RingOver = delegate { if (ringing != null) { ringing.Close(); ringing = null; } };
    }
    static void PlaceTube() {
      if (tube == null) return; double s = desk.Scale; Rect r = desk.Video;
      tube.Place(desk.Screen.Bounds.X + (int)(r.X * s), desk.Screen.Bounds.Y + (int)(r.Y * s), (int)(r.Width * s), (int)(r.Height * s), desk.Screen.Bounds, shown);
    }
    static string Stamp(string f) { try { return f == null ? "" : f + File.GetLastWriteTimeUtc(f).Ticks; } catch { return ""; } }
    static void CheckWall() { if (desk != null && left != null && Stamp(Native.WallpaperFor(desk.Screen.Bounds)) != wall) Put(); }
    static void Switch() {
      if (quitting) return;
      if (WF.Screen.AllScreens.Length < 2) { desk.Shelf.Say(Lang.T("只接了一個螢幕", "Only one screen is connected")); return; }
      desk.Set.screen = desk.Screen.Primary ? 1 : 0; Store.Save(desk.Set); if (!shown) Toggle(); Put();
    }
    static void Toggle() { if (quitting) return; tick = Environment.TickCount; shown = !shown; foreach (DeskWindow w in All) { if (shown && (w != pan || desk.Box.Open)) w.Show(); else w.Hide(); } if (shown) Put(); else PlaceTube(); Slow("toggle"); }
    static void Later() { if (again == null) { again = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; again.Tick += delegate { again.Stop(); Put(); }; } again.Stop(); again.Start(); }
    static void Lost() {   // 檔案總管重開時，桌面上的視窗會一起被收掉，等它回來再貼回去
      if (quitting) return; quitting = true; bool was = shown; desk.Note.Flush(); desk.Box.Bye(); if (ringing != null) { ringing.Close(); ringing = null; }
      DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { if (Native.GetShellWindow() == IntPtr.Zero) return; t.Stop(); Log("shell came back"); desk.Note.Bye(); foreach (DeskWindow w in All) { w.Lost = null; w.Woke = null; w.Content = null; try { w.Close(); } catch { } } quitting = false; shown = true; desk = new Desk(true); Open(); if (!was) Toggle(); }; t.Start();
    }
    static void Quit() { quitting = true; desk.Note.Flush(); desk.Note.Bye(); desk.Box.Bye(); Native.ShowDesktopIcons(true); tray.Visible = false; tray.Dispose(); Log("quit"); app.Shutdown(); }

    static void Watch() {
      DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; t.Tick += delegate { t.Stop(); desk.Shelf.Load(Store.Scan(Store.Roots())); };
      Action poke = delegate { app.Dispatcher.BeginInvoke(new Action(delegate { t.Stop(); t.Start(); })); };
      foreach (string r in Store.Roots()) try { FileSystemWatcher w = new FileSystemWatcher(r); w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName; w.Created += delegate(object o, FileSystemEventArgs e) { app.Dispatcher.BeginInvoke(new Action(delegate { Cell.Forget(e.FullPath); })); poke(); }; w.Deleted += delegate { poke(); }; w.Renamed += delegate { poke(); }; w.EnableRaisingEvents = true; eyes.Add(w); } catch (Exception e) { Log("watch " + e.Message); }
    }

    // ---- 系統匣 ----
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static bool AutoOn { get { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("OhmDeskside") != null; } set { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("OhmDeskside", "\"" + Assembly.GetExecutingAssembly().Location + "\""); else k.DeleteValue("OhmDeskside", false); } }
    static void Tray() {
      tray = new WF.NotifyIcon { Text = Lang.T("歐姆桌邊", "OhmDeskside"), Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location), Visible = true };
      WF.ContextMenuStrip m = new WF.ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true };
      m.Items.Add(Lang.T("顯示／收起　Ctrl+Alt+D", "Show / hide   Ctrl+Alt+D"), null, delegate { Toggle(); });
      m.Items.Add(Lang.T("搬到另一個螢幕", "Move to the other screen"), null, delegate { Switch(); });
      m.Items.Add(Lang.T("喇叭：播放／暫停", "Speaker: play / pause"), null, delegate { desk.Box.Radio.Toggle(); });
      m.Items.Add(Lang.T("換桌面圖", "Change the desktop picture"), null, delegate { Gallery(); });
      WF.ToolStripMenuItem h = new WF.ToolStripMenuItem(Lang.T("藏起 Windows 原本的桌面圖示", "Hide the Windows desktop icons")), s = new WF.ToolStripMenuItem(Lang.T("開機時自動開啟", "Start with Windows"));
      h.Click += delegate { desk.Set.hideIcons = !desk.Set.hideIcons; Store.Save(desk.Set); Native.ShowDesktopIcons(!desk.Set.hideIcons); }; s.Click += delegate { AutoOn = !AutoOn; };
      m.Items.Add(h); m.Items.Add(s); m.Items.Add(new WF.ToolStripSeparator()); m.Items.Add(Lang.T("結束（桌面圖示會回來）", "Quit (desktop icons come back)"), null, delegate { Quit(); });
      m.Opening += delegate { h.Checked = desk.Set.hideIcons; s.Checked = AutoOn; };
      tray.ContextMenuStrip = m; tray.MouseClick += delegate(object o, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) Toggle(); };
    }

    // ---- 不開視窗，直接畫成圖片檢查 ----
    static int Shot(string[] a) {
      Native.Pretend = Arg(a, "--wall"); desk = new Desk(false); string bx = Arg(a, "--box"); desk.Set.box = bx == null ? null : new Dictionary<string, string> { { "0", bx }, { "1", bx } }; if (a.Contains("--second")) { desk.Set.screen = 1; desk.Pick(); }
      string tab = Arg(a, "--tabs"); if (tab != null) { string[] t = tab.Split(','); desk.Set.last = new Dictionary<string, string>(); for (int i = 0; i < t.Length && i < desk.Set.panels.Count; i++) desk.Set.last[desk.Set.panels[i].id] = t[i]; desk.Shelf = new ShelfView(desk.Set); }
      string root = Arg(a, "--root"); desk.Shelf.Load(Store.Scan(root == null ? Store.Roots() : new[] { root })); desk.Arrange();
      Canvas c = new Canvas { Width = desk.Mon.Width, Height = desk.Mon.Height, UseLayoutRounding = true }; Backdrop b = Backdrop.For(desk.Screen.Bounds);
      if (b.Source != null) { Image w = new Image { Width = c.Width, Height = c.Height, Stretch = Stretch.UniformToFill, Source = new BitmapImage(new Uri(b.Source)) }; Border clip = new Border { Width = c.Width, Height = c.Height, ClipToBounds = true, Child = w }; c.Children.Add(clip); }
      Canvas.SetLeft(desk.Shelf, desk.ShelfAt.X); Canvas.SetTop(desk.Shelf, desk.ShelfAt.Y); Canvas.SetLeft(desk.Note, desk.NoteAt.X); Canvas.SetTop(desk.Note, desk.NoteAt.Y); if (a.Contains("--plain")) {   // 說明圖用：同一批檔案，沒整理的樣子
        WrapPanel g = new WrapPanel { Orientation = Orientation.Vertical, Height = c.Height - 50 }; g.Resources.MergedDictionaries.Add(Look.Res()); foreach (Item i in desk.Shelf.Items) g.Children.Add(new Cell(i, desk.Shelf, desk.Set, Colors.White) { Margin = new Thickness(4, 6, 4, 6) }); Canvas.SetLeft(g, 14); Canvas.SetTop(g, 14); c.Children.Add(g);
      } else { c.Children.Add(desk.Shelf); c.Children.Add(desk.Note); Canvas.SetLeft(desk.Box, desk.BoxAt.X); Canvas.SetTop(desk.Box, desk.BoxAt.Y); c.Children.Add(desk.Box); desk.Note.Sky.Now(); string vd = Arg(a, "--video"); if (vd != null) { desk.Box.Radio.Now = new Track { tube = "x" }; desk.Box.Radio.Title = Lang.T("歐姆 AI 電腦工作室", "Ohm AI Computer Studio"); desk.Box.Radio.Playing = true; } if (a.Contains("--place")) desk.Note.Sky.Pick(true); if (a.Contains("--ring")) desk.Box.Ringing = new Alarm(); DateTime at; string cl = Arg(a, "--clock"); desk.Box.Face(cl != null && DateTime.TryParse(cl, out at) ? at : DateTime.Now); string pn = Arg(a, "--panel"); if (pn == "music") desk.Box.Toggle(0); else if (pn == "alarm") desk.Box.Toggle(1); else if (pn == "edit") { desk.Box.Toggle(1); desk.Box.New(); } if (desk.Box.Open) { c.Children.Add(desk.Box.Sheet); Canvas.SetLeft(desk.Box.Sheet, desk.Sheet.X); Canvas.SetTop(desk.Box.Sheet, desk.Sheet.Y); } if (vd != null) { Rect vr = desk.Video; Image vi = new Image { Source = new BitmapImage(new Uri(vd)), Width = vr.Width, Height = vr.Height, Stretch = Stretch.UniformToFill, Clip = new RectangleGeometry(new Rect(0, 0, vr.Width, vr.Height), 8, 8) }; Canvas.SetLeft(vi, vr.X); Canvas.SetTop(vi, vr.Y); c.Children.Add(vi); } }
      if (a.Contains("--gallery")) { GalleryView g = new GalleryView(desk.Screen.Bounds.Width, desk.Screen.Bounds.Height, null, false); g.Measure(new Size(2000, 2000)); Canvas.SetLeft(g, (c.Width - g.DesiredSize.Width) / 2); Canvas.SetTop(g, (c.Height - g.DesiredSize.Height) / 2); c.Children.Add(g); }
      Size z = new Size(c.Width, c.Height); c.Measure(z); c.Arrange(new Rect(z)); c.UpdateLayout(); if (!a.Contains("--plain")) desk.Paint(b); c.UpdateLayout();
      app.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
      double q = Math.Min(desk.Scale, 2); RenderTargetBitmap r = new RenderTargetBitmap((int)(z.Width * q), (int)(z.Height * q), 96 * q, 96 * q, PixelFormats.Pbgra32); r.Render(c);
      PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (FileStream f = File.Create(Arg(a, "--shot"))) p.Save(f);
      return 0;
    }
  }
}
