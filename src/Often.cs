// OhmDeskside - 最近常用、一鍵開：記錄都只存在這台電腦的 %APPDATA%\OhmDeskside\usage.json
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OhmDeskside {
  public class Use { public double n { get; set; } public string t { get; set; } }
  static class Often {
    public const string Tab = "often"; static Dictionary<string, Use> all; static readonly object gate = new object();
    static string Now(DateTime d) { return d.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); }
    static double Age(Use u, DateTime now) { DateTime d; return DateTime.TryParse(u.t, out d) ? Math.Max(0, (now - d).TotalDays) : 60; }
    static double Score(Use u, DateTime now) { return u.n * Math.Pow(.5, Age(u, now) / 14); }   // 兩週沒用，分數減半
    static void Load(string[] roots) {
      if (all != null) return; Dictionary<string, Use> d = Store.LoadUse(); if (d == null) { d = new Dictionary<string, Use>(); try { Seed(d, roots); } catch { } Store.Save(d); } all = new Dictionary<string, Use>(d, StringComparer.OrdinalIgnoreCase);
    }
    public static void Forget() { lock (gate) all = null; }
    // 第一次：讀 Windows 自己記的「開過幾次」和「最近開過的檔案」，一裝好就有東西看
    static void Seed(Dictionary<string, Use> d, string[] roots) {
      using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist")) if (k != null) foreach (string g in k.GetSubKeyNames()) using (Microsoft.Win32.RegistryKey c = k.OpenSubKey(g + @"\Count")) {
        if (c == null) continue; foreach (string v in c.GetValueNames()) {
          string p = new string(v.Select(delegate(char x) { return x >= 'a' && x <= 'z' ? (char)((x - 'a' + 13) % 26 + 'a') : x >= 'A' && x <= 'Z' ? (char)((x - 'A' + 13) % 26 + 'A') : x; }).ToArray()); byte[] b = c.GetValue(v) as byte[]; if (b == null || b.Length < 68) continue;
          string name = Path.GetFileName(p); if (!name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) continue; string hit = roots.Select(delegate(string r) { return Path.Combine(r, name); }).FirstOrDefault(File.Exists); int n = BitConverter.ToInt32(b, 4); long t = BitConverter.ToInt64(b, 60); if (hit == null || n <= 0 || t <= 0) continue; Use u; if (!d.TryGetValue(hit, out u)) d[hit] = u = new Use(); u.n = Math.Max(u.n, Math.Min(40, n)); u.t = Now(DateTime.FromFileTime(t));
        }
      }
      foreach (string f in Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "*.lnk")) { string n = Path.GetFileNameWithoutExtension(f), hit = roots.Select(delegate(string r) { return Path.Combine(r, n); }).FirstOrDefault(delegate(string x) { return File.Exists(x) || Directory.Exists(x); }); if (hit != null && !d.ContainsKey(hit)) d[hit] = new Use { n = 2, t = Now(File.GetLastWriteTime(f)) }; }
    }
    public static void Hit(string path, string[] roots) { lock (gate) { Load(roots); Use u; if (!all.TryGetValue(path, out u)) all[path] = u = new Use(); u.n = u.n * Math.Pow(.5, u.t == null ? 0 : Age(u, DateTime.Now) / 14) + 1; u.t = Now(DateTime.Now); if (all.Count > 300) foreach (string k in all.OrderBy(delegate(KeyValuePair<string, Use> x) { return Score(x.Value, DateTime.Now); }).Take(60).Select(delegate(KeyValuePair<string, Use> x) { return x.Key; }).ToList()) all.Remove(k); Store.Save(all); } }
    public static void Drop(string path, string[] roots) { lock (gate) { Load(roots); all.Remove(path); Store.Save(all); } }
    public static List<Item> Top(List<Item> desk, string[] roots, int max) {
      lock (gate) {
        Load(roots); DateTime now = DateTime.Now; List<Item> r = new List<Item>(); Dictionary<string, Item> by = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase); foreach (Item i in desk) by[i.Path] = i;
        foreach (KeyValuePair<string, Use> k in all.OrderByDescending(delegate(KeyValuePair<string, Use> x) { return Score(x.Value, now); })) { if (r.Count >= max || Score(k.Value, now) < .05) break; Item i; if (by.TryGetValue(k.Key, out i)) { r.Add(i); continue; } if (roots.Any(delegate(string q) { return string.Equals(Path.GetDirectoryName(k.Key), q, StringComparison.OrdinalIgnoreCase); })) continue; if (File.Exists(k.Key) || Directory.Exists(k.Key)) r.Add(Store.Make(k.Key)); }
        return r;
      }
    }
  }

  // 一鍵開：一個名字，裡面放幾個程式或檔案
  static class Kits {
    public static List<Item> Items(Settings s) { return s.kits == null ? new List<Item>() : s.kits.Select(delegate(KeyValuePair<string, List<string>> k) { return new Item { Path = "kit:" + k.Key + "|" + string.Join("|", k.Value.ToArray()), File = "::kit:" + k.Key, Name = k.Key, Ext = "", Special = true, Kit = k.Key }; }).ToList(); }
    public static void Open(string name, ShelfView shelf, Settings set) {
      List<string> l; if (set.kits == null || !set.kits.TryGetValue(name, out l)) return; List<string> ok = l.Where(delegate(string p) { return File.Exists(p) || Directory.Exists(p); }).ToList(); int gone = l.Count - ok.Count; shelf.Say(ok.Count == 0 ? Lang.T("「" + name + "」裡面沒有東西可以開", name + " is empty") : Lang.T("正在開「" + name + "」：" + ok.Count + " 個" + (gone > 0 ? "，有 " + gone + " 個找不到了" : ""), "Opening " + name + ": " + ok.Count));
      Thread t = new Thread(delegate() { foreach (string p in ok) { if (!Explorer.Start(p, false)) try { System.Diagnostics.Process.Start(p); } catch { } Thread.Sleep(450); } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }
    public static bool Has(Settings s, string kit, string path) { return s.kits != null && s.kits.ContainsKey(kit) && s.kits[kit].Contains(path, StringComparer.OrdinalIgnoreCase); }
    public static void Flip(Settings s, string kit, string path) { if (s.kits == null) s.kits = new Dictionary<string, List<string>>(); if (!s.kits.ContainsKey(kit)) s.kits[kit] = new List<string>(); List<string> l = s.kits[kit]; if (l.RemoveAll(delegate(string x) { return string.Equals(x, path, StringComparison.OrdinalIgnoreCase); }) == 0) l.Add(path); }
    // 圖示：一塊玻璃板，裡面最多四個小圖示
    public static BitmapSource Icon(Item i) {
      string[] p = i.Path.Split('|').Skip(1).Take(4).ToArray(); DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen()) {
        LinearGradientBrush g = new LinearGradientBrush(Look.C("#66FFFFFF"), Look.C("#26FFFFFF"), 60); d.DrawRoundedRectangle(g, new Pen(Look.B("#8CFFFFFF"), 2), new Rect(5, 5, 118, 118), 28, 28); if (p.Length == 0) d.DrawGeometry(null, new Pen(Look.B("#CCFFFFFF"), 6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, Geometry.Parse("M64,44 V84 M44,64 H84"));
        for (int k = 0; k < p.Length; k++) { BitmapSource b = Native.Icon(p[k], 96, false); double z = p.Length == 1 ? 72 : 46; if (b != null) d.DrawImage(b, p.Length == 1 ? new Rect(28, 28, z, z) : new Rect(k % 2 == 0 ? 15 : 67, p.Length == 2 ? 41 : k < 2 ? 15 : 67, z, z)); }
      }
      RenderTargetBitmap r = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); r.Render(v); r.Freeze(); return r;
    }
    static MenuItem M(string h, Action a) { MenuItem m = new MenuItem { Header = h }; if (a == null) m.IsEnabled = false; else m.Click += delegate { a(); }; return m; }
    public static ContextMenu Menu(Item i, ShelfView shelf, Settings set) {
      ContextMenu c = new ContextMenu(); c.Resources.MergedDictionaries.Add(Look.Res()); c.Items.Add(M(Lang.T("全部打開", "Open all"), delegate { Open(i.Kit, shelf, set); })); c.Items.Add(new Separator()); List<string> l = set.kits[i.Kit]; c.Items.Add(M(l.Count == 0 ? Lang.T("把圖示拖進來，或在圖示上按右鍵加入", "Drag icons here to add them") : Lang.T("按一下拿掉", "Click to take out"), null));
      foreach (string p0 in l) { string p = p0; c.Items.Add(M("✕  " + Path.GetFileNameWithoutExtension(p), delegate { Flip(set, i.Kit, p); shelf.Changed(); })); } c.Items.Add(new Separator());
      c.Items.Add(M(Lang.T("改名", "Rename"), delegate { Explorer.Ask(i.Kit, Lang.T("一鍵開的名稱，按 Enter", "Name, press Enter"), delegate(string n) { if (n == i.Kit) return null; if (set.kits.ContainsKey(n)) return Lang.T("已經有同名的了", "That name is taken"); List<string> q = set.kits[i.Kit]; set.kits = set.kits.ToDictionary(delegate(KeyValuePair<string, List<string>> x) { return x.Key == i.Kit ? n : x.Key; }, delegate(KeyValuePair<string, List<string>> x) { return x.Value; }); shelf.Changed(); return null; }); }));
      c.Items.Add(M(Lang.T("刪掉這個一鍵開（檔案不會刪）", "Delete (files stay)"), delegate { set.kits.Remove(i.Kit); shelf.Changed(); })); return c;
    }
  }
}
