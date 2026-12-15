"""소품 다섯(놓인 모습과 아이콘), 생선 깃발, 편 표시, 근성 칸, 별·먼지·딱지 바탕, 그림자."""
import math

import numpy as np

from art_alley import CARD, CARD_D, CARD_L, CREAM, TAPE, fish_body, little_fish, paw
from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star

ALLY, ALLY_L = "#63b9e6", "#bfe4f5"      # 우리 편: 하늘색, 이어진 고리
ENEMY, ENEMY_L = "#f58f55", "#ffd2b3"    # 상대 편: 주황, 끊긴 고리
GOLD, GOLD_L = "#ffd45e", "#ffedb0"
CORAL, CORAL_L, CORAL_D = "#f49a8c", "#fbc6bb", "#d97a6e"


# ---------- 털실 ----------

def yarn(a, cx, cy, r, tail=True, ol=OL):
    c, d = "#f2909f", "#c9607a"
    if tail:
        t = curve([(cx + r * 0.5, cy + r * 0.8), (cx + r * 1.0, cy + r * 1.02), (cx + r * 1.32, cy + r * 0.74), (cx + r * 1.62, cy + r * 0.92)])
        a.lines(t, r * 0.16 + ol * 1.2)
        a.lines(t, r * 0.16, c)
    ball = a.put(a.shape(ell(cx, cy, r)), c, ol)
    inner = a.grow(ball, -ol * 0.4)
    w = max(2.2, r * 0.065)
    for k in (-0.5, -0.18, 0.14, 0.46):  # 감긴 결 세 묶음
        a.lines(curve([(cx - r, cy + r * (k - 0.1)), (cx - r * 0.2, cy + r * (k - 0.34)), (cx + r * 0.5, cy + r * (k - 0.62))]), w, d, clip=inner)
    over = a.shape(curve([(cx - r * 0.2, cy + r * 1.1), (cx - r * 0.12, cy + r * 0.2), (cx + r * 0.5, cy - r * 0.45), (cx + r * 1.1, cy - r * 0.5), (cx + r * 1.2, cy + r * 1.1)], closed=True)) & inner
    a.flat(over, c)
    a.lines(curve([(cx - r * 0.16, cy + r * 1.05), (cx - r * 0.08, cy + r * 0.2), (cx + r * 0.5, cy - r * 0.42), (cx + r * 1.1, cy - r * 0.5)]), w, d, clip=inner)
    for k in (0.26, 0.5, 0.74):
        a.lines(curve([(cx - r * 0.16 + r * k, cy + r * 1.05), (cx - r * 0.08 + r * k, cy + r * (0.2 + k * 0.4)), (cx + r * (0.5 + k * 0.4), cy + r * (-0.42 + k)), (cx + r * 1.1, cy + r * (-0.5 + k))]), w, d, clip=inner)


@sprite("SPR_Yarn_Ball", "Props")
def yarn_ball():
    """구르는 공. 가운데 피벗이고 게임이 돌린다 (꼬리 실은 없다)."""
    a = Art(116, 116, seed=101, wob=0.5)
    yarn(a, 58, 58, 51, tail=False)
    return a


@sprite("SPR_Yarn_Unravelled", "Props")
def yarn_done():
    """풀린 털실: 바닥의 실 한 가닥."""
    a = Art(170, 80, seed=102)
    t = curve([(14, 46), (38, 20), (64, 34), (48, 60), (30, 46), (70, 18), (102, 30), (92, 60), (72, 48), (112, 24), (138, 44), (156, 30)])
    a.lines(t, 11)
    a.lines(t, 5.6, "#f2909f")
    return a


# ---------- 상자 ----------

