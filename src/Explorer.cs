// OhmDeskside - 和 Windows 桌面一樣的用法：由檔案總管本身開啟、Windows 原本的右鍵選單、改名
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace OhmDeskside {
  static class Explorer {
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr m, uint f, IntPtr id, string s);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr m, uint f, int x, int y, IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr m);
    [DllImport("user32.dll")] static extern int GetMenuItemID(IntPtr m, int i);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string n, IntPtr c, out IntPtr pidl, uint a, out uint b);
    [DllImport("shell32.dll")] static extern int SHBindToParent(IntPtr pidl, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellFolder f, out IntPtr child);
    [DllImport("ole32.dll")] static extern void CoTaskMemFree(IntPtr p);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FILEOP { public IntPtr hwnd; public uint func; public string from, to; public ushort flags; public int aborted; public IntPtr map; public string title; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FILEOP o);

    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellFolder {
      void a(); void b(); void c(); void d(); void e(); void f(); void g();
      [PreserveSig] int GetUIObjectOf(IntPtr h, uint n, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] p, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, IntPtr r, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [StructLayout(LayoutKind.Sequential)] struct INVOKE { public int size; public uint mask; public IntPtr hwnd, verb; public string par, dir; public int show; public int hot; public IntPtr icon; public string title; public IntPtr verbW; [MarshalAs(UnmanagedType.LPWStr)] public string parW, dirW, titleW; public Native.POINT at; }
    [ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu {
      [PreserveSig] int Query(IntPtr m, uint i, uint a, uint z, uint f); [PreserveSig] int Invoke(ref INVOKE v); [PreserveSig] int Name(IntPtr id, uint t, IntPtr r, IntPtr s, uint n);
    }
    [ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu2 {
      void a(); void b(); void c(); [PreserveSig] int Msg(uint m, IntPtr w, IntPtr l);
    }
    [ComImport, Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu3 {
      void a(); void b(); void c(); void d(); [PreserveSig] int Msg(uint m, IntPtr w, IntPtr l, out IntPtr r);
    }

    // ---- 開啟：請桌面（檔案總管）自己開，視窗會跑到最前面，環境、權限、錯誤訊息都和點原本的桌面一樣 ----
    static object Call(object o, string n, BindingFlags f, params object[] a) { return o.GetType().InvokeMember(n, f, null, o, a); }
    public static bool Start(string path, bool special) {
      List<object> junk = new List<object>();
      try {
        int pid; GetWindowThreadProcessId(Native.GetShellWindow(), out pid); if (pid == 0) return false; AllowSetForegroundWindow(pid);
        object w = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))); junk.Add(w);
        object[] a = { 0, null, 8, 0, 1 }; ParameterModifier m = new ParameterModifier(5); m[3] = true;   // 8＝桌面
        object d = w.GetType().InvokeMember("FindWindowSW", BindingFlags.InvokeMethod, null, w, a, new[] { m }, null, null); if (d == null) return false; junk.Add(d);
        object doc = Call(d, "Document", BindingFlags.GetProperty); junk.Add(doc); object app = Call(doc, "Application", BindingFlags.GetProperty); junk.Add(app);
        bool link = special || path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);
        Call(app, "ShellExecute", BindingFlags.InvokeMethod, path, "", link ? "" : Path.GetDirectoryName(path), "", 1); return true;
      } catch { return false; }
      finally { for (int i = junk.Count - 1; i >= 0; i--) try { if (junk[i] != null) Marshal.ReleaseComObject(junk[i]); } catch { } }
    }

    // ---- 右鍵：Windows 原本的完整選單，最下面多我們自己的幾項 ----
    public class Extra { public string Name, Group; public bool On; public Action Do; }
    static IContextMenu Get(string path, out IntPtr pidl) {
      uint x; pidl = IntPtr.Zero; if (SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, out x) != 0) return null;
      IShellFolder f; IntPtr c; if (SHBindToParent(pidl, typeof(IShellFolder).GUID, out f, out c) != 0) return null;
      object o; int r = f.GetUIObjectOf(IntPtr.Zero, 1, new[] { c }, typeof(IContextMenu).GUID, IntPtr.Zero, out o); Marshal.ReleaseComObject(f); return r == 0 ? o as IContextMenu : null;
    }
    static string Verb(IContextMenu m, int id) { IntPtr s = Marshal.AllocCoTaskMem(520); try { Marshal.WriteInt16(s, 0); return m.Name(new IntPtr(id), 4, IntPtr.Zero, s, 259) == 0 ? (Marshal.PtrToStringUni(s) ?? "").ToLowerInvariant() : ""; } catch { return ""; } finally { Marshal.FreeCoTaskMem(s); } }
    public static List<string> Verbs(string path) {   // 自我檢查用：選單裡有哪些動作
      List<string> r = new List<string>(); IntPtr p; IContextMenu m = Get(path, out p); if (m == null) return r; IntPtr h = CreatePopupMenu();
      try { m.Query(h, 0, 1, 0x6FFF, 0x90); for (int i = 0; i < GetMenuItemCount(h); i++) { int id = GetMenuItemID(h, i); if (id > 0) r.Add(Verb(m, id - 1)); } } finally { DestroyMenu(h); Marshal.ReleaseComObject(m); CoTaskMemFree(p); } return r;
    }
    public static bool Menu(string path, List<Extra> more, Action open, Action rename) {
      IntPtr pidl; IContextMenu m = null; IntPtr h = IntPtr.Zero; HwndSource own = null;
      try {
        m = Get(path, out pidl); if (m == null) return false; h = CreatePopupMenu(); bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (m.Query(h, 0, 1, 0x6FFF, (uint)(0x80 | (rename != null ? 0x10 : 0) | (shift ? 0x100 : 0))) < 0) return false;
        AppendMenu(h, 0x800, IntPtr.Zero, null); Dictionary<string, IntPtr> subs = new Dictionary<string, IntPtr>();
        for (int i = 0; i < more.Count; i++) if (more[i].Group != null) { IntPtr sub; if (!subs.TryGetValue(more[i].Group, out sub)) { subs[more[i].Group] = sub = CreatePopupMenu(); AppendMenu(h, 0x10, sub, more[i].Group); } AppendMenu(sub, (uint)(more[i].On ? 8 : 0), new IntPtr(0x7000 + i), more[i].Name.Replace("&", "&&")); }
        for (int i = 0; i < more.Count; i++) if (more[i].Group == null) AppendMenu(h, 0, new IntPtr(0x7000 + i), more[i].Name.Replace("&", "&&"));
        IContextMenu2 m2 = m as IContextMenu2; IContextMenu3 m3 = m as IContextMenu3; System.Drawing.Point at = System.Windows.Forms.Cursor.Position;
        own = new HwndSource(new HwndSourceParameters("OhmDeskside menu") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, PositionX = at.X, PositionY = at.Y, Width = 1, Height = 1 });
        own.AddHook(delegate(IntPtr w, int msg, IntPtr wp, IntPtr lp, ref bool done) {   // 「開啟檔案」「傳送到」這些子選單要自己畫
          if (msg != 0x117 && msg != 0x2B && msg != 0x2C && msg != 0x120) return IntPtr.Zero; IntPtr r = IntPtr.Zero;
          try { if (m3 != null) { if (m3.Msg((uint)msg, wp, lp, out r) == 0) done = true; } else if (m2 != null && msg != 0x120 && m2.Msg((uint)msg, wp, lp) == 0) done = true; } catch { } return msg == 0x2B || msg == 0x2C ? new IntPtr(1) : r;
        });
        SetForegroundWindow(own.Handle);
        int id = TrackPopupMenuEx(h, 0x102, at.X, at.Y, own.Handle, IntPtr.Zero); PostMessage(own.Handle, 0, IntPtr.Zero, IntPtr.Zero);
        if (id >= 0x7000) { more[id - 0x7000].Do(); return true; } if (id <= 0) return true;
        string v = Verb(m, id - 1); if (v == "open") { open(); return true; } if (v == "rename") { if (rename != null) rename(); return true; }
        INVOKE k = new INVOKE(); k.size = Marshal.SizeOf(typeof(INVOKE)); k.mask = 0x4000 | 0x20000000 | (shift ? 0x10000000u : 0); k.hwnd = own.Handle; k.verb = k.verbW = new IntPtr(id - 1); k.show = 1; k.at.X = at.X; k.at.Y = at.Y; if (path.IndexOf('\\') > 0) k.dirW = k.dir = Path.GetDirectoryName(path);
        m.Invoke(ref k); return true;
      } catch { return own != null; }
      finally { if (h != IntPtr.Zero) DestroyMenu(h); if (m != null) Marshal.ReleaseComObject(m); if (own != null) { HwndSource o = own; System.Windows.Threading.DispatcherTimer t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) }; t.Tick += delegate { t.Stop(); o.Dispose(); }; t.Start(); } }
    }

    // ---- 拖東西到圖示上：直接用 Windows 自己的規則（丟到資料夾＝搬進去，丟到程式＝用它開，丟到回收筒＝刪除）----
    [ComImport, Guid("00000122-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDropTarget {
      [PreserveSig] int DragEnter(System.Runtime.InteropServices.ComTypes.IDataObject d, uint k, Native.POINT p, ref uint e); [PreserveSig] int DragOver(uint k, Native.POINT p, ref uint e); [PreserveSig] int DragLeave(); [PreserveSig] int Drop(System.Runtime.InteropServices.ComTypes.IDataObject d, uint k, Native.POINT p, ref uint e);
    }
    static IDropTarget Target(string path) {
      uint x; IntPtr pidl = IntPtr.Zero, c; IShellFolder f; if (SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, out x) != 0) return null; try { if (SHBindToParent(pidl, typeof(IShellFolder).GUID, out f, out c) != 0) return null; object o; int r = f.GetUIObjectOf(IntPtr.Zero, 1, new[] { c }, typeof(IDropTarget).GUID, IntPtr.Zero, out o); Marshal.ReleaseComObject(f); return r == 0 ? o as IDropTarget : null; } finally { if (pidl != IntPtr.Zero) CoTaskMemFree(pidl); }
    }
    // drop＝false 只問「放在這裡會怎樣」：0 不行、1 複製、2 搬移、4 連結
    public static uint Give(string path, string[] files, int keys, bool drop) {
      IDropTarget t = null; try {
        t = Target(path); if (t == null || files == null || files.Length == 0) return 0; DataObject d = new DataObject(); System.Collections.Specialized.StringCollection c = new System.Collections.Specialized.StringCollection(); c.AddRange(files); d.SetFileDropList(c); System.Runtime.InteropServices.ComTypes.IDataObject raw = (System.Runtime.InteropServices.ComTypes.IDataObject)d; Native.POINT p = new Native.POINT(); p.X = System.Windows.Forms.Cursor.Position.X; p.Y = System.Windows.Forms.Cursor.Position.Y; uint k = (uint)keys | 1, e = 7;
        if (t.DragEnter(raw, k, p, ref e) != 0) return 0; if (!drop || e == 0) { t.DragLeave(); return e; } uint z = 7; t.DragOver(k, p, ref z); uint done = 7; t.Drop(raw, k, p, ref done); return e;
      } catch { return 0; } finally { if (t != null) Marshal.ReleaseComObject(t); }
    }
    public static bool Trash(string path) { FILEOP o = new FILEOP { func = 3, from = path + "\0", flags = 0x50 }; return SHFileOperation(ref o) == 0 && o.aborted == 0; }

    // ---- 改名：副檔名不會被改掉，和桌面一樣可以在檔案總管按 Ctrl+Z 還原 ----
    public static bool Move(string from, string to) { FILEOP o = new FILEOP { func = 4, from = from + "\0", to = to + "\0", flags = 0x40 }; return SHFileOperation(ref o) == 0 && o.aborted == 0; }
    public static void Rename(Item i, ShelfView shelf, Settings set) {
      string dir = Path.GetDirectoryName(i.Path), tail = i.Folder ? "" : Path.GetExtension(i.Path), was = i.Folder ? i.File : Path.GetFileNameWithoutExtension(i.File);
      Ask(was, Lang.T("新名稱，按 Enter；Esc 取消", "New name, press Enter. Esc to cancel"), delegate(string n) {
        if (n == was) return null; if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return Lang.T("名稱不能有 \\ / : * ? \" < > |", "A name cannot contain \\ / : * ? \" < > |"); string to = Path.Combine(dir, n + tail);
        if (!string.Equals(to, i.Path, StringComparison.OrdinalIgnoreCase) && (File.Exists(to) || Directory.Exists(to))) return Lang.T("已經有同名的了", "That name is taken");
        string tab; bool pin = set.pinned.TryGetValue(i.File, out tab); if (Move(i.Path, to)) { if (pin) { set.pinned.Remove(i.File); set.pinned[n + tail] = tab; } foreach (List<string> k in set.kits.Values) for (int q = 0; q < k.Count; q++) if (string.Equals(k[q], i.Path, StringComparison.OrdinalIgnoreCase)) k[q] = to; shelf.Save(); } return null;
      });
    }
    // 小小的輸入窗：回 null 就關掉，回一句話就顯示那句
    public static void Ask(string was, string tip, Func<string, string> done) {
      TextBox b = new TextBox { Text = was, FontSize = 16, Width = 340, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center };
      TextBlock t = Look.Text(tip, 12.5, "#A6FFFFFF", FontWeights.Normal); t.Margin = new Thickness(0, 0, 0, 8); StackPanel s = new StackPanel(); s.Children.Add(t); s.Children.Add(b);
      Border c = new Border { Child = s, Padding = new Thickness(18, 14, 18, 14), CornerRadius = new CornerRadius(14), Background = Look.B("#F2171C28"), BorderBrush = Look.B("#66E9B27C"), BorderThickness = new Thickness(1) }; c.Resources.MergedDictionaries.Add(Look.Res()); System.Drawing.Point at = System.Windows.Forms.Cursor.Position;
      Window w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, SizeToContent = SizeToContent.WidthAndHeight, Content = c, WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000 }; bool gone = false; w.Closing += delegate { gone = true; };
      b.KeyDown += delegate(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { w.Close(); return; } if (e.Key != Key.Enter) return; string n = b.Text.Trim(); if (n == "") { w.Close(); return; } string no = done(n); if (no != null) { t.Text = no; return; } w.Close();
      };
      w.Deactivated += delegate { if (!gone) w.Close(); };
      w.ContentRendered += delegate { Native.SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, at.X + 8, at.Y + 8, 0, 0, 0x15); };
      w.Show(); w.Activate(); b.Focus(); b.SelectAll();
    }
  }
}
