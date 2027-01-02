"""고양이 당구의 소리를 숫자로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py                  # 게임 폴더
  python3 check_sounds.py --repeat         # 다시 만들어 바이트가 같은지까지
  python3 check_sounds.py --sheet <폴더>    # 스펙트로그램 (Pillow 가 필요하다)
  python3 check_sounds.py --dir <폴더>      # make_sounds.py --out 으로 만든 다른 폴더

파일 (공통 checks.py)   꼭대기 −1 dBFS 아래, 치우침, 끝 처리, 고리의 이음매, 잘림, 작은 스피커
공                     세질수록 크고 밝고 짧게 부딪힌다. 벌마다 다르다. 6 kHz 위가 눕혀져 있다
셈                     한 음씩 오르고 종이 가장 높다. 밤의 곡의 음이다
짝                     헷갈리면 안 되는 둘은 음색이나 크기 모양이 다르다
곡                     이음매, 마디 첫 저음이 화음의 뿌리, 긴 가락 음이 화음의 반음 위에 걸리지 않는다, 작은 스피커에서 남는 크기, 지글거림
표                     sounds.json 이 파일과 맞는다
"""
import argparse
import hashlib
import json
import subprocess
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402
import numpy as np  # noqa: E402

import songs  # noqa: E402
from catalog import BGM_LUFS, CUES, LEVEL, cue_of  # noqa: E402
from checks import CLICK, HISS, check, db, likeness, overlap, roughness, sheet  # noqa: E402
from dsp import SR, highpass, loudness_integrated, read_wav, secs  # noqa: E402
from make_sounds import AUDIO, HERE, TABLE  # noqa: E402
from room_sounds import SFX  # noqa: E402
from rules import clashes  # noqa: E402
from score import parse  # noqa: E402

PAIRS = (("Ball_Mid_01", "Clock_Tick_01"), ("Ball_Mid_01", "UI_Tap"), ("Tap_01", "Cushion_01"), ("Tap_01", "Belly_01"), ("Rattle_01", "Tap_01"), ("Roll_Down_01", "Rattle_01"),
         ("Hop_Off_01", "Hop_On_01"), ("Brush_01", "Chalk_Rub_01"), ("UI_Tap", "UI_Back"), ("Catch", "Jingle_Solved"), ("Key", "Lamp_Cord"), ("Clock_Wind", "Rattle_01"), ("Aim_Tick_01", "Clock_Tick_01"),
         ("Count_One", "Count_Two"), ("Count_Two", "Count_Three"), ("Count_Three", "Bell"), ("Bell", "Catch"), ("Bell", "Jingle_Solved"), ("Paw_Drag_01", "Brush_01"), ("Paw_Drag_01", "Tap_01"), ("Tip_Centre", "Aim_Tick_01"), ("Tip_Centre", "UI_Tap"))


def centroid(x):
    s = np.abs(np.fft.rfft(x)) ** 2
    return float((s * np.fft.rfftfreq(len(x), 1 / SR)).sum() / s.sum())


def share_above(x, fc):
    s = np.abs(np.fft.rfft(x)) ** 2
    return float(s[np.fft.rfftfreq(len(x), 1 / SR) > fc].sum() / s.sum())


def strongest(x, lo, hi):
    size = 1 << 17
    s = np.abs(np.fft.rfft(x * np.hanning(len(x)), size))
    f = np.fft.rfftfreq(size, 1 / SR)
    m = (f >= lo) & (f <= hi)
    return float(f[m][np.argmax(s[m])])


