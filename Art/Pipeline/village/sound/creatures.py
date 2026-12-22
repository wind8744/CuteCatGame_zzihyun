"""동물과 펫의 목소리, 바닥별 걸음 (M10e S5, 설계 §2.6 의 표와 §2.5 의 걸음 줄).

  닭 꼬꼬 ×3, 소 음메 ×2          공통 성대 (catvoice.voice) 에 부리와 큰 입을 물린 것
  참새·다람쥐·수달 (마리마다 5)    기쁨 ×2, 조름, 삐침, "흥". 새의 미끄럼 (ambience.glide), 빠른 딸깍, 작은 성대
  걸음 다섯 바닥 ×4               풀, 흙, 나무, 눈, 모랫길. 젤리 발바닥이라 톡이 아니라 폭

생물의 말은 사람의 말투를 흉내 낸다: 기쁨은 올라가고, 조름은 끝을 길게 들고, 삐침은 내려앉고, "흥" 은 짧은 콧바람이다.
음이 있는 소리지만 새와 짐승의 미끄러지는 높이라 음계 검사는 받지 않는다 (낸 음을 적지 않는다).
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from functools import partial

import numpy as np

from ambience import glide
from catvoice import voice
from dsp import band, harmonics, highpass, lowpass, path, secs, shaped_noise, smooth_curve, times, unit
from layers import rustle, soil, thump, wood
from sfx import ease, fit, moment

CREATURES = {}
creature = partial(moment, colors="C", table=CREATURES)

# 성대 표 (catvoice.CATS 와 같은 칸)
CHICKEN = dict(f=430, size=1.5, slow=1.0, breath=0.10, rough=0.03, soft=0.7)
COW = dict(f=172, size=0.92, slow=1.0, breath=0.04, rough=0.010, soft=0.8)
SQUIRREL = dict(f=1050, size=1.95, slow=1.0, breath=0.05, rough=0.012, soft=1.0)
OTTER = dict(f=760, size=1.6, slow=1.0, breath=0.05, rough=0.008, soft=1.0)


def rest(x, d=0.02):
    """끝에 짧은 쉼을 붙인다. 바로 끝나는 짧은 소리가 잘린 것처럼 들리지 않게 (잘림 검사)."""
    return np.concatenate([x, np.zeros(secs(d))])


# ---------------------------------------------------------------- 동물

def cluck(r, k, dur=0.085, up=1.0):
    """꼭 하나. 입이 닫힌 채 터져 나와 짧게 꺾인다."""
    d = dur
    return voice(r, d, ((0, 0.82 * k), (d * 0.3, 1.25 * k * up), (d, 0.8 * k * up)), ((0, "u"), (d * 0.35, "o"), (d, "u")),
                 ((0, 0), (0.006, 1), (d * 0.45, 0.7), (d, 0)), CHICKEN, rough=1.2)


@creature("Chicken_Cluck", "Small", 3)
def _(r, i, c):
    """꼬꼬: 짧은 꼭이 둘 셋. 둘째는 끝을 길게 끌고, 셋째는 묻듯이 짧다."""
    if i == 0:
        return fit((0, 0.7, cluck(r, 0.95)), (0.16, 0.8, cluck(r, 1.0)), (0.31, 1.0, cluck(r, 1.12, 0.12, 1.08)))
    if i == 1:
        d = 0.3
        tail = voice(r, d, ((0, 0.95), (d * 0.25, 1.35), (d * 0.6, 1.2), (d, 0.85)), ((0, "o"), (d * 0.3, "a"), (d, "e")),
                     ((0, 0), (0.012, 1), (d * 0.6, 0.7), (d, 0)), CHICKEN)
        return fit((0, 0.7, cluck(r, 1.0)), (0.15, 0.9, tail))
    return fit((0, 0.8, cluck(r, 0.92)), (0.14, 1.0, cluck(r, 1.06, 0.1, 1.25)))


@creature("Cow_Moo", "Small", 2)
def _(r, i, c):
    """음메: 입을 다문 음 에서 메 로 열리고 다시 다문다. 짧고 귀엽게 (송아지)."""
    d = (0.95, 0.72)[i]
    end = (0.82, 1.12)[i]  # 둘째는 끝이 들린다
    x = voice(r, d, ((0, 0.86), (d * 0.3, 1.0), (d * 0.55, 1.18), (d, end)), ((0, "m"), (d * 0.3, "u"), (d * 0.55, "e"), (d * 0.85, "e"), (d, "m")),
              ((0, 0), (d * 0.15, 0.55), (d * 0.5, 1), (d * 0.8, 0.7), (d, 0)), COW, vib=0.01)
    return lowpass(x, 3600)


# ---------------------------------------------------------------- 펫

def snort(r, dur, hi, lo):
    """흥: 코로 내쉬는 짧은 바람. 가운데 높이가 떨어진다."""
    n = secs(dur)
    x = shaped_noise(n, r, band(path((0, hi), (dur, lo)), 0.8), 256)
    return unit(lowpass(x, 5200) * smooth_curve(n, (0, 0), (0.014, 1), (dur * 0.4, 0.6), (dur, 0)))


def tweet(f0, f1, d=0.06, h2=0.12):
    """참새의 짹 하나."""
    return glide(d, ((0, f0), (0.6, f1), (1, f1 * 1.05)), h2=h2, attack=0.18)


@creature("Sparrow_Happy", "Small", 2)
def _(r, i, c):
    """짹짹!: 톡톡 튀며 올라가는 짹."""
    tops = ((3300, 3500, 3900), (3500, 3300, 3700, 4100))[i]
    at, parts = 0.0, []
    for j, f in enumerate(tops):
        parts.append((at, 0.75 + 0.08 * j, tweet(f * 0.82, f, 0.055)))
        at += (0.105, 0.085)[i] + r.uniform(0, 0.012)
    return rest(lowpass(fit(*parts), 7500))


@creature("Sparrow_Beg", "Small")
def _(r, i, c):
    """삐이? 삐이?: 먹이를 조르는 아기 새. 끝을 들어 두 번."""
    def peep(f, d):
        return glide(d, ((0, f), (0.5, f * 1.06), (1, f * 1.28)), h2=0.16, vib=0.018, vib_hz=26, attack=0.25)
    return lowpass(fit((0, 0.8, peep(2700, 0.17)), (0.25, 1.0, peep(2850, 0.23))), 7000)


@creature("Sparrow_Sulk", "Small")
def _(r, i, c):
    """삐이…: 내려앉는 긴 짹 하나."""
    return lowpass(glide(0.36, ((0, 2900), (0.25, 3000), (1, 2050)), h2=0.18, vib=0.012, vib_hz=12, attack=0.2), 6000)


@creature("Sparrow_Huff", "Small")
def _(r, i, c):
    """찌! 흥: 빠르게 떨리는 짹 하나와 콧바람."""
    buzz = glide(0.1, ((0, 2700), (1, 2200)), h2=0.35, h3=0.15, vib=0.1, vib_hz=72, attack=0.12)
    return lowpass(fit((0, 1.0, buzz), (0.12, 0.45, snort(r, 0.11, 2600, 1500))), 6500)


def chit(r, f, d=0.034):
    """다람쥐의 딸깍 하나: 높은 데서 뚝 떨어지는 짧은 찍."""
    n = secs(d)
    t = times(n)
    x = harmonics(f * (0.8 + 0.45 * np.exp(-t / (d * 0.35))), lambda k, fk: {1: 1.0, 2: 0.45, 3: 0.2}.get(k, 0.0), 9000)
    return unit(x * smooth_curve(n, (0, 0), (0.004, 1), (d * 0.4, 0.6), (d, 0)))


@creature("Squirrel_Happy", "Small", 2)
def _(r, i, c):
    """찌찌찟!: 빠른 딸깍이 올라가다 끝에 뀨."""
    count, up = ((5, 1.35), (4, 1.2))[i]
    parts = [(0.058 * j + r.uniform(0, 0.006), 0.6 + 0.06 * j, chit(r, 1700 * up ** (j / (count - 1)))) for j in range(count)]
    d = 0.15
    end = voice(r, d, ((0, 1.25), (d * 0.6, 1.75), (d, 1.6 + 0.2 * i)), ((0, "u"), (d, "i")), ((0, 0), (0.012, 1), (d * 0.6, 0.8), (d, 0)), SQUIRREL)
    return lowpass(fit(*parts, (0.058 * count + 0.02, 0.9, end)), 7500)


@creature("Squirrel_Beg", "Small")
def _(r, i, c):
    """뀨우?: 볼을 부풀리고 끝을 든다."""
    d = 0.32
    ask = voice(r, d, ((0, 1.0), (d * 0.4, 1.08), (d, 1.6)), ((0, "m"), (d * 0.3, "u"), (d, "i")), ((0, 0), (d * 0.15, 0.8), (d * 0.7, 1), (d, 0)), SQUIRREL)
    return lowpass(fit((0, 0.45, chit(r, 1500)), (0.07, 0.45, chit(r, 1600)), (0.16, 1.0, ask)), 6500)


@creature("Squirrel_Sulk", "Small")
def _(r, i, c):
    """뀨…: 힘없이 내려앉는다."""
    d = 0.4
    return lowpass(voice(r, d, ((0, 1.1), (d * 0.25, 1.15), (d, 0.68)), ((0, "u"), (d * 0.4, "o"), (d, "m")),
                         ((0, 0), (d * 0.15, 1), (d * 0.6, 0.6), (d, 0)), SQUIRREL, vib=0.015, breath=1.4), 5000)


@creature("Squirrel_Huff", "Small")
def _(r, i, c):
    """찍찍, 흥: 낮은 딸깍 둘과 콧바람."""
    return lowpass(fit((0, 0.8, chit(r, 1250, 0.045)), (0.08, 0.9, chit(r, 1120, 0.045)), (0.17, 0.6, snort(r, 0.13, 2100, 1100))), 6000)


@creature("Otter_Happy", "Small", 2)
def _(r, i, c):
    """꺄 꺄: 수달의 짧고 둥근 삑 둘 (둘째는 셋). 뒤의 것이 높다."""
    def eek(k, d=0.12):
        return voice(r, d, ((0, 0.95 * k), (d * 0.45, 1.32 * k), (d, 1.12 * k)), ((0, "u"), (d * 0.4, "e"), (d, "i")),
                     ((0, 0), (0.012, 1), (d * 0.6, 0.8), (d, 0)), OTTER)
    if i == 0:
        return lowpass(fit((0, 0.8, eek(1.0)), (0.18, 1.0, eek(1.2, 0.15))), 7000)
    return lowpass(fit((0, 0.7, eek(1.0, 0.09)), (0.13, 0.8, eek(1.1, 0.09)), (0.26, 1.0, eek(1.26, 0.14))), 7000)


@creature("Otter_Beg", "Small")
def _(r, i, c):
    """끼이잉?: 길게 졸라 끝을 든다."""
    d = 0.48
    return lowpass(voice(r, d, ((0, 1.0), (d * 0.35, 1.22), (d * 0.6, 1.12), (d, 1.52)), ((0, "m"), (d * 0.25, "i"), (d * 0.7, "e"), (d, "i")),
                         ((0, 0), (d * 0.12, 0.8), (d * 0.7, 1), (d, 0)), OTTER, vib=0.02), 6500)


@creature("Otter_Sulk", "Small")
def _(r, i, c):
    """끄응…: 입을 다물고 내려앉는다."""
    d = 0.46
    return lowpass(voice(r, d, ((0, 1.02), (d * 0.2, 1.1), (d, 0.66)), ((0, "e"), (d * 0.3, "u"), (d, "m")),
                         ((0, 0), (d * 0.12, 1), (d * 0.6, 0.55), (d, 0)), OTTER, vib=0.02, breath=1.4), 5000)


@creature("Otter_Huff", "Small")
def _(r, i, c):
    """흥!: 짧은 낮은 삑 뒤에 물기 있는 콧바람."""
    d = 0.09
    grunt = voice(r, d, ((0, 0.9), (d, 0.68)), ((0, "e"), (d, "m")), ((0, 0), (0.008, 1), (d * 0.5, 0.7), (d, 0)), OTTER, rough=2.0)
    return lowpass(fit((0, 0.8, grunt), (0.1, 0.75, snort(r, 0.17, 1700, 850))), 5500)


# ---------------------------------------------------------------- 걸음 (가장 작은 층)

def paw(p=1.0):
    """젤리 발바닥이 닿는 폭."""
    return thump(0.07, 330 * p, 190 * p, 0.012, 0.014, 1.4)


def tread(x, top):
    """발이 닿는 결. 첫머리를 22 ms 눕히고 (걸음은 톡이 아니라 폭) 윗쪽을 덮는다."""
    return ease(lowpass(rest(x), top), 22)


def brush(r, dur, center, grains, width=0.9):
    """풀잎이나 눈이 발에 쓸리고 눌린다. 고른 잡음을 알갱이 박자로 일렁이게 해서, 흩뿌린 알갱이처럼 딱딱 튀지 않는다."""
    n = secs(dur)
    k = max(int(dur * grains), 3)
    wave = np.interp(times(n), np.linspace(0, dur, k), r.uniform(0.35, 1.0, k))
    return unit(shaped_noise(n, r, band(center, width), 256) * wave * smooth_curve(n, (0, 0), (dur * 0.35, 1), (dur * 0.6, 0.7), (dur, 0)))


PITCH = (1.0, 1.08, 0.94, 1.03)


@creature("Step_Grass", "Step", 4)
def _(r, i, c):
    """풀: 사락. 발보다 풀이 앞선다."""
    return tread(fit((0, 0.35, paw(PITCH[i])), (0, 1.0, brush(r, 0.13, 1500 * PITCH[i], 150))), 3000)


@creature("Step_Dirt", "Step", 4)
def _(r, i, c):
    """흙: 포슬한 폭."""
    return tread(fit((0, 0.5, paw(PITCH[i] * 0.9)), (0, 1.0, highpass(soil(r, 0.5, 3), 260))), 2200)


@creature("Step_Wood", "Step", 4)
def _(r, i, c):
    """마루: 속이 빈 작은 통."""
    return tread(fit((0, 0.6, paw(PITCH[i])), (0, 1.0, wood(r, 430 * PITCH[i], 0.12, 0.02, 0.4))), 2000)


@creature("Step_Snow", "Step", 4)
def _(r, i, c):
    """눈: 뽀득. 눌리는 알갱이가 짧게 두 번 몰린다."""
    p = PITCH[i]
    return tread(fit((0, 0.25, paw(0.85 * p)), (0, 1.0, brush(r, 0.085, 950 * p, 330, 0.55)), (0.065, 0.8, brush(r, 0.075, 1250 * p, 330, 0.55))), 2600)


@creature("Step_Path", "Step", 4)
def _(r, i, c):
    """모랫길: 다져진 바닥의 톡에 모래가 조금 사각거린다."""
    p = PITCH[i]
    grit = highpass(rustle(r, 0.07, 260, 700, 2400), 500)
    return tread(fit((0, 1.0, paw(1.25 * p)), (0.004, 0.6, grit)), 2600)


# 설계 §2.6 표와 §2.5 의 걸음 줄의 순서
ORDER = ("Chicken_Cluck", "Cow_Moo", "Sparrow_Happy", "Sparrow_Beg", "Sparrow_Sulk", "Sparrow_Huff", "Squirrel_Happy", "Squirrel_Beg",
         "Squirrel_Sulk", "Squirrel_Huff", "Otter_Happy", "Otter_Beg", "Otter_Sulk", "Otter_Huff",
         "Step_Grass", "Step_Dirt", "Step_Wood", "Step_Snow", "Step_Path")
