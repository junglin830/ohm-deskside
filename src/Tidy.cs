// OhmDeskside - 幫「新增 文字文件」取名字：讀檔案第一句話當建議，你按了才改。只在這台電腦上讀，不上傳
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OhmDeskside {
  static class Tidy {
    static string Text(string f) {
      string e = Path.GetExtension(f).ToLowerInvariant(); using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
        if (s.Length == 0) return "";
        if (e == ".txt" || e == ".md" || e == ".csv" || e == ".log") { byte[] b = new byte[Math.Min(6000, s.Length)]; int n = s.Read(b, 0, b.Length); if (n > 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, n - 2); string t = Encoding.UTF8.GetString(b, 0, n).TrimStart('\uFEFF'); int bad = t.Count(delegate(char c) { return c == '\uFFFD'; }); return bad > 2 ? Encoding.Default.GetString(b, 0, n) : t.TrimEnd('\uFFFD'); }
        string part = e == ".docx" ? "word/document.xml" : e == ".xlsx" ? "xl/sharedStrings.xml" : e == ".pptx" ? "ppt/slides/slide1.xml" : null; if (part == null) return null;
        using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Read)) { ZipArchiveEntry x = z.GetEntry(part); if (x == null) return ""; string xml; using (StreamReader r = new StreamReader(x.Open(), Encoding.UTF8)) { char[] c = new char[400000]; int n = r.ReadBlock(c, 0, c.Length); xml = new string(c, 0, n); }
          StringBuilder o = new StringBuilder(); foreach (Match p in Regex.Matches(xml, e == ".xlsx" ? "<si>(.*?)</si>" : e == ".docx" ? "<w:p[ >](.*?)</w:p>" : "<a:p>(.*?)</a:p>", RegexOptions.Singleline)) { string line = string.Concat(Regex.Matches(p.Groups[1].Value, "<(?:w:|a:)?t(?: [^>]*)?>([^<]*)<").Cast<Match>().Select(delegate(Match m) { return m.Groups[1].Value; }).ToArray()); o.AppendLine(WebUtility.HtmlDecode(line)); if (o.Length > 1500) break; } return o.ToString(); }
      }
    }
    // null＝讀不懂這種檔；""＝空的
    public static string Suggest(string f) {
      string t; try { t = Text(f); } catch { return null; } if (t == null) return null; if (t.Trim().Length == 0) return "";
      string host = null; foreach (string raw in t.Split('\n')) {
        string l = raw.Trim(); Match u = Regex.Match(l, @"https?://(?:www\.)?([^/\s]+)"); if (u.Success && host == null) host = u.Groups[1].Value; l = Regex.Replace(l, @"https?://\S+", " "); l = Regex.Replace(l, "[\\\\/:*?\"<>|\\p{C}]", " "); l = Regex.Replace(l, @"^[\s#\-—=*•·、,，.。)）]+", ""); l = Regex.Replace(l, @"^(?:[0-9]{1,2}|[一二三四五六七八九十]{1,2})[.)、）．]\s*(?=\S)", ""); l = Regex.Replace(l, @"\s+", " ").Trim(' ', '.', '。', '，', ',', '、', '-', '='); if (l.Count(char.IsLetterOrDigit) < 2) continue;
        if (l.Length > 24) { int cut = l.LastIndexOfAny(new[] { ' ', '，', '。', ',', '；', '、', '｜', '（', '(', '？', '！' }, 24); l = l.Substring(0, cut >= 6 ? cut : 24).Trim(); } return l;
      }
      return host != null ? Lang.T("連結 ", "Link ") + host : null;
    }
    public class Row { public Item I; public string New; public bool On; }
    public static List<Row> Plan(List<Item> l) { HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); List<Row> r = new List<Row>(); foreach (Item i in l) { string s = Suggest(i.Path); if (!string.IsNullOrEmpty(s)) s = Free(i, s, used); r.Add(new Row { I = i, New = s, On = !string.IsNullOrEmpty(s) }); } return r; }
    static string Free(Item i, string s, HashSet<string> used) { string b = s; int n = 2; string dir = Path.GetDirectoryName(i.Path), e = Path.GetExtension(i.Path); while (used.Contains(s + e) || File.Exists(Path.Combine(dir, s + e)) && !string.Equals(s + e, i.File, StringComparison.OrdinalIgnoreCase)) s = b + " " + n++; used.Add(s + e); return s; }
    public static List<string[]> Apply(IEnumerable<Row> l) { List<string[]> done = new List<string[]>(); HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (Row r in l.Where(delegate(Row x) { return x.On && !string.IsNullOrEmpty(x.New); })) { string n = Regex.Replace(r.New, "[\\\\/:*?\"<>|\\p{C}]", " ").Trim(' ', '.'); if (n == "") continue; string to = Path.Combine(Path.GetDirectoryName(r.I.Path), Free(r.I, n, used) + Path.GetExtension(r.I.Path)); if (Explorer.Move(r.I.Path, to) && File.Exists(to)) done.Add(new[] { r.I.Path, to }); } return done; }

    public static Border View(List<Item> l, Action close, Action<string> say) {
      List<Row> rows = Plan(l), named = rows.Where(delegate(Row r) { return !string.IsNullOrEmpty(r.New); }).ToList(), empty = rows.Where(delegate(Row r) { return r.New == ""; }).ToList(), odd = rows.Where(delegate(Row r) { return r.New == null; }).ToList(); StackPanel s = new StackPanel { Width = 640 }; TextBlock h = Look.Text(Lang.T("幫檔案取名字", "Name these files"), 20, "#FFFFFF", FontWeights.Medium), n = Look.Text(named.Count == 0 ? Lang.T("沒有找到可以取名的檔案", "Nothing to name") : Lang.T("讀了檔案裡的第一句話當名字，可以直接改字。按下去才會改名。", "Names come from the first line. Edit freely. Nothing changes until you press the button."), 13.5, "#B3FFFFFF", FontWeights.Normal); n.Margin = new Thickness(0, 6, 0, 14); s.Children.Add(h); s.Children.Add(n);
      StackPanel list = new StackPanel(); Action<Row, bool> add = delegate(Row r, bool trash) {
        Grid g = new Grid { Height = 40 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) }); g.ColumnDefinitions.Add(new ColumnDefinition()); Border box = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(6), BorderBrush = Look.B("#A6FFFFFF"), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Left }; Grid hit = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Hand }; hit.Children.Add(box); g.Children.Add(hit); Action draw = delegate { box.Background = r.On ? Look.B("#E9B27C") : Brushes.Transparent; box.Child = r.On ? Look.Glyph(Look.GTick, 10, "#2A1C10", 2.4) : null; }; draw(); hit.MouseLeftButtonUp += delegate { r.On = !r.On; draw(); };
        TextBlock o = Look.Text(r.I.File, 13.5, "#B3FFFFFF", FontWeights.Normal); o.TextTrimming = TextTrimming.CharacterEllipsis; o.Margin = new Thickness(0, 0, 14, 0); o.ToolTip = r.I.File; Grid.SetColumn(o, 1); g.Children.Add(o);
        if (trash) { TextBlock t = Look.Text(Lang.T("裡面是空的，勾起來就丟到資源回收筒", "Empty. Tick to move it to the Recycle Bin"), 13.5, "#99FFFFFF", FontWeights.Normal); Grid.SetColumn(t, 2); g.Children.Add(t); }
        else { TextBox x = new TextBox { Text = r.New, FontSize = 15, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center }; x.TextChanged += delegate { r.New = x.Text; }; Border b = new Border { Child = x, CornerRadius = new CornerRadius(9), Background = Look.B("#1FFFFFFF"), Padding = new Thickness(11, 0, 11, 0), Height = 32 }; Grid.SetColumn(b, 2); g.Children.Add(b); } list.Children.Add(g);
      }; foreach (Row r in named) add(r, false); foreach (Row r in empty) add(r, true);
      if (odd.Count > 0) { TextBlock t = Look.Text(Lang.T("另外 " + odd.Count + " 個看不出內容，先不動", odd.Count + " more could not be read"), 13, "#99FFFFFF", FontWeights.Normal); t.Margin = new Thickness(0, 8, 0, 0); list.Children.Add(t); } s.Children.Add(new ScrollViewer { Content = list, MaxHeight = 440 });
      StackPanel f = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) }; Func<string, bool, Action, Border> key = delegate(string t, bool main, Action a) { Border b = new Border { Child = Look.Text(t, 14.5, main ? "#2A1C10" : "#F2F5FA", FontWeights.Medium), Background = Look.B(main ? "#E9B27C" : "#1FFFFFFF"), CornerRadius = new CornerRadius(18), Height = 36, Padding = new Thickness(20, 0, 20, 1), Margin = new Thickness(8, 0, 0, 0), Cursor = Cursors.Hand }; b.MouseLeftButtonUp += delegate { a(); }; return b; };
      Border no = key(Lang.T("先不要", "Not now"), false, close), go = null; go = key(Lang.T("就這樣改", "Rename"), true, delegate {
        List<string[]> done = Apply(named); int bin = 0; foreach (Row r in empty) if (r.On && Explorer.Trash(r.I.Path)) bin++; if (done.Count + bin == 0) { close(); return; } n.Text = Lang.T("改好 " + done.Count + " 個" + (bin > 0 ? "，丟掉 " + bin + " 個空檔" : ""), "Renamed " + done.Count + (bin > 0 ? ", binned " + bin : "")); list.Children.Clear(); foreach (string[] d in done) { TextBlock t = Look.Text(Path.GetFileName(d[1]), 14.5, "#F2F5FA", FontWeights.Normal); t.Margin = new Thickness(0, 5, 0, 5); list.Children.Add(t); } f.Children.Clear();
        if (done.Count > 0) f.Children.Add(key(Lang.T("全部改回來", "Undo"), false, delegate { foreach (string[] d in done) Explorer.Move(d[1], d[0]); close(); })); f.Children.Add(key(Lang.T("好", "OK"), true, close));
      }); f.Children.Add(no); if (named.Count + empty.Count > 0) f.Children.Add(go); s.Children.Add(f);
      Border card = new Border { Child = s, Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(20), Background = Look.B("#F5151A27"), BorderBrush = Look.B("#4DFFFFFF"), BorderThickness = new Thickness(1) }; card.Resources.MergedDictionaries.Add(Look.Res()); return card;
    }
  }
}
