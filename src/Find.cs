// OhmDeskside - 找檔案：Ctrl+Alt+F，打幾個字就找到。桌面、桌面資料夾裡面、程式集，加上 Windows 自己的搜尋索引
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OhmDeskside {
  static class Finder {
    static readonly object gate = new object(); static List<Item> deep; static DateTime when; static string rootKey;
    public static Item Make(string path, bool folder) {
      Item i = new Item { Path = path, Folder = folder }; i.File = Path.GetFileName(path); i.Ext = folder ? "" : Path.GetExtension(path).ToLowerInvariant(); i.Name = folder ? i.File : i.Ext == ".lnk" || i.Ext == ".url" ? Path.GetFileNameWithoutExtension(path) : i.File; if (string.IsNullOrEmpty(i.Name)) i.Name = path; return i;
    }
    // 桌面裡的資料夾往下看三層，最多兩萬個；程式集也一起看。只讀名字
    static void Walk(string dir, int level, List<Item> o, bool links) {
      if (o.Count > 20000) return; try { foreach (FileSystemInfo f in new DirectoryInfo(dir).GetFileSystemInfos()) { if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue; bool d = (f.Attributes & FileAttributes.Directory) != 0; if (!links || f.Extension.ToLowerInvariant() == ".lnk") o.Add(Make(f.FullName, d)); if (d && level > 0 && f.Name != "node_modules") Walk(f.FullName, level - 1, o, links); } } catch { }
    }
    static List<Item> Deep(string[] roots, bool programs) {
      lock (gate) {
        string k = string.Join("|", roots) + programs; if (deep != null && k == rootKey && (DateTime.Now - when).TotalSeconds < 90) return deep; List<Item> o = new List<Item>(); foreach (string r in roots) Walk(r, 3, o, false);
        if (programs) foreach (Environment.SpecialFolder s in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms }) Walk(Environment.GetFolderPath(s), 3, o, true); deep = o; when = DateTime.Now; rootKey = k; return o;
      }
    }
    public static void Forget() { lock (gate) deep = null; }
    static string[] Words(string q) { return (q ?? "").ToLowerInvariant().Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries); }
    static int Score(Item i, string[] w) { string n = i.Name.ToLowerInvariant(); int s = 0; foreach (string x in w) { int k = n.IndexOf(x, StringComparison.Ordinal); if (k < 0) return -1; s += k == 0 ? 0 : !char.IsLetterOrDigit(n[k - 1]) ? 1 : 2; } return s * 1000 + Math.Min(999, n.Length); }
    public static List<Item> Near(string q, IEnumerable<Item> top, string[] roots, bool programs) {
      string[] w = Words(q); if (w.Length == 0) return new List<Item>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase), names = new HashSet<string>(StringComparer.OrdinalIgnoreCase); List<Item> o = new List<Item>();
      foreach (IEnumerable<Item> l in new[] { top, Deep(roots, programs) }) foreach (Item i in l.Select(delegate(Item x) { return new KeyValuePair<int, Item>(Score(x, w), x); }).Where(delegate(KeyValuePair<int, Item> x) { return x.Key >= 0; }).OrderBy(delegate(KeyValuePair<int, Item> x) { return x.Key; }).Select(delegate(KeyValuePair<int, Item> x) { return x.Value; })) if (seen.Add(i.Path) && !(i.Ext == ".lnk" && !names.Add(i.Name))) o.Add(i);   // 桌面和程式集常有同名捷徑，留一個就好
      return o.Take(30).ToList();
    }
    // Windows 搜尋服務：整台電腦有建索引的地方。服務沒開就當作沒有
    public static List<Item> Index(string q) {
      List<Item> o = new List<Item>(); string[] w = Words(q).Select(delegate(string x) { return x.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]"); }).ToArray(); if (w.Length == 0) return o;
      try {
        using (OleDbConnection c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';")) { c.Open(); using (OleDbCommand m = new OleDbCommand("SELECT TOP 30 System.ItemPathDisplay, System.ItemType FROM SYSTEMINDEX WHERE SCOPE='file:' AND " + string.Join(" AND ", w.Select(delegate(string x) { return "System.FileName LIKE '%" + x + "%'"; }).ToArray()) + " ORDER BY System.DateModified DESC", c)) { m.CommandTimeout = 4; using (OleDbDataReader r = m.ExecuteReader()) while (r.Read()) { string p = r[0] as string; if (!string.IsNullOrEmpty(p)) o.Add(Make(p, (r[1] as string) == "Directory")); } } }
      } catch { } return o;
    }
  }

  class FindView : Grid {
    public const double W = 620; const int Max = 8; const string GFind = "M10.5,4 A6.5,6.5 0 1 1 10.49,4 M15.5,15.5 L20,20";
    readonly TextBox box; readonly StackPanel list = new StackPanel(); readonly TextBlock tip; readonly List<Item> top; readonly string[] roots; readonly bool wide; List<Item> now = new List<Item>(); int at, turn; readonly DispatcherTimer wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) }; public Action Close; public Action<Item> Open;
    public TextBox Box { get { return box; } } public List<Item> Found { get { return now; } } public int Pick { get { return at; } }
    public FindView(List<Item> items, string[] where, bool all) {
      top = items; roots = where; wide = all; Width = W; Resources.MergedDictionaries.Add(Look.Res()); Children.Add(new Shade(22, 16, 8, .6) { Margin = new Thickness(20) });
      box = new TextBox { FontSize = 21, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#E9B27C"), VerticalContentAlignment = VerticalAlignment.Center }; TextBlock hint = Look.Text(Lang.T("打幾個字，找檔案、資料夾或程式", "Type a few letters to find files, folders or apps"), 21, "#73FFFFFF", FontWeights.Normal); hint.IsHitTestVisible = false; hint.Margin = new Thickness(2, 0, 0, 0);
      Grid g = new Grid(); g.Children.Add(hint); g.Children.Add(box); System.Windows.Shapes.Path p = Look.Glyph(GFind, 21, "#E9B27C", 2); p.Margin = new Thickness(6, 0, 16, 0); DockPanel head = new DockPanel { Height = 58, Margin = new Thickness(18, 4, 18, 4) }; DockPanel.SetDock(p, Dock.Left); head.Children.Add(p); head.Children.Add(g);
      tip = Look.Text("", 13, "#8CFFFFFF", FontWeights.Normal); tip.Margin = new Thickness(24, 4, 24, 14); StackPanel s = new StackPanel(); s.Children.Add(head); s.Children.Add(list); s.Children.Add(tip); Tip();
      Children.Add(new Border { Child = s, Margin = new Thickness(20), Background = Look.B("#1A1E2B"), BorderBrush = Look.B("#4DFFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(22) });
      box.TextChanged += delegate { hint.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; wait.Stop(); wait.Start(); }; wait.Tick += delegate { wait.Stop(); Go(); };
      box.PreviewKeyDown += delegate(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { e.Handled = true; if (Close != null) Close(); } else if (e.Key == Key.Down || e.Key == Key.Up) { e.Handled = true; if (now.Count > 0) { at = (at + (e.Key == Key.Down ? 1 : -1) + now.Count) % now.Count; Draw(); } }
        else if (e.Key == Key.Enter) { e.Handled = true; if (wait.IsEnabled) { wait.Stop(); Fill(Finder.Near(box.Text, top, roots, wide)); } if (at < now.Count) Do(now[at], (Keyboard.Modifiers & ModifierKeys.Control) != 0); }
      };
    }
    void Do(Item i, bool folder) { if (folder && !i.Special) Process.Start("explorer.exe", "/select,\"" + i.Path + "\""); else if (Open != null) Open(i); if (Close != null) Close(); }
    void Tip() { tip.Text = now.Count > 0 ? Lang.T("Enter 打開　　↑↓ 選擇　　Ctrl+Enter 打開所在資料夾　　Esc 關閉", "Enter to open    ↑↓ to choose    Ctrl+Enter to show the folder    Esc to close") : box.Text.Trim() == "" ? Lang.T("桌面、桌面的資料夾裡面、程式，還有 Windows 已經建好索引的地方", "Desktop, folders on it, apps, and everything Windows has indexed") : Lang.T("找不到，換個字試試", "Nothing found. Try other words"); }
    void Go() {
      int me = ++turn; string q = box.Text; Dispatcher ui = Dispatcher; if (q.Trim() == "") { Fill(new List<Item>()); return; }
      Thread t = new Thread(delegate() {   // 先出桌面的，再補全電腦的
        List<Item> a = Finder.Near(q, top, roots, wide); ui.BeginInvoke(new Action(delegate { if (me == turn) Fill(a); })); if (!wide || a.Count >= Max || me != turn) return; List<Item> b = Finder.Index(q); HashSet<string> have = new HashSet<string>(a.Select(delegate(Item i) { return i.Path; }), StringComparer.OrdinalIgnoreCase); List<Item> c = a.Concat(b.Where(delegate(Item i) { return have.Add(i.Path); })).ToList(); if (c.Count > a.Count) ui.BeginInvoke(new Action(delegate { if (me == turn) { int k = at; Fill(c); at = Math.Min(k, Math.Max(0, now.Count - 1)); Draw(); } }));
      }); t.IsBackground = true; t.Start();
    }
    public void Now(string q) { box.Text = q; wait.Stop(); turn++; Fill(Finder.Near(q, top, roots, wide)); }
    void Fill(List<Item> l) { now = l.Take(Max).ToList(); at = 0; Draw(); }
    void Draw() {
      list.Children.Clear(); for (int n = 0; n < now.Count; n++) {
        int me = n; Item i = now[n]; Image im = new Image { Width = 32, Height = 32, Margin = new Thickness(12, 0, 14, 0) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); if (wide) IconQueue.Ask(i, delegate(BitmapSource b) { im.Source = b; }); else im.Source = Native.Icon(i.Path, 64, i.Picture);
        TextBlock a = Look.Text(i.Name, 15.5, "#F7F9FD", FontWeights.Medium), b1 = Look.Text(Where(i), 12.5, "#8CFFFFFF", FontWeights.Normal); a.TextTrimming = b1.TextTrimming = TextTrimming.CharacterEllipsis; StackPanel t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(a); t.Children.Add(b1); DockPanel d = new DockPanel(); DockPanel.SetDock(im, Dock.Left); d.Children.Add(im); d.Children.Add(t);
        Border row = new Border { Height = 50, Margin = new Thickness(10, 0, 10, 0), Padding = new Thickness(0, 0, 14, 0), CornerRadius = new CornerRadius(12), Background = Look.B(n == at ? "#38E9B27C" : "#00FFFFFF"), Child = d, Cursor = Cursors.Hand, ToolTip = i.Special ? null : i.Path }; row.MouseEnter += delegate { if (me != at) row.Background = Look.B("#17FFFFFF"); }; row.MouseLeave += delegate { if (me != at) row.Background = Look.B("#00FFFFFF"); }; row.MouseLeftButtonUp += delegate { Do(i, false); }; row.MouseRightButtonUp += delegate { Do(i, true); }; list.Children.Add(row);
      } Tip();
    }
    string Where(Item i) {
      if (i.Special) return Lang.T("系統", "System"); string d = Path.GetDirectoryName(i.Path) ?? ""; foreach (string r in roots) if (d.StartsWith(r, StringComparison.OrdinalIgnoreCase)) return Lang.T("桌面", "Desktop") + d.Substring(r.Length).Replace("\\", " › "); if (d.IndexOf("\\Start Menu\\", StringComparison.OrdinalIgnoreCase) > 0) return Lang.T("程式", "App"); return d;
    }
  }
}
