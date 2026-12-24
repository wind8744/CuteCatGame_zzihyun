"""고양이 골프의 소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py                      # 게임 폴더
  python3 check_sounds.py --repeat             # 다시 만들어 바이트가 같은지까지
  python3 check_sounds.py --sheet <폴더>        # 스펙트로그램 (Pillow 가 필요하다)
  python3 check_sounds.py --dir <폴더>          # make_sounds.py --out 으로 만든 다른 폴더

파일 (공통 checks.py)   꼭대기 −1 dBFS 아래, 치우침, 끝 처리, 고리의 이음매, 잘림, 작은 스피커, 묶음 안의 크기 차 3 dB 아래
한 번 나는 소리           앞뒤의 빈 시간, 길이, 튀는 곳. 발소리와 책장은 첫머리가 눕고 (rules.softness) 여러 벌이 서로 다르다
사건                    헷갈리면 안 되는 짝은 음색이나 크기 모양이 다르다. 톡은 셀수록 크고 밝다. 방울은 빠를수록 촘촘하고 높이는 같다
높이                    보상 음은 사장조 5음 안에 있고, 파일에서 잰 높이가 악보와 같다
곡 (악보에서)            긴 가락 음이 그 자리 화음의 반음 위에 걸리지 않는다. 장조 밖의 음은 그 화음의 음일 때만 쓴다
곡 (파일에서)            두 층의 표본 수가 같고 더해도 −1 dBFS 아래, 마디 첫 저음이 화음의 뿌리, 박의 자리에 첫머리가 모인다, 마디마다의 크기, 지글거림
이어받기                이야기 넷을 이으면 가락의 첫 여덟 마디다. 크레딧의 화음과 빠르기가 타이틀에 나는 거실의 곡과 같다
표                      sounds.json 이 파일과 맞는다
"""
import argparse
import hashlib
import json
import subprocess
import sys
import tempfile
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import numpy as np  # noqa: E402

import instruments as ins  # noqa: E402
import music  # noqa: E402
import songs  # noqa: E402
from checks import CLICK, HISS, check, db, likeness, overlap, roughness, sheet  # noqa: E402
from dsp import SR, highpass, loudness_integrated, lowpass, read_wav, secs, true_peak_fast  # noqa: E402
from kit import BELL  # noqa: E402
from make_sounds import AUDIO, BGM, HERE, TABLE, TRACKS  # noqa: E402
from rules import clashes, off_scale, reward_clash, soft_bad, softness  # noqa: E402
from sfx import NOTES, SFX  # noqa: E402

PAIRS = (("Wall_Bounce_01", "Books_Bounce_01"), ("Belly_In_01", "Belly_Out_01"), ("Pounce_Hit_01", "Pounce_Catch_01"), ("Pounce_Hit_01", "Tap_Hard_01"),
         ("Cup_In_01", "Cup_Lip"), ("Cup_In_01", "Pounce_Dunk"), ("Roll_Wood", "Roll_Foil"), ("Pounce_Leap_01", "Shot_Rewind"), ("UI_Tap", "Aim_Tick_01"),
         ("Fence_Bounce_01", "Wall_Bounce_01"), ("Stone_Bounce_01", "Hedge_Bounce_01"), ("Brick_Bounce_01", "Log_Bounce_01"), ("Box_In_01", "Box_Out_01"), ("Water_In_01", "Belly_In_01"),
         ("Nabi_Bat_01", "Pounce_Hit_01"), ("Kkami_Push_01", "Tap_Mid_01"), ("Daily_Paw_01", "Stamp_In"), ("News_Ball", "Stamp_Best"), ("News_Ball", "News_Rule"), ("News_Ball", "News_Daily"),
         ("Page_Turn_01", "UI_Tap"), ("Hand_Pick", "Cup_In_01"), ("Hand_Catch_01", "Pounce_Catch_01"), ("Roll_Grass", "Roll_Asphalt"), ("Roll_Sand", "Roll_Box"), ("Jingle_Course", "Jingle_Ace"))
MAJOR = {(music.KEY + p) % 12 for p in (0, 2, 4, 5, 7, 9, 11)}


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def strongest(x, lo, hi):
    """대역 안에서 가장 센 주파수."""
    size = 1 << 17
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x)), size))
    f = np.fft.rfftfreq(size, 1 / SR)
    m = (f >= lo) & (f <= hi)
    return float(f[m][np.argmax(spec[m])])


def cents(f, m):
    return 1200 * np.log2(f / ins.hz(m))


