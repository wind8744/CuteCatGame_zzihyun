"""거실의 효과음. 크기는 파일에 맞춰 두고 (LUFS 눈금, 가장 큰 0.2 초), 게임은 소리표(sounds.json)의 음량만 곱한다.

세 층으로 나눈다. 공이 열둘, 바닥이 여섯이라 짝마다 만들지 않고 겹쳐 튼다 (허브 §14).
  바닥  SFX_Roll_*   공이 무엇이든 같다. 쓸리는 소리라 재생 빠르기를 공의 빠르기에 맞춰도 자연스럽다
  공    SFX_Bell_*   짤랑거림이 촘촘해지되 방울의 높이는 그대로여야 하므로 빠르기마다 고리를 따로 둔다
  사건  나머지
높이가 있는 소리는 거실의 곡과 같은 사장조 5음 (솔 라 시 레 미) 이라 언제 얹혀도 어긋나지 않는다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
from catvoice import CATS, voice
from dsp import (SR, TAU, band, harmonics, highpass, lowpass, mix, path, secs, shaped_noise, smooth_curve,
                 peak, times, unit)
from kit import ball_bell, cup_ring, floor_foil, floor_wood
from layers import boing, bubble, carton, flutter, pop, rustle, slap, sound_table, whoosh, wood
from layers import thump as _thump

SFX, sound = sound_table()  # 이름 → (함수, 묶음, 목표 크기, 고리인가)
NOTES = {}  # 높이가 있는 소리 → 낸 음들 (음계 검사가 읽는다)
FRAME = 128  # 고리 길이의 단위 (shaped_noise 의 걸음)


def loop_length(seconds):
    return FRAME * int(round(seconds * SR / FRAME))


def thump(dur, f0, f1, bend, tau, grit=2.5):
    """공통 thump 의 끝을 눕힌다. 여기 소리는 작고 폭신해서, 다 사라지기 전에 잘린 자리가 드러난다."""
    x = _thump(dur, f0, f1, bend, tau, grit)
    k = len(x) // 2
    x[-k:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, k + 1) / k)
    return x


def soft(x, fc):
    return lowpass(x, fc)


def mid(x, f=620, gain=1.6):
    """몸통의 가운데를 살린다. 폭신한 소리는 낮은 쪽만 남아 휴대폰 스피커에서 사라지기 쉽다."""
    return peak(x, f, 0.8, gain)


def tuned(name, *notes):
    NOTES["SFX_" + name] = notes
    return notes


# ---------------------------------------------------------------- 톡 (세기 셋 × 변형 셋)

def _tap(level):
    f, tau, hi, w = ((390, 0.024, 1900, 0.2), (430, 0.03, 2700, 0.32), (500, 0.032, 3900, 0.7))[level]

    def make(r, i):
        """솜방망이가 공을 톡. 셀수록 몸통이 길고 나무 바닥이 함께 운다."""
        p = (1.0, 1.07, 0.94)[i] * r.uniform(0.99, 1.01)
        return mix(0.24, (0, 1.0, mid(thump(0.16, f * p, f * 0.5 * p, 0.014, tau, 1.9))), (0, 0.35 + 0.12 * level, soft(slap(r, 1, 0.004, 350, hi, 0.009), hi)),
                   (0.003, w, wood(r, (520 + 60 * level) * p, 0.14, 0.022)))
    return make


for _level, (_name, _target) in enumerate((("Soft", -23), ("Mid", -20), ("Hard", -17.5))):
    sound(f"Tap_{_name}", f"Tap_{_name}", _target, 3)(_tap(_level))


@sound("Aim_Tick", "Aim_Tick", -31, 2)
def _(r, i):
    """당김 눈금. 두 변형이 번갈아 나와 똑, 딱 이 된다."""
    return mix(0.08, (0, 1, soft(wood(r, (980, 820)[i], 0.07, 0.009), 4000)))


# ---------------------------------------------------------------- 구르기

@sound("Roll_Wood", "Roll_Wood", -27, loop=True)
def _(r, i):
    n = loop_length(3.2)
    return floor_wood(r, np.full(n, 4.0), loop=True)


@sound("Roll_Foil", "Roll_Foil", -25, loop=True)
def _(r, i):
    n = loop_length(2.6)
    return floor_foil(r, np.full(n, 4.0), loop=True)


BELL_SPEEDS = {"Slow": (1.4, 5.0), "Mid": (3.4, 3.6), "Fast": (6.2, 3.0)}  # 이름 → (빠르기 u/s, 길이 초)
for _name, (_speed, _seconds) in BELL_SPEEDS.items():
    sound(f"Bell_{_name}", "Bell", -26, loop=True)(
        lambda r, i, speed=_speed, seconds=_seconds: ball_bell(r, np.full(loop_length(seconds), speed), loop=True))


# ---------------------------------------------------------------- 튕김

@sound("Wall_Bounce", "Wall_Bounce", -20, 3)
def _(r, i):
    """걸레받이. 단단하고 짧은 통."""
    p = (1.0, 1.08, 0.93)[i]
    return mix(0.26, (0, 0.8, thump(0.1, 420 * p, 210 * p, 0.01, 0.022, 1.6)), (0, 0.95, wood(r, 760 * p, 0.2, 0.032)), (0, 0.2, slap(r, 1, 0.004, 900, 4500, 0.006)))


@sound("Books_Bounce", "Books_Bounce", -20, 3)
def _(r, i):
    """책 더미. 둔한 퍽 뒤로 종이가 한 번 펄럭인다. 벽보다 낮고 길다."""
    p = (1.0, 1.1, 0.92)[i]
    return mix(0.42, (0, 0.7, mid(thump(0.16, 260 * p, 135 * p, 0.02, 0.042, 2.8), 520, 2.0)), (0, 0.75, carton(r, 0.18, 280 * p, 0.045)),
               (0.05, 0.4, soft(flutter(r, 0.24, 34 * p, 15 * p, 500, 3200), 3600)))


# ---------------------------------------------------------------- 덮치기

tuned("Pounce_Ready", 83, 86)


@sound("Pounce_Ready", "Pounce_Ready", -23)
def _(r, i):
    """귀 쫑긋. 이제 덮칠 수 있다: 작게 올라가는 두 음 (시, 레)."""
    a, b = NOTES["SFX_Pounce_Ready"]
    return mix(0.6, (0, 0.55, ins.kalimba(a, 0.1, r, ring=0.25, bright=0.5)), (0.065, 0.8, ins.kalimba(b, 0.2, r, ring=0.35, bright=0.5)),
               (0, 0.12, soft(flutter(r, 0.07, 40, 40, 700, 3000), 3500)))


@sound("Pounce_Purr", "Pounce_Purr", -25, loop=True)
def _(r, i):
    """시간이 느려진 동안의 가르릉. 날숨과 들숨을 두 번, 4 초의 고리. 초당 25 번의 떨림을 200 Hz 위로 내어 작은 스피커에서도 들린다."""
    n = loop_length(4.0)
    out = np.zeros(n)
    m = secs(0.055)
    t = times(m)
    beats = 100
    for k in range(beats):
        breath = (k / beats * 4) % 2  # 0–1 날숨, 1–2 들숨
        inhale = breath >= 1
        e = 0.3 + 0.7 * np.sin(np.pi * (breath % 1)) ** 0.8
        f = (400 if inhale else 330) * r.uniform(0.97, 1.03)
        knock = np.sin(TAU * f * t) * np.exp(-t / 0.011) + 0.45 * np.sin(TAU * f * 2.3 * t) * np.exp(-t / 0.006)
        low = 0.35 * np.sin(TAU * 130 * t) * np.exp(-t / 0.014)
        fuzz = lowpass(highpass(r.standard_normal(m), 250), 1300) * np.exp(-t / 0.012) * 0.55
        x = (knock + low + fuzz) * e * (0.7 if inhale else 1.0) * np.minimum(1, t / 0.0025) * np.linspace(1, 0, m)
        np.add.at(out, (int((k + r.uniform(-0.05, 0.05)) * n / beats) + np.arange(m)) % n, x)
    return lowpass(out, 2200, loop=True)


@sound("Pounce_Leap", "Pounce_Leap", -23, 2)
def _(r, i):
    """뛰기 (0.2 초를 난다). 바닥을 차는 작은 톡과 부드러운 휙."""
    p = (1.0, 1.1)[i]
    return mix(0.3, (0, 0.5, thump(0.08, 240 * p, 140 * p, 0.012, 0.02, 1.6)), (0.01, 0.9, whoosh(r, 0.25, ((0, 420 * p), (0.14, 1700 * p), (0.25, 900 * p)), 0.6, 1.4)))


@sound("Pounce_Hit", "Pounce_Hit", -15, 3)
def _(r, i):
    """팡. 이 게임에서 가장 큰 소리다. 멈추는 0.06 초 뒤에 통 하고 튀어 나간다."""
    p = (1.0, 1.06, 0.95)[i]
    return mix(0.5, (0, 1.1, thump(0.36, 560 * p, 105 * p, 0.022, 0.068, 2.6)), (0, 1.0, soft(slap(r, 2, 0.006, 1000, 5600, 0.018), 5600)), (0, 0.35, wood(r, 330 * p, 0.2, 0.05)),
               (0.06, 0.75, boing(r, 620 * p, 0.36, 0.16, 14, 1.35)))


@sound("Pounce_Catch", "Pounce_Catch", -20, 2)
def _(r, i):
    """잡기. 두 발로 폭, 폭 덮는다. 튀지 않고 거기서 끝난다."""
    p = (1.0, 0.93)[i]
    one = lambda f: soft(mix(0.14, (0, 1.0, mid(thump(0.12, f, f * 0.55, 0.014, 0.028, 2.2))), (0, 0.45, slap(r, 1, 0.004, 300, 1900, 0.012))), 2600)  # noqa: E731
    return mix(0.26, (0, 0.8, one(430 * p)), (0.055, 1.0, one(360 * p)))


@sound("Pounce_Dunk", "Pounce_Dunk", -17)
def _(r, i):
    """컵 위에서 잡아 그대로 눌러 넣는다. 폭 하고 컵이 눌린 채 덜컹, 그 뒤 땡."""
    return mix(0.95, (0, 0.9, thump(0.18, 360, 120, 0.018, 0.05, 2.2)), (0.01, 0.5, cup_ring(r, 0.8, 0.84, 0.35)), (0.085, 0.4, cup_ring(r, 0.8, 0.92, 0.4)),
               (0.19, 0.6, cup_ring(r, 1.0, 1.0, 1.1)))


# ---------------------------------------------------------------- 컵

@sound("Cup_In", "Cup_In", -17, 2)
def _(r, i):
    """땡그랑. 바닥을 한 번 치고, 벽을 오가며 점점 빨라지다 멎는다. 결과 띠보다 먼저, 떨어진 바로 그때 난다."""
    p = (1.0, 1.03)[i]
    parts, at, gap, gain = [(0, 1.0, cup_ring(r, 1.0, p, 1.25)), (0, 0.35, thump(0.1, 300, 150, 0.012, 0.03, 1.6))], 0.0, (0.115, 0.13)[i], 0.62
    for k in range(6):
        at += gap
        parts.append((at, gain, cup_ring(r, 1.0, p * (1.13 if k % 2 == 0 else 1.0), 0.6)))
        gap *= 0.74
        gain *= 0.72
    return mix(1.0, *parts)


@sound("Cup_Lip", "Cup_Lip", -22)
def _(r, i):
    """스침. 쇠 가장자리를 반 바퀴 돌아 나간다: 높이가 올라갔다 내려오며 희미해지는 쇳소리."""
    d = 0.46
    n = secs(d)
    t = times(n)
    bend = 1 + 0.07 * np.sin(np.pi * t / d)
    ring = sum(a * np.sin(TAU * np.cumsum(f * bend) / SR) for f, a in ((1190, 1.0), (1985, 0.55), (3030, 0.22)))
    grind = 0.6 + 0.4 * np.sin(TAU * np.cumsum(np.interp(t, (0, d), (44, 25))) / SR)
    e = smooth_curve(n, (0, 0), (0.17, 1), (d * 0.6, 0.75), (d, 0))
    scrape = shaped_noise(n, r, band(path((0, 1900), (d * 0.5, 2600), (d, 1700)), 0.45))
    return mix(0.6, (0, 0.12, cup_ring(r, 1.0, 1.0, 0.25)), (0.01, 0.6, unit(ring * grind) * e), (0.01, 0.4, unit(scrape) * e))


ACE = ((0.0, 83, 0.7), (0.15, 86, 0.8), (0.42, 83, 0.6), (0.57, 81, 0.6), (0.72, 83, 0.75), (1.02, 79, 0.9))
ACE_END = (55, 62, 67, 71, 76, 81)
tuned("Jingle_Ace", *[m for _, m, _ in ACE], *ACE_END)


@sound("Jingle_Ace", "Jingle_Ace", -18)
def _(r, i):
    """한 번에 넣은 마무리. 거실 곡의 첫 마디 (시 레 시 라 시) 를 줄여 솔로 앉는다. 도장이 찍힌 뒤에 튼다."""
    parts = [(at, g, ins.toy_piano(m, 0.3, r)) for at, m, g in ACE] + [(at, 0.45 * g, ins.celesta(m + 12, 0.3, r, ring=0.5)) for at, m, g in ACE[:2]]
    parts += [(1.02 + 0.022 * k, 0.55, ins.uke(m, 1.0, r)) for k, m in enumerate(ACE_END)]
    parts += [(1.02, 0.7, ins.soft_bass(43, 0.9, r)), (1.32, 0.35, ins.celesta(91, 0.4, r, ring=0.6))]
    return mix(2.5, *parts)


# ---------------------------------------------------------------- 도장 셋 (넣었다, 파, 고양이의 한 수)

def _stamp(notes, name):
    tuned(name, *notes)

    def make(r, i):
        """고무도장을 쿵 누르고 떼는 소리. 셋은 뒤에 얹히는 음의 수로 갈린다."""
        press = mix(0.3, (0, 0.8, mid(thump(0.2, 320, 115, 0.018, 0.048, 3.2), 560, 2.2)), (0, 0.7, carton(r, 0.16, 300, 0.035)), (0, 0.25, soft(slap(r, 1, 0.004, 500, 3000, 0.01), 3000)))
        lift = soft(rustle(r, 0.07, 160, 900, 3200), 3500)
        return mix(0.8, (0, 1.0, press), (0.15, 0.13, lift), *[(0.05 + 0.09 * k, 0.5, ins.kalimba(m, 0.3, r, ring=0.45, bright=0.6)) for k, m in enumerate(notes)])
    return make


for _name, _notes in (("Stamp_In", (74,)), ("Stamp_Par", (74, 83)), ("Stamp_Best", (74, 83, 86))):
    sound(_name, "Stamp", -18)(_stamp(_notes, _name))


# ---------------------------------------------------------------- 화면

@sound("Shot_Rewind", "Shot_Rewind", -23)
def _(r, i):
    """다시 하기. 구르던 소리를 거꾸로 감는다: 0.35 초 동안 방울과 마루가 뒤로 빨려 들고 톡 하고 멎는다."""
    n = secs(0.35)
    speed = np.linspace(7.0, 2.0, n)
    back = 0.8 * unit(ball_bell(r, speed)) + 0.9 * unit(floor_wood(r, speed))
    back = back[::-1] * smooth_curve(n, (0, 0), (0.12, 0.6), (0.3, 1), (0.35, 0.2))
    t = times(n)
    tape = harmonics(np.exp(np.interp(t, (0, 0.35), np.log((330, 900)))), lambda k, fk: {1: 1.0, 2: 0.2}.get(k, 0.0), 8000) * smooth_curve(n, (0, 0), (0.15, 0.5), (0.3, 1), (0.35, 0))
    return mix(0.45, (0, 0.8, back), (0, 0.16, tape), (0.345, 0.6, thump(0.08, 330, 190, 0.01, 0.02, 1.5)))


@sound("UI_Tap", "UI", -28)
def _(r, i):
    """단추. 손끝으로 나무를 콕."""
    return mix(0.12, (0, 0.8, soft(wood(r, 784, 0.1, 0.014), 3600)), (0, 0.4, pop(r, 520, 760, 0.05, 0.012)))


@sound("UI_Back", "UI", -28)
def _(r, i):
    """닫기, 뒤로."""
    return mix(0.12, (0, 0.8, soft(wood(r, 587, 0.1, 0.016), 3000)), (0, 0.4, pop(r, 620, 400, 0.05, 0.012)))


# ---------------------------------------------------------------- 자는 모찌

@sound("Belly_In", "Belly_In", -21, 2)
def _(r, i):
    """폭. 공이 배에 파묻힌다. 숨이 살짝 새어 나온다."""
    p = (1.0, 0.92)[i]
    n = secs(0.3)
    puff = shaped_noise(n, r, band(path((0, 900 * p), (0.3, 420 * p)), 0.6)) * smooth_curve(n, (0, 0), (0.03, 1), (0.3, 0))
    return mix(0.36, (0, 0.8, soft(mid(thump(0.24, 300 * p, 150 * p, 0.035, 0.055, 2.8), 520, 2.4), 1500)), (0.02, 0.75, unit(puff)))


@sound("Belly_Out", "Belly_Out", -19, 2)
def _(r, i):
    """통. 배가 북처럼 공을 돌려보낸다. 폭과 거꾸로 높이가 올라간다."""
    p = (1.0, 1.08)[i]
    return mix(0.42, (0, 0.9, bubble(330 * p, 0.3, 0.065, 1.1)), (0, 0.4, thump(0.14, 430 * p, 215 * p, 0.015, 0.04, 1.8)), (0.02, 0.5, boing(r, 420 * p, 0.34, 0.14, 11, 1.3)))


@sound("Mochi_SleepTalk", "Mochi_SleepTalk", -25, 2)
def _(r, i):
    """잠꼬대. 입을 다문 채 낮게 우물거린다. 깨지 않는다. 하나는 음냐, 하나는 므으."""
    cat = dict(CATS["Mochi"], f=290)
    if i == 0:
        d = 0.85
        return lowpass(voice(r, d, ((0, 0.82), (0.18, 0.98), (0.36, 0.86), (0.55, 1.02), (d, 0.72)), ((0, "m"), (0.18, "u"), (0.36, "m"), (0.55, "a"), (d, "m")),
                             ((0, 0), (0.12, 0.7), (0.34, 0.35), (0.55, 0.85), (d, 0)), cat, breath=2.2, rough=0.8), 2600)
    d = 1.0
    return lowpass(voice(r, d, ((0, 0.8), (0.3, 0.92), (0.7, 0.78), (d, 0.66)), ((0, "m"), (0.35, "o"), (0.7, "u"), (d, "m")),
                         ((0, 0), (0.25, 0.8), (0.6, 0.55), (d, 0)), cat, trill=0.25, trill_hz=22.0, breath=2.5, rough=0.8), 2400)
