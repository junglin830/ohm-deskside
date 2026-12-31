// OhmDeskside - 影片小螢幕：YouTube 用官方播放器，自己的 MV 檔直接播。用到才開，關掉就把記憶體還回去
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace OhmDeskside {
  // 外殼：沒有 WebView2 元件時，錯誤只會在這裡發生，主程式照常
  class TubeBox {
    readonly TubeWindow w; public Action<string> Trouble;
    public TubeBox(string id, Radio r) { w = new TubeWindow(id, r.Volume); w.Trouble = delegate(string s) { if (Trouble != null) Trouble(s); }; w.Ended = r.TubeEnded; w.Tick = delegate(double a, double b) { r.TubePos = a; r.TubeLen = b; }; w.State = delegate(bool on) { if (on) r.TubeOk(); if (r.Playing != on) { r.Playing = on; if (r.Changed != null) r.Changed(); } }; w.Resized = delegate { if (Resized != null) Resized(); }; w.Dragged = delegate { if (Dragged != null) Dragged(); }; w.Show(); }
    public Action Resized, Dragged;
    public void Load(string id) { w.Load(id); } public void Do(string k, double v) { w.Do(k, v); } public void Bye() { w.Bye(); }
    public void Place(int x, int y, int cx, int cy, System.Drawing.Rectangle full, bool show) { w.Put(x, y, cx, cy, full, show); }
  }
  class TubeWindow : Window {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    readonly WebView2 web = new WebView2(); bool ready; string want; double vol; public Action Ended; public Action<double, double> Tick; public Action<string> Trouble; public Action<bool> State; public IntPtr Handle; bool gone, loaded; public bool Big; public Action Resized, Dragged; public static bool Quiet;
    const string Html = @"<!doctype html><meta charset=utf-8><meta name=referrer content=strict-origin-when-cross-origin><style>html,body,#p{margin:0;width:100%;height:100%;background:#0b0e16;overflow:hidden}iframe{border:0}#t{position:fixed;left:50%;top:5vh;transform:translateX(-50%);padding:10px 22px;border-radius:99px;background:#10141fe6;color:#ffebd3;font:16px Noto Sans TC,Microsoft JhengHei UI,sans-serif;opacity:0;transition:opacity .3s;pointer-events:none;z-index:9}</style><div id=p></div><div id=t></div><script>
onmessage=function(e){if(e.source!==window&&e.origin=='https://www.youtube.com'&&e.data==='ohm-full')S('full');if(e.source!==window&&e.origin=='https://www.youtube.com'&&e.data==='ohm-drag')S('drag')};function tip(s){var t=document.getElementById('t');t.textContent=s;t.style.opacity=1;clearTimeout(tip.x);tip.x=setTimeout(function(){t.style.opacity=0},2200)}
var P,q={},S=function(m){chrome.webview.postMessage(m)};function onYouTubeIframeAPIReady(){S('api')}
function load(id,v){if(P){P.loadVideoById(id);return}P=new YT.Player('p',{width:'100%',height:'100%',videoId:id,playerVars:{autoplay:1,playsinline:1,rel:0,fs:0,origin:location.origin},events:{onReady:function(e){e.target.setVolume(v);e.target.playVideo();setInterval(function(){try{S('t|'+P.getCurrentTime()+'|'+P.getDuration())}catch(e){}},1000)},onStateChange:function(e){if(e.data==0)S('end');if(e.data==1)S('on');if(e.data==2)S('off')},onError:function(e){S('err|'+e.data)}}})}
</script><script src=https://www.youtube.com/iframe_api onerror=""S('err|net')""></script>";
    // 自己的影片檔：同一套訊息，操作和 YouTube 一樣
    const string Film = @"<!doctype html><meta charset=utf-8><style>html,body{margin:0;height:100%;background:#000;overflow:hidden}video{width:100%;height:100%;object-fit:contain;outline:0;display:block}#t{position:fixed;left:50%;top:5vh;transform:translateX(-50%);padding:10px 22px;border-radius:99px;background:#10141fe6;color:#ffebd3;font:16px Noto Sans TC,Microsoft JhengHei UI,sans-serif;opacity:0;transition:opacity .3s;pointer-events:none}</style><video id=v controls disablepictureinpicture controlslist='nofullscreen nodownload noremoteplayback noplaybackrate'></video><div id=t></div><script>
var V=document.getElementById('v'),S=function(m){chrome.webview.postMessage(m)};function tip(s){var t=document.getElementById('t');t.textContent=s;t.style.opacity=1;clearTimeout(tip.x);tip.x=setTimeout(function(){t.style.opacity=0},2200)}
var P={setVolume:function(v){V.volume=v/100},playVideo:function(){V.play()},pauseVideo:function(){V.pause()},seekTo:function(s){V.currentTime=s},getDuration:function(){return V.duration||0}};
function load(u,v){V.volume=v/100;V.src=u;V.play().catch(function(){})}
V.onplay=function(){S('on')};V.onpause=function(){if(!V.ended)S('off')};V.onended=function(){S('end')};V.onerror=function(){S('err|film')};setInterval(function(){S('t|'+V.currentTime+'|'+(V.duration||0))},1000);
var ox,oy,od=0,ok=0,lt=0,two=0;addEventListener('dragstart',function(e){e.preventDefault()},true);addEventListener('pointerdown',function(e){var n=e.timeStamp;two=e.button==0&&e.clientY<innerHeight-64&&n-lt<450&&Math.abs(e.clientX-ox)+Math.abs(e.clientY-oy)<12;lt=two?0:n;ok=e.button==0&&e.clientY<innerHeight-64&&!(e.target.closest&&e.target.closest('button,input,.ytp-chrome-bottom,.ytp-chrome-top'));ox=e.clientX;oy=e.clientY;od=0},true);addEventListener('pointermove',function(e){if(ok&&!od&&(e.buttons&1)&&Math.abs(e.clientX-ox)+Math.abs(e.clientY-oy)>6){od=1;ok=0;S('drag')}},true);['click','mouseup','pointerup'].forEach(function(n){addEventListener(n,function(e){if(od){e.preventDefault();e.stopImmediatePropagation();if(n=='click')od=0}},true)});addEventListener('pointerup',function(e){if(two&&!od){two=0;S('full')}},true);addEventListener('dblclick',function(e){e.preventDefault();e.stopImmediatePropagation()},true);addEventListener('contextmenu',function(e){e.preventDefault()});S('api')
</script>";
    static bool IsFile(string s) { return s.IndexOf('\\') >= 0; } string page; bool film;
    void Go(bool f) { film = f; ready = false; string p = Path.Combine(page, f ? "film.html" : "index.html"); web.CoreWebView2.Navigate(f ? new Uri(p).AbsoluteUri : "https://ohmdeskside.example/index.html"); }
    public TubeWindow(string id, double volume) {
      want = id; vol = volume; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -32000; Width = 440; Height = 248; Background = new SolidColorBrush(Color.FromRgb(11, 14, 22)); Title = "OhmDeskside YouTube"; web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(11, 14, 22); Content = web; Loaded += delegate { Begin(); };
    }
    protected override void OnSourceInitialized(EventArgs e) {
      base.OnSourceInitialized(e); Handle = new WindowInteropHelper(this).Handle; Native.SetLong(Handle, -20, new IntPtr(Native.GetLong(Handle, -20).ToInt64() | 0x80 | 0x08000000)); IntPtr s = Native.GetShellWindow(); if (s != IntPtr.Zero) Native.SetLong(Handle, -8, s);
      int r = 2; try { DwmSetWindowAttribute(Handle, 33, ref r, 4); } catch { } HwndSource.FromHwnd(Handle).AddHook(Hook);
    }
    IntPtr Hook(IntPtr h, int m, IntPtr w, IntPtr l, ref bool done) { if (m == 0x46 && !Big) { Native.WINDOWPOS p = (Native.WINDOWPOS)Marshal.PtrToStructure(l, typeof(Native.WINDOWPOS)); if ((p.flags & 4) == 0) { p.after = new IntPtr(1); Marshal.StructureToPtr(p, l, false); } } return IntPtr.Zero; }
    // 全螢幕：整個視窗放大蓋滿，按 Esc、連按兩下影片或再按一次全螢幕鍵就回來
    public void Full(bool on) {
      if (Big == on || gone) return; Big = on; long ex = Native.GetLong(Handle, -20).ToInt64(); Native.SetLong(Handle, -20, new IntPtr(on ? ex & ~0x08000000L : ex | 0x08000000L)); int r = on ? 1 : 2; try { DwmSetWindowAttribute(Handle, 33, ref r, 4); } catch { }
      if (Resized != null) Resized(); if (on && !Quiet) { Activate(); web.Focus(); }
    }
    public void Put(int x, int y, int cx, int cy, System.Drawing.Rectangle full, bool show) {
      if (!show) Big = false;
      if (Big) Native.SetWindowPos(Handle, new IntPtr(-1), full.X, full.Y, full.Width, full.Height, 0x10); else { Native.SetWindowPos(Handle, new IntPtr(1), show ? x : -32000, y, cx, cy, 0x10); }
    }
    // 自我檢查用：按住往旁邊拉
    public void Pull() { try { double x = web.ActualWidth / 2, y = web.ActualHeight / 2; string[] t = { "mousePressed", "mouseMoved", "mouseMoved", "mouseReleased" }; for (int i = 0; i < 4; i++) web.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"" + t[i] + "\",\"button\":\"left\",\"buttons\":" + (i == 3 ? 0 : 1) + ",\"clickCount\":1,\"x\":" + (int)(x + i * 9) + ",\"y\":" + (int)y + "}"); } catch { } }
    public void Press() { try { for (int i = 0; i < 4; i++) web.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"" + (i % 2 == 0 ? "mousePressed" : "mouseReleased") + "\",\"button\":\"left\",\"clickCount\":" + (i / 2 + 1) + ",\"x\":" + (int)(web.ActualWidth / 2) + ",\"y\":" + (int)(web.ActualHeight / 2) + "}"); } catch { } }   // 自我檢查用：在影片上連按兩下
    async public System.Threading.Tasks.Task Snap(string f) { using (FileStream s = File.Create(f)) await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s); }
    async void Begin() {
      try {
        page = Path.Combine(Path.GetFullPath(Store.Dir), "player"); Directory.CreateDirectory(page); File.WriteAllText(Path.Combine(page, "index.html"), Html, new UTF8Encoding(false)); File.WriteAllText(Path.Combine(page, "film.html"), Film, new UTF8Encoding(false));
        CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Store.Dir, "webview"), new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required" + (Quiet ? " --disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows" : ""))); if (gone) return;
        await web.EnsureCoreWebView2Async(env); if (gone) return; CoreWebView2 c = web.CoreWebView2; c.Settings.AreDevToolsEnabled = false; c.Settings.IsStatusBarEnabled = false; c.Settings.AreDefaultContextMenusEnabled = false;
        c.SetVirtualHostNameToFolderMapping("ohmdeskside.example", page, CoreWebView2HostResourceAccessKind.Deny); c.WebMessageReceived += Msg; web.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Escape && Big) { e.Handled = true; Do("full", -1); } }; c.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; if (!Quiet && e.Uri.StartsWith("https://")) System.Diagnostics.Process.Start(e.Uri); /* 自我檢查時絕對不開瀏覽器 */ };
        await c.AddScriptToExecuteOnDocumentCreatedAsync("if(window!==top&&location.hostname=='www.youtube.com'){var ox,oy,od=0,ok=0,lt=0,two=0;addEventListener('dragstart',function(e){e.preventDefault()},true);addEventListener('pointerdown',function(e){var n=e.timeStamp;two=e.button==0&&e.clientY<innerHeight-64&&n-lt<450&&Math.abs(e.clientX-ox)+Math.abs(e.clientY-oy)<12;lt=two?0:n;ok=e.button==0&&e.clientY<innerHeight-64&&!(e.target.closest&&e.target.closest('button,input,.ytp-chrome-bottom,.ytp-chrome-top'));ox=e.clientX;oy=e.clientY;od=0},true);addEventListener('pointermove',function(e){if(ok&&!od&&(e.buttons&1)&&Math.abs(e.clientX-ox)+Math.abs(e.clientY-oy)>6){od=1;ok=0;parent.postMessage('ohm-drag','https://ohmdeskside.example')}},true);['click','mouseup','pointerup'].forEach(function(n){addEventListener(n,function(e){if(od){e.preventDefault();e.stopImmediatePropagation();if(n=='click')od=0}},true)});addEventListener('pointerup',function(e){if(two&&!od){two=0;parent.postMessage('ohm-full','https://ohmdeskside.example')}},true);addEventListener('dblclick',function(e){e.preventDefault();e.stopImmediatePropagation()},true)}"); if (gone) return;   // 連按兩下影片：放大、還原
        loaded = true; Go(IsFile(want));
      } catch (Exception e) { if (Trouble != null) Trouble(e.Message); }
    }
    void Msg(object s, CoreWebView2WebMessageReceivedEventArgs e) {
      string[] a = e.TryGetWebMessageAsString().Split('|'); System.Globalization.CultureInfo i = System.Globalization.CultureInfo.InvariantCulture;
      if (a[0] == "full") Do("full", 0); else if (a[0] == "drag") { if (!Big && Dragged != null) Dragged(); } else if (a[0] == "api") { ready = true; Load(want); } else if (a[0] == "end" && Ended != null) Ended(); else if (a[0] == "t" && Tick != null) { double x, y; if (double.TryParse(a[1], System.Globalization.NumberStyles.Any, i, out x) && double.TryParse(a[2], System.Globalization.NumberStyles.Any, i, out y)) Tick(x, y); }
      else if ((a[0] == "on" || a[0] == "off") && State != null) State(a[0] == "on");
      else if (a[0] == "err" && Trouble != null) Trouble(a[1] == "101" || a[1] == "150" ? Lang.T("這支影片不開放在別的地方播放", "The owner does not allow embedding") : a[1] == "film" ? Lang.T("這個影片格式播不出來，請轉成 MP4（H.264）", "This video format is not supported, try MP4 (H.264)") : a[1] == "net" ? Lang.T("連不上 YouTube", "Cannot reach YouTube") : Lang.T("YouTube 播不出來（", "YouTube error (") + a[1] + ")");
    }
    void Js(string s) { if (ready && !gone) try { web.ExecuteScriptAsync(s); } catch { } }
    public void Load(string id) { want = id; if (!loaded) return; if (IsFile(id) != film) { Go(IsFile(id)); return; } Js("load('" + (film ? new Uri(id).AbsoluteUri.Replace("'", "%27") : id) + "'," + (int)(vol * 100) + ")"); }
    public void Do(string k, double v) {
      if (k == "full") { bool on = v == 0 ? !Big : v > 0; Full(on); if (on) Js("tip('" + Lang.T("按 Esc 或連按兩下離開", "Esc or double-click to leave") + "')"); return; }
      if (k == "volume") { vol = v; Js("P&&P.setVolume&&P.setVolume(" + (int)(v * 100) + ")"); } else if (k == "play") Js("P&&P.playVideo()"); else if (k == "pause") Js("P&&P.pauseVideo()"); else if (k == "restart") Js("P&&(P.seekTo(0),P.playVideo())"); else if (k == "seek") Js("P&&P.seekTo(P.getDuration()*" + v.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",true)");
    }
    public void Bye() { if (gone) return; gone = true; try { web.Dispose(); } catch { } try { Close(); } catch { } }
  }
}
