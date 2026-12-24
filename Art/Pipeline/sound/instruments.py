"""악기들. 음 하나를 받아 소리 한 줄을 돌려준다.

냥막자 추천 색(장난감 브라스와 칩튠): horn, tuba, pulse, triangle, glock
냥막자 둘째 안(리코더와 멜로디언 학예회): recorder, melodica, toy_piano
마을(부드러운 소편성과 맑은 건반): kalimba, music_box, uke, epiano, soft_bass, flute, marimba, xylophone, celesta, soft_shaker
"""
import numpy as np

from dsp import (SR, TAU, band, curve, decay, harmonics, highpass, lowpass, modal, peak, secs, shaped_noise, times)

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


# ================================================================ 마을의 부드러운 악기 (CatVillage M10e)
# 사각파·톱니파를 쓰지 않는다. 배음을 위에서부터 깎아 작은 스피커에서도 지글거리지 않게 한다.

def _damp(n, dur, release):
    """dur 뒤에 release 동안 손으로 눌러 멈춘다 (뜯는 악기)."""
    t = times(n)
    return np.clip(1 - (t - dur) / release, 0, 1) ** 2


def kalimba(m, dur, rng, ring=1.0, bright=1.0, damp=None):
    """칼림바. 쇠 혀의 둘째 떨림(6.27 배)이 짧게 반짝이고 밑음이 오래 남는다. 엄지가 닿는 작은 톡이 앞에 있다."""
    f = hz(m) * 2 ** (rng.uniform(-3, 3) / 1200)
    tau = ring * float(np.clip(1.3 * (261.6 / f) ** 0.5, 0.3, 1.8))
    n = secs(min(tau * 3.0, 4.0) if damp is None else min(tau * 3.0, damp + 0.2))
    modes = [(f, tau, 1.0), (f * 2.0, tau * 0.25, 0.05)]
    for r, tr, a in ((6.27, 0.1, 0.2), (17.55, 0.035, 0.05)):
        if f * r < 11000:
            modes.append((f * r, tau * tr, a * bright))
    x = modal(n, modes, rng, attack=0.0015)
    k = secs(0.025)
    x[:k] += 0.06 * bright * lowpass(rng.standard_normal(k), 2600) * decay(k, 0.004, 0.0005)
    if damp is not None:
        x *= _damp(n, damp, 0.15)
    return 0.42 * x * np.linspace(1, 0, n) ** 0.3


def music_box(m, dur, rng, ring=1.0):
    """오르골. 칼림바보다 작고 높은 빗살이라 둘째 떨림이 더 밝고 짧다. 톱니바퀴가 튕기는 틱이 아주 작게 섞인다."""
    f = hz(m) * 2 ** (rng.uniform(-4, 4) / 1200)
    tau = ring * float(np.clip(0.9 * (523.3 / f) ** 0.6, 0.25, 1.4))
    n = secs(min(tau * 3.0, 3.5))
    modes = [(f, tau, 1.0), (f * 1.003, tau * 0.9, 0.25)]
    if f * 6.27 < 11000:
        modes.append((f * 6.27, tau * 0.12, 0.3))
    x = modal(n, modes, rng, attack=0.0008)
    k = secs(0.012)
    x[:k] += 0.05 * highpass(lowpass(rng.standard_normal(k), 7000), 2000) * decay(k, 0.0015, 0.0003)
    return 0.4 * x * np.linspace(1, 0, n) ** 0.3


