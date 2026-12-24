"""효과음의 벽돌. 소리 표(sound_table) 와 몇 겹으로 쌓아 쓰는 층들. 게임마다의 sfx.py 가 가져다 쓴다."""
import numpy as np

import instruments as ins
from dsp import (TAU, band, curve, decay, drive, harmonics, highpass, lowpass, modal, path, peak, phase,
                 rng_for, secs, shaped_noise, smooth_curve, times, unit)


def sound_table():
    """(표, 등록 장식자). 장식자 sound(이름, 묶음, 목표 크기, 변형 수, 고리) 가 표에 (함수, 묶음, 목표 크기, 고리인가) 를 넣는다.
    count 가 둘 이상이면 _01, _02 … 로 변형을 만든다. 함수는 (난수, 몇째) 를 받고, 난수의 씨앗은 파일 이름이다."""
    table = {}

    def sound(name, group, target, count=1, loop=False):
        def add(fn):
            for i in range(count):
                full = f"SFX_{name}_{i + 1:02d}" if count > 1 else f"SFX_{name}"
                table[full] = ((lambda fn=fn, i=i, full=full: fn(rng_for(full), i)), group, target, loop)
            return fn
        return add
    return table, sound


# ---------------------------------------------------------------- 층

def thump(dur, f0, f1, bend, tau, grit=2.5):
    """저음 몸통. 주파수가 f0 에서 f1 로 뚝 떨어진다. 찌그러뜨려 생긴 배음이 작은 스피커에서 몸통 노릇을 한다."""
    n = secs(dur)
    x = np.sin(phase(f1 + (f0 - f1) * np.exp(-times(n) / bend)))
    return drive(x, grit) * decay(n, tau, 0.0005)


def slap(rng, taps=2, gap=0.007, lo=900, hi=6000, tau=0.014):
    """찰싹. 아주 짧은 잡음이 몇 번 겹친다."""
    n = secs(gap * taps + tau * 8)
    out = np.zeros(n)
    for k in range(taps):
        i = secs(k * gap * rng.uniform(0.8, 1.2))
        last = k == taps - 1
        x = rng.standard_normal(n - i) * decay(n - i, tau if last else tau * 0.3, 0.0003)
        out[i:] += x * (1.0 if last else 0.7)
    return unit(lowpass(highpass(out, lo), hi))


def squeak(rng, f0, f1, dur, back=0.82):
    """고무 오리. 눌려 올라갔다가 바람이 빠지며 내려온다."""
    n = secs(dur)
    f = smooth_curve(n, (0, f0), (dur * 0.35, f1), (dur, f0 * back)) * (1 + 0.012 * np.sin(TAU * 38 * times(n)))
    e = smooth_curve(n, (0, 0), (0.008, 1), (dur * 0.6, 0.7), (dur, 0))

    def amps(k, fk):
        return k ** -0.9 * (1 if k % 2 else 0.55) * (0.5 + 1.6 * np.exp(-0.5 * (np.log2(fk / 2600) / 0.5) ** 2))
    return unit(harmonics(f, amps, 9500) * e + 0.05 * rng.standard_normal(n) * e)


def boing(rng, f, dur, depth=0.32, rate=15.0, drop=0.75):
    """용수철. 떨림이 빠르게 시작해 잦아들고 전체 높이는 내려간다."""
    n = secs(dur)
    t = times(n)
    wob = depth * np.exp(-t / (dur * 0.38)) * np.sin(TAU * rate * t * (1 + 0.5 * t / dur))
    fr = f * (1 + wob) * np.exp(np.log(drop) * t / dur)
    x = harmonics(fr, lambda k, fk: k ** -1.3 * (1 + 0.8 * np.exp(-0.5 * (np.log2(fk / 1500) / 0.6) ** 2)), 8000)
    return unit(x * np.exp(-t / (dur * 0.36)) * np.minimum(1, t / 0.004) * np.linspace(1, 0, n) ** 0.5)


def honk(rng, m, dur, bend=0.0):
    """장난감 나팔 한 마디. bend 는 끝에서 내려가는 반음 수."""
    x = ins.horn(m, dur, rng, 1.5)
    if bend:
        n = len(x)
        warp = np.cumsum(2 ** (np.linspace(0, bend, n) / 12))
        x = np.interp(warp - warp[0], np.arange(n), x, right=0.0)
        k = secs(0.01)
        x[-k:] *= np.linspace(1, 0, k)
    return unit(x)


def whoosh(rng, dur, centers, width=0.7, shape=2.0):
    """휙. centers 는 (초, Hz) 점들."""
    n = secs(dur)
    e = np.sin(np.pi * np.clip(times(n) / dur, 0, 1) ** 0.7) ** shape
    return unit(shaped_noise(n, rng, band(path(*centers), width)) * e)


