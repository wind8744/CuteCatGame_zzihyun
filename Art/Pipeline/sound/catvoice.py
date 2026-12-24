"""고양이 목소리의 성대 모델. 성대(배음) 하나를 입 모양(포먼트)이 거른다. "야옹" 은 이 → 아 → 오 → 응 으로 입이 움직이는 소리다.

모찌는 낮고 느리게, 나비는 높고 짧게, 까미는 가운데 높이로 짧고 무심하게, 주인공은 치우치지 않게 (Docs/cat-roster.md).
고양이는 공통 자산이라 모든 게임이 이 표와 함수를 그대로 쓴다. 같은 이름(씨앗)으로 만들면 같은 바이트가 나온다.
종류 함수는 (난수, 몇째, 고양이 표) 를 받는다.
"""
import numpy as np

from dsp import (SR, TAU, harmonics, highpass, lowpass, secs, shaped_noise, smooth_curve, times, unit)

# 입 모양: 공명 넷의 자리(Hz). 사람 어른의 값이고 고양이마다 size 를 곱해 작은 입으로 만든다.
MOUTH = {"m": (270, 1050, 2200, 3300), "i": (320, 2250, 2950, 3700), "e": (520, 1850, 2550, 3600), "a": (860, 1400, 2600, 3600),
         "o": (500, 880, 2500, 3500), "u": (340, 760, 2350, 3400)}
OPEN = {"m": 0.22, "i": 0.6, "e": 0.85, "a": 1.0, "o": 0.75, "u": 0.45}
WIDTH = (90, 130, 190, 260)

#            높이, 입 크기 배수, 길이 배수, 숨, 거칠기
CATS = {
    "Mochi": dict(f=330, size=1.12, slow=1.55, breath=0.05, rough=0.012, soft=1.25),
    "Nabi": dict(f=800, size=1.62, slow=0.66, breath=0.04, rough=0.006, soft=0.95),
    "Kkami": dict(f=510, size=1.32, slow=0.92, breath=0.07, rough=0.008, soft=1.15),
    "Hero": dict(f=600, size=1.42, slow=1.0, breath=0.05, rough=0.008, soft=1.05),
}


def _resonance(f, formants, size):
    """공명 넷을 줄줄이 지난 크기. f 와 formants 는 서로 펼쳐지는 모양."""
    out = 1.0
    for fc, bw in zip(formants, WIDTH):
        bw = bw * size * 1.25
        out = out * fc * fc / np.sqrt((fc * fc - f * f) ** 2 + (f * bw) ** 2)
    return out


def voice(rng, dur, pitch, mouth, loud, cat, trill=0.0, trill_hz=26.0, breath=1.0, rough=1.0, vib=0.0):
    """pitch: (초, 높이 배수) / mouth: (초, 입 모양) / loud: (초, 크기)"""
    n = secs(dur)
    t = times(n)
    contour = smooth_curve(n, *[(a, np.log(b)) for a, b in pitch])
    # range: 높이 굴곡을 줄이는 배수 (마을 판). 없으면 냥막자와 같은 계산 그대로다
    f0 = cat["f"] * np.exp(cat["range"] * contour if "range" in cat else contour)
    wander = np.interp(t, np.linspace(0, dur, int(dur * 45) + 3), rng.standard_normal(int(dur * 45) + 3))
    f0 = f0 * (1 + cat["rough"] * rough * wander) * (1 + vib * np.sin(TAU * 6.2 * t))
    formants = [cat["size"] * np.exp(smooth_curve(n, *[(a, np.log(MOUTH[v][k])) for a, v in mouth])) for k in range(4)]
    opening = smooth_curve(n, *[(a, OPEN[v]) for a, v in mouth])
    e = smooth_curve(n, *loud)
    tilt = 0.15 + 0.45 * cat["soft"]
    # 크게 울수록 윗배음이 산다. 끝의 항은 입술에서 퍼질 때 높은 쪽이 사는 것 (없으면 피리처럼 들린다)
    x = harmonics(f0, lambda k, fk: k ** -(tilt + 0.7 * (1 - e)) * _resonance(fk, formants, cat["size"])
                  * np.sqrt(1 + (fk / 1500) ** 2), 11000)
    if trill:
        x = x * (1 - trill * (0.5 + 0.5 * np.cos(TAU * trill_hz * t)) ** 1.5)

    def mask(tc, f):
        fs = [np.interp(tc, t, g)[:, None] for g in formants]
        return np.minimum(_resonance(np.maximum(f, 50)[None, :], fs, cat["size"]), 30) * (f[None, :] / 2500) ** 0.5
    air = shaped_noise(n, rng, mask, 512)
    return (unit(x * opening * e) + cat["breath"] * breath * unit(air * e)) * 1.0


