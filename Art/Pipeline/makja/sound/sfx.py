"""효과음. 타격음은 세 층이다: 저음 몸통(thump) + 찰싹(slap) + 장난감 꼬리(squeak, boing, honk).

꼬리는 몸통보다 늦게 나온다. 게임이 맞는 순간 판을 멈추는 시간(히트스톱 0.05, 모아 치기 0.08–0.12 초, §7.3)만큼
비워 두어서 "뻑! … 뿌웅" 으로 들린다. 소리는 실시간으로 흐르므로 게임이 따로 맞출 것이 없다.
"""
import numpy as np

import instruments as ins
from dsp import (SR, TAU, band, curve, decay, drive, harmonics, highpass, lowpass, mix, modal, path, peak, phase,
                 rng_for, secs, shaped_noise, smooth_curve, times, unit)

SFX = {}  # 이름 → (함수, 묶음, 목표 크기, 고리인가)


def sound(name, group, target, count=1, loop=False):
    """count 가 둘 이상이면 _01, _02 … 로 변형을 만든다. 함수는 (난수, 몇째) 를 받는다."""
    def add(fn):
        for i in range(count):
            full = f"SFX_{name}_{i + 1:02d}" if count > 1 else f"SFX_{name}"
            SFX[full] = ((lambda fn=fn, i=i, full=full: fn(rng_for(full), i)), group, target, loop)
        return fn
    return add


PITCH = (1.0, 1.09, 0.92, 1.18)  # 변형마다의 높이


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


# ---------------------------------------------------------------- 밀치기와 맞음 (손맛의 중심)

@sound("Shove_Dash", "Shove_Dash", -19, 4)
def _(r, i):
    """누르자마자 나는 소리. 시동이 0.08 초뿐이라 첫머리부터 세고, 돌진(0.16 초)과 함께 끝난다."""
    p = PITCH[i]
    return mix(0.27, (0, 0.9, whoosh(r, 0.26, ((0, 500 * p), (0.1, 2600 * p), (0.26, 900 * p)), 0.6, 1.2)),
               (0, 0.42, pip(r, 260 * p, 620 * p, 0.09, 0.5)), (0, 0.5, thump(0.1, 300 * p, 140 * p, 0.02, 0.03)))


@sound("Shove_Whiff", "Shove_Whiff", -20, 4)
def _(r, i):
    """헛침. 큰 바람 소리 뒤에 미끄럼 피리가 김빠지게 내려오고 뽁."""
    p = (1.0, 1.12, 0.9, 1.04)[i]
    end = 0.2 + 0.26
    return mix(0.62, (0, 0.9, whoosh(r, 0.34, ((0, 700 * p), (0.13, 3400 * p), (0.34, 500 * p)), 0.65, 1.4)),
               (0.17, 0.5, slide(r, 1250 * p, 480 * p, 0.28, 0.05 if i % 2 else 0.02, 13)),
               (end, 0.55, pip(r, 330 * p, 520 * p, 0.05, 0.5)),
               *([(end + 0.07, 0.4, pip(r, 300 * p, 440 * p, 0.04, 0.5))] if i in (1, 3) else []))


@sound("Hit_Light", "Hit_Light", -15, 4)
def _(r, i):
    p = PITCH[i]
    return mix(0.34, (0, 1.0, thump(0.16, 430 * p, 120 * p, 0.016, 0.042)), (0, 0.85, slap(r, 2, 0.006, 1000, 6500, 0.012)),
               (0.055, 0.5, (squeak(r, 560, 1050, 0.16), squeak(r, 900, 1250, 0.11, 0.6), boing(r, 520, 0.26, 0.3, 19), honk(r, 72, 0.07, 4))[i]))


@sound("Hit_Heavy", "Hit_Heavy", -13.5, 4)
def _(r, i):
    p = (1.0, 1.08, 0.9, 1.15)[i]
    tail = ((0.06, 0.6, boing(r, 420 * p, 0.42)), (0.06, 0.6, squeak(r, 420 * p, 980 * p, 0.26, 0.6)),
            (0.06, 0.6, boing(r, 330 * p, 0.46, 0.4, 12)), (0.06, 0.55, honk(r, 65 + i, 0.2, -3)))[i]
    return mix(0.56, (0, 1.1, thump(0.24, 520 * p, 88 * p, 0.02, 0.062, 3.2)), (0, 0.95, slap(r, 3, 0.007, 800, 7000, 0.018)),
               (0.004, 0.35, carton(r, 0.16, 300 * p)), tail)


@sound("Hit_Charge", "Hit_Charge", -11.5, 3)
def _(r, i):
    """모아 치기 적중. 0.1 초의 멈춤 뒤에 나팔이 빠앙 하고 용수철이 멀어진다."""
    p = (1.0, 0.93, 1.07)[i]
    m = (58, 57, 60)[i]
    return mix(1.0, (0, 1.2, thump(0.34, 700 * p, 70 * p, 0.026, 0.085, 4.0)), (0, 1.0, slap(r, 4, 0.008, 700, 8000, 0.026)),
               (0, 0.4, wood(r, 190 * p, 0.3, 0.07)), (0.012, 0.3, tin(r, 6, 0.45, 1800, 8000, 0.05, 0.035)),
               (0.1, 0.42, honk(r, m, 0.24, -1.5)), (0.1, 0.36, honk(r, m + 4, 0.24, -1.5)), (0.1, 0.34, honk(r, m + 7, 0.24, -1.5)),
               (0.16, 0.5, boing(r, 560 * p, 0.8, 0.36, 13, 0.45)))


@sound("Wall_Slam", "Wall_Slam", -13.5, 4)
def _(r, i):
    """벽에 박힘. 널빤지 쾅, 깡통 달그락, 납작해지는 뿌."""
    p = PITCH[i]
    tail = (honk(r, 60, 0.14, -5), squeak(r, 700, 900, 0.2, 0.45), boing(r, 300, 0.4, 0.45, 11), honk(r, 63, 0.16, -7))[i]
    return mix(0.72, (0, 1.1, thump(0.26, 380 * p, 78 * p, 0.018, 0.07, 3.5)), (0, 0.75, wood(r, 235 * p, 0.35, 0.085)),
               (0, 0.7, slap(r, 2, 0.005, 1200, 7500, 0.016)), (0.07, 0.4, tin(r, 9, 0.55, 1300, 6500, 0.035, 0.042)), (0.1, 0.5, tail))


@sound("Wall_Bounce", "Wall_Bounce", -18, 3)
def _(r, i):
    """구르다 벽에 톡 튕김."""
    p = PITCH[i]
    return mix(0.26, (0, 0.9, thump(0.1, 340 * p, 150 * p, 0.012, 0.03)), (0, 0.5, wood(r, 330 * p, 0.12, 0.03)),
               (0.02, 0.45, boing(r, 480 * p, 0.22, 0.25, 18)))