def worn_box(a, dent=0):
    a.put(a.shape([(16, 112), (2, 132), (36, 138), (48, 114)], r=2), CARD_L)
    a.put(a.shape([(144, 112), (158, 132), (124, 138), (112, 114)], r=2), CARD_L)
    top = [(22, 28), (138, 28), (150, 48), (10, 48)] if not dent else [(24, 32), (66, 24), (92, 34), (136, 22), (150, 48), (10, 48)]
    a.put(a.shape(top), CARD_L)
    side = [(10, 48), (150, 48), (146, 122), (14, 122)] if not dent else [(10, 48), (150, 48), (140, 84), (147, 122), (14, 122), (22, 88)]
    f = a.put(a.shape(side, r=2), CARD)
    inner = a.grow(f, -OL * 0.4)
    a.flat(a.shape(rect(70, 26, 90, 48)), TAPE)
    a.flat(a.shape(rect(70, 48, 90, 62)), TAPE, clip=inner)
    a.lines([(10, 48), (150, 48)], 2.6)
    slot = a.put(a.shape(rect(32, 70, 128, 98, 12)), "#3a323f", 3.0)
    for x in (60, 100):
        a.flat(a.shape(ell(x, 84, 11)), "#fff6e3", clip=slot)
        a.flat(a.shape(ell(x, 85, 6.5)), INK, clip=slot)
    paw(a, 124, 110, 8, CARD_D)
    if dent:
        a.lines([(22, 88), (40, 104), (36, 114)], 2.6, CARD_D, clip=inner)
        a.lines([(140, 62), (126, 58), (120, 64)], 2.6, CARD_D, clip=inner)


@sprite("SPR_Box_Worn", "Props", pivot=(0.5, 10 / 146))
def box_worn():
    """고양이가 뒤집어쓴 상자. 고양이 그림 앞에 얹는다 (눈구멍으로 눈이 보인다)."""
    a = Art(160, 146, seed=103, wob=0.7)
    worn_box(a)
    return a


@sprite("SPR_Box_Dented", "Props", pivot=(0.5, 10 / 146))
def box_dented():
    a = Art(160, 146, seed=104, wob=0.7)
    worn_box(a, 1)
    return a


@sprite("SPR_Box_Scrap", "Props")
def box_scrap():
    """벗겨질 때 튀는 골판지 조각."""
    a = Art(60, 50, seed=105)
    a.put(a.shape([(8, 14), (36, 6), (52, 22), (44, 42), (22, 36), (14, 42)], r=2), CARD)
    a.lines([(18, 18), (40, 28)], 2.2, CARD_D)
    return a


# ---------- 용수철 발판 ----------

def spring(a, cx, base, lift, s=1.0, shade=True):
    """발판: 바닥 원판, 용수철, 윗판. lift 는 윗판이 올라간 높이."""
    if shade:
        a.flat(a.shape(ell(cx, base - 4 * s, 62 * s, 22 * s)), INK, 0.22)
    a.put(a.shape(ell(cx, base - 16 * s, 46 * s, 17 * s)), "#8e86a0")
    n = 3
    for i in range(n):
        y = base - 20 * s - lift * (i + 0.5) / n
        a.lines(ell(cx, y, 30 * s, 10 * s), 10 * s + 2, INK, closed=True)
        a.lines(ell(cx, y, 30 * s, 10 * s), 5 * s, "#dfe5ea", closed=True)
    y = base - 22 * s - lift
    a.put(a.shape(ell(cx, y, 60 * s, 25 * s), rect(cx - 60 * s, y - 10 * s, cx + 60 * s, y), ell(cx, y - 10 * s, 60 * s, 25 * s)), "#c98fb4")
    a.put(a.shape(ell(cx, y - 10 * s, 60 * s, 25 * s)), "#f3c4de")
    return y - 10 * s


@sprite("SPR_Spring_Idle", "Props", pivot=(0.5, 40 / 114))
def spring_idle():
    a = Art(140, 114, seed=106, wob=0.5)
    spring(a, 70, 92, 16)
    return a


@sprite("SPR_Spring_Popped", "Props", pivot=(0.5, 40 / 174))
def spring_popped():
    a = Art(140, 174, seed=107, wob=0.5)
    spring(a, 70, 152, 74)
    return a


