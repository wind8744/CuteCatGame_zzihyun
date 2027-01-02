"""당구대의 효과음 (허브 §13, §15): 공, 쿠션, 구멍, 고양이의 몸과 앞발, 겨누기. 표 SFX 에 담는다.

공은 진짜 당구공의 딱에서 시작한다: 닿아 있는 시간이 0.2–0.5 ms 인 눌림 하나와, 몇 ms 만에 죽는 높은 떨림. 세게 부딪힐수록 닿는 시간이 짧아 밝다.
거기서 8 kHz 위를 눕히고 천에 스며드는 짧은 꼬리를 달아 끝을 조금 둥글게 한다. 크기의 목표는 catalog.LEVEL 에 있다.
"""
import _path  # noqa: F401
import numpy as np

import instruments as ins
from catalog import LEVEL
from dsp import TAU, band, curve, decay, highpass, lowpass, mix, modal, path, secs, shaped_noise, smooth_curve, times, unit
from layers import pop, sound_table, thump, trim_tail, whoosh

SFX, _sound = sound_table()


def sound(name, group, count=1, loop=False):
    return _sound(name, group, LEVEL[name], count, loop)


def contact(n, width):
    """맞닿아 눌렸다 튕기는 힘. width 초 동안의 반쪽 사인을 한 번 미분한 모양이라 치우침이 없다."""
    k = max(8, secs(width))
    x = np.zeros(n)
    x[:k] = np.sin(TAU * np.arange(k) / k) * np.hanning(k + 1)[:k] ** 0.5
    return x


def click(rng, width, tone, tau, top, body, edge):
    """딱 하나. tone 은 떨림의 높이의 배수, tau 는 사라지는 시간의 배수, body 는 공 밑의 판이 받는 둔한 소리, edge 는 높은 떨림의 몫."""
    n = secs(0.12)
    modes = [(f * tone * rng.uniform(0.985, 1.015), t * tau, a) for f, t, a in
             ((2250, 0.0065, 0.75), (3380, 0.005, 0.8 * edge), (4920, 0.0036, 0.6 * edge), (6900, 0.0025, 0.4 * edge))]
    ball = modal(n, modes, attack=width * 0.5)
    felt = lowpass(highpass(rng.standard_normal(n), 500), 2400) * np.exp(-times(n) / 0.014) * 0.04
    slate = modal(n, [(310, 0.012, 1.0), (505, 0.008, 0.5)], attack=0.001) * body
    x = 0.75 * unit(contact(n, width)) + unit(ball) + felt + slate
    return trim_tail(lowpass(x, top, 2) * np.linspace(1, 0, n) ** 0.5)


@sound("Ball_Soft", "Ball", 4)
def ball_soft(rng, i):
    return click(rng, 0.00052, 0.86, 1.1, 5600, 0.16, 0.7)


@sound("Ball_Mid", "Ball", 4)
def ball_mid(rng, i):
    return click(rng, 0.00036, 0.96, 1.0, 7600, 0.12, 1.0)


@sound("Ball_Hard", "Ball", 4)
def ball_hard(rng, i):
    return click(rng, 0.00022, 1.06, 0.95, 10000, 0.12, 1.5)


@sound("Paw_Strike", "Table", 3)
def paw_strike(rng, i):
    """앞발이 흰 공을 민다: 말랑한 바닥이 닿는 톡. 딱은 게임이 공의 소리를 함께 낸다."""
    n = secs(0.16)
    pad = lowpass(rng.standard_normal(n), 1500) * decay(n, 0.012, 0.0012)
    return mix(0.16, (0, 0.8, unit(pad)), (0, 0.75, thump(0.12, 420, 190, 0.012, 0.022, 1.5)))


@sound("Cushion", "Table", 3)
def cushion(rng, i):
    """고무 쿠션의 둔한 퉁. 작은 스피커에서도 높이가 들리게 300 Hz 위의 배음을 남긴다."""
    n = secs(0.24)
    f = 128 * rng.uniform(0.96, 1.04)
    rail = modal(n, [(f, 0.05, 1.0), (f * 2.02, 0.034, 0.7), (f * 3.1, 0.026, 0.75), (f * 5.2, 0.015, 0.5)], attack=0.0022)
    rubber = lowpass(rng.standard_normal(n), 1300) * decay(n, 0.012, 0.0015)
    return trim_tail(unit(rail) + 0.5 * unit(rubber))