@sound("Charge_Build", "Charge_Build", -20, 3)
def _(r, i):
    """모으기 0.9 초 (가장 오래 모을 때까지). 태엽이 점점 빨리 감기고 고무가 늘어나며 음이 오른다. 일찍 떼면 게임이 끊는다."""
    p = (1.0, 1.08, 0.93)[i]
    d = 0.9
    n = secs(d)
    t = times(n)
    rate = curve(n, (0, 12), (d, 38))
    ticks = np.flatnonzero(np.diff(np.floor(np.cumsum(rate) / SR)) > 0)
    ratchet = np.zeros(n)
    for c, k in enumerate(ticks):
        f = (1500 + 1500 * k / n) * p * (1.12 if c % 2 else 1.0)
        x = modal(min(secs(0.03), n - k), [(f, 0.006, 1), (f * 1.7, 0.004, 0.6)])
        ratchet[k:k + len(x)] += x
    f = np.exp(np.interp(t, (0, d), np.log((170 * p, 640 * p))))
    f = f * (1 + (0.01 + 0.035 * t / d) * np.sin(phase(curve(n, (0, 9), (d, 24)))))
    rubber = harmonics(f, lambda k, fk: np.sin(np.pi * k * 0.3) / k * (0.4 + np.exp(-0.5 * (np.log2(fk / 1300) / 0.6) ** 2) * 1.5), 8000)
    e = np.interp(t, (0, 0.03, d - 0.02, d), (0, 0.45, 1, 0.85))
    return (0.55 * unit(rubber) + 0.5 * unit(ratchet)) * e


@sound("Charge_Ready", "Charge_Ready", -20)
def _(r, i):
    """모아 치기가 되는 순간(0.4 초)의 팅."""
    return mix(0.4, (0, 0.8, bell(r, 1568, 0.14)), (0.045, 0.7, bell(r, 2093, 0.16)))


@sound("Clash", "Clash", -15, 3)
def _(r, i):
    """맞부딪침. 박치기: 코코넛 두 개와 엇나간 두 나팔."""
    p = (1.0, 1.1, 0.92)[i]
    return mix(0.55, (0, 1.0, thump(0.14, 500 * p, 170 * p, 0.012, 0.035)), (0, 0.9, wood(r, 620 * p, 0.2, 0.035)), (0.022, 0.8, wood(r, 760 * p, 0.2, 0.035)),
               (0, 0.5, slap(r, 2, 0.02, 1500, 7000, 0.01)), (0.05, 0.4, bell(r, 2350 * p, 0.12)),
               (0.07, 0.38, honk(r, 67, 0.11, 2)), (0.07, 0.38, honk(r, 68, 0.11, -3)))


# ---------------------------------------------------------------- 구르기, 일어남, 낙하

@sound("Cat_Roll", "Cat_Roll", -23, loop=True)
def _(r, i):
    """구르는 동안의 고리 0.75 초. 털뭉치가 데구루루. 게임이 속도로 음량과 높이를 준다."""
    n = 128 * 258
    out = np.zeros(n)
    for k in range(6):
        x = mix(0.16, (0, 1, thump(0.12, 300 + 40 * (k % 3), 130, 0.015, 0.03, 1.8)), (0, 0.3, carton(r, 0.1, 420)))
        np.add.at(out, (int(k * n / 6 + r.uniform(-250, 250)) + np.arange(len(x))) % n, x * (1.0 if k % 3 == 0 else 0.65))
    t = np.arange(n) / n
    rub = shaped_noise(n, r, band(900, 0.7), loop=True) * (0.6 + 0.4 * np.sin(TAU * 6 * t))
    return unit(out) + 0.25 * unit(rub)


@sound("Cat_GetUp", "Cat_GetUp", -21, 2)
def _(r, i):
    """푸르르 털고 뿅."""
    p = (1.0, 1.12)[i]
    return mix(0.42, (0, 0.8, flutter(r, 0.27, 24 * p, 17 * p)), (0.25, 0.6, pip(r, 420 * p, 880 * p, 0.09, 0.5)))


@sound("Cat_Fall", "Cat_Fall", -18)
def _(r, i):
    """옥상에서 떨어짐. 미끄럼 피리가 길게 내려가고 저 아래서 풀썩."""
    return mix(1.25, (0, 0.8, slide(r, 1500, 330, 0.8, 0.03, 8)), (0.86, 0.7, carton(r, 0.25, 190, 0.07)), (0.95, 0.25, tin(r, 4, 0.28)))


@sound("Cat_Return", "Cat_Return", -20)
def _(r, i):
    """안전한 자리에 다시 선다."""
    return mix(0.45, (0, 0.6, slide(r, 420, 1150, 0.18)), (0.18, 0.8, pip(r, 880, 1320, 0.07, 0.25)), (0.2, 0.4, bell(r, 2640, 0.08)))


# ---------------------------------------------------------------- 근성

def _grit(step):
    def make(r, i):
        root = (62, 66, 69)[step]
        return mix(0.5, (0, 0.8, ins.timpani(root - 12, r)), (0, 0.6, honk(r, root, 0.12)), (0.03, 0.5, bell(r, ins.hz(root + 24), 0.14)),
                   *[(0.05 + 0.045 * k, 0.35, pip(r, ins.hz(root + 12), ins.hz(root + 12) * 1.06, 0.035)) for k in range(step + 1)])
    return make


for _s in range(3):
    sound(f"Grit_Step{_s + 1}", "Grit_Step", -18)(_grit(_s))


@sound("Grit_Burst", "Grit_Burst", -14)
def _(r, i):
    """세 칸이 차서 털이 선다. 주전자 김이 오르고 나팔이 선언한다."""
    return mix(1.1, (0, 0.5, whoosh(r, 0.3, ((0, 900), (0.3, 6000)), 0.6, 1.0)), (0, 0.4, slide(r, 500, 1900, 0.26, 0.03, 22)),
               (0.26, 1.0, thump(0.3, 420, 85, 0.02, 0.08, 3)), (0.26, 0.5, slap(r, 3, 0.008, 1500, 8000, 0.03)),
               *[(0.27, 0.42, honk(r, m, 0.42)) for m in (62, 66, 69, 74)], (0.28, 0.4, ins.cymbal(r, 0.3)),
               (0.3, 0.3, flutter(r, 0.6, 30, 22, 2500, 9000)))


@sound("Grit_Deflect", "Grit_Deflect", -15, 2)
def _(r, i):
    """근성 고양이를 밀다 튕겨 나감. 팅!"""
    p = (1.0, 1.1)[i]
    return mix(0.6, (0, 0.7, thump(0.1, 600 * p, 220 * p, 0.01, 0.03)), (0, 0.9, bell(r, 1180 * p, 0.2)), (0, 0.5, bell(r, 1270 * p, 0.16)),
               (0.03, 0.7, boing(r, 620 * p, 0.45, 0.4, 17, 1.5)))


