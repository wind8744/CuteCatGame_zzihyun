"""냥막자 뒤에 더한 검사 넷 (CatVillage M10e §4.7). 게임마다의 check_sounds.py 가 부른다.

층 순서    파일에 구운 크기가 그 층의 목표에서 1 dB 안이고, 층의 가운데 값이 걸음 < UI < 작은 < 중간 < 큰 으로 오른다
부드러움   거절·놓침·걸음·UI 처럼 부드러워야 할 소리는 4 kHz 위 힘의 몫과 시작 기울기에 상한이 있다 (부저처럼 들리지 않게)
음계       악보로 만든 보상 음과 징글은 정한 음 (장조 5음) 안에 있고, 곡의 선율과 화음은 그 곡의 조 안에 있다
           곡은 더해서: 긴 선율 음이 화음 음의 반음 위에 걸리지 않는다 (clashes), 보상 음이 얹힐 때 반음 위가 되는 시간 (reward_clash)
라이선스   모든 파일이 목록의 한 줄에 걸리고, 그 줄은 우리 것이거나 CC0 이며, CC0 는 출처 URL·작가·받은 날이 있다
"""
import csv
import fnmatch
from pathlib import Path

import numpy as np

from dsp import SR, secs

# ---------------------------------------------------------------- 층 순서

TIER_TOLERANCE = 1.0  # dB


def tier_report(rows, targets, order):
    """rows: [(이름, 층, 잰 크기)]. targets: 층 → 목표 크기. order: 작은 것부터의 층 이름.
    돌려주는 것: (찍을 줄들, 어긋난 수)."""
    lines, fail = [], 0
    by = {}
    for name, tier, lufs in rows:
        by.setdefault(tier, []).append(lufs)
        if abs(lufs - targets[tier]) > TIER_TOLERANCE:
            lines.append(f"  {name}: {tier} 층 목표 {targets[tier]} 에서 {lufs - targets[tier]:+.1f} dB")
            fail += 1
    med = [(t, float(np.median(by[t]))) for t in order if t in by]
    for (a, va), (b, vb) in zip(med, med[1:]):
        if not va < vb:
            lines.append(f"  층 순서가 뒤집힘: {a} {va:.1f} ≥ {b} {vb:.1f}")
            fail += 1
    lines.insert(0, "  " + " < ".join(f"{t} {v:.1f}" for t, v in med))
    return lines, fail


# ---------------------------------------------------------------- 부드러움

SOFT_HF = 0.12     # 4 kHz 위 힘의 몫 상한
SOFT_SLOPE = 0.72  # 5 ms 사이에 오르는 크기 (가장 큰 크기에 대한 몫) 상한. 바로 터지면 0.9 쯤이고, 첫머리를 5 ms 넘게 눕혀야 이 아래다
SOFT_WINDOW = 0.005  # 낮은 목소리의 한 주기(3 ms) 보다 길어야 주기마다의 출렁임을 오름으로 잘못 세지 않는다


def softness(x):
    """(4 kHz 위 힘의 몫, 시작 기울기). 기울기는 5 ms RMS 를 0.5 ms 마다 재어 5 ms 사이에 가장 크게 오른 양을 가장 큰 값으로 나눈 것."""
    mono = x if x.ndim == 1 else x.mean(axis=0)
    spec = np.abs(np.fft.rfft(mono)) ** 2
    f = np.fft.rfftfreq(len(mono), 1 / SR)
    hf = float(spec[f >= 4000].sum() / (spec.sum() + 1e-12))
    w, hop = secs(SOFT_WINDOW), secs(0.0005)
    c = np.concatenate([np.zeros(w + 1), np.cumsum(mono ** 2)])
    env = np.sqrt(np.maximum(c[w::hop] - c[:-w:hop][:len(c[w::hop])], 0) / w)
    step = round(SOFT_WINDOW / 0.0005)
    slope = float(np.max(env[step:] - env[:-step]) / (env.max() + 1e-12)) if len(env) > step else 1.0
    return hf, slope


