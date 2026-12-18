"""소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py                        # 게임 폴더
  python3 check_sounds.py --dir <폴더> --sheet <폴더>   # 다른 폴더, 스펙트로그램 그림까지 (그림만 Pillow 가 필요하다)
  python3 check_sounds.py --repeat               # 다시 합성해 바이트가 같은지까지

보는 것
  꼭대기      4 배로 촘촘히 본 참 꼭대기가 −1 dBFS 아래
  묶음        변형끼리 크기 차이 3 dB 아래 (귀 무게를 준 가장 큰 0.2 초, 그리고 같은 구간의 무게 없는 RMS)
  끝 처리     고리가 아닌 것은 첫 표본이 0, 처음 2 ms 와 마지막 5 ms 가 조용히 이어진다
  이음매      고리를 이어 붙였을 때 끝→처음 한 걸음이 파일 안의 걸음 크기 상위 1 % 를 넘지 않고,
             이음매에서 새로 생긴 딱 소리(8 kHz 위 1 ms 의 힘)가 파일 안의 가장 큰 것을 넘지 않는다
  잘림        고리가 아닌 것은 마지막 10 ms 가 가장 큰 10 ms 보다 24 dB 넘게 작다 (울림이 뚝 끊기지 않는다. 다음 소리로 넘겨주는 HANDOFF 는 뺀다)
  예고        예고와 작동은 귀로 갈린다: 1/3 옥타브 힘의 겹침이 55 % 아래거나, 크기가 오르내리는 모양의 닮음이 0.5 아래다
  막판 층      맵 음악과 표본 수가 같고 모노다 (겹쳐 틀어도 어긋나지 않는다)
  작은 스피커  350 Hz 아래를 잘라도 크기가 6 dB 넘게 빠지지 않는다 (휴대폰에서 사라지는 소리 찾기)
"""
import argparse
import hashlib
import subprocess
import sys
import tempfile
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True

import numpy as np  # noqa: E402

import cats  # noqa: F401,E402
from dsp import SR, highpass, k_power, loudness, loudness_integrated, read_wav, secs, true_peak  # noqa: E402
from make_sounds import AUDIO  # noqa: E402
from music import ALT, MUSIC  # noqa: E402
from sfx import SFX  # noqa: E402


# 끝에서 다음 소리로 넘겨주는 소리 (모으기의 끝은 저절로 나가는 돌진, 시동의 끝은 Vacuum_Loop). 끝까지 커야 이어진다
HANDOFF = ("SFX_Charge_Build", "SFX_Vacuum_Start")

# (예고, 작동). 장치의 예고를 듣고 몸을 빼려면 둘이 다른 소리여야 한다
PAIRS = (("Wind_Warn", "Wind_Blow"), ("Boot_Warn", "Boot_Step_01"), ("Boot_Warn", "Boot_Bump_01"), ("RobotVac_Warn", "Vacuum_Loop"), ("RobotVac_Warn", "Vacuum_Bump_01"),
         ("GiantYarn_Warn", "GiantYarn_Roll"), ("GiantYarn_Warn", "GiantYarn_Bump_01"), ("BoxPile_Tilt", "BoxPile_Collapse"), ("Charge_Build_01", "Charge_Ready"),
         ("Spring_Place", "Spring_Launch"), ("Cucumber_Place", "Cucumber_Scare"), ("Vacuum_Start", "Vacuum_Loop"))
WARNINGS = ("Wind_Warn", "Boot_Warn", "RobotVac_Warn", "GiantYarn_Warn")


def overlap(a, b):
    """1/3 옥타브마다의 힘이 겹치는 몫 (1 이면 같은 음색)."""
    out = []
    for x in (a, b):
        p = np.abs(np.fft.rfft(x)) ** 2
        f = np.fft.rfftfreq(len(x), 1 / SR)
        v = np.array([p[(f >= 100 * 2 ** (k / 3)) & (f < 100 * 2 ** ((k + 1) / 3))].sum() for k in range(21)])
        out.append(v / v.sum())
    return float(np.minimum(*out).sum())


def likeness(a, b):
    """처음 0.6 초 동안 크기가 오르내리는 모양의 닮음 (상관)."""
    out = []
    for x in (a, b):
        y = np.zeros(secs(0.6))
        y[:min(len(x), len(y))] = x[:len(y)]
        v = np.sqrt(np.add.reduceat(y ** 2, np.arange(0, len(y), secs(0.02))))
        out.append((v - v.mean()) / (v.std() + 1e-12))
    return float((out[0] * out[1]).mean())


def db(v):
    return 20 * np.log10(max(float(v), 1e-9))


def loudest_rms(x):
    """귀 무게 없는, 가장 큰 0.2 초의 RMS (파일이 더 짧으면 파일 전체)."""
    w = min(secs(0.2), len(x))
    c = np.concatenate([[0.0], np.cumsum(x ** 2)])
    return 10 * np.log10(np.max(c[w:] - c[:-w]) / secs(0.2) + 1e-12)


