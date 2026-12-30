// OhmDeskside - 自我檢查：OhmDeskside.exe --selftest 結果.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OhmDeskside {
  static class Test {
    static int bad; static readonly StringBuilder o = new StringBuilder();
    static void Ok(string n, bool v) { if (!v) bad++; o.AppendLine((v ? "ok    " : "FAIL  ") + n); }
    static string Tab(string file, Settings s) { string e = Path.GetExtension(file).ToLowerInvariant(); return Store.TabOf(new Item { File = file, Name = e == "" ? file : Path.GetFileNameWithoutExtension(file), Ext = e, Folder = e == "" }, s); }
    public static int Run(string outFile) {
      string keep = Store.Dir, tmp = Path.Combine(Path.GetTempPath(), "deskside-test-" + Store.NewId()), root = Path.Combine(tmp, "desk"); Store.Dir = Path.Combine(tmp, "data"); Directory.CreateDirectory(root);
      try {
        Settings s = Store.LoadSettings(); Store.Save(s);
        foreach (string[] c in new[] { new[] { "Google Chrome.lnk", "web" }, new[] { "Work - Chrome.lnk", "web" }, new[] { "MyDouyin.lnk", "web" }, new[] { "LINE.lnk", "web" }, new[] { "Outline Tool.lnk", "tool" }, new[] { "Blender 5.3.lnk", "make" }, new[] { "Unity Hub.lnk", "make" }, new[] { "魔獸世界.lnk", "play" }, new[] { "Battle.net.lnk", "play" }, new[] { "NVIDIA App.lnk", "tool" }, new[] { "新增 文字文件 (2).txt", "new" }, new[] { "報告.pdf", "doc" }, new[] { "a.JFIF", "pic" }, new[] { "雜照", "dir" } })
          Ok("分類 " + c[0] + " -> " + c[1], Tab(c[0], s) == c[1]);
        foreach (string f in new[] { "a.txt", "b.docx", "c.png", "d.lnk" }) File.WriteAllText(Path.Combine(root, f), "x"); Directory.CreateDirectory(Path.Combine(root, "dir")); File.WriteAllText(Path.Combine(root, "desktop.ini"), "x"); File.SetAttributes(Path.Combine(root, "desktop.ini"), FileAttributes.Hidden | FileAttributes.System);
        List<Item> l = Store.Scan(new[] { root }); Ok("讀到 5 項加回收筒，隱藏檔不列", l.Count == 6);
        HashSet<string> tabs = new HashSet<string>(s.panels.SelectMany(delegate(Panel p) { return p.tabs; }).Select(delegate(Tab t) { return t.id; })); Ok("每一項都有分頁", l.All(delegate(Item i) { return tabs.Contains(Store.TabOf(i, s)); }));
        s.pinned["a.txt"] = "play"; s.screen = 1; Store.Save(s); Settings r = Store.LoadSettings(); Ok("自己指定的分頁會記住", Tab("a.txt", r) == "play"); Ok("螢幕選擇會記住", r.screen == 1);
        s.pinned["b.docx"] = "nowhere"; Ok("指定到不存在的分頁會退回自動", Tab("b.docx", s) == "doc");
        Notes n = Store.LoadNotes(); n.todos.Add(new Todo { id = "1", text = "引號 \" 反斜線 \\ 括號 {[,: 換行\n第二行", done = true }); n.cards.Add(new Card { id = "2", text = "便利貼", color = 3 }); Store.Save(n); Notes m = Store.LoadNotes();
        Ok("待辦文字原樣讀回", m.todos.Count == 1 && m.todos[0].text == n.todos[0].text && m.todos[0].done); Ok("便利貼讀回", m.cards.Last().text == "便利貼" && m.cards.Last().color == 3);
        Store.Save(n); File.WriteAllText(Path.Combine(Store.Dir, "notes.json"), "{壞掉"); Ok("主檔壞掉時讀備份", Store.LoadNotes().todos.Count == 1);
        Ok("畫質判斷", Pictures.Grade(3840, 2160, 3840, 2160) == 2 && Pictures.Grade(2560, 1440, 3840, 2160) == 1 && Pictures.Grade(1536, 1024, 3840, 2160) == 0 && Pictures.Grade(1920, 1080, 1920, 1080) == 2);
        string w1 = Path.Combine(tmp, "w.jpg"); File.WriteAllText(w1, "x"); string w2 = Pictures.Add(w1); Ok("選的圖會收一份，原檔還在", File.Exists(w1) && File.Exists(w2) && Pictures.OwnList().Contains(w2));
        Ok("桌面檔案一個都沒動", Directory.GetFileSystemEntries(root).Length == 6);
        List<Item> real = Store.Scan(Store.Roots()); o.AppendLine("這台電腦的桌面：" + real.Count + " 項");
      } catch (Exception e) { bad++; o.AppendLine("FAIL  " + e); }
      finally { Store.Dir = keep; try { Directory.Delete(tmp, true); } catch { } }
      o.AppendLine(bad == 0 ? "全部通過" : bad + " 項沒過"); File.WriteAllText(outFile, o.ToString(), new UTF8Encoding(true)); return bad;
    }
  }
}
