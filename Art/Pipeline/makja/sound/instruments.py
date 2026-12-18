"""장난감 악기들. 음 하나를 받아 소리 한 줄을 돌려준다.

추천 색(장난감 브라스와 칩튠): horn, tuba, pulse, triangle, glock
둘째 안(리코더와 멜로디언 학예회): recorder, melodica, toy_piano
"""
import numpy as np

from dsp import (SR, TAU, band, curve, decay, harmonics, highpass, lowpass, modal, secs, shaped_noise, times)

NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):
    """"Bb4" → 70."""
    n = NAMES[name[0]]
    i = 1
    while name[i] in "#b":
        n += 1 if name[i] == "#" else -1
        i += 1
    return n + 12 * (int(name[i:]) + 1)


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def _hold(dur, attack, release, sustain=0.8, settle=0.08):
    """길이 dur 동안 부르고 release 동안 놓는다."""
    n = secs(dur + release)
    return curve(n, (0, 0), (attack, 1), (attack + settle, sustain), (max(dur, attack + settle + 0.001), sustain * 0.9),
                 (max(dur, attack + settle + 0.001) + release * 0.35, sustain * 0.25), (dur + release, 0))


def _wobble(n, f, scoop_cents=0.0, scoop_tau=0.02, vib_cents=0.0, vib_hz=5.5, vib_from=0.2, cents=0.0):
    t = times(n)
    c = cents - scoop_cents * np.exp(-t / scoop_tau)
    c = c + vib_cents * np.clip((t - vib_from) / 0.15, 0, 1) * np.sin(TAU * vib_hz * t)
    return f * 2 ** (c / 1200)


def horn(m, dur, rng, bright=1.0):
    """플라스틱 나팔. 세게 부는 순간 윗배음이 늦게 따라 올라오고, 1.4 kHz 근처가 코맹맹이로 울린다."""
    e = _hold(dur, 0.016, 0.07)
    n = len(e)
    out = np.zeros(n)
    for detune in (-5, 6):
        f = _wobble(n, hz(m), 70, 0.018, 14, 5.6, 0.22, detune + rng.uniform(-2, 2))

        def amps(k, fk):
            bell = 1 + 1.7 * np.exp(-0.5 * (np.log2(fk / 1400) / 0.55) ** 2)
            return k ** -1.05 * bell * e ** (1 + (0.32 / bright) * (k - 1))
        out += harmonics(f, amps, 9000)
    return 0.19 * out


def tuba(m, dur, rng):
    """장난감 튜바. 휴대폰 스피커가 못 내는 밑음 대신 200–900 Hz 의 배음이 들리게 한다."""
    e = _hold(dur, 0.014, 0.06, 0.7)
    f = _wobble(len(e), hz(m), 90, 0.02, cents=rng.uniform(-3, 3))

    def amps(k, fk):
        return k ** -0.75 * np.exp(-fk / 900) * 1.6 * e ** (1 + 0.22 * (k - 1))
    return 0.42 * harmonics(f, amps, 4500)


def pulse(m, dur, rng, duty=0.25, tau=0.35, vib=0.0):
    """게임기 사각파."""
    n = secs(dur + 0.02)
    e = np.exp(-times(n) / tau) * curve(n, (0, 0), (0.002, 1), (dur, 1), (dur + 0.02, 0))
    f = _wobble(n, hz(m), vib_cents=vib, vib_hz=6.0, vib_from=0.16)
    return 1.05 * e * harmonics(f, lambda k, fk: (2 / (k * np.pi)) * np.sin(np.pi * k * duty) * np.exp(-fk / 6500), 11000)