def uke(m, dur, rng, vel=1.0, bright=1.0):
    """나일론 줄을 손끝으로 뜯는다. 배음마다 사라지는 시간이 달라 처음엔 밝고 곧 둥글어진다 (배음 더하기라 꺾임 소리가 없다)."""
    f0 = hz(m) * 2 ** (rng.uniform(-4, 4) / 1200)
    hold = max(dur, 0.08)
    n = secs(min(hold + 0.2, 2.4))
    t = times(n)
    p = 0.2 + rng.uniform(-0.03, 0.03)
    base = 0.85 * (330.0 / f0) ** 0.3
    out = np.zeros(n)
    k = 1
    while k * f0 < 6500 * bright and k <= 24:
        fk = k * f0 * np.sqrt(1 + 0.00012 * k * k)
        a = np.sin(np.pi * k * p) / k ** 1.5
        out += a * np.exp(-t / (base / (1 + 0.5 * (k - 1)))) * np.sin(TAU * fk * t + rng.uniform(0, TAU))
        k += 1
    out *= np.minimum(1, t / 0.0012) * _damp(n, hold, 0.09)
    return 0.34 * vel * peak(out, 260, 1.5, 0.5)


def epiano(m, dur, rng, bright=1.0):
    """FM 일렉트릭 피아노. 같은 높이의 변조기가 처음에만 세게 걸려 '덩' 하고 둥글어진다. 쇠막대의 짧은 '팅' 을 조금."""
    f = hz(m) * 2 ** (rng.uniform(-2, 2) / 1200)
    n = secs(dur + 0.45)
    t = times(n)
    env = np.minimum(1, t / 0.002) * np.exp(-t / (1.8 * (261.6 / f) ** 0.4)) * _damp(n, dur, 0.4)
    index = bright * (0.3 + 1.2 * np.exp(-t / 0.22))
    x = np.sin(TAU * f * t + index * np.sin(TAU * f * t))
    if f * 7 < 9000:
        x += 0.12 * bright * np.exp(-t / 0.025) * np.sin(TAU * f * 7 * t)
    return 0.3 * x * env


def soft_bass(m, dur, rng):
    """둥근 저음. 휴대폰이 밑음을 못 내도 둘째·셋째 배음이 높이를 들려준다. 손끝이 닿는 둔한 톡."""
    f = hz(m)
    n = secs(dur + 0.12)
    t = times(n)
    ph = TAU * f * t
    x = np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.16 * np.sin(3 * ph) + 0.05 * np.sin(4 * ph)
    env = np.minimum(1, t / 0.006) * (0.75 + 0.25 * np.exp(-t / 0.12)) * np.exp(-t / 1.6) * _damp(n, dur, 0.1)
    k = secs(0.02)
    x[:k] += 0.15 * lowpass(rng.standard_normal(k), 900) * decay(k, 0.004)
    return 0.42 * x * env


def flute(m, dur, rng):
    """피리 같은 관. 거의 사인에 숨이 조금 섞이고, 길게 불면 느린 떨림이 들어온다."""
    e = _hold(dur, 0.05, 0.1, 0.85, 0.06)
    n = len(e)
    t = times(n)
    f = _wobble(n, hz(m), 18, 0.03, 9, 5.0, 0.3, rng.uniform(-3, 3))
    table = {1: 1.0, 2: 0.16, 3: 0.06, 4: 0.02}
    x = harmonics(f, lambda k, fk: table.get(k, 0.0), 9000) * e
    breath = shaped_noise(n, rng, band(min(4500, 2.2 * hz(m)), 0.9)) * e * (0.03 + 0.12 * np.exp(-t / 0.04))
    return 0.42 * (x + breath)


def marimba(m, dur, rng, mallet=1.0):
    """마림바. 나무 건반의 둘째 떨림이 밑음의 네 배 근처에 있다. mallet 이 작을수록 말랑한 채."""
    f = hz(m) * 2 ** (rng.uniform(-3, 3) / 1200)
    tau = float(np.clip(0.55 * (261.6 / f) ** 0.6, 0.12, 0.9))
    n = secs(tau * 3.2)
    modes = [(f, tau, 1.0)]
    for r, tr, a in ((3.93, 0.28, 0.22), (9.2, 0.08, 0.05)):
        if f * r < 11000:
            modes.append((f * r, tau * tr, a * mallet))
    x = modal(n, modes, rng, attack=0.0012 + 0.002 * (1 - mallet))
    return 0.5 * x * np.linspace(1, 0, n) ** 0.4