@sprite("SPR_Spring_Arrow", "Props")
def spring_arrow():
    """윗판에 얹는 화살표 (위에서 본 모양, 위쪽이 앞). 세로로 0.42 배 눌린 부모 밑에서 돌리면 판에 붙어 보인다."""
    a = Art(80, 80, seed=108, wob=0.4)
    a.put(a.shape([(40, 8), (70, 42), (52, 42), (52, 72), (28, 72), (28, 42), (10, 42)], r=3), "#fff6e3", 3.4)
    return a


# ---------- 오이 ----------

def cucumber(a, cx, cy, s, deg=-8):
    a.push(cx, cy, deg, s, s)
    body = curve([(-58, -4), (-50, -19), (-20, -20), (16, -17), (48, -24), (62, -10), (56, 8), (22, 17), (-18, 16), (-50, 14)], closed=True)
    m = a.put(a.shape(body), "#86bf62")
    inner = a.grow(m, -OL * 0.4)
    for y0 in (-9, 3):
        a.lines(curve([(-48, y0), (-16, y0 - 2), (18, y0), (52, y0 - 7)]), 4.2, "#5f9a49", clip=inner)
    for x, y in ((-34, -13), (-8, -12), (20, -10), (40, -15), (-26, 9), (4, 10), (32, 5)):
        a.flat(a.shape(ell(x, y, 2.8)), "#cfe8a4", clip=inner)
    a.put(a.shape(ell(64, -14, 7, 6)), "#b7d98a", 3.0)
    a.pop()


@sprite("SPR_Cucumber_Idle", "Props", pivot=(0.5, 22 / 72))
def cucumber_idle():
    """오이. 아무 짓도 하지 않는다."""
    a = Art(150, 72, seed=109, wob=0.6)
    a.flat(a.shape(ell(74, 54, 62, 11)), INK, 0.22)
    cucumber(a, 74, 36, 1.0)
    return a


# ---------- 로봇 청소기 ----------

def vacuum(a, cx, cy, s, body, body_l, mood, shade=True):
    """둥근 원판 청소기. 앞(아래)을 보고 있고, 표시등 둘과 흡입구가 얼굴처럼 보인다."""
    if shade:
        a.flat(a.shape(ell(cx, cy + 30 * s, 72 * s, 30 * s)), INK, 0.22)
    for x in (-58, 58):  # 옆 솔
        for d in (-26, 0, 26):
            a.push(cx + x * s, cy + 26 * s, (d if x > 0 else 180 - d))
            a.lines([(0, 0), (22 * s, 0)], 3.2)
            a.pop()
    low = a.put(a.shape(ell(cx, cy + 16 * s, 70 * s, 38 * s), rect(cx - 70 * s, cy - 4 * s, cx + 70 * s, cy + 16 * s), ell(cx, cy - 4 * s, 70 * s, 38 * s)), "#6f6980")
    a.put(a.shape(ell(cx, cy - 6 * s, 70 * s, 38 * s)), body)
    a.put(a.shape(ell(cx, cy - 16 * s, 34 * s, 15 * s)), body_l, 2.6)
    a.put(a.shape(ell(cx, cy - 18 * s, 11 * s, 5.5 * s)), GOLD, 2.2)
    for x in (-26, 26):
        a.put(a.shape(ell(cx + x * s, cy + 15 * s, 9 * s, 7.5 * s)), "#fff6e3", 2.4)
        a.flat(a.shape(ell(cx + x * s, cy + 16 * s, 4.2 * s)), INK)
        if mood == "stern":
            k = 1 if x < 0 else -1
            a.lines([(cx + x * s - 10 * s * k, cy + 4 * s), (cx + x * s + 10 * s * k, cy + 9 * s)], 3.4)
    a.lines([(cx - 11 * s, cy + 34 * s), (cx + 11 * s, cy + 34 * s)], 3.6, "#d9d4e3")


@sprite("SPR_Vacuum_Ride", "Props", pivot=(0.5, 40 / 130))
def vacuum_ride():
    """소품 청소기 (고양이가 올라탄다)."""
    a = Art(176, 130, seed=110, wob=0.4)
    vacuum(a, 88, 62, 1.0, "#d8ecf2", "#f4fbfc", "calm")
    return a