def triangle(m, dur, rng):
    n = secs(dur + 0.015)
    e = curve(n, (0, 0), (0.003, 1), (dur, 0.85), (dur + 0.015, 0))
    f = _wobble(n, hz(m), -500, 0.008)
    return 0.6 * e * harmonics(f, lambda k, fk: (k % 2) * k ** -1.6 * (-1) ** (k // 2), 6000)


def glock(m, dur, rng, ring=0.55):
    f = hz(m)
    n = secs(ring * 2.6)
    x = modal(n, [(f, ring, 1), (f * 2.756, ring * 0.4, 0.45), (f * 5.404, ring * 0.14, 0.25)], attack=0.0008)
    return 0.42 * x * np.linspace(1, 0, n) ** 0.5


def toy_piano(m, dur, rng):
    f = hz(m) * 2 ** (rng.uniform(-9, 9) / 1200)
    n = secs(0.9)
    x = modal(n, [(f, 0.28, 1), (f * 2.01, 0.2, 0.35), (f * 3.9, 0.07, 0.4), (f * 7.3, 0.03, 0.25), (f * 1.004, 0.3, 0.5)])
    return 0.34 * x * np.linspace(1, 0, n)


def recorder(m, dur, rng):
    """초등학교 리코더. 첫 숨이 세서 음이 살짝 치솟고, 사람마다 조금씩 음이 어긋난다."""
    e = _hold(dur, 0.03, 0.05, 0.85, 0.05)
    n = len(e)
    t = times(n)
    f = _wobble(n, hz(m), 45, 0.03, 9, 4.8, 0.25, rng.uniform(-16, 12)) * 2 ** (20 * np.exp(-((t - 0.05) / 0.02) ** 2) / 1200)
    table = {1: 1.0, 2: 0.10, 3: 0.22, 4: 0.05, 5: 0.06, 6: 0.02, 7: 0.015}
    x = harmonics(f, lambda k, fk: table.get(k, 0.0), 12000) * e
    breath = shaped_noise(n, rng, band(min(5200, 2.5 * hz(m)), 0.7)) * e * (0.035 + 0.16 * np.exp(-t / 0.03))
    return 0.5 * (x + breath)


def melodica(m, dur, rng):
    """멜로디언. 얇은 떨림판 소리와 불어 넣는 숨의 출렁임."""
    e = _hold(dur, 0.035, 0.05, 0.9, 0.05)
    n = len(e)
    e = e * (1 + 0.08 * np.sin(TAU * 4.3 * times(n) + rng.uniform(0, TAU)))
    out = np.zeros(n)
    for detune in (-4, 5):
        f = _wobble(n, hz(m), 25, 0.03, cents=detune + rng.uniform(-8, 8))
        out += harmonics(f, lambda k, fk: k ** -0.8 * (1 if k % 2 else 0.6) * np.exp(-fk / 3800), 9000)
    return 0.17 * out * e


# ---------------------------------------------------------------- 북과 쇠

def kick(rng, size=1.0):
    n = secs(0.2)
    t = times(n)
    x = np.sin(TAU * np.cumsum(62 + 210 * np.exp(-t / 0.018)) / SR)
    click = lowpass(rng.standard_normal(n), 3000) * np.exp(-t / 0.004)
    return size * (0.9 * np.tanh(2.2 * x) * np.exp(-t / 0.06) + 0.25 * click)


def snare(rng, vel=1.0, tau=0.055):
    n = secs(0.2)
    t = times(n)
    wires = highpass(rng.standard_normal(n), 1500) * np.exp(-t / tau)
    skin = modal(n, [(196, 0.035, 0.8), (331, 0.025, 0.6)])
    return vel * (0.46 * wires + 0.62 * skin) * np.minimum(1, t / 0.0006)


def shaker(rng, vel=1.0, tau=0.022):
    n = secs(0.09)
    t = times(n)
    return vel * 0.36 * highpass(rng.standard_normal(n), 5500) * np.exp(-t / tau) * np.minimum(1, t / 0.003)


def cymbal(rng, tau=0.5):
    """과자 깡통 뚜껑 같은 작은 심벌."""
    n = secs(tau * 3)
    t = times(n)
    tin = modal(n, [(f, tau * rng.uniform(0.3, 0.9), 0.14) for f in rng.uniform(2200, 8200, 22)], rng)
    return (0.22 * highpass(rng.standard_normal(n), 4200) * np.exp(-t / (tau * 0.6)) + 0.5 * tin) * np.linspace(1, 0, n)


def woodblock(rng, f=880.0, vel=1.0):
    n = secs(0.09)
    return vel * 0.6 * modal(n, [(f, 0.018, 1), (f * 1.53, 0.012, 0.5), (f * 2.7, 0.006, 0.3)])


def timpani(m, rng, vel=1.0):
    n = secs(0.7)
    t = times(n)
    f = hz(m) * (1 + 0.03 * np.exp(-t / 0.03))
    x = sum(a * np.exp(-t / d) * np.sin(TAU * np.cumsum(f * r) / SR)
            for r, d, a in ((1, 0.22, 1), (1.5, 0.16, 0.7), (1.99, 0.12, 0.5), (2.9, 0.05, 0.3)))
    return vel * 0.5 * x * np.linspace(1, 0, n)


def tambourine(rng, vel=1.0):
    n = secs(0.2)
    t = times(n)
    j = modal(n, [(f, rng.uniform(0.02, 0.07), 0.12) for f in rng.uniform(4500, 10500, 18)], rng)
    return vel * (0.14 * highpass(rng.standard_normal(n), 6000) * np.exp(-t / 0.03) + 0.7 * j)


def clap(rng, vel=1.0):
    """여럿이 치는 손뼉. 조금씩 어긋난다."""
    n = secs(0.16)
    out = np.zeros(n)
    for _ in range(5):
        i = int(rng.uniform(0, 0.022) * SR)
        out[i:] += lowpass(highpass(rng.standard_normal(n - i), 800), 3800) * decay(n - i, rng.uniform(0.008, 0.02))
    return vel * 0.28 * out


def triangle_bell(rng, vel=1.0):
    n = secs(1.0)
    return vel * 0.2 * modal(n, [(3120, 0.4, 1), (5230, 0.3, 0.7), (7680, 0.2, 0.5)]) * np.linspace(1, 0, n)
