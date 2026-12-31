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
[assembly: AssemblyVersion("1.11.1.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace OhmDeskside {
  class DeskWindow : Window {
    readonly bool keys; public bool Front; public IntPtr Handle; public Action<int> Hot; public Action Lost, Woke;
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
      if (m == 0x46 && !Front) {   // WM_WINDOWPOSCHANGING：永遠待在最底層，不會蓋到別的視窗
        Native.WINDOWPOS p = (Native.WINDOWPOS)System.Runtime.InteropServices.Marshal.PtrToStructure(l, typeof(Native.WINDOWPOS));
        if ((p.flags & 4) == 0) { p.after = new IntPtr(1); System.Runtime.InteropServices.Marshal.StructureToPtr(p, l, false); }
      }
      else if (m == 0x21 && !keys) { done = true; return new IntPtr(3); }   // 點它不搶鍵盤
      else if (m == 0x6 && Woke != null) Dispatcher.BeginInvoke(Woke);
      else if (m == 0x312 && Hot != null) Hot(w.ToInt32());
      else if ((m == 0x2 || (uint)m == Reborn) && Lost != null) Lost();   // 檔案總管重開了
      return IntPtr.Zero;
    }
    // 叫到最前面：桌面當主人的視窗升不上去，所以先脫離桌面；收回時再認回去、沉到最底
    public void Raise(bool on) {
      if (on) { Front = true; Native.SetLong(Handle, -8, IntPtr.Zero); Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); return; }
      Native.SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, 0x13); Front = false; IntPtr shell = Native.GetShellWindow(); if (shell != IntPtr.Zero) Native.SetLong(Handle, -8, shell); Native.SetWindowPos(Handle, new IntPtr(1), 0, 0, 0, 0, 0x13);
    }
    public void Place(int x, int y, double w, double h) {
      double s = Native.ScaleAt(x, y);
      Native.SetWindowPos(Handle, new IntPtr(Front ? -1 : 1), x, y, (int)Math.Ceiling(w * s), (int)Math.Ceiling(h * s), 0x10);
    }
  }

  class Desk {
    public const double Edge = 24, Top = 22;
    public Settings Set; public Notes Data; public ShelfView Shelf; public NotesView Note; public SpeakerView Box; public WF.Screen Screen; public double Scale, K = 1; public Size Mon; public double Tall, NoteTall;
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
      Shelf.LayoutTransform = t; Note.LayoutTransform = t; NoteTall = Math.Max(Tall, room / K); Note.Height = NoteTall; Box.LayoutTransform = t; Box.Height = Box.Ht; Box.Sheet.LayoutTransform = t;
    }
    // ---- 每一塊的位置：原位＋搬過就用搬過的（每個螢幕各記一個，用比例記，換解析度也不會跑掉） ----
    double WX { get { return (Screen.WorkingArea.X - Screen.Bounds.X) / Scale; } } double WY { get { return (Screen.WorkingArea.Y - Screen.Bounds.Y) / Scale; } } double WW { get { return Screen.WorkingArea.Width / Scale; } } double WH { get { return Screen.WorkingArea.Height / Scale; } }
    public Point HomeL { get { return new Point(WX + Edge, WY + Top); } }
    public Point HomeR { get { return new Point(WX + WW - Edge - NotesView.W * K, HomeL.Y); } }
    public Point ShelfAt { get { return Spot("L", HomeL, Free(ShelfView.W * K)); } }
    public Point NoteAt { get { return Spot("R", HomeR, Free(NotesView.W * K)); } }
    Rect Free(double w) { return new Rect(WX + 8, WY + 8, Math.Max(1, WW - 16 - w), Math.Max(1, WH - 8 - 120 * K)); }   // 左右兩塊很高，可以往下拉，但標題一定留在畫面裡
    public Rect Work { get { return new Rect(WX, WY, WW, WH); } }
    string Side { get { return Screen.Primary ? "0" : "1"; } }
    static double In(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    bool Kept(string key, out double x, out double y) { x = y = 0; string v; if (Set.box == null || !Set.box.TryGetValue(key, out v)) return false; string[] p = v.Split(','); return p.Length >= 2 && double.TryParse(p[0], System.Globalization.NumberStyles.Float, Inv, out x) && double.TryParse(p[1], System.Globalization.NumberStyles.Float, Inv, out y); }
    Point Spot(string k, Point home, Rect r) { double x, y; return Kept(k + Side, out x, out y) ? new Point(r.X + In(x, 0, 1) * r.Width, r.Y + In(y, 0, 1) * r.Height) : home; }
    void Keep(string k, Point p, Point h, Rect r) {
      p.X = In(p.X, r.X, r.Right); p.Y = In(p.Y, r.Y, r.Bottom); if (Math.Abs(p.X - h.X) < 9) p.X = h.X; if (Math.Abs(p.Y - h.Y) < 9) p.Y = h.Y; if (Set.box == null) Set.box = new Dictionary<string, string>();
      if (Math.Abs(p.X - h.X) + Math.Abs(p.Y - h.Y) < .01) Set.box.Remove(k + Side); else Set.box[k + Side] = ((p.X - r.X) / r.Width).ToString("0.#####", Inv) + "," + ((p.Y - r.Y) / r.Height).ToString("0.#####", Inv);
    }
    public Point Where(string k) { return k == "L" ? ShelfAt : k == "R" ? NoteAt : k == "V" ? Video.TopLeft : BoxAt; }
    public void Move(string k, Point p) { if (k == "L") Keep(k, p, HomeL, Free(ShelfView.W * K)); else if (k == "R") Keep(k, p, HomeR, Free(NotesView.W * K)); else if (k == "V") { Rect r = Video; Keep(k, p, Auto.TopLeft, new Rect(WX, WY, Math.Max(1, WW - r.Width), Math.Max(1, WH - r.Height))); if (Set.box.ContainsKey("V" + Side)) Set.box["V" + Side] += "," + (r.Width / K).ToString("0.##", Inv) + "," + Box.Data.size; } else MoveBox(p); }
    public void Reset(string k) { if (Set.box != null) Set.box.Remove((k == "S" ? "" : k) + Side); }
    // 喇叭：原位在左右中間、底邊和左邊收納對齊
    public Point BoxHome { get { double a = HomeL.X + ShelfView.W * K, b = HomeR.X; return new Point(a + (b - a - Box.Wd * K) / 2, HomeL.Y + (Tall - Box.Ht) * K); } }
    public Rect Room { get { Point s = HomeL; return new Rect(s.X, s.Y, Math.Max(1, HomeR.X + NotesView.W * K - s.X - Box.Wd * K), Math.Max(1, WH - Top * 2 - Box.Ht * K)); } }
    public Point BoxAt { get { return Spot("", BoxHome, Room); } }
    public void MoveBox(Point p) { Keep("", p, BoxHome, Room); }
    // 面板和 YouTube 小螢幕：先疊在喇叭上面，放不下就放下面，再不行放旁邊
    public Rect[] Around(params double[] tall) { bool ok; return Around(tall, tall.Select(delegate(double t) { return SpeakerView.W; }).ToArray(), out ok); }
    public Rect[] Around(double[] tall, double[] wide, out bool ok) {
      ok = true; Point b = BoxAt; double up = b.Y, sw = Box.Wd * K, gap = 12 * K, down = b.Y + Box.Ht * K, end = Room.Bottom + Box.Ht * K; int side = 0; Rect[] o = new Rect[tall.Length];
      for (int i = 0; i < tall.Length; i++) { double h = tall[i] * K, w = wide[i] * K, x = In(b.X + (sw - w) / 2, 8, Mon.Width - 8 - w); if (h <= 0) continue; if (up - gap - h >= HomeL.Y - 1) { up -= gap + h; o[i] = new Rect(x, up, w, h); } else if (down + gap + h <= end + 1) { o[i] = new Rect(x, down + gap, w, h); down += gap + h; } else { ok = false; bool right = b.X + sw + w + gap <= Mon.Width - 8; if (side++ > 0 && b.X - gap - w >= 8) right = !right; o[i] = new Rect(right ? b.X + sw + gap : b.X - w - gap, In(b.Y + Box.Ht * K - h, HomeL.Y, end - h), w, h); } }
      return o;
    }
    public Rect Sheet { get { return Around(SpeakerView.PanelH)[0]; } }
    // 影片：中＝左右兩塊中間剛好放滿，大＝再大一半；放不下就自動縮一級
    // 自己拖過影片視窗，就待在拖到的地方，大小照設定
    public Rect Video { get { double x, y; if (!Kept("V" + Side, out x, out y)) return Auto; double w = Box.Data.size == 1 ? Math.Max(Mid * 1.5, 840) : Box.Data.size == 2 ? SpeakerView.W : Mid; string[] q = Set.box["V" + Side].Split(','); double was; if (q.Length == 4 && q[3] == Box.Data.size.ToString() && double.TryParse(q[2], System.Globalization.NumberStyles.Float, Inv, out was)) w = was;   /* 拖的當下多大就維持多大；之後按「影片：大中小」才換 */ w = Math.Min(w * K, Math.Min(WW - 16, (WH - 16) * 16 / 9)); double h = w * 9 / 16; return new Rect(WX + In(x, 0, 1) * (WW - w), WY + In(y, 0, 1) * (WH - h), w, h); } }
    double Mid { get { return Math.Max(SpeakerView.W, Math.Min(760, (HomeR.X - HomeL.X - ShelfView.W * K) / K - 24)); } }
    Rect Auto { get {
      double gap = (HomeR.X - HomeL.X - ShelfView.W * K) / K - 24, mid = Math.Max(SpeakerView.W, Math.Min(760, gap)), big = Math.Max(mid * 1.5, 840); double[] want = Box.Data.size == 1 ? new[] { big, mid, SpeakerView.W } : Box.Data.size == 2 ? new[] { SpeakerView.W } : new[] { mid, SpeakerView.W }; double p = Box.Open ? SpeakerView.PanelH : 0; Rect r = new Rect();
      foreach (double v in want) { bool ok; r = Around(new[] { p, v * 9 / 16 }, new[] { SpeakerView.W, v }, out ok)[1]; if (ok) return r; } return r;
    } }
    public void Paint(Backdrop b) { if (Box.Open) Box.Paint(b, Sheet.TopLeft, Mon, K); Shelf.Paint(b, ShelfAt, Mon, K); Note.Paint(b, NoteAt, Mon, K); }
  }

  class Program {
    static Desk desk; static DeskWindow left, right, mid, pan, side; static EdgeView edge; static DeskWindow[] All { get { return new[] { left, right, mid, pan, side }; } } static TubeBox tube; static RingWindow ringing; static WF.NotifyIcon tray; static Application app; static bool shown = true, quitting; static readonly List<FileSystemWatcher> eyes = new List<FileSystemWatcher>();
    static DispatcherTimer again; static string wall; static int today;

    static string Arg(string[] a, string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static int tick = Environment.TickCount;
    static void Slow(string s) { int n = Environment.TickCount; if (n - tick > 700) Log("slow " + s + " " + (n - tick) + " ms"); tick = n; }   // 只有慢的時候才記
    internal static void Log(string s) { try { File.AppendAllText(Path.Combine(Store.Dir, "deskside.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n"); } catch { } }

    [STAThread] static int Main(string[] a) {
      Store.Dir = Arg(a, "--data") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OhmDeskside");
      string lang = Arg(a, "--lang"); if (lang != null) Lang.Zh = lang.StartsWith("zh");
      try { Directory.CreateDirectory(Store.Dir); } catch { }
      if (a.Contains("--restore")) { Native.ShowDesktopIcons(true); return 0; }
      if (!a.Contains("--hw")) RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;   // 畫面小、少動，不佔顯示卡，記憶體也省很多
      if (a.Contains("--selftest")) return Test.Run(Arg(a, "--selftest"));
      try { System.Runtime.ProfileOptimization.SetProfileRoot(Store.Dir); System.Runtime.ProfileOptimization.StartProfile("start.prof"); } catch { }   // 記住開啟過程，下次開更快
      app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
      if (a.Contains("--about")) return About.Shot(Arg(a, "--about")); if (a.Contains("--shot")) return Shot(a);
      if (a.Contains("--shelltest")) return ShellTest.Run(Arg(a, "--shelltest"), Arg(a, "--open"), Arg(a, "--menu"));
      if (a.Contains("--rectest")) { int n = 0; double top = 0; System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); long f0 = -1; string bad = ""; Rec r = new Rec { Got = delegate(byte[] b) { if (f0 < 0) f0 = w.ElapsedMilliseconds; n++; for (int i = 0; i < b.Length; i += 2) top = Math.Max(top, Math.Abs((double)(short)(b[i] | b[i + 1] << 8))); }, Bad = delegate(string x) { bad = x; } }; r.Start(null); System.Threading.Thread.Sleep(2000); r.Stop(); System.Threading.Thread.Sleep(300); File.WriteAllText(Arg(a, "--rectest"), "frames " + n + " first ms " + f0 + " peak " + top + " " + bad); return 0; } if (a.Contains("--soundtest")) return SoundTest.Run(Arg(a, "--soundtest"), Arg(a, "--tube"), Arg(a, "--mv"));
      if (a.Contains("--bench")) return UiTest.Bench(Arg(a, "--bench"));
      if (a.Contains("--uitest")) return UiTest.Run(Arg(a, "--uitest"));
      bool mine; Mutex one = new Mutex(true, "OhmDeskside.One", out mine);
      EventWaitHandle bell = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Switch"), bye = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Quit"), tog = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Toggle"), again1 = new EventWaitHandle(false, EventResetMode.AutoReset, "OhmDeskside.Show");
      if (!mine) { if (a.Contains("--quit")) bye.Set(); else if (a.Contains("--switch")) bell.Set(); else if (a.Contains("--toggle")) tog.Set(); else again1.Set(); return 0; }
      if (a.Contains("--quit")) return 0;
      ThreadPool.RegisterWaitForSingleObject(bell, delegate { app.Dispatcher.BeginInvoke(new Action(Switch)); }, null, -1, false);
      ThreadPool.RegisterWaitForSingleObject(tog, delegate { app.Dispatcher.BeginInvoke(new Action(Toggle)); }, null, -1, false);
      ThreadPool.RegisterWaitForSingleObject(again1, delegate { app.Dispatcher.BeginInvoke(new Action(delegate { desk.Set.off.Clear(); Store.Save(desk.Set); if (!shown) Toggle(); else Vis(); })); }, null, -1, false);   // 再點一次程式：收起來的全部叫回來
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
      DispatcherTimer slow = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; slow.Tick += delegate { if (today != DateTime.Now.DayOfYear) { today = DateTime.Now.DayOfYear; desk.Note.Today(DateTime.Now); PlaceEdge(); } CheckWall(); }; slow.Start(); today = DateTime.Now.DayOfYear;
      DispatcherTimer tidy = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; tidy.Tick += delegate { tidy.Stop(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }; tidy.Start();
      Log("start " + (int)(DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalMilliseconds + " ms"); app.Run(); GC.KeepAlive(one); return 0;
    }

    static void Open() {
      left = new DeskWindow(desk.Shelf, false); right = new DeskWindow(desk.Note, true); mid = new DeskWindow(desk.Box, true); pan = new DeskWindow(desk.Box.Sheet, true); mid.Woke = pan.Woke = Low; edge = new EdgeView { Call = Show }; side = new DeskWindow(edge, false); Sound();
      desk.Shelf.Drag = delegate(string k) { Drag("L", k); }; desk.Note.Cal.Drag = delegate(string k) { Drag("R", k); }; desk.Note.Cal.HideMe = delegate { Hide("R"); }; desk.Box.HideMe = delegate { Hide("S"); }; desk.Box.Shaped = delegate { desk.Arrange(); PlaceBox(); PlaceTube(); if (desk.Box.Open) desk.Box.Paint(Behind(desk.Screen.Bounds), desk.Sheet.TopLeft, desk.Mon, desk.K); };
      desk.Shelf.SwitchScreen = Switch; desk.Shelf.HideAll = Toggle; desk.Shelf.Picture = Gallery; desk.Shelf.Tidy = TidyUp; desk.Shelf.UsePicture = delegate(string f) { Gallery(); gallery.Take(f); };
      desk.Shelf.Load(Store.Scan(Store.Roots())); desk.Arrange();
      foreach (DeskWindow w in All) { w.Left = -32000; w.Top = -32000; w.Width = 10; w.Height = 10; w.Opacity = 0; w.Show(); w.Lost = Lost; }
      if (!Native.RegisterHotKey(left.Handle, 1, 0x4003, 0x44)) Log("hotkey taken"); if (!Native.RegisterHotKey(left.Handle, 2, 0x4003, 0x46)) Log("find hotkey taken"); left.Hot = delegate(int id) { if (id == 2) Find(); else if (id > 10) Peek(id == 11 ? "L" : id == 12 ? "S" : "R"); else Toggle(); }; for (int i = 1; i < 4; i++) if (!Native.RegisterHotKey(left.Handle, 10 + i, 0x4003, (uint)(0x30 + i))) Log("part hotkey taken " + i); desk.Shelf.Find = Find;
      Put(); HideIcons();
      foreach (DeskWindow w in All) { bool on = Seen(w); if (!on) w.Hide(); w.BeginAnimation(UIElement.OpacityProperty, Look.To(1, on ? 260 : 0)); }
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
        right.Place(m.X + (int)(r.X * s), m.Y + (int)(r.Y * s), NotesView.W * desk.K, desk.NoteTall * desk.K);
        PlaceBox(); PlaceEdge();
        app.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.Loaded);
      }
      Low(); PlaceTube(); PlaceEdge();
      Backdrop b = Behind(desk.Screen.Bounds); wall = Stamp(b.Source); desk.Paint(b);
    }
    static void At(DeskWindow w, Rect r) { double s = desk.Scale; w.Place(desk.Screen.Bounds.X + (int)Math.Round(r.X * s), desk.Screen.Bounds.Y + (int)Math.Round(r.Y * s), r.Width, r.Height); }
    static void PlaceBox() { Point p = desk.BoxAt; At(mid, new Rect(p.X, p.Y, desk.Box.Wd * desk.K, desk.Box.Ht * desk.K)); if (desk.Box.Open) At(pan, desk.Sheet); }
    static void Low() { if (quitting || left == null) return; foreach (DeskWindow w in new[] { left, right }) if (!w.Front) Native.SetWindowPos(w.Handle, new IntPtr(1), 0, 0, 0, 0, 0x13); }   // 喇叭疊在左右兩塊上面
    // ---- 哪幾塊要出現 ----
    static string front, called;   // front：用快速鍵叫到最前面的；called：鬧鐘響時暫時跑出來的
    static bool On(string k) { return front == k || shown && (called == k || !desk.Set.off.Contains(k)); }
    static bool Seen(DeskWindow w) { return w == left ? On("L") : w == right ? On("R") : w == mid ? On("S") : w == pan ? On("S") && desk.Box.Open : shown && desk.Set.off.Count > 0; }
    static void Vis() { if (quitting || left == null) return; PlaceEdge(); foreach (DeskWindow w in All) { bool on = Seen(w); if (on == w.IsVisible) continue; if (!on) { w.Hide(); continue; } System.Windows.Media.Animation.DoubleAnimation a = Look.To(1, 200); a.From = 0; w.BeginAnimation(UIElement.OpacityProperty, a); w.Show(); } Low(); }
    static void Hide(string k) { if (front != null) Unpeek(); if (!desk.Set.off.Contains(k)) desk.Set.off.Add(k); if (k == "S" && desk.Box.Open) desk.Box.Close1(); Store.Save(desk.Set); Vis(); desk.Shelf.Say(Lang.T("收好了。按螢幕右邊的小把手叫回來", "Hidden. Use the tab at the right edge")); }
    static void Show(string k) { desk.Set.off.Remove(k); Store.Save(desk.Set); if (!shown) Toggle(); else Vis(); }
    static void PlaceEdge() { if (side == null || desk.Set.off.Count == 0) return; edge.Build(desk.Set.off, desk.Set.off.Contains("R"), DateTime.Now); Rect r = desk.Work; At(side, new Rect(r.Right - edge.Wide, r.Y + (r.Height - edge.Tall) / 2, edge.Wide, edge.Tall)); }
    // 快速鍵：不管上面蓋著什麼程式，都叫到最前面；再按一次、按 Esc 或點別的地方就回去
    static DispatcherTimer eye; static IntPtr before;
    static DeskWindow[] Of(string k) { return k == "L" ? new[] { left } : k == "R" ? new[] { right } : new[] { mid, pan }; }
    static bool Ours(IntPtr h) { uint p; Native.GetWindowThreadProcessId(h, out p); return p == (uint)System.Diagnostics.Process.GetCurrentProcess().Id; }
    static void Peek(string k) {
      if (quitting) return; bool same = front == k; if (front != null) Unpeek(); if (same) return; before = Native.GetForegroundWindow(); front = k; Vis(); foreach (DeskWindow w in Of(k)) w.Raise(true); if (k != "L") Of(k)[0].Activate(); Native.GetAsyncKeyState(1); Native.GetAsyncKeyState(27);
      if (eye == null) { eye = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; eye.Tick += delegate { if (front == null) { eye.Stop(); return; } IntPtr f = Native.GetForegroundWindow(); bool click = Native.GetAsyncKeyState(1) != 0, esc = Native.GetAsyncKeyState(27) != 0, ours = f != IntPtr.Zero && Ours(f); if (esc || click && !Over() && !ours || click && !Over() && front == "L" || f != before && f != IntPtr.Zero && !ours) Unpeek(); }; } eye.Start();
    }
    static bool Over() { System.Drawing.Point c = WF.Cursor.Position; double s = desk.Scale; foreach (DeskWindow w in Of(front)) if (w.IsVisible) { Point a = w.PointToScreen(new Point(0, 0)); if (c.X >= a.X && c.Y >= a.Y && c.X < a.X + w.ActualWidth * s && c.Y < a.Y + w.ActualHeight * s) return true; } return false; }
    static void Unpeek() { string k = front; front = null; if (k == null) return; foreach (DeskWindow w in Of(k)) w.Raise(false); if (k == "S" && desk.Box.Open && !On("S")) desk.Box.Close1(); Vis(); }

    // ---- 拖曳：左邊 L、右邊 R、喇叭 S、影片 V 都用這一套 ----
    static System.Drawing.Point grab; static Point grabAt; static bool dragged;
    static void Drag(string key, string k) {
      if (k == "start") { grab = WF.Cursor.Position; grabAt = desk.Where(key); dragged = false; return; }
      if (k == "home") { desk.Reset(key); Store.Save(desk.Set); }
      if (k == "move") { System.Drawing.Point c = WF.Cursor.Position; if (!dragged && Math.Abs(c.X - grab.X) + Math.Abs(c.Y - grab.Y) < 6) return; dragged = true; desk.Move(key, new Point(grabAt.X + (c.X - grab.X) / desk.Scale, grabAt.Y + (c.Y - grab.Y) / desk.Scale)); }
      if (k == "end" && !dragged) return; if (k == "end") Store.Save(desk.Set);
      if (key == "L") At(left, new Rect(desk.ShelfAt, new Size(ShelfView.W * desk.K, desk.Tall * desk.K))); else if (key == "R") At(right, new Rect(desk.NoteAt, new Size(NotesView.W * desk.K, desk.NoteTall * desk.K))); else { if (key == "S") PlaceBox(); PlaceTube(); }
      if (k != "move") desk.Paint(Behind(desk.Screen.Bounds)); else if (key == "S" && desk.Box.Open) desk.Box.Paint(Behind(desk.Screen.Bounds), desk.Sheet.TopLeft, desk.Mon, desk.K);
    }
    static void DragFilm() {   // 影片視窗裡面是瀏覽器，放開滑鼠的訊息收不到，所以自己看左鍵放了沒
      Drag("V", "start"); int left1 = WF.SystemInformation.MouseButtonsSwapped ? 2 : 1; DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(12) }; t.Tick += delegate { if (tube == null) { t.Stop(); return; } if ((Native.GetAsyncKeyState(left1) & 0x8000) != 0) Drag("V", "move"); else { t.Stop(); Drag("V", "end"); } }; t.Start();
    }
    static void AllHome() { foreach (string k in new[] { "L", "R", "S", "V" }) desk.Reset(k); Store.Save(desk.Set); Put(); }
    // ---- 找檔案 ----
    static Window findWin;
    static void Find() {
      if (quitting) return; if (findWin != null) { findWin.Close(); return; }
      double s = desk.Scale; System.Drawing.Rectangle m = desk.Screen.WorkingArea; FindView v = new FindView(desk.Shelf.Items, Store.Roots(), true) { LayoutTransform = desk.Shelf.LayoutTransform };
      Window w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Title = Lang.T("找檔案", "Find"), SizeToContent = SizeToContent.WidthAndHeight, Content = v, WindowStartupLocation = WindowStartupLocation.Manual, Left = m.Left / s, Top = m.Top / s, Opacity = 0 };
      bool closing = false; findWin = w; v.Close = delegate { if (!closing) w.Close(); }; v.Open = delegate(Item i) { Cell.Open(i, desk.Shelf); }; w.Closing += delegate { closing = true; }; w.Closed += delegate { findWin = null; Finder.Forget(); }; w.Deactivated += delegate { if (!closing) w.Close(); };
      w.ContentRendered += delegate { Native.SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, m.Left + (m.Width - (int)(w.ActualWidth * s)) / 2, m.Top + (int)(m.Height * .14), 0, 0, 0x15); w.BeginAnimation(UIElement.OpacityProperty, Look.To(1, 130)); };
      w.Show(); w.Activate(); v.Box.Focus(); System.Windows.Input.Keyboard.Focus(v.Box);
    }
    // ---- 幫檔案取名字 ----
    static void TidyUp(List<Item> l) {
      if (quitting || findWin != null) return; double s = desk.Scale; System.Drawing.Rectangle m = desk.Screen.WorkingArea; Window w = null; w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Title = Lang.T("幫檔案取名字", "Name files"), SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Left = m.Left / s, Top = m.Top / s, Opacity = 0 };
      w.Content = Tidy.View(l, delegate { w.Close(); }, null); findWin = w; w.Closed += delegate { findWin = null; }; w.PreviewKeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Escape) w.Close(); };
      w.ContentRendered += delegate { Native.SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, m.Left + (m.Width - (int)(w.ActualWidth * s)) / 2, m.Top + Math.Max(20, (m.Height - (int)(w.ActualHeight * s)) / 3), 0, 0, 0x15); w.BeginAnimation(UIElement.OpacityProperty, Look.To(1, 150)); }; w.Show(); w.Activate();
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
      Radio r = desk.Box.Radio; desk.Box.Drag = delegate(string k) { Drag("S", k); }; desk.Box.Moved = delegate { if (desk.Box.Open) { desk.Box.Paint(Behind(desk.Screen.Bounds), desk.Sheet.TopLeft, desk.Mon, desk.K); PlaceBox(); Vis(); PlaceBox(); } else pan.Hide(); PlaceTube(); };
      r.OpenTube = delegate(Track t) { if (tube == null) { try { tube = new TubeBox(t.tube ?? t.path, r); } catch (Exception e) { Log("youtube " + e.Message); r.Stop(); desk.Box.Tell(t.Film() ? Lang.T("改用電腦的播放器", "Opened in your player") : Lang.T("改用瀏覽器播放", "Opened in the browser"), 5); System.Diagnostics.Process.Start(t.Film() ? t.path : "https://www.youtube.com/watch?v=" + t.tube); return; } tube.Resized = PlaceTube; tube.Dragged = DragFilm; tube.Trouble = delegate(string s) { Log("youtube " + s); desk.Box.Tell(s, 8); Track bad = r.Now; DispatcherTimer sk = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; sk.Tick += delegate { sk.Stop(); if (r.Now == bad && bad != null) r.TubeFailed(); }; sk.Start(); }; } else tube.Load(t.tube ?? t.path); PlaceTube(); };
      r.Tube = delegate(string k, double v) { if (tube == null) return; if (k == "close") { tube.Bye(); tube = null; } else tube.Do(k, v); };
      desk.Box.Rang = delegate(Alarm a) { called = "S"; if (!shown) Toggle(); else Vis(); if (ringing != null) ringing.Close(); ringing = RingWindow.For(desk.Box, a); ringing.Show(); };
      desk.Box.Ask = delegate(string big, string text, object[] k) { if (ringing != null) ringing.Close(); RingWindow w = null; object[] o = k.ToArray(); for (int i = 1; i < o.Length; i += 2) { Action a = (Action)k[i]; o[i] = new Action(delegate { w.Close(); a(); }); } w = new RingWindow(big, text, 600, o); w.Closed += delegate { if (ringing == w) ringing = null; }; ringing = w; w.Show(); };
      desk.Box.DueNow = desk.Note.DueNow; desk.Box.Waiting = desk.Note.Waiting; desk.Box.NotesChanged = desk.Note.Refresh; desk.Box.Brief = desk.Note.Brief; desk.Box.Show = delegate(string s) { if (ringing != null) ringing.Close(); RingWindow w = null; w = new RingWindow(DateTime.Now.ToString("HH:mm"), s, 45, Lang.T("好", "OK"), new Action(delegate { desk.Box.Hush(); w.Close(); })); w.Closed += delegate { if (ringing == w) ringing = null; }; ringing = w; w.Show(); }; desk.Box.RingOver = delegate { if (called != null) { called = null; Vis(); } if (ringing != null) { ringing.Close(); ringing = null; } };
    }
    static void PlaceTube() {
      if (tube == null) return; double s = desk.Scale; Rect r = desk.Video;
      tube.Place(desk.Screen.Bounds.X + (int)(r.X * s), desk.Screen.Bounds.Y + (int)(r.Y * s), (int)(r.Width * s), (int)(r.Height * s), desk.Screen.Bounds, shown); Low();   // 影片放大時會壓到左右兩塊，要疊在上面
    }
    static string Stamp(string f) { try { return f == null ? "" : f + File.GetLastWriteTimeUtc(f).Ticks; } catch { return ""; } }
    static void CheckWall() { if (desk != null && left != null && Stamp(Native.WallpaperFor(desk.Screen.Bounds)) != wall) Put(); }
    static void Switch() {
      if (quitting) return;
      if (WF.Screen.AllScreens.Length < 2) { desk.Shelf.Say(Lang.T("只接了一個螢幕", "Only one screen is connected")); return; }
      desk.Set.screen = desk.Screen.Primary ? 1 : 0; Store.Save(desk.Set); if (!shown) Toggle(); Put();
    }
    static void Toggle() { if (quitting) return; tick = Environment.TickCount; if (front != null) Unpeek(); shown = !shown; if (shown) Put(); Vis(); if (!shown) PlaceTube(); Slow("toggle"); }
    static void Later() { if (again == null) { again = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; again.Tick += delegate { again.Stop(); Put(); }; } again.Stop(); again.Start(); }
    static void Lost() {   // 檔案總管重開時，桌面上的視窗會一起被收掉，等它回來再貼回去
      if (quitting) return; quitting = true; bool was = shown; front = called = null; desk.Note.Flush(); desk.Box.Bye(); if (ringing != null) { ringing.Close(); ringing = null; }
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
      m.Items.Add(new WF.ToolStripSeparator()); List<WF.ToolStripMenuItem> parts = new List<WF.ToolStripMenuItem>(); foreach (string p0 in new[] { "L", "S", "R" }) { string p = p0; WF.ToolStripMenuItem q = new WF.ToolStripMenuItem(EdgeView.Title(p) + Lang.T("　", "   ") + EdgeView.Key(p)) { Tag = p }; q.Click += delegate { if (desk.Set.off.Contains(p)) Show(p); else Hide(p); }; m.Items.Add(q); parts.Add(q); }
      WF.ToolStripMenuItem slim = new WF.ToolStripMenuItem(Lang.T("喇叭用簡單模式", "Simple speaker")); slim.Click += delegate { desk.Box.Mini(!desk.Box.Data.mini); }; m.Items.Add(slim); m.Items.Add(Lang.T("全部放回原位", "Put everything back"), null, delegate { AllHome(); }); m.Items.Add(new WF.ToolStripSeparator());
      m.Items.Add(Lang.T("找檔案　Ctrl+Alt+F", "Find files   Ctrl+Alt+F"), null, delegate { Find(); });
      m.Items.Add(Lang.T("搬到另一個螢幕", "Move to the other screen"), null, delegate { Switch(); });
      m.Items.Add(Lang.T("喇叭：播放／暫停", "Speaker: play / pause"), null, delegate { desk.Box.Radio.Toggle(); });
      m.Items.Add(Lang.T("換桌面圖", "Change the desktop picture"), null, delegate { Gallery(); });
      WF.ToolStripMenuItem h = new WF.ToolStripMenuItem(Lang.T("藏起 Windows 原本的桌面圖示", "Hide the Windows desktop icons")), s = new WF.ToolStripMenuItem(Lang.T("開機時自動開啟", "Start with Windows"));
      h.Click += delegate { desk.Set.hideIcons = !desk.Set.hideIcons; Store.Save(desk.Set); Native.ShowDesktopIcons(!desk.Set.hideIcons); }; s.Click += delegate { AutoOn = !AutoOn; };
      m.Items.Add(h); m.Items.Add(s); m.Items.Add(new WF.ToolStripSeparator()); m.Items.Add(Lang.T("關於歐姆桌邊", "About OhmDeskside"), null, delegate { About.Show(desk.Screen.WorkingArea, desk.Scale); }); m.Items.Add(Lang.T("結束（桌面圖示會回來）", "Quit (desktop icons come back)"), null, delegate { Quit(); });
      m.Opening += delegate { foreach (WF.ToolStripMenuItem q in parts) q.Checked = !desk.Set.off.Contains((string)q.Tag); slim.Checked = desk.Box.Data.mini; h.Checked = desk.Set.hideIcons; s.Checked = AutoOn; };
      tray.ContextMenuStrip = m; tray.MouseClick += delegate(object o, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) Toggle(); };
    }

    static int SceneSheet(string file) {   // 風景檢查表：各時間、各天氣
      string[] code = { "clearsky_day", "clearsky_day", "clearsky_day", "clearsky_day", "clearsky_day", "clearsky_day", "clearsky_day", "clearsky_day", "partlycloudy_day", "cloudy", "rain", "heavyrainandthunder", "lightsnow", "fog", "clearsky_night", "fire", "lantern", "fair_day" }; double[] hr = { 5.6, 6.8, 9, 12, 15.8, 17.1, 17.8, 21, 14, 13, 15, 20, 11, 8, 23, 21.5, 21.5, 10 }; double[] ph = { .1, .2, .3, .4, .5, .6, .7, .12, .5, .5, .5, .5, .5, .5, .5, .8, .5, .5 };
      WrapPanel w = new WrapPanel { Width = 660 * 2, Background = Look.B("#1B2233") }; for (int i = 0; i < code.Length; i++) for (int k = 0; k < 2; k++) w.Children.Add(new Scene { Hour = hr[i], Phase = ph[i], Code = code[i] == "fire" || code[i] == "lantern" ? "clearsky_night" : code[i], Fire = code[i] == "fire", Lanterns = code[i] == "lantern", Wide = k, Rise = 6.65, Set = 17.25, Margin = new Thickness(9, 7, 9, 7) });
      w.Measure(new Size(1320, 9999)); w.Arrange(new Rect(w.DesiredSize)); RenderTargetBitmap r = new RenderTargetBitmap((int)(w.ActualWidth * 1.5), (int)(w.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); r.Render(w); PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (FileStream f = File.Create(file)) p.Save(f); return 0;
    }
    // ---- 不開視窗，直接畫成圖片檢查 ----
    static int Shot(string[] a) {
      Native.Pretend = Arg(a, "--wall"); desk = new Desk(false); string bx = Arg(a, "--box"); desk.Set.box = bx == null ? null : new Dictionary<string, string> { { "0", bx }, { "1", bx } }; string sk = Arg(a, "--skin"); if (sk != null) desk.Box.Wear(int.Parse(sk)); if (a.Contains("--mini")) desk.Box.Mini(true); desk.Set.off = (Arg(a, "--off") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList(); foreach (string k in new[] { "L", "R", "V" }) { string v = Arg(a, "--at" + k); if (v != null) { if (desk.Set.box == null) desk.Set.box = new Dictionary<string, string>(); desk.Set.box[k + "0"] = desk.Set.box[k + "1"] = v; } } if (a.Contains("--second")) { desk.Set.screen = 1; desk.Pick(); }
      string tab = Arg(a, "--tabs"); if (tab != null) { string[] t = tab.Split(','); desk.Set.last = new Dictionary<string, string>(); for (int i = 0; i < t.Length && i < desk.Set.panels.Count; i++) desk.Set.last[desk.Set.panels[i].id] = t[i]; desk.Shelf = new ShelfView(desk.Set); }
      string root = Arg(a, "--root"); if (root != null) desk.Shelf.Roots = new[] { root }; desk.Shelf.Load(Store.Scan(desk.Shelf.Roots)); desk.Arrange();
      Canvas c = new Canvas { Width = desk.Mon.Width, Height = desk.Mon.Height, UseLayoutRounding = true }; Backdrop b = Backdrop.For(desk.Screen.Bounds);
      if (b.Source != null) { Image w = new Image { Width = c.Width, Height = c.Height, Stretch = Stretch.UniformToFill, Source = new BitmapImage(new Uri(b.Source)) }; Border clip = new Border { Width = c.Width, Height = c.Height, ClipToBounds = true, Child = w }; c.Children.Add(clip); }
      Canvas.SetLeft(desk.Shelf, desk.ShelfAt.X); Canvas.SetTop(desk.Shelf, desk.ShelfAt.Y); Canvas.SetLeft(desk.Note, desk.NoteAt.X); Canvas.SetTop(desk.Note, desk.NoteAt.Y); if (a.Contains("--plain")) {   // 說明圖用：同一批檔案，沒整理的樣子
        WrapPanel g = new WrapPanel { Orientation = Orientation.Vertical, Height = c.Height - 50 }; g.Resources.MergedDictionaries.Add(Look.Res()); foreach (Item i in desk.Shelf.Items) g.Children.Add(new Cell(i, desk.Shelf, desk.Set, Colors.White) { Margin = new Thickness(4, 6, 4, 6) }); Canvas.SetLeft(g, 14); Canvas.SetTop(g, 14); c.Children.Add(g);
      } else { if (!desk.Set.off.Contains("L")) c.Children.Add(desk.Shelf); if (!desk.Set.off.Contains("R")) c.Children.Add(desk.Note); Canvas.SetLeft(desk.Box, desk.BoxAt.X); Canvas.SetTop(desk.Box, desk.BoxAt.Y); if (!desk.Set.off.Contains("S")) c.Children.Add(desk.Box); if (desk.Set.off.Count > 0) { EdgeView ev = new EdgeView(); ev.Build(desk.Set.off, desk.Set.off.Contains("R"), DateTime.Now); Canvas.SetLeft(ev, desk.Work.Right - ev.Wide); Canvas.SetTop(ev, desk.Work.Y + (desk.Work.Height - ev.Tall) / 2); c.Children.Add(ev); } desk.Note.Sky.Now(); string dy = Arg(a, "--day"); if (dy != null) desk.Note.Cal.Pick(DateTime.Parse(dy)); if (a.Contains("--month")) desk.Note.Cal.SetMonth(true, false); if (a.Contains("--week")) desk.Note.Cal.SetMonth(false, false); if (a.Contains("--year")) desk.Note.Cal.Months(true); if (a.Contains("--seven")) desk.Note.Sky.Seven(); if (a.Contains("--scenes")) return SceneSheet(Arg(a, "--shot")); if (a.Contains("--focus")) desk.Box.FocusStart(false, DateTime.Now.AddSeconds(-437)); string vd = Arg(a, "--video"); if (vd != null) { desk.Box.Radio.Now = new Track { tube = "x" }; desk.Box.Radio.Title = Lang.T("歐姆 AI 電腦工作室", "Ohm AI Computer Studio"); desk.Box.Radio.Playing = true; } if (a.Contains("--place")) desk.Note.Sky.Pick(true); if (a.Contains("--ring")) { desk.Box.Ringing = new Alarm(); desk.Box.Lean(3.2); } DateTime at; string cl = Arg(a, "--clock"); desk.Box.Face(cl != null && DateTime.TryParse(cl, out at) ? at : DateTime.Now); string nw = Arg(a, "--notice"); if (nw != null) { RingWindow rw = nw == "brief" ? new RingWindow("07:01", desk.Note.Brief(DateTime.Now.Date.AddHours(7).AddMinutes(1)), 0, Lang.T("好", "OK"), new Action(delegate { })) : new RingWindow("15:00", nw, 0, Lang.T("知道了", "Got it"), new Action(delegate { }), Lang.T("5 分鐘後再提醒", "In 5 minutes"), new Action(delegate { })); UIElement rc = (UIElement)rw.Content; rw.Content = null; rc.Measure(new Size(2000, 600)); ((FrameworkElement)rc).Resources.MergedDictionaries.Add(Look.Res()); Canvas.SetLeft(rc, (desk.Mon.Width - rc.DesiredSize.Width) / 2); Canvas.SetTop(rc, 40); System.Windows.Controls.Panel.SetZIndex(rc, 99); c.Children.Add(rc); } string pn = Arg(a, "--panel"); if (pn == "music") desk.Box.Toggle(0); else if (pn == "alarm") desk.Box.Toggle(1); else if (pn == "focus") desk.Box.Toggle(2); else if (pn == "skin") desk.Box.Toggle(3); else if (pn == "edit") { desk.Box.Toggle(1); desk.Box.New(); } if (desk.Box.Open) { c.Children.Add(desk.Box.Sheet); Canvas.SetLeft(desk.Box.Sheet, desk.Sheet.X); Canvas.SetTop(desk.Box.Sheet, desk.Sheet.Y); } if (vd != null) { Rect vr = desk.Video; Image vi = new Image { Source = new BitmapImage(new Uri(vd)), Width = vr.Width, Height = vr.Height, Stretch = Stretch.UniformToFill, Clip = new RectangleGeometry(new Rect(0, 0, vr.Width, vr.Height), 8, 8) }; Canvas.SetLeft(vi, vr.X); Canvas.SetTop(vi, vr.Y); c.Children.Add(vi); } }
      string fq = Arg(a, "--find"); if (fq != null) { FindView fv = new FindView(desk.Shelf.Items, root == null ? Store.Roots() : new[] { root }, false); fv.Now(fq); fv.Measure(new Size(2000, 2000)); Canvas.SetLeft(fv, (c.Width - fv.DesiredSize.Width) / 2); Canvas.SetTop(fv, c.Height * .14); c.Children.Add(fv); }
      string td = Arg(a, "--tidy"); if (td != null) { Border tv = Tidy.View(desk.Shelf.Items.Where(delegate(Item i) { return !i.Folder && Store.Untitled(i.Name); }).ToList(), delegate { }, null); tv.Measure(new Size(2000, 2000)); Canvas.SetLeft(tv, (c.Width - tv.DesiredSize.Width) / 2); Canvas.SetTop(tv, 120); c.Children.Add(tv); }
      if (a.Contains("--gallery")) { GalleryView g = new GalleryView(desk.Screen.Bounds.Width, desk.Screen.Bounds.Height, null, false); g.Measure(new Size(2000, 2000)); Canvas.SetLeft(g, (c.Width - g.DesiredSize.Width) / 2); Canvas.SetTop(g, (c.Height - g.DesiredSize.Height) / 2); c.Children.Add(g); }
      Size z = new Size(c.Width, c.Height); c.Measure(z); c.Arrange(new Rect(z)); c.UpdateLayout(); if (!a.Contains("--plain")) desk.Paint(b); c.UpdateLayout();
      app.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
      double q = Math.Min(desk.Scale, 2); RenderTargetBitmap r = new RenderTargetBitmap((int)(z.Width * q), (int)(z.Height * q), 96 * q, 96 * q, PixelFormats.Pbgra32); r.Render(c);
      PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (FileStream f = File.Create(Arg(a, "--shot"))) p.Save(f);
      return 0;
    }
  }
}
