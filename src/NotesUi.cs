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
    readonly TextBlock day, rest, count, hint, undo; readonly TextBox add; readonly StackPanel todos = new StackPanel(), cards = new StackPanel();
    readonly DispatcherTimer save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }, gone = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
    Action undoAction; Border undoBar; public WeatherView Sky; public static Action VoiceType = Native.VoiceType;
    const string GMic = "M12,3 A3,3 0 0 1 15,6 V11 A3,3 0 0 1 9,11 V6 A3,3 0 0 1 12,3 M5.5,11 A6.5,6.5 0 0 0 18.5,11 M12,17.5 V21";
    // 按麥克風：游標放到那張紙的最後面，再叫出 Windows 的語音輸入，說的話直接變成字
    Border Mic(TextBox x, string color) { Border b = Look.Tool(GMic, 15, Lang.T("用說的（再按一次停止）", "Dictate (press again to stop)"), delegate { x.Focus(); Keyboard.Focus(x); x.CaretIndex = x.Text.Length; Dispatcher.BeginInvoke(VoiceType, DispatcherPriority.Input); }); ((Path)b.Child).Stroke = Look.B(color); return b; }
    public void Bye() { Sky.Bye(); }
    public NotesView(Notes n) : this(n, false) { }
    public NotesView(Notes n, bool live) {
      data = n; Width = W; Resources.MergedDictionaries.Add(Look.Res());
      RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
      // 日期
      day = Look.Text("", 58, "#FFFFFF", FontWeights.Light); day.FontFamily = Look.Num; day.LineHeight = 58; day.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
      rest = Look.Text("", 15, "#D9FFFFFF", FontWeights.Medium); rest.Margin = new Thickness(12, 8, 0, 0); rest.LineHeight = 22;
      StackPanel date = new StackPanel { Orientation = Orientation.Horizontal }; date.Children.Add(day); date.Children.Add(rest); Sky = new WeatherView(live); Grid head = new Grid { Margin = new Thickness(18, 12, 16, 6) }; head.Children.Add(date); head.Children.Add(Sky);
      // 新增
      add = new TextBox { FontSize = 15, Foreground = Look.B("#FFFFFF"), CaretBrush = Look.B("#FFFFFF"), VerticalContentAlignment = VerticalAlignment.Center, Height = 24 };
      hint = Look.Text(Lang.T("記一件事，按 Enter", "Write it down, press Enter"), 15, "#8CFFFFFF", FontWeights.Normal); hint.IsHitTestVisible = false; hint.Margin = new Thickness(2, 0, 0, 0);
      add.TextChanged += delegate { hint.Visibility = add.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
      add.KeyDown += delegate(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { add.Text = ""; return; }
        if (e.Key != Key.Enter || add.Text.Trim().Length == 0) return;
        data.todos.Insert(0, new Todo { id = Store.NewId(), text = add.Text.Trim() }); add.Text = ""; FillTodos(); Touch();
      };
      Grid ag = new Grid(); ag.Children.Add(hint); ag.Children.Add(add); Border am = Mic(add, "#CCFFFFFF"); am.HorizontalAlignment = HorizontalAlignment.Right; am.Margin = new Thickness(0, -3, -6, -3); add.Margin = new Thickness(0, 0, 28, 0); ag.Children.Add(am);
      Border ab = new Border { CornerRadius = new CornerRadius(12), Background = Look.B("#1FFFFFFF"), BorderBrush = Look.B("#2EFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(14, 4, 14, 8), Child = ag, Cursor = Cursors.IBeam };
      ab.MouseLeftButtonDown += delegate { add.Focus(); }; add.GotKeyboardFocus += delegate { ab.BorderBrush = Look.B("#B3FF9E80"); }; add.LostKeyboardFocus += delegate { ab.BorderBrush = Look.B("#2EFFFFFF"); };
      count = Look.Text("", 13, "#A6FFFFFF", FontWeights.Normal); count.Margin = new Thickness(18, 4, 18, 14); count.Cursor = Cursors.Hand;
      count.MouseLeftButtonUp += delegate { List<Todo> d = data.todos.Where(delegate(Todo t) { return t.done; }).ToList(); if (d.Count == 0) return; List<Todo> all = data.todos.ToList(); data.todos.RemoveAll(delegate(Todo t) { return t.done; }); FillTodos(); Touch(); Undo(Lang.T("已清掉 " + d.Count + " 件", "Cleared " + d.Count), delegate { data.todos.Clear(); data.todos.AddRange(all); FillTodos(); }); };
      StackPanel top = new StackPanel(); top.Children.Add(head); top.Children.Add(Sky.Picker); top.Children.Add(ab);
      top.Children.Add(new ScrollViewer { MaxHeight = 5 * 38, Content = todos, Margin = new Thickness(8, 0, 8, 0) }); top.Children.Add(count);
      glass.Body.Child = top; Children.Add(glass);
      // 便利貼
      Grid low = new Grid(); SetRow(low, 1); low.Margin = new Thickness(0, 12, 0, 0);
      low.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); low.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
      low.Children.Add(new ScrollViewer { Content = cards });
      undo = Look.Text("", 13.5, "#FFFFFF", FontWeights.Normal);
      undoBar = new Border { Child = undo, CornerRadius = new CornerRadius(12), Background = Look.B("#E6191D2A"), BorderBrush = Look.B("#33FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 10, 0, 0), Cursor = Cursors.Hand, Visibility = Visibility.Collapsed };
      undoBar.MouseLeftButtonUp += delegate { if (undoAction != null) undoAction(); undoAction = null; undoBar.Visibility = Visibility.Collapsed; Touch(); };
      SetRow(undoBar, 1); low.Children.Add(undoBar); Children.Add(low);
      save.Tick += delegate { save.Stop(); Flush(); }; gone.Tick += delegate { gone.Stop(); undoBar.Visibility = Visibility.Collapsed; undoAction = null; };
      Today(DateTime.Now); FillTodos(); FillCards();
    }
    public void Today(DateTime d) {
      day.Text = d.Day.ToString(); string[] w = { "日", "一", "二", "三", "四", "五", "六" };
      rest.Text = Lang.Zh ? d.Month + " 月\n星期" + w[(int)d.DayOfWeek] : d.ToString("MMM\nddd", System.Globalization.CultureInfo.InvariantCulture);
    }
    Action again; public void Paint(Backdrop b, Point at, Size mon, double k) { if (again == null) glass.SizeChanged += delegate { again(); }; again = delegate { Paint(b, at, mon, k); }; glass.Paint(b, new Rect(at.X, at.Y, glass.ActualWidth * k, glass.ActualHeight * k), mon); }
    void Touch() { save.Stop(); save.Start(); }
    public void Flush() { if (Live) Store.Save(data); }
    void Undo(string s, Action a) { undo.Text = s + Lang.T("　按這裡復原", "  Click to undo"); undoAction = a; undoBar.Visibility = Visibility.Visible; gone.Stop(); gone.Start(); }

    void FillTodos() {
      todos.Children.Clear();
      foreach (Todo t in data.todos.OrderBy(delegate(Todo x) { return x.done ? 1 : 0; })) todos.Children.Add(Row(t));
      int left = data.todos.Count(delegate(Todo x) { return !x.done; }), d = data.todos.Count - left;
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
      x.TextChanged += delegate { t.text = x.Text; Touch(); }; x.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) add.Focus(); };
      Border del = Look.Tool(Look.GX, 9, Lang.T("刪掉", "Delete"), delegate { int at = data.todos.IndexOf(t); data.todos.Remove(t); FillTodos(); Touch(); Undo(Lang.T("已刪掉一件", "Deleted"), delegate { data.todos.Insert(Math.Min(at, data.todos.Count), t); FillTodos(); }); });
      del.HorizontalAlignment = HorizontalAlignment.Right; del.Opacity = 0; g.MouseEnter += delegate { del.Opacity = 1; }; g.MouseLeave += delegate { del.Opacity = 0; };
      g.Children.Add(tick); g.Children.Add(x); g.Children.Add(del); return g;
    }

    void FillCards() {
      cards.Children.Clear();
      foreach (Card c in data.cards) cards.Children.Add(Sticky(c));
      TextBlock t = Look.Text(Lang.T("再貼一張", "New note"), 14, "#E6FFFFFF", FontWeights.Medium); t.Margin = new Thickness(8, 0, 0, 0);
      StackPanel s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; s.Children.Add(Look.Glyph(Look.GPlus, 11, "#E6FFFFFF", 1.8)); s.Children.Add(t);
      Border b = new Border { Child = s, Height = 42, CornerRadius = new CornerRadius(14), Background = Look.B("#A6171B2B"), BorderBrush = Look.B("#33FFFFFF"), BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
      b.MouseEnter += delegate { b.Background = Look.B("#D9222940"); }; b.MouseLeave += delegate { b.Background = Look.B("#A6171B2B"); };
      b.MouseLeftButtonUp += delegate { Card c = new Card { id = Store.NewId(), text = "", color = data.cards.Count == 0 ? 0 : (data.cards[data.cards.Count - 1].color + 1) % Paper.Length }; data.cards.Add(c); FillCards(); Touch(); FocusCard(data.cards.Count - 1); };
      cards.Children.Add(b);
    }
    void FocusCard(int i) { Dispatcher.BeginInvoke(new Action(delegate { TextBox t = ((FrameworkElement)cards.Children[i]).Tag as TextBox; if (t != null) { t.Focus(); t.BringIntoView(); } }), DispatcherPriority.Input); }
    UIElement Sticky(Card c) {
      int k = Math.Abs(c.color) % Paper.Length;
      Border paper = new Border { CornerRadius = new CornerRadius(4, 14, 4, 14), Background = new LinearGradientBrush(Look.C(Paper[k]), Look.C(Paper2[k]), 75), Padding = new Thickness(16, 12, 14, 8), MinHeight = 88 };
      Shade shade = new Shade(10, 7, 4, .5);
      TextBox x = new TextBox { Text = c.text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 15, Foreground = Look.B("#2A2620"), CaretBrush = Look.B("#2A2620"), MinHeight = 46, MaxHeight = 190 };
      TextBlock.SetLineHeight(x, 23); x.SetValue(System.Windows.Documents.Block.LineHeightProperty, 23.0);
      x.TextChanged += delegate { c.text = x.Text; Touch(); };
      StackPanel dots = new StackPanel { Orientation = Orientation.Horizontal, Opacity = 0, Height = 20 };
      for (int i = 0; i < Paper.Length; i++) { int me = i; Border d = new Border { Width = 20, Height = 20, Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = new Ellipse { Width = 13, Height = 13, Fill = Look.B(Paper2[i]), Stroke = Look.B(me == k ? "#B32A2620" : "#4D2A2620"), StrokeThickness = me == k ? 2 : 1 } }; d.MouseLeftButtonUp += delegate { c.color = me; FillCards(); Touch(); }; dots.Children.Add(d); }
      Border del = Look.Tool(Look.GX, 9, Lang.T("撕掉這張", "Remove"), delegate { int at = data.cards.IndexOf(c); data.cards.Remove(c); FillCards(); Touch(); Undo(Lang.T("已撕掉一張", "Removed"), delegate { data.cards.Insert(Math.Min(at, data.cards.Count), c); FillCards(); }); });
      ((Path)del.Child).Stroke = Look.B("#992A2620"); del.Height = 20; del.Width = 24; del.HorizontalAlignment = HorizontalAlignment.Right; del.Opacity = 0;
      Grid foot = new Grid { Height = 20 }; foot.Children.Add(dots); foot.Children.Add(del); Border say = Mic(x, "#B32A2620"); say.Height = 24; say.Width = 28; say.HorizontalAlignment = HorizontalAlignment.Right; say.Margin = new Thickness(0, -2, 26, -2); foot.Children.Add(say);
      StackPanel s = new StackPanel(); s.Children.Add(x); s.Children.Add(foot); paper.Child = s;
      Grid g = new Grid { Margin = new Thickness(0, 0, 0, 12), Tag = x }; g.Children.Add(shade); g.Children.Add(paper);
      g.MouseEnter += delegate { dots.BeginAnimation(OpacityProperty, Look.To(1, 120)); del.BeginAnimation(OpacityProperty, Look.To(1, 120)); }; g.MouseLeave += delegate { dots.BeginAnimation(OpacityProperty, Look.To(0, 160)); del.BeginAnimation(OpacityProperty, Look.To(0, 160)); };
      return g;
    }
  }
}