def slide(rng, f0, f1, dur, wob=0.0, rate=9.0, air=0.06):
    """미끄럼 피리."""
    n = secs(dur)
    t = times(n)
    f = np.exp(np.interp(t, (0, dur), np.log((f0, f1)))) * (1 + wob * np.sin(TAU * rate * t))
    e = smooth_curve(n, (0, 0), (0.015, 1), (dur * 0.7, 0.8), (dur, 0))
    x = harmonics(f, lambda k, fk: {1: 1.0, 2: 0.25, 3: 0.14, 4: 0.05}.get(k, 0.0), 12000)
    return unit((x + air * 4 * shaped_noise(n, rng, band(lambda s: np.interp(s, t, f) * 2, 0.5)) * 0.3) * e)


def tin(rng, hits, dur, lo=1400, hi=7000, tau=0.03, gap=0.03):
    """깡통이 달그락거린다."""
    n = secs(dur)
    out = np.zeros(n)
    at = 0.0
    for k in range(hits):
        i = secs(at)
        if i >= n:
            break
        x = modal(n - i, [(f, tau * rng.uniform(0.5, 1.5), rng.uniform(0.4, 1)) for f in rng.uniform(lo, hi, 6)], rng)
        out[i:] += x * (0.82 ** k)
        at += gap * rng.uniform(0.6, 1.5) * (1 + 0.06 * k)
    return unit(out)


def wood(rng, f, dur=0.25, tau=0.05, hollow=1.0):
    n = secs(dur)
    return unit(modal(n, [(f, tau, 1), (f * 1.58, tau * 0.8, 0.7), (f * 2.63, tau * 0.5, 0.5 * hollow), (f * 4.1, tau * 0.25, 0.35)], rng))


def carton(rng, dur=0.2, f=240, tau=0.05):
    """골판지 상자. 속이 빈 퍽."""
    n = secs(dur)
    x = lowpass(rng.standard_normal(n), 1800) * decay(n, tau * 0.7)
    x = peak(peak(x, f, 4, 5), f * 2.3, 4, 3)
    return unit(unit(x) + 0.5 * modal(n, [(f, tau, 1), (f * 1.7, tau * 0.6, 0.5)]))


def flutter(rng, dur, rate0, rate1, lo=900, hi=5000):
    """천이나 털이 푸르르 떨린다."""
    n = secs(dur)
    f = curve(n, (0, rate0), (dur, rate1))
    am = (0.5 + 0.5 * np.sin(phase(f))) ** 3
    x = lowpass(highpass(rng.standard_normal(n), lo), hi)
    return unit(x * am * smooth_curve(n, (0, 0), (dur * 0.15, 1), (dur * 0.6, 0.8), (dur, 0)))


def bell(rng, f, tau=0.35, dur=None):
    n = secs(dur or tau * 2.6)
    return unit(modal(n, [(f, tau, 1), (f * 2.76, tau * 0.45, 0.5), (f * 5.4, tau * 0.16, 0.3)]) * np.linspace(1, 0, n) ** 0.5)


def pip(rng, f0, f1, dur, duty=0.25):
    """게임기의 짧은 삑. 높이가 f0 에서 f1 로 간다."""
    n = secs(dur)
    f = np.exp(np.interp(times(n), (0, dur), np.log((f0, f1))))
    e = curve(n, (0, 0), (0.002, 1), (dur * 0.7, 0.7), (dur, 0))
    return unit(harmonics(f, lambda k, fk: np.sin(np.pi * k * duty) / k * np.exp(-fk / 6500), 11000) * e)


# ---------------------------------------------------------------- 실물 소리 (흙, 물, 나무, 종이). 마을 M10e

def bubble(f0, dur, tau, rise=0.6):
    """물방울 하나 (민나르트 거품). 물 위로 올라오며 높이가 조금 오른다."""
    n = secs(dur)
    t = times(n)
    f = f0 * (1 + rise * t / dur)
    return np.sin(phase(f)) * np.exp(-t / tau) * np.minimum(1, t / 0.0006)


def bubbles(rng, dur, rate, lo, hi, tau=(0.008, 0.03), rise=0.6, shape=None):
    """거품 여럿. rate 는 초당 수, 높이는 lo–hi 의 로그 고르기. shape(t) 는 시간에 따른 밀도 (0–1)."""
    n = secs(dur)
    out = np.zeros(n)
    count = rng.poisson(rate * dur)
    starts = np.sort(rng.uniform(0, dur, count))
    for s in starts:
        if shape is not None and rng.uniform() > shape(s):
            continue
        f = float(np.exp(rng.uniform(np.log(lo), np.log(hi))))
        tt = rng.uniform(*tau)
        x = bubble(f, min(tt * 5, dur - s), tt, rise) * rng.uniform(0.3, 1.0) * (1200 / f) ** 0.3
        i = secs(s)
        out[i:i + len(x)] += x[:n - i]
    return out


