// OhmDeskside - 傳統雙鈴圓鐘：指針、鐘面、底座上的鍵，和「叫醒時最大聲」
using System;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OhmDeskside {
  // 指針。原點在鐘面中心，單位是鐘面半徑 80
  class AnalogHands : FrameworkElement {
    int h = -1, m, s, day; double alarm = -1; readonly bool plain;
    static Brush G(string a, string b, double x) { LinearGradientBrush g = new LinearGradientBrush(Look.C(a), Look.C(b), new Point(0, 0), new Point(x, 1 - x)); g.Freeze(); return g; }
    static Geometry P(string p) { Geometry g = Geometry.Parse(p); g.Freeze(); return g; }
    static readonly Brush Blue = G("#5A6E9E", "#141C33", 1), Red = G("#E2503C", "#A11C12", 1), Gold = G("#F6D58C", "#94601F", 1), Dark = Look.B("#47201408"), Face1 = G("#FFFBEFD2", "#FFE9DDBE", .5);
    static readonly Geometry Hour = P("M-2.6,9 L-2.1,-24 C-8.4,-28 -6.4,-36 0,-47 C6.4,-36 8.4,-28 2.1,-24 L2.6,9 C2.6,12.5 -2.6,12.5 -2.6,9 Z"), Min = P("M-2.1,12 L-1.5,-46 C-5,-50 -3.8,-56 0,-69 C3.8,-56 5,-50 1.5,-46 L2.1,12 C2.1,15 -2.1,15 -2.1,12 Z"), Sec = P("M-.55,20 L-.4,-70 L.4,-70 L.55,20 Z M0,13 A4.2,4.2 0 1 1 0,21.4 A4.2,4.2 0 1 1 0,13 Z"), Bell = P("M-.7,4 L-.7,-30 L-3.4,-30 L0,-39 L3.4,-30 L.7,-30 L.7,4 Z");
    public AnalogHands(double size, bool dial) { Width = Height = size; plain = dial; IsHitTestVisible = false; }
    public void Set(DateTime t, DateTime next) { double a = next < DateTime.MaxValue && (next - t).TotalHours < 24 ? (next.Hour % 12 + next.Minute / 60.0) * 30 : -1; if (h == t.Hour && m == t.Minute && s == t.Second && a == alarm) return; h = t.Hour; m = t.Minute; s = t.Second; day = t.Day; alarm = a; InvalidateVisual(); }
    void Hand(DrawingContext d, Geometry g, double a, Brush b, double lift) { d.PushTransform(new TranslateTransform(lift * .45, lift)); d.PushTransform(new RotateTransform(a)); d.DrawGeometry(Dark, null, g); d.Pop(); d.Pop(); d.PushTransform(new RotateTransform(a)); d.DrawGeometry(b, null, g); d.Pop(); }
    protected override void OnRender(DrawingContext d) {
      if (h < 0) return; double k = Width / 160; d.PushTransform(new MatrixTransform(k, 0, 0, k, Width / 2, Height / 2));
      if (plain) { d.DrawEllipse(Gold, null, new Point(), 80, 80); d.DrawEllipse(Look.B("#8C5A1E"), null, new Point(), 72, 72); d.DrawEllipse(Face1, null, new Point(), 70, 70); Pen p = new Pen(Look.B("#2A2018"), 5); p.Freeze(); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6, x = Math.Sin(a), y = -Math.Cos(a), r = i % 3 == 0 ? 48 : 56; d.DrawLine(p, new Point(x * r, y * r), new Point(x * 64, y * 64)); } }
      else { d.DrawRoundedRectangle(Look.B("#FFFDF6"), new Pen(Look.B("#8C6A3E"), .8), new Rect(21, -8, 20, 16), 2, 2); FormattedText f = new FormattedText(day.ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Num, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 12, Look.B("#2A2018"), 1.25); d.DrawText(f, new Point(31 - f.Width / 2, -f.Height / 2)); }
      if (alarm >= 0 && !plain) Hand(d, Bell, alarm, Gold, 1.2);
      Hand(d, Hour, (h % 12 + m / 60.0) * 30, Blue, 2); Hand(d, Min, (m + s / 60.0) * 6, Blue, 2.8); if (!plain) Hand(d, Sec, s * 6, Red, 3.6); d.DrawEllipse(Dark, null, new Point(.8, 1.8), 5, 5); d.DrawEllipse(Gold, null, new Point(), 4.6, 4.6); d.DrawEllipse(Look.B("#7A4A18"), null, new Point(), 1.3, 1.3); d.Pop();
    }
  }

  // 電腦的總音量：響鈴時拉到最大、解除靜音，按停之後還原。中途當掉的話，下次開程式會補還原
  static class Loud {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Finder1 { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFind { [PreserveSig] int X1(int a, int b, out IntPtr c); [PreserveSig] int Default(int flow, int role, out IDev d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int Props(int mode, out IProps p); }
    [StructLayout(LayoutKind.Sequential)] struct Key { public Guid id; public int pid; } [StructLayout(LayoutKind.Sequential)] struct Var { public short vt; public short a, b, c; public IntPtr p, q; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IProps { [PreserveSig] int X1(out int n); [PreserveSig] int X2(int i, out Key k); [PreserveSig] int Get(ref Key k, out Var v); }
    // Windows 現在用哪一支麥克風
    public static string MicName() { try { IDev d; if (((IFind)new Finder1()).Default(1, 1, out d) != 0) return ""; IProps p; if (d.Props(0, out p) != 0) return ""; Key k = new Key { id = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 }; Var v; if (p.Get(ref k, out v) != 0 || v.vt != 31) return ""; return Marshal.PtrToStringUni(v.p); } catch { return ""; } }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVol {
      [PreserveSig] int X1(IntPtr n); [PreserveSig] int X2(IntPtr n); [PreserveSig] int X3(out int n); [PreserveSig] int X4(float v, IntPtr g); [PreserveSig] int Set(float v, IntPtr g); [PreserveSig] int X5(out float v); [PreserveSig] int Get(out float v); [PreserveSig] int X6(int c, float v, IntPtr g); [PreserveSig] int X7(int c, float v, IntPtr g); [PreserveSig] int X8(int c, out float v); [PreserveSig] int X9(int c, out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    // 麥克風靜音中：按了聽話就先打開，聽完設回靜音。中途當掉，下次開程式會補設回去
    static string Hushed { get { return Path.Combine(Store.Dir, "mic_muted.txt"); } }
    public static void MicOpen() { try { IVol a = Vol(1); bool m; if (a == null || a.GetMute(out m) != 0 || !m) return; File.WriteAllText(Hushed, "1"); a.SetMute(false, IntPtr.Zero); } catch { } }
    public static void MicShut() { try { if (!File.Exists(Hushed)) return; IVol a = Vol(1); if (a != null && a.SetMute(true, IntPtr.Zero) == 0) File.Delete(Hushed); } catch { } }
    static IVol Vol() { return Vol(0); }
    static IVol Vol(int flow) { IDev d; if (((IFind)new Finder1()).Default(flow, 1, out d) != 0) return null; Guid g = typeof(IVol).GUID; object o; return d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? (IVol)o : null; }
    static string Note { get { return Path.Combine(Store.Dir, "volume.txt"); } } static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    public static bool Read(out float v, out bool mute) { v = 0; mute = false; try { IVol a = Vol(); return a != null && a.Get(out v) == 0 && a.GetMute(out mute) == 0; } catch { return false; } }
    public static void Up(float to) { try { IVol a = Vol(); float v; bool m; if (a == null || a.Get(out v) != 0 || a.GetMute(out m) != 0) return; if (!File.Exists(Note)) File.WriteAllText(Note, v.ToString("0.####", C) + "|" + (m ? "1" : "0") + "|" + to.ToString("0.####", C)); a.SetMute(false, IntPtr.Zero); a.Set(to, IntPtr.Zero); } catch { } }
    public static void Down() { MicShut(); try { if (!File.Exists(Note)) return; string[] p = File.ReadAllText(Note).Split('|'); File.Delete(Note); IVol a = Vol(); float v; if (a == null || a.Get(out v) != 0) return; if (Math.Abs(v - float.Parse(p[2], C)) > .015) return; a.Set(float.Parse(p[0], C), IntPtr.Zero); a.SetMute(p[1] == "1", IntPtr.Zero); } catch { } }   // 響的時候自己調過音量，就照他調的
  }

  partial class SpeakerView {
    // 圓鐘站在數位鐘上面：原圖的小木座裁掉（Cut），縮成 Rk 倍，腳踩在喇叭頂邊（Up）
    public const double RW = 270, RH = 340, Cut = 246.8, Rk = .88, Up = 209; public bool Round { get { return Now.Round; } } Grid round1; readonly AnalogHands hands = new AnalogHands(160, false), hands2 = new AnalogHands(54, true) { Visibility = Visibility.Collapsed }; readonly Image shell3 = new Image { Width = RW, Height = RH, Stretch = Stretch.Fill, IsHitTestVisible = true }, glass3 = new Image { Width = 160, Height = 160, IsHitTestVisible = false };
    readonly TextBlock line3 = Look.Text("", 12.5, "#FFEFD0", FontWeights.Medium); readonly LedLine bar3 = new LedLine { Height = 9, Width = 214 }; MetalKey play3, mic3, bell3; readonly StackPanel keys3 = new StackPanel { Orientation = Orientation.Horizontal }, wake3 = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
    static BitmapImage Pic(string name, int tall) { BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; if (tall > 0) b.DecodePixelHeight = tall; b.StreamSource = typeof(SpeakerView).Assembly.GetManifestResourceStream(name); b.EndInit(); b.Freeze(); return b; }
    Grid RoundBody() {
      Grid g = new Grid { Width = RW, Height = RH, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; RenderOptions.SetBitmapScalingMode(shell3, BitmapScalingMode.HighQuality); RenderOptions.SetBitmapScalingMode(glass3, BitmapScalingMode.HighQuality); shell3.CacheMode = new BitmapCache(3) { EnableClearType = false }; glass3.CacheMode = new BitmapCache(3);   /* 秒針每秒動，鐘身不用跟著重縮 */ g.Children.Add(shell3); Put(g, hands, 55, 72); Put(g, glass3, 55, 72);
      g.Clip = new RectangleGeometry(new Rect(-20, -20, RW + 40, Cut + 20)); g.LayoutTransform = new ScaleTransform(Rk, Rk); g.Margin = new Thickness((W - RW * Rk) / 2, 0, 0, 0);   // 下面這排字和鍵改用數位鐘的，裁掉就看不到也按不到
      Put(g, new Border { Width = 232, Height = 25, CornerRadius = new CornerRadius(3), Background = PaneFill, BorderBrush = PaneEdge, BorderThickness = new Thickness(1), IsHitTestVisible = false }, 19, 257.5); line3.MaxWidth = 214; line3.TextTrimming = TextTrimming.CharacterEllipsis; line3.IsHitTestVisible = false; Put(g, line3, 28, 257.5); Put(g, bar3, 28, 272.5); bar3.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; bar3.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (bar3.Show) Radio.Part = Math.Max(0, Math.Min(.99, e.GetPosition(bar3).X / bar3.Width)); };
      Thickness gap = new Thickness(5, 0, 0, 0); mic3 = new MetalKey(38, 25, GMic, null, false, "", Mic); bell3 = new MetalKey(38, 25, GBell, null, false, Lang.T("鬧鐘", "Alarms"), delegate { Toggle(1); }) { Margin = gap }; play3 = new MetalKey(48, 25, GPlay, null, true, Lang.T("播放／暫停", "Play / pause"), Radio.Toggle) { Margin = gap }; keys3.Children.Add(mic3); keys3.Children.Add(bell3); keys3.Children.Add(play3); keys3.Children.Add(new MetalKey(38, 25, GNext, null, false, Lang.T("下一首", "Next"), Radio.Next) { Margin = gap }); keys3.Children.Add(new MetalKey(38, 25, GList, null, false, Lang.T("歌單", "Music"), delegate { Toggle(0); }) { Margin = gap }); Put(g, keys3, 25, 291);
      wake3.Children.Add(new MetalKey(90, 25, null, Lang.T("停止", "Stop"), true, null, delegate { StopRing(true); })); wake3.Children.Add(new MetalKey(125, 25, null, Lang.T("再等 5 分鐘", "5 more minutes"), false, null, delegate { Snooze(5); }) { Margin = gap }); Put(g, wake3, 25, 291);
      g.MouseWheel += delegate(object o, MouseWheelEventArgs e) { Radio.Volume += e.Delta / 120.0 * .04; Save(); Tell(Lang.T("音量 ", "Volume ") + Math.Round(Data.volume * 100) + "%", 2); e.Handled = true; }; shell3.ToolTip = Lang.T("按鐘面：播放／暫停。滾輪：音量。抓著可以搬", "Click the dial: play / pause. Wheel: volume. Drag to move"); ToolTipService.SetInitialShowDelay(shell3, 1200); g.RenderTransformOrigin = new Point(.5, .72); return g;
    }
    // ---- 聽話：按一下開始聽，小螢幕即時顯示音量和聽到的字；講完再按一次也會先聽完 ----
    DateTime askUntil; bool asked, got, ending; int loudest, level; string guess = ""; DateTime drawn; string micName = "";
    bool Asking(DateTime now) { return asked && !got && now < askUntil && Ringing == null; }
    string AskLine { get { return deaf && !ending ? Lang.T("沒聲音！點一下麥克風的觸控條", "Muted: tap the mic") : guess != "" ? Lang.T("聽到：", "Heard: ") + guess : ending ? Lang.T("好，我想一下", "One moment") : Lang.T("正在聽 ", "Listening ") + new string('\u258C', Math.Min(12, level / 6)) + (level < 6 ? Lang.T("請說", "speak now") : ""); } }
    void Mic() {
      DateTime now = DateTime.Now; if (ear != null) { if (ending) { EarOff(); Tell(Lang.T("麥克風已關掉", "Microphone off"), 3); } else { ending = true; ear.Finish(); Face(); } return; }
      if (Live && !Data.voice && Ringing == null && Ear.Can && EarOn(null)) return; if (!Data.voice) { asked = true; got = ending = false; guess = ""; loudest = level = 0; askUntil = now.AddSeconds(15); Ears(true); if (!Data.voice) { asked = false; return; } freeUntil = askUntil; sayUntil = now; micName = Live ? Loud.MicName() : ""; Save(); Face(); AskCheck(askUntil); return; }
      if (Asking(now) && !ending) { ending = true; if (Live) voice.Finish(); Data.voice = false; MicTip(); Save(); freeUntil = askUntil = now.AddSeconds(5); Face(); AskCheck(askUntil); return; }
      asked = false; Ears(false); Save();
    }
    // ---- Whisper：聽一句就關，錯的不亂設 ----
    Ear ear; bool deaf; public bool EarOn(string wav) {
      Ear e = new Ear(); e.Said = delegate(char k, string s) { Dispatcher.BeginInvoke(new Action(delegate { if (ear == e) EarSaid(k, s); })); }; if (Live) Loud.MicOpen(); if (!e.Start(Data.tracks.Select(delegate(Track t) { return t.name; }), wav)) { if (Live) Loud.MicShut(); return false; }
      ear = e; asked = true; got = ending = deaf = false; guess = ""; loudest = level = 0; askUntil = DateTime.Now.AddSeconds(45); sayUntil = DateTime.Now; micName = Live ? Loud.MicName() : ""; Radio.Gain = .06; MicTip(); Face(); AskCheck(askUntil); return true;
    }
    void EarOff() { if (ear == null) return; ear.Kill(); ear = null; if (Live) Loud.MicShut(); asked = false; guess = ""; if (Ringing == null) Radio.Gain = 1; MicTip(); Face(); }
    void EarSaid(char k, string s) {
      if (k == 'D') { deaf = s == "1"; Face(); return; } if (k == 'L') { int.TryParse(s, out level); loudest = Math.Max(loudest, level); if ((DateTime.Now - drawn).TotalMilliseconds > 110) { drawn = DateTime.Now; Face(); } return; }
      if (k == 'T') { ending = true; Face(); return; } if (k == 'N') { EarOff(); AskFail(); return; }
      if (k == 'E') { EarOff(); Program.Log("ear " + s); Tell(s.StartsWith("麥克風") ? s : Lang.T("聽話程式出錯，請再按一次", "Listening failed, try again"), 8); return; } if (k != 'F') return;
      EarOff(); DateTime now = DateTime.Now; Order o = Hear.Parse(s, now, Data.tracks, Data.lists); s = s.TrimEnd('。', '.'); if (o.Do != "") { got = true; Run(o, now, true); } else { Tell(Lang.T("聽到「" + s + "」，沒有設定", "Heard \"" + s + "\", nothing was set"), 12); if (Live && Lang.Zh) voice.Say("我聽到，" + s + "。這句我不會做，沒有設定"); }
    }
    void AskCheck(DateTime when) { if (!Live) return; DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(200, (when - DateTime.Now).TotalMilliseconds + 60)) }; t.Tick += delegate { t.Stop(); if (!asked || got || askUntil != when) return; EarOff(); AskFail(); }; t.Start(); }
    void AskFail() { asked = false; string s = loudest < 4 ? Lang.T("沒收到聲音，麥克風可能還在靜音，點一下它的觸控條：", "No sound from the microphone: ") + micName : Lang.T("沒聽懂，沒有設定。請再按一次麥克風說", "Not understood, nothing was set. Try again"); Tell(s, 12); if (Live && Lang.Zh) voice.Say(loudest < 4 ? "沒收到聲音，麥克風可能還在靜音" : "沒聽懂，沒有設定，請再說一次"); }
    void AskWire() {
      voice.Level = delegate(int v) { Dispatcher.BeginInvoke(new Action(delegate { level = v; loudest = Math.Max(loudest, v); if (Asking(DateTime.Now) && (DateTime.Now - drawn).TotalMilliseconds > 110) { drawn = DateTime.Now; Face(); } })); };
      voice.Guess = delegate(string s) { Dispatcher.BeginInvoke(new Action(delegate { if (!Asking(DateTime.Now)) return; guess = s; Face(); })); };
      voice.Missed = delegate(string s) { Dispatcher.BeginInvoke(new Action(delegate { if (!Asking(DateTime.Now)) return; guess = ""; if (ending) { AskFail(); return; } Tell(Lang.T("沒聽清楚，請再說一次", "Sorry, again please"), 2); askUntil = freeUntil = DateTime.Now.AddSeconds(12); AskCheck(askUntil); })); };
    }
    void DialClick() { Point p = Mouse.GetPosition(round1); if ((p - new Point(135, 152)).Length < 92) Radio.Toggle(); }
    void RoundFace(DateTime now, DateTime next, bool song, bool show, double part) {
      hands.Set(now, next); hands2.Set(now, next); line3.Text = Focusing && Ringing == null && now >= sayUntil ? FocusSay + "　" + FocusClock(now) : line.Text; play3.Draw(Radio.Playing ? GPause : GPlay); bell3.Lamp(next < DateTime.MaxValue ? "#FFC184" : null); mic3.Lamp(Data.voice || ear != null ? "#8FF0C8" : null); mic3.ToolTip = mic.ToolTip; wake3.Visibility = Ringing != null ? Visibility.Visible : Visibility.Collapsed; keys3.Visibility = Ringing == null ? Visibility.Visible : Visibility.Collapsed;
      if (bar3.Show != show || Math.Abs(bar3.Part - part) > .004) { bar3.Show = show; bar3.Part = part; bar3.InvalidateVisual(); } double top3 = show ? 257.5 : 261; if (line3.Margin.Top != top3) line3.Margin = new Thickness(28, top3, 0, 0); if (Live && Look.Motion && Round && Ringing != null && !Noting && shake == null) Shake();
    }
    DispatcherTimer shake; public void Lean(double a) { round1.RenderTransform = new RotateTransform(a); } void Shake() { RotateTransform r = new RotateTransform(); round1.RenderTransform = r; int n = 0; shake = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(38) }; shake.Tick += delegate { if (Ringing == null || !Round) { shake.Stop(); shake = null; round1.RenderTransform = null; return; } double t = (DateTime.Now - rangAt).TotalSeconds % 2; r.Angle = t < 1.6 && Radio.Rest > 0 ? (n++ / 2 % 2 == 0 ? 3.2 : -3.2) : 0; }; shake.Start(); }   // 鈴響的時候整台鐘跟著抖
    void Reshape() { double w = Width, h = Height; Shape(); if ((w != Width || h != Height) && Shaped != null) Shaped(); }
  }
}
