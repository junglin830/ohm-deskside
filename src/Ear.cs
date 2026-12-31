// OhmDeskside - 聽話：這台電腦有 Python＋faster-whisper 模型時，用 Whisper 聽（準很多，一樣不連網、不存錄音）。沒有就沿用 Windows 內建語音
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;

namespace OhmDeskside {
  class Ear {
    static string py; static bool looked;
    static string Python() {
      if (looked) return py; looked = true;
      try {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), hub = Path.Combine(home, @".cache\huggingface\hub\models--Systran--faster-whisper-small\snapshots"), root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Python");
        if (!Directory.Exists(hub) || !Directory.Exists(root)) return null;
        py = Directory.GetDirectories(root, "Python3*").Where(delegate(string x) { return File.Exists(Path.Combine(x, "python.exe")) && Directory.Exists(Path.Combine(x, @"Lib\site-packages\faster_whisper")) && File.Exists(Path.Combine(x, @"Lib\site-packages\sounddevice.py")); }).Select(delegate(string x) { return Path.Combine(x, "python.exe"); }).LastOrDefault();
      } catch { } return py;
    }
    public static bool Can { get { return Python() != null; } }
    Process p; volatile bool over; Rec rec; readonly BlockingCollection<byte[]> line = new BlockingCollection<byte[]>(); readonly Stopwatch clock = Stopwatch.StartNew();
    public Action<char, string> Said;   // L 音量、D 完全沒聲音（靜音中）、T 講完了在想、F 聽到的字、N 沒聽到、E 錯誤
    public double Top = -120; int frames; double first = -1; bool dead;
    // 先收音、再開辨識程式：按下去馬上講也不會漏掉開頭
    public bool Start(IEnumerable<string> songs, string wav) { return Start(songs, wav, null); }
    bool guard; public bool Dead { get { return dead; } }
    public bool Start(IEnumerable<string> songs, string wav, string more) { guard = more != null;
      try {
        rec = new Rec { Got = Sound, Bad = delegate(string s) { Tell('E', "麥克風打不開：" + s); } }; rec.Start(wav);
        string f = Path.Combine(Store.Dir, "ear.py"), j = Path.Combine(Store.Dir, "ear_songs.json"); using (Stream a = typeof(Ear).Assembly.GetManifestResourceStream("ear.py")) using (Stream b = File.Create(f)) a.CopyTo(b);
        File.WriteAllText(j, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(songs.ToArray()), new UTF8Encoding(false));
        p = new Process { StartInfo = new ProcessStartInfo(Python(), "\"" + f + "\" --songs \"" + j + "\" --pipe 1 " + more) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 }, EnableRaisingEvents = true };
        p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data == null) { if (!over) Tell('E', ""); return; } if (e.Data.Length > 0) { if (e.Data[0] == 'T' && !guard) rec.Stop(); Tell(e.Data[0], e.Data.Length > 2 ? e.Data.Substring(2) : ""); } };
        p.Start(); p.BeginOutputReadLine();
        new Thread(delegate() { try { Stream o = p.StandardInput.BaseStream; foreach (byte[] b in line.GetConsumingEnumerable()) { o.Write(b, 0, b.Length); o.Flush(); if (b[0] == (byte)'Q') break; } } catch { } }) { IsBackground = true }.Start(); return true;
      } catch (Exception e) { over = true; if (rec != null) rec.Stop(); Program.Log("ear " + e.Message); return false; }
    }
    void Sound(byte[] b) {
      if (over) return; double s = 0; for (int i = 0; i + 1 < b.Length; i += 2) { double v = (short)(b[i] | b[i + 1] << 8) / 32768.0; s += v * v; } double db = 10 * Math.Log10(s / Math.Max(1, b.Length / 2) + 1e-12); Top = Math.Max(Top, db); if (frames++ == 0) first = clock.ElapsedMilliseconds;
      byte[] m = new byte[b.Length + 5]; m[0] = (byte)'A'; BitConverter.GetBytes(b.Length).CopyTo(m, 1); b.CopyTo(m, 5); line.Add(m); Tell('L', ((int)Math.Min(100, Math.Max(0, (db + 60) * 2))).ToString()); if (frames == 12 && Top < -85) { dead = true; Tell('D', "1"); } else if (dead && db > -80) { dead = false; Tell('D', "0"); }
    }
    void Tell(char k, string s) { if (over) return; if ("FNESY".IndexOf(k) >= 0) { over = true; if (rec != null) rec.Stop(); Program.Log("ear " + k + " 收音 " + first + " 毫秒後開始，最大 " + Top.ToString("0") + " dB，共 " + (clock.ElapsedMilliseconds / 1000.0).ToString("0.0") + " 秒 " + s); } if (Said != null) Said(k, s); }
    public void Mark(bool quiet) { line.Add(new byte[] { (byte)'G', (byte)(quiet ? '1' : '0') }); }   // 鈴聲停一下／繼續
    public void Finish() { ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); rec.Stop(); line.Add(new byte[] { (byte)'Z' }); }); }   // 話尾再多收一點
    public void Kill() { over = true; if (rec != null) rec.Stop(); line.Add(new byte[] { (byte)'Q' }); }
  }

  // 錄音：Windows 的 waveIn，16k 單聲道，每 0.1 秒交一段。只在記憶體裡，不存檔
  class Rec {
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct Fmt { public short tag, ch; public int rate, bytes; public short align, bits, extra; }
    [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, int dev, ref Fmt f, IntPtr cb, IntPtr inst, int flags);
    [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int size); [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int size); [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h); [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h); [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
    public Action<byte[]> Got; public Action<string> Bad; volatile bool stop; const int Size = 3200, Head = 48, Count = 10;
    public void Start(string wav) { new Thread(delegate() { try { if (wav == null) Mic(); else Wav(wav); } catch (Exception e) { if (Bad != null) Bad(e.Message); } }) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start(); }
    public void Stop() { stop = true; }
    void Mic() {
      using (AutoResetEvent ev = new AutoResetEvent(false)) {
        Fmt f = new Fmt { tag = 1, ch = 1, rate = 16000, bytes = 32000, align = 2, bits = 16 }; IntPtr h; int r = waveInOpen(out h, -1, ref f, ev.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000); if (r != 0) { if (Bad != null) Bad("代碼 " + r); return; }
        IntPtr[] hd = new IntPtr[Count]; for (int i = 0; i < Count; i++) { IntPtr m = Marshal.AllocHGlobal(Head + Size); for (int k = 0; k < Head; k += 8) Marshal.WriteInt64(m, k, 0); Marshal.WriteIntPtr(m, 0, IntPtr.Add(m, Head)); Marshal.WriteInt32(m, 8, Size); hd[i] = m; waveInPrepareHeader(h, m, Head); waveInAddBuffer(h, m, Head); }
        waveInStart(h); int at = 0; while (!stop) { ev.WaitOne(300); while (!stop && (Marshal.ReadInt32(hd[at], 24) & 1) != 0) { int n = Marshal.ReadInt32(hd[at], 12); byte[] b = new byte[n]; Marshal.Copy(IntPtr.Add(hd[at], Head), b, 0, n); if (n > 0) Got(b); waveInAddBuffer(h, hd[at], Head); at = (at + 1) % Count; } }
        waveInReset(h); foreach (IntPtr m in hd) { waveInUnprepareHeader(h, m, Head); Marshal.FreeHGlobal(m); } waveInClose(h);
      }
    }
    void Wav(string f) {   // 檢查用：照真人速度餵音檔，一開始就講、前面不留空白
      byte[] a = File.ReadAllBytes(f); int at = 12; while (BitConverter.ToInt32(a, at) != 0x61746164) at += 8 + BitConverter.ToInt32(a, at + 4); at += 8; Random q = new Random(1); while (!stop) { byte[] b = new byte[Size]; for (int i = 0; i < Size; i += 2) { int v = at + i + 1 < a.Length ? (short)(a[at + i] | a[at + i + 1] << 8) : 0; v = Math.Max(-32768, Math.Min(32767, v + q.Next(-40, 41))); b[i] = (byte)v; b[i + 1] = (byte)(v >> 8); } at += Size; Got(b); Thread.Sleep(100); }
    }
  }
}