def check(path, info, music):
    x = read_wav(path)
    mono = x if x.ndim == 1 else x.mean(axis=0)
    loop = info[-1]
    r = {"name": path.stem, "sec": x.shape[-1] / SR, "kb": path.stat().st_size / 1024, "tp": db(true_peak(x)), "loop": loop}
    r["lufs"] = loudness_integrated(x) if music else loudness(x)
    r["rms"] = loudest_rms(mono)
    bad = []
    if r["tp"] > -1.0:
        bad.append("꼭대기")
    if abs(mono.mean()) > 0.003:
        bad.append("치우침")
    if loop:
        step = np.abs(np.diff(x))
        seam = np.max(np.abs(np.atleast_1d(x.T[0] - x.T[-1])))
        r["seam"] = seam / max(np.percentile(step, 99), 1e-9)
        hiss = np.convolve(highpass(np.concatenate([mono, mono]), 8000) ** 2, np.ones(44) / 44, "same")
        at = len(mono)
        r["edge"] = 10 * np.log10(hiss[at - 60:at + 10].max() / np.percentile(hiss[secs(0.1):at - 500], 99.9) + 1e-9)
        if r["seam"] > 1 or r["edge"] > 0:
            bad.append("이음매")
    else:
        tail = np.max(np.abs(x[..., -3:]))
        if np.max(np.abs(x[..., 0])) > 1e-4 or tail > 2e-3:
            bad.append("끝 처리")
        w = secs(0.01)
        power = np.convolve(mono ** 2, np.ones(w) / w, "valid")
        r["cut"] = 10 * np.log10(power[-1] / power.max() + 1e-12)
        if r["cut"] > -24 and not path.stem.startswith(HANDOFF):
            bad.append("잘림")
    if not music:
        r["phone"] = loudness(highpass(mono, 350)) - r["lufs"]
        if r["phone"] < -6:
            bad.append("작은 스피커")
    env = np.sqrt(np.convolve(mono ** 2, np.ones(64) / 64, "same"))
    r["attack"] = np.argmax(env > 0.5 * env.max()) / SR * 1000
    spec = np.abs(np.fft.rfft(mono)) ** 2
    f = np.fft.rfftfreq(len(mono), 1 / SR)
    r["bright"] = float((spec * f).sum() / spec.sum())
    r["bad"] = bad
    return r, x