def xylophone(m, dur, rng, mallet=1.0):
    """실로폰. 둘째 떨림을 셋째 배음에 맞춘 건반이라 맑게 짧다."""
    f = hz(m) * 2 ** (rng.uniform(-2, 2) / 1200)
    tau = float(np.clip(0.32 * (523.3 / f) ** 0.5, 0.08, 0.5))
    n = secs(tau * 3.4)
    modes = [(f, tau, 1.0)]
    for r, tr, a in ((3.0, 0.45, 0.3), (6.1, 0.15, 0.06)):
        if f * r < 11000:
            modes.append((f * r, tau * tr, a * mallet))
    x = modal(n, modes, rng, attack=0.0008)
    return 0.5 * x * np.linspace(1, 0, n) ** 0.4


def celesta(m, dur, rng, ring=1.0):
    """첼레스타. 펠트 망치가 쇠판을 쳐서 글로켄보다 둥글고, 윗떨림이 작다."""
    f = hz(m) * 2 ** (rng.uniform(-2, 2) / 1200)
    tau = ring * float(np.clip(0.8 * (523.3 / f) ** 0.4, 0.3, 1.4))
    n = secs(tau * 3.0)
    modes = [(f, tau, 1.0), (f * 2.0, tau * 0.3, 0.08)]
    if f * 4.0 < 11000:
        modes.append((f * 4.0, tau * 0.12, 0.1))
    x = modal(n, modes, rng, attack=0.0015)
    return 0.42 * x * np.linspace(1, 0, n) ** 0.4


def soft_shaker(rng, vel=1.0):
    """모래 셰이커. 9 kHz 위를 깎고 첫머리를 4 ms 로 눕혀 칙이 아니라 사락으로 들린다."""
    n = secs(0.09)
    t = times(n)
    x = lowpass(highpass(rng.standard_normal(n), 2400), 8500)
    return vel * 0.3 * x * np.minimum(1, t / 0.004) * np.exp(-t / 0.028)


# ---------------------------------------------------------------- 마을의 계절 곡에 더한 악기 (CatVillage M10e S7)

def clarinet(m, dur, rng, bright=1.0):
    """클라리넷 같은 관 (가을, 저녁). 관이 한쪽만 열려 홀수 배음이 크고 짝수 배음이 작다. 숨이 아주 조금, 길게 불면 느린 떨림."""
    e = _hold(dur, 0.045, 0.12, 0.85, 0.07)
    n = len(e)
    t = times(n)
    f = _wobble(n, hz(m), 12, 0.03, 7, 4.8, 0.35, rng.uniform(-3, 3))

    def amps(k, fk):
        return (1.0 if k % 2 else 0.12) * k ** -1.1 * np.exp(-fk / (2400 * bright)) * e ** (1 + 0.15 * (k - 1))
    x = harmonics(f, amps, 7000)
    breath = shaped_noise(n, rng, band(min(3500, 2.5 * hz(m)), 0.8)) * e * (0.02 + 0.08 * np.exp(-t / 0.05))
    return 0.36 * (x + breath)


def warm_pad(m, dur, rng, attack=0.35, release=0.9, bright=1.0):
    """부드러운 패드 (겨울, 비). 배음을 1.2 kHz 위에서 깎은 줄 소리 둘을 조금 어긋나게 겹쳐 천천히 숨 쉬게 한다."""
    n = secs(dur + release)
    t = times(n)
    env = curve(n, (0, 0), (attack, 1), (max(dur, attack + 0.01), 0.9), (dur + release, 0)) ** 1.5
    out = np.zeros(n)
    for detune in (-6, 7):
        f = hz(m) * 2 ** ((detune + rng.uniform(-2, 2)) / 1200) * (1 + 0.0015 * np.sin(TAU * 0.3 * t + rng.uniform(0, TAU)))
        out += harmonics(f, lambda k, fk: k ** -1.0 * np.exp(-fk / (1200 * bright)), 5000)
    return 0.16 * out * env