# ---------------------------------------------------------------- 소품 다섯

@sound("Yarn_Throw", "Prop_Use", -19)
def _(r, i):
    return mix(0.4, (0, 0.8, whoosh(r, 0.36, ((0, 400), (0.18, 1500), (0.36, 700)), 0.6)), (0.02, 0.5, slide(r, 420, 900, 0.16)), (0.2, 0.35, flutter(r, 0.18, 30, 30, 500, 2500)))


@sound("Yarn_Bounce", "Prop_Bounce", -20, 3)
def _(r, i):
    p = PITCH[i]
    return mix(0.24, (0, 0.9, thump(0.12, 290 * p, 150 * p, 0.02, 0.04, 1.6)), (0.0, 0.7, boing(r, 430 * p, 0.2, 0.2, 14)), (0, 0.35, slap(r, 1, 0.005, 600, 2500, 0.012)))


@sound("Yarn_Hit", "Prop_Hit", -15, 2)
def _(r, i):
    """털실에 맞음. 폭신하게 뻑, 실이 감기는 소리."""
    p = (1.0, 1.1)[i]
    return mix(0.55, (0, 1.1, thump(0.2, 380 * p, 105 * p, 0.02, 0.06, 2.2)), (0, 0.4, slap(r, 2, 0.008, 500, 3000, 0.02)),
               (0.06, 0.5, squeak(r, 500 * p, 820 * p, 0.2)), (0.14, 0.35, flutter(r, 0.36, 34, 14, 700, 3500)))


@sound("Box_PutOn", "Prop_Use", -19)
def _(r, i):
    return mix(0.42, (0, 0.5, whoosh(r, 0.14, ((0, 600), (0.14, 1600)))), (0.12, 1.0, carton(r, 0.22, 210, 0.06)), (0.22, 0.5, carton(r, 0.14, 330)), (0.27, 0.35, pip(r, 300, 360, 0.06, 0.5)))


@sound("Box_Block", "Prop_Hit", -15, 2)
def _(r, i):
    """상자가 정면을 튕겨 냄."""
    p = (1.0, 1.12)[i]
    return mix(0.5, (0, 1.0, carton(r, 0.26, 180 * p, 0.07)), (0, 0.6, thump(0.16, 330 * p, 110 * p, 0.014, 0.05)), (0.03, 0.6, boing(r, 380 * p, 0.4, 0.4, 16)))


@sound("Box_Burst", "Prop_Hit", -15)
def _(r, i):
    """상자에서 튀어나옴, 또는 벗겨짐."""
    return mix(0.62, (0, 1.0, carton(r, 0.3, 260, 0.08)), (0.0, 0.55, flutter(r, 0.3, 46, 20, 700, 4500)), (0.05, 0.5, carton(r, 0.2, 390)),
               (0.06, 0.6, slide(r, 480, 1400, 0.16)), (0.3, 0.4, carton(r, 0.2, 300)), (0.21, 0.4, pip(r, 1200, 1600, 0.06)))


@sound("Spring_Place", "Prop_Use", -19)
def _(r, i):
    """발판을 놓고 용수철을 꾹 눌러 건다. 올라가는 발사(Spring_Launch)와 헷갈리지 않게 짧고 높은 딸깍 둘에 내려앉는 끼익."""
    return mix(0.4, (0, 0.7, wood(r, 1500, 0.06, 0.012)), (0.03, 0.5, squeak(r, 1650, 1150, 0.16, 0.55)), (0.22, 0.9, wood(r, 2100, 0.06, 0.012)), (0.22, 0.4, tin(r, 1900, 0.1)))


@sound("Spring_Launch", "Prop_Hit", -15)
def _(r, i):
    """0.6 초 동안 난다. 뿌용 하고 올라가는 피리."""
    return mix(0.78, (0, 0.9, boing(r, 260, 0.6, 0.55, 12, 1.9)), (0, 0.7, thump(0.14, 420, 130, 0.015, 0.045)), (0.05, 0.45, slide(r, 380, 1700, 0.5, 0.02, 10)), (0.05, 0.35, whoosh(r, 0.55, ((0, 500), (0.3, 2600), (0.55, 1500)))))


@sound("Spring_Land", "Prop_Hit", -15)
def _(r, i):
    return mix(0.5, (0, 1.1, thump(0.26, 360, 80, 0.02, 0.075, 3)), (0, 0.6, slap(r, 3, 0.008, 600, 4500, 0.022)), (0.02, 0.4, whoosh(r, 0.3, ((0, 2200), (0.3, 500)))), (0.06, 0.4, boing(r, 230, 0.4, 0.4, 10)))


@sound("Cucumber_Place", "Prop_Use", -19)
def _(r, i):
    """아무렇지 않게 톡. 그리고 수상한 두 음."""
    return mix(0.55, (0, 0.8, thump(0.09, 420, 220, 0.012, 0.03, 1.5)), (0, 0.5, slap(r, 1, 0.005, 500, 2600, 0.012)), (0.14, 0.7, honk(r, 58, 0.09)), (0.29, 0.7, honk(r, 57, 0.18)))


@sound("Cucumber_Scare", "Prop_Hit", -15)
def _(r, i):
    """화들짝. 짧고 높은 나팔 불협화음과 뛰는 용수철."""
    return mix(0.7, *[(0, 0.5, honk(r, m, 0.12)) for m in (70, 71, 76, 77)], (0, 0.4, ins.cymbal(r, 0.12)), (0, 0.6, slap(r, 1, 0.005, 1500, 8000, 0.012)),
               (0.1, 0.7, boing(r, 520, 0.5, 0.45, 14, 1.4)), (0.1, 0.3, whoosh(r, 0.35, ((0, 800), (0.2, 2800), (0.35, 1200)))))


def _motor(n, r, f, wob, loop=False):
    """장난감 청소기 모터. 빨아들이는 바람과 낑낑대는 모터 음."""
    hum = harmonics(f, lambda k, fk: k ** -0.7 * (1.4 if k in (3, 5) else 0.8) * np.exp(-fk / 2600), 7000)
    air = shaped_noise(n, r, band(1900, 0.75), loop=loop)
    return 0.6 * unit(hum) * (0.85 + 0.15 * wob) + 0.35 * unit(air)


@sound("Vacuum_Start", "Prop_Use", -18)
def _(r, i):
    """딸깍, 우우웅. 끝의 높이가 고리(Vacuum_Loop)와 같다."""
    n = secs(0.55)
    t = times(n)
    f = np.interp(t, (0, 0.5, 0.55), (60, 220, 220))
    x = _motor(n, r, f, np.sin(TAU * 24 * t)) * np.interp(t, (0, 0.35, 0.55), (0.05, 1, 1))
    return mix(0.6, (0, 0.5, wood(r, 1500, 0.04, 0.008)), (0.03, 0.9, x), (0.03, 0.3, pip(r, 660, 1320, 0.1)))