def pour(rng, dur, center=1700, depth=0.35):
    """물뿌리개. 가는 물줄기의 쏴 소리가 천천히 출렁이고, 땅에 떨어진 물이 작은 거품을 낸다."""
    n = secs(dur)
    t = times(n)
    k = int(dur * 9) + 3
    wander = np.interp(t, np.linspace(0, dur, k), rng.uniform(-1, 1, k))
    stream = shaped_noise(n, rng, band(lambda s: center * 2 ** (depth * np.interp(s, t, wander)), 1.1))
    drops = bubbles(rng, dur, 70, 700, 2600, (0.006, 0.02))
    e = smooth_curve(n, (0, 0), (min(0.08, dur * 0.2), 1), (dur * 0.7, 0.85), (dur, 0))
    return unit(lowpass(0.6 * unit(stream) + 0.5 * unit(drops), 6000) * e)


def splash(rng, size=1.0, dur=0.9):
    """첨벙. 물을 치는 넓은 쏴 하나, 낮은 퐁, 그리고 떨어지는 물방울."""
    n = secs(dur)
    t = times(n)
    hit = lowpass(rng.standard_normal(n), 4500 / size ** 0.3) * np.exp(-t / (0.07 * size)) * np.minimum(1, t / 0.002)
    plunk = bubble(260 / size ** 0.5, min(dur, 0.25), 0.05 * size, 1.2)
    drops = bubbles(rng, dur, 45, 900, 3200, (0.006, 0.02), shape=lambda s: np.exp(-((s - 0.18 * size) / (0.2 * size)) ** 2))
    out = 0.8 * unit(hit) + 0.5 * mix_at(n, plunk, 0.0) + 0.45 * unit(drops)
    return unit(out * np.linspace(1, 0, n) ** 0.5)


def mix_at(n, x, at):
    out = np.zeros(n)
    i = secs(at)
    m = min(len(x), n - i)
    out[i:i + m] = x[:m]
    return out


def soil(rng, size=1.0, crumbs=4):
    """흙. 손이 흙을 파고드는 둔한 퍽과 부스러기 몇 알."""
    n = secs(0.32 * size)
    t = times(n)
    body = lowpass(rng.standard_normal(n), 900 / size ** 0.5) * np.exp(-t / (0.03 * size)) * np.minimum(1, t / 0.003)
    low = np.sin(phase(70 + 90 * np.exp(-t / 0.02))) * np.exp(-t / 0.035) * np.minimum(1, t / 0.003)
    out = unit(body) + 0.5 * low
    for _ in range(crumbs):
        i = secs(rng.uniform(0.02, 0.2 * size))
        k = secs(rng.uniform(0.004, 0.012))
        g = lowpass(highpass(rng.standard_normal(k), 350), 2200) * np.hanning(k)
        out[i:i + k] += rng.uniform(0.15, 0.4) * unit(g)
    return unit(out)


def rustle(rng, dur, rate=90, lo=1400, hi=5000):
    """잎과 풀이 사락거린다. 아주 짧은 잡음 알갱이를 흩뿌린다."""
    n = secs(dur)
    out = np.zeros(n)
    for _ in range(rng.poisson(rate * dur)):
        i = secs(rng.uniform(0, dur))
        k = min(secs(rng.uniform(0.003, 0.012)), n - i)
        if k < 8:
            continue
        out[i:i + k] += rng.uniform(0.2, 1.0) * rng.standard_normal(k) * np.hanning(k)
    e = smooth_curve(n, (0, 0), (dur * 0.2, 1), (dur * 0.6, 0.8), (dur, 0))
    return unit(lowpass(highpass(out, lo), hi) * e)


def pop(rng, f0, f1, dur=0.06, tau=0.018):
    """뽁. 흙에서 뿌리가 빠지거나 마개가 열리는 짧은 높이 미끄럼."""
    n = secs(dur)
    t = times(n)
    f = f1 + (f0 - f1) * np.exp(-t / (dur * 0.3))
    return unit(np.sin(phase(f)) * np.exp(-t / tau) * np.minimum(1, t / 0.0015))


def trim_tail(x, floor_db=-60.0, keep=0.03):
    """끝의 거의 조용한 꼬리를 자른다 (가장 큰 값보다 floor_db 아래로 내려간 뒤 keep 초만 남긴다). 울림을 다 그린 악기가 남긴 빈 표본을 메모리에 싣지 않는다."""
    env = np.max(np.abs(np.atleast_2d(x)), axis=0)
    loud = np.nonzero(env > env.max() * 10 ** (floor_db / 20))[0]
    end = min(env.size, (loud[-1] if loud.size else 0) + secs(keep))
    return x[..., :end]
