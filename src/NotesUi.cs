// OhmDeskside - 右邊：今天、待辦、便利貼
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace OhmDeskside {
  class NotesView : Grid {
    public const double W = 340;
    static readonly string[] Paper = { "#FFE28A", "#FFC4B0", "#BFE6D3", "#BFDDF7", "#DCCEF5", "#F3EEE3" };
    static readonly string[] Paper2 = { "#FFD56A", "#FFB09A", "#A6D9C0", "#A5CDF0", "#CBB8EE", "#E7DFCF" };
    readonly Notes data; public bool Live; readonly Glass glass = new Glass();
    readonly TextBlock count, hint, undo; public readonly CalView Cal; readonly TextBox add; readonly StackPanel todos = new StackPanel(), cards = new StackPanel();
    readonly DispatcherTimer save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }, gone = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
    Action undoAction; Border undoBar; public WeatherView Sky; public static Action VoiceType = Native.VoiceType;
    const string GMic = "M12,3 A3,3 0 0 1 15,6 V11 A3,3 0 0 1 9,11 V6 A3,3 0 0 1 12,3 M5.5,11 A6.5,6.5 0 0 0 18.5,11 M12,17.5 V21";
    // 按麥克風：游標放到那張紙的最後面，再叫出 Windows 的語音輸入，說的話直接變成字
    Border Mic(TextBox x, string color) { Border b = Look.Tool(GMic, 15, Lang.T("用說的（再按一次停止）", "Dictate (press again to stop)"), delegate { x.Focus(); Keyboard.Focus(x); x.CaretIndex = x.Text.Length; Dispatcher.BeginInvoke(VoiceType, DispatcherPriority.Input); }); ((Path)b.Child).Stroke = Look.B(color); return b; }
    public void Bye() { Sky.Bye(); Cal.Bye(); }
    public NotesView(Notes n) : this(n, false) { }
    public NotesView(Notes n, bool live) {
      data = n; Width = W; foreach (Due u in n.todos.Cast<Due>().Concat(n.cards.Cast<Due>())) { string rk; if (u.every == null && Remind.Repeat(u.text, DateTime.Now, out rk) != null) u.Read(DateTime.Now); }   // 以前寫的「每週三」也會動起來
      Resources.MergedDictionaries.Add(Look.Res());
      RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
      // 日期
      Sky = new WeatherView(live); Cal = new CalView(n, live, Sky);
      // 新增
      add = new TextBox { FontSize = 15, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center, Height = 24 };
      hint = Look.Text(Lang.T("記一件事，按 Enter", "Write it down, press Enter"), 15, "#8CFFFFFF", FontWeights.Normal); hint.IsHitTestVisible = false; hint.Margin = new Thickness(2, 0, 0, 0);
      add.TextChanged += delegate { hint.Visibility = add.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
      add.KeyDown += delegate(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { add.Text = ""; return; }
        if (e.Key != Key.Enter || add.Text.Trim().Length == 0) return;
        Todo nt = new Todo { id = Store.NewId(), text = add.Text.Trim() }; if (Cal.Other && Cal.Selected > DateTime.Now.Date) OnDay(nt, Cal.Selected); else nt.Read(DateTime.Now); data.todos.Insert(0, nt); add.Text = ""; FillTodos(); Touch(); Cal.Refresh();
      };
      Grid ag = new Grid(); ag.Children.Add(hint); ag.Children.Add(add); Border am = Mic(add, "#CCFFFFFF"); am.HorizontalAlignment = HorizontalAlignment.Right; am.Margin = new Thickness(0, -3, -6, -3); add.Margin = new Thickness(0, 0, 28, 0); ag.Children.Add(am);
      Border ab = new Border { CornerRadius = new CornerRadius(12), Background = Look.B("#1FFFFFFF"), BorderBrush = Look.B("#2EFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(14, 4, 14, 5), Child = ag, Cursor = Cursors.IBeam };
      ab.MouseLeftButtonDown += delegate { add.Focus(); }; add.GotKeyboardFocus += delegate { ab.BorderBrush = Look.B("#B3FF9E80"); }; add.LostKeyboardFocus += delegate { ab.BorderBrush = Look.B("#2EFFFFFF"); };
      count = Look.Text("", 13, "#A6FFFFFF", FontWeights.Normal); count.Margin = new Thickness(18, 3, 18, 11); count.Cursor = Cursors.Hand;
      count.MouseLeftButtonUp += delegate { List<Todo> d = data.todos.Where(delegate(Todo t) { return t.done && t.every == null; }).ToList(); if (d.Count == 0) return; List<Todo> all = data.todos.ToList(); data.todos.RemoveAll(delegate(Todo t) { return t.done && t.every == null; }); FillTodos(); Touch(); Undo(Lang.T("已清掉 " + d.Count + " 件", "Cleared " + d.Count), delegate { data.todos.Clear(); data.todos.AddRange(all); FillTodos(); }); };
      StackPanel top = new StackPanel(); top.Children.Add(Cal); top.Children.Add(ab); Cal.Saved = Touch; Cal.Picked = delegate { string[] wk = { "日", "一", "二", "三", "四", "五", "六" }; DateTime q = Cal.Selected; hint.Text = Cal.Other && q > DateTime.Now.Date ? Lang.T("記在 " + q.Month + "/" + q.Day + "（" + wk[(int)q.DayOfWeek] + "），按 Enter", "Add to " + q.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture)) : Lang.T("記一件事，按 Enter", "Write it down, press Enter"); };
      ScrollViewer list = new ScrollViewer { MaxHeight = 4 * 38 + 22, Content = todos, Margin = new Thickness(8, 0, 8, 0) }; top.Children.Add(list); SizeChangedEventHandler fit = delegate { double m = Math.Max(76, Math.Min(174, ActualHeight - (data.cards.Count > 0 ? 112 : 0) - (glass.ActualHeight - list.ActualHeight))); if (Math.Abs(m - list.MaxHeight) > .5) list.MaxHeight = m; }; glass.SizeChanged += fit; SizeChanged += fit;   /* 清單自動縮放，下面留得下「再貼一張」 */ Grid tail = new Grid(); tail.Children.Add(count); tail.Children.Add(NewCard()); top.Children.Add(tail);
      glass.Body.Child = top; Children.Add(glass);
      // 便利貼
      Grid low = new Grid(); SetRow(low, 1); low.Margin = new Thickness(0, 12, 0, 0);
      low.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); low.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
      low.Children.Add(new ScrollViewer { Content = cards });
      undo = Look.Text("", 13.5, "#FFFFFF", FontWeights.Normal);
      undoBar = new Border { Child = undo, CornerRadius = new CornerRadius(12), Background = Look.B("#E6191D2A"), BorderBrush = Look.B("#33FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 10, 0, 0), Cursor = Cursors.Hand, Visibility = Visibility.Collapsed };
      undoBar.MouseLeftButtonUp += delegate { if (undoAction != null) undoAction(); undoAction = null; undoBar.Visibility = Visibility.Collapsed; Touch(); };
      SetRow(undoBar, 1); low.Children.Add(undoBar); Children.Add(low);
      save.Tick += delegate { save.Stop(); Flush(); Cal.Refresh(); }; gone.Tick += delegate { gone.Stop(); undoBar.Visibility = Visibility.Collapsed; undoAction = null; };
      Today(DateTime.Now); FillTodos(); FillCards();
    }
    public void Today(DateTime d) {
      foreach (Action a in chipT.Concat(chipC).ToList()) a();
      Cal.Today(d);
    }
    // 在日曆點了別天再記事：記在那天。有寫時間用那個時間，沒寫就早上九點
    static void OnDay(Todo t, DateTime d) { string k; DateTime x = Remind.Find(t.text, d.Date, out k); if (k != null && x.Date == d.Date) { t.key = k; t.Set(x); } else { t.Read(DateTime.Now); if (t.when == null) t.Set(d.Date.AddHours(9)); } }
    Action again; public void Paint(Backdrop b, Point at, Size mon, double k) { if (again == null) glass.SizeChanged += delegate { again(); }; again = delegate { Paint(b, at, mon, k); }; glass.Paint(b, new Rect(at.X, at.Y, glass.ActualWidth * k, glass.ActualHeight * k), mon); }
    // ---- 時間提醒 ----
    IEnumerable<Due> Dues() { return data.todos.Where(delegate(Todo t) { return !t.done || t.every != null; }).Cast<Due>().Concat(data.cards.Cast<Due>()).Where(delegate(Due d) { return d.when != null && !d.mute && !d.fired; }); }
    public List<Due> DueNow(DateTime now) {   // 電腦關著時錯過的，三天內開機會補提醒
      List<Due> l = Dues().Where(delegate(Due d) { return d.At() <= now; }).ToList(); foreach (Due d in l.Where(delegate(Due x) { return (now - x.At()).TotalDays > 3; }).ToList()) { if (d.every != null) d.Roll(now); else d.fired = true; l.Remove(d); Touch(); }
      bool back = false; foreach (Todo t in l.OfType<Todo>()) if (t.done) { t.done = false; back = true; } if (back) FillTodos(); return l;   // 重複的事，時間到就從「做完了」變回來
    }
    public bool Waiting() { DateTime n = DateTime.Now; return Dues().Any(delegate(Due d) { return d.At() < n.AddHours(24); }); }
    readonly List<Action> chipT = new List<Action>(), chipC = new List<Action>(); public void Refresh() { foreach (Action a in chipT.Concat(chipC).ToList()) a(); Touch(); }   // 只重畫小鈴鐺，不打斷正在打的字
    public string Brief(DateTime now) {
      string[] w = { "日", "一", "二", "三", "四", "五", "六" }; List<Todo> open = data.todos.Where(delegate(Todo t) { return !t.done; }).ToList(); List<Due> soon = Dues().Where(delegate(Due d) { return d.At() > now && d.At().Date == now.Date; }).OrderBy(delegate(Due d) { return d.At(); }).ToList(); List<Todo> plain = open.Where(delegate(Todo t) { return t.when == null || t.mute || t.fired; }).ToList(); System.Text.StringBuilder s = new System.Text.StringBuilder(); string sky = Sky.Speak(now);
      if (Lang.Zh) {
        s.Append((now.Hour < 11 ? "早安，" : now.Hour < 18 ? "您好，" : "晚安，") + "今天是" + now.Month + "月" + now.Day + "日，星期" + w[(int)now.DayOfWeek] + "。"); if (sky != "") s.Append("\n" + sky); foreach (Due d in soon.Take(4)) s.Append("\n" + Clock.Speak(d.At(), now).Replace("今天", "") + "，" + Remind.Bare(d).Replace("\n", "，") + "。");
        if (plain.Count > 0) s.Append("\n待辦有" + plain.Count + "件：" + string.Join("、", plain.Take(4).Select(delegate(Todo t) { return t.text; }).ToArray()) + (plain.Count > 4 ? "，還有其他" + (plain.Count - 4) + "件" : "") + "。"); else if (soon.Count == 0) s.Append("\n今天沒有待辦，祝您有美好的一天。");
      } else {
        System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture; s.Append((now.Hour < 12 ? "Good morning. " : now.Hour < 18 ? "Hello. " : "Good evening. ") + "It is " + now.ToString("dddd, MMMM d", c) + "."); if (sky != "") s.Append("\n" + sky); foreach (Due d in soon.Take(4)) s.Append("\n" + d.At().ToString("h:mm tt", c) + ", " + Remind.Bare(d).Replace("\n", ", ") + ".");
        if (plain.Count > 0) s.Append("\nTo do: " + string.Join(", ", plain.Take(4).Select(delegate(Todo t) { return t.text; }).ToArray()) + (plain.Count > 4 ? ", and " + (plain.Count - 4) + " more" : "") + "."); else if (soon.Count == 0) s.Append("\nNothing on your list today.");
      }
      return s.ToString();
    }
    const string GBell = "M6,17 V11 A6,6 0 0 1 18,11 V17 L19.5,18.5 H4.5 Z M10.5,21 H13.5";
    // 小鈴鐺＋時間；按一下關掉或打開這個提醒
    Border Chip(Due d, bool paper) {
      StackPanel p = new StackPanel { Orientation = Orientation.Horizontal }; Path g = Look.Glyph(GBell, 12, "#FFFFFF", 1.7); TextBlock t = Look.Text("", 12.5, "#FFFFFF", FontWeights.Medium); t.FontFamily = Look.Num; t.Margin = new Thickness(6, 0, 0, 0); p.Children.Add(g); p.Children.Add(t); Border b = new Border { Child = p, Height = 22, CornerRadius = new CornerRadius(11), Padding = new Thickness(8, 0, 10, 0), HorizontalAlignment = paper ? HorizontalAlignment.Left : HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
      Action draw = delegate {
        if (d.when == null) { b.Visibility = Visibility.Collapsed; return; } b.Visibility = Visibility.Visible; bool on = !d.mute && !d.fired; string ink = paper ? (on ? "#FFFFFF" : "#992A2620") : on ? "#2A1C10" : "#99FFFFFF"; t.Text = d.fired ? Lang.T("提醒過了", "Reminded") : d.every != null ? Remind.Name(d.every) : Clock.Say(d.At(), DateTime.Now); t.TextDecorations = d.mute ? TextDecorations.Strikethrough : null; t.Foreground = Look.B(ink); g.Stroke = Look.B(ink); b.Background = Look.B(paper ? (on ? "#B8432E1C" : "#1F2A2620") : on ? "#E9B27C" : "#1FFFFFFF");
        b.ToolTip = d.fired ? null : d.mute ? Lang.T("不提醒。按一下打開", "Off. Click to turn on") : d.every != null ? Lang.T("會一直重複，下一次 ", "Repeats. Next: ") + Clock.Say(d.At(), DateTime.Now) + Lang.T("。按一下關掉", ". Click to turn off") : Lang.T("到時間喇叭會提醒。按一下關掉", "The speaker will remind you. Click to turn off");
      }; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; if (d.fired) return; d.mute = !d.mute; if (!d.mute && d.every != null && d.At() <= DateTime.Now) d.Roll(DateTime.Now); draw(); Touch(); }; b.Tag = draw; draw(); (paper ? chipC : chipT).Add(draw); return b;
    }
    void Touch() { save.Stop(); save.Start(); }
    public void Flush() { if (Live) Store.Save(data); }
    void Undo(string s, Action a) { undo.Text = s + Lang.T("　按這裡復原", "  Click to undo"); undoAction = a; undoBar.Visibility = Visibility.Visible; gone.Stop(); gone.Start(); }

    void FillTodos() {
      todos.Children.Clear(); chipT.Clear();
      foreach (Todo t in data.todos.OrderBy(delegate(Todo x) { return x.done ? 1 : 0; })) todos.Children.Add(Row(t));
      int left = data.todos.Count(delegate(Todo x) { return !x.done; }), d = data.todos.Count(delegate(Todo x) { return x.done && x.every == null; });
      count.Text = data.todos.Count == 0 ? Lang.T("還沒有事情，今天很清爽", "Nothing yet. A clear day.") : (left == 0 ? Lang.T("全部做完了", "All done") : Lang.T("還有 " + left + " 件", left + " left")) + (d > 0 ? Lang.T("　清掉做完的 " + d + " 件", "   Clear " + d + " done") : "");
    }
    UIElement Row(Todo t) {
      Grid g = new Grid { Height = 38, Background = Brushes.Transparent };
      Ellipse ring = new Ellipse { Width = 20, Height = 20, Stroke = Look.B(t.done ? "#74E0B5" : "#A6FFFFFF"), StrokeThickness = 1.6, Fill = t.done ? Look.B("#74E0B5") : Brushes.Transparent };
      Grid tick = new Grid { Width = 34, Height = 38, HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = t.done ? Lang.T("還沒做完", "Not done") : Lang.T("做完了", "Done") }; tick.Children.Add(ring);
      if (t.done) tick.Children.Add(Look.Glyph(Look.GTick, 10, "#12202A", 2));
      tick.MouseLeftButtonUp += delegate { t.done = !t.done; FillTodos(); Touch(); };
      TextBox x = new TextBox { Text = t.text, FontSize = 15, Foreground = Look.B(t.done ? "#80FFFFFF" : "#F7F9FD"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(38, 0, 30, 0), Height = 26 };
      if (t.done) x.TextDecorations = TextDecorations.Strikethrough;
      Border when = Chip(t, false); when.Margin = new Thickness(0, 0, 28, 0); Action room = delegate { x.Margin = new Thickness(38, 0, t.every == null && t.when != null && !t.done ? 128 : 30, 0); bool two = t.every != null; g.Height = two ? 58 : 38; tick.VerticalAlignment = two ? VerticalAlignment.Top : VerticalAlignment.Center; x.VerticalAlignment = two ? VerticalAlignment.Top : VerticalAlignment.Center; if (two) x.Margin = new Thickness(38, 6, 30, 0); when.HorizontalAlignment = two ? HorizontalAlignment.Left : HorizontalAlignment.Right; when.VerticalAlignment = two ? VerticalAlignment.Bottom : VerticalAlignment.Center; when.Margin = two ? new Thickness(38, 0, 0, 3) : new Thickness(0, 0, 28, 0); if (t.done && !two) when.Visibility = Visibility.Collapsed; }; /* 重複的字比較長，標籤放第二行 */ room();
      x.TextChanged += delegate { t.text = x.Text; if (t.Read(DateTime.Now)) { ((Action)when.Tag)(); room(); } Touch(); }; x.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) add.Focus(); };
      Border del = Look.Tool(Look.GX, 9, Lang.T("刪掉", "Delete"), delegate { int at = data.todos.IndexOf(t); data.todos.Remove(t); FillTodos(); Touch(); Undo(Lang.T("已刪掉一件", "Deleted"), delegate { data.todos.Insert(Math.Min(at, data.todos.Count), t); FillTodos(); }); });
      del.HorizontalAlignment = HorizontalAlignment.Right; del.Opacity = 0; g.MouseEnter += delegate { del.Opacity = 1; }; g.MouseLeave += delegate { del.Opacity = 0; };
      g.Children.Add(tick); g.Children.Add(x); g.Children.Add(when); g.Children.Add(del); return g;
    }

    void FillCards() {
      cards.Children.Clear(); chipC.Clear();
      foreach (Card c in data.cards) cards.Children.Add(Sticky(c));
    }
    // 「再貼一張」固定在玻璃板右下角，便利貼再多也看得到
    Border NewCard() {
      TextBlock t = Look.Text(Lang.T("再貼一張", "New note"), 13, "#FFE9B8", FontWeights.Medium); t.Margin = new Thickness(6, 0, 0, 1);
      StackPanel s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(Look.Glyph(Look.GPlus, 9, "#FFE9B8", 1.8)); s.Children.Add(t);
      Border b = new Border { Child = s, Height = 27, CornerRadius = new CornerRadius(13.5), Padding = new Thickness(11, 0, 12, 0), Margin = new Thickness(0, 0, 14, 9), Background = Look.B("#24FFDE8A"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
      b.MouseEnter += delegate { b.Background = Look.B("#47FFDE8A"); }; b.MouseLeave += delegate { b.Background = Look.B("#24FFDE8A"); };
      b.MouseLeftButtonUp += delegate { Card c = new Card { id = Store.NewId(), text = "", color = data.cards.Count == 0 ? 0 : (data.cards[data.cards.Count - 1].color + 1) % Paper.Length }; data.cards.Insert(0, c); FillCards(); Touch(); FocusCard(0); }; return b;
    }
    void FocusCard(int i) { Dispatcher.BeginInvoke(new Action(delegate { TextBox t = ((FrameworkElement)cards.Children[i]).Tag as TextBox; if (t != null) { t.Focus(); t.BringIntoView(); } }), DispatcherPriority.Input); }
    UIElement Sticky(Card c) {
      int k = Math.Abs(c.color) % Paper.Length;
      Border paper = new Border { CornerRadius = new CornerRadius(4, 14, 4, 14), Background = new LinearGradientBrush(Look.C(Paper[k]), Look.C(Paper2[k]), 75), Padding = new Thickness(16, 12, 14, 8), MinHeight = 88 };
      Shade shade = new Shade(10, 7, 4, .5);
      TextBox x = new TextBox { Text = c.text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 15, Foreground = Look.B("#2A2620"), CaretBrush = Look.B("#2A2620"), MinHeight = 46, MaxHeight = 190 };
      TextBlock.SetLineHeight(x, 23); x.SetValue(System.Windows.Documents.Block.LineHeightProperty, 23.0);
      Border when = Chip(c, true); when.Margin = new Thickness(0, 4, 0, 4); x.TextChanged += delegate { c.text = x.Text; if (c.Read(DateTime.Now)) ((Action)when.Tag)(); Touch(); };
      StackPanel dots = new StackPanel { Orientation = Orientation.Horizontal, Opacity = 0, Height = 20 };
      for (int i = 0; i < Paper.Length; i++) { int me = i; Border d = new Border { Width = 20, Height = 20, Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = new Ellipse { Width = 13, Height = 13, Fill = Look.B(Paper2[i]), Stroke = Look.B(me == k ? "#B32A2620" : "#4D2A2620"), StrokeThickness = me == k ? 2 : 1 } }; d.MouseLeftButtonUp += delegate { c.color = me; FillCards(); Touch(); }; dots.Children.Add(d); }
      Border del = Look.Tool(Look.GX, 9, Lang.T("撕掉這張", "Remove"), delegate { int at = data.cards.IndexOf(c); data.cards.Remove(c); FillCards(); Touch(); Undo(Lang.T("已撕掉一張", "Removed"), delegate { data.cards.Insert(Math.Min(at, data.cards.Count), c); FillCards(); }); });
      ((Path)del.Child).Stroke = Look.B("#992A2620"); del.Height = 20; del.Width = 24; del.HorizontalAlignment = HorizontalAlignment.Right; del.Opacity = 0;
      Grid foot = new Grid { Height = 20 }; foot.Children.Add(dots); foot.Children.Add(del); Border say = Mic(x, "#B32A2620"); say.Height = 24; say.Width = 28; say.HorizontalAlignment = HorizontalAlignment.Right; say.Margin = new Thickness(0, -2, 26, -2); foot.Children.Add(say);
      StackPanel s = new StackPanel(); s.Children.Add(x); s.Children.Add(when); s.Children.Add(foot); paper.Child = s;
      Grid g = new Grid { Margin = new Thickness(0, 0, 0, 12), Tag = x }; g.Children.Add(shade); g.Children.Add(paper);
      g.MouseEnter += delegate { dots.BeginAnimation(OpacityProperty, Look.To(1, 120)); del.BeginAnimation(OpacityProperty, Look.To(1, 120)); }; g.MouseLeave += delegate { dots.BeginAnimation(OpacityProperty, Look.To(0, 160)); del.BeginAnimation(OpacityProperty, Look.To(0, 160)); };
      return g;
    }
  }
}