@sound("Vacuum_Loop", "Vacuum_Loop", -22, loop=True)
def _(r, i):
    """타고 달리는 동안, 그리고 거실을 순찰하는 청소기의 고리 1 초."""
    n = 128 * 344
    t = np.arange(n) / n
    f = np.full(n, 220 * n / SR)
    f = np.round(f) * SR / n + 4 * np.sin(TAU * 3 * t)
    return _motor(n, r, f, np.sin(TAU * 24 * t), True)


@sound("Vacuum_Bump", "Prop_Hit", -15, 2)
def _(r, i):
    """청소기에 치임. 플라스틱 퉁과 삐빅."""
    p = (1.0, 1.1)[i]
    return mix(0.5, (0, 1.0, thump(0.2, 420 * p, 115 * p, 0.016, 0.055, 2.6)), (0, 0.7, wood(r, 340 * p, 0.2, 0.05)), (0, 0.4, slap(r, 2, 0.006, 900, 5000)),
               (0.09, 0.4, pip(r, 990 * p, 990 * p, 0.06)), (0.18, 0.4, pip(r, 740 * p, 740 * p, 0.1)))


@sound("Vacuum_Stop", "Prop_Use", -18)
def _(r, i):
    n = secs(0.6)
    t = times(n)
    x = _motor(n, r, np.interp(t, (0, 0.6), (220, 45)), np.sin(TAU * 24 * t)) * np.interp(t, (0, 0.6), (1, 0)) ** 1.3
    return mix(0.7, (0, 0.9, x), (0.5, 0.5, pip(r, 440, 300, 0.12, 0.5)))


# ---------------------------------------------------------------- 맵 장치 넷 (예고와 작동)

@sound("BoxPile_Tilt", "Device_Warn", -20)
def _(r, i):
    """상자 더미가 기운다. 삐이걱."""
    n = secs(0.5)
    t = times(n)
    f = 190 + 120 * np.sin(np.pi * t / 0.5) + 14 * np.sin(TAU * 21 * t)
    creak = harmonics(f, lambda k, fk: k ** -0.6 * np.exp(-0.5 * (np.log2(fk / 1200) / 0.8) ** 2), 6000) * (0.5 + 0.5 * np.sign(np.sin(TAU * 31 * t)) * 0.6)
    creak = lowpass(unit(creak), 5000) * np.sin(np.pi * t / 0.5) ** 0.6
    return mix(0.62, (0, 0.7, carton(r, 0.2, 230)), (0.06, 0.7, creak), (0.46, 0.35, carton(r, 0.14, 330)))


@sound("BoxPile_Collapse", "Device_Act", -15)
def _(r, i):
    """와르르."""
    parts = [(0, 0.8, thump(0.3, 420, 95, 0.02, 0.07, 3))]
    at = 0.0
    for k in range(11):
        parts.append((at, r.uniform(0.5, 0.95) * 0.93 ** k, carton(r, 0.24, r.uniform(230, 620), r.uniform(0.04, 0.07))))
        at += r.uniform(0.035, 0.09)
    return mix(1.15, *parts, (0, 0.6, slap(r, 3, 0.01, 700, 5000, 0.02)), (0.1, 0.4, flutter(r, 0.7, 30, 12, 600, 4000)), (0.82, 0.35, honk(r, 58, 0.1, -2)))


@sound("Wind_Warn", "Device_Warn", -20)
def _(r, i):
    """빨래가 펄럭인다. 바람보다 0.8 초 먼저."""
    return mix(0.8, (0, 0.6, flutter(r, 0.34, 11, 14, 400, 3200)), (0.3, 0.9, flutter(r, 0.48, 15, 20, 400, 3600)), (0.1, 0.25, slide(r, 620, 880, 0.5, 0.04, 6)))


@sound("Wind_Blow", "Device_Act", -17)
def _(r, i):
    """실외기 바람 2 초."""
    n = secs(2.1)
    t = times(n)
    air = unit(shaped_noise(n, r, band(path((0, 500), (0.35, 1300), (1.0, 900), (1.5, 1400), (2.1, 450)), 0.7), 1024))
    whistle = slide(r, 760, 900, 2.0, 0.06, 2.3)
    e = smooth_curve(n, (0, 0), (0.25, 1), (1.7, 0.9), (2.1, 0))
    return mix(2.1, (0, 1.0, air * e * (0.85 + 0.15 * np.sin(TAU * 9 * t))), (0.05, 0.14, whistle), (0.2, 0.2, flutter(r, 1.7, 19, 16, 500, 3000)))


@sound("Boot_Warn", "Device_Warn", -20)
def _(r, i):
    """시장 종소리. 장화보다 1 초 먼저. 딸랑딸랑."""
    return mix(0.95, *[(0.13 * k, 0.9 if k % 2 == 0 else 0.7, bell(r, 1320 if k % 2 == 0 else 1480, 0.2)) for k in range(5)])


@sound("Boot_Step", "Device_Act", -15, 2)
def _(r, i):
    """고무장화. 쿵, 철퍽."""
    p = (1.0, 0.88)[i]
    return mix(0.5, (0, 1.0, thump(0.3, 380 * p, 95 * p, 0.022, 0.07, 4.5)), (0, 0.5, slap(r, 2, 0.008, 400, 3500, 0.022)), (0.015, 0.8, whoosh(r, 0.2, ((0, 900 * p), (0.06, 2300 * p), (0.2, 1100 * p)), 0.6, 0.9)),
               (0.17, 0.35, pip(r, 240 * p, 420 * p, 0.07, 0.5)))


@sound("RobotVac_Warn", "Device_Warn", -20)
def _(r, i):
    """거실 순찰 청소기가 방향을 바꾼다. 무표정한 삐, 삐."""
    return mix(0.42, (0, 0.8, pip(r, 988, 988, 0.11, 0.5)), (0.18, 0.8, pip(r, 1319, 1319, 0.16, 0.5)))


# ---------------------------------------------------------------- 경기 진행

@sound("Match_Ready", "Match_Call", -16)
def _(r, i):
    """"준비". 큰북이 구르고 나팔이 낮게."""
    roll = [(0.05 * k, 0.25 + 0.035 * k, ins.timpani(45, r)) for k in range(12)]
    return mix(1.0, *roll, (0.1, 0.5, honk(r, 57, 0.55)), (0.1, 0.35, honk(r, 64, 0.55)))


