"""마을의 효과음. 같은 순간을 세 가지 색으로 만든다 (M10e Q1).

  A  부드러운 실물: 흙, 나무, 물. 보상도 나무 건반(마림바)으로
  B  맑은 장난감: 종, 실로폰. 손일도 장난감 소리로
  C  섞음 (추천): 손일은 실물로, 보상과 UI 는 맑은 종(칼림바, 첼레스타)으로

음이 있는 소리는 모두 tone() 으로 음을 내어 적어 둔다. 음계 검사가 그 음이 C 장조 5음 안인지 본다.
이어 하기는 칸마다 파일이다 (_01 이 첫 칸). 실행 중에 높이를 올리면 흙 소리까지 올라가고, 높이 흔들기가 음을 음계 밖으로 민다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
from dsp import SR, limit, loudness, lowpass, master, mix, rng_for
from layers import bubble, pop, pour, rustle, soil, splash, thump, trim_tail, whoosh, wood
from score import Song, parse

# 크기 층 (M10e §2.1). 파일에 구워 넣고 검사가 순서를 본다
TIERS = {"Step": -33, "UI": -27, "Small": -22, "Mid": -19, "Big": -17, "Day": -19}
ORDER = ("Step", "UI", "Small", "Mid", "Big")

# 게임에 넣는 파일은 모든 층이 이만큼 크다 (S9). 재생기의 음량은 1 이 끝이라, 하루가 −20 LUFS 쯤이 되려면 나머지를 파일이 맡아야 한다
GAME_GAIN = 4
GAME_TIERS = {k: v + GAME_GAIN for k, v in TIERS.items()}
GAME_CEILING = 10 ** (-3 / 20)  # 흙과 나무의 짧은 딱만 여기에 닿는다 (첫머리가 6 dB 까지 깎이고 크기는 다시 채운다). 하나가 곡에 얹혀서는 넘치지 않는다
CHAIN = (0, 2, 4, 7, 9, 12)  # 이어 하기: 장조 5음으로 한 칸씩 (반음)

SFX = {}    # (색, 이름) → {fn, tier, target, soft, scale}
NOTES = []  # 지금 만드는 소리가 낸 음


def moment(name, tier, count=1, colors="ABC", soft=None, table=SFX):
    """count 가 둘 이상이면 _01, _02 … 를 만든다. 함수는 (난수, 몇째, 색) 을 받는다. 씨앗은 파일 이름이라 색을 골라도 같은 바이트가 난다.
    table 은 적을 표다. 시안에 없던 순간은 effects.py 가 제 표에 적는다 (시안의 조각이 늘지 않게)."""
    def add(fn):
        for c in colors:
            for i in range(count):
                full = f"SFX_{name}_{i + 1:02d}" if count > 1 else f"SFX_{name}"
                table[(c, full)] = dict(fn=(lambda fn=fn, i=i, c=c, full=full: fn(rng_for(full), i, c)), tier=tier,
                                        target=TIERS[tier], soft=tier in ("UI", "Step") if soft is None else soft)
        return fn
    return add


def render(entry):
    """(소리, 낸 음들)."""
    NOTES.clear()
    x = trim_tail(entry["fn"](), -50)
    if entry["soft"]:
        x = ease(x)
    x = master(x, entry["target"])
    return x, list(NOTES)


def louder(x):
    """다 만든 소리를 GAME_GAIN 만큼 키우고 GAME_CEILING 아래로 누른다. 누르면서 빠진 크기는 다시 채운다."""
    target = loudness(x) + GAME_GAIN
    gain = 10 ** (GAME_GAIN / 20)
    for _ in range(6):
        y = limit(x * gain, GAME_CEILING)
        lost = target - loudness(y)
        if lost < 0.05:
            break
        gain *= 10 ** (lost / 20)
    return y


def tone(inst, m, *a, **kw):
    NOTES.append(m)
    return inst(m, *a, **kw)


def m_(name):
    return ins.midi(name)


def fit(*parts):
    """dsp.mix 와 같지만 길이를 가장 늦게 끝나는 조각에 맞춘다 (울림이 잘리지 않는다). 조각은 (시작 초, 크기, 소리)."""
    return mix(max(at + x.shape[-1] / SR for at, _, x in parts) + 0.001, *parts)


def stop(x, at, release=0.06):
    """at 초에 release 동안 손으로 눌러 멈춘다. 두 음이 함께 울려 맥놀이로 거칠어지지 않게."""
    t = np.arange(x.shape[-1]) / SR
    return x * np.clip(1 - (t - at) / release, 0, 1) ** 2


def ease(x, ms=10.0):
    """첫머리를 ms 동안 코사인으로 눕힌다. UI 와 거절은 딱이 아니라 톡으로 들려야 한다 (부드러움 검사)."""
    k = min(len(x), int(ms * 44.1))
    y = x.copy()
    y[..., :k] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(k) / k)
    return y


# ---------------------------------------------------------------- UI

@moment("UI_Tap", "UI", 2)
def _(r, i, c):
    """단추."""
    if c == "A":  # 나무 단추를 손끝으로 톡
        p = (1.0, 1.07)[i]
        return fit((0, 1.0, lowpass(wood(r, 1050 * p, 0.12, 0.011, 0.5), 3200)), (0, 0.35, thump(0.04, 300 * p, 160 * p, 0.008, 0.01, 1.0)))
    if c == "B":  # 작은 종 팅
        return lowpass(tone(ins.glock, m_(("E6", "G6")[i]), 0.1, r, ring=0.09), 6500)
    # C: 칼림바를 짧게 눌러 멈춘 톡
    return lowpass(tone(ins.kalimba, m_(("E6", "G6")[i]), 0.1, r, bright=0.5, damp=0.06), 6000)


@moment("UI_Open", "UI")
def _(r, i, c):
    """창 열기."""
    if c == "A":  # 종이를 펴는 사락 + 나무 걸쇠
        swish = lowpass(whoosh(r, 0.17, ((0, 700), (0.17, 2100)), 0.8, 1.4), 4000)
        return fit((0, 0.8, swish), (0.13, 0.55, lowpass(wood(r, 900, 0.12, 0.012, 0.4), 3000)))
    if c == "B":  # 실로폰 두 음이 오른다
        return fit((0, 0.8, tone(ins.xylophone, m_("G5"), 0.1, r)), (0.07, 1.0, tone(ins.xylophone, m_("C6"), 0.1, r)))
    # C: 칼림바 두 음 + 아주 작은 바람
    swish = lowpass(whoosh(r, 0.14, ((0, 900), (0.14, 2000)), 0.8, 1.6), 3500)
    return fit((0, 0.25, swish), (0.02, 0.8, tone(ins.kalimba, m_("G5"), 0.1, r, bright=0.6, damp=0.12)),
               (0.09, 1.0, tone(ins.kalimba, m_("C6"), 0.1, r, bright=0.6, damp=0.3)))


@moment("UI_SoftNo", "UI", 2)
def _(r, i, c):
    """받아들였지만 안 된 일. 부저가 아니라 따뜻하게 내려앉는 두 음 '흠'. 첫 음은 둘째 음이 나올 때 멈추고,
    낮은 음 위에 옥타브를 작게 얹어 휴대폰에서도 들리게 한다."""
    hi, lo = (("E", "C"), ("D", "C"))[i]
    gap = 0.14
    if c == "A":  # 말랑한 채로 친 나무 건반
        inst, kw, octs, lp = ins.marimba, dict(mallet=0.15), ("4", "5"), 1900
    elif c == "B":
        inst, kw, octs, lp = ins.xylophone, dict(mallet=0.3), ("5", "6"), 2800
    else:
        inst, kw, octs, lp = ins.kalimba, dict(bright=0.25), ("4", "5"), 2300
    first = fit((0, 1.0, tone(inst, m_(hi + octs[0]), 0.1, r, **kw)), (0, 0.4, tone(inst, m_(hi + octs[1]), 0.1, r, **kw)))
    second = fit((0, 1.0, tone(inst, m_(lo + octs[0]), 0.1, r, **kw)), (0, 0.4, tone(inst, m_(lo + octs[1]), 0.1, r, **kw)))
    return lowpass(fit((0, 0.8, stop(first, gap + 0.01, 0.05)), (gap, 1.0, stop(second, 0.4, 0.25))), lp)


# ---------------------------------------------------------------- 손일

@moment("Farm_Harvest", "Small", len(CHAIN))
def _(r, i, c):
    """거두기. 몇째가 이어 하기의 칸이다 (흙 소리의 모양은 세 가지가 돈다)."""
    k = i % 3
    if c == "A":  # 흙 + 뽁 + 칸마다 오르는 나무 건반
        return fit((0, 0.7, soil(r, (1.0, 0.9, 1.1)[k], 3)), (0.025, 0.45, pop(r, 380 + 40 * k, 620 + 40 * k)),
                   (0.03, 0.3, rustle(r, 0.12, 120)), (0.05, 0.75, tone(ins.marimba, m_("C5") + CHAIN[i], 0.1, r, mallet=0.5)))
    if c == "B":  # 장난감 뽁 + 실로폰
        return fit((0, 0.5, pop(r, 500 + 60 * k, 950 + 60 * k, 0.05, 0.012)),
                   (0.03, 1.0, tone(ins.xylophone, m_("C6") + CHAIN[i], 0.1, r)))
    return fit((0, 0.75, soil(r, (1.0, 0.9, 1.1)[k], 3)), (0.025, 0.4, pop(r, 380 + 40 * k, 620 + 40 * k)),
               (0.03, 0.25, rustle(r, 0.12, 120)), (0.06, 0.6, tone(ins.celesta, m_("C6") + CHAIN[i], 0.1, r, ring=0.5)))


@moment("Farm_Water", "Small", 3)
def _(r, i, c):
    """물 주기."""
    if c == "B":  # 물방울 같은 종이 쪼르르 내려온다
        notes = (("A6", "G6", "E6", "D6", "C6"), ("G6", "E6", "D6", "C6", "A5"), ("A6", "E6", "D6", "C6", "G5"))[i]
        parts = [(0.055 * j + r.uniform(0, 0.012), 0.8 - 0.08 * j, tone(ins.glock, m_(n), 0.1, r, ring=0.16)) for j, n in enumerate(notes)]
        return lowpass(fit(*parts, (0.02, 0.25, bubble(900, 0.08, 0.02, 1.0))), 7000)
    d = (0.7, 0.62, 0.76)[i]
    return pour(r, d, (1700, 1550, 1850)[i])


@moment("Fish_Catch", "Mid", 2)
def _(r, i, c):
    """잡기: 첨벙 + 짧은 기쁨."""
    up = (("C", "E", "G", "C"), ("D", "G", "A", "D"))[i]
    if c == "A":
        joy = [(0.16 + 0.07 * j, 0.7, tone(ins.marimba, m_(n + ("5" if j < 3 else "6")), 0.1, r, mallet=0.6)) for j, n in enumerate(up)]
        return fit((0, 0.9, splash(r, 1.0, 0.9)), *joy)
    if c == "B":
        joy = [(0.05 + 0.06 * j, 0.75, tone(ins.xylophone, m_(n + ("6" if j < 3 else "7")), 0.1, r)) for j, n in enumerate(up)]
        bloop = 0.35 * bubble(420, 0.12, 0.04, 1.6)
        return lowpass(fit((0, 1.0, bloop), *joy, (0.3, 0.4, tone(ins.glock, m_(up[0] + "7"), 0.1, r, ring=0.3))), 7500)
    joy = [(0.17 + 0.065 * j, 0.6, tone(ins.celesta, m_(n + ("5" if j == 0 else "6")), 0.1, r, ring=0.35)) for j, n in enumerate(up[1:] + up[:1])]
    return fit((0, 0.85, splash(r, 1.0, 0.9)), *joy, (0.17, 0.35, tone(ins.kalimba, m_(up[0] + "5"), 0.1, r, bright=0.5, ring=0.5)))


@moment("Quest_Deliver", "Mid")
def _(r, i, c):
    """의뢰 납품: 상자를 내려놓고 딩동."""
    crate = fit((0, 0.8, thump(0.12, 190, 85, 0.012, 0.04, 1.2)), (0, 0.6, lowpass(wood(r, 230, 0.2, 0.035, 0.8), 2500)), (0.01, 0.25, rustle(r, 0.1, 100)))
    if c == "A":
        return fit((0, 0.8, crate), (0.18, 0.7, tone(ins.marimba, m_("G4"), 0.1, r, mallet=0.5)), (0.34, 0.8, tone(ins.marimba, m_("C5"), 0.1, r, mallet=0.5)))
    if c == "B":
        return lowpass(fit((0, 0.8, tone(ins.glock, m_("G5"), 0.1, r, ring=0.35)), (0.16, 1.0, tone(ins.glock, m_("C6"), 0.1, r, ring=0.45))), 7000)
    return fit((0, 0.65, crate), (0.17, 0.7, tone(ins.celesta, m_("G5"), 0.1, r, ring=0.6)), (0.33, 0.85, tone(ins.celesta, m_("C6"), 0.1, r, ring=0.7)),
               (0.33, 0.3, tone(ins.kalimba, m_("C5"), 0.1, r, bright=0.4, ring=0.6)))


# ---------------------------------------------------------------- 큰 보상의 징글

J_BIG = "G4e C5e E5e G5e A5q C6q"


def _jingle_song(name, beat, tail):
    return Song(name, beat, 4, loop=False, tail=tail)


@moment("Jingle_Big", "Big")
def _(r, i, c):
    """넓히기, 의뢰 완수, 도감 보상, 집 넓힘. 2.5 초. 끝 화음은 C 6·9 (C E G A D) 라 5음 밖이 없다."""
    s = _jingle_song("SFX_Jingle_Big", 16538, 1.0)  # 160 BPM
    n = parse(J_BIG)
    bloom = (48, 55, 60, 64, 67, 69, 74)  # C3 G3 C4 E4 G4 A4 D5
    if c == "A":
        s.line(n, ins.marimba, 0.9, -0.1, mallet=0.7)
        s.line(n, ins.marimba, 0.45, 0.2, shift=-12, mallet=0.4)
        for j, m in enumerate(bloom[2:]):
            s.note(3 + 0.06 * j, ins.marimba, m, 1.0, 0.35, 0.3 - 0.1 * j, mallet=0.5)
        s.note(3, ins.marimba, 48, 1.0, 0.6, 0.0, mallet=0.3)
        for b in (0, 1, 2):
            s.put(b, wood(r, 880, 0.1, 0.012, 0.5), 0.12, 0.35)
    elif c == "B":
        s.line(n, ins.glock, 0.75, -0.1, ring=0.4)
        s.line(n, ins.xylophone, 0.6, 0.2)
        for j, m in enumerate((84, 88, 91, 93, 96)):
            s.note(3 + 0.08 * j, ins.glock, m, 0.5, 0.35, 0.3, ring=0.5)
        s.note(3, ins.xylophone, 60, 1.0, 0.5, 0.0)
    else:
        s.line(n, ins.celesta, 0.85, -0.1, shift=12, ring=0.7)
        s.line(n, ins.kalimba, 0.5, 0.2, bright=0.6)
        for j, m in enumerate(bloom[2:]):
            s.note(3 + 0.018 * j, ins.uke, m, 1.0, 0.32, 0.25)
        s.note(3, ins.soft_bass, 48, 1.0, 0.6, 0.0)
        for j, m in enumerate((84, 88, 91, 96)):
            s.note(3.25 + 0.09 * j, ins.glock, m, 0.4, 0.18, 0.35, ring=0.35)
    NOTES.extend(s.notes)
    return s.finish(-17, wet=0.15, room=0.35, integrated=False)  # 징글은 스테레오 (§4.6)


# 시안 릴에서 쓰는 순서 (같은 여덟 순간)
Q1_MOMENTS = ("UI_Tap", "UI_Open", "Farm_Harvest", "Farm_Water", "Fish_Catch", "Quest_Deliver", "UI_SoftNo", "Jingle_Big")