def check_balls(sounds):
    fail, before = 0, None
    print("\n공 부딪는 소리: 크기, 밝기(Hz), 6 kHz 위의 몫, 20 dB 죽는 때(ms)")
    for layer in ("Soft", "Mid", "Hard"):
        xs = [sounds[f"SFX_Ball_{layer}_{i:02d}"] for i in range(1, 5)]
        bright = float(np.mean([centroid(x) for x in xs]))
        high = max(share_above(x, 6000) for x in xs)
        env = [np.sqrt(np.convolve(x ** 2, np.ones(66) / 66, "same")) for x in xs]
        gone = float(np.mean([np.flatnonzero(e > e.max() * 0.1)[-1] / SR * 1000 for e in env]))
        n = min(len(x) for x in xs)
        same = max(abs(float(np.corrcoef(a[:n], b[:n])[0, 1])) for i, a in enumerate(xs) for b in xs[:i])
        ok = (before is None or bright > before) and high < 0.2 and same < 0.985
        fail += not ok
        before = bright
        print(f"  {layer:5s} {LEVEL['Ball_' + layer]:.0f}  {bright:5.0f}  {high:.3f}  {gone:4.1f}  가장 닮은 두 벌 {same:.3f} {'' if ok else '어긋남'}")
    return fail


def check_counts(sounds):
    """쿠션을 세는 셋과 종의 높이: 레, 파, 라, 그리고 위의 레."""
    fail = 0
    print("\n쿠션을 세는 음과 종 (Hz, 어긋난 센트)")
    for name, m in (("Count_One", 74), ("Count_Two", 77), ("Count_Three", 81), ("Bell", 86)):
        want = 440.0 * 2 ** ((m - 69) / 12)
        cents = 1200 * np.log2(strongest(sounds["SFX_" + name], 400, 3000) / want)
        fail += abs(cents) > 10
        print(f"  {name:12s} {want:6.1f}  {cents:+.1f} {'' if abs(cents) <= 10 else '어긋남'}")
    return fail