@sound("Match_Go", "Match_Call", -14)
def _(r, i):
    """"땅!". 화약총과 나팔."""
    return mix(0.85, (0, 1.1, thump(0.2, 900, 130, 0.01, 0.045, 4)), (0, 1.1, slap(r, 1, 0.005, 700, 9000, 0.03)), (0, 0.3, whoosh(r, 0.35, ((0, 2500), (0.35, 700)), 0.9, 0.4)),
               *[(0.05, 0.45, honk(r, m, 0.4)) for m in (69, 73, 76)])


@sound("Match_Finish", "Match_End", -14)
def _(r, i):
    """완주. 깃발 아치를 지나며 종이 나팔이 뿌우 펼쳐진다."""
    n = secs(0.6)
    t = times(n)
    blow = harmonics(np.interp(t, (0, 0.12, 0.5, 0.6), (300, 420, 430, 250)) * (1 + 0.04 * np.sin(TAU * 34 * t)), lambda k, fk: k ** -0.55 * np.exp(-0.5 * (np.log2(fk / 1500) / 0.8) ** 2), 8000)
    blow = unit(blow) * smooth_curve(n, (0, 0), (0.05, 1), (0.45, 0.9), (0.6, 0))
    return mix(1.3, (0, 0.8, ins.cymbal(r, 0.4)), (0, 0.8, thump(0.2, 420, 110, 0.015, 0.05)), (0, 0.5, blow),
               *[(0.09 * k, 0.45, honk(r, m, 0.08 if k < 3 else 0.5)) for k, m in enumerate((65, 70, 74, 77))],
               *[(0.36 + 0.06 * k, 0.28, bell(r, ins.hz(m), 0.2)) for k, m in enumerate((89, 94, 98, 101))])


@sound("Match_TimeUp", "Match_End", -14)
def _(r, i):
    """시간 끝. 장난감 경기장의 부저."""
    n = secs(0.75)
    t = times(n)
    x = sum(harmonics(np.full(n, f), lambda k, fk: k ** -0.5 * np.exp(-fk / 2200), 7000) for f in (233.0, 246.9))
    x = unit(x) * curve(n, (0, 0), (0.008, 1), (0.66, 0.95), (0.75, 0)) * (0.8 + 0.2 * np.sign(np.sin(TAU * 27 * t)))
    return mix(0.95, (0, 0.8, lowpass(x, 5500)), (0, 0.5, ins.timpani(46, r)), (0.72, 0.4, bell(r, 1865, 0.08)))


@sound("Match_Tick", "Match_Tick", -21, 2)
def _(r, i):
    """마지막 10 초의 똑, 딱."""
    return mix(0.12, (0, 1, wood(r, (1180, 880)[i], 0.1, 0.018)), (0, 0.3, pip(r, (2360, 1760)[i], (2360, 1760)[i], 0.03)))


@sound("Match_Win", "Match_Result", -15)
def _(r, i):
    """턴의 승리 (긴 것은 BGM_Win)."""
    return mix(0.95, (0, 0.6, honk(r, 70, 0.1)), (0.13, 0.6, honk(r, 74, 0.1)), *[(0.26, 0.5, honk(r, m, 0.42)) for m in (70, 74, 77, 82)],
               (0.26, 0.6, thump(0.2, 380, 110, 0.015, 0.05)), (0.26, 0.5, ins.cymbal(r, 0.25)), (0.6, 0.35, bell(r, 2793, 0.12)))


@sound("Match_Lose", "Match_Result", -17)
def _(r, i):
    """턴의 패배. 고개를 갸웃하는 두 음."""
    return mix(0.85, (0, 0.6, honk(r, 65, 0.18)), (0.23, 0.6, honk(r, 61, 0.4, -1)), (0.23, 0.35, honk(r, 56, 0.4, -1)), (0.23, 0.5, ins.timpani(44, r)))


# ---------------------------------------------------------------- 화면

@sound("UI_Tap", "UI", -23)
def _(r, i):
    return mix(0.12, (0, 0.8, pip(r, 620, 830, 0.05, 0.5)), (0, 0.5, wood(r, 1240, 0.08, 0.012)))


@sound("UI_Back", "UI", -23)
def _(r, i):
    return mix(0.12, (0, 0.8, pip(r, 700, 470, 0.06, 0.5)), (0, 0.4, wood(r, 880, 0.08, 0.012)))


@sound("UI_Start", "UI_Start", -18)
def _(r, i):
    """경기 시작 단추."""
    return mix(0.55, (0, 0.6, honk(r, 65, 0.07)), (0.1, 0.6, honk(r, 72, 0.24)), (0.1, 0.4, honk(r, 69, 0.24)), (0, 0.5, thump(0.1, 300, 150, 0.01, 0.03)), (0.12, 0.35, bell(r, 2093, 0.14)))


@sound("UI_Deny", "UI", -22)
def _(r, i):
    """지금은 안 됨 (쿨다운, 다 쓴 소품)."""
    return mix(0.28, (0, 0.7, honk(r, 56, 0.04)), (0.085, 0.7, honk(r, 55, 0.07)))


@sound("UI_Sticker", "UI_Sticker", -19, 3)
def _(r, i):
    """스티커가 척 붙는다."""
    p = PITCH[i]
    return mix(0.32, (0, 0.9, slap(r, 1, 0.005, 500, 4500, 0.016)), (0, 0.8, thump(0.08, 360 * p, 200 * p, 0.01, 0.025)), (0.04, 0.55, squeak(r, 760 * p, 1300 * p, 0.12)), (0.14, 0.3, bell(r, 2349 * p, 0.06)))


@sound("Sparrow", "Sparrow", -24, 3)
def _(r, i):
    """전깃줄의 참새가 폴짝."""
    def chirp(f, d):
        n = secs(d)
        t = times(n)
        fr = f * (1 + 0.28 * np.sin(np.pi * t / d) - 0.15 * t / d) * (1 + 0.04 * np.sin(TAU * 70 * t))
        return np.sin(phase(fr)) * np.sin(np.pi * t / d) ** 0.8
    plan = ((0, 4200, 0.06), (0.1, 4600, 0.05)), ((0, 4700, 0.05), (0.08, 4300, 0.05), (0.16, 5000, 0.06)), ((0, 3900, 0.09),)
    return mix(0.26, *[(at, 0.8, chirp(f, d)) for at, f, d in plan[i]])


@sound("Crowd_Confetti", "Crowd_Confetti", -21)
def _(r, i):
    """생선 뼈 색종이."""
    return mix(0.9, (0, 0.8, thump(0.1, 500, 200, 0.01, 0.03)), (0, 0.5, slap(r, 2, 0.01, 1200, 8000, 0.02)), (0.04, 0.4, tin(r, 14, 0.8, 3500, 9000, 0.02, 0.05)), (0.02, 0.25, flutter(r, 0.8, 26, 14, 2500, 9000)))