def soft_bad(hf, slope):
    out = []
    if hf > SOFT_HF:
        out.append(f"4kHz 위 {hf:.2f}>{SOFT_HF}")
    if slope > SOFT_SLOPE:
        out.append(f"기울기 {slope:.2f}>{SOFT_SLOPE}")
    return out


# ---------------------------------------------------------------- 음계

PC_NAMES = ("C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B")


def off_scale(notes, pcs, tonic=0):
    """정한 음 밖의 음 이름들 (없으면 빈 목록). pcs 는 tonic 에서 센 반음."""
    allowed = {(tonic + p) % 12 for p in pcs}
    return sorted({f"{PC_NAMES[m % 12]}{m // 12 - 1}" for m in notes if m % 12 not in allowed})


def clashes(melody, prog, min_beats=1.0):
    """선율 [(박, 길이, 음)] 가운데 min_beats 이상 머무는 음이 그 자리의 화음 음보다 반음 위인 곳 (단9도·4음 같은 피할 음).
    반음 아래 (장7도) 는 따뜻한 색이라 세지 않는다. 돌려주는 것: [(박, 음 이름, 화음 음 이름)]."""
    out = []
    for b, d, m in melody:
        if m is None or d < min_beats:
            continue
        pcs = next((p for s, l, p in prog if s <= b < s + l), None)
        if pcs is None:
            continue
        for pc in pcs:
            if (m - pc) % 12 == 1:
                out.append((b, f"{PC_NAMES[m % 12]}{m // 12 - 1}", PC_NAMES[pc]))
    return out


def reward_clash(prog, pcs, tonic=0):
    """보상 음 (tonic 에서 센 pcs) 마다, 그 음이 화음 음의 반음 위가 되는 시간의 몫. {음 이름: 몫}."""
    total = sum(l for _, l, _ in prog)
    out = {}
    for p in pcs:
        pc = (tonic + p) % 12
        out[PC_NAMES[pc]] = sum(l for _, l, ch in prog if (pc - 1) % 12 in ch) / total
    return out


# ---------------------------------------------------------------- 라이선스 목록

ALLOWED = ("ours", "CC0-1.0")
FIELDS = ("pattern", "license", "source", "author", "received", "changes")


def read_licenses(path):
    """탭으로 나눈 목록. # 로 시작하는 줄은 설명이다."""
    rows = []
    with open(path, encoding="utf-8") as fh:
        for line in csv.reader((ln for ln in fh if ln.strip() and not ln.startswith("#")), delimiter="\t"):
            rows.append(dict(zip(FIELDS, (c.strip() for c in line))))
    return rows


def license_report(files, rows):
    """files: 검사할 소리 파일 경로들. 돌려주는 것: (찍을 줄들, 어긋난 수)."""
    lines, fail = [], 0
    for r in rows:
        bad = []
        if r.get("license") not in ALLOWED:
            bad.append(f"허락하지 않은 라이선스 {r.get('license')!r}")
        if r.get("license") == "CC0-1.0":
            if not r.get("source", "").startswith("https://"):
                bad.append("출처 URL 없음")
            if not r.get("author"):
                bad.append("작가 없음")
            if len(r.get("received", "")) != 10:
                bad.append("받은 날(YYYY-MM-DD) 없음")
        if bad:
            lines.append(f"  {r.get('pattern')}: " + ", ".join(bad))
            fail += 1
    used = {r["pattern"]: 0 for r in rows}
    for f in files:
        name = Path(f).name
        hit = next((r for r in rows if fnmatch.fnmatchcase(name, r["pattern"])), None)
        if hit is None:
            lines.append(f"  {name}: 목록에 없음")
            fail += 1
        else:
            used[hit["pattern"]] += 1
    lines.insert(0, "  " + ", ".join(f"{p} {n}개" for p, n in used.items()))
    return lines, fail