# ---------- 생선 깃발 ----------

def flag(a, phase):
    a.put(a.shape(rect(14, 12, 23, 150, 4)), "#b8895c", 3.4)
    a.put(a.shape(ell(18.5, 11, 8)), GOLD, 3.2)
    xs = np.linspace(22, 118, 15)
    amp = lambda x: 7 * math.sin((x - 22) / 96 * math.pi * 1.8 + phase) * (x - 22) / 96
    top = [(x, 22 + amp(x)) for x in xs]
    bot = [(x, 86 + amp(x)) for x in xs[::-1]]
    cloth = a.put(a.shape(top + [(102, 54 + amp(102))] + bot), GOLD)
    inner = a.grow(cloth, -OL * 0.4)
    a.flat(a.shape([(x, 22 + amp(x)) for x in xs] + [(x, 30 + amp(x)) for x in xs[::-1]]), GOLD_L, clip=inner)
    fish_body(a, 60, 55 + amp(60), 25, "#7dbdd6", "#e6f3f2", deg=math.degrees(math.atan2(amp(80) - amp(40), 40)), ol=2.8)


@sprite("SPR_FishFlag_A", "Props", pivot=(18.5 / 126, 4 / 156))
def flag_a():
    a = Art(126, 156, seed=111, wob=0.4)
    flag(a, 0.2)
    return a


@sprite("SPR_FishFlag_B", "Props", pivot=(18.5 / 126, 4 / 156))
def flag_b():
    a = Art(126, 156, seed=111, wob=0.4)
    flag(a, 0.2 + math.pi)
    return a


# ---------- 아이콘 (128², 가운데 피벗) ----------

@sprite("SPR_Icon_Yarn", "UI")
def icon_yarn():
    a = Art(128, 128, seed=121, wob=0.5)
    yarn(a, 54, 58, 41)
    return a


@sprite("SPR_Icon_Box", "UI")
def icon_box():
    a = Art(128, 128, seed=122, wob=0.5)
    a.push(5.6, 4, 0, 0.73, 0.73)
    worn_box(a)
    a.pop()
    return a


@sprite("SPR_Icon_Spring", "UI")
def icon_spring():
    a = Art(128, 128, seed=123, wob=0.5)
    y = spring(a, 64, 116, 34, 0.86, shade=False)
    a.push(64, y - 22, 0, 0.72, 0.72)
    a.put(a.shape([(0, -34), (30, 0), (13, 0), (13, 30), (-13, 30), (-13, 0), (-30, 0)], r=3), CREAM)
    a.pop()
    return a


@sprite("SPR_Icon_Cucumber", "UI")
def icon_cucumber():
    a = Art(128, 128, seed=124, wob=0.5)
    cucumber(a, 62, 66, 0.86, -32)
    return a


@sprite("SPR_Icon_Vacuum", "UI")
def icon_vacuum():
    a = Art(128, 128, seed=125, wob=0.4)
    vacuum(a, 64, 56, 0.74, "#d8ecf2", "#f4fbfc", "calm", shade=False)
    return a


# ---------- 편 표시 ----------

@sprite("SPR_TeamRing_Ally", "Fx")
def ring_ally():
    """우리 편: 이어진 고리. 발밑에 깐다."""
    a = Art(164, 92, wob=0)
    a.lines(ell(82, 46, 72, 36), 13, INK, closed=True)
    a.lines(ell(82, 46, 72, 36), 8, ALLY, closed=True)
    return a


@sprite("SPR_TeamRing_Enemy", "Fx")
def ring_enemy():
    """상대 편: 끊긴 고리 (토막 여섯)."""
    a = Art(164, 92, wob=0)
    for i in range(6):
        arc = ell(82, 46, 72, 36, 12, i * 60 + 12, i * 60 + 48)
        a.lines(arc, 13)
    for i in range(6):
        a.lines(ell(82, 46, 72, 36, 12, i * 60 + 12, i * 60 + 48), 8, ENEMY)
    return a