# ---------------------------------------------------------------- 경기 안의 나머지 (볼링, 근성의 끝, 소품의 끝)

def _pins(r, n, lo, hi, span, p=1.0):
    """나무 핀 여럿이 흩어진다."""
    at, out = 0.0, []
    for k in range(n):
        out.append((at, r.uniform(0.5, 1.0) * 0.9 ** k, wood(r, r.uniform(lo, hi) * p, 0.16, 0.028)))
        at += r.uniform(0.4, 1.6) * span / n
    return out


@sound("Bowl", "Bowl", -14, 3)
def _(r, i):
    """볼링: 날아간 몸이 다른 고양이를 쓰러뜨린다. 데굴, 와그르르, 그리고 띵."""
    p = (1.0, 1.1, 0.92)[i]
    return mix(0.85, (0, 1.0, thump(0.2, 420 * p, 105 * p, 0.018, 0.055, 2.8)), *[(0.015 + at, 0.6 * g, x) for at, g, x in _pins(r, 9, 620, 1500, 0.3, p)],
               (0.05, 0.4, slap(r, 3, 0.02, 1200, 6500, 0.012)), (0.4, 0.4, bell(r, 1865 * p, 0.14)))


@sound("Grit_Off", "Grit_Off", -22)
def _(r, i):
    """선 털이 가라앉는다. 푸슈우."""
    return mix(0.55, (0, 0.7, whoosh(r, 0.42, ((0, 3600), (0.42, 900)), 0.5, 1.2)), (0, 0.6, flutter(r, 0.4, 26, 9, 900, 5000)), (0.03, 0.3, slide(r, 900, 420, 0.36, 0.04, 14)))


@sound("Yarn_Return", "Prop_Hit", -15, 2)
def _(r, i):
    """털실을 되받아친다. 탁구처럼 통! 하고 올라간다."""
    p = (1.0, 1.12)[i]
    return mix(0.45, (0, 0.9, thump(0.12, 520 * p, 190 * p, 0.012, 0.035, 2.4)), (0, 0.9, wood(r, 980 * p, 0.12, 0.022)), (0, 0.4, slap(r, 1, 0.005, 800, 4500, 0.012)),
               (0.02, 0.55, slide(r, 640 * p, 1450 * p, 0.16)), (0.02, 0.4, whoosh(r, 0.32, ((0, 900), (0.1, 2400), (0.32, 900)))))


@sound("Prop_Gone", "Prop_Gone", -23, 2)
def _(r, i):
    """다 쓴 소품이 폭 사라진다."""
    p = (1.0, 1.15)[i]
    return mix(0.3, (0, 0.8, whoosh(r, 0.2, ((0, 1500 * p), (0.2, 500 * p)), 0.8, 0.8)), (0.02, 0.5, pip(r, 520 * p, 300 * p, 0.1, 0.5)))


@sound("Prop_Sucked", "Prop_Use", -19, 2)
def _(r, i):
    """청소기가 소품을 삼킨다. 후루룩 뽁."""
    p = (1.0, 1.1)[i]
    return mix(0.45, (0, 0.8, whoosh(r, 0.28, ((0, 500 * p), (0.26, 3400 * p), (0.28, 3600 * p)), 0.4, 0.6)), (0, 0.5, slide(r, 260 * p, 1500 * p, 0.26, 0.05, 28)),
               (0.28, 0.8, pip(r, 340 * p, 700 * p, 0.05, 0.5)), (0.28, 0.6, thump(0.08, 420 * p, 180 * p, 0.01, 0.025)))


@sound("Item_Refill", "Item_Refill", -20)
def _(r, i):
    """소품 잔치: 소품이 다시 찼다. 또로롱."""
    return mix(0.5, *[(0.055 * k, 0.6, pip(r, ins.hz(m), ins.hz(m), 0.07)) for k, m in enumerate((74, 77, 82))], (0.165, 0.5, bell(r, ins.hz(94), 0.14)))


@sound("Balloon_Fly", "Balloon_Fly", -19, 3)
def _(r, i):
    """풍선 날: 맞은 고양이가 바람 빠진 풍선처럼 날아간다. 삐이이익."""
    p = (1.0, 1.14, 0.88)[i]
    d = 0.62
    n = secs(d)
    t = times(n)
    f = smooth_curve(n, (0, 520 * p), (0.08, 1150 * p), (0.3, 900 * p), (d, 430 * p)) * (1 + 0.05 * np.sin(TAU * 31 * t) + 0.02 * np.sin(TAU * 53 * t))
    lips = harmonics(f, lambda k, fk: k ** -0.6 * np.exp(-0.5 * (np.log2(fk / 2100) / 0.8) ** 2), 9000) * (0.7 + 0.3 * np.sign(np.sin(TAU * 44 * t)))
    return mix(0.7, (0, 0.8, lowpass(unit(lips), 7000) * smooth_curve(n, (0, 0), (0.02, 1), (0.4, 0.75), (d, 0))), (0, 0.35, whoosh(r, d, ((0, 1500), (0.2, 3200), (d, 900)))))


# ---------------------------------------------------------------- 거대 털실과 장화에 치임

@sound("GiantYarn_Warn", "Device_Warn", -20)
def _(r, i):
    """결승선에서 거대 털실이 온다. 땅이 두두두 울리고 튜바 둘이 빠-밤."""
    roll = [(0.06 * k, 0.3 + 0.05 * k, thump(0.14, 330, 170, 0.02, 0.04, 4.0)) for k in range(12)]
    return mix(1.05, *[(a, 0.6 * g, x) for a, g, x in roll], (0.12, 0.4, unit(ins.tuba(50, 0.2, r))), (0.12, 0.9, honk(r, 65, 0.2)), (0.46, 0.4, unit(ins.tuba(44, 0.42, r))), (0.46, 1.0, honk(r, 59, 0.42)))


@sound("GiantYarn_Roll", "GiantYarn_Roll", -21, loop=True)
def _(r, i):
    """거대 털실이 굴러오는 고리 1 초. 보통 구르기보다 크고 느리고 먹먹하다."""
    n = 128 * 344
    out = np.zeros(n)
    for k in range(5):
        x = mix(0.24, (0, 1, thump(0.22, 300 + 30 * (k % 2), 130, 0.02, 0.05, 3.4)), (0, 0.6, carton(r, 0.2, 420)))
        np.add.at(out, (int(k * n / 5 + r.uniform(-400, 400)) + np.arange(len(x))) % n, x * (1.0 if k % 2 == 0 else 0.75))
    t = np.arange(n) / n
    rub = shaped_noise(n, r, band(820, 0.6), loop=True) * (0.65 + 0.35 * np.sin(TAU * 5 * t))
    return unit(out) + 0.55 * unit(rub)


