// OhmDeskside - 響鈴時聽人喊停：鬧鐘一響就開麥克風。鈴聲每響 3.8 秒安靜 2.6 秒，專心聽；聽到有人在講就立刻安靜，等想完
using System;
using System.Linq;
using System.Windows.Threading;

namespace OhmDeskside {
  partial class SpeakerView {
    Ear guard; DispatcherTimer beat2; bool heard, thinking; DateTime turnAt, voiceAt; string guardSay = "";
    public bool Guarding { get { return guard != null; } }
    public void GuardOn(string wav) {
      if (Noting || Ringing == null || !Ear.Can) return; GuardOff(); if (Live) Loud.MicOpen(); string s = Ringing.sound; bool bell = s == null || Chime.Ids.Contains(s) || Radio.Title == Chime.Name("twin");
      Ear e = new Ear(); heard = thinking = false; turnAt = DateTime.MaxValue; voiceAt = DateTime.MinValue; guardSay = Lang.T("時間到了", "Time is up");
      e.Said = delegate(char k, string x) { if (k != 'L') Dispatcher.BeginInvoke(new Action(delegate { if (guard == e) GuardSaid(k, x); })); };
      if (!e.Start(new string[0], wav, "--stop 1 --bell " + (bell ? "1" : "0"))) { if (Live) Loud.MicShut(); return; }
      guard = e; beat2 = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) }; beat2.Tick += delegate { GuardTurn(DateTime.Now); }; beat2.Start();
    }
    public void GuardOff() { if (guard == null) return; Ear e = guard; guard = null; beat2.Stop(); e.Kill(); Radio.Rest = 1; if (Live) Loud.MicShut(); }
    void GuardTurn(DateTime now) {
      if (guard == null || turnAt == DateTime.MaxValue) return; double s = (now - turnAt).TotalSeconds;
      if (Radio.Rest > 0) { if (s > 3.8 && !guard.Dead) { Radio.Rest = 0; turnAt = now; guard.Mark(true); } }
      else if (s > 2.6 && (now - voiceAt).TotalSeconds > 2 && !(thinking && s < 9) || s > 12) { Radio.Rest = 1; turnAt = now; guard.Mark(false); }
    }
    void GuardSaid(char k, string x) {
      if (k == 'R') { turnAt = DateTime.Now; guardSay = Lang.T("說「停止」就會停", "Say \"stop\""); Face(); } else if (k == 'V') { voiceAt = DateTime.Now; if (Radio.Rest > 0 && turnAt != DateTime.MaxValue) { Radio.Rest = 0; turnAt = voiceAt; guard.Mark(true); } } else if (k == 'T') thinking = true; else if (k == 'K') thinking = false;
      else if (k == 'S') { StopRing(true); Tell(Lang.T("好，停了", "Stopped"), 5); }
      else if (k == 'Y') { Order o = Hear.Parse(x, DateTime.Now, Data.tracks, Data.lists); int m = (o.Do == "snooze" || o.Do == "set") && o.When > DateTime.Now ? (int)Math.Round((o.When - DateTime.Now).TotalMinutes) : 5; Snooze(Math.Max(1, Math.Min(60, m))); }
      else if (k == 'E') GuardOff();
    }
  }
}