@sound("Belly", "Table", 3)
def belly(rng, i):
    """푹신한 배에 폭."""
    n = secs(0.26)
    t = times(n)
    air = shaped_noise(n, rng, band(path((0, 900), (0.05, 620), (0.26, 330)), 0.8)) * smooth_curve(n, (0, 0), (0.012, 1), (0.09, 0.35), (0.26, 0))
    dent = np.sin(TAU * np.cumsum(170 + 130 * np.exp(-t / 0.03)) / 44100) * decay(n, 0.045, 0.004)
    return trim_tail(unit(air) + 0.6 * dent + 0.25 * np.sin(TAU * 390 * t) * decay(n, 0.03, 0.004))


def rattles(rng, dur, hits, tone=1.0):
    """나무 테와 그물에 부딪는 달그락. hits = (초, 크기)."""
    parts = []
    for at, gain in hits:
        k = secs(0.09)
        knock = modal(k, [(f * tone * rng.uniform(0.96, 1.04), tau, a) for f, tau, a in
                          ((640, 0.018, 1.0), (1130, 0.012, 0.8), (1890, 0.007, 0.5), (2900, 0.004, 0.3))], attack=0.0008)
        parts.append((at * rng.uniform(0.94, 1.06), gain, unit(knock)))
    return mix(dur, *parts)


@sound("Rattle", "Pocket", 3)
def rattle(rng, i):
    """달그락: 테를 스치고 안쪽을 두 번 친다."""
    return rattles(rng, 0.34, ((0.0, 0.9), (0.055, 1.0), (0.13, 0.5), (0.18, 0.28)))


@sound("Roll_Down", "Pocket", 2)
def roll_down(rng, i):
    """나무 홈을 굴러 내려가 밑에서 멎는다. 알갱이가 점점 촘촘해졌다가 툭."""
    dur = 1.15
    n = secs(dur)
    t = times(n)
    turn = np.cumsum(curve(n, (0, 9), (0.85, 21), (dur, 21))) / 44100
    bumps = (0.55 + 0.45 * np.sin(TAU * turn)) ** 2
    e = smooth_curve(n, (0, 0), (0.12, 0.8), (0.6, 0.6), (0.9, 0.0))
    groove = shaped_noise(n, rng, band(path((0, 520), (0.9, 380), (dur, 380)), 0.75))
    wood = modal(secs(0.14), [(255, 0.03, 1.0), (430, 0.022, 0.8), (790, 0.012, 0.5)], attack=0.0012)
    return trim_tail(unit(groove * bumps * e) + mix(dur, (0.86, 0.6, unit(wood)), (0.98, 0.18, unit(wood))))


@sound("Tap", "Paw", 3)
def tap(rng, i):
    """툭. 이 게임의 심장이다: 정적 다음에 혼자 난다. 발바닥의 말랑함, 공이 밀리는 낮은 통, 나무 테의 짧은 울림."""
    n = secs(0.3)
    pad = lowpass(rng.standard_normal(n), 1100) * decay(n, 0.009, 0.0015)
    push = thump(0.24, 330, 148, 0.016, 0.05, 1.8)
    wood = modal(n, [(296, 0.045, 1.0), (468, 0.034, 0.85), (905, 0.015, 0.5)], attack=0.0015)
    return trim_tail(mix(0.3, (0, 0.55, unit(pad)), (0.002, 0.7, push), (0.001, 0.85, unit(wood))))


@sound("Brush", "Paw", 2)
def brush(rng, i):
    """허공을 두 번 젓다 천을 스친다. 두 번의 사이가 연출의 젓기(0.14 초)와 같다."""
    one = whoosh(rng, 0.13, ((0, 850), (0.06, 1600), (0.13, 1000)), 0.8)
    two = whoosh(rng, 0.13, ((0, 1000), (0.06, 1400), (0.13, 750)), 0.8)
    return mix(0.3, (0, 0.9, one), (0.14, 0.75, two))


@sound("Hop_Off", "Paw", 3)
def hop_off(rng, i):
    """사뿐: 구멍으로 쏙 내려가는 발."""
    n = secs(0.12)
    return mix(0.16, (0, 0.8, unit(lowpass(rng.standard_normal(n), 1600) * decay(n, 0.016, 0.004))), (0, 0.45, pop(rng, 420, 260, 0.11, 0.03)))


@sound("Hop_On", "Paw", 3)
def hop_on(rng, i):
    """폭: 다른 구멍에서 솟아 앉는다."""
    n = secs(0.2)
    fur = shaped_noise(n, rng, band(path((0, 700), (0.2, 420)), 0.9)) * smooth_curve(n, (0, 0), (0.015, 1), (0.08, 0.3), (0.2, 0))
    return trim_tail(mix(0.22, (0, 1.0, unit(fur)), (0.004, 0.55, pop(rng, 260, 385, 0.13, 0.035))))