@sound("GiantYarn_Bump", "Device_Act", -15, 2)
def _(r, i):
    """거대 털실에 깔린다. 푸욱 — 폭신한 것이 크게."""
    p = (1.0, 0.9)[i]
    return mix(0.75, (0, 1.1, thump(0.34, 300 * p, 85 * p, 0.03, 0.095, 2.8)), (0, 0.6, slap(r, 2, 0.012, 450, 2800, 0.035)), (0.05, 0.75, boing(r, 420 * p, 0.55, 0.45, 9)),
               (0.2, 0.4, flutter(r, 0.45, 22, 11, 600, 2800)))


@sound("Boot_Bump", "Device_Act", -15, 2)
def _(r, i):
    """장화에 치임. 고무가 뽀드득 눌렸다가 튕긴다."""
    p = (1.0, 1.12)[i]
    return mix(0.5, (0, 1.0, thump(0.2, 460 * p, 115 * p, 0.016, 0.055, 3.4)), (0, 0.6, slap(r, 2, 0.007, 700, 4500, 0.016)), (0.04, 0.6, squeak(r, 360 * p, 760 * p, 0.17, 0.55)),
               (0.16, 0.4, boing(r, 460 * p, 0.3, 0.3, 17)))


# ---------------------------------------------------------------- 막판, 느린 순간, 다시 보기, 결과 달리기

@sound("Rush_Start", "Match_Call", -15)
def _(r, i):
    """막판 10 초. 자전거 종 같은 땡땡땡땡 위로 나팔 한 번."""
    ring = [(0.075 * k, 0.75 if k % 2 == 0 else 0.6, bell(r, 1760 if k % 2 == 0 else 2093, 0.12)) for k in range(8)]
    return mix(0.95, *ring, (0, 0.5, honk(r, 69, 0.1)), (0.15, 0.55, honk(r, 74, 0.34)), (0.15, 0.4, honk(r, 69, 0.34)))


@sound("Match_Broken", "Match_End", -14)
def _(r, i):
    """기록을 넘었다. 유리 종이 깨지듯 쨍 하고 나팔이 위로 터진다."""
    return mix(1.2, (0, 0.8, ins.cymbal(r, 0.35)), (0, 0.6, bell(r, 2349, 0.22)), (0, 0.6, bell(r, 2637, 0.2)), (0, 0.8, thump(0.2, 460, 110, 0.015, 0.05)),
               *[(0.05 + 0.07 * k, 0.5, honk(r, m, 0.07 if k < 2 else 0.5)) for k, m in enumerate((70, 74, 77))], (0.19, 0.4, honk(r, 82, 0.5)), (0.19, 0.4, honk(r, 74, 0.5)))


@sound("Slow_In", "Slow_In", -17)
def _(r, i):
    """판이 느려진다. 바람이 가라앉고 심장이 두근."""
    beat = lambda g: g * thump(0.22, 190, 78, 0.03, 0.06, 3.4)  # noqa: E731
    return mix(0.85, (0, 0.55, whoosh(r, 0.4, ((0, 2600), (0.4, 320)), 0.7, 0.9)), (0, 0.3, slide(r, 900, 260, 0.34, 0.02, 6)),
               (0.1, 1.0, beat(1.0)), (0.25, 0.8, beat(0.8)), (0.56, 0.8, beat(0.8)))


@sound("Replay_In", "Replay", -19)
def _(r, i):
    """테이프를 되감는다. 찌리릭 — 딸깍."""
    d = 0.42
    n = secs(d)
    t = times(n)
    f = 900 + 1500 * t / d + 380 * np.sign(np.sin(TAU * 19 * t)) * np.sin(TAU * 7 * t)
    chatter = harmonics(np.clip(f, 300, 4000), lambda k, fk: k ** -0.9, 8000) * (0.55 + 0.45 * np.sin(TAU * 27 * t))
    return mix(0.6, (0, 0.5, wood(r, 1250, 0.05, 0.01)), (0.02, 0.6, unit(chatter) * smooth_curve(n, (0, 0), (0.03, 0.8), (d * 0.8, 1), (d, 0))),
               (0.02, 0.35, whoosh(r, d, ((0, 1200), (d, 4200)))), (0.46, 0.8, wood(r, 900, 0.08, 0.016)))


@sound("Replay_Loop", "Replay_Loop", -29, loop=True)
def _(r, i):
    """옛 영사기가 도는 고리 1 초. 다시 보기 동안 아주 작게 깔린다."""
    n = 128 * 344
    out = np.zeros(n)
    for k in range(16):
        x = wood(r, 1500 if k % 2 == 0 else 1150, 0.05, 0.008) * (1.0 if k % 4 == 0 else 0.6)
        np.add.at(out, (int(k * n / 16) + np.arange(len(x))) % n, x)
    return unit(out) + 0.5 * unit(shaped_noise(n, r, band(1100, 0.9), loop=True))


@sound("Replay_Hit", "Replay", -17)
def _(r, i):
    """다시 보는 그 순간. 경기의 맞는 소리가 아니라 느린 화면의 두우웅."""
    return mix(1.3, (0, 0.5, whoosh(r, 0.22, ((0, 400), (0.22, 1500)), 0.6, 0.8)), (0.2, 0.8, thump(0.75, 320, 105, 0.07, 0.2, 5.0)), (0.2, 0.4, lowpass(ins.cymbal(r, 0.4), 4200)),
               (0.24, 0.8, boing(r, 390, 0.95, 0.4, 5.5, 0.6)))


@sound("Replay_Out", "Replay", -19)
def _(r, i):
    """테이프가 선다."""
    return mix(0.3, (0, 0.8, wood(r, 1100, 0.06, 0.012)), (0.02, 0.5, slide(r, 620, 250, 0.16)), (0.17, 0.6, wood(r, 780, 0.08, 0.016)))


@sound("Race_Roll", "Race_Roll", -22, loop=True)
def _(r, i):
    """결과 카드에서 두 기록이 다시 달리는 동안의 작은북 고리 0.75 초. 발소리가 섞인다."""
    n = 128 * 258
    out = np.zeros(n)
    for k in range(18):
        x = ins.snare(r, 0.55 if k % 3 else 0.9, 0.03)
        np.add.at(out, (int(k * n / 18) + np.arange(len(x))) % n, x)
    steps = np.zeros(n)
    for k in range(6):
        x = thump(0.06, 360 if k % 2 else 300, 190, 0.01, 0.018, 1.6)
        np.add.at(steps, (int((k + 0.5) * n / 6) + np.arange(len(x))) % n, x)
    return unit(out) + 0.6 * unit(steps)


# ---------------------------------------------------------------- 연습

@sound("Practice_Next", "Practice", -19)
def _(r, i):
    """다음 장면. 짧은 호루라기 두 음."""
    return mix(0.42, (0, 0.6, pip(r, 1175, 1175, 0.07, 0.5)), (0.11, 0.7, pip(r, 1568, 1568, 0.14, 0.5)), (0.11, 0.4, bell(r, 3136, 0.08)))


