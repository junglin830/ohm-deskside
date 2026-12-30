// OhmDeskside - 中間：一台桌上型藍牙喇叭。看時間、播歌、播 YouTube、設鬧鐘、聽你說話
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace OhmDeskside {
  // 旋鈕旁的一圈刻度燈，亮到目前音量
  class KnobRing : FrameworkElement {
    public double Value; static readonly Brush On = Look.B("#FFD9B0"), Off = Look.B("#33FFFFFF");
    public KnobRing() { IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext d) { for (int i = 0; i <= 24; i++) { double a = (-225 + i * 270.0 / 24) * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a), r = ActualWidth / 2; d.DrawEllipse(i / 24.0 <= Value + .001 && Value > 0 ? On : Off, null, new Point(r + c * (r - 2), r + s * (r - 2)), 1.25, 1.25); } }
  }
  class LedLine : FrameworkElement {
    public double Part; public bool Show; protected override void OnRender(DrawingContext d) { d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight)); if (!Show) return; const int n = 52; for (int i = 0; i < n; i++) d.DrawEllipse(Look.B((double)i / n < Part ? "#FFD9B0" : "#30FFFFFF"), null, new Point(2 + i * (ActualWidth - 4) / (n - 1), ActualHeight / 2), 1.2, 1.2); }
  }

  // LED 時鐘：七段燈條。亮的有光暈，沒亮的留一點影子
  class LedClock : FrameworkElement {
    static readonly int[] Map = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F }; const double Dw = 30, Dh = 58, Gap = 15; string text = ""; bool dots = true;
    static Pen P(string c, double w) { Pen p = new Pen(Look.B(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }
    static readonly Pen Off = P("#16FFE0C0", 5), G1 = P("#12FF9A4D", 21), G2 = P("#22FF9A4D", 14), G3 = P("#55FFA45C", 8.5), Core = P("#FFFFC184", 5), Hot = P("#FFFFF0DC", 2.2);
    public LedClock() { Width = 4 * Dw + 3 * Gap + 34; Height = Dh + 24; IsHitTestVisible = false; }
    public void Set(string t, bool d) { if (t == text && d == dots) return; text = t; dots = d; InvalidateVisual(); }
    static void Seg(DrawingContext d, double x, int i, Pen p) {
      const double r = 3.6, h = Dh / 2; Point a, b;
      if (i == 0) { a = new Point(x + r, 0); b = new Point(x + Dw - r, 0); } else if (i == 1) { a = new Point(x + Dw, r); b = new Point(x + Dw, h - r); } else if (i == 2) { a = new Point(x + Dw, h + r); b = new Point(x + Dw, Dh - r); } else if (i == 3) { a = new Point(x + r, Dh); b = new Point(x + Dw - r, Dh); } else if (i == 4) { a = new Point(x, h + r); b = new Point(x, Dh - r); } else if (i == 5) { a = new Point(x, r); b = new Point(x, h - r); } else { a = new Point(x + r, h); b = new Point(x + Dw - r, h); }
      d.DrawLine(p, a, b);
    }
    protected override void OnRender(DrawingContext d) {
      if (text.Length != 5) return; d.PushTransform(new MatrixTransform(1, 0, -.09, 1, 15, 12)); Pen[] on = { G1, G2, G3, Core, Hot };
      for (int layer = -1; layer < on.Length; layer++) { double x = 0; for (int i = 0; i < 5; i++) { if (i == 2) { if (layer >= 0) for (int k = 0; k < 2; k++) { Point c = new Point(x + 5, Dh * (k == 0 ? .3 : .7)); d.DrawLine(dots ? on[layer] : layer == 0 ? Off : new Pen(), c, new Point(c.X + .01, c.Y)); } x += 10 + Gap + 3; continue; } int m = Map[text[i] - '0']; for (int s = 0; s < 7; s++) if (layer < 0) Seg(d, x, s, Off); else if ((m >> s & 1) == 1) Seg(d, x, s, on[layer]); x += Dw + Gap; } }
      d.Pop();
    }
  }

  class SpeakerView : Grid {
    public const double W = 440, H = 158; const double Kx = 370.2, Ky = 79.5, Kr = 46;
    const string Lit = "#FFEBD3", GMic = "M12,3 A3,3 0 0 1 15,6 V11 A3,3 0 0 1 9,11 V6 A3,3 0 0 1 12,3 M5.5,11 A6.5,6.5 0 0 0 18.5,11 M12,17.5 V21", GPlay = "M7,5 L19,12 L7,19 Z", GPause = "M8,5 V19 M16,5 V19", GBell = "M12,6 A7.2,7.2 0 1 1 11.99,6 M12,9.4 V13.2 L14.8,15 M4.2,7 L7.4,4 M19.8,7 L16.6,4", GNext = "M5,6 L14,12 L5,18 Z M18,6 V18", GFull = "M4,9 V4 H9 M15,4 H20 V9 M20,15 V20 H15 M9,20 H4 V15", GList = "M5,7 H19 M5,12 H19 M5,17 H13", GNote = "M9,18 A2.6,2.6 0 1 1 9,17.9 V5 L18,3.5 V15.5 M18,16 A2.6,2.6 0 1 1 18,15.9", GTv = "M3,5 H21 V17 H3 Z M10,8.5 L14.5,11 L10,13.5 Z";
    public readonly SoundData Data; public readonly Radio Radio; readonly Voice voice = new Voice(); public bool Live; public Action Moved; public Action<Alarm> Rang; public Action RingOver;
    readonly LedClock time = new LedClock(); readonly TextBlock line; readonly LedLine bar = new LedLine { Height = 10 }; readonly KnobRing ring = new KnobRing { Width = Kr * 2 + 16, Height = Kr * 2 + 16 }; readonly Ellipse mark = new Ellipse { Width = 5, Height = 5 }; readonly Glass panel = new Glass(); public FrameworkElement Sheet { get { return panel; } } readonly Border page = new Border(); readonly StackPanel heads = new StackPanel { Orientation = Orientation.Horizontal }; readonly MetalKey play, mic, bell, full; readonly StackPanel keys = new StackPanel { Orientation = Orientation.Horizontal }, wake = new StackPanel { Orientation = Orientation.Horizontal }; public Action<string> Drag;
    readonly DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; DateTime last = DateTime.Now, sayUntil, freeUntil; int tab; public Alarm Ringing; DateTime rangAt; Alarm edit; bool isNew;
    public bool Open { get { return panel.Visibility == Visibility.Visible; } }
    public const double PanelH = 318;

    static BitmapSource photo; static ImageBrush weave;
    static void Photo() {
      if (photo != null) return; using (Stream s = typeof(SpeakerView).Assembly.GetManifestResourceStream("speaker.png")) photo = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]; photo.Freeze();
      // 從照片的布紋取亮暗，讓燈光像從織線後面透出來
      FormatConvertedBitmap f = new FormatConvertedBitmap(new CroppedBitmap(photo, new Int32Rect(60, 45, 900, 390)), PixelFormats.Bgra32, null, 0); byte[] p = new byte[900 * 390 * 4]; f.CopyPixels(p, 3600, 0);
      for (int i = 0; i < p.Length; i += 4) { double y = (p[i] + p[i + 1] + p[i + 2]) / 765.0; p[i + 3] = (byte)Math.Max(0, Math.Min(255, 118 + y * 620)); p[i] = p[i + 1] = p[i + 2] = 255; }
      BitmapSource m = BitmapSource.Create(900, 390, 96, 96, PixelFormats.Bgra32, null, p, 3600); m.Freeze(); weave = new ImageBrush(m) { Stretch = Stretch.Fill }; weave.Freeze();
    }
    static void Put(Grid c, FrameworkElement e, double x, double y) { e.HorizontalAlignment = HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Top; e.Margin = new Thickness(x, y, 0, 0); c.Children.Add(e); }

    public SpeakerView(SoundData data, bool live) {
      Data = data; Live = live; Radio = new Radio(data); Width = W; Photo(); Resources.MergedDictionaries.Add(Look.Res()); AllowDrop = true;
      Grid body = new Grid { Width = W, Height = H, Margin = new Thickness(0, 0, 0, 0) };
      body.Children.Add(new Shade(34, 11, 7, .6) { Margin = new Thickness(3, 5, 3, 1) });
      Image im = new Image { Source = photo, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); body.Children.Add(im);
      // 布面上的燈
      Grid led = new Grid { Width = 300, Height = 130, OpacityMask = weave };
      Rectangle glow = new Rectangle { Width = 290, Height = 120, IsHitTestVisible = false, Fill = new RadialGradientBrush(Color.FromArgb(58, 255, 176, 110), Color.FromArgb(0, 255, 176, 110)) }; Put(led, glow, -14, -16);
      Put(led, time, 0, 2);
      line = Look.Text("", 14, Lit, FontWeights.Medium); line.MaxWidth = 270; line.TextTrimming = TextTrimming.CharacterEllipsis; line.Opacity = .92; Put(led, line, 13, 77);
      Put(body, led, 20, 15);
      bar.Width = 268; Put(body, bar, 32, 107); bar.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { if (bar.Show) Radio.Part = Math.Max(0, Math.Min(.99, e.GetPosition(bar).X / bar.Width)); }; bar.Cursor = Cursors.Hand; bar.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; };
      // 實體按鍵：聽我說、鬧鐘、播放、下一首、歌單。鬧鐘響的時候換成兩顆大鍵
      mic = new MetalKey(48, 27, GMic, null, false, "", Mic); bell = new MetalKey(48, 27, GBell, null, false, Lang.T("鬧鐘", "Alarms"), delegate { Toggle(1); }); play = new MetalKey(60, 27, GPlay, null, true, Lang.T("播放／暫停", "Play / pause"), Radio.Toggle); play.Margin = bell.Margin = new Thickness(5, 0, 0, 0);
      MetalKey nx = new MetalKey(48, 27, GNext, null, false, Lang.T("下一首", "Next"), Radio.Next) { Margin = new Thickness(5, 0, 5, 0) }; keys.Children.Add(mic); keys.Children.Add(bell); keys.Children.Add(play); keys.Children.Add(nx); keys.Children.Add(new MetalKey(48, 27, GList, null, false, Lang.T("歌單", "Music"), delegate { Toggle(0); })); full = new MetalKey(40, 27, GFull, null, false, Lang.T("影片全螢幕（也可以在影片上連按兩下）", "Full screen (or double-click the video)"), delegate { Radio.Full(0); }) { Margin = new Thickness(5, 0, 0, 0), Visibility = Visibility.Collapsed }; keys.Children.Add(full); Put(body, keys, 30, 118);
      wake.Children.Add(new MetalKey(118, 27, null, Lang.T("停止", "Stop"), true, null, StopRing)); wake.Children.Add(new MetalKey(149, 27, null, Lang.T("再睡 5 分鐘", "5 more minutes"), false, null, delegate { Snooze(5); }) { Margin = new Thickness(5, 0, 0, 0) }); wake.Visibility = Visibility.Collapsed; Put(body, wake, 30, 118);
      // 旋鈕
      Put(body, ring, Kx - Kr - 8, Ky - Kr - 8); mark.Fill = Look.B("#8A3A2412"); mark.Stroke = Look.B("#66FFF1DC"); mark.StrokeThickness = .6; mark.IsHitTestVisible = false; Put(body, mark, 0, 0);
      Ellipse knob = new Ellipse { Width = Kr * 2, Height = Kr * 2, Fill = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = Lang.T("滾輪或拖著轉：音量；按一下：播放／暫停", "Wheel or drag: volume. Click: play / pause") }; Put(body, knob, Kx - Kr, Ky - Kr);
      knob.MouseWheel += delegate(object o, MouseWheelEventArgs e) { Radio.Volume += e.Delta / 120.0 * .04; Save(); e.Handled = true; }; Point from = new Point(); double a0 = 0, v0 = 0; bool drag = false, moved = false;
      Func<Point, double> ang = delegate(Point p) { return Math.Atan2(p.Y - Kr, p.X - Kr) * 180 / Math.PI; };
      knob.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; drag = true; moved = false; from = e.GetPosition(knob); a0 = ang(from); v0 = Radio.Volume; knob.CaptureMouse(); };
      knob.MouseMove += delegate(object o, MouseEventArgs e) { if (!drag) return; Point p = e.GetPosition(knob); if (!moved && (p - from).Length < 4) return; moved = true; double x = ang(p) - a0; if (x > 180) x -= 360; if (x < -180) x += 360; a0 = ang(p); v0 = Math.Max(0, Math.Min(1, v0 + x / 270)); Radio.Volume = v0; };
      knob.MouseLeftButtonUp += delegate { bool click = drag && !moved; drag = false; knob.ReleaseMouseCapture(); if (click) Radio.Toggle(); else Save(); };
      string[] tips = { Lang.T("聽我說話", "Listen"), Lang.T("播放／暫停", "Play / pause"), Lang.T("音樂和鬧鐘", "Music and alarms") }; Action[] acts = { Mic, Radio.Toggle, delegate { Toggle(tab); } };
      for (int i = 0; i < 3; i++) { Action a = acts[i]; Border k = new Border { Width = 34, Height = 13, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = tips[i] }; k.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; }; k.MouseLeftButtonUp += delegate { if (Ringing != null) Snooze(5); else a(); }; Put(body, k, 163 + i * 42, 0); }

      // 上面的面板
      Grid head = new Grid { Height = 42, Margin = new Thickness(10, 4, 10, 0) }; head.Children.Add(heads); Border x1 = Look.Tool(Look.GX, 10, Lang.T("收起", "Close"), delegate { Toggle(tab); }); x1.HorizontalAlignment = HorizontalAlignment.Right; head.Children.Add(x1);
      DockPanel dp = new DockPanel(); DockPanel.SetDock(head, Dock.Top); dp.Children.Add(head); dp.Children.Add(page); panel.Body.Child = dp; panel.Height = PanelH; panel.Width = W; panel.Resources.MergedDictionaries.Add(Look.Res()); panel.AllowDrop = true; panel.Visibility = Visibility.Collapsed;
      Children.Add(body);
      // 抓著機身（布面、外框）就能整台搬；連按兩下回原位
      body.Background = Brushes.Transparent; body.Cursor = Cursors.SizeAll; bool hold = false; body.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if (Drag == null) return; if (e.ClickCount == 2) { Drag("home"); return; } hold = true; Drag("start"); body.CaptureMouse(); }; body.MouseMove += delegate { if (hold) Drag("move"); }; body.MouseLeftButtonUp += delegate { body.ReleaseMouseCapture(); }; body.LostMouseCapture += delegate { if (hold) { hold = false; Drag("end"); } };
      DragEventHandler dropped = delegate(object o, DragEventArgs e) { string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) AddFiles(f); }; Drop += dropped; panel.Drop += dropped;
      Radio.Changed = delegate { Face(); if (Open && tab == 0) Page(); }; Radio.Trouble = delegate(string s) { Tell(s, 6); };
      voice.Heard = delegate(string s, float c) { Dispatcher.BeginInvoke(new Action(delegate { Listen(s, c); })); };
      voice.Talking = delegate(bool b) { Dispatcher.BeginInvoke(new Action(delegate { Radio.Gain = b ? .25 : 1; })); };
      tick.Tick += delegate { Beat(DateTime.Now); }; if (live) { tick.Start(); if (data.voice) Ears(true); Awake(); } MicTip(); Face();
    }
    public void Paint(Backdrop b, Point at, Size mon, double k) { if (Open) panel.Paint(b, new Rect(at.X, at.Y, W * k, PanelH * k), mon); }
    void Save() { if (Live) Store.Save(Data); }

    // ---- 臉 ----
    string note = "";
    public void Tell(string s, double sec) { note = s; sayUntil = DateTime.Now.AddSeconds(sec); Face(); }
    public void Face() { Face(DateTime.Now); }
    public void Face(DateTime now) {
      time.Set(now.ToString("HH:mm"), !Live || now.Second % 2 == 0); DateTime t = Data.alarms.Select(delegate(Alarm a) { return Clock.Next(a, now); }).DefaultIfEmpty(DateTime.MaxValue).Min();
      line.Text = now < sayUntil ? note : Ringing != null ? Lang.T("時間到了", "Time is up") : Radio.Title != "" ? Radio.Title : t < DateTime.MaxValue ? Lang.T("鬧鐘　", "Alarm  ") + Clock.Say(t, now) : now.ToString(Lang.Zh ? "M 月 d 日" : "MMMM d", System.Globalization.CultureInfo.InvariantCulture);
      play.Draw(Radio.Playing ? GPause : GPlay); if ((full.Visibility == Visibility.Visible) != Radio.Video) { full.Visibility = Radio.Video ? Visibility.Visible : Visibility.Collapsed; foreach (MetalKey k in keys.Children) if (k != full) k.Width = k == play ? (Radio.Video ? 46 : 60) : Radio.Video ? 41 : 48; } bell.Lamp(t < DateTime.MaxValue ? "#FFC184" : null); wake.Visibility = Ringing != null ? Visibility.Visible : Visibility.Collapsed; keys.Visibility = Ringing == null ? Visibility.Visible : Visibility.Collapsed; bool show = Radio.Now != null; double part = show ? Radio.Part : 0; if (bar.Show != show || Math.Abs(bar.Part - part) > .004) { bar.Show = show; bar.Part = part; bar.InvalidateVisual(); }
      if (ring.Value != Data.volume) { ring.Value = Data.volume; ring.InvalidateVisual(); } double g = (-225 + Data.volume * 270) * Math.PI / 180; mark.Margin = new Thickness(Kx + Math.Cos(g) * 33 - 2.5, Ky + Math.Sin(g) * 33 - 2.5, 0, 0);
    }
    public void Beat(DateTime now) {
      if (now < last || (now - last).TotalMinutes > 30) last = now.AddSeconds(-1);   // 改時間或睡很久
      foreach (Alarm a in Data.alarms.ToList()) { DateTime t = Clock.Next(a, last); if (t > now) continue; if (a.days == 0) { a.on = false; Save(); if (Open && tab == 1 && edit == null) Page(); } if ((now - t).TotalMinutes < 10) Ring(a, now); }
      last = now; if (Ringing != null) { double s = (now - rangAt).TotalSeconds; Radio.Gain = Math.Min(1, .2 + s / 25); if (s > 600) StopRing(); } Face(now);
    }
    public void Ring(Alarm a, DateTime now) { Ringing = a; rangAt = now; Radio.Gain = .2; if (Data.volume < .15) Data.volume = .4; Radio.Ring(a.sound); if (Rang != null) Rang(a); Face(now); }
    public void StopRing() { if (Ringing == null) return; Ringing = null; Radio.Stop(); if (RingOver != null) RingOver(); Awake(); Face(); }
    public void Snooze(int min) { if (Ringing == null) return; Alarm a = Ringing; StopRing(); DateTime t = DateTime.Now.AddMinutes(min); Data.alarms.Add(new Alarm { id = Store.NewId(), h = t.Hour, m = t.Minute, date = t.ToString("yyyy-MM-dd"), on = true, sound = a.sound, name = "snooze" }); Changed(); Tell(Lang.T("好，" + min + " 分鐘後再叫你", "Again in " + min + " min"), 5); }
    void Changed() { Data.alarms.RemoveAll(delegate(Alarm a) { return a.name == "snooze" && !a.on; }); Save(); Awake(); if (Open && tab == 1) Page(); Face(); }
    void Awake() { if (Live) Native.SetThreadExecutionState(Data.awake && Data.alarms.Any(delegate(Alarm a) { return a.on; }) ? 0x80000001u : 0x80000000u); }

    // ---- 聲控 ----
    void MicTip() { mic.ToolTip = Data.voice ? Lang.T("正在聽。說「嗨歐姆，明天早上七點放歌」；按一下關掉麥克風", "Listening. Click to turn the microphone off") : Lang.T("按一下開始聽你說話（不連網、不錄音）", "Click to listen (offline, nothing recorded)"); mic.Lamp(Data.voice ? "#8FF0C8" : null); }
    void Mic() { Ears(!Data.voice); Save(); }
    void Ears(bool on) {
      if (on && Live && !voice.Start(Data.tracks, null)) { Data.voice = false; MicTip(); Tell(voice.Error, 8); return; } if (!on) voice.Stop();
      if (on && !Data.voice) { freeUntil = DateTime.Now.AddSeconds(12); Tell(Lang.T("我在聽，請說", "Listening"), 6); } else if (!on) Tell(Lang.T("麥克風已關掉", "Microphone off"), 3); Data.voice = on; MicTip();
    }
    public void Listen(string s, float sure) {
      bool wake = s.Contains("歐姆"); if (Ringing == null && !wake && DateTime.Now > freeUntil) return; if (sure < (wake ? .6 : Ringing != null ? .5 : Voice.Sure)) { if (wake || Ringing == null) Tell(Lang.T("沒聽清楚，請再說一次", "Sorry, again please"), 3); return; }
      DateTime now = DateTime.Now; Order o = Hear.Parse(s, now, Data.tracks); if (Ringing != null && o.Do != "stop" && o.Do != "snooze") return; freeUntil = now.AddSeconds(8); Run(o, now, true);
    }
    void Reply(string s, bool aloud) { Tell(s, 6); if (aloud && Live && Lang.Zh) voice.Say(s); }
    public void Run(Order o, DateTime now, bool aloud) {
      if (o.Do == "set") { Data.alarms.Add(o.Alarm); if (o.Alarm.days != 0) o.When = Clock.Next(o.Alarm, now); Changed(); string w = o.Alarm.sound == "bell" ? "叫你" : "放歌"; Reply("好，" + (o.Alarm.days == 0 ? Clock.Speak(o.When, now) : Clock.Days(o.Alarm) + Clock.Speak(o.When, now).Replace("今天", "").Replace("明天", "")) + w, aloud); }
      else if (o.Do == "snooze") Snooze(Math.Max(1, (int)Math.Round((o.When - now).TotalMinutes)));
      else if (o.Do == "stop") { if (Ringing != null) StopRing(); else if (Radio.Playing) Radio.Toggle(); }
      else if (o.Do == "resume") { if (!Radio.Playing) Radio.Toggle(); } else if (o.Do == "nextsong") Radio.Next(); else if (o.Do == "full" || o.Do == "small") { if (Radio.Video) Radio.Full(o.Do == "full" ? 1 : -1); else Tell(Lang.T("現在沒有在播影片", "No video is playing"), 4); } else if (o.Do == "louder") { Radio.Volume += .12; Save(); } else if (o.Do == "softer") { Radio.Volume -= .12; Save(); }
      else if (o.Do == "play") { Track t = o.Track ?? Radio.Pick("song"); if (t == null) Reply(Lang.T("還沒有歌，先按清單加一首", "No songs yet"), aloud); else Radio.Play(t); }
      else if (o.Do == "time") Reply("現在" + Clock.Speak(now, now).Replace("今天", ""), aloud);
      else if (o.Do == "next" || o.Do.StartsWith("cancel")) {
        Alarm a = Data.alarms.Where(delegate(Alarm x) { return x.on; }).OrderBy(delegate(Alarm x) { return Clock.Next(x, now); }).FirstOrDefault(); if (a == null) { Reply(Lang.T("現在沒有鬧鐘", "No alarms"), aloud); return; } DateTime t = Clock.Next(a, now);
        if (o.Do == "next") Reply("下一個鬧鐘是" + Clock.Speak(t, now), aloud); else { foreach (Alarm x in Data.alarms) if (x == a || o.Do == "cancelall") x.on = false; Changed(); Reply(o.Do == "cancelall" ? "鬧鐘全部關掉了" : "已關掉" + Clock.Speak(t, now) + "的鬧鐘", aloud); }
      } else Tell(Lang.T("聽不懂這句", "I do not know that one"), 3);
    }

    // ---- 面板 ----
    public void Toggle(int t) { if (Open && t != tab) { tab = t; edit = null; Page(); return; } tab = t; edit = null; panel.Visibility = Open ? Visibility.Collapsed : Visibility.Visible; if (Open) { Page(); if (Look.Motion) { panel.Opacity = 0; panel.BeginAnimation(OpacityProperty, Look.To(1, 160)); } } if (Moved != null) Moved(); }
    void Heads() {
      heads.Children.Clear(); string[] n = { Lang.T("音樂", "Music"), Lang.T("鬧鐘", "Alarms") }; int[] c = { Data.tracks.Count, Data.alarms.Count };
      for (int i = 0; i < 2; i++) { int me = i; TextBlock t = Look.Text(n[i], 15, "#FFFFFF", FontWeights.Medium); t.Opacity = i == tab ? 1 : .68; t.Inlines.Add(new System.Windows.Documents.Run("  " + c[i]) { FontSize = 12, FontFamily = Look.Num, Foreground = Look.B("#8CFFFFFF") }); Grid g = new Grid { Height = 38, Background = Brushes.Transparent, Cursor = Cursors.Hand, Margin = new Thickness(11, 0, 11, 0) }; g.Children.Add(t); if (i == tab) g.Children.Add(new Border { Height = 3, CornerRadius = new CornerRadius(2), Background = Look.B("#E9B27C"), VerticalAlignment = VerticalAlignment.Bottom }); g.MouseLeftButtonUp += delegate { tab = me; edit = null; Page(); }; heads.Children.Add(g); }
    }
    void Page() { Heads(); page.Child = edit != null ? EditPage() : tab == 0 ? MusicPage() : AlarmPage(); }
    static Border Pill(string t, bool main, Action a) { Border b = new Border { Child = Look.Text(t, 14, main ? "#2A1C10" : "#F2F5FA", FontWeights.Medium), Background = Look.B(main ? "#E9B27C" : "#1FFFFFFF"), CornerRadius = new CornerRadius(17), Height = 34, Padding = new Thickness(16, 0, 16, 1), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 8, 0) }; b.MouseEnter += delegate { b.Opacity = .85; }; b.MouseLeave += delegate { b.Opacity = 1; }; b.MouseLeftButtonUp += delegate { a(); }; return b; }
    static UIElement Foot(UIElement body, UIElement foot) { DockPanel d = new DockPanel { Margin = new Thickness(12, 6, 12, 12) }; DockPanel.SetDock(foot, Dock.Bottom); d.Children.Add(foot); d.Children.Add(body); return d; }
    static UIElement Empty(string s) { TextBlock t = Look.Text(s, 14, "#A6FFFFFF", FontWeights.Normal); t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.LineHeight = 23; return t; }
    UIElement MusicPage() {
      StackPanel l = new StackPanel();
      foreach (Track t0 in Data.tracks) {
        Track t = t0; bool now = Radio.Now != null && Radio.Now.id == t.id; Grid g = new Grid(); Path p = Look.Glyph(t.Seen() ? GTv : GNote, 14, now ? "#E9B27C" : "#B3FFFFFF", 1.5); p.HorizontalAlignment = HorizontalAlignment.Left; p.Margin = new Thickness(8, 0, 0, 0); g.Children.Add(p); TextBlock x = Look.Text(t.name, 14.5, now ? "#FFD9B0" : "#F4F7FC", now ? FontWeights.Medium : FontWeights.Normal); x.Margin = new Thickness(34, 0, 34, 0); x.TextTrimming = TextTrimming.CharacterEllipsis; g.Children.Add(x);
        Border del = Look.Tool(Look.GX, 9, Lang.T("從清單拿掉（檔案不會刪）", "Remove from the list"), delegate { if (Radio.Now == t) Radio.Stop(); Data.tracks.Remove(t); Songs(); }); del.HorizontalAlignment = HorizontalAlignment.Right; del.Opacity = 0; g.Children.Add(del);
        Border row = new Border { Height = 36, CornerRadius = new CornerRadius(10), Background = Look.B(now ? "#1FE9B27C" : "#00FFFFFF"), Child = g, Cursor = Cursors.Hand, ToolTip = t.tube != null ? "YouTube" : t.path }; row.MouseEnter += delegate { del.Opacity = 1; if (!now) row.Background = Look.B("#17FFFFFF"); }; row.MouseLeave += delegate { del.Opacity = 0; if (!now) row.Background = Look.B("#00FFFFFF"); }; row.MouseLeftButtonUp += delegate { Radio.Play(t); Save(); }; l.Children.Add(row);
      }
      TextBox box = new TextBox { FontSize = 14, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center }; TextBlock hint = Look.Text(Lang.T("貼上 YouTube 網址，按 Enter", "Paste a YouTube link, press Enter"), 14, "#80FFFFFF", FontWeights.Normal); hint.IsHitTestVisible = false; box.TextChanged += delegate { hint.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; }; box.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter && AddTube(box.Text)) box.Text = ""; };
      Grid ig = new Grid(); ig.Children.Add(hint); ig.Children.Add(box); Border ib = new Border { CornerRadius = new CornerRadius(17), Height = 34, Background = Look.B("#1FFFFFFF"), Padding = new Thickness(14, 0, 14, 0), Child = ig }; DockPanel f = new DockPanel { Margin = new Thickness(0, 10, 0, 0) }; Border add = Pill(Lang.T("加入歌曲", "Add songs"), true, Pick); DockPanel.SetDock(add, Dock.Left); f.Children.Add(add); f.Children.Add(ib);
      return Foot(Data.tracks.Count == 0 ? Empty(Lang.T("還沒有歌\n把音樂或 MV 檔拖到喇叭上，或貼一個 YouTube 網址", "No songs yet\nDrop music or video files here or paste a YouTube link")) : new ScrollViewer { Content = l }, f);
    }
    public bool AddTube(string url) {
      string id = Hear.TubeId(url); if (id == null) { Tell(Lang.T("這不是 YouTube 影片網址", "Not a YouTube video link"), 4); return false; } if (Data.tracks.Any(delegate(Track x) { return x.tube == id; })) { Tell(Lang.T("這支已經在清單裡", "Already in the list"), 4); return true; }
      Track t = new Track { id = Store.NewId(), name = "YouTube " + id, tube = id }; Data.tracks.Add(t); Songs(); if (!Live) return true;
      System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; using (System.Net.WebClient c = new System.Net.WebClient { Encoding = System.Text.Encoding.UTF8 }) { string s = c.DownloadString("https://www.youtube.com/oembed?format=json&url=https%3A%2F%2Fwww.youtube.com%2Fwatch%3Fv%3D" + id); Dictionary<string, object> j = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(s); string n = j["title"] as string; if (!string.IsNullOrEmpty(n)) Dispatcher.BeginInvoke(new Action(delegate { t.name = n; if (Radio.Now == t) Radio.Title = n; Songs(); })); } } catch { } }); return true;
    }
    void Songs() { Save(); if (Data.voice && Live) voice.Start(Data.tracks, null); if (Open && tab == 0) Page(); Face(); }
    static readonly string[] Kinds = new[] { ".mp3", ".m4a", ".wav", ".flac", ".wma", ".aac" }.Concat(Track.Films).ToArray();
    public void AddFiles(string[] f) { int n = 0; foreach (string p in f) if (Kinds.Contains(System.IO.Path.GetExtension(p).ToLowerInvariant()) && !Data.tracks.Any(delegate(Track x) { return string.Equals(x.path, p, StringComparison.OrdinalIgnoreCase); })) { Data.tracks.Add(new Track { id = Store.NewId(), name = System.IO.Path.GetFileNameWithoutExtension(p), path = p }); n++; } Tell(n > 0 ? Lang.T("加了 " + n + " 首", n + " added") : Lang.T("沒有新的音樂或影片檔", "Nothing new to add"), 4); Songs(); }
    void Pick() { Microsoft.Win32.OpenFileDialog o = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = Lang.T("選歌或 MV（可以一次選很多個）", "Choose songs or videos"), Filter = Lang.T("音樂和影片", "Music and video") + "|" + string.Join(";", Kinds.Select(delegate(string k) { return "*" + k; }).ToArray()) }; if (o.ShowDialog() == true) AddFiles(o.FileNames); }

    static Border Switch(bool on, Action<bool> set) { Border dot = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Look.B("#FFFFFF"), HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(3) }; Border b = new Border { Width = 42, Height = 24, CornerRadius = new CornerRadius(12), Background = Look.B(on ? "#D99A5B" : "#33FFFFFF"), Child = dot, Cursor = Cursors.Hand }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; set(!on); }; return b; }
    string SoundName(string s) { Track t = Data.tracks.FirstOrDefault(delegate(Track x) { return x.id == s; }); return t != null ? t.name : s == "song" ? Lang.T("放歌", "Music") : Chime.Name(s); }
    UIElement AlarmPage() {
      StackPanel l = new StackPanel(); DateTime now = DateTime.Now;
      foreach (Alarm a0 in Data.alarms.OrderBy(delegate(Alarm x) { return x.h * 60 + x.m; })) {
        Alarm a = a0; TextBlock t = new TextBlock { Text = a.h.ToString("00") + ":" + a.m.ToString("00"), FontFamily = Look.Num, FontSize = 29, FontWeight = FontWeights.Light, Foreground = Look.B("#FFFFFF"), VerticalAlignment = VerticalAlignment.Center }; TextBlock s = Look.Text((a.name == "snooze" ? Lang.T("再睡一下", "Snooze") : a.days == 0 && a.on && Clock.Next(a, now) < DateTime.MaxValue ? Clock.Say(Clock.Next(a, now), now).Split(' ')[0] : Clock.Days(a)) + "　" + SoundName(a.sound), 13.5, "#C7FFFFFF", FontWeights.Normal); s.Margin = new Thickness(98, 2, 60, 0); s.TextTrimming = TextTrimming.CharacterEllipsis;
        Border sw = Switch(a.on, delegate(bool v) { a.on = v; if (v && a.days == 0) Clock.Once(a, DateTime.Now); Changed(); }); sw.HorizontalAlignment = HorizontalAlignment.Right; Grid g = new Grid { Opacity = a.on ? 1 : .5 }; g.Children.Add(t); g.Children.Add(s); g.Children.Add(sw); Border row = new Border { Height = 50, Padding = new Thickness(10, 0, 8, 0), CornerRadius = new CornerRadius(10), Background = Look.B("#00FFFFFF"), Child = g, Cursor = Cursors.Hand, ToolTip = Lang.T("按一下修改", "Click to edit") }; row.MouseEnter += delegate { row.Background = Look.B("#17FFFFFF"); }; row.MouseLeave += delegate { row.Background = Look.B("#00FFFFFF"); }; row.MouseLeftButtonUp += delegate { isNew = false; edit = Copy(a); Page(); }; l.Children.Add(row);
      }
      DockPanel f = new DockPanel { Margin = new Thickness(0, 10, 0, 0) }; Border add = Pill(Lang.T("新增鬧鐘", "New alarm"), true, New); DockPanel.SetDock(add, Dock.Left); f.Children.Add(add); StackPanel aw = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; TextBlock at = Look.Text(Lang.T("有鬧鐘時電腦不睡眠", "Keep the PC awake"), 13, "#C7FFFFFF", FontWeights.Normal); at.Margin = new Thickness(0, 0, 10, 0); aw.Children.Add(at); aw.Children.Add(Switch(Data.awake, delegate(bool v) { Data.awake = v; Changed(); })); f.Children.Add(aw);
      return Foot(Data.alarms.Count == 0 ? Empty(Lang.T("還沒有鬧鐘\n也可以用說的：嗨歐姆，明天早上七點放歌", "No alarms yet")) : new ScrollViewer { Content = l }, f);
    }
    static Alarm Copy(Alarm a) { return new Alarm { id = a.id, h = a.h, m = a.m, days = a.days, date = a.date, on = a.on, sound = a.sound, name = a.name }; }
    public void New() { isNew = true; edit = new Alarm { id = Store.NewId(), h = 7, m = 0, on = true, sound = Data.tracks.Count > 0 ? (Radio.Pick("song") ?? Data.tracks[0]).id : "bell", name = "" }; tab = 1; Page(); }
    UIElement Spin(int v, int max, int step, Action<int> set) {
      TextBlock t = new TextBlock { Text = v.ToString("00"), FontFamily = Look.Num, FontSize = 56, FontWeight = FontWeights.Light, Foreground = Look.B("#FFFFFF"), LineHeight = 58, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, TextAlignment = TextAlignment.Center, Width = 82 }; Action<int> go = delegate(int d) { v = ((v + d) % max + max) % max; t.Text = v.ToString("00"); set(v); };
      Border up = Look.Tool("M6,15 L12,9 L18,15", 12, Lang.T("加", "Up"), delegate { go(step); }), dn = Look.Tool("M6,9 L12,15 L18,9", 12, Lang.T("減", "Down"), delegate { go(-step); }); up.Height = dn.Height = 20; up.Width = dn.Width = 60; StackPanel s = new StackPanel { Background = Brushes.Transparent, ToolTip = Lang.T("滾輪可以調整", "Use the wheel") }; s.Children.Add(up); s.Children.Add(t); s.Children.Add(dn); s.MouseWheel += delegate(object o, MouseWheelEventArgs e) { go(e.Delta > 0 ? 1 : -1); e.Handled = true; }; return s;
    }
    static Border Chip(string t, bool on, Action a) { TextBlock x = Look.Text(t, 13.5, on ? "#2A1C10" : "#E6FFFFFF", FontWeights.Medium); x.HorizontalAlignment = HorizontalAlignment.Center; x.MaxWidth = 130; x.TextTrimming = TextTrimming.CharacterEllipsis; Border b = new Border { Child = x, MinWidth = 32, Height = 30, CornerRadius = new CornerRadius(15), Padding = new Thickness(9, 0, 9, 1), Margin = new Thickness(0, 0, 6, 0), Background = Look.B(on ? "#E9B27C" : "#1FFFFFFF"), Cursor = Cursors.Hand }; b.MouseLeftButtonUp += delegate { a(); }; return b; }
    UIElement EditPage() {
      Alarm a = edit; StackPanel s = new StackPanel(); StackPanel t = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; t.Children.Add(Spin(a.h, 24, 1, delegate(int v) { a.h = v; })); TextBlock c = new TextBlock { Text = ":", FontFamily = Look.Num, FontSize = 48, FontWeight = FontWeights.Light, Foreground = Look.B("#B3FFFFFF"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 2, 10) }; t.Children.Add(c); t.Children.Add(Spin(a.m, 60, 5, delegate(int v) { a.m = v; })); s.Children.Add(t);
      StackPanel d = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 8, 0, 0) }; string[] zh = { "日", "一", "二", "三", "四", "五", "六" }, en = { "S", "M", "T", "W", "T", "F", "S" }; for (int i = 1; i <= 7; i++) { int k = i % 7; d.Children.Add(Chip(Lang.Zh ? zh[k] : en[k], (a.days >> k & 1) == 1, delegate { a.days ^= 1 << k; Page(); })); } d.Children.Add(Chip(Lang.T("每天", "All"), a.days == 127, delegate { a.days = a.days == 127 ? 0 : 127; Page(); })); s.Children.Add(d);
      StackPanel q = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 10, 0, 0) }; foreach (string x in Chime.Ids) { string id = x; q.Children.Add(Chip(Chime.Name(id), a.sound == id, delegate { a.sound = id; Page(); })); } Track tr = Data.tracks.FirstOrDefault(delegate(Track x) { return x.id == a.sound; }) ?? (a.sound == "song" ? Radio.Pick("song") : null);
      Border sc = Chip(tr != null ? "♪ " + tr.name : Lang.T("♪ 放歌", "♪ Music"), tr != null, delegate { if (Data.tracks.Count == 0) { Tell(Lang.T("先到「音樂」加一首歌", "Add a song first"), 4); return; } int i = Data.tracks.IndexOf(tr); a.sound = Data.tracks[(i + 1) % Data.tracks.Count].id; Page(); }); sc.ToolTip = Lang.T("再按一下換下一首", "Click again for the next song"); q.Children.Add(sc); s.Children.Add(q);
      DockPanel f = new DockPanel(); StackPanel fl = new StackPanel { Orientation = Orientation.Horizontal }; fl.Children.Add(Pill(Lang.T("儲存", "Save"), true, SaveEdit)); fl.Children.Add(Pill(Lang.T("取消", "Cancel"), false, delegate { edit = null; Page(); })); f.Children.Add(fl); if (!isNew) { Border del = Pill(Lang.T("刪掉", "Delete"), false, delegate { Data.alarms.RemoveAll(delegate(Alarm x) { return x.id == a.id; }); edit = null; Changed(); }); del.HorizontalAlignment = HorizontalAlignment.Right; del.Margin = new Thickness(0); f.Children.Add(del); }
      return Foot(s, f);
    }
    public void SaveEdit() { Alarm a = edit; edit = null; a.on = true; a.name = ""; if (a.days == 0) Clock.Once(a, DateTime.Now); int i = Data.alarms.FindIndex(delegate(Alarm x) { return x.id == a.id; }); if (i < 0) Data.alarms.Add(a); else Data.alarms[i] = a; Changed(); Tell(Lang.T("鬧鐘　", "Alarm  ") + Clock.Say(Clock.Next(a, DateTime.Now), DateTime.Now), 5); }
    public void Bye() { tick.Stop(); voice.Dispose(); Radio.Stop(); Native.SetThreadExecutionState(0x80000000u); }
  }

  // 鬧鐘響時跳出來的小窗，只有這時候會蓋在別的視窗上面
  class RingWindow : Window {
    public RingWindow(SpeakerView v, Alarm a) {
      WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; SizeToContent = SizeToContent.WidthAndHeight; Title = Lang.T("鬧鐘", "Alarm"); Resources.MergedDictionaries.Add(Look.Res());
      TextBlock t = new TextBlock { Text = a.h.ToString("00") + ":" + a.m.ToString("00"), FontFamily = Look.Num, FontSize = 54, FontWeight = FontWeights.Light, Foreground = Look.B("#FFEBD3"), Margin = new Thickness(0, 0, 26, 4), VerticalAlignment = VerticalAlignment.Center }; StackPanel s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(t); s.Children.Add(new MetalKey(0, 54, null, Lang.T("停止", "Stop"), true, null, v.StopRing) { VerticalAlignment = VerticalAlignment.Center }); s.Children.Add(new MetalKey(0, 54, null, Lang.T("再睡 5 分鐘", "5 more minutes"), false, null, delegate { v.Snooze(5); }) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0) });
      Content = new Border { Background = Look.B("#F7191D2A"), BorderBrush = Look.B("#4DFFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(24), Padding = new Thickness(28, 14, 20, 14), Child = s };
      Rect r = SystemParameters.WorkArea; Loaded += delegate { Left = r.Left + (r.Width - ActualWidth) / 2; Top = r.Top + 40; };
    }
  }
}
