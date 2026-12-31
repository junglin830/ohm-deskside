// OhmDeskside - Windows 呼叫：釘在桌面、讀圖示、讀桌布
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OhmDeskside {
  static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr hwnd, after; public int x, y, cx, cy; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAPINFOHEADER { public int size, w, h; public short planes, bits; public int comp, img, xp, yp, used, imp; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int type, w, h, wb; public short planes, bits; public IntPtr p; }

    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc e, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint k);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, uint f);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr o, int n, out BITMAP b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint s, uint n, byte[] bits, ref BITMAPINFOHEADER bi, uint u);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string p, IntPtr c, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int a, int n, StringBuilder s, int f);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] public static extern int StrCmpLogicalW(string a, string b);

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int flags, out IntPtr bmp); }

    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper {
      void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string m, [MarshalAs(UnmanagedType.LPWStr)] string w);
      [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string m);
      [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint i);
      uint GetMonitorDevicePathCount();
      RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string m);
      void SetBackgroundColor(uint c);
      uint GetBackgroundColor();
      void SetPosition(int p);
    }

    [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, IntPtr x);
    public static void VoiceType() { keybd_event(0x5B, 0, 0, IntPtr.Zero); keybd_event(0x48, 0, 0, IntPtr.Zero); keybd_event(0x48, 0, 2, IntPtr.Zero); keybd_event(0x5B, 0, 2, IntPtr.Zero); }   // Win+H：Windows 內建的語音輸入
    public static double ScaleAt(int x, int y) {
      try { uint a, b; POINT p; p.X = x; p.Y = y; GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out a, out b); return a / 96.0; }
      catch { return 1; }
    }

    // ---- 桌面本身的圖示清單 ----
    static IntPtr IconList() {
      IntPtr found = IntPtr.Zero;
      EnumWindows(delegate(IntPtr h, IntPtr l) {
        IntPtr v = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (v == IntPtr.Zero) return true;
        found = FindWindowEx(v, IntPtr.Zero, "SysListView32", null);
        return found == IntPtr.Zero;
      }, IntPtr.Zero);
      return found;
    }
    public static void ShowDesktopIcons(bool on) { IntPtr h = IconList(); if (h != IntPtr.Zero) ShowWindowAsync(h, on ? 5 : 0); }
    public static bool DesktopIconsShown() { IntPtr h = IconList(); return h != IntPtr.Zero && IsWindowVisible(h); }

    // ---- 圖示（圖片類給縮圖）----
    public static BitmapSource Icon(string path, int px, bool thumb) {
      IntPtr bmp = IntPtr.Zero;
      try {
        IShellItemImageFactory f;
        SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out f);
        SIZE s; s.W = px; s.H = px;
        int hr = f.GetImage(s, thumb ? 0 : 4, out bmp);
        Marshal.ReleaseComObject(f);
        if (hr != 0 || bmp == IntPtr.Zero) return null;
        BITMAP b; GetObject(bmp, Marshal.SizeOf(typeof(BITMAP)), out b);
        BITMAPINFOHEADER bi = new BITMAPINFOHEADER();
        bi.size = Marshal.SizeOf(typeof(BITMAPINFOHEADER)); bi.w = b.w; bi.h = -b.h; bi.planes = 1; bi.bits = 32;
        byte[] d = new byte[b.w * b.h * 4];
        IntPtr dc = GetDC(IntPtr.Zero);
        GetDIBits(dc, bmp, 0, (uint)b.h, d, ref bi, 0);
        ReleaseDC(IntPtr.Zero, dc);
        bool alpha = false;
        for (int i = 3; i < d.Length; i += 4) if (d[i] != 0) { alpha = true; break; }
        if (!alpha) for (int i = 3; i < d.Length; i += 4) d[i] = 255;
        BitmapSource r = BitmapSource.Create(b.w, b.h, 96, 96, PixelFormats.Pbgra32, null, d, b.w * 4);
        r.Freeze(); return r;
      } catch { return null; }
      finally { if (bmp != IntPtr.Zero) DeleteObject(bmp); }
    }

    // ---- 桌布 ----
    public static void SetWallpaper(System.Drawing.Rectangle mon, string file) {   // 只換這一個螢幕，填滿
      object o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")));
      try {
        IDesktopWallpaper w = (IDesktopWallpaper)o; uint n = w.GetMonitorDevicePathCount(); bool hit = false;
        for (uint i = 0; i < n; i++) { string id = w.GetMonitorDevicePathAt(i); RECT r; try { r = w.GetMonitorRECT(id); } catch { continue; } if (r.L == mon.Left && r.T == mon.Top) { w.SetWallpaper(id, file); hit = true; } }
        if (!hit) throw new InvalidOperationException(Lang.T("找不到這個螢幕", "Screen not found"));
        w.SetPosition(4);
      } finally { Marshal.ReleaseComObject(o); }
    }
    public static string Pretend;   // 只給離屏檢查圖用
    public static string WallpaperFor(System.Drawing.Rectangle mon) {
      if (Pretend != null) return Pretend;
      try {
        object o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")));
        IDesktopWallpaper w = (IDesktopWallpaper)o; uint n = w.GetMonitorDevicePathCount(); string hit = null;
        for (uint i = 0; i < n && hit == null; i++) {
          string id = w.GetMonitorDevicePathAt(i);
          try { RECT r = w.GetMonitorRECT(id); if (r.L == mon.Left && r.T == mon.Top) hit = w.GetWallpaper(id); } catch { }
        }
        Marshal.ReleaseComObject(o);
        if (!string.IsNullOrEmpty(hit) && System.IO.File.Exists(hit)) return hit;
      } catch { }
      StringBuilder s = new StringBuilder(520);
      SystemParametersInfo(0x73, 520, s, 0);
      return System.IO.File.Exists(s.ToString()) ? s.ToString() : null;
    }
  }
}
