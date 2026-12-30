// OhmDeskside - 操作測試：視窗放在螢幕外，用事件模擬點擊和打字，不動使用者的滑鼠。--uitest 結果.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OhmDeskside {
  static class UiTest {
    static int bad; static readonly StringBuilder o = new StringBuilder();
    static void Ok(string n, bool v) { if (!v) bad++; o.AppendLine((v ? "ok    " : "FAIL  ") + n); }
    static void Pump() { Dispatcher.CurrentDispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle); }
    static IEnumerable<T> All<T>(DependencyObject d) where T : DependencyObject {
      for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { DependencyObject c = VisualTreeHelper.GetChild(d, i); T t = c as T; if (t != null) yield return t; foreach (T x in All<T>(c)) yield return x; }
    }
    static FrameworkElement Tip(DependencyObject r, string tip) { return All<FrameworkElement>(r).FirstOrDefault(delegate(FrameworkElement f) { return (f.ToolTip as string) == tip; }); }
    static TextBlock Label(DependencyObject r, string s) { return All<TextBlock>(r).FirstOrDefault(delegate(TextBlock t) { return new System.Windows.Documents.TextRange(t.ContentStart, t.ContentEnd).Text.StartsWith(s); }); }
    static void Click(UIElement e, bool down) { if (e == null) throw new Exception("找不到要點的東西"); e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = down ? UIElement.MouseLeftButtonDownEvent : UIElement.MouseLeftButtonUpEvent, Source = e }); Pump(); }
    static void Enter(UIElement e) { e.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(e), 0, Key.Enter) { RoutedEvent = UIElement.KeyDownEvent }); Pump(); }
    // 流暢度：螢幕外開同樣大小的視窗，連續換分頁 3 秒，數畫了幾格、用了多少 CPU
    public static int Bench(string outFile) {
      Desk d = new Desk(false); d.Shelf.Load(Store.Scan(Store.Roots())); d.Arrange(); DeskWindow w = new DeskWindow(d.Shelf, false) { Left = -20000, Top = -20000, Width = ShelfView.W, Height = d.Tall }; System.Diagnostics.Stopwatch t = System.Diagnostics.Stopwatch.StartNew(); w.Show(); d.Paint(Backdrop.For(d.Screen.Bounds)); Pump(); long open = t.ElapsedMilliseconds;
      Wait(1500); System.Diagnostics.Process p = System.Diagnostics.Process.GetCurrentProcess(); p.Refresh(); double c0 = p.TotalProcessorTime.TotalMilliseconds; int frames = 0; EventHandler f = delegate { frames++; }; CompositionTarget.Rendering += f; t.Restart();
      string[] tabs = { "創作", "遊戲", "工具", "上網聊天" }; for (int i = 0; i < 12; i++) { Click((UIElement)Label(d.Shelf, tabs[i % 4]).Parent, true); Wait(250); }
      double sec = t.ElapsedMilliseconds / 1000.0; CompositionTarget.Rendering -= f; p.Refresh(); double used = (p.TotalProcessorTime.TotalMilliseconds - c0) / 10 / sec;
      // 真實螢幕比例下，整塊重畫一次要多久（開啟、叫回、換螢幕時會發生）
      t.Restart(); double q = d.Scale * 96; RenderTargetBitmap r = new RenderTargetBitmap((int)(ShelfView.W * d.Scale), (int)(d.Tall * d.Scale), q, q, PixelFormats.Pbgra32); r.Render(d.Shelf); byte[] px = new byte[4]; r.CopyPixels(new Int32Rect(0, 0, 1, 1), px, 4, 0); long full = t.ElapsedMilliseconds;
      File.WriteAllText(outFile, "真實比例整塊重畫 " + full + " ms，開窗 " + open + " ms，換頁時每秒 " + (int)(frames / sec) + " 格，CPU " + (int)used + "% 的一顆核心，記憶體 " + p.PrivateMemorySize64 / 1048576 + " MB", new UTF8Encoding(true)); return 0;
    }
    static void Wait(int ms) { DispatcherFrame f = new DispatcherFrame(); DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
    public static int Run(string outFile) {
      Lang.Zh = true; string keep = Store.Dir, tmp = Path.Combine(Path.GetTempPath(), "deskside-ui-" + Store.NewId()), root = Path.Combine(tmp, "desk"); Store.Dir = Path.Combine(tmp, "data"); Directory.CreateDirectory(root); Directory.CreateDirectory(Store.Dir);
      foreach (string f in new[] { "報告.docx", "清單.txt", "照片.png", "新增 文字文件.txt" }) File.WriteAllText(Path.Combine(root, f), "x"); Directory.CreateDirectory(Path.Combine(root, "資料")); 
      try {
        Settings set = Store.LoadSettings(); Notes n = Store.LoadNotes(); n.cards.Clear(); ShelfView shelf = new ShelfView(set); NotesView note = new NotesView(n); shelf.Live = note.Live = true;
        StackPanel both = new StackPanel { Orientation = Orientation.Horizontal }; both.Children.Add(shelf); both.Children.Add(note); note.Height = 760;
        Window w = new Window { WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -30000, Top = -30000, Width = 1000, Height = 900, Content = both }; w.Show(); shelf.Load(Store.Scan(new[] { root })); Pump();
        // 右邊
        TextBox add = All<TextBox>(note).First(); add.Text = "  買牛奶 "; Enter(add); add.Text = "第二件"; Enter(add); add.Text = "   "; Enter(add);
        Ok("打字按 Enter 會記下，空白不會", n.todos.Count == 2 && n.todos[1].text == "買牛奶" && add.Text == "   ");
        Click(Tip(note, "做完了"), false); Ok("打勾", n.todos.Count(delegate(Todo t) { return t.done; }) == 1);
        Click(Label(note, "還有 1 件"), false); Ok("清掉做完的", n.todos.Count == 1);
        Click((UIElement)Label(note, "已清掉").Parent, false); Ok("清掉後可以復原", n.todos.Count == 2);
        UIElement plus = (UIElement)((FrameworkElement)Label(note, "再貼一張").Parent).Parent; Click(plus, false); Ok("新增便利貼", n.cards.Count == 1);
        TextBox card = All<TextBox>(note).Last(); card.Text = "便利貼內容"; Ok("便利貼打字", n.cards[0].text == "便利貼內容");
        Click(Tip(note, "撕掉這張"), false); Ok("撕掉便利貼", n.cards.Count == 0); Click((UIElement)Label(note, "已撕掉").Parent, false); Ok("撕掉後可以復原，內容還在", n.cards.Count == 1 && n.cards[0].text == "便利貼內容");
        int spoke = 0; Action real = NotesView.VoiceType; NotesView.VoiceType = delegate { spoke++; }; Click(All<Border>(note).Last(delegate(Border b) { return (b.ToolTip as string) == "用說的（再按一次停止）"; }), false); Ok("紙條的麥克風鍵會叫出語音輸入", spoke == 1); NotesView.VoiceType = real;
        Ok("天氣預設台北", note.Sky.Picker.Visibility == Visibility.Collapsed && Label(note, "台北") != null); Click(note.Sky, false); Ok("按天氣會開地區清單", Label(note.Sky.Picker, "高雄") != null); Click((UIElement)Label(note.Sky.Picker, "高雄").Parent, false); Ok("換地區", Label(note, "高雄") != null && note.Sky.Picker.Visibility == Visibility.Collapsed);
        MetalKey.Testing = true; Desk dk = new Desk(false); dk.Set.box = null; dk.Arrange(); Point home = dk.BoxAt; dk.MoveBox(new Point(-500, -500)); Point c0 = dk.BoxAt; Ok("喇叭搬到角落不會出螢幕", c0.X >= 0 && c0.Y >= 0 && c0 != home); Rect sh = dk.Sheet; Ok("喇叭在最上面時，面板改放下面", sh.Y > c0.Y); dk.MoveBox(new Point(home.X + 4, home.Y - 5)); Ok("靠近原位會吸回去", dk.BoxAt == home && dk.Sheet.Bottom < home.Y);
        for (int i = 0; i <= 10; i++) for (int j = 0; j <= 10; j++) { dk.MoveBox(new Point(dk.Room.X + dk.Room.Width * i / 10, dk.Room.Y + dk.Room.Height * j / 10)); Rect[] rs = dk.Around(SpeakerView.PanelH, SpeakerView.W * 9 / 16); Rect me = new Rect(dk.BoxAt, new Size(SpeakerView.W * dk.K, SpeakerView.H * dk.K)); bool clash = false; foreach (Rect r in rs) { Rect q = r; q.Inflate(-1, -1); if (q.IntersectsWith(me) || r.X < 0 || r.Right > dk.Mon.Width || r.Y < 0 || r.Bottom > dk.Mon.Height) clash = true; } Rect r0 = rs[0]; r0.Inflate(-1, -1); if (clash || r0.IntersectsWith(rs[1])) { Ok("搬到 " + i + "," + j + " 時面板和影片不互蓋", false); i = 99; break; } } Ok("搬到 121 個位置，面板和影片都不互蓋、不出螢幕（有錯會列在上面）", true);
        Window bw = new Window { WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -30000, Top = -30000, Width = 500, Height = 200, Content = dk.Box }; bw.Show(); Pump(); Action<string> tap = delegate(string s) { FrameworkElement k = All<MetalKey>(dk.Box).First(delegate(MetalKey m) { return (m.ToolTip as string) == s; }); Click(k, true); Click(k, false); }; tap("鬧鐘"); Ok("鬧鐘鍵開鬧鐘頁", dk.Box.Open); tap("歌單"); Ok("歌單鍵直接換頁，不會關掉", dk.Box.Open); tap("歌單"); Ok("再按一次收起", !dk.Box.Open); bw.Content = null; bw.Close();
        note.Flush(); Ok("有存進檔案", Store.LoadNotes().cards[0].text == "便利貼內容" && Store.LoadNotes().todos.Count == 2);
        // 左邊
        Func<int, List<string>> shown = delegate(int p) { return All<Cell>(shelf.Children[p]).Select(delegate(Cell c) { return Path.GetFileName((string)c.ToolTip); }).ToList(); };
        Ok("文件頁", shown(1).Count == 2 && shown(1).Contains("報告.docx")); Click((UIElement)Label(shelf, "圖片").Parent, true); Ok("點分頁會換", shown(1).Count == 1 && shown(1)[0] == "照片.png"); Ok("記得上次看的分頁", Store.LoadSettings().last["files"] == "pic");
        shelf.Children[1].RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = UIElement.PreviewMouseWheelEvent }); Pump(); Ok("往上滾回前一頁", shown(1).Contains("新增 文字文件.txt"));
        shelf.Children[1].RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -40) { RoutedEvent = UIElement.PreviewMouseWheelEvent }); Pump(); Ok("觸控板小滑動不會亂跳", shown(1).Contains("新增 文字文件.txt"));
        shelf.Pin("報告.docx", "new"); Pump(); Ok("改放到別的分頁", shown(1).Contains("報告.docx") && Store.LoadSettings().pinned["報告.docx"] == "new"); shelf.Unpin("報告.docx"); Pump(); Ok("恢復自動分類", !shown(1).Contains("報告.docx"));
        int hide = 0, sw = 0, pic = 0; shelf.HideAll = delegate { hide++; }; shelf.SwitchScreen = delegate { sw++; }; shelf.Picture = delegate { pic++; }; Click(Tip(shelf, "全部收起（Ctrl+Alt+D）"), false); Click(Tip(shelf, "搬到另一個螢幕"), false); Click(Tip(shelf, "換桌面圖"), false); Ok("三個按鈕都有反應", hide == 1 && sw == 1 && pic == 1);
        w.Content = null; string used = null; bool all = false; GalleryView g = new GalleryView(3840, 2160, null, false); g.Use = delegate(string f, bool x) { used = f; all = x; return null; }; w.Content = g; Pump();
        Click(Tip(g, "按一下切換"), false); FrameworkElement tile = All<Grid>(g).First(delegate(Grid x) { return x.ToolTip is string; }); Click(tile, false); Ok("點一張圖就換，並套到所有螢幕", used != null && File.Exists(used) && all);
        g.Take(Path.Combine(root, "照片.png")); Ok("壞掉的圖不會被換上", !Path.GetFileName(used).Equals("照片.png")); w.Close();
        Ok("桌面檔案一個都沒動", Directory.GetFileSystemEntries(root).Length == 5);
      } catch (Exception e) { bad++; o.AppendLine("FAIL  " + e); }
      finally { Store.Dir = keep; try { Directory.Delete(tmp, true); } catch { } }
      o.AppendLine(bad == 0 ? "全部通過" : bad + " 項沒過"); File.WriteAllText(outFile, o.ToString(), new UTF8Encoding(true)); return bad;
    }
  }
}
