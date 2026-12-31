// OhmDeskside - 聲控：用 Windows 內建的離線語音，不連網、不錄音。打開才佔用麥克風
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace OhmDeskside {
  class Voice : IDisposable {
    SpeechRecognitionEngine ear; SpeechSynthesizer mouth; public Action<string, float> Heard; public Action<int> Level; public Action<string> Guess, Missed; public Action<bool> Talking; public string Error; public System.IO.Stream Feed;
    public const double Sure = .72;
    static Choices C(params string[] s) { return new Choices(s); }
    static string Han(int n) { const string d = "零一二三四五六七八九"; if (n < 10) return "" + d[n]; return (n / 10 == 1 ? "" : "" + d[n / 10]) + "十" + (n % 10 == 0 ? "" : "" + d[n % 10]); }
    static GrammarBuilder B(params object[] p) { GrammarBuilder g = new GrammarBuilder(); g.Culture = new CultureInfo("zh-TW"); foreach (object o in p) { if (o is string) g.Append((string)o); else if (o is Choices) g.Append((Choices)o); else { Choices c = ((Choices[])o)[0]; g.Append(new GrammarBuilder(c), 0, 1); } } return g; }
    static Choices[] Maybe(params string[] s) { return new[] { C(s) }; }
    public static Grammar Make(List<Track> tracks, List<string> lists) {
      string[] hours = Enumerable.Range(0, 24).Select(delegate(int i) { return (i == 2 ? "兩" : Han(i)) + "點"; }).ToArray(), mins = Enumerable.Range(1, 59).Select(delegate(int i) { return Han(i) + "分"; }).Concat(Enumerable.Range(1, 59).Select(delegate(int i) { return i < 10 ? "零" + Han(i) : Han(i); })).Concat(new[] { "半", "整" }).ToArray();
      string[] week = "一二三四五六日".SelectMany(delegate(char c) { return new[] { "每週" + c, "星期" + c, "每個星期" + c }; }).ToArray(), days = new[] { "今天", "明天", "後天", "每天", "平日", "週末" }.Concat(week).ToArray();
      List<string> act = new List<string> { "叫我", "叫我起床", "提醒我", "放歌", "放音樂", "播歌", "響鈴", "的鬧鐘" }; foreach (Track t in tracks) { string n = Hear.Clean(t.name); if (n.Length > 1 && n.Length < 25) act.Add("播放" + n); } foreach (string l in lists ?? new List<string>()) if (Hear.Clean(l) != "") act.Add("播放" + Hear.Clean(l) + "歌單");
      Choices num = C(Enumerable.Range(1, 60).Select(Han).Concat(new[] { "兩", "半" }).ToArray());
      Choices all = new Choices(
        B(Maybe("設定", "幫我設", "幫我設定"), Maybe(days), Maybe("凌晨", "早上", "上午", "中午", "下午", "傍晚", "晚上"), C(hours), Maybe(mins), Maybe(act.ToArray())),
        B(num, C("分鐘後", "小時後", "個小時後"), Maybe(act.Concat(new[] { "關掉", "關掉音樂", "停止", "停止播放" }).ToArray())), B("再睡", Maybe("一分鐘", "三分鐘", "五分鐘", "十分鐘", "十五分鐘", "二十分鐘", "半小時")),
        B(C(new[] { "停止", "停下來", "暫停", "繼續", "下一首", "換一首", "大聲一點", "小聲一點", "全螢幕", "離開全螢幕", "現在幾點", "鬧鐘設幾點", "取消鬧鐘", "取消全部鬧鐘", "放歌", "放音樂", "播歌", "播放音樂", "早安", "早安播報", "今天天氣", "今天天氣如何", "重複播放", "全部重複", "單曲重複", "隨機播放", "播放MV", "放MV", "播放影片", "好了", "起床了", "關掉", "取消定時", "開始番茄鐘", "停止番茄鐘", "暫停番茄鐘", "開始專注", "結束專注", "換顏色", "播放全部歌單" }.Concat(tracks.Any(delegate(Track t) { return t.tube != null; }) ? new[] { "播放YouTube", "放YouTube" } : new string[0]).Concat(act.Where(delegate(string x) { return x.StartsWith("播放"); })).ToArray())));
      GrammarBuilder g = new GrammarBuilder(); g.Culture = new CultureInfo("zh-TW"); g.Append(new GrammarBuilder(C("嗨歐姆", "歐姆鬧鐘")), 0, 1); g.Append(all); return new Grammar(g);
    }
    static RecognizerInfo Zh() { return SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(delegate(RecognizerInfo r) { return r.Culture.Name == "zh-TW"; }); }
    public static bool Can { get { try { return Zh() != null; } catch { return false; } } }
    // file 有值時改聽音檔（自我檢查用）
    public bool Start(List<Track> tracks, List<string> lists, string file) {
      try {
        Stop(); RecognizerInfo r = Zh(); if (r == null) { Error = Lang.T("這台電腦沒有中文語音，請到 Windows 設定加入「中文（台灣）」語音", "Voice control needs the zh-TW speech pack"); return false; }
        ear = new SpeechRecognitionEngine(r); ear.LoadGrammar(Make(tracks, lists)); ear.EndSilenceTimeout = TimeSpan.FromMilliseconds(500); if (Feed != null) ear.SetInputToAudioStream(Feed, new System.Speech.AudioFormat.SpeechAudioFormatInfo(16000, System.Speech.AudioFormat.AudioBitsPerSample.Sixteen, System.Speech.AudioFormat.AudioChannel.Mono)); else if (file == null) ear.SetInputToDefaultAudioDevice(); else ear.SetInputToWaveFile(file);
        ear.SpeechRecognized += delegate(object s, SpeechRecognizedEventArgs e) { if (Heard != null && !busy) Heard(e.Result.Text, e.Result.Confidence); };
        ear.AudioLevelUpdated += delegate(object s, AudioLevelUpdatedEventArgs e) { if (Level != null && !busy) Level(e.AudioLevel); }; ear.SpeechHypothesized += delegate(object s, SpeechHypothesizedEventArgs e) { if (Guess != null && !busy) Guess(e.Result.Text); }; ear.SpeechRecognitionRejected += delegate(object s, SpeechRecognitionRejectedEventArgs e) { if (Missed != null && !busy) Missed(e.Result == null ? "" : e.Result.Text); };
        if (file == null) ear.RecognizeAsync(RecognizeMode.Multiple); return true;
      } catch (Exception e) { Error = Lang.T("麥克風打不開：", "Cannot open the microphone: ") + e.Message; Stop(); return false; }
    }
    public string Once(out float sure) { RecognitionResult r = ear.Recognize(TimeSpan.FromSeconds(8)); sure = r == null ? 0 : r.Confidence; return r == null ? "" : r.Text; }
    public void Stop() { if (ear == null) return; SpeechRecognitionEngine e = ear; ear = null; try { e.RecognizeAsyncCancel(); } catch { } System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { e.Dispose(); } catch { } }); }
    // 講完就按掉：先把正在聽的那句聽完，再放開麥克風
    public void Finish() { if (ear == null) return; SpeechRecognitionEngine e = ear; ear = null; System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { e.RecognizeAsyncStop(); System.Threading.Thread.Sleep(3500); e.RecognizeAsyncCancel(); } catch { } try { e.Dispose(); } catch { } }); }
    volatile bool busy;
    public void Say(string s) {
      try {
        if (mouth == null) { mouth = new SpeechSynthesizer(); mouth.SetOutputToDefaultAudioDevice(); VoiceInfo v = mouth.GetInstalledVoices().Select(delegate(InstalledVoice x) { return x.VoiceInfo; }).FirstOrDefault(delegate(VoiceInfo x) { return Lang.Zh ? x.Culture.Name == "zh-TW" : x.Culture.TwoLetterISOLanguageName == "en"; }); if (v != null) mouth.SelectVoice(v.Name); mouth.SpeakStarted += delegate { busy = true; if (Talking != null) Talking(true); }; mouth.SpeakCompleted += delegate { busy = false; if (Talking != null) Talking(false); }; }
        mouth.SpeakAsyncCancelAll(); busy = true; mouth.SpeakAsync(s);
      } catch { busy = false; }
    }
    public void Hush() { if (mouth != null) try { mouth.SpeakAsyncCancelAll(); } catch { } }
    public void Dispose() { Stop(); if (mouth != null) try { mouth.Dispose(); } catch { } }
  }
}