def meow(rng, i, cat):
    """변형 셋: 보통, 묻듯이 끝이 올라가는 것, 짧은 대답."""
    s = cat["slow"]
    k = rng.uniform(0.97, 1.03)
    if i == 0:
        d = 0.62 * s
        return voice(rng, d, ((0, 0.82 * k), (d * 0.28, 1.12 * k), (d * 0.6, 1.0 * k), (d, 0.72 * k)),
                     ((0, "m"), (d * 0.12, "i"), (d * 0.38, "a"), (d * 0.72, "o"), (d, "m")), ((0, 0), (d * 0.14, 0.7), (d * 0.4, 1), (d * 0.75, 0.6), (d, 0)), cat, vib=0.008)
    if i == 1:
        d = 0.56 * s
        return voice(rng, d, ((0, 0.9 * k), (d * 0.35, 0.96 * k), (d * 0.6, 1.02 * k), (d, 1.34 * k)),
                     ((0, "m"), (d * 0.15, "e"), (d * 0.45, "a"), (d * 0.85, "e"), (d, "i")), ((0, 0), (d * 0.15, 0.7), (d * 0.55, 1), (d * 0.85, 0.6), (d, 0)), cat)
    d = 0.36 * s
    return voice(rng, d, ((0, 1.02 * k), (d * 0.25, 1.16 * k), (d, 0.8 * k)),
                 ((0, "i"), (d * 0.35, "a"), (d, "o")), ((0, 0), (d * 0.12, 1), (d * 0.5, 0.8), (d, 0)), cat)


def hiss(rng, i, cat):
    """하악. 목 긁는 첫머리 뒤로 바람이 샌다."""
    d = 0.5 * (0.75 + 0.35 * cat["slow"])
    n = secs(d)
    t = times(n)
    s = cat["size"]

    def mask(tc, f):
        f = np.maximum(f, 50)[None, :]
        a = np.exp(-0.5 * (np.log2(f / (2500 * s)) / 0.28) ** 2)
        b = np.exp(-0.5 * (np.log2(f / (4700 * s)) / 0.4) ** 2)
        return a * np.interp(tc, (0, d * 0.2, d), (1.3, 0.8, 0.5))[:, None] + 0.8 * b
    air = shaped_noise(n, rng, mask, 256)
    crackle = 1 - 0.45 * np.exp(-t / 0.12) * (0.5 + 0.5 * np.sin(TAU * 62 * t))
    return air * crackle * smooth_curve(n, (0, 0), (0.035, 1), (d * 0.55, 0.75), (d, 0))


