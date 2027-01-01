"""당구장과 화면의 효과음 (허브 §10, §13, §15): 벽시계, 칠판, 열쇠, 전등 줄, 비, 단추, 이김과 짐의 짧은 가락. table_sounds.SFX 에 더한다."""
import _path  # noqa: F401
import numpy as np

import instruments as ins
from bass import upright
from dsp import TAU, band, curve, decay, highpass, lowpass, mix, modal, path, secs, shaped_noise, smooth_curve, times, unit
from layers import bubble, trim_tail
from table_sounds import SFX, sound  # noqa: F401

HOP = 128  # 고리가 되는 잡음의 길이는 이것의 배수다


@sound("Clock_Tick", "Clock", 2)
def clock_tick(rng, i):
    """벽시계의 똑(01)과 딱(02). 정적에서 이것만 들린다: 나무 통 속의 작은 쇠."""
    n = secs(0.13)
    f = (1, 0.86)[i]
    works = modal(n, [(1650 * f, 0.007, 1.0), (2740 * f, 0.004, 0.5), (4100 * f, 0.002, 0.25)], attack=0.0006)
    case = modal(n, [(372 * f, 0.028, 1.0), (610 * f, 0.018, 0.6)], attack=0.0015)
    return trim_tail(unit(works) + 0.55 * unit(case))


@sound("Clock_Wind", "Clock")
def clock_wind(rng, i):
    """바늘이 도는 0.7 초의 태엽: 깔쭉이 톱니가 빨라졌다 느려지며 풀린다."""
    dur = 0.86
    out = [(0, 0, np.zeros(8))]
    at = 0.0
    while at < 0.7:
        k = secs(0.045)
        tooth = modal(k, [(980 * rng.uniform(0.97, 1.03), 0.006, 1.0), (2150, 0.004, 0.5), (420, 0.01, 0.5)], attack=0.0006)
        out.append((at, 0.55 + 0.45 * np.sin(np.pi * at / 0.7), unit(tooth)))
        at += 0.03 + 0.035 * abs(at / 0.35 - 1) ** 1.5
    n = secs(dur)
    spring = shaped_noise(n, rng, band(path((0, 700), (0.35, 1250), (0.8, 650)), 0.35)) * smooth_curve(n, (0, 0), (0.3, 1), (0.75, 0))
    return trim_tail(mix(dur, *out) + 0.3 * unit(spring))


def stroke(rng, dur, high=1.0):
    """칠판에 초크로 한 획: 닿는 톡과 긁는 소리."""
    n = secs(dur)
    scrape = shaped_noise(n, rng, band(path((0, 2300 * high), (dur, 3100 * high)), 0.55)) * smooth_curve(n, (0, 0), (0.008, 1), (dur * 0.7, 0.6), (dur, 0))
    chatter = 0.7 + 0.3 * np.sin(TAU * rng.uniform(70, 95) * times(n))
    k = secs(0.03)
    touch = modal(k, [(880 * high, 0.006, 1.0), (1720 * high, 0.004, 0.6)], attack=0.0008)
    return mix(max(dur, 0.03), (0, 0.55, unit(scrape * chatter)), (0, 0.8, unit(touch)))


@sound("Chalk_Mark", "Chalk", 3)
def chalk_mark(rng, i):
    """점수가 칸에 켜질 때 긋는 짧은 획."""
    return lowpass(stroke(rng, 0.12, rng.uniform(0.92, 1.08)), 6500)


@sound("Chalk_Line", "Chalk", 2)
def chalk_line(rng, i):
    """칠판에 한 줄이 적힐 때."""
    parts, at = [], 0.0
    for _ in range(5):
        d = rng.uniform(0.05, 0.1)
        parts.append((at, rng.uniform(0.6, 1.0), stroke(rng, d, rng.uniform(0.9, 1.1))))
        at += d + rng.uniform(0.02, 0.05)
    return trim_tail(lowpass(mix(at + 0.05, *parts), 6500))


@sound("Chalk_Write", "Chalk", 2)
def chalk_write(rng, i):
    """사장님이 한 줄을 쓰는 1.8 초 (EndingBeats 의 First–FirstDone, Second–SecondDone)."""
    parts, at = [], 0.0
    while at < 1.62:
        d = rng.uniform(0.06, 0.14)
        parts.append((at, rng.uniform(0.6, 1.0), stroke(rng, d, rng.uniform(0.85, 1.05))))
        at += d + rng.uniform(0.025, 0.08)
    return trim_tail(lowpass(mix(1.85, *parts), 6000))


