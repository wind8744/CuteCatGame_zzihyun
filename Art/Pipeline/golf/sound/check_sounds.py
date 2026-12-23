"""거실의 소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py                      # 게임 폴더
  python3 check_sounds.py --repeat             # 다시 만들어 바이트가 같은지까지
  python3 check_sounds.py --sheet <폴더>        # 스펙트로그램 (Pillow 가 필요하다)
  python3 check_sounds.py --dir <폴더>          # make_sounds.py --out 으로 만든 다른 폴더

파일 (공통 checks.py)   꼭대기 −1 dBFS 아래, 치우침, 끝 처리, 고리의 이음매, 잘림, 작은 스피커, 묶음 안의 크기 차 3 dB 아래
사건                    헷갈리면 안 되는 짝은 음색이나 크기 모양이 다르다. 톡은 셀수록 크고 밝다. 방울은 빠를수록 촘촘하고 높이는 같다
높이                    보상 음은 사장조 5음 안에 있고, 파일에서 잰 높이가 악보와 같다
곡 (악보에서)            긴 가락 음이 그 자리 화음의 반음 위에 걸리지 않는다. 장조 밖의 음은 그 화음의 음일 때만 쓴다
곡 (파일에서)            두 층의 표본 수가 같고 더해도 −1 dBFS 아래, 마디 첫 저음이 화음의 뿌리, 박의 자리에 첫머리가 모인다, 마디마다의 크기, 지글거림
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
from checks import CLICK, HISS, check, db, likeness, overlap, roughness, sheet  # noqa: E402
from dsp import SR, highpass, loudness_integrated, lowpass, read_wav, secs, true_peak_fast  # noqa: E402
from kit import BELL  # noqa: E402
from make_sounds import AUDIO, BGM, HERE, TABLE  # noqa: E402
from rules import clashes, off_scale, reward_clash  # noqa: E402
from sfx import NOTES, SFX  # noqa: E402

PAIRS = (("Wall_Bounce_01", "Books_Bounce_01"), ("Belly_In_01", "Belly_Out_01"), ("Pounce_Hit_01", "Pounce_Catch_01"), ("Pounce_Hit_01", "Tap_Hard_01"),
         ("Cup_In_01", "Cup_Lip"), ("Cup_In_01", "Pounce_Dunk"), ("Roll_Wood", "Roll_Foil"), ("Pounce_Leap_01", "Shot_Rewind"), ("UI_Tap", "Aim_Tick_01"))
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
    share = reward_clash(music.living_form()[1], music.G_PENTATONIC, music.KEY)
    for name, notes in NOTES.items():
        wrong = off_scale(notes, music.G_PENTATONIC, music.KEY)
        first = notes[0]
        f = strongest(sounds[name][:secs(0.5)], ins.hz(first) * 0.97, ins.hz(first) * 1.03)
        ok = not wrong and abs(cents(f, first)) < 15
        fail += not ok
        print(f"  {name}: {' '.join(str(m) for m in notes)}  첫 음 {cents(f, first):+.0f} 센트 {'' if ok else '어긋남 ' + ' '.join(wrong)}")
    print("  곡 위에 얹힐 때 화음의 반음 위가 되는 시간의 몫: " + ", ".join(f"{k} {v:.0%}" for k, v in share.items()))
    return fail


def check_music(low, top):
    fail = 0
    melody, prog = music.living_form()
    print("\n거실의 곡")
    line, n = melody_report(melody, prog, "악보")
    print(line)
    fail += n
    both = low + top
    tp = [db(true_peak_fast(x)) for x in (both, low, top)]
    same = low.shape == top.shape and low.shape[-1] == music.BOSSA * 128
    print(f"  길이 {low.shape[-1]} 표본 {low.shape[-1] / SR:.2f} 초, {'같다' if same else '다르다'}. 꼭대기 합 {tp[0]:.2f}, 낮은 층 {tp[1]:.2f}, 위의 층 {tp[2]:.2f} dBFS")
    print(f"  크기 합 {loudness_integrated(both):.1f}, 낮은 층만 {loudness_integrated(low):.1f} LUFS")
    fail += (not same) + (max(tp) > -1.0) + (abs(loudness_integrated(both) - music.BGM_LUFS) > 0.5)
    # 이은 자리: 합에서도 딸깍이 없다
    step = np.abs(np.diff(both))
    seam = np.max(np.abs(both[:, 0] - both[:, -1])) / np.percentile(step, 99)
    print(f"  합의 이음매 걸음 {seam:.2f} (파일 안 상위 1 % 의 걸음이 1)")
    fail += seam > 1
    # 저음: 마디의 첫 1.3 박에서 가장 센 낮은 높이가 화음의 뿌리인가
    mono, wrong = low.mean(axis=0), []
    for b, l, pcs in prog:
        i = int(b * music.BOSSA)
        m = round(69 + 12 * np.log2(strongest(mono[i + 400:i + int(1.3 * music.BOSSA)], 70, 152) / 440))
        if m % 12 != pcs[0]:
            wrong.append((b, m % 12, pcs[0]))
    print(f"  저음이 화음의 뿌리: {len(prog) - len(wrong)}/{len(prog)} {wrong if wrong else ''}")
    fail += bool(wrong)
    lift, scale = grid_score(both.mean(axis=0), music.BOSSA)
    print(f"  박: 8분 자리의 첫머리가 그 사이의 {lift:.1f} 배, 가장 잘 맞는 박의 길이 {scale:.4f} 배")
    fail += lift < 1.5 or abs(scale - 1) > 0.002
    bars = [db(np.sqrt(np.mean(both[:, int(k * 4 * music.BOSSA):int((k + 1) * 4 * music.BOSSA)] ** 2))) for k in range(32)]
    lows = [db(np.sqrt(np.mean(low[:, int(k * 4 * music.BOSSA):int((k + 1) * 4 * music.BOSSA)] ** 2))) for k in range(32)]
    print("  구절마다의 RMS: " + ", ".join(f"{np.mean(bars[k:k + 8]):.1f}" for k in range(0, 32, 8)) + f" dB. 마디끼리의 폭 {max(bars) - min(bars):.1f} dB (낮은 층 {max(lows) - min(lows):.1f})")
    fail += max(bars) - min(bars) > 8
    hiss, click = roughness(both)
    bright = [float((lambda s, f: (s * f).sum() / s.sum())(np.abs(np.fft.rfft(x.mean(axis=0))) ** 2, np.fft.rfftfreq(x.shape[-1], 1 / SR))) for x in (both, low)]
    print(f"  8 kHz 위 {hiss:.4f} (≤ {HISS}), 2 ms 안의 거친 곳 {click:.2f} (≤ {CLICK}), 밝기 합 {bright[0]:.0f} Hz → 낮은 층 {bright[1]:.0f} Hz")
    fail += (hiss > HISS) + (click > CLICK)
    phone = loudness_integrated(np.stack([highpass(c, 350) for c in low])) - loudness_integrated(low)
    print(f"  낮은 층을 작은 스피커로 (350 Hz 아래를 자름): {phone:+.1f} dB")
    return fail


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
        r, x = check(f, (SFX[f.stem][1], SFX[f.stem][3]) if not is_music else ("BGM", True), is_music)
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
    fail += check_events(sounds)
    fail += check_music(sounds[BGM[0]], sounds[BGM[1]])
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
        both = sounds[BGM[0]] + sounds[BGM[1]]
        sheet([({"name": n, "sec": x.shape[-1] / SR}, x) for n, x in (("BGM_LivingRoom Low+Top", both), (BGM[0], sounds[BGM[0]]), (BGM[1], sounds[BGM[1]]))],
              out / "거실곡_스펙트로그램.png", cols=1, w=1500, h=260)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