def purr(rng, i, cat):
    """고롱고롱. 들숨과 날숨 한 번씩, 1 초쯤의 고리. 초당 스물 몇 번의 떨림이 작은 스피커에서도 들리도록 200–1400 Hz 로 낸다."""
    n = 128 * (330 if cat["slow"] < 1.2 else 430)
    t = times(n)
    beats = round(n / SR * (24 if cat["slow"] > 1.2 else 29 if cat["size"] > 1.5 else 26))
    out = np.zeros(n)
    m = secs(0.05)
    tt = times(m)
    for k in range(beats):
        half = k / beats
        inhale = half >= 0.5
        e = 0.35 + 0.65 * np.sin(np.pi * ((half * 2) % 1)) ** 0.7
        f = cat["size"] * (330 if inhale else 260)
        knock = np.sin(TAU * f * tt) * np.exp(-tt / 0.008) + 0.6 * np.sin(TAU * f * 2.4 * tt) * np.exp(-tt / 0.005)
        fuzz = lowpass(highpass(rng.standard_normal(m), 250), 1500 * cat["size"]) * np.exp(-tt / 0.01) * 0.7
        idx = (int((k + rng.uniform(-0.06, 0.06)) * n / beats) + np.arange(m)) % n
        np.add.at(out, idx, (knock + fuzz) * e * (0.7 if inhale else 1.0) * np.minimum(1, tt / 0.001) * np.linspace(1, 0, m))
    return out


def startle(rng, i, cat):
    """놀람. 냐! (둘째는 더 짧은 낫!, 셋째는 끝이 들리는 냐앗?)"""
    d = (0.24, 0.18, 0.29)[i] * (0.7 + 0.3 * cat["slow"])
    shape = (((0, 1.1), (d * 0.3, 1.9), (d * 0.7, 1.75), (d, 1.2)), ((0, 1.25), (d * 0.35, 1.7), (d, 1.1)), ((0, 1.0), (d * 0.25, 1.65), (d * 0.6, 1.5), (d, 1.85)))[i]
    return voice(rng, d, shape, ((0, "i"), (d * 0.3, "a"), (d, "e")),
                 ((0, 0), (0.012, 1), (d * 0.6, 0.85), (d, 0)), cat, breath=1.6, rough=1.5)


def fling(rng, i, cat):
    """날아감. 냐아아아— 하고 흔들리며 멀어진다. 아프게가 아니라 우습게: 높이는 크게 출렁이고 음량은 잦아든다."""
    d = (0.95, 0.82)[i] * (0.65 + 0.35 * cat["slow"])
    shape = (((0, 1.05), (d * 0.15, 1.75), (d * 0.45, 1.5), (d, 0.72)), ((0, 1.3), (d * 0.1, 1.55), (d * 0.35, 1.85), (d, 0.85)))[i]
    x = voice(rng, d, shape, ((0, "i"), (d * 0.12, "a"), (d * 0.7, "a"), (d, "u")),
              ((0, 0), (0.02, 1), (d * 0.35, 0.95), (d, 0)), cat, vib=0.055, rough=1.4)
    far = lowpass(x, 1700)
    w = np.linspace(0, 1, len(x)) ** 1.2
    return x * (1 - w) + far * w


def effort(rng, i, cat):
    """힘줌. 밀칠 때의 짧은 냣 (셋)."""
    d = (0.15, 0.19, 0.17)[i] * (0.75 + 0.25 * cat["slow"])
    k = (1.0, 0.9, 1.12)[i]
    return voice(rng, d, ((0, 0.85 * k), (d * 0.35, 1.15 * k), (d, 0.78 * k)), ((0, "e"), (d * 0.4, "a"), (d, "e")),
                 ((0, 0), (0.01, 1), (d * 0.5, 0.8), (d, 0)), cat, breath=2.2, rough=2.0)