@sound("Practice_Good", "Practice_Good", -17, 3)
def _(r, i):
    """"좋아요!" 실로폰이 톡톡 올라가고 나팔이 끄덕인다. 장면마다 끝 음이 다르다."""
    up = ((70, 74, 77), (72, 75, 79), (74, 77, 82))[i]
    return mix(0.8, *[(0.075 * k, 0.6, unit(ins.glock(m + 12, 0.1, r, 0.22))) for k, m in enumerate(up)], (0.15, 0.55, honk(r, up[-1], 0.2)), (0.15, 0.4, honk(r, up[0], 0.2)),
               (0.15, 0.4, thump(0.1, 300, 150, 0.01, 0.03)))


@sound("Practice_Retry", "Practice", -19)
def _(r, i):
    """"다시." 나무라지 않는 두 음."""
    return mix(0.42, (0, 0.6, pip(r, 784, 784, 0.09, 0.5)), (0.12, 0.6, pip(r, 698, 784, 0.16, 0.5)))


@sound("Practice_Done", "Fanfare", -15)
def _(r, i):
    """연습 끝. 수료증을 받는 짧은 나팔."""
    return mix(1.2, (0, 0.5, honk(r, 70, 0.09)), (0.12, 0.5, honk(r, 70, 0.09)), (0.24, 0.5, honk(r, 74, 0.14)), *[(0.42, 0.45, honk(r, m, 0.46)) for m in (65, 70, 77)],
               (0.42, 0.7, thump(0.2, 360, 110, 0.015, 0.05)), (0.42, 0.45, ins.cymbal(r, 0.25)))


# ---------------------------------------------------------------- 얻은 것들 (결과 카드의 소식). 음은 Bb 과 F 에서만 골라 BGM_Win(Bb)·BGM_Lose(F) 어느 쪽과 겹쳐도 맞는다

@sound("Item_Get", "Fanfare", -15)
def _(r, i):
    """새 소품을 얻었다. 뽁 하고 꺼내 들면 나팔 넷이 쌓인다."""
    return mix(1.7, (0, 0.6, carton(r, 0.16, 300)), (0.05, 0.6, slide(r, 420, 1250, 0.16)), *[(0.22 + 0.11 * k, 0.5, honk(r, m, 0.09)) for k, m in enumerate((65, 70, 74))],
               *[(0.55, 0.42, honk(r, m, 0.62)) for m in (70, 74, 77, 82)], (0.55, 0.7, thump(0.24, 400, 100, 0.018, 0.06)), (0.55, 0.5, ins.cymbal(r, 0.35)),
               *[(0.7 + 0.07 * k, 0.28, bell(r, ins.hz(m), 0.2)) for k, m in enumerate((94, 98, 101, 106))])


@sound("News_Crown", "Fanfare", -15)
def _(r, i):
    """왕관. 큰북이 구르고 나팔이 무릎을 꿇는다. 끝에 왕관이 조금 큰 듯 딸랑."""
    roll = [(0.045 * k, 0.2 + 0.05 * k, ins.timpani(46, r)) for k in range(8)]
    return mix(2.0, *roll, (0.36, 0.5, honk(r, 77, 0.16)), (0.36, 0.4, honk(r, 70, 0.16)), (0.56, 0.5, honk(r, 74, 0.1)), *[(0.7, 0.42, honk(r, m, 0.8)) for m in (65, 70, 77, 82)],
               (0.7, 0.8, ins.timpani(46, r)), (0.7, 0.5, ins.cymbal(r, 0.45)), *[(1.42 + 0.09 * k, 0.4, bell(r, f, 0.1)) for k, f in enumerate((2793, 2349, 2793))])


@sound("News_Record", "News", -18)
def _(r, i):
    """새 기록. 초시계가 딸깍 서고 종이 둘."""
    return mix(0.75, (0, 0.8, wood(r, 1900, 0.05, 0.009)), (0.06, 0.5, wood(r, 1350, 0.05, 0.009)), (0.14, 0.7, bell(r, ins.hz(89), 0.16)), (0.28, 0.8, bell(r, ins.hz(94), 0.2)),
               (0.28, 0.35, honk(r, 70, 0.2)))


@sound("News_Stamp", "News", -18)
def _(r, i):
    """발도장. 말랑한 발바닥이 꾹, 종이가 떨어지며 쩍."""
    return mix(0.45, (0, 1.0, thump(0.16, 300, 120, 0.016, 0.045, 2.2)), (0, 0.5, carton(r, 0.12, 260)), (0.16, 0.45, squeak(r, 980, 720, 0.09, 0.7)), (0.17, 0.35, slap(r, 1, 0.004, 900, 5000, 0.009)))


# ---------------------------------------------------------------- 화면의 나머지

@sound("UI_Card", "UI_Card", -18, 2)
def _(r, i):
    """대진·교대 카드가 척 선다. 두꺼운 종이와 튜바 한 점."""
    p = (1.0, 0.94)[i]
    return mix(0.45, (0, 0.5, whoosh(r, 0.1, ((0, 700), (0.1, 2600)), 0.7, 0.8)), (0.08, 1.0, carton(r, 0.2, 290 * p, 0.05)), (0.08, 0.6, slap(r, 1, 0.005, 700, 5500, 0.014)),
               (0.09, 0.55, unit(ins.tuba(46 if i == 0 else 41, 0.16, r))))


@sound("UI_Page", "UI", -23, 2)
def _(r, i):
    """대진표와 다른 화면의 종이가 넘어간다. 사락."""
    p = (1.0, 1.15)[i]
    return mix(0.3, (0, 0.8, whoosh(r, 0.24, ((0, 1400 * p), (0.12, 4200 * p), (0.24, 2400 * p)), 0.6, 1.3)), (0.2, 0.5, slap(r, 1, 0.004, 900, 5000, 0.008)))


@sound("UI_Caption", "UI_Caption", -30, 3)
def _(r, i):
    """중계 자막이 뜬다. 멀리서 마이크가 톡. 큰 사건의 소리를 가리지 않게 가장 작다."""
    p = (1.0, 1.08, 0.93)[i]
    return mix(0.14, (0, 0.8, wood(r, 720 * p, 0.09, 0.016)), (0.045, 0.5, pip(r, 980 * p, 980 * p, 0.04, 0.5)))


@sound("UI_Count", "UI_Count", -20)
def _(r, i):
    """이어 하기의 3·2·1. 게임이 셋째를 조금 높여 튼다."""
    return mix(0.18, (0, 0.8, pip(r, 880, 880, 0.08, 0.5)), (0, 0.6, wood(r, 880, 0.1, 0.02)))