@sound("Key", "Ending")
def key(rng, i):
    """새벽의 문: 열쇠 꾸러미가 짤랑이고, 돌아가고, 걸쇠가 풀린다."""
    parts = []
    for at, g in ((0.0, 0.5), (0.07, 0.7), (0.16, 0.45), (0.27, 0.6), (0.36, 0.3)):
        k = secs(0.22)
        ring = modal(k, [(f * rng.uniform(0.96, 1.04), rng.uniform(0.025, 0.06), a) for f, a in ((2450, 1.0), (3520, 0.7), (4830, 0.4))], rng, attack=0.001)
        parts.append((at, g * 0.5, unit(ring)))
    k = secs(0.2)
    turn = modal(k, [(520, 0.018, 1.0), (1240, 0.01, 0.8), (2100, 0.006, 0.4)], attack=0.001)
    bolt = modal(k, [(240, 0.035, 1.0), (560, 0.02, 0.8), (1310, 0.009, 0.5)], attack=0.001)
    parts += [(0.62, 0.6, unit(turn)), (0.86, 1.0, unit(bolt))]
    return trim_tail(mix(1.2, *parts))


@sound("Lamp_Cord", "Ending")
def lamp_cord(rng, i):
    """줄을 당기는 딸깍. 놓을 때 한 번 더 작게."""
    k = secs(0.1)
    snap = unit(modal(k, [(1320, 0.007, 1.0), (2540, 0.004, 0.6), (480, 0.02, 0.6)], attack=0.0007))
    return trim_tail(mix(0.42, (0, 1.0, snap), (0.035, 0.45, snap), (0.26, 0.3, snap)))


@sound("UI_Tap", "UI")
def ui_tap(rng, i):
    """단추: 초크로 나무를 톡."""
    n = secs(0.08)
    return trim_tail(modal(n, [(587.3, 0.018, 1.0), (1174.7, 0.009, 0.45), (2090, 0.004, 0.25)], attack=0.0015))


@sound("UI_Back", "UI")
def ui_back(rng, i):
    n = secs(0.1)
    return trim_tail(modal(n, [(440.0, 0.022, 1.0), (880.0, 0.01, 0.4), (1570, 0.004, 0.2)], attack=0.0015))


@sound("Jingle_Won", "News")
def jingle_won(rng, i):
    """이겼다: 도 파 라 도 — 레."""
    notes = ((0.0, 72), (0.15, 77), (0.3, 81), (0.45, 84), (0.75, 86))
    parts = [(at, 0.85, ins.marimba(m, 0.4, rng, 0.7)) for at, m in notes]
    parts += [(at, 0.22, ins.celesta(m, 0.4, rng, 0.8)) for at, m in notes[3:]]
    parts += [(0.0, 0.7, upright(41, 0.5, rng)), (0.45, 0.6, upright(36, 0.25, rng)), (0.75, 0.8, upright(41, 0.9, rng))]
    parts += [(0.75, 0.3, ins.epiano(m, 0.8, rng, 0.6)) for m in (65, 69, 74)]
    return trim_tail(mix(2.1, *parts))


@sound("Jingle_Lost", "News")
def jingle_lost(rng, i):
    """졌다: 라 솔 파 — 레. 놀리지 않고 어깨만 으쓱한다."""
    notes = ((0.0, 69), (0.22, 67), (0.44, 65), (0.78, 62))
    parts = [(at, 0.8, ins.marimba(m, 0.4, rng, 0.4)) for at, m in notes]
    parts += [(0.0, 0.7, upright(46, 0.4, rng)), (0.44, 0.7, upright(45, 0.3, rng)), (0.78, 0.85, upright(38, 0.9, rng))]
    parts += [(0.78, 0.25, ins.epiano(m, 0.8, rng, 0.5)) for m in (57, 60, 65)]
    return trim_tail(mix(2.0, *parts))


@sound("Jingle_Solved", "News")
def jingle_solved(rng, i):
    """한 수를 풀었다: 라 도 파."""
    parts = [(at, 0.85, ins.marimba(m, 0.35, rng, 0.7)) for at, m in ((0.0, 69), (0.12, 72), (0.24, 77))]
    parts += [(0.24, 0.25, ins.celesta(89, 0.4, rng, 0.6)), (0.24, 0.6, upright(41, 0.5, rng))]
    return trim_tail(mix(1.2, *parts))


@sound("Rain", "Room", loop=True)
def rain(rng, i):
    """2시와 3시의 창에 듣는 비. 먼 쏴 위에 창턱의 물방울. 8 초쯤의 고리."""
    n = secs(8.0) // HOP * HOP
    far = shaped_noise(n, rng, band(1500, 1.5), loop=True)
    near = shaped_noise(n, rng, band(3600, 0.8), loop=True)
    slow = 1 + 0.12 * np.sin(TAU * times(n) * 44100 / n * 2) + 0.08 * np.sin(TAU * times(n) * 44100 / n * 5 + 1)
    drops = np.zeros(n)
    for _ in range(64):
        x = bubble(float(np.exp(rng.uniform(np.log(700), np.log(1900)))), 0.05, rng.uniform(0.006, 0.014), 0.4) * rng.uniform(0.25, 1.0)
        np.add.at(drops, (int(rng.uniform(0, n)) + np.arange(len(x))) % n, x)
    return lowpass((unit(far) + 0.35 * unit(near)) * slow + 0.5 * unit(drops), 7000, loop=True)