@sound("Step", "Paw", 4)
def step(rng, i):
    """천이나 창턱을 딛는 발."""
    n = secs(0.07)
    return unit(lowpass(highpass(rng.standard_normal(n), 250), 1500) * decay(n, 0.01, 0.004)) + 0.4 * pop(rng, 330, 230, 0.07, 0.015)


@sound("Aim_Tick", "Aim", 2)
def aim_tick(rng, i):
    """선이 공의 한가운데를 지날 때의 아주 작은 똑."""
    n = secs(0.04)
    return modal(n, [(1180 + 60 * i, 0.007, 1.0), (2360, 0.003, 0.3)], attack=0.001) * np.linspace(1, 0, n)


@sound("Chalk_Rub", "Aim", 4)
def chalk_rub(rng, i):
    """앞발에 초크를 한 번 문지른다."""
    n = secs(0.11)
    grain = shaped_noise(n, rng, band(path((0, 3000 + 250 * i), (0.11, 3900 + 200 * i)), 0.6))
    flutter = 0.6 + 0.4 * np.sin(TAU * 62 * times(n) + rng.uniform(0, TAU))
    return unit(lowpass(grain, 6500) * flutter * smooth_curve(n, (0, 0), (0.03, 1), (0.06, 0.7), (0.11, 0)))


@sound("Catch", "News")
def catch(rng, i):
    """상대의 차례에 내 앞발이 먹었다: 짧은 두 음 (라, 레). 밤의 곡의 음이다."""
    return trim_tail(mix(1.0, (0, 0.8, ins.marimba(69, 0.2, rng, 0.6)), (0.11, 1.0, ins.marimba(74, 0.75, rng, 0.6)), (0.11, 0.25, ins.celesta(86, 0.4, rng, 0.5))))


@sound("Count_One", "Carom")
def count_one(rng, i):
    """옆 당구대가 쿠션을 센다: 레. 셋이 한 화음의 계단을 올라가고 종이 그 위의 레로 닫는다."""
    return count_note(rng, 74)


@sound("Count_Two", "Carom")
def count_two(rng, i):
    """파."""
    return count_note(rng, 77)


@sound("Count_Three", "Carom")
def count_three(rng, i):
    """라."""
    return count_note(rng, 81)


def count_note(rng, m):
    """말랑한 채로 친 나무 건반 하나. 쿠션의 퉁과 함께 나므로 그 위의 높이에서 난다."""
    return trim_tail(mix(1.2, (0, 1.0, ins.marimba(m, 0.3, rng, 0.8)), (0, 0.22, ins.celesta(m + 12, 0.2, rng, 0.35))))


@sound("Bell", "Carom")
def bell(rng, i):
    """득점의 종 하나 (레). 조용해진 곡의 자리에서 혼자 울린다. 계산대의 종처럼 짧게 치고 둥글게 남는다."""
    n = secs(1.5)
    f = ins.hz(86)
    ring = modal(n, [(f, 0.42, 1.0), (f * 1.0025, 0.4, 0.6), (f * 2.0, 0.2, 0.28), (f * 2.76, 0.12, 0.3), (f * 5.4, 0.03, 0.14), (f * 0.5, 0.3, 0.25)], attack=0.0012)
    return trim_tail(ring * np.linspace(1, 0, n) ** 0.5)


@sound("Paw_Drag", "Carom", 2)
def paw_drag(rng, i):
    """앞발이 공을 제 앞으로 끈다: 말랑한 바닥이 공을 누르고, 천이 쓸린다. 끄는 움직임이 0.1 초라 짧다."""
    n = secs(0.24)
    felt = shaped_noise(n, rng, band(path((0, 480), (0.1, 760 + 80 * i), (0.24, 430)), 0.6)) * smooth_curve(n, (0, 0), (0.03, 0.7), (0.1, 1), (0.24, 0))
    nubs = 0.72 + 0.28 * np.sin(TAU * (46 + 5 * i) * times(n))
    return trim_tail(mix(0.26, (0, 1.0, unit(felt * nubs)), (0, 0.5, thump(0.12, 260, 150, 0.014, 0.03, 1.5))))


@sound("Tip_Centre", "Carom")
def tip_centre(rng, i):
    """당점이 한가운데에 붙는 똑: 나무 홈에 딸깍 들어맞는다. 겨눔의 똑보다 낮고 둘로 겹친다."""
    k = secs(0.05)
    snap = unit(modal(k, [(760, 0.01, 1.0), (1540, 0.005, 0.4)], attack=0.0012) * np.linspace(1, 0, k))
    return trim_tail(mix(0.08, (0, 0.5, snap), (0.022, 1.0, snap)))
