"""게임에 넣는 나머지 효과음 (M10e S4). 시안의 여덟 순간 (sfx.py) 밖의 것을 고른 색 C 로만 만든다.

C  손일은 실물 (흙, 나무, 물, 종이), 보상과 UI 는 맑은 종 (칼림바, 첼레스타)

만드는 법과 층은 sfx.py 와 같다. 이어 하는 줍기 (채집, 달걀, 우유) 는 거두기처럼 여섯 칸의 파일이다.
ORDER 는 설계 §2.5 표의 순서다. 릴과 목록이 이 순서를 쓴다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from functools import partial

import numpy as np

import instruments as ins
from dsp import band, highpass, lowpass, modal, secs, shaped_noise, smooth_curve, times, unit
from layers import bubble, bubbles, carton, pop, pour, rustle, soil, splash, thump, tin, whoosh, wood
from sfx import CHAIN, SFX, fit, m_, moment, stop, tone

EFFECTS = {}
effect = partial(moment, colors="C", table=EFFECTS)


def celesta(r, m, ring=0.5):
    return tone(ins.celesta, m, 0.1, r, ring=ring)


def kalimba(r, m, **kw):
    return tone(ins.kalimba, m, 0.1, r, **{"bright": 0.5, **kw})


def crunch(r, dur, center):
    """바삭: 굵은 잡음 알갱이가 짧게 몰린다."""
    n = secs(dur)
    out = np.zeros(n)
    for at in np.sort(r.uniform(0, dur * 0.7, 9)):
        i = secs(at)
        k = min(secs(r.uniform(0.004, 0.014)), n - i)
        out[i:i + k] += r.uniform(0.4, 1.0) * r.standard_normal(k) * np.hanning(k)
    return unit(lowpass(highpass(out, center * 0.5), center * 1.8))


# ---------------------------------------------------------------- 밭과 채집

@effect("Farm_Till", "Small", 3)
def _(r, i, c):
    """땅 갈기: 괭이가 흙에 박히고 흙덩이가 넘어간다."""
    size = (1.2, 1.35, 1.1)[i]
    return fit((0, 0.6, thump(0.12, 210, 95, 0.012, 0.03, 1.6)), (0, 1.0, soil(r, size, 6)), (0.11, 0.5, soil(r, size * 0.8, 5)))


@effect("Farm_Plant", "Small", 3)
def _(r, i, c):
    """씨 심기: 손끝으로 콕, 흙을 토닥."""
    p = (1.0, 1.12, 0.92)[i]
    pat = lowpass(soil(r, 0.7, 2), 1800)
    return fit((0, 0.7, pop(r, 520 * p, 300 * p, 0.07, 0.02)), (0.01, 0.35, rustle(r, 0.08, 90)), (0.13, 0.8, pat), (0.13, 0.35, thump(0.07, 260 * p, 150 * p, 0.01, 0.018, 1.2)))


@effect("Forage_Pick", "Small", len(CHAIN))
def _(r, i, c):
    """채집: 잎이 사락, 줄기가 똑, 칸마다 오르는 맑은 음."""
    k = i % 3
    return fit((0, 0.6, rustle(r, 0.16, 130)), (0.05, 0.45, wood(r, (1500, 1380, 1620)[k], 0.08, 0.009, 0.4)),
               (0.08, 0.6, celesta(r, m_("C6") + CHAIN[i])))


# ---------------------------------------------------------------- 공방

@effect("Atelier_Load", "Small", 2)
def _(r, i, c):
    """재료를 넣고 뚜껑을 툭."""
    p = (1.0, 0.92)[i]
    return fit((0, 0.45, rustle(r, 0.14, 110)), (0.12, 0.9, wood(r, 330 * p, 0.2, 0.035, 0.8)), (0.12, 0.5, thump(0.09, 230 * p, 120 * p, 0.01, 0.025, 1.3)),
               (0.2, 0.3, wood(r, 520 * p, 0.12, 0.018, 0.6)))


@effect("Atelier_Collect", "Small", 2)
def _(r, i, c):
    """뚜껑을 열고 다 된 것을 꺼낸다: 달칵, 뽁."""
    p = (1.0, 1.08)[i]
    return fit((0, 0.7, wood(r, 560 * p, 0.14, 0.022, 0.6)), (0.09, 0.8, pop(r, 380 * p, 680 * p, 0.07, 0.022)), (0.1, 0.3, rustle(r, 0.12, 100)),
               (0.12, 0.35, kalimba(r, m_(("G5", "A5")[i]), ring=0.4)))


# ---------------------------------------------------------------- 낚시

@effect("Fish_Cast", "Small", 2)
def _(r, i, c):
    """던지기: 휙, 조금 뒤 퐁당."""
    p = (1.0, 0.9)[i]
    swing = lowpass(whoosh(r, 0.26, ((0, 600), (0.14, 1900 * p), (0.26, 900)), 0.8, 1.6), 4500)
    return fit((0, 0.55, swing), (0.34, 0.8, splash(r, 0.5, 0.4)), (0.34, 0.7, bubble(430 * p, 0.16, 0.045, 1.1)))


@effect("Fish_Bite", "Small", 2)
def _(r, i, c):
    """입질: 찌가 퐁, 맑은 두 음이 물소리 위로 '왔다'."""
    p = (1.0, 1.1)[i]
    lo, hi = (("E6", "A6"), ("D6", "G6"))[i]
    return fit((0, 0.7, bubble(620 * p, 0.1, 0.03, 1.0)), (0.09, 0.5, bubble(780 * p, 0.09, 0.025, 1.0)),
               (0.0, 0.75, stop(celesta(r, m_(lo), 0.4), 0.1, 0.05)), (0.1, 1.0, celesta(r, m_(hi), 0.5)))


@effect("Fish_Escape", "Small", 2, soft=True)
def _(r, i, c):
    """놓침: 물이 찰방하고 두 음이 부드럽게 내려앉는다. 탓하지 않는다."""
    hi, lo = (("A4", "E4"), ("G4", "D4"))[i]
    first = fit((0, 1.0, kalimba(r, m_(hi), bright=0.25)), (0, 0.35, kalimba(r, m_(hi) + 12, bright=0.25)))
    second = fit((0, 1.0, kalimba(r, m_(lo), bright=0.25)), (0, 0.35, kalimba(r, m_(lo) + 12, bright=0.25)))
    water = lowpass(splash(r, 0.5, 0.4), 2200)
    return lowpass(fit((0, 0.3, water), (0.06, 0.8, stop(first, 0.18, 0.06)), (0.23, 1.0, stop(second, 0.45, 0.3))), 2600)


@effect("Fish_Reel", "Step")
def _(r, i, c):
    """입질 전에 거둠: 줄이 스르륵, 물방울 하나둘. 실패음이 아니다."""
    line = lowpass(whoosh(r, 0.24, ((0, 900), (0.24, 1600)), 0.8, 1.2), 3200)
    return fit((0, 0.7, line), (0.1, 0.5, bubbles(r, 0.2, 25, 500, 1100, (0.01, 0.025))), (0.06, 0.6, bubble(480, 0.12, 0.035, 0.8)))


# ---------------------------------------------------------------- 동물과 펫, 선물

@effect("Heart_Pop", "Small", 2)
def _(r, i, c):
    """하트가 뽁 솟는다 (동물 돌보기, 펫 먹이)."""
    lo, hi = (("E6", "G6"), ("G6", "A6"))[i]
    return fit((0, 0.55, pop(r, 420, 760, 0.07, 0.02)), (0.03, 0.5, stop(celesta(r, m_(lo), 0.35), 0.08, 0.05)), (0.1, 0.65, celesta(r, m_(hi), 0.4)))


@effect("Ranch_Egg", "Small", len(CHAIN))
def _(r, i, c):
    """달걀 줍기: 짚이 바스락, 껍데기가 톡, 칸마다 오르는 음."""
    k = i % 3
    return fit((0, 0.45, rustle(r, 0.12, 120, 1000, 3600)), (0.05, 0.6, wood(r, (1150, 1060, 1240)[k], 0.1, 0.013, 0.3)),
               (0.08, 0.7, kalimba(r, m_("C6") + CHAIN[i], bright=0.6, ring=0.5)))


@effect("Ranch_Milk", "Small", len(CHAIN))
def _(r, i, c):
    """우유 담기: 꼴꼴, 병이 통, 칸마다 오르는 음."""
    k = i % 3
    glug = fit((0, 0.8, bubble((420, 390, 450)[k], 0.1, 0.03, 0.9)), (0.07, 0.9, bubble((520, 480, 560)[k], 0.1, 0.03, 0.9)))
    return fit((0, 0.8, glug), (0, 0.15, pour(r, 0.22, 1500)), (0.14, 0.3, wood(r, 780, 0.12, 0.02, 0.3)),
               (0.15, 0.65, celesta(r, m_("C6") + CHAIN[i])))


@effect("Pet_Pat", "Small", 2)
def _(r, i, c):
    """펫 쓰다듬기: 털을 두 번 사락."""
    p = (1.0, 0.88)[i]
    one = lowpass(whoosh(r, 0.17, ((0, 900 * p), (0.17, 1500 * p)), 1.0, 1.3), 3000)
    two = lowpass(whoosh(r, 0.2, ((0, 1300 * p), (0.2, 800 * p)), 1.0, 1.3), 2800)
    return fit((0, 0.8, one), (0.19, 1.0, two))


@effect("Gift_Loved", "Mid")
def _(r, i, c):
    """아주 좋아하는 선물: 반짝이 또르르 오른다."""
    notes = ("C6", "E6", "G6", "A6", "C7")
    parts = [(0.065 * j, 0.55 + 0.08 * j, celesta(r, m_(n), 0.45)) for j, n in enumerate(notes)]
    return lowpass(fit(*parts, (0.0, 0.4, kalimba(r, m_("C5"), ring=0.6)), (0.26, 0.3, tone(ins.glock, m_("G6"), 0.1, r, ring=0.3))), 9000)


# ---------------------------------------------------------------- 먹기, 만들기, 가게

@effect("Eat_Munch", "Small", 3)
def _(r, i, c):
    """냠냠: 바삭 두세 입."""
    p = (1.0, 1.12, 0.9)[i]
    bites = [(0.15 * j + r.uniform(0, 0.015), 1.0 - 0.15 * j, crunch(r, 0.09, 1500 * p * (1 - 0.1 * j))) for j in range((3, 2, 3)[i])]
    chew = [(at, 0.45, thump(0.06, 300 * p, 190 * p, 0.012, 0.018, 1.2)) for at, _, _ in bites]
    return fit(*bites, *chew)


@effect("Cook_Done", "Mid")
def _(r, i, c):
    """요리 완성: 지글 하다가 짠."""
    n = secs(0.55)
    t = times(n)
    sizzle = shaped_noise(n, r, band(lambda s: 3000 + 0 * s, 1.0)) * (0.6 + 0.4 * np.abs(np.sin(2 * np.pi * 13 * t + 2 * np.sin(9 * t))))
    sizzle = lowpass(unit(sizzle * smooth_curve(n, (0, 0), (0.08, 1), (0.35, 0.7), (0.55, 0))), 6000)
    chord = [(0.42 + 0.02 * j, g, celesta(r, m_(k), 0.7)) for j, (k, g) in enumerate((("C6", 0.6), ("E6", 0.55), ("G6", 0.6), ("C7", 0.5)))]
    return fit((0, 0.4, sizzle), (0.32, 0.4, stop(kalimba(r, m_("G5")), 0.09, 0.05)), *chord, (0.42, 0.45, kalimba(r, m_("C5"), ring=0.7)))


@effect("Craft_Done", "Mid")
def _(r, i, c):
    """가구 완성: 망치 톡톡, 딩동."""
    tap = lambda f: fit((0, 0.8, wood(r, f, 0.14, 0.022, 0.8)), (0, 0.4, thump(0.06, 260, 150, 0.01, 0.018, 1.2)))  # noqa: E731
    return fit((0, 0.7, tap(620)), (0.14, 0.75, tap(700)), (0.32, 0.7, celesta(r, m_("E6"), 0.55)), (0.44, 0.85, celesta(r, m_("A6"), 0.7)),
               (0.44, 0.35, kalimba(r, m_("A4") + 12, ring=0.6)))


@effect("Shop_Coin", "Small", 2)
def _(r, i, c):
    """동전 두 닢: 짤랑."""
    lo, hi = (("E6", "A6"), ("G6", "C7"))[i]
    ring = tin(r, 3, 0.16, 2600, 5200, 0.022, 0.03)
    return lowpass(fit((0, 0.25, ring), (0, 0.6, stop(tone(ins.glock, m_(lo), 0.1, r, ring=0.2), 0.08, 0.04)), (0.075, 0.9, tone(ins.glock, m_(hi), 0.1, r, ring=0.3))), 7500)


# ---------------------------------------------------------------- 집, 출하, 의뢰, 일꾼

@effect("Decor_Place", "Small", 3)
def _(r, i, c):
    """가구 놓기: 나무 다리가 마루에 쿵. 몸통보다 나무 울림을 키워 휴대폰에서도 들린다."""
    p = (1.0, 0.92, 1.1)[i]
    return fit((0, 0.45, thump(0.14, 260 * p, 125 * p, 0.012, 0.035, 2.4)), (0, 0.9, lowpass(wood(r, 420 * p, 0.2, 0.04, 0.9), 3000)),
               (0.045, 0.45, wood(r, 640 * p, 0.12, 0.02, 0.6)))


@effect("Decor_Take", "Small", 2)
def _(r, i, c):
    """가구 거두기: 슥 들어 올린다."""
    p = (1.0, 1.1)[i]
    lift = lowpass(whoosh(r, 0.24, ((0, 500 * p), (0.24, 1700 * p)), 0.9, 1.4), 3600)
    return fit((0, 0.5, wood(r, 380 * p, 0.12, 0.018, 0.6)), (0.02, 0.8, lift))


@effect("Ship_Drop", "Small", 2)
def _(r, i, c):
    """출하: 상자에 수확물이 우수수."""
    p = (1.0, 0.92)[i]
    drops = [(0.02 + 0.075 * j + r.uniform(0, 0.02), 0.9 - 0.15 * j, carton(r, 0.16, 250 * p * (1 + 0.12 * j), 0.035)) for j in range(3)]
    return lowpass(fit(*drops, (0, 0.3, rustle(r, 0.22, 100))), 4200)


@effect("Work_Hire", "Mid")
def _(r, i, c):
    """일꾼 고용: 발도장 쿵, 잘 부탁해 세 음."""
    stamp = fit((0, 0.8, thump(0.1, 220, 110, 0.012, 0.03, 1.4)), (0, 0.4, lowpass(rustle(r, 0.08, 140), 2500)))
    joy = [(0.16 + 0.1 * j, 0.7 + 0.08 * j, celesta(r, m_(n), 0.5)) for j, n in enumerate(("C6", "D6", "G6"))]
    return fit((0, 0.7, stamp), *joy, (0.36, 0.4, kalimba(r, m_("G5"), ring=0.6)))


@effect("Work_Crate", "Small")
def _(r, i, c):
    """일감 상자를 받는다: 나무 뚜껑이 덜컥, 안에서 바스락."""
    return fit((0, 0.8, wood(r, 300, 0.18, 0.035, 0.8)), (0.07, 0.6, wood(r, 420, 0.14, 0.022, 0.7)), (0.1, 0.5, rustle(r, 0.2, 110)),
               (0.2, 0.45, kalimba(r, m_("E5"), ring=0.4)), (0.28, 0.5, kalimba(r, m_("A5"), ring=0.5)))


# ---------------------------------------------------------------- 도감, 축제

@effect("Almanac_New", "Small")
def _(r, i, c):
    """도감의 새 칸: 다른 소리 위에 얹히는 작은 반짝. 높고 가늘어 잡기와 부딪치지 않는다."""
    parts = [(0.06 * j, 0.6 + 0.1 * j, tone(ins.glock, m_(n), 0.1, r, ring=0.22)) for j, n in enumerate(("G6", "C7", "E7"))]
    return lowpass(fit(*parts), 8500)


@effect("Festival_Chime", "Small")
def _(r, i, c):
    """축제 전날: 멀리서 오는 종 셋과 방울."""
    parts = [(0.19 * j, 0.8, celesta(r, m_(n), 0.8)) for j, n in enumerate(("G5", "E6", "C6"))]
    return fit(*parts, (0.38, 0.4, kalimba(r, m_("C5"), ring=0.7)), (0.0, 0.12, ins.sleigh(r)), (0.38, 0.12, ins.sleigh(r)))


# ---------------------------------------------------------------- UI, 지도, 문

@effect("UI_Close", "UI")
def _(r, i, c):
    """창 닫기: 여는 두 음을 거꾸로."""
    swish = lowpass(whoosh(r, 0.13, ((0, 1900), (0.13, 850)), 0.8, 1.6), 3500)
    return fit((0, 0.25, swish), (0.01, 0.8, stop(kalimba(r, m_("C6"), bright=0.6), 0.08, 0.04)), (0.08, 0.9, kalimba(r, m_("G5"), bright=0.6, damp=0.16)))


@effect("UI_Page", "UI")
def _(r, i, c):
    """탭 넘김: 종이 한 장이 사락, 끝에 톡."""
    swish = lowpass(whoosh(r, 0.15, ((0, 1100), (0.15, 2300)), 0.9, 1.4), 3600)
    return fit((0, 0.8, swish), (0.1, 0.55, kalimba(r, m_("D6"), damp=0.07)))


@effect("UI_Select", "Step")
def _(r, i, c):
    """핫바 고르기: 가장 작은 톡."""
    return lowpass(kalimba(r, m_("A5"), bright=0.4, damp=0.05), 4500)


@effect("Map_Travel", "Small")
def _(r, i, c):
    """지도에서 지역을 고름: 휙 날아간다."""
    fly = lowpass(whoosh(r, 0.42, ((0, 500), (0.24, 2000), (0.42, 1100)), 0.8, 1.7), 4500)
    return fit((0, 0.8, fly), (0.05, 0.35, kalimba(r, m_("G5"), ring=0.3)), (0.13, 0.4, kalimba(r, m_("C6"), ring=0.3)), (0.21, 0.45, kalimba(r, m_("E6"), ring=0.4)))


def creak(r, f0, f1, dur):
    """작은 경첩. 짧은 딸깍이 촘촘히 이어져 삐걱이 된다."""
    n = secs(dur)
    out = np.zeros(n)
    at = 0.0
    while at < dur - 0.02:
        x = at / dur
        f = f0 * (f1 / f0) ** x
        i = secs(at)
        k = min(secs(0.02), n - i)
        out[i:i + k] += modal(k, [(f * 4, 0.004, 1.0), (f * 6.3, 0.003, 0.5)]) * np.sin(np.pi * x) ** 0.7 * r.uniform(0.8, 1.0)
        at += 1 / f
    return unit(lowpass(out, 3000))


@effect("Door_Open", "Small")
def _(r, i, c):
    """나무 문 열기: 걸쇠가 달칵, 작은 삐걱."""
    return fit((0, 0.9, wood(r, 640, 0.12, 0.018, 0.6)), (0, 0.35, thump(0.06, 240, 140, 0.01, 0.018, 1.2)), (0.07, 0.35, creak(r, 170, 260, 0.22)))


@effect("Door_Close", "Small")
def _(r, i, c):
    """나무 문 닫기: 툭, 걸쇠가 달칵."""
    return fit((0, 0.5, thump(0.12, 250, 130, 0.012, 0.03, 2.4)), (0, 0.9, lowpass(wood(r, 400, 0.16, 0.032, 0.9), 2800)), (0.1, 0.5, wood(r, 700, 0.1, 0.014, 0.6)))


# 설계 §2.5 표의 순서 (순간 하나가 한 줄)
ORDER = ("Farm_Till", "Farm_Plant", "Farm_Water", "Farm_Harvest", "Forage_Pick", "Atelier_Load", "Atelier_Collect", "Fish_Cast", "Fish_Bite",
         "Fish_Catch", "Fish_Escape", "Fish_Reel", "Heart_Pop", "Ranch_Egg", "Ranch_Milk", "Pet_Pat", "Gift_Loved", "Eat_Munch", "Cook_Done",
         "Craft_Done", "Shop_Coin", "Decor_Place", "Decor_Take", "Ship_Drop", "Quest_Deliver", "Work_Hire", "Work_Crate", "Almanac_New",
         "Festival_Chime", "UI_SoftNo", "UI_Tap", "UI_Open", "UI_Close", "UI_Page", "UI_Select", "Map_Travel", "Door_Open", "Door_Close")
CHAINS = ("Farm_Harvest", "Forage_Pick", "Ranch_Egg", "Ranch_Milk")


def table(order=ORDER, sounds=None):
    """[(순간, [(파일 이름, 표의 칸)])]. order 의 순서대로. 시안에서 만든 순간은 sfx.py 의 C 색을 쓴다.
    sounds 는 읽을 표다. 비면 이 파일의 효과음이고, 생물과 걸음은 catalog 가 creatures.py 의 표를 넣어 부른다."""
    both = {name: e for (c, name), e in (sounds or {**SFX, **EFFECTS}).items() if c == "C"}
    out = []
    for moment_name in order:
        full = f"SFX_{moment_name}"
        names = [full] if full in both else sorted(n for n in both if n.startswith(full + "_") and n[len(full) + 1:].isdigit())
        if not names:
            raise KeyError(full)
        out.append((moment_name, [(n, both[n]) for n in names]))
    return out
