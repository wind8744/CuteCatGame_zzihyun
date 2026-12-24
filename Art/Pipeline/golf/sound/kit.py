"""고양이 골프에만 있는 붓: 구르는 공과 바닥, 컵, 그리고 곡에 쓰는 말랑한 피아노·휘파람·붓 북.

구르는 소리는 빠르기의 함수다. speed 는 표본마다의 빠르기 (u/s, 허브 §6.1) 이고, 공이 지나간 거리에서 부딪침이 난다.
고리(sfx.py)는 빠르기가 한결같은 것이고, 시안(make_sketches.py)은 2.5 u/s² 로 느려지는 진짜 톡이다. 둘이 같은 함수를 쓴다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
from dsp import (SR, TAU, band, decay, harmonics, highpass, lowpass, modal, secs, shaped_noise, smooth_curve, times,
                 unit)

TOP_SPEED = 7.4          # 가장 센 톡 (u/s)
ROLL_DECEL = 2.5         # 굴림 감속 (u/s²)
TURN = TAU * 0.22        # 공이 한 바퀴 구르는 거리 (u)


def _place(out, i, x, loop):
    """x 를 i 째 표본에 더한다. 고리면 끝을 넘는 울림을 처음으로 되감는다."""
    n = len(out)
    if loop:
        np.add.at(out, (i + np.arange(len(x))) % n, x)
    elif i < n:
        m = min(len(x), n - i)
        out[i:i + m] += x[:m]


def _strikes(rng, speed, per_unit, jitter, loop):
    """지나간 거리마다 일어나는 일의 자리(표본)들. 간격을 jitter 만큼 흔든다. 고리면 처음과 끝의 간격도 맞는다."""
    dist = np.cumsum(speed) / SR
    total = dist[-1] * per_unit
    count = max(1, int(round(total))) if loop else int(total)
    at = (np.arange(count) + 0.35 + rng.uniform(-jitter, jitter, count)) / (count if loop else max(total, 1e-9)) * dist[-1]
    return np.searchsorted(dist, np.clip(at, 0, dist[-1] * 0.9999))


# ---------------------------------------------------------------- 공의 울림

BELL = ((2310, 0.13, 1.0), (3120, 0.10, 0.75), (4180, 0.06, 0.35), (5930, 0.025, 0.12))  # 방울 하나의 떨림 넷


def bell_ring(rng, vel):
    """구슬이 방울 안을 한 번 친다: 짤랑. 큰 것 하나에 잔 것 한둘이 따라온다."""
    n = secs(0.4)
    out = np.zeros(n)
    for k in range(1 + rng.integers(1, 3)):
        i = 0 if k == 0 else secs(rng.uniform(0.018, 0.06))
        x = modal(n - i, [(f, tau, a * rng.uniform(0.45, 1.0)) for f, tau, a in BELL], rng, attack=0.0012)
        out[i:] += x * (1.0 if k == 0 else rng.uniform(0.25, 0.5))
    return vel * out * np.linspace(1, 0, n) ** 0.6


def ball_bell(rng, speed, loop=False):
    """방울 공. 한 바퀴에 두 번쯤 짤랑거린다: 빠르기가 곧 짤랑거림의 촘촘함이고, 방울의 높이는 그대로다."""
    out = np.zeros(len(speed))
    for i in _strikes(rng, speed, 2 / TURN, 0.28, loop):
        _place(out, i, bell_ring(rng, (0.35 + 0.65 * speed[i] / TOP_SPEED) * rng.uniform(0.7, 1.0)), loop)
    return out


def ball_pingpong(rng, speed, loop=False):
    """탁구공. 속이 빈 얇은 껍질이라 바닥에 닿을 때마다 높고 짧게 똑똑거리고, 이음매 때문에 한 바퀴마다 한 번 도드라진다."""
    out = np.zeros(len(speed))
    for k, i in enumerate(_strikes(rng, speed, 5 / TURN, 0.3, loop)):
        n = secs(0.07)
        v = (0.25 + 0.75 * speed[i] / TOP_SPEED) * (1.0 if k % 5 == 0 else rng.uniform(0.25, 0.5))
        _place(out, i, v * modal(n, [(1080, 0.011, 1.0), (2240, 0.007, 0.55), (3650, 0.004, 0.25)], rng, 0.0008), loop)
    return out + 0.05 * floor_noise(rng, speed, 1300, 0.6, loop)


def ball_wood(rng, speed, loop=False):
    """나무 구슬. 무겁고 단단해서 낮게 도르르 이어진다."""
    out = np.zeros(len(speed))
    for i in _strikes(rng, speed, 9 / TURN, 0.33, loop):
        n = secs(0.09)
        v = (0.3 + 0.7 * speed[i] / TOP_SPEED) * rng.uniform(0.4, 1.0)
        p = rng.uniform(0.94, 1.06)
        _place(out, i, v * modal(n, [(410 * p, 0.018, 1.0), (930 * p, 0.011, 0.6), (1720 * p, 0.006, 0.3)], rng, 0.0012), loop)
    return out + 0.22 * floor_noise(rng, speed, 330, 0.8, loop)


# ---------------------------------------------------------------- 바닥

def floor_noise(rng, speed, center, width, loop):
    """바닥을 쓸고 가는 소리. 빠를수록 크고 조금 밝다. 길이는 고리면 128 의 배수."""
    n = len(speed)
    s = speed / TOP_SPEED
    t = times(n)
    x = shaped_noise(n, rng, band(lambda tc: center * (0.75 + 0.5 * np.interp(tc, t, s)), width), loop=loop)
    return x * np.clip(s, 0, 1) ** 0.8


def floor_wood(rng, speed, loop=False):
    """마루. 널빤지가 낮게 울리고, 널 사이를 넘을 때마다 둔하게 톡."""
    out = unit_like(floor_noise(rng, speed, 420, 0.75, loop), 0.5) + unit_like(floor_noise(rng, speed, 1150, 0.5, loop), 0.13)
    for i in _strikes(rng, speed, 1.15, 0.16, loop):
        n = secs(0.12)
        p = rng.uniform(0.9, 1.1)
        x = modal(n, [(245 * p, 0.026, 1.0), (560 * p, 0.016, 0.6), (980 * p, 0.008, 0.35)], rng, 0.002)
        _place(out, i, 0.5 * (0.3 + 0.7 * speed[i] / TOP_SPEED) * x, loop)
    return out


def floor_foil(rng, speed, loop=False):
    """은박지. 얇은 쇠막이 구겨지는 바스락 알갱이가 촘촘하고, 밑에 마루가 아주 조금 비친다. 9 kHz 위는 깎는다."""
    out = np.zeros(len(speed))
    for i in _strikes(rng, speed, 24, 0.9, loop):
        n = secs(0.03)
        f = np.exp(rng.uniform(np.log(1500), np.log(5200)))
        grain = modal(n, [(f, rng.uniform(0.002, 0.006), 1.0), (f * 1.47, 0.002, 0.5)], rng, 0.0008)
        _place(out, i, (0.3 + 0.7 * speed[i] / TOP_SPEED) * rng.uniform(0.1, 1.0) ** 1.8 * grain, loop)
    sheet = floor_noise(rng, speed, 2600, 0.7, loop)
    return lowpass(unit_like(out, 0.8) + unit_like(sheet, 0.16), 7500, loop=loop) + unit_like(floor_noise(rng, speed, 420, 0.7, loop), 0.16)


def unit_like(x, gain):
    """꼭대기를 gain 으로."""
    return gain * unit(x)


# ---------------------------------------------------------------- 컵

CUP = ((1190, 0.16, 1.0), (1985, 0.12, 0.7), (3030, 0.07, 0.4), (4420, 0.03, 0.18))  # 작은 양철 컵


def cup_ring(rng, vel=1.0, p=1.0, ring=1.0):
    n = secs(0.55 * ring)
    x = modal(n, [(f * p, tau * ring, a * rng.uniform(0.6, 1.0)) for f, tau, a in CUP], rng, attack=0.001)
    return vel * x * np.linspace(1, 0, n) ** 0.7


# ---------------------------------------------------------------- 곡에 쓰는 악기

def felt_piano(m, dur, rng, vel=1.0):
    """천을 댄 피아노. 줄이 셋이라 살짝 어긋나고, 윗배음이 먼저 사라진다. 망치가 닿는 둔한 톡이 앞에 조금."""
    f0 = ins.hz(m)
    n = secs(min(dur + 0.35, 4.0))
    t = times(n)
    tau = 1.9 * (261.6 / f0) ** 0.45
    out = np.zeros(n)
    for detune in (-1.6, 0.4, 1.9):
        f = f0 * 2 ** (detune / 1200)
        for k in range(1, 13):
            fk = k * f * np.sqrt(1 + 0.0004 * k * k)
            if fk > 5500:
                break
            a = k ** -1.15 * np.exp(-fk / 1500)
            out += a * np.exp(-t / (tau / (1 + 0.55 * (k - 1)))) * np.sin(TAU * fk * t + rng.uniform(0, 0.8))
    out *= np.minimum(1, t / 0.004) * np.clip(1 - (t - dur) / 0.3, 0, 1) ** 2
    k = secs(0.03)
    out[:k] += 0.35 * lowpass(rng.standard_normal(k), 700) * decay(k, 0.006, 0.002)
    return 0.3 * vel * out


def whistle(m, dur, rng):
    """입으로 부는 휘파람. 거의 사인이고, 아래에서 미끄러져 올라와 느리게 떨린다. 숨이 음 둘레에 조금 붙는다."""
    n = secs(dur + 0.09)
    t = times(n)
    cents = -90 * np.exp(-t / 0.035) + 16 * np.clip((t - 0.18) / 0.2, 0, 1) * np.sin(TAU * 5.4 * t + rng.uniform(0, TAU))
    f = ins.hz(m) * 2 ** ((cents + rng.uniform(-5, 5)) / 1200)
    e = smooth_curve(n, (0, 0), (0.045, 1), (max(dur * 0.7, 0.05), 0.85), (dur + 0.09, 0))
    x = harmonics(f, lambda k, fk: {1: 1.0, 2: 0.05, 3: 0.015}.get(k, 0.0), 9000)
    breath = shaped_noise(n, rng, band(float(ins.hz(m)), 0.25))
    return 0.4 * (x + 0.03 * breath) * e


def swish(rng, dur, vel=1.0):
    """붓으로 북 가죽을 둥글게 쓴다. 첫머리가 없는 사아악."""
    n = secs(dur)
    e = np.sin(np.pi * np.clip(times(n) / dur, 0, 1) ** 0.8) ** 1.5
    return vel * 0.1 * lowpass(highpass(rng.standard_normal(n), 1100), 5000) * e


def surdo(rng, vel=1.0):
    """발로 바닥을 가볍게 누르는 듯한 낮은 북."""
    n = secs(0.3)
    t = times(n)
    x = np.sin(TAU * np.cumsum(78 + 40 * np.exp(-t / 0.02)) / SR)
    x = np.tanh(1.6 * x) * np.exp(-t / 0.085) * np.minimum(1, t / 0.005)
    return vel * 0.5 * x * np.linspace(1, 0, n)


def rim(rng, vel=1.0):
    """나무 테를 살짝 두드린다. 보사노바의 똑, 똑."""
    n = secs(0.07)
    return vel * 0.4 * lowpass(modal(n, [(760, 0.014, 1.0), (1480, 0.008, 0.45), (2300, 0.004, 0.2)], rng, 0.001), 4500)


def sand(rng, vel=1.0):
    """모래 셰이커를 한 번 더 깎는다. 거실에서는 칙이 아니라 사락이어야 한다."""
    return lowpass(ins.soft_shaker(rng, vel), 6500, order=3)


# ================================================================ 나머지 세 코스의 바닥, 나머지 공 열하나, 컵에 떨어지는 공
# 위의 함수는 고치지 않는다. 거실의 소리가 바이트까지 그대로여야 한다.

def _struck(rng, speed, per_unit, jitter, loop, hit):
    """지나간 거리마다 hit(몇째, 세기 0–1) 가 만든 소리를 놓는다."""
    out = np.zeros(len(speed))
    for k, i in enumerate(_strikes(rng, speed, per_unit, jitter, loop)):
        _place(out, i, hit(k, 0.3 + 0.7 * speed[i] / TOP_SPEED), loop)
    return out


def puff(rng, dur, lo, hi):
    """첫머리도 끝도 눕힌 아주 짧은 잡음 알갱이."""
    n = max(secs(dur), 16)
    return lowpass(highpass(rng.standard_normal(n), lo), hi) * np.hanning(n)


def floor_grass(rng, speed, loop=False):
    """잔디. 풀잎이 눕는 사락이 촘촘하고 낮은 데는 폭신하게 비어 있다. 다섯 바닥 가운데 가장 부드럽다."""
    blades = _struck(rng, speed, 15, 0.8, loop, lambda k, v: v * rng.uniform(0.15, 1) ** 1.5 * puff(rng, rng.uniform(0.014, 0.034), 700, 2900))
    return lowpass(unit_like(blades, 0.6) + unit_like(floor_noise(rng, speed, 820, 0.8, loop), 0.42), 4500, loop=loop)


def floor_sand(rng, speed, loop=False):
    """모래. 알갱이가 밀리는 스르륵. 잔디보다 곱고 높고, 낮게 파고드는 소리가 깔린다."""
    grains = _struck(rng, speed, 55, 0.95, loop, lambda k, v: v * rng.uniform(0.1, 1) ** 2 * puff(rng, rng.uniform(0.002, 0.007), 1500, 5200))
    top = lowpass(unit_like(grains, 0.5) + unit_like(floor_noise(rng, speed, 2100, 0.6, loop), 0.3), 4800, order=3, loop=loop)
    return top + unit_like(floor_noise(rng, speed, 480, 0.6, loop), 0.4)


def floor_asphalt(rng, speed, loop=False):
    """아스팔트. 자잘한 돌에 도도도 튀는 단단하고 마른 소리."""
    def pebble(k, v):
        f = np.exp(rng.uniform(np.log(520), np.log(1700)))
        return v * rng.uniform(0.15, 1) ** 1.4 * modal(secs(0.03), [(f, 0.005, 1.0), (f * 1.9, 0.0025, 0.4)], rng, 0.0009)
    return unit_like(_struck(rng, speed, 20, 0.8, loop, pebble), 0.7) + unit_like(floor_noise(rng, speed, 640, 0.7, loop), 0.45)


def floor_box(rng, speed, loop=False):
    """골판지 상자 안. 속이 빈 판이 우릉 울리고 골을 넘을 때마다 둔하게 두둑."""
    def ridge(k, v):
        p = rng.uniform(0.92, 1.08)
        return v * rng.uniform(0.4, 1) * modal(secs(0.1), [(290 * p, 0.02, 1.0), (520 * p, 0.013, 0.7), (870 * p, 0.006, 0.3)], rng, 0.002)
    return unit_like(_struck(rng, speed, 5.5, 0.4, loop, ridge), 0.7) + unit_like(floor_noise(rng, speed, 430, 0.5, loop), 0.4)


def ball_yarn(rng, speed, loop=False):
    """털실공. 거의 소리가 없다: 폭신한 몸이 반 바퀴마다 살짝 눌리고 보풀이 스친다."""
    pat = _struck(rng, speed, 2 / TURN, 0.2, loop, lambda k, v: v * rng.uniform(0.6, 1) * puff(rng, 0.075, 250, 900))
    return unit_like(pat, 0.6) + unit_like(floor_noise(rng, speed, 950, 0.6, loop), 0.35)


def ball_walnut(rng, speed, loop=False):
    """호두. 울퉁불퉁해서 한 바퀴에 큰 덜걱 하나와 작은 것 셋. 속이 빈 나무 소리."""
    def knock(k, v):
        p = rng.uniform(0.93, 1.07)
        return v * (1.0 if k % 4 == 0 else rng.uniform(0.25, 0.55)) * modal(secs(0.09), [(610 * p, 0.015, 1.0), (1290 * p, 0.009, 0.55), (2300 * p, 0.004, 0.2)], rng, 0.001)
    return _struck(rng, speed, 4 / TURN, 0.3, loop, knock)


def ball_acorn(rng, speed, loop=False):
    """도토리. 호두보다 작고 높다. 모자 때문에 한 바퀴마다 절뚝인다."""
    def tick(k, v):
        p = (1.0, 1.22, 1.1)[k % 3] * rng.uniform(0.97, 1.03)
        return v * (1.0, 0.45, 0.3)[k % 3] * modal(secs(0.06), [(1020 * p, 0.010, 1.0), (2050 * p, 0.006, 0.4)], rng, 0.001)
    return _struck(rng, speed, 3 / TURN, 0.12, loop, tick)


def ball_golf(rng, speed, loop=False):
    """골프공. 작고 단단하고 무겁다: 오목한 자리들이 고르게 도르르. 열둘 가운데 가장 반듯한 소리."""
    dimple = _struck(rng, speed, 12 / TURN, 0.12, loop, lambda k, v: v * rng.uniform(0.6, 1) * modal(secs(0.035), [(1480, 0.006, 1.0), (2760, 0.003, 0.35)], rng, 0.0009))
    return unit_like(dimple, 0.7) + unit_like(floor_noise(rng, speed, 360, 0.5, loop), 0.3)


def ball_tomato(rng, speed, loop=False):
    """방울토마토. 말랑하고 탱글하다: 물 찬 껍질이 통통."""
    def plump(k, v):
        n = secs(0.1)
        t = times(n)
        f = rng.uniform(370, 430) * (1 + 0.35 * np.exp(-t / 0.012))
        return v * rng.uniform(0.45, 1) * np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / 0.02) * np.minimum(1, t / 0.003)
    return _struck(rng, speed, 3 / TURN, 0.25, loop, plump)


def ball_foil(rng, speed, loop=False):
    """은박 뭉치. 구겨진 모서리가 바스락거린다. 모서리가 모인 쪽이 닿을 때마다 도드라진다."""
    def crinkle(k, v):
        f = np.exp(rng.uniform(np.log(1700), np.log(4300)))
        return v * (1.0 if k % 9 < 3 else 0.35) * rng.uniform(0.2, 1) * modal(secs(0.025), [(f, rng.uniform(0.002, 0.005), 1.0), (f * 1.43, 0.002, 0.4)], rng, 0.0009)
    return lowpass(_struck(rng, speed, 9 / TURN, 0.6, loop, crinkle), 6000, loop=loop)


def ball_mouse(rng, speed, loop=False):
    """쥐 인형. 천으로 된 몸이 툭툭 넘어가고 속에 든 구슬이 자르르."""
    def body(k, v):
        return v * rng.uniform(0.6, 1) * puff(rng, 0.06, 260, 1000)

    def beads(k, v):
        out = np.zeros(secs(0.12))
        for _ in range(5):
            _place(out, secs(rng.uniform(0, 0.08)), rng.uniform(0.3, 1) * modal(secs(0.02), [(rng.uniform(2300, 3300), 0.004, 1.0)], rng, 0.001), False)
        return v * out
    return unit_like(_struck(rng, speed, 2 / TURN, 0.2, loop, body), 0.6) + unit_like(_struck(rng, speed, 2 / TURN, 0.2, loop, beads), 0.4)


def ball_cap(rng, speed, loop=False):
    """병뚜껑. 톱니가 차르르 구른다. 얇은 양철이라 높고 짧지만 9 kHz 위는 없다."""
    def tooth(k, v):
        p = 1.0 if k % 2 else 1.06
        return v * rng.uniform(0.45, 1) * modal(secs(0.05), [(2450 * p, 0.009, 1.0), (3900 * p, 0.006, 0.4), (1240 * p, 0.007, 0.5)], rng, 0.001)
    return lowpass(_struck(rng, speed, 8 / TURN, 0.12, loop, tooth), 7000, loop=loop)


def ball_snow(rng, speed, loop=False):
    """눈송이 공. 뽀드득까지는 아니고, 눈이 눌리는 포슬포슬."""
    crunch = _struck(rng, speed, 14 / TURN, 0.8, loop, lambda k, v: v * rng.uniform(0.15, 1) ** 1.3 * puff(rng, rng.uniform(0.012, 0.03), 500, 2100))
    return lowpass(unit_like(crunch, 0.7) + unit_like(floor_noise(rng, speed, 700, 0.5, loop), 0.2), 3800, order=3, loop=loop)


MOON_NOTES = (86, 91, 88, 83, 86, 81, 83, 79)  # 사장조 5음


def ball_moon(rng, speed, loop=False):
    """달. 한 바퀴에 한 번 작은 유리 소리가 멀리서 난다. 음이 있으니 재생 높이를 바꾸지 않는다."""
    def glint(k, v):
        f = ins.hz(MOON_NOTES[k % len(MOON_NOTES)])
        n = secs(1.1)
        return v * rng.uniform(0.6, 1) * modal(n, [(f, 0.3, 1.0), (f * 1.004, 0.28, 0.5), (f * 2.76, 0.05, 0.12)], rng, 0.004) * np.linspace(1, 0, n)
    return unit_like(_struck(rng, speed, 1 / TURN, 0.1, loop, glint), 0.7) + unit_like(floor_noise(rng, speed, 1200, 0.5, loop), 0.07)


# 이름 (BallKind 와 같다) → 소리
BALLS = {"Yarn": ball_yarn, "PingPong": ball_pingpong, "Walnut": ball_walnut, "Tomato": ball_tomato, "Foil": ball_foil, "Mouse": ball_mouse,
         "BottleCap": ball_cap, "Acorn": ball_acorn, "Snowball": ball_snow, "Golf": ball_golf, "Moon": ball_moon}