def flux(x, hop=256, win=1024):
    """첫머리의 세기: 주파수마다 늘어난 크기의 합."""
    frames = np.lib.stride_tricks.sliding_window_view(np.concatenate([np.zeros(win // 2), x, np.zeros(win)]), win)[::hop]
    s = np.log1p(200 * np.abs(np.fft.rfft(frames * np.hanning(win), axis=1)) / win)
    return np.concatenate([[0.0], np.maximum(np.diff(s, axis=0), 0).sum(axis=1)]), SR / hop


def grid_score(x, beat):
    """(엇박까지의 8분 자리에 모인 첫머리의 배수, 박의 길이를 97–103 % 로 바꿔 가며 가장 잘 맞는 배수)."""
    f, rate = flux(x)

    def at(scale, offset=0.0):
        step = beat / SR * rate / 2 * scale
        i = np.round((np.arange(int((len(f) - 2) / step)) + offset) * step).astype(int)
        return np.mean(np.maximum(np.maximum(f[np.maximum(i - 1, 0)], f[np.minimum(i, len(f) - 1)]), f[np.minimum(i + 1, len(f) - 1)]))
    scales = np.linspace(0.97, 1.03, 121)
    return at(1.0) / at(1.0, 0.5), float(scales[int(np.argmax([at(s) for s in scales]))])


def melody_report(notes, prog, label):
    """악보: (찍을 줄, 어긋난 수). 화음이 바뀌어도 이어지는 음은 화음마다 나눠 본다."""
    cut = [(max(b, s), min(b + d, s + l) - max(b, s), m) for b, d, m in notes if m is not None for s, l, _ in prog if min(b + d, s + l) - max(b, s) > 1e-6]
    hit = clashes(cut, prog, 1.0)
    out = [(b, m) for b, _, m in cut if m % 12 not in MAJOR and m % 12 not in next(p for s, l, p in prog if s <= b < s + l)]
    long_ = [(b, d, m) for b, d, m in cut if d >= 1]
    inside = sum(d for b, d, m in long_ if m % 12 in next(p for s, l, p in prog if s <= b < s + l)) / sum(d for _, d, _ in long_)
    return f"  {label}: 가락 {len(notes)}음, 반음 위에 걸린 긴 음 {len(hit)}, 까닭 없는 조 밖의 음 {len(out)}, 긴 음이 화음 음인 몫 {inside:.0%}", len(hit) + len(out)


# 이름의 앞머리 → (가장 긴 길이 초, 앞의 빈 시간 상한 ms). 거실의 소리는 다듬기 전에 굳혀 이 표에 없다
LENGTHS = {"Step_": (0.13, 8), "Page_Turn": (0.32, 20), "Hand_": (0.75, 30), "Story_": (3.0, 130), "News_": (1.4, 25), "Daily_Paw": (0.65, 8), "Jingle_Course": (2.8, 10),
           "Cup_Soft": (0.7, 8), "Cup_Hard": (0.7, 8), "Cup_Tin": (0.7, 8), "Water_": (0.8, 8), "Sand_": (0.8, 8), "Box_": (0.5, 20), "Catnip_": (0.5, 20), "Sun_": (0.7, 40),
           "Nabi_": (0.35, 8), "Kkami_": (0.45, 8), "Fence_": (0.4, 8), "Stone_": (0.4, 8), "Hedge_": (0.4, 8), "Brick_": (0.4, 8), "Log_": (0.4, 8)}
TAIL_MS = 60        # 뒤의 빈 시간 상한 (−55 dB 아래)
OFTEN = ("Step_", "Page_Turn")


def silence(x):
    """(가장 큰 곳의 −40 dB 에 처음 닿을 때까지, −55 dB 아래로 내려간 뒤 끝까지) ms."""
    env = np.sqrt(np.convolve(x ** 2, np.ones(44) / 44, "same"))
    on, last = np.flatnonzero(env > env.max() * 0.01)[0], np.flatnonzero(env > env.max() * 10 ** (-55 / 20))[-1]
    return on / SR * 1000, (len(x) - 1 - last) / SR * 1000


def check_once(sounds):
    """한 번 나는 소리의 앞뒤와 길이, 모든 효과음의 튀는 곳, 자주 나는 소리의 부드러움."""
    fail, count, worst, often = 0, 0, ("", 0.0), defaultdict(list)
    print("\n한 번 나는 소리: 앞뒤의 빈 시간, 길이, 튀는 곳, 부드러움")
    for name, (_, _, _, loop) in SFX.items():
        x, short = sounds[name], name.removeprefix("SFX_")
        bad, rough = [], roughness(x)[1]
        worst = max(worst, (name, rough), key=lambda w: w[1])
        if rough > CLICK:
            bad.append(f"튐 {rough:.2f}")
        limit = next((v for k, v in LENGTHS.items() if short.startswith(k)), None)
        if limit and not loop:
            count += 1
            head, tail = silence(x)
            for label, value, most in (("길이 초", len(x) / SR, limit[0]), ("앞 ms", head, limit[1]), ("뒤 ms", tail, TAIL_MS)):
                if value > most:
                    bad.append(f"{label} {value:.2f} > {most}")
        if short.startswith(OFTEN):
            bad += soft_bad(*softness(x))
            often[short[:-3]].append(x)
        fail += bool(bad)
        if bad:
            print(f"  {name}: " + ", ".join(bad))
    print(f"  {count}개의 앞뒤와 길이를 봤다. 2 ms 안의 가장 거친 곳은 {worst[0]} {worst[1]:.3f} (≤ {CLICK})")
    for group, xs in often.items():
        n = min(len(x) for x in xs)
        same = max(abs(float(np.dot(a[:n], b[:n]) / np.sqrt(np.dot(a[:n], a[:n]) * np.dot(b[:n], b[:n])))) for i, a in enumerate(xs) for b in xs[:i])
        fail += same > 0.98
        print(f"  {group}: {len(xs)}벌, 가장 닮은 두 벌의 상관 {same:.2f}{'' if same <= 0.98 else ' 같은 소리'}")
    return fail


def check_events(sounds):
    fail = 0
    print("\n헷갈리면 안 되는 짝 (음색의 겹침 / 크기 모양의 닮음)")
    for a, b in PAIRS:
        o, k = overlap(sounds["SFX_" + a], sounds["SFX_" + b]), likeness(sounds["SFX_" + a], sounds["SFX_" + b])
        ok = o < 0.55 or k < 0.5
        fail += not ok
        print(f"  {a:16s} {b:16s} {o:.2f} / {k:+.2f} {'' if ok else '닮음'}")
    print("\n방울 고리 (초당 짤랑, 가장 센 높이)")
    before = 0.0
    for name in ("Slow", "Mid", "Fast"):
        x = sounds[f"SFX_Bell_{name}"]
        env = np.sqrt(np.convolve(x ** 2, np.ones(secs(0.004)) / secs(0.004), "same"))[::44]
        rise = env[8:] / (np.maximum(env[:-8], env.max() * 0.02))
        hits, last = 0, -999
        for i in np.flatnonzero((rise > 1.6) & (env[8:] > env.max() * 0.12)):
            if i - last > 25:
                hits += 1
            last = i
        rate, f = hits / (len(x) / SR), strongest(x, 1500, 7000)
        ok = rate > before and min(abs(f / b[0] - 1) for b in BELL) < 0.01
        fail += not ok
        before = rate
        print(f"  {name:5s} {rate:4.1f}  {f:.0f} Hz {'' if ok else '어긋남'}")
    print("\n보상 음 (사장조 5음)")
    for name, notes in NOTES.items():
        wrong = off_scale(notes, music.G_PENTATONIC, music.KEY)
        first = notes[0]
        f = strongest(sounds[name][:secs(0.5)], ins.hz(first) * 0.97, ins.hz(first) * 1.03)
        ok = not wrong and abs(cents(f, first)) < 15
        fail += not ok
        print(f"  {name}: {' '.join(str(m) for m in notes)}  첫 음 {cents(f, first):+.0f} 센트 {'' if ok else '어긋남 ' + ' '.join(wrong)}")
    print("  곡 위에 얹힐 때 화음의 반음 위가 되는 시간의 몫")
    for track in TRACKS:
        share = reward_clash(track.form()[1], music.G_PENTATONIC, music.KEY)
        print(f"    {track.title}: " + ", ".join(f"{k} {v:.0%}" for k, v in share.items()))
    return fail


def check_music(track, stems):
    fail = 0
    melody, prog = track.form()
    print(f"\n곡: {track.title}")
    line, n = melody_report(melody, prog, "악보")
    print(line)
    fail += n
    both, low = sum(stems), stems[0]
    tp = [db(true_peak_fast(x)) for x in (both, *stems)]
    same = all(x.shape == low.shape for x in stems) and (low.shape[-1] == track.beat * track.beats if track.loop else low.shape[-1] > track.beat * track.beats)
    print(f"  길이 {low.shape[-1]} 표본 {low.shape[-1] / SR:.2f} 초, {'맞다' if same else '다르다'}. 꼭대기 합과 층 " + ", ".join(f"{v:.2f}" for v in tp) + " dBFS")
    print(f"  크기 합 {loudness_integrated(both):.1f}, 층마다 " + ", ".join(f"{loudness_integrated(x):.1f}" for x in stems) + " LUFS")
    fail += (not same) + (max(tp) > -1.0) + (abs(loudness_integrated(both) - music.BGM_LUFS) > 0.5)
    if track.loop:  # 이은 자리: 합에서도 딸깍이 없고, 앞뒤 0.25 초의 크기 변화가 곡 안의 다른 마디 줄보다 심하지 않다
        step = np.abs(np.diff(both))
        seam = np.max(np.abs(both[:, 0] - both[:, -1])) / np.percentile(step, 99)
        k, bar = secs(0.25), 4 * track.beat
        power = np.concatenate([both, both], axis=1).mean(axis=0) ** 2
        lines = [db(np.sqrt(np.mean(power[at:at + k]) / np.mean(power[at - k:at]))) for at in range(bar, both.shape[1] + 1, bar)]  # 마지막이 이음매
        print(f"  합의 이음매 걸음 {seam:.2f} (파일 안 상위 1 % 의 걸음이 1), 마디를 넘을 때의 크기 변화: 이음매 {lines[-1]:+.1f} dB, 곡 안 {min(lines[:-1]):+.1f} – {max(lines[:-1]):+.1f}")
        fail += (seam > 1) + (not min(lines[:-1]) - 0.5 <= lines[-1] <= max(lines[:-1]) + 0.5)
    # 저음: 마디의 첫 1.3 박에서 가장 센 낮은 높이가 화음의 뿌리인가
    mono, wrong = low.mean(axis=0), []
    for b, l, pcs in prog:
        i = int(b * track.beat)
        m = round(69 + 12 * np.log2(strongest(mono[i + 400:i + int(1.3 * track.beat)], 70, 152) / 440))
        if m % 12 != pcs[0]:
            wrong.append((b, m % 12, pcs[0]))
    print(f"  저음이 화음의 뿌리: {len(prog) - len(wrong)}/{len(prog)} {wrong if wrong else ''}")
    fail += bool(wrong)
    if track.loop:
        lift, scale = grid_score(both.mean(axis=0), track.beat)
        least = 1.5 if track.beat < 25000 else 1.15  # 느린 곡 (골목, 골프장, 엔딩) 은 북이 없거나 쓸기만 해서 첫머리가 눕는다. 박의 길이는 똑같이 본다
        print(f"  박: 8분 자리의 첫머리가 그 사이의 {lift:.1f} 배, 가장 잘 맞는 박의 길이 {scale:.4f} 배")
        fail += lift < least or abs(scale - 1) > 0.002
    count, bar = track.beats // 4, 4 * track.beat
    bars, lows = ([db(np.sqrt(np.mean(x[:, k * bar:(k + 1) * bar] ** 2))) for k in range(count)] for x in (both, low))
    print("  구절마다의 RMS: " + ", ".join(f"{np.mean(bars[k:k + 8]):.1f}" for k in range(0, count, 8)) + f" dB. 마디끼리의 폭 {max(bars) - min(bars):.1f} dB (첫 파일 {max(lows) - min(lows):.1f})")
    fail += max(bars) - min(bars) > 8
    hiss, click = roughness(both)
    bright = [float((lambda s, f: (s * f).sum() / s.sum())(np.abs(np.fft.rfft(x.mean(axis=0))) ** 2, np.fft.rfftfreq(x.shape[-1], 1 / SR))) for x in (both, low)]
    print(f"  8 kHz 위 {hiss:.4f} (≤ {HISS}), 2 ms 안의 거친 곳 {click:.2f} (≤ {CLICK}), 밝기 합 {bright[0]:.0f} Hz → 첫 파일 {bright[1]:.0f} Hz")
    fail += (hiss > HISS) + (click > CLICK)
    phone = loudness_integrated(np.stack([highpass(c, 350) for c in low])) - loudness_integrated(low)
    print(f"  첫 파일을 작은 스피커로 (350 Hz 아래를 자름): {phone:+.1f} dB")
    return fail


def check_family():
    """곡끼리의 이어받기 (악보에서)."""
    parts = [songs.story_form(page) for page in songs.STORY_PARTS]
    joined = [x for k, (melody, _) in enumerate(parts) for x in music.shifted(melody, 8 * k)]
    whole = joined == music.tune(music.A_OPEN)
    living, last = music.living_form()[1], songs.credits_form()[1]
    same = last == living[:len(last)] and all(t.beat == music.BOSSA for t in TRACKS if t.title in ("거실", "크레딧"))
    print(f"\n이어받기: 이야기 넷을 이으면 첫 여덟 마디{'다' if whole else '가 아니다'}. 크레딧의 화음과 빠르기가 거실의 곡과 {'같다' if same else '다르다'}")
    return (not whole) + (not same)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default="")
    p.add_argument("--sheet", default="")
    p.add_argument("--repeat", action="store_true")
    a = p.parse_args()
    root = Path(a.dir) if a.dir else AUDIO
    table_path = (root if a.dir else HERE) / TABLE
    rows = json.loads(table_path.read_text(encoding="utf-8"))["sounds"]
    files = sorted(root.glob("*/*.wav"))
    fail, items, groups = 0, [], defaultdict(list)
    expected = set(SFX) | set(BGM)
    if {f.stem for f in files} != expected or set(rows) != expected:
        print("파일과 목록이 다르다:", sorted({f.stem for f in files} ^ expected), sorted(set(rows) ^ expected))
        fail += 1
    print(f"{'이름':28s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'작은':>5s} {'첫머리ms':>6s} {'밝기Hz':>6s} 고리(이음매 걸음/딱)")
    for f in files:
        if f.stem not in expected:
            continue
        is_music = f.stem in BGM
        r, x = check(f, (SFX[f.stem][1], SFX[f.stem][3]) if not is_music else ("BGM", BGM[f.stem].loop), is_music)
        if rows[f.stem]["samples"] != x.shape[-1] or rows[f.stem]["loop"] != r["loop"] or abs(rows[f.stem]["lufs"] - r["lufs"]) > 0.06:
            r["bad"].append("표와 다름")
        items.append((r, x))
        if not is_music:
            groups[SFX[f.stem][1]].append(r)
            if abs(r["lufs"] - SFX[f.stem][2]) > 1:
                r["bad"].append(f"목표 {SFX[f.stem][2]}")
        print(f"{r['name']:28s} {r['sec']:6.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r.get('phone', 0):5.1f} {r['attack']:6.1f} {r['bright']:6.0f} "
              + (f"{r['seam']:.2f}/{r['edge']:+.1f}dB " if r["loop"] else f"끝 {r['cut']:.0f}dB ") + " ".join(r["bad"]))
        fail += bool(r["bad"])
    print("\n묶음 안의 크기 차이 (dB)")
    for g, rs in groups.items():
        if len(rs) > 1:
            d = max(q["lufs"] for q in rs) - min(q["lufs"] for q in rs)
            fail += d >= 3
            print(f"  {g:16s} {len(rs)}개  {d:.1f}{'' if d < 3 else ' 넘음'}")
    med = [[float(np.median([q[k] for q in groups[g]])) for g in ("Tap_Soft", "Tap_Mid", "Tap_Hard")] for k in ("lufs", "bright")]
    ok = all(m[0] < m[1] < m[2] for m in med)
    fail += not ok
    print(f"  톡의 세기: 크기 {med[0][0]:.1f} < {med[0][1]:.1f} < {med[0][2]:.1f}, 밝기 {med[1][0]:.0f} < {med[1][1]:.0f} < {med[1][2]:.0f} Hz {'' if ok else '순서가 어긋남'}")
    sounds = {r["name"]: x for r, x in items}
    fail += check_once(sounds)
    fail += check_events(sounds)
    for track in TRACKS:
        fail += check_music(track, [sounds[n] for n in track.files])
    fail += check_family()
    print(f"\n{len(items)}개, {sum(r['sec'] for r, _ in items):.1f}초, WAV {sum(r['kb'] for r, _ in items) / 1024:.1f} MB")
    if a.repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_sounds.py"), "--out", t], check=True, capture_output=True)
            diff = [f.name for f in files if digest(f) != digest(Path(t) / f.parent.name / f.name)]
            diff += [TABLE] if digest(table_path) != digest(Path(t) / TABLE) else []
        print("다시 만들기: " + (f"{len(files)}개와 표 모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if a.sheet:
        out = Path(a.sheet)
        out.mkdir(parents=True, exist_ok=True)
        sheet([i for i in items if i[0]["name"] not in BGM], out / "효과음_스펙트로그램.png", cols=8, w=230, px_per_sec=210)
        songs_ = []
        for track in TRACKS:
            stems = [sounds[n] for n in track.files]
            songs_ += [({"name": " + ".join(track.files), "sec": stems[0].shape[-1] / SR}, sum(stems))]
            songs_ += [({"name": track.files[0], "sec": stems[0].shape[-1] / SR}, stems[0])] if len(stems) > 1 else []
        sheet(songs_, out / "곡_스펙트로그램.png", cols=2, w=900, h=170)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
