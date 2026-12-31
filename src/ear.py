# OhmDeskside - 聽話：按下桌邊的麥克風才啟動，聽完一句就結束並釋放記憶體。離線 Whisper（faster-whisper small，處理器跑，不佔顯卡），不存錄音
import sys, os, json, time, threading, re
import numpy as np
os.environ['HF_HUB_OFFLINE'] = '1'
try:                     # 只活幾秒，電腦忙的時候也要馬上回話
    import ctypes; k32 = ctypes.windll.kernel32; k32.GetCurrentProcess.restype = ctypes.c_void_p; k32.SetPriorityClass(ctypes.c_void_p(k32.GetCurrentProcess()), 0x80)
except Exception: pass
for x in ('torch', 'transformers', 'tensorflow'): sys.modules[x] = None   # 用不到，不擋掉光載入就要 11 秒
R = 16000
arg = dict(zip(sys.argv[1::2], sys.argv[2::2])); lock = threading.Lock()
def out(k, s=''):
    with lock: sys.stdout.buffer.write((k + ' ' + s + '\n').encode('utf-8')); sys.stdout.buffer.flush()
buf = []; marks = []; count = [0]; ended = threading.Event(); box = {}
def lines():             # 桌邊程式送來：A＋長度＋聲音、Z 講完了、Q 結束
    f = sys.stdin.buffer
    while True:
        k = f.read(1)
        if k == b'A': buf.append(np.frombuffer(f.read(int.from_bytes(f.read(4), 'little')), np.int16).astype(np.float32) / 32768); count[0] += len(buf[-1])
        elif k == b'G': marks.append((count[0], f.read(1) == b'1'))   # 鈴聲暫停／繼續
        elif k == b'Z': ended.set()
        else: os._exit(0)
def load():
    try:
        from faster_whisper import WhisperModel
        from faster_whisper.vad import get_speech_timestamps, VadOptions
        o = VadOptions(threshold=.45, min_speech_duration_ms=160, min_silence_duration_ms=300, speech_pad_ms=0)
        get_speech_timestamps(np.zeros(R, np.float32), o); box['vad'] = lambda a: get_speech_timestamps(a, o)
        box['m'] = WhisperModel('small', device='cpu', compute_type='int8', cpu_threads=6, local_files_only=True)
    except Exception as e: box['err'] = str(e)
def feed(a, *_):
    a = np.asarray(a, np.float32).reshape(-1).copy(); buf.append(a); r = float(np.sqrt((a * a).mean())); out('L', str(int(min(100, max(0, (20 * np.log10(r + 1e-9) + 60) * 2)))))