def check_song(name, x):
    fail = 0
    _, prog, _ = songs.SONGS[name]
    beat = x.shape[-1] / (32 if name == "BGM_Night" else 24) / 4
    print(f"\n곡 {name}: {x.shape[-1] / SR:.2f} 초, {loudness_integrated(x):.1f} LUFS")
    step = np.abs(np.diff(x))
    seam = float(np.max(np.abs(x[:, 0] - x[:, -1])) / np.percentile(step, 99))
    k = secs(0.25)
    power = np.concatenate([x, x], axis=1).mean(axis=0) ** 2
    bar = int(4 * beat)
    lines = [db(np.sqrt(np.mean(power[at:at + k]) / np.mean(power[at - k:at]))) for at in range(bar, x.shape[1] + 1, bar)]
    print(f"  이음매 걸음 {seam:.2f} (파일 안 상위 1 % 의 걸음이 1), 마디를 넘을 때의 크기 변화: 이음매 {lines[-1]:+.1f} dB, 곡 안 {min(lines[:-1]):+.1f} – {max(lines[:-1]):+.1f}")
    fail += (seam > 1) + (not min(lines[:-1]) - 0.5 <= lines[-1] <= max(lines[:-1]) + 0.5)
    mono, wrong = x.mean(axis=0), []
    walks = songs.NIGHT_WALK if name == "BGM_Night" else songs.MORNING_WALK
    roots = [n for k_, w in enumerate(walks) for n in parse(w)]
    at = 0.0
    starts = {}
    for d in roots:
        starts[round(d[0] if len(d) == 3 else at, 3)] = d
        at += d[1] if len(d) == 3 else d[0]
    for b, _, pcs in prog:
        i = int(b * beat)
        cut = mono[i + 300:i + int(1.2 * beat)]
        if np.sqrt(np.mean(cut ** 2)) < 0.01:
            continue
        m = round(69 + 12 * np.log2(strongest(cut, 60, 240) / 440))
        if m % 12 not in pcs:
            wrong.append((b, m % 12, pcs))
    print(f"  마디 첫 저음이 화음의 음이 아닌 마디 {len(wrong)}/{len(prog)} {wrong}")
    fail += len(wrong) > 2
    tunes = [(songs.NIGHT_TUNE_B, 64), (songs.NIGHT_TUNE_A, 96)] if name == "BGM_Night" else [(t, 32 * i) for i, t in enumerate(songs.MORNING_TUNE)]
    notes = [(b + shift, d, m) for text, shift in tunes for b, d, m in parse(text) if m is not None]
    hit = clashes(notes, prog, 1.0)
    print(f"  가락 {len(notes)}음, 화음의 반음 위에 걸린 긴 음 {len(hit)} {hit}")
    fail += len(hit) > 0
    hiss, click = roughness(x)
    phone = loudness_integrated(np.stack([highpass(c, 350) for c in x])) - loudness_integrated(x)
    print(f"  8 kHz 위 {hiss:.4f} (≤ {HISS}), 2 ms 안의 거친 곳 {click:.2f} (≤ {CLICK}), 작은 스피커 (350 Hz 아래를 자름) {phone:+.1f} dB")
    fail += (hiss > HISS) + (click > CLICK) + (phone < -14)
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
    fail, items = 0, []
    expected = set(SFX) | set(songs.SONGS)
    if {f.stem for f in files} != expected or set(rows) != expected or {cue_of(n) for n in SFX} != set(CUES):
        print("파일과 목록이 다르다:", sorted({f.stem for f in files} ^ expected), sorted(set(rows) ^ expected))
        fail += 1
    print(f"{'이름':22s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'작은':>5s} {'첫머리ms':>6s} {'밝기Hz':>6s}")
    for f in files:
        if f.stem not in expected:
            continue
        is_song = f.stem in songs.SONGS
        r, x = check(f, ("BGM", True) if is_song else (SFX[f.stem][1], SFX[f.stem][3]), is_song)
        target = BGM_LUFS if is_song else SFX[f.stem][2]
        if rows[f.stem]["samples"] != x.shape[-1] or abs(rows[f.stem]["lufs"] - r["lufs"]) > 0.06:
            r["bad"].append("표와 다름")
        if abs(r["lufs"] - target) > 1:
            r["bad"].append(f"목표 {target}")
        items.append((r, x))
        print(f"{r['name']:22s} {r['sec']:6.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r.get('phone', 0):5.1f} {r['attack']:6.1f} {r['bright']:6.0f} "
              + (f"{r['seam']:.2f}/{r['edge']:+.1f}dB " if r["loop"] else f"끝 {r['cut']:.0f}dB ") + " ".join(r["bad"]))
        fail += bool(r["bad"])
    sounds = {r["name"]: x for r, x in items}
    fail += check_balls(sounds)
    fail += check_counts(sounds)
    print("\n헷갈리면 안 되는 짝 (음색의 겹침 / 크기 모양의 닮음)")
    for one, two in PAIRS:
        o, k = overlap(sounds["SFX_" + one], sounds["SFX_" + two]), likeness(sounds["SFX_" + one], sounds["SFX_" + two])
        ok = o < 0.55 or k < 0.5
        fail += not ok
        print(f"  {one:14s} {two:14s} {o:.2f} / {k:+.2f} {'' if ok else '닮음'}")
    for name in songs.SONGS:
        fail += check_song(name, sounds[name])
    print(f"\n{len(items)}개, {sum(r['sec'] for r, _ in items):.1f}초, WAV {sum(r['kb'] for r, _ in items) / 1024:.1f} MB")
    if a.repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_sounds.py"), "--out", t], check=True, capture_output=True)
            same = lambda one, two: hashlib.sha256(Path(one).read_bytes()).digest() == hashlib.sha256(Path(two).read_bytes()).digest()  # noqa: E731
            diff = [f.name for f in files if not same(f, Path(t) / f.parent.name / f.name)] + ([] if same(table_path, Path(t) / TABLE) else [TABLE])
        print("다시 만들기: " + (f"{len(files)}개와 표 모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if a.sheet:
        out = Path(a.sheet)
        out.mkdir(parents=True, exist_ok=True)
        sheet([i for i in items if i[0]["name"] not in songs.SONGS], out / "효과음_스펙트로그램.png", cols=8, w=230, px_per_sec=210)
        sheet([({"name": n, "sec": sounds[n].shape[-1] / SR}, sounds[n]) for n in songs.SONGS], out / "곡_스펙트로그램.png", cols=1, w=1400, h=260)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
