// OhmDeskside - 自我檢查：由檔案總管開啟、Windows 右鍵選單（用臨時檔案，不碰桌面）
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace OhmDeskside {
  static class ShellTest {
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EndMenu();
    public static int Run(string file, string open, string shot) {
      StringBuilder s = new StringBuilder(); int bad = 0; Action<string, bool> ok = delegate(string n, bool y) { s.AppendLine((y ? "OK   " : "FAIL ") + n); if (!y) bad++; };
      if (open != null) ok("請檔案總管開 " + Path.GetFileName(open), Explorer.Start(open, false));
      string d = Path.Combine(Path.GetTempPath(), "ohmdeskside_shell"); Directory.CreateDirectory(d); string f = Path.Combine(d, "舊名字.txt"), g = Path.Combine(d, "新名字.txt"); File.Delete(g); File.WriteAllText(f, "x");
      List<string> v = Explorer.Verbs(f); ok("檔案選單：" + string.Join(",", v.ToArray()), v.Contains("open") && v.Contains("delete") && v.Contains("rename") && v.Contains("properties"));
      if (open != null) { v = Explorer.Verbs(open); ok("捷徑選單：" + string.Join(",", v.ToArray()), v.Contains("open") && v.Contains("properties") && v.Contains("runas")); }
      v = Explorer.Verbs("shell:RecycleBinFolder"); ok("資源回收筒選單：" + string.Join(",", v.ToArray()), v.Count > 1);
      ok("改名", Explorer.Move(f, g) && File.Exists(g) && !File.Exists(f));
      string box = Path.Combine(d, "資料夾"); Directory.CreateDirectory(box); ok("拖到資料夾會是搬移：" + Explorer.Give(box, new[] { g }, 0, false), Explorer.Give(box, new[] { g }, 0, false) == 2 && File.Exists(g)); ok("按住 Ctrl 是複製", Explorer.Give(box, new[] { g }, 8, false) == 1); ok("拖到文字檔上不會有反應", Explorer.Give(g, new[] { box }, 0, false) == 0);
      Explorer.Give(box, new[] { g }, 0, true); for (int i = 0; i < 30 && !File.Exists(Path.Combine(box, "新名字.txt")); i++) { DispatcherFrame q = new DispatcherFrame(); DispatcherTimer z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) }; z.Tick += delegate { z.Stop(); q.Continue = false; }; z.Start(); Dispatcher.PushFrame(q); } ok("真的搬進去了", File.Exists(Path.Combine(box, "新名字.txt")) && !File.Exists(g)); if (open != null) ok("拖到程式捷徑上會用它開：" + Explorer.Give(open, new[] { Path.Combine(box, "新名字.txt") }, 0, false), Explorer.Give(open, new[] { Path.Combine(box, "新名字.txt") }, 0, false) != 0);
      string bin = Path.Combine(d, "丟掉測試.txt"); File.WriteAllText(bin, "ohm deskside test"); ok("丟到資源回收筒", Explorer.Trash(bin) && !File.Exists(bin));
      if (shot != null) {
        DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) }; t.Tick += delegate { t.Stop(); System.Drawing.Point c = System.Windows.Forms.Cursor.Position; System.Drawing.Rectangle m = System.Windows.Forms.Screen.FromPoint(c).Bounds; using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(m.Width, m.Height)) { using (System.Drawing.Graphics q = System.Drawing.Graphics.FromImage(b)) q.CopyFromScreen(m.Location, System.Drawing.Point.Empty, m.Size); b.Save(shot); } EndMenu(); }; t.Start();
        List<Explorer.Extra> l = new List<Explorer.Extra> { new Explorer.Extra { Name = "文件", Group = "放到分頁", On = true, Do = delegate { } }, new Explorer.Extra { Name = "工具", Group = "放到分頁", Do = delegate { } } }; ok("選單開得出來、關得掉", Explorer.Menu(open ?? box, l, delegate { }, delegate { }));
      }
      try { Directory.Delete(d, true); } catch { } File.WriteAllText(file, s + (bad == 0 ? "ALL OK" : bad + " FAIL"), new UTF8Encoding(true)); return bad;
    }
  }
}