def wav(f):
    import wave
    a = np.frombuffer(wave.open(f).readframes(1 << 30), np.int16).astype(np.float32) / 32768 * float(arg.get('--gain', 1)); a = np.concatenate([np.zeros(R // 3, np.float32), a, np.zeros(R * 14, np.float32)]); a += np.random.default_rng(1).normal(0, float(arg.get('--noise', .001)), len(a)).astype(np.float32)
    for i in range(0, len(a), 1600): feed(a[i:i + 1600]); time.sleep(.1)
FIX = [('中五(?=十)', '中午'), ('[起其奇期騎]點', '七點'), ('[巴吧]點', '八點'), ('酒點', '九點'), ('[是事]點', '十點'), ('分[中終]', '分鐘'), ('鬧[中終]', '鬧鐘'), ('下[一立][手守首]', '下一首'), ('禮拜', '星期'), ('設[訂]', '設定')]
def tidy(s):
    try:
        import opencc; s = opencc.OpenCC('s2tw').convert(s)
    except Exception: pass
    for a, b in FIX: s = re.sub(a, b, s)
    return re.sub(r'(\d{1,2})\s*[.．]\s*(\d\d)', r'\1:\2', s).strip()
def song(s):             # 歌名同音不同字時，用拼音找最像的
    m = re.search('(?:播放|我要聽|想聽|放)(.+)', re.sub('[。，,.!！?？ ]', '', s))
    try: names = json.load(open(arg['--songs'], encoding='utf-8-sig'))
    except Exception: return s
    if not m or m.group(1) in ('歌', '音樂', '影片', 'MV') or '歌單' in s: return s
    try: from pypinyin import lazy_pinyin
    except Exception: lazy_pinyin = list
    from difflib import SequenceMatcher
    k = lambda x: ''.join(lazy_pinyin(re.sub(r'[\W_]', '', x))).lower(); w = k(m.group(1)); best = max(names, key=lambda n: SequenceMatcher(None, k(n), w).ratio(), default=None)
    return s if best is None or SequenceMatcher(None, k(best), w).ratio() < .62 else s[:s.find(m.group(1)[0], s.find('放') + 1)] + best
STOP = 'tingzhi|tingxia|tingdiao|tingle|guandiao|guanbi|guanle|anjing|bizui|biexiang|buyaoxiang|biechao|bu[yj]iaochao|buyaochao|chaosile|haole|gole|goule|zhidaole|qichuangle|qilaile|xinglai|xingle|^(qing)?(ting)+(a|la|ba|yixia)?$|^stop|^ok$|^okay$'
def intent(s):           # 只認很短的一句，免得旁邊的人聲、電視把鬧鐘關掉
    from pypinyin import lazy_pinyin
    t = re.sub(r'[\W_]', '', s)
    if not t or len(re.sub('[a-zA-Z]+', 'x', t)) > 10 or re.search('不要停|[別别]停|不[能准可]停|沒停', t): return ''
    p = ''.join(lazy_pinyin(t)).lower()
    if re.search('zaishui|zaideng|dengyi(xia|hui)|tanshui|fenzhong', p): return 'Y'
    return 'S' if re.search(STOP, p) else ''
def guard():             # 鬧鐘響的時候：鈴聲每隔幾秒停一下，那段安靜裡聽有沒有人喊停；鐘聲（沒有人聲）連響的時候也聽
    threading.Thread(target=lines, daemon=True).start(); load(); m = box.get('m')
    if m is None: out('E', box.get('err', '')); return
    bell = arg.get('--bell') == '1'; out('R'); base = 0; done = 0; told = False
    def text(a):
        z = np.zeros(R // 4, np.float32); a = np.concatenate([z, a / max(.002, float(np.abs(a).max())) * .8, z])
        seg = list(m.transcribe(a, language='zh', beam_size=2, temperature=0, initial_prompt='停止。關掉。好了。再睡五分鐘。吃飯了。天氣很好。你好。', condition_on_previous_text=False, without_timestamps=True, max_new_tokens=20)[0])
        return tidy(''.join(z.text for z in seg if z.no_speech_prob < .7 and z.avg_logprob > -1.3))
    while True:
        time.sleep(.1); n = count[0]
        while buf and len(buf) > 90: base += len(buf.pop(0))
        a = np.concatenate(buf[:]) if buf else np.zeros(0, np.float32); end = base + len(a)
        gap = marks[-1] if marks else (0, False); quiet = gap[1]
        lo = max(done, gap[0] + int(.25 * R), base) if quiet or bell else end
        if quiet is False and bell: lo = max(done, end - 3 * R, base)
        s = a[lo - base:]
        if len(s) < R * .3: continue
        pk = float(np.abs(s).max()); sp = box['vad'](s / max(.006 if quiet else .02, pk) * .7)
        if not sp: told = False; continue
        if not told: told = True; out('V')          # 有人在講，鈴聲先別響
        if len(s) - sp[-1]['end'] < R * .4 and len(s) - sp[0]['start'] < R * 3: continue
        out('T'); t = text(s[max(0, sp[0]['start'] - R * 2 // 5):sp[-1]['end'] + R // 5]); done = lo + sp[-1]['end']; told = False; k = intent(t); out(k or 'K', t)
        if k: return
def main():
    threading.Thread(target=lines, daemon=True).start(); st = None
    if '--pipe' in arg: pass
    elif '--wav' in arg: threading.Thread(target=wav, args=(arg['--wav'],), daemon=True).start()
    else:
        try:
            import sounddevice as sd; st = sd.InputStream(samplerate=R, channels=1, dtype='float32', blocksize=1600, callback=feed); st.start()
        except Exception as e: out('E', '麥克風打不開：' + str(e)); return
    out('R'); t0 = time.time(); ld = threading.Thread(target=load, daemon=True); ld.start(); a = None; sp = []
    while True:
        time.sleep(.15)
        if 'err' in box: out('E', box['err']); return
        if 'vad' in box and buf:
            a = np.concatenate(buf); n = a / max(.02, float(np.abs(a).max())) * .7; sp = box['vad'](n)
            if sp and len(a) - sp[-1]['end'] > R * 1.5: break       # 中間停一下還不算講完
            if not sp and time.time() - t0 > 14: break
        if ended.is_set() and 'vad' in box and buf: a = np.concatenate(buf); sp = box['vad'](a / max(.02, float(np.abs(a).max())) * .7); break
        if time.time() - t0 > 32: break
    if st: st.stop(); st.close()
    if not sp: out('N'); return
    out('T'); ld.join(); m = box.get('m')
    if m is None: out('E', box.get('err', '')); return
    a = a[max(0, sp[0]['start'] - R // 4):sp[-1]['end'] + R // 4]; a = a / max(.003, float(np.abs(a).max())) * .8
    seg, _ = m.transcribe(a, language='zh', beam_size=1, temperature=0, initial_prompt='設定鬧鐘：明天早上七點半叫我起床。十分鐘後提醒我。取消鬧鐘。播放下一首。', condition_on_previous_text=False, without_timestamps=True, max_new_tokens=80)
    s = song(tidy(''.join(z.text for z in seg))); out('F' if s else 'N', s)
(guard if '--stop' in arg else main)(); sys.stdout.flush(); os._exit(0)