def spectrogram(x, w, h, lo=80, hi=14000):
    mono = x if x.ndim == 1 else x.mean(axis=0)
    win = 1024
    starts = np.linspace(0, max(len(mono) - 1, 1), w).astype(int)
    pad = np.concatenate([np.zeros(win // 2), mono, np.zeros(win)])
    s = np.abs(np.fft.rfft(pad[starts[:, None] + np.arange(win)] * np.hanning(win), axis=1))
    f = np.geomspace(hi, lo, h) / SR * win
    i = np.clip(f.astype(int), 0, win // 2 - 1)
    v = s[:, i] * (1 - (f - i)) + s[:, i + 1] * (f - i)
    d = 20 * np.log10(v.T / (win / 4) + 1e-7)
    u = np.clip((d + 75) / 65, 0, 1)
    return (np.stack([np.clip(u * 2.2 - 0.6, 0, 1), np.clip(u * 1.8 - 0.75, 0, 1) ** 1.2, np.clip(0.12 + u * 1.3 - np.clip(u * 2 - 1, 0, 1) * 0.8, 0, 1)], -1) * 255).astype(np.uint8)


def sheet(items, path, cols=8, w=200, h=150, px_per_sec=None):
    """파형과 스펙트로그램을 한 장에. 세로는 80 Hz–14 kHz 로그."""
    from PIL import Image, ImageDraw
    rows = -(-len(items) // cols)
    im = Image.new("RGB", (cols * (w + 8), rows * (h + 60)), (18, 18, 24))
    d = ImageDraw.Draw(im)
    for k, (r, x) in enumerate(items):
        ox, oy = (k % cols) * (w + 8) + 4, (k // cols) * (h + 60) + 2
        d.text((ox, oy), f"{r['name'].replace('SFX_', '')} {r['sec']:.2f}s", fill=(255, 255, 255))
        ww = w if not px_per_sec else min(w, max(8, int(r["sec"] * px_per_sec)))
        im.paste(Image.fromarray(spectrogram(x, ww, h)), (ox, oy + 13))
        m = x if x.ndim == 1 else x.mean(axis=0)
        edges = np.linspace(0, len(m), ww + 1).astype(int)
        for c in range(ww):
            seg = m[edges[c]:max(edges[c + 1], edges[c] + 1)]
            d.line((ox + c, oy + h + 33 - seg.max() * 18, ox + c, oy + h + 33 - seg.min() * 18), fill=(130, 220, 170))
    im.save(path)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default=str(AUDIO))
    p.add_argument("--sheet", default="")
    p.add_argument("--repeat", action="store_true")
    a = p.parse_args()
    root = Path(a.dir)
    files = sorted(root.glob("*/*.wav"))
    known = {**{k: (v[1], v[3]) for k, v in SFX.items()}, **{k: ("BGM", v[1]) for k, v in {**MUSIC, **ALT}.items()}}
    items, groups, fail = [], defaultdict(list), 0
    print(f"{'이름':30s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'RMS':>6s} {'작은':>5s} {'첫머리ms':>6s} {'밝기Hz':>6s} 고리(이음매 걸음/딱)")
    for f in files:
        if f.stem not in known:
            print(f"{f.stem}: 목록에 없는 파일")
            fail += 1
            continue
        music = known[f.stem][0] == "BGM"
        r, x = check(f, known[f.stem], music)
        items.append((r, x))
        if not music:
            groups[known[f.stem][0]].append(r)
        print(f"{r['name']:30s} {r['sec']:6.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r['rms']:6.1f} {r.get('phone', 0):5.1f} {r['attack']:6.1f} {r['bright']:6.0f} "
              + (f"{r['seam']:.2f}/{r['edge']:+.1f}dB " if r["loop"] else f"끝 {r['cut']:.0f}dB ") + " ".join(r["bad"]))
        fail += bool(r["bad"])
    print("\n묶음 안의 크기 차이 (dB, 귀 무게 / 무게 없는 RMS)")
    for g, rs in groups.items():
        if len(rs) > 1:
            s = [max(q[k] for q in rs) - min(q[k] for q in rs) for k in ("lufs", "rms")]
            ok = s[0] < 3
            fail += not ok
            print(f"  {g:16s} {len(rs):2d}개  {s[0]:.1f} / {s[1]:.1f} {'' if ok else '넘음'}")
    sounds = {r["name"]: x for r, x in items}
    print("\n예고와 작동 (음색의 겹침 / 크기 모양의 닮음)")
    pairs = [p for p in PAIRS if all(f"SFX_{n}" in sounds for n in p)] + [(a, b) for i, a in enumerate(WARNINGS) for b in WARNINGS[i + 1:] if all(f"SFX_{n}" in sounds for n in (a, b))]
    for warn, act in pairs:
        o, k = overlap(sounds[f"SFX_{warn}"], sounds[f"SFX_{act}"]), likeness(sounds[f"SFX_{warn}"], sounds[f"SFX_{act}"])
        ok = o < 0.55 or k < 0.5
        fail += not ok
        print(f"  {warn:18s} {act:18s} {o:.2f} / {k:+.2f} {'' if ok else '닮음'}")
    for name, x in sounds.items():
        if name.startswith("BGM_Rush_"):
            main_ = sounds.get(name.replace("Rush", "Match"))
            if x.ndim != 1 or main_ is None or main_.shape[-1] != x.shape[-1]:
                print(f"{name}: 맵 음악과 길이가 다르거나 모노가 아니다")
                fail += 1
    missing = [k for k in list(SFX) + list(MUSIC) if k not in {f.stem for f in files}]
    if not (root / "BGM/ALT_Win.wav").exists() and missing:
        print("없는 파일:", missing)
        fail += 1
    sec = sum(r["sec"] for r, _ in items)
    print(f"\n{len(items)}개, {sec:.1f}초, WAV {sum(r['kb'] for r, _ in items) / 1024:.1f} MB")
    if a.repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(Path(__file__).with_name("make_sounds.py")), "--out", t], check=True)
            diff = [f.name for f in files if hashlib.sha256(f.read_bytes()).digest() != hashlib.sha256((Path(t) / f.parent.name / f.name).read_bytes()).digest()]
        print("다시 합성: " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if a.sheet:
        out = Path(a.sheet)
        out.mkdir(parents=True, exist_ok=True)
        hit = ("Hit", "Wall", "Shove", "Charge", "Clash", "Grit")
        pick = lambda fn: [i for i in items if fn(i[0]["name"])]  # noqa: E731
        is_cat = lambda n: n.split("_")[1] in cats.CATS  # noqa: E731
        sheet(pick(lambda n: n.startswith("SFX_") and n.split("_")[1] in hit), out / "sheet_hits.png", px_per_sec=200)
        sheet(pick(lambda n: n.startswith("SFX_") and n.split("_")[1] not in hit and not is_cat(n)), out / "sheet_rest.png", px_per_sec=160)
        sheet(pick(lambda n: n.startswith("SFX_") and is_cat(n)), out / "sheet_cats.png", cols=11, px_per_sec=170)
        sheet(pick(lambda n: not n.startswith("SFX_")), out / "sheet_music.png", cols=2, w=900, h=240)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