@sprite("SPR_PlayerArrow_Idle", "Fx", pivot=(0.5, 0.0))
def my_arrow():
    """내 고양이 머리 위의 화살."""
    a = Art(56, 48, seed=131, wob=0.3)
    a.put(a.shape([(8, 10), (48, 10), (28, 40)], r=4), CREAM)
    return a


@sprite("SPR_PartnerMark_Idle", "Fx", pivot=(0.5, 8 / 92))
def partner_mark():
    """짝꿍이 맡은 틈의 표식: 작은 하늘색 발자국 깃발."""
    a = Art(76, 92, seed=132, wob=0.5)
    a.flat(a.shape(ell(20, 84, 16, 5)), INK, 0.22)
    a.put(a.shape(rect(16, 8, 24, 84, 3)), "#b8895c", 3.2)
    a.put(a.shape([(23, 12), (68, 14), (60, 32), (68, 50), (23, 48)], r=2), ALLY_L)
    paw(a, 41, 32, 12, ALLY)
    return a


@sprite("SPR_Grit_Empty", "Fx")
def grit_empty():
    a = Art(48, 48, wob=0)
    a.put(a.shape(ell(24, 24, 14)), "#8d8794", 3.6)
    a.flat(a.shape(ell(24, 24, 7)), "#a9a3af")
    return a


@sprite("SPR_Grit_Full", "Fx")
def grit_full():
    """찬 칸: 털이 곤두선 모양이라 색을 못 봐도 빈 칸과 갈린다."""
    a = Art(48, 48, wob=0)
    a.put(a.shape(star(24, 24, 21, 13, 8), r=1.0), GOLD, 3.6)
    a.flat(a.shape(ell(24, 24, 8)), CORAL)
    return a


@sprite("SPR_Grit_Aura", "Fx")
def grit_aura():
    """세 칸이 찬 깃발 고양이 뒤에 까는 곤두선 털."""
    a = Art(250, 240, seed=133, wob=0.5)
    a.put(a.shape(star(125, 120, 112, 84, 18, jitter=0.06, seed=3), r=1.5), GOLD)
    a.flat(a.shape(star(125, 120, 92, 74, 18, jitter=0.05, seed=4), r=1.5), GOLD_L)
    return a


# ---------- 맞은 자리 ----------

@sprite("SPR_HitStar_Big", "Fx")
def star_big():
    a = Art(190, 190, seed=141, wob=0.6)
    a.put(a.shape(star(95, 95, 86, 48, 9, jitter=0.12, seed=2), r=2), GOLD, 4.6)
    a.flat(a.shape(star(95, 95, 56, 32, 9, jitter=0.1, seed=5), r=2), CREAM)
    return a


@sprite("SPR_HitStar_Small", "Fx")
def star_small():
    """다섯 꼭지 별. 어지러울 때 머리 위를 도는 별로도 쓴다."""
    a = Art(64, 64, seed=142, wob=0.3)
    a.put(a.shape(star(32, 34, 27, 13.5, 5), r=2.5), GOLD)
    return a


def puff(name, seed, balls, col):
    @sprite(name, "Fx")
    def make():
        a = Art(120, 90, seed=seed, wob=0.6)
        a.put(a.shape(*[ell(*b) for b in balls]), col, 3.4, "#6f6878")
        return a
    return make


puff("SPR_Dust_1", 143, [(34, 56, 20), (60, 44, 24), (86, 56, 19), (60, 62, 20)], CREAM)
puff("SPR_Dust_2", 144, [(26, 56, 16), (56, 34, 19), (90, 50, 17)], CREAM)
puff("SPR_Dust_3", 145, [(20, 48, 9), (58, 24, 11), (98, 44, 9)], CREAM)


