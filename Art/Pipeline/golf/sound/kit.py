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
