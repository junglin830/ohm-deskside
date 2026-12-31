// OhmDeskside - 資料：分類規則、桌面項目、待辦與便利貼
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace OhmDeskside {
  static class Lang {
    public static bool Zh = System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    public static string T(string zh, string en) { return Zh ? zh : en; }
  }

  public class Tab { public string id { get; set; } public string name { get; set; } public string[] words { get; set; } }
  public class Panel { public string id { get; set; } public string accent { get; set; } public List<Tab> tabs { get; set; } }
  public class Settings {
    public int screen { get; set; }
    public bool hideIcons { get; set; }
    public List<Panel> panels { get; set; }
    public Dictionary<string, string> pinned { get; set; }   // 檔名 -> 分頁（使用者自己指定的）
    public Dictionary<string, string> last { get; set; }     // 分區 -> 上次看的分頁
    public Dictionary<string, List<string>> kits { get; set; }   // 一鍵開：名稱 -> 要開的東西
    public Dictionary<string, string> box { get; set; }      // 螢幕 -> 搬到哪裡（比例）。"0"、"1" 是喇叭；L、R、V 開頭是左邊、右邊、影片
    public List<string> off { get; set; }                    // 收起來不出現的：L 左邊、S 喇叭、R 右邊
  }
  public class Todo : Due { public bool done { get; set; } }
  public class Card : Due { public int color { get; set; } }
  public class Notes { public List<Todo> todos { get; set; } public List<Card> cards { get; set; } public bool week { get; set; } }   // week：月曆收成一週；預設看整個月

  public class Item {
    public string Path, Name, File, Ext, Kit; public bool Folder, Special;
    public bool Picture { get { return ".jpg.jpeg.jfif.png.gif.bmp.webp.heic.tif.tiff".Split('.').Contains(Ext.TrimStart('.')) && Ext != ""; } }
  }

  static class Store {
    public static string Dir;
    static readonly JavaScriptSerializer J = new JavaScriptSerializer();
    public static string NewId() { return Guid.NewGuid().ToString("N").Substring(0, 10); }

    static T Read<T>(string f) where T : class {
      foreach (string p in new[] { Path.Combine(Dir, f), Path.Combine(Dir, f + ".bak") })
        try { if (File.Exists(p)) { T v = J.Deserialize<T>(File.ReadAllText(p, Encoding.UTF8)); if (v != null) return v; } } catch { }
      return null;
    }
    static void Write(string f, object o) {
      Directory.CreateDirectory(Dir);
      string p = Path.Combine(Dir, f), t = p + ".tmp";
      File.WriteAllText(t, Pretty(J.Serialize(o)), new UTF8Encoding(false));
      if (File.Exists(p)) File.Replace(t, p, p + ".bak"); else File.Move(t, p);
    }
    static string Pretty(string s) {
      StringBuilder b = new StringBuilder(); int d = 0; bool q = false;
      for (int i = 0; i < s.Length; i++) {
        char c = s[i];
        if (c == '"' && !Escaped(s, i)) q = !q;
        if (q) { b.Append(c); continue; }
        if (c == '{' || c == '[') { b.Append(c); if (i + 1 < s.Length && (s[i + 1] == '}' || s[i + 1] == ']')) continue; d++; b.Append('\n').Append(' ', d * 2); }
        else if (c == '}' || c == ']') { if (s[i - 1] != '{' && s[i - 1] != '[') { d--; b.Append('\n').Append(' ', d * 2); } b.Append(c); }
        else if (c == ',') b.Append(",\n").Append(' ', d * 2);
        else if (c == ':') b.Append(": "); else b.Append(c);
      }
      return b.ToString();
    }
    static bool Escaped(string s, int i) { int n = 0; while (--i >= 0 && s[i] == '\\') n++; return n % 2 == 1; }

    public static Settings LoadSettings() {
      Settings s = Read<Settings>("settings.json");
      if (s == null || s.panels == null || s.panels.Count == 0) { Settings d = Defaults(); if (s != null) { d.screen = s.screen; d.hideIcons = s.hideIcons; } s = d; }
      if (s.pinned == null) s.pinned = new Dictionary<string, string>();
      if (s.off == null) s.off = new List<string>(); if (s.last == null) s.last = new Dictionary<string, string>(); if (s.kits == null) s.kits = new Dictionary<string, List<string>>();
      if (!s.panels.Any(delegate(Panel p) { return p.tabs.Any(delegate(Tab t) { return t.id == Often.Tab; }); })) s.panels[0].tabs.Insert(0, T(Often.Tab, "常用", "Often", ""));
      return s;
    }
    public static void Save(Settings s) { try { Write("settings.json", s); } catch { } }
    public static SoundData LoadSound() {
      SoundData d = Read<SoundData>("sound.json"); if (d == null) d = new SoundData { volume = .45, awake = true };
      if (d.tracks == null) d.tracks = new List<Track>(); if (d.alarms == null) d.alarms = new List<Alarm>(); if (d.lists == null) d.lists = new List<string> { Lang.T("工作", "Work"), Lang.T("睡前", "Bedtime"), "MV" }; return d;
    }
    public static Dictionary<string, Use> LoadUse() { return Read<Dictionary<string, Use>>("usage.json"); }
    public static void Save(Dictionary<string, Use> u) { try { Write("usage.json", u); } catch { } }
    public static WeatherData LoadWeather() { return Read<WeatherData>("weather.json"); }
    public static void Save(WeatherData d) { try { Write("weather.json", d); } catch { } }
    public static void Save(SoundData d) { try { Write("sound.json", d); } catch { } }
    public static Notes LoadNotes() {
      Notes n = Read<Notes>("notes.json");
      if (n == null) {
        n = new Notes(); n.cards = new List<Card>(); n.todos = new List<Todo>();
        n.cards.Add(new Card { id = NewId(), color = 0, text = Lang.T("左邊找檔案，右邊記事情。\n在分頁上滾滑鼠，就會換頁。\n按 Ctrl+Alt+D，全部收起來。", "Files on the left, notes on the right.\nTurn the wheel over the tabs to switch.\nCtrl+Alt+D hides everything.") });
      }
      if (n.cards == null) n.cards = new List<Card>();
      if (n.todos == null) n.todos = new List<Todo>();
      return n;
    }
    public static void Save(Notes n) { try { Write("notes.json", n); } catch { } }

    static Tab T(string id, string zh, string en, string words) { return new Tab { id = id, name = Lang.T(zh, en), words = words.Length == 0 ? new string[0] : words.Split('|') }; }
    public static Settings Defaults() {
      Settings s = new Settings(); s.hideIcons = true; s.panels = new List<Panel>(); s.pinned = new Dictionary<string, string>(); s.last = new Dictionary<string, string>();
      s.panels.Add(new Panel { id = "apps", accent = "#7DB4FF", tabs = new List<Tab> {
        T("web", "上網聊天", "Web & chat", "chrome|edge|firefox|brave|google|line|discord|lark|slack|telegram|whatsapp|messenger|instagram|facebook|threads|抖音|douyin|tiktok|youtube|localsend|teams|zoom|wechat|微信"),
        T("make", "創作", "Create", "blender|unity|unreal|modly|grok|claude|chatgpt|codex|goldwave|audacity|motiv|recorder|obs|photoshop|figma|canva|capcut|剪映|davinci|comfy|素材|visual studio|cursor"),
        T("play", "遊戲", "Games", "魔獸|warcraft|battle.net|steam|epic|黑盒|heybox|minecraft|roblox|overwatch|鬥陣"),
        T("tool", "工具", "Tools", "") } });
      s.panels.Add(new Panel { id = "files", accent = "#74E0B5", tabs = new List<Tab> {
        T("doc", "文件", "Documents", ""), T("new", "待整理", "Untitled", ""), T("pic", "圖片", "Pictures", "") } });
      s.panels.Add(new Panel { id = "folders", accent = "#FFCB6B", tabs = new List<Tab> { T("dir", "資料夾", "Folders", "") } });
      return s;
    }

    // ---- 讀桌面。搬、改名、刪除只在使用者自己拖或按選單時才會發生 ----
    public static string[] Roots() {
      return new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) }.Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists).ToArray();
    }
    public static List<Item> Scan(string[] roots) {
      List<Item> r = new List<Item>();
      foreach (string root in roots)
        try {
          foreach (FileSystemInfo f in new DirectoryInfo(root).GetFileSystemInfos()) {
            if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
            r.Add(Make(f.FullName));
          }
        } catch { }
      r.Sort(delegate(Item a, Item b) { return Native.StrCmpLogicalW(a.Name, b.Name); });
      r.Add(new Item { Path = "shell:RecycleBinFolder", File = "::recycle", Name = Lang.T("資源回收筒", "Recycle Bin"), Ext = "", Special = true });
      return r;
    }
    public static Item Make(string path) {
      Item i = new Item { Path = path, File = Path.GetFileName(path), Folder = Directory.Exists(path) }; i.Ext = i.Folder ? "" : Path.GetExtension(path).ToLowerInvariant(); i.Name = i.Folder ? i.File : Path.GetFileNameWithoutExtension(path); if (i.Name.Length == 0) i.Name = i.File; return i;
    }
    public static bool Untitled(string n) { return n.StartsWith("新增 ") || n.StartsWith("新建") || n.StartsWith("New ") || n.StartsWith("Untitled", StringComparison.OrdinalIgnoreCase) || n.StartsWith("未命名"); }
    public static string TabOf(Item i, Settings s) {
      string p;
      if (s.pinned.TryGetValue(i.File, out p) && s.panels.Any(delegate(Panel x) { return x.tabs.Any(delegate(Tab t) { return t.id == p; }); })) return p;
      string want;
      if (i.Special) want = "tool";
      else if (i.Folder) want = "dir";
      else if (i.Ext == ".lnk" || i.Ext == ".url" || i.Ext == ".exe" || i.Ext == ".bat" || i.Ext == ".appref-ms") {
        want = "tool";
        string n = i.Name.ToLowerInvariant();
        foreach (Panel x in s.panels) foreach (Tab t in x.tabs)
          if (want == "tool" && t.words != null && t.words.Any(delegate(string w) { return w.Length > 0 && Hit(n, w.ToLowerInvariant()); })) want = t.id;
      }
      else if (Untitled(i.Name)) want = "new";
      else if (i.Picture) want = "pic";
      else want = "doc";
      foreach (Panel x in s.panels) foreach (Tab t in x.tabs) if (t.id == want) return want;
      return s.panels[0].tabs[0].id;
    }
    // 英文字要整個字符合（line 不會中 outline）；中文只要包含
    static bool Hit(string n, string w) {
      for (int k = n.IndexOf(w, StringComparison.Ordinal); k >= 0; k = n.IndexOf(w, k + 1, StringComparison.Ordinal)) {
        if (w[0] > 127) return true;
        bool a = k == 0 || !(n[k - 1] < 128 && char.IsLetterOrDigit(n[k - 1]));
        int e = k + w.Length; bool b = e >= n.Length || !(n[e] < 128 && char.IsLetter(n[e]));
        if (a && b) return true;
      }
      return n.StartsWith(w) && w.Length >= 5 || (w.Length >= 6 && n.Contains(w));
    }
  }
}