@sprite("SPR_SpeedLine_Idle", "Fx")
def speed_line():
    """추격 본능의 속도선. 위로 달릴 때의 방향, 게임이 돌린다."""
    a = Art(90, 150, seed=146, wob=0.6)
    for x, y0, y1 in ((16, 46, 120), (45, 12, 142), (74, 40, 108)):
        a.flat(a.shape([(x - 5, y0 + 6), (x, y0), (x + 5, y0 + 6), (x + 1.2, y1), (x - 1.2, y1)]), CREAM, 0.85)
    return a


@sprite("SPR_WordSticker_Burst", "Fx")
def word_burst():
    """의성어 딱지 바탕 (세게 맞음). 가운데 190×90 이 글자 자리다."""
    a = Art(300, 200, seed=147, wob=0.8)
    pts = [(150 + (x - 95) * 1.52, 100 + (y - 95) * 0.98) for x, y in star(95, 95, 90, 66, 14, jitter=0.1, seed=8)]
    a.put(a.shape(pts, r=2), INK, 3)
    a.put(a.shape([(150 + (x - 150) * 0.95, 98 + (y - 100) * 0.93) for x, y in pts], r=2), GOLD, 0)
    a.flat(a.shape([(150 + (x - 150) * 0.8, 98 + (y - 100) * 0.76) for x, y in pts], r=2), CREAM)
    return a


@sprite("SPR_WordSticker_Puff", "Fx")
def word_puff():
    """의성어 딱지 바탕 (헛손질, 맞부딪침). 가운데 150×70 이 글자 자리다."""
    a = Art(240, 150, seed=148, wob=0.8)
    a.put(a.shape(*[ell(*b) for b in ((60, 76, 42, 38), (106, 52, 46, 38), (158, 56, 44, 38), (186, 84, 40, 36), (140, 102, 48, 34), (88, 102, 44, 34))]), CREAM, 4.6)
    return a


@sprite("SPR_Warning_Idle", "Fx")
def warning():
    """장치가 오기 전의 알림 (느낌표 하나)."""
    a = Art(96, 92, seed=149, wob=0.4)
    a.put(a.shape([(48, 8), (90, 82), (6, 82)], r=7), GOLD, 4.2)
    a.flat(a.shape([(42, 32), (54, 32), (51, 58), (45, 58)], r=1), INK)
    a.flat(a.shape(ell(48, 68, 5)), INK)
    return a


# 소품의 위험한 자리 (허브 §8). 놓은 쪽도 당하므로 편의 색이 아니라 따로 정한 붉은색이고, 끊긴 선이라 색을 못 봐도 편 고리와 갈린다.
DANGER, DANGER_L = "#ef5d5d", "#ffb0a6"


@sprite("SPR_DangerZone_Ring", "Fx")
def danger_ring():
    """반지름 1.2 u 의 둥근 자리. 바닥에 깔고 실제 거리에 맞춰 늘인다."""
    a = Art(264, 264, wob=0)
    a.flat(a.shape(ell(132, 132, 120)), DANGER, 0.17)
    for ol, c in ((12, INK), (7.4, DANGER)):
        for i in range(10):
            a.lines(ell(132, 132, 117, 117, 10, i * 36 + 7, i * 36 + 29), ol, c)
    return a


@sprite("SPR_DangerDash_Idle", "Fx")
def danger_dash():
    """털실이 굴러갈 길의 토막 하나 (위쪽이 앞)."""
    a = Art(36, 48, wob=0)
    for ol, c in ((15, INK), (9.4, DANGER_L)):
        a.lines([(8, 30), (18, 18), (28, 30)], ol, c)
    return a


@sprite("SPR_FrontGuard_Arc", "Fx")
def front_guard():
    """상자와 청소기의 튕겨 내는 정면: 위쪽을 가운데로 좌우 60° 의 활. 바닥에 깔고 보는 쪽으로 돌린다."""
    a = Art(220, 220, wob=0)
    for ol, c in ((17, INK), (11, CREAM)):
        a.lines(ell(110, 110, 98, 98, 24, 213, 327), ol, c)
    a.lines(ell(110, 110, 80, 80, 24, 230, 310), 10, INK)
    a.lines(ell(110, 110, 80, 80, 24, 230, 310), 5, GOLD)
    return a


