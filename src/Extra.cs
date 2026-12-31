// OhmDeskside - 喇叭的加值功能：定時關、歌單、番茄鐘、換外觀
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace OhmDeskside {
  partial class SpeakerView {
    // ---- 外觀：七款共用同一個形狀，按鍵和旋鈕位置都一樣；材質、燈色、播放鍵顏色各自不同 ----
    class Skin { public string Zh, En, File, Led, Text, On, Off; public int Key; public bool Pane, Round; }
    static readonly Skin[] Skins = {
      new Skin { Zh = "石墨黑", En = "Graphite", Led = "#FF9A4D", Text = Lit, On = "#FFD9B0", Off = "#33FFFFFF" },
      new Skin { Zh = "米白", En = "Cream", File = "speaker_white.jpg", Led = "#FF9A4D", Text = Lit, On = "#D9762B", Off = "#4D3A3630", Pane = true },   // 時鐘裝在黑玻璃後面，燈才看得清楚
      new Skin { Zh = "胡桃木", En = "Walnut", File = "speaker_wood.jpg", Led = "#FF9A4D", Text = Lit, On = "#FFD9B0", Off = "#33FFFFFF" },
      new Skin { Zh = "墨綠皮革", En = "British green", File = "speaker_leather.jpg", Led = "#FFC24D", Text = "#FFF1CF", On = "#FFE3A0", Off = "#38FFF0C8", Key = 1 },
      new Skin { Zh = "碳纖維", En = "Carbon", File = "speaker_carbon.jpg", Led = "#FF3326", Text = "#FFE2DE", On = "#FF6A5E", Off = "#38FFFFFF", Key = 2 },
      new Skin { Zh = "朱漆描金", En = "Red lacquer", File = "speaker_lacquer.jpg", Led = "#FFB454", Text = "#FFF1CF", On = "#FFDf9A", Off = "#40FFE7B0", Key = 1, Pane = true },
      new Skin { Zh = "砂金星空", En = "Night gold", File = "speaker_night.jpg", Led = "#8FC4FF", Text = "#EAF2FF", On = "#FFD9A8", Off = "#38FFFFFF", Key = 0 },
      new Skin { Zh = "雙鈴圓鐘", En = "Twin-bell clock", File = "speaker_wood.jpg", Led = "#FFB454", Text = "#FFEFD0", On = "#FFD9A0", Off = "#33FFFFFF", Key = 1, Round = true } };   // 圓的：形狀不同，在 Round.cs。叫醒時最大聲
    public static int SkinCount { get { return Skins.Length; } }
    readonly Image shell = new Image { Stretch = Stretch.Fill }; readonly Grid led = new Grid { Width = 300, Height = 130 }; readonly Rectangle glow = new Rectangle { Width = 290, Height = 120, IsHitTestVisible = false };
    readonly Border pane = new Border { Width = 280, Height = 100, CornerRadius = new CornerRadius(13), IsHitTestVisible = false, BorderThickness = new Thickness(1) };
    static BitmapSource photo; static ImageBrush weave; static int worn = -1; static BitmapSource[] small;
    static byte[] Pixels(string name, out int w, out int h) { using (Stream s = typeof(SpeakerView).Assembly.GetManifestResourceStream(name)) { FormatConvertedBitmap f = new FormatConvertedBitmap(BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0], PixelFormats.Bgra32, null, 0); w = f.PixelWidth; h = f.PixelHeight; byte[] p = new byte[w * h * 4]; f.CopyPixels(p, w * 4, 0); return p; } }
    static BitmapSource Wearing(int k, byte[] first, int w, int h, out byte[] p) { p = first; if (Skins[k].File != null) { int w2, h2; p = Pixels(Skins[k].File, out w2, out h2); for (int i = 3; i < p.Length; i += 4) p[i] = first[i]; } BitmapSource b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, p, w * 4); b.Freeze(); return b; }   // 透明邊共用黑色那張的
    static void Photo(int skin) {
      if (worn == skin) return; int w, h; byte[] a; byte[] first = Pixels("speaker.png", out w, out h); photo = Wearing(skin, first, w, h, out a);
      // 從照片的紋路取亮暗，讓燈光像從材質後面透出來
      byte[] p = new byte[900 * 390 * 4]; for (int y = 0; y < 390; y++) for (int x = 0; x < 900; x++) { int s = ((y + 45) * w + x + 60) * 4, d = (y * 900 + x) * 4; double l = (a[s] + a[s + 1] + a[s + 2]) / 765.0; p[d + 3] = (byte)Math.Max(0, Math.Min(255, (skin >= 3 ? 170 : 118) + l * 620)); p[d] = p[d + 1] = p[d + 2] = 255; }
      BitmapSource m = BitmapSource.Create(900, 390, 96, 96, PixelFormats.Bgra32, null, p, 3600); m.Freeze(); weave = new ImageBrush(m) { Stretch = Stretch.Fill }; weave.Freeze(); worn = skin;
    }
    static BitmapSource[] Small() { if (small != null) return small; small = new BitmapSource[Skins.Length]; int w, h; byte[] first = Pixels("speaker.png", out w, out h), p; for (int i = 0; i < small.Length; i++) { WriteableBitmap b = new WriteableBitmap(new TransformedBitmap(new TransformedBitmap(Wearing(i, first, w, h, out p), new ScaleTransform(.5, .5)), new ScaleTransform(.5, .5))); b.Freeze(); small[i] = b; } return small; }
    static readonly Brush PaneFill = Fill("#FF2A2B2F", "#FF101114", "#FF191A1E"), PaneEdge = Fill("#73000000", "#40000000", "#80FFFFFF");
    static Brush Fill(string a, string b, string c) { LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(.12, 1) }; g.GradientStops.Add(new GradientStop(Look.C(a), 0)); g.GradientStops.Add(new GradientStop(Look.C(b), .42)); g.GradientStops.Add(new GradientStop(Look.C(c), 1)); g.Freeze(); return g; }
    Skin Now { get { return Skins[Math.Max(0, Math.Min(Skins.Length - 1, Data.skin))]; } }
    void Dress() {
      Skin s = Now; bool in1 = s.Pane; Photo(Array.IndexOf(Skins, s)); shell.Source = photo; led.OpacityMask = in1 ? null : weave; pane.Visibility = in1 ? Visibility.Visible : Visibility.Collapsed; Color c = Look.C(s.Led);
      time.Tint(c); glow.Fill = new RadialGradientBrush(Color.FromArgb(58, c.R, (byte)Math.Min(255, c.G + 22), (byte)Math.Min(255, c.B + 33)), Color.FromArgb(0, c.R, c.G, c.B)); line.Foreground = Look.B(s.Text); ring.On = Look.B(s.On); ring.Off = Look.B(s.Off); ring.InvalidateVisual(); bar.On = Look.B(in1 ? "#FFD9B0" : s.On); bar.InvalidateVisual(); foreach (MetalKey k in keys.Children) k.Tone(s.Key); foreach (MetalKey k in wake.Children) k.Tone(s.Key); foreach (MetalKey k in keys2.Children) k.Tone(s.Key); foreach (MetalKey k in wake2.Children) k.Tone(s.Key); time2.Tint(c); line2.Foreground = Look.B(s.Text); ImageBrush skin1 = new ImageBrush(photo) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect(.07, .13, .6, .74), Stretch = Stretch.UniformToFill }; skin1.Freeze(); if (s.Round) { if (shell3.Source == null) { shell3.Source = Pic("clock_round.png", 0); glass3.Source = Pic("clock_glass.png", 0); } skin1 = new ImageBrush(shell3.Source) { Viewbox = new Rect(.07, .845, .86, .085), Stretch = Stretch.UniformToFill }; skin1.Freeze(); } frame.Background = skin1; foreach (StackPanel q in new[] { keys3, wake3 }) foreach (MetalKey k in q.Children) k.Tone(1); time2.Visibility = s.Round ? Visibility.Collapsed : Visibility.Visible; hands2.Visibility = s.Round ? Visibility.Visible : Visibility.Collapsed;
      led.Margin = in1 ? new Thickness(26, 14, 0, 0) : new Thickness(20, 15, 0, 0); bar.Margin = new Thickness(in1 ? 38 : 32, in1 ? 106.5 : 107, 0, 0); bar.Width = in1 ? 256 : 268; line.MaxWidth = in1 ? 254 : 270; bool steel = Data.skin == 1 || Data.skin == 4; mark.Fill = Look.B(Data.skin == 4 ? "#FF4A3D" : steel ? "#8A26282C" : "#8A3A2412"); mark.Stroke = Look.B(steel ? "#99FFFFFF" : "#66FFF1DC");
    }
    public static string SkinName(int k) { return Lang.T(Skins[k].Zh, Skins[k].En); }
    public void Wear(int k) { Data.skin = (k % Skins.Length + Skins.Length) % Skins.Length; Data.skinDay = Day(DateTime.Now); Dress(); Reshape(); Save(); if (Open && tab == 3) Page(); Tell(SkinName(Data.skin), 3); }
    // 每天換一款：像抽籤，七款都輪過才重來，而且不會和昨天一樣。當天自己手動換的，留到明天
    public static int Draw(SoundData d, Random r) { if (d.bag != null) d.bag.RemoveAll(delegate(int x) { return x < 0 || x >= Skins.Length || Skins[x].Round; }); if (d.bag == null || d.bag.Count == 0) d.bag = Enumerable.Range(0, Skins.Length).Where(delegate(int x) { return !Skins[x].Round; }).ToList(); List<int> ok = d.bag.Where(delegate(int x) { return x != d.skin; }).ToList(); if (ok.Count == 0) { d.bag = Enumerable.Range(0, Skins.Length).Where(delegate(int x) { return !Skins[x].Round; }).ToList(); ok = d.bag.Where(delegate(int x) { return x != d.skin; }).ToList(); } int k = ok[r.Next(ok.Count)]; d.bag.Remove(k); return k; }
    DateTime dressed; public void Daily(DateTime now) { if (now.Date == dressed) return; dressed = now.Date; if (Data.fixedSkin || Data.skinDay == Day(now) || Round) return;   /* 圓鐘是特地選來叫醒人的，不會半夜被換掉 */ Data.skin = Draw(Data, new Random()); Data.skinDay = Day(now); Dress(); Save(); if (Open && tab == 3) Page(); }
    // 選皮：七款一次看到，按一下就換
    int from; void Closet() { if (tab == 3) { tab = from; Page(); } else { from = tab; edit = null; tab = 3; Page(); } }
    UIElement SkinPage() {
      StackPanel w = new StackPanel { VerticalAlignment = VerticalAlignment.Center }, up = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }, low = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; w.Children.Add(up); w.Children.Add(low); BitmapSource[] pic = Small();
      for (int i = 0; i < Skins.Length; i++) {
        int me = i; bool on = me == Data.skin; Image im = new Image { Source = pic[i], Width = 90, Height = 46, Stretch = Stretch.Uniform }; if (Skins[i].Round) { CroppedBitmap cb = new CroppedBitmap(Pic("clock_round.png", 184), new Int32Rect(0, 0, (int)(184 * 810.0 / 1020), 133)); cb.Freeze(); im.Source = cb; } RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); TextBlock t = Look.Text(SkinName(i), 13, on ? "#FFD9B0" : "#D9FFFFFF", FontWeights.Medium); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 7, 0, 0); StackPanel s = new StackPanel(); s.Children.Add(im); s.Children.Add(t);
        Border b = new Border { Child = s, Padding = new Thickness(5, 12, 5, 9), Margin = new Thickness(1, 3, 1, 3), CornerRadius = new CornerRadius(14), Background = Look.B(on ? "#24E9B27C" : "#00FFFFFF"), BorderBrush = Look.B(on ? "#E9B27C" : "#00FFFFFF"), BorderThickness = new Thickness(1.2), Cursor = Cursors.Hand, ToolTip = SkinName(i) }; b.MouseEnter += delegate { if (me != Data.skin) b.Background = Look.B("#17FFFFFF"); }; b.MouseLeave += delegate { if (me != Data.skin) b.Background = Look.B("#00FFFFFF"); }; b.MouseLeftButtonUp += delegate { Wear(me); }; (i < 4 ? up : low).Children.Add(b);
      }
      Border day = Chip(Round ? Lang.T("叫醒時最大聲", "Full volume") : Data.fixedSkin ? Lang.T("固定這一款", "Keep this one") : Lang.T("每天自動換一款", "A new one every day"), !Data.fixedSkin || Round, delegate { if (Round) return; Data.fixedSkin = !Data.fixedSkin; if (Data.skinDay == null) Data.skinDay = Day(DateTime.Now); Save(); Page(); }); day.HorizontalAlignment = HorizontalAlignment.Center; day.Margin = new Thickness(0, 12, 0, 0); day.ToolTip = Round ? Lang.T("圓鐘會一直用，不會每天自動換掉", "This one stays, it is never swapped automatically") : Lang.T("七款都輪過才會重來。按一下切換", "Every finish gets its turn. Click to switch"); w.Children.Add(day);
      return new Grid { Margin = new Thickness(6, 0, 6, 10), Children = { w } };
    }

    // ---- 簡單模式：一小條，只留時間、一行字和四個鍵 ----
    public const double MW = 326, MH = 80; public double Wd { get { return Data.mini ? MW : W; } } public double Ht { get { return Data.mini ? MH : Round ? Up + H : H; } } public Action Shaped, HideMe;
    readonly Border frame = new Border { CornerRadius = new CornerRadius(23) }; readonly LedClock time2 = new LedClock(); readonly TextBlock line2 = Look.Text("", 13, Lit, FontWeights.Medium); MetalKey play2; readonly StackPanel keys2 = new StackPanel { Orientation = Orientation.Horizontal }, wake2 = new StackPanel { Orientation = Orientation.Horizontal }; Grid full1, mini1;
    const string GSlim = "M4,9.5 H20 V14.5 H4 Z", GWide = "M9.5,4.5 H4.5 V9.5 M14.5,19.5 H19.5 V14.5 M4.5,4.5 L10,10 M19.5,19.5 L14,14";
    Grid MiniBody() {
      Grid g = new Grid { Width = MW, Height = MH, Background = Brushes.Transparent, Cursor = Cursors.SizeAll, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; g.Children.Add(new Shade(23, 9, 5, .6) { Margin = new Thickness(2, 2, 2, 2) }); g.Children.Add(frame);
      LinearGradientBrush e = new LinearGradientBrush(Look.C("#8CFFFFFF"), Look.C("#26FFFFFF"), 90); e.Freeze(); g.Children.Add(new Border { CornerRadius = new CornerRadius(23), BorderBrush = e, BorderThickness = new Thickness(1), IsHitTestVisible = false }); g.Children.Add(new Border { Margin = new Thickness(7), CornerRadius = new CornerRadius(16.5), Background = PaneFill, BorderBrush = PaneEdge, BorderThickness = new Thickness(1), IsHitTestVisible = false });
      time2.LayoutTransform = new ScaleTransform(.54, .54); Put(g, time2, 12, 18); Put(g, hands2, 46, 13); line2.MaxWidth = 164; line2.TextTrimming = TextTrimming.CharacterEllipsis; line2.IsHitTestVisible = false; Put(g, line2, 147, 14);
      play2 = new MetalKey(46, 25, GPlay, null, true, Lang.T("播放／暫停", "Play / pause"), Radio.Toggle); keys2.Children.Add(play2); keys2.Children.Add(new MetalKey(36, 25, GNext, null, false, Lang.T("下一首", "Next"), Radio.Next) { Margin = new Thickness(4, 0, 4, 0) }); keys2.Children.Add(new MetalKey(36, 25, GList, null, false, Lang.T("音樂、鬧鐘、專注", "Music, alarms, focus"), delegate { Toggle(tab == 3 ? 0 : tab); })); keys2.Children.Add(new MetalKey(36, 25, GWide, null, false, Lang.T("換回完整的喇叭", "Full speaker"), delegate { Mini(false); }) { Margin = new Thickness(4, 0, 0, 0) }); Put(g, keys2, 145, 39);
      wake2.Children.Add(new MetalKey(66, 25, null, Lang.T("停止", "Stop"), true, null, delegate { StopRing(true); })); wake2.Children.Add(new MetalKey(96, 25, null, Lang.T("再等 5 分", "+5 min"), false, null, delegate { Snooze(5); }) { Margin = new Thickness(4, 0, 0, 0) }); wake2.Visibility = Visibility.Collapsed; Put(g, wake2, 145, 39); return g;
    }
    void Shape() { full1.Visibility = Data.mini ? Visibility.Collapsed : Visibility.Visible; full1.Margin = new Thickness(0, Round ? Up : 0, 0, 0); shell.Clip = Round ? new RectangleGeometry(new Rect(0, 2.9, W, H)) : null;   /* 頂上三顆小鍵被圓鐘的腳擋到，圓鐘款不畫 */ round1.Visibility = !Data.mini && Round ? Visibility.Visible : Visibility.Collapsed; mini1.Visibility = Data.mini ? Visibility.Visible : Visibility.Collapsed; Width = Wd; Height = Ht; }
    public void Mini(bool on) { Data.mini = on; Save(); Shape(); Face(); if (Shaped != null) Shaped(); }
    void Menu1(ContextMenu c) {
      c.Items.Clear(); c.Items.Add(Do(Data.mini ? Lang.T("換回完整的喇叭", "Full speaker") : Lang.T("簡單模式", "Simple mode"), delegate { Mini(!Data.mini); })); c.Items.Add(Do(Lang.T("換下一款外觀", "Next finish"), delegate { Wear(Data.skin + 1); })); c.Items.Add(Do((Data.fixedSkin ? "○  " : "●  ") + Lang.T("外觀每天自動換", "New finish every day"), delegate { Data.fixedSkin = !Data.fixedSkin; if (Data.skinDay == null) Data.skinDay = Day(DateTime.Now); Save(); }));
      c.Items.Add(new Separator()); c.Items.Add(Do(Lang.T("放回原位", "Put it back"), delegate { if (Drag != null) Drag("home"); })); c.Items.Add(Do(Lang.T("收起來（Ctrl+Alt+2 叫出來）", "Hide (Ctrl+Alt+2 brings it up)"), delegate { if (HideMe != null) HideMe(); }));
    }
    const string GDrop = "M12,3.5 C9,7.5 5.5,11 5.5,14.5 A6.5,6.5 0 0 0 18.5,14.5 C18.5,11 15,7.5 12,3.5 Z M9,15 A3.2,3.2 0 0 0 11.6,17.8", GMoon = "M19,14.5 A8,8 0 1 1 9.5,5 A6.4,6.4 0 0 0 19,14.5 Z";

    // ---- 定時關：最後一分鐘慢慢變小聲，再停 ----
    DateTime sleepAt = DateTime.MaxValue; int sleepMin; TextBlock sleepText;
    public bool Dozing { get { return sleepAt < DateTime.MaxValue; } }
    public void Doze(int min, DateTime now) { sleepMin = min; sleepAt = min <= 0 ? DateTime.MaxValue : now.AddMinutes(min); Radio.Fade = 1; if (sleepText != null) sleepText.Text = DozeName(now); Face(now); }
    int Left(DateTime now) { return Math.Max(1, (int)Math.Ceiling((sleepAt - now).TotalMinutes)); }
    string DozeName(DateTime now) { return Dozing ? Lang.T(Left(now) + " 分後關", "Off in " + Left(now) + " min") : Lang.T("定時關", "Sleep timer"); }
    void DozeBeat(DateTime now) {
      if (!Dozing) return; double s = (sleepAt - now).TotalSeconds; if (s <= 0) { sleepAt = DateTime.MaxValue; sleepMin = 0; if (Radio.Playing) Radio.Stop(); Radio.Fade = 1; } else Radio.Fade = s < 60 ? Math.Max(.02, s / 60) : 1;
      if (sleepText != null) { string t = DozeName(now); if (sleepText.Text != t) sleepText.Text = t; }
    }
    Border DozePill() { Border b = Pick2(GMoon, DozeName(DateTime.Now), Lang.T("放完就睡：15、30、60、90 分鐘後慢慢變小聲再關掉。按一下換", "Fade out and stop after 15, 30, 60 or 90 minutes. Click to change"), delegate { int[] m = { 15, 30, 60, 90, 0 }; int i = Dozing ? Array.IndexOf(m, sleepMin) : -1; Doze(Dozing && i < 0 ? 0 : m[(i + 1) % 5], DateTime.Now); }); sleepText = (TextBlock)((StackPanel)b.Child).Children[1]; return b; }

    // ---- 歌單 ----
    bool naming; string Cur { get { return string.IsNullOrEmpty(Data.cur) || !Data.lists.Contains(Data.cur) ? "" : Data.cur; } }
    public void Use(string list) { Data.cur = list; if (!Tags.Contains(Data.tag)) Data.tag = ""; naming = false; Save(); if (Open && tab == 0) Page(); }
    public bool AddList(string name) { name = (name ?? "").Trim(); if (name == "" || name.Length > 12 || Data.lists.Contains(name)) { naming = false; if (Open) Page(); return false; } Data.lists.Add(name); Use(name); Songs(); return true; }
    public void DropList(string name) { Data.lists.Remove(name); foreach (Track t in Data.tracks) if (t.list == name) t.list = null; foreach (Alarm a in Data.alarms) if (a.sound == "list:" + name) a.sound = "song"; if (Data.cur == name) Data.cur = ""; Songs(); }
    public void Into(Track t, string list) { t.list = string.IsNullOrEmpty(list) ? null : list; Songs(); }
    static MenuItem Do(string s, Action a) { MenuItem m = new MenuItem { Header = s }; m.Click += delegate { a(); }; return m; }
    static ContextMenu Sheet1() { ContextMenu c = new ContextMenu(); c.Resources.MergedDictionaries.Add(Look.Res()); return c; }
    void SongMenu(ContextMenu c, Track t) {
      c.Items.Clear(); foreach (string n in Data.lists) { string me = n; c.Items.Add(Do((t.list == me ? "●  " : "○  ") + Lang.T("放到「" + me + "」", "Put in " + me), delegate { Into(t, me); })); }
      foreach (string g0 in Tags) { string g = g0; c.Items.Add(Do((t.tag == g ? "●  " : "○  ") + En(g), delegate { t.tag = t.tag == g ? null : g; Songs(); })); }
      if (!string.IsNullOrEmpty(t.list)) c.Items.Add(Do(Lang.T("不放歌單", "No playlist"), delegate { Into(t, null); }));
    }
    UIElement Lists() {
      StackPanel p = new StackPanel { Orientation = Orientation.Horizontal }; Border all = Chip(Lang.T("全部", "All"), Cur == "", delegate { Use(""); }); p.Children.Add(all);
      foreach (string n in Data.lists) { string me = n; Border b = Chip(me, Cur == me, delegate { Use(me); }); b.ToolTip = Lang.T("只播這個歌單。按右鍵可以刪掉歌單（歌還在「全部」裡）", "Play this list only. Right-click to delete the list (songs stay in All)"); ContextMenu c = Sheet1(); c.Items.Add(Do(Lang.T("刪掉「" + me + "」歌單", "Delete the list " + me), delegate { DropList(me); })); b.ContextMenu = c; p.Children.Add(b); }
      if (naming) {
        TextBox x = new TextBox { Width = 96, FontSize = 13.5, MaxLength = 12, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center }; x.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) AddList(x.Text); else if (e.Key == Key.Escape) { naming = false; Page(); } };
        p.Children.Add(new Border { Child = x, Height = 30, CornerRadius = new CornerRadius(15), Padding = new Thickness(11, 0, 9, 0), Background = Look.B("#1FFFFFFF"), BorderBrush = Look.B("#E9B27C"), BorderThickness = new Thickness(1), ToolTip = Lang.T("歌單名稱，按 Enter", "List name, press Enter") }); if (Live) Dispatcher.BeginInvoke(new Action(delegate { x.Focus(); }), DispatcherPriority.Input);
      } else p.Children.Add(Look.Tool(Look.GPlus, 11, Lang.T("新增歌單", "New playlist"), delegate { naming = true; Page(); }));
      ScrollViewer v = new ScrollViewer { Content = p, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 0, 0, 6) }; v.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) { v.ScrollToHorizontalOffset(v.HorizontalOffset - e.Delta * .5); e.Handled = true; }; return v;
    }

    // ---- 番茄鐘 ----
    DateTime focusEnd = DateTime.MaxValue; TimeSpan focusLeft, focusAll; bool focusHeld, focusRest; TextBlock focusText, focusNote; LedLine focusBar; public Action<string, string, object[]> Ask;
    public bool Focusing { get { return focusHeld || focusEnd < DateTime.MaxValue; } } public bool Resting { get { return focusRest; } }
    int Work { get { return Data.work == 50 ? 50 : 25; } } int Rest { get { return Done1 > 0 && Done1 % 4 == 0 ? (Work == 50 ? 20 : 15) : Work == 50 ? 10 : 5; } }
    static string Day(DateTime d) { return d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }
    public int Done1 { get { return Data.focusDay == Day(DateTime.Now) ? Data.focusCount : 0; } }
    TimeSpan FocusLeft(DateTime now) { TimeSpan t = focusHeld ? focusLeft : focusEnd - now; return t < TimeSpan.Zero ? TimeSpan.Zero : t; }
    string FocusClock(DateTime now) { int s = Focusing ? (int)Math.Ceiling(FocusLeft(now).TotalSeconds) : Work * 60; return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }
    string FocusSay { get { return focusHeld ? Lang.T("暫停中", "Paused") : focusRest ? Lang.T("休息一下", "Take a break") : Focusing ? Lang.T("專注中　第 " + (Done1 + 1) + " 顆番茄", "Focus  no. " + (Done1 + 1)) : Lang.T("今天完成 " + Done1 + " 顆番茄", Done1 + " done today"); } }
    double FocusPart(DateTime now) { return Focusing && focusAll.TotalSeconds > 0 ? 1 - FocusLeft(now).TotalSeconds / focusAll.TotalSeconds : 0; }
    void FocusPageNow() { Awake(); if (Open && tab == 2) Page(); }
    public void FocusStart(bool rest, DateTime now) { focusRest = rest; focusAll = TimeSpan.FromMinutes(rest ? Rest : Work); focusEnd = now + focusAll; focusHeld = false; FocusPageNow(); Face(now); }
    public void FocusHold(DateTime now) { if (!Focusing) return; if (focusHeld) { focusEnd = now + focusLeft; focusHeld = false; } else { focusLeft = FocusLeft(now); focusHeld = true; focusEnd = DateTime.MaxValue; } FocusPageNow(); Face(now); }
    public void FocusStop(DateTime now) { focusEnd = DateTime.MaxValue; focusHeld = focusRest = false; FocusPageNow(); Face(now); }
    void FocusBeat(DateTime now) {
      if (Focusing && !focusHeld && now >= focusEnd) {
        bool was = focusRest; FocusStop(now); if (!was) { int n = Data.focusDay == Day(now) ? Data.focusCount : 0; Data.focusDay = Day(now); Data.focusCount = n + 1; Save(); }
        if (Ringing == null) {
          Radio.Bell("glass"); string say = was ? Lang.T("休息結束，繼續下一顆吧", "Break is over. Ready for the next one?") : Lang.T("專注時間到，休息 " + Rest + " 分鐘吧", "Well done. Take a " + Rest + " minute break");
          if (Ask != null) Ask(now.ToString("HH:mm"), say + (was ? "" : Lang.T("\n今天第 " + Data.focusCount + " 顆", "\nNo. " + Data.focusCount + " today")), new object[] { was ? Lang.T("開始專注", "Start focus") : Lang.T("開始休息", "Start break"), new Action(delegate { FocusStart(!was, DateTime.Now); }), was ? Lang.T("今天到這裡", "Done for now") : Lang.T("先不休息", "Skip"), new Action(delegate { }) }); if (Live) Later(1800, delegate { voice.Say(say); });
        }
        FocusPageNow();
      }
      if (Open && tab == 2 && focusText != null) { focusText.Text = FocusClock(now); focusBar.Part = FocusPart(now); focusBar.InvalidateVisual(); }
    }
    UIElement FocusPage() {
      DateTime now = DateTime.Now; StackPanel s = new StackPanel(); focusText = new TextBlock { Text = FocusClock(now), FontFamily = Look.Num, FontSize = 84, FontWeight = FontWeights.Light, Foreground = Look.B(focusRest ? "#BFEBD8" : "#FFEBD3"), HorizontalAlignment = HorizontalAlignment.Center, LineHeight = 90, LineStackingStrategy = LineStackingStrategy.BlockLineHeight }; s.Children.Add(focusText);
      focusBar = new LedLine { Height = 10, Width = 330, Show = true, Part = FocusPart(now), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) }; s.Children.Add(focusBar); focusNote = Look.Text(FocusSay, 14.5, "#D9FFFFFF", FontWeights.Medium); focusNote.HorizontalAlignment = HorizontalAlignment.Center; focusNote.Margin = new Thickness(0, 10, 0, 12); s.Children.Add(focusNote);
      StackPanel c = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Opacity = Focusing ? .45 : 1, IsHitTestVisible = !Focusing }; foreach (int w in new[] { 25, 50 }) { int me = w; c.Children.Add(Chip(me == 25 ? Lang.T("專注 25・休息 5", "25 / 5 min") : Lang.T("專注 50・休息 10", "50 / 10 min"), Work == me, delegate { Data.work = me; Save(); Page(); })); } s.Children.Add(c);
      StackPanel f = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; if (!Focusing) f.Children.Add(Pill(Lang.T("開始專注", "Start"), true, delegate { FocusStart(false, DateTime.Now); })); else { f.Children.Add(Pill(focusHeld ? Lang.T("繼續", "Resume") : Lang.T("暫停", "Pause"), true, delegate { FocusHold(DateTime.Now); })); f.Children.Add(Pill(Lang.T("結束", "Stop"), false, delegate { FocusStop(DateTime.Now); })); }
      return Foot(s, f);
    }
  }
}