def bowed(m, dur, rng):
    """낮은 활 줄 (저녁의 첼로 같은 소리). 활이 줄을 당겨 배음이 고루 있고, 몸통이 300 Hz·1 kHz 근처를 울린다. 늦게 떨린다."""
    e = _hold(dur, 0.09, 0.18, 0.85, 0.1)
    n = len(e)
    t = times(n)
    f = _wobble(n, hz(m), 15, 0.05, 11, 5.2, 0.35, rng.uniform(-3, 3))

    def amps(k, fk):
        body = 1 + 0.8 * np.exp(-0.5 * (np.log2(fk / 300) / 0.5) ** 2) + 0.5 * np.exp(-0.5 * (np.log2(fk / 1000) / 0.4) ** 2)
        return k ** -1.0 * body * np.exp(-fk / 2600) * e ** (1 + 0.1 * (k - 1))
    x = harmonics(f, amps, 6000)
    rosin = shaped_noise(n, rng, band(1800, 1.0)) * e * 0.015
    return 0.22 * (x + rosin)


def hand_drum(rng, f=190.0, vel=1.0, slap=False):
    """손 북 (여름, 축제). 가죽의 떨림 넷 (원형 막의 비율) 과 손바닥이 닿는 둔한 소리. slap 은 가장자리를 쳐 높은 떨림이 크다."""
    n = secs(0.35)
    t = times(n)
    hi = 0.9 if slap else 0.35
    x = modal(n, [(f, 0.11, 1.0), (f * 1.59, 0.06, 0.5 * hi + 0.2), (f * 2.14, 0.04, 0.4 * hi), (f * 2.65, 0.03, 0.3 * hi)], rng, attack=0.0015)
    k = secs(0.03)
    x[:k] += (0.5 if slap else 0.25) * lowpass(rng.standard_normal(k), 2400 if slap else 1200) * decay(k, 0.006, 0.001)
    return vel * 0.5 * x * np.linspace(1, 0, n) ** 0.5


def sleigh(rng, vel=1.0):
    """작은 방울 묶음 (겨울). 구슬 든 방울 대여섯이 조금씩 어긋나 울린다. 8 kHz 위를 깎아 지글거리지 않는다."""
    n = secs(0.4)
    out = np.zeros(n)
    for _ in range(6):
        i = secs(rng.uniform(0, 0.025))
        f = rng.uniform(2600, 5200)
        out[i:] += modal(n - i, [(f, rng.uniform(0.05, 0.12), 1.0), (f * 1.48, 0.04, 0.3)], rng, attack=0.001) * rng.uniform(0.4, 1.0)
    return vel * 0.16 * lowpass(out, 7000) * np.linspace(1, 0, n) ** 0.7


def soft_tambourine(rng, vel=1.0):
    """부드러운 탬버린 (축제). 쇠 방울의 짧은 쨍과 가죽의 툭. 7.5 kHz 위를 깎는다."""
    n = secs(0.18)
    t = times(n)
    j = modal(n, [(f, rng.uniform(0.02, 0.06), 0.12) for f in rng.uniform(3500, 7000, 10)], rng, attack=0.001)
    skin = lowpass(rng.standard_normal(n), 1500) * np.exp(-t / 0.01) * 0.2
    return vel * lowpass(0.7 * j + skin, 7500) * np.minimum(1, t / 0.002)


def brush(rng, vel=1.0, dur=0.22):
    """솔 북 (가을). 솔이 가죽을 쓸어 사아 하고 지나간다. 첫머리가 눕고 6 kHz 위가 없다."""
    n = secs(dur)
    t = times(n)
    x = lowpass(highpass(rng.standard_normal(n), 900), 6000)
    env = np.minimum(1, t / 0.012) * np.exp(-t / (dur * 0.35))
    return vel * 0.22 * x * env