@sprite("SPR_EdgeArrow_Idle", "Fx")
def edge_arrow():
    """화면 밖을 가리키는 가장자리 화살 (흰 몸, 게임이 편 색을 곱한다)."""
    a = Art(72, 72, seed=150, wob=0.3)
    a.put(a.shape([(36, 8), (64, 60), (36, 48), (8, 60)], r=3), "#ffffff", 4.2)
    return a


@sprite("SPR_Shadow_Cat", "Fx")
def shadow_cat():
    a = Art(128, 48, wob=0)
    a.flat(a.shape(ell(64, 24, 58, 19)), INK, 0.26)
    return a


@sprite("SPR_Confetti_FishBone", "Fx")
def confetti_bone():
    a = Art(64, 36, seed=151, wob=0.4)
    for ol, c in ((8.4, INK), (3.6, CREAM)):
        a.lines([(12, 18), (48, 18)], ol, c)
        for x in (24, 33, 42):
            a.lines([(x, 10), (x, 26)], ol * 0.9, c)
        a.lines([(48, 18), (57, 9)], ol, c)
        a.lines([(48, 18), (57, 27)], ol, c)
        a.flat(a.shape(ell(13, 18, 7 + (3 if c == INK else 0), 7 + (2 if c == INK else 0))), c)
    a.flat(a.shape(ell(11, 17, 2)), INK)
    return a


def _confetti(name, c, seed):
    @sprite(name, "Fx")
    def make():
        a = Art(30, 24, seed=seed, wob=0.3)
        a.put(a.shape([(5, 7), (23, 4), (26, 16), (8, 20)], r=1.5), c, 2.8)
        return a


_confetti("SPR_Confetti_Pink", CORAL_L, 152)
_confetti("SPR_Confetti_Mint", "#bfe0d2", 153)


@sprite("SPR_RecordLine_Idle", "Fx", border=(10, 0, 10, 0), tiled=True)
def record_line():
    """전반 기록선: 골목을 가로지르는 금색 테이프 (가로로 되풀이)."""
    a = Art(80, 30, wob=0)
    a.flat(a.shape(rect(-10, 3, 90, 27)), INK)
    a.flat(a.shape(rect(-10, 6.4, 90, 23.6)), GOLD)
    for i in range(-1, 3):
        x = 10 + i * 30
        a.flat(a.shape([(x, 23.6), (x + 10, 23.6), (x + 20, 6.4), (x + 10, 6.4)]), CREAM)
    return a


@sprite("SPR_Sparrow_Sit", "Fx", pivot=(0.5, 4 / 64))
def sparrow_sit():
    """전깃줄 관중석의 참새."""
    a = Art(64, 64, seed=154, wob=0.4)
    sparrow(a, 0)
    return a


@sprite("SPR_Sparrow_Hop", "Fx", pivot=(0.5, 4 / 64))
def sparrow_hop():
    a = Art(64, 64, seed=154, wob=0.4)
    sparrow(a, 1)
    return a


def sparrow(a, hop):
    a.lines([(26, 50), (26, 60)], 2.8)
    a.lines([(38, 50), (38, 60)], 2.8)
    if hop:
        a.put(a.shape([(14, 34), (2, 14), (22, 24)], r=2), "#a97c5c", 3.2)
        a.put(a.shape([(50, 34), (62, 14), (42, 24)], r=2), "#a97c5c", 3.2)
    b = a.put(a.shape(ell(32, 32, 21, 20)), "#c99a73", 3.4)
    inner = a.grow(b, -1.4)
    a.flat(a.shape(ell(32, 44, 16, 14)), CREAM, clip=inner)
    if not hop:
        for k in (-1, 1):
            a.put(a.shape(ell(32 + k * 18, 36, 5, 10)), "#a97c5c", 2.6)
    for x in (24, 40):
        a.flat(a.shape(ell(x, 27, 2.8)), INK)
    a.put(a.shape([(28, 31), (36, 31), (32, 38)], r=0.6), GOLD, 2.2)