def happy(rng, i, cat):
    """기쁨. 목을 굴리는 부르릉 뒤에 냐앙. 둘째는 냐앙이 두 번 올라간다."""
    if i == 1:
        a = 0.16 * (0.7 + 0.3 * cat["slow"])
        d = a + 0.42 * cat["slow"]
        m = a + (d - a) * 0.45
        return voice(rng, d, ((0, 0.8), (a, 1.0), (a + (m - a) * 0.5, 1.25), (m, 1.05), (m + (d - m) * 0.5, 1.5), (d, 1.4)),
                     ((0, "m"), (a, "e"), (a + (m - a) * 0.5, "a"), (m, "e"), (m + (d - m) * 0.5, "a"), (d, "i")),
                     ((0, 0), (0.03, 0.75), (a + (m - a) * 0.5, 1), (m, 0.45), (m + (d - m) * 0.5, 1), (d, 0)), cat) * _roll(d, a)
    a = 0.24 * (0.7 + 0.3 * cat["slow"])
    d = a + 0.3 * cat["slow"]
    return voice(rng, d, ((0, 0.72), (a, 1.0), (a + (d - a) * 0.4, 1.35), (d, 1.22)), ((0, "m"), (a, "e"), (a + (d - a) * 0.5, "a"), (d, "i")),
                 ((0, 0), (0.03, 0.75), (a, 0.8), (a + (d - a) * 0.4, 1), (d, 0)), cat, trill=0.0) * _roll(d, a)


def _roll(d, until):
    """처음 until 초 동안만 목이 떨린다."""
    t = times(secs(d))
    depth = 0.75 * np.clip((until - t) / 0.04, 0, 1)
    return 1 - depth * (0.5 + 0.5 * np.cos(TAU * 27 * t)) ** 1.5


def sad(rng, i, cat):
    """시무룩. 입을 작게 열고 내려앉는 우웅. 둘째는 한숨처럼 바로 내려앉는다."""
    d = (0.7, 0.58)[i] * (0.6 + 0.4 * cat["slow"])
    shape = (((0, 0.98), (d * 0.2, 1.04), (d * 0.6, 0.82), (d, 0.62)), ((0, 1.1), (d * 0.25, 1.0), (d, 0.66)))[i]
    return voice(rng, d, shape, ((0, "m"), (d * 0.3, "o"), (d * 0.7, "u"), (d, "m")),
                 ((0, 0), (d * 0.2, 0.9), (d * 0.5, 0.7), (d, 0)), cat, vib=0.018, breath=1.5)


# ---------------------------------------------------------------- 마을에서 더한 종류 (CatVillage M10e)

def trill(rng, i, cat):
    """브릅. 입을 거의 다문 채 목을 굴리며 올라가는 짧은 인사 (므르릅). 둘째는 묻듯이 끝이 더 들린다."""
    d = (0.3, 0.34)[i] * (0.75 + 0.25 * cat["slow"])
    k = rng.uniform(0.97, 1.03)
    shape = (((0, 0.88 * k), (d * 0.45, 1.12 * k), (d * 0.8, 1.2 * k), (d, 1.1 * k)),
             ((0, 0.9 * k), (d * 0.35, 1.02 * k), (d * 0.75, 1.3 * k), (d, 1.38 * k)))[i]
    return voice(rng, d, shape, ((0, "m"), (d * 0.4, "u"), (d * 0.8, "e"), (d, "m")),
                 ((0, 0), (d * 0.12, 0.85), (d * 0.6, 1), (d, 0)), cat, trill=0.7, trill_hz=27.0, breath=0.7)


def yawn(rng, i, cat):
    """하품. 입을 크게 벌리며 높은 곳에서 길게 내려오고, 끝에 입을 다물며 작게 냠."""
    d = 1.05 * (0.7 + 0.3 * cat["slow"])
    a = d * 0.78
    x = voice(rng, a, ((0, 1.25), (a * 0.2, 1.45), (a * 0.7, 0.95), (a, 0.72)),
              ((0, "e"), (a * 0.2, "a"), (a * 0.75, "a"), (a, "o")),
              ((0, 0), (a * 0.18, 0.75), (a * 0.5, 0.55), (a, 0.08)), cat, breath=3.0, rough=0.6, vib=0.01)
    b = d - a
    y = voice(rng, b, ((0, 0.95), (b * 0.5, 1.15), (b, 1.0)), ((0, "o"), (b * 0.5, "u"), (b, "m")),
              ((0, 0), (b * 0.35, 0.5), (b, 0)), cat, breath=0.6)
    return np.concatenate([x, 0.6 * y])
