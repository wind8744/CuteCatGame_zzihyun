"""생선 시장: 젖은 시멘트, 좌판, 얼음과 생선 상자, 파라솔, 고무 대야, 저울, 전구 줄, 그리고 장화."""
import math

import numpy as np

from art_alley import BASE, CREAM, fish_body, paw, shadow_strip, specks
from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star

CEM, CEM_D, CEM_L = "#a9b5ba", "#98a5ab", "#b7c2c6"
TEAL, TEAL_D, TEAL_L = "#8fc4bd", "#6fa69f", "#c3e2dc"
ICE, ICE_D = "#e4f2f6", "#bcd8e2"
RED, RED_D, RED_L = "#e8877c", "#c96b62", "#f6b5aa"
FISHES = (("#8fb4d0", "#eef4f4"), ("#f2a79b", "#fbe6dc"), ("#a9b8a0", "#eef1e2"))


@sprite("SPR_MarketGround_A", "Market", tiled=True)
def ground_a():
    """시멘트: 물 빠지는 얕은 홈과 얼룩."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), CEM)
    for i, (x, y, rx, ry) in enumerate(((90, 90, 74, 30), (250, 210, 80, 34), (120, 290, 56, 22))):
        a.flat(a.shape(blob(x, y, rx, ry, 40 + i, 0.2)), mix(CEM, CEM_D, 0.28))
    specks(a, 60, (CEM_D, CEM_L), (1.4, 3.0), 23, 350, 350)
    return a


@sprite("SPR_MarketGround_B", "Market", tiled=True)
def ground_b():
    """타일 바닥."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), CEM_D)
    rng = np.random.default_rng(24)
    for r in range(5):
        for c in range(5):
            col = mix(CEM, CEM_L, float(rng.choice([0.1, 0.1, 0.5, 0.8])))
            a.flat(a.shape(rect(c * 70 + 1.8, r * 70 + 1.8, c * 70 + 68.2, r * 70 + 68.2, 5)), col)
    return a


@sprite("SPR_MarketWet_Floor", "Market", border=(50, 50, 50, 50), tiled=True)
def wet():
    """젖은 바닥 (9조각으로 늘린다). 파란 물막과 밝은 테두리로 '미끄럽다' 를 알린다."""
    a = Art(200, 200, wob=0)
    a.flat(a.shape(rect(4, 4, 196, 196, 44)), "#cfe0e6", 0.8)
    a.erase(a.shape(rect(9, 9, 191, 191, 40)))
    a.flat(a.shape(rect(9, 9, 191, 191, 40)), "#7fa9bd", 0.62)
    return a


@sprite("SPR_MarketWet_Shine", "Market")
def wet_shine():
    """젖은 바닥에 흩어 놓는 물결 빛."""
    a = Art(120, 60, seed=311, wob=0.8)
    for x, y, w in ((14, 18, 60), (48, 36, 58), (20, 50, 26)):
        a.flat(a.line(curve([(x, y), (x + w / 2, y - 5), (x + w, y)]), 6), "#dcecf0", 0.8)
    return a


# ---------- 좌판 (길목 벽) ----------

@sprite("SPR_MarketChoke_Stall", "Market", pivot=(0.5, BASE / 148), border=(20, 0, 20, 0), tiled=True)
def stall():
    """좌판: 얼음 위의 생선과 줄무늬 천. 가운데 160 px 이 되풀이된다."""
    a = Art(200, 148, wob=0)
    w, yb = 200, 148 - BASE
    shadow_strip(a, 2, w - 2, yb)
    a.flat(a.shape(rect(1, 4, w - 1, yb, 8)), INK)
    cloth = a.shape(rect(1 + OL, 76, w - 1 - OL, yb - OL, (0, 0, 4, 4)))
    a.flat(cloth, CREAM)
    for i in range(-1, 6):
        a.flat(a.shape(rect(20 + i * 40, 70, 40 + i * 40, yb)), TEAL, clip=cloth)
    top = a.shape(rect(1 + OL, 4 + OL, w - 1 - OL, 70, 5))
    a.flat(top, "#d7b285")
    bed = a.shape(rect(11, 15, w - 11, 64, 8))
    a.flat(bed, ICE)
    for i in range(-1, 11):
        x = 20 + i * 20
        a.flat(a.shape([(x, 24 + (i % 2) * 18), (x + 9, 19 + (i % 2) * 18), (x + 15, 27 + (i % 2) * 18), (x + 6, 33 + (i % 2) * 18)]), ICE_D, clip=bed)
    for k, x in enumerate((60, 140)):
        fish_body(a, x - 2, 40, 27, *FISHES[k], ol=2.8)
    return a


# ---------- 시장의 물건 ----------

@sprite("SPR_Market_FishBox", "Market", pivot=(0.5, 8 / 116))
def fish_box():
    """스티로폼 상자에 얼음과 생선 머리 셋."""
    a = Art(150, 116, seed=312)
    a.flat(a.shape(ell(75, 105, 66, 8)), INK, 0.22)
    a.put(a.shape(rect(12, 30, 138, 70, 8)), ICE)
    for x, c in ((40, FISHES[0]), (76, FISHES[1]), (112, FISHES[0])):
        m = a.put(a.shape(curve([(x - 17, 64), (x - 14, 30), (x, 14), (x + 14, 30), (x + 17, 64)]) + [(x, 70)]), c[0], 3.2)
        a.flat(a.shape(ell(x, 58, 12, 18)), c[1], clip=a.grow(m, -2))
        for d in (-7, 7):
            a.flat(a.shape(ell(x + d, 33, 2.6)), INK)
    a.put(a.shape(rect(8, 54, 142, 108, 7)), "#ffffff")
    a.put(a.shape(rect(4, 50, 146, 66, 6)), "#f1f6f7")
    a.lines([(30, 88), (70, 88)], 4, ICE_D)
    return a


@sprite("SPR_Market_Crate", "Market", pivot=(0.5, 8 / 108))
def crate():
    """쌓아 둔 파란 플라스틱 상자 둘."""
    a = Art(136, 108, seed=313)
    a.flat(a.shape(ell(68, 98, 60, 8)), INK, 0.22)
    for y, c, d in ((56, "#86a9d0", "#6486ad"), (14, "#9cbcdf", "#7698bf")):
        m = a.put(a.shape(rect(8, y, 128, y + 44, 5)), c)
        for i in range(5):
            a.flat(a.shape(rect(18 + i * 21, y + 18, 32 + i * 21, y + 34, 3)), d, clip=m)
        a.lines([(10, y + 10), (126, y + 10)], 2.6, d)
    return a


@sprite("SPR_Market_Basin", "Market", pivot=(0.5, 8 / 112))
def basin():
    """빨간 고무 대야. 문어 한 마리가 내다본다."""
    a = Art(156, 112, seed=314)
    a.flat(a.shape(ell(78, 100, 62, 9)), INK, 0.22)
    a.put(a.shape([(14, 56), (142, 56), (126, 102), (30, 102)], r=8), RED)
    a.put(a.shape(ell(78, 56, 69, 20)), RED_L)
    water = a.put(a.shape(ell(78, 57, 58, 14)), "#a9cfdc", 2.6)
    head = a.put(a.shape(curve([(54, 60), (50, 30), (78, 10), (106, 30), (102, 60)]) + [(78, 66)]), "#d9a3c4")
    for x in (68, 90):
        a.put(a.shape(ell(x, 40, 7, 8)), CREAM, 2.2)
        a.flat(a.shape(ell(x + 1, 42, 3.4)), INK)
    a.put(a.shape(ell(79, 54, 5.5, 5)), "#b97fa3", 2.2)
    arm = curve([(112, 58), (128, 46), (140, 58), (134, 70)])
    a.lines(arm, 14)
    a.lines(arm, 7.6, "#d9a3c4")
    return a


@sprite("SPR_Market_Scale", "Market", pivot=(0.5, 8 / 150))
def scale():
    """접시 저울. 생선 한 마리가 올라가 바늘이 넘어갔다."""
    a = Art(120, 150, seed=315)
    a.push(0, 14)
    a.flat(a.shape(ell(60, 126, 44, 7)), INK, 0.22)
    a.put(a.shape([(24, 60), (96, 60), (106, 128), (14, 128)], r=6), TEAL)
    a.put(a.shape(ell(60, 94, 27)), CREAM, 3.2)
    for i in range(8):
        t = math.radians(i * 45)
        a.lines([(60 + 19 * math.cos(t), 94 + 19 * math.sin(t)), (60 + 23 * math.cos(t), 94 + 23 * math.sin(t))], 2.4)
    a.lines([(60, 94), (73, 81)], 4, "#e0685c")
    a.flat(a.shape(ell(60, 94, 4)), INK)
    a.put(a.shape(rect(52, 44, 68, 62)), "#9aa5ab", 3.2)
    fish_body(a, 56, 24, 33, *FISHES[1], ol=3.2)
    a.put(a.shape(curve([(6, 36), (60, 43), (114, 36)]) + curve([(104, 50), (60, 55), (16, 50)])), "#dfe5ea")
    a.pop()
    return a


@sprite("SPR_Market_Parasol", "Market", pivot=(0.5, 0.5))
def parasol():
    """위에서 비스듬히 본 파라솔. 좌판 바깥쪽에만 둔다 (고양이를 가리지 않게)."""
    a = Art(310, 230, seed=316, wob=0.7)
    n, cx, cy, rx, ry = 10, 155, 116, 146, 104
    tip = (cx, cy - 18)
    rim = []
    for i in range(n):
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        p0, p1 = (cx + rx * math.cos(a0), cy + ry * math.sin(a0)), (cx + rx * math.cos(a1), cy + ry * math.sin(a1))
        am = (a0 + a1) / 2
        mid = (cx + rx * 1.0 * math.cos(am), cy + ry * 1.0 * math.sin(am))
        rim.append([tip, p0] + curve([p0, mid, p1]))
    a.put(a.shape(*rim), CREAM)
    for i, seg in enumerate(rim):
        a.put(a.shape(seg), RED if i % 2 == 0 else CREAM, 3.0)
    a.put(a.shape(ell(*tip, 12, 10)), "#ffd977", 3.2)
    return a


@sprite("SPR_Market_Bulbs", "Market", pivot=(0.5, 1.0), tiled=True)
def bulbs():
    """전구 줄 (가로로 되풀이, 고양이보다 앞)."""
    a = Art(240, 84, wrap="x", wob=0)
    cord = [(x, 10 + 14 * math.sin(math.pi * (x % 240) / 240)) for x in range(0, 241, 6)]
    a.lines(cord, 4)
    for x in (40, 120, 200):
        y = 10 + 14 * math.sin(math.pi * x / 240)
        a.put(a.shape(rect(x - 7, y, x + 7, y + 14, 2)), "#6f6980", 3)
        a.put(a.shape(ell(x, y + 28, 14, 16)), "#ffe39a", 3.4)
        a.lines(curve([(x - 5, y + 30), (x, y + 24), (x + 5, y + 30)]), 2.2, "#e0a94a")
    return a


@sprite("SPR_Market_IcePile", "Market", pivot=(0.5, 8 / 76))
def ice_pile():
    a = Art(128, 76, seed=317)
    a.flat(a.shape(ell(64, 66, 56, 7)), INK, 0.22)
    for x, y, s, d in ((34, 48, 20, 8), (92, 50, 19, -10), (62, 34, 22, 16), (62, 56, 16, -4)):
        a.push(x, y, d)
        a.put(a.shape(rect(-s, -s * 0.8, s, s * 0.8, 4)), ICE)
        a.lines([(-s * 0.5, -s * 0.3), (s * 0.1, -s * 0.5)], 3, "#ffffff")
        a.pop()
    return a


@sprite("SPR_Market_Bell", "Market")
def bell():
    """장화가 오기 전에 흔들리는 종."""
    a = Art(72, 80, seed=318, wob=0.4)
    a.put(a.shape(ell(36, 66, 8)), "#e0a94a", 3.2)
    a.put(a.shape(curve([(10, 60), (18, 30), (36, 14), (54, 30), (62, 60)])), "#ffd45e")
    a.put(a.shape(rect(6, 54, 66, 66, 5)), "#ffe39a", 3.2)
    a.put(a.shape(ell(36, 11, 6)), "#e0a94a", 3.2)
    return a


# ---------- 장화 ----------

@sprite("SPR_Boot_Stand", "Market", pivot=(0.5, 12 / 300))
def boot():
    """사람의 고무장화 한 짝 (오른쪽을 본 옆모습, 위는 화면 밖으로 이어지는 바지). 게임이 좌우로 뒤집고 번갈아 든다."""
    a = Art(220, 300, seed=319, wob=0.7)
    trouser = a.put(a.shape([(44, -20), (136, -20), (128, 74), (52, 74)]), "#8b97b4")
    a.lines([(92, -20), (90, 40)], 2.6, "#6f7b98", clip=trouser)
    leg = curve([(42, 62), (48, 130), (40, 196), (28, 238), (30, 268)]) + [(34, 278), (196, 278)] + curve([(206, 262), (196, 232), (160, 214), (134, 190), (132, 130), (138, 62)])
    b = a.put(a.shape(leg, r=3), "#ef8f7f")
    inner = a.grow(b, -OL * 0.4)
    a.lines(curve([(110, 196), (124, 212), (116, 230)]), 2.8, "#cf6f62", clip=inner)
    a.put(a.shape(rect(38, 56, 142, 80, 8)), "#f8bcae")
    a.put(a.shape(rect(24, 266, 204, 288, 7)), "#6f5560")
    for x in range(46, 196, 24):
        a.lines([(x, 277), (x + 9, 277)], 3.2, "#97788a")
    return a


@sprite("SPR_Boot_Shadow", "Market")
def boot_shadow():
    """장화보다 1초 먼저 오는 그림자."""
    a = Art(300, 100, wob=0)
    a.flat(a.shape(ell(150, 50, 140, 42)), INK, 0.34)
    return a


# ---------- 통로 밖 (왼쪽 기준) ----------

def edge(a, c, d):
    """통로 쪽 좌판 테두리: 나무턱과 줄무늬 천."""
    a.flat(a.shape(rect(166, -20, 220, 620)), INK)
    a.flat(a.shape(rect(169.6, -20, 196, 620)), "#d7b285")
    for y in range(40, 600, 80):
        a.lines([(170, y), (196, y)], 2.2, "#b8925f")
    cloth = a.shape(rect(199, -20, 216.4, 620))
    a.flat(cloth, CREAM)
    for y in range(-40, 640, 40):
        a.flat(a.shape(rect(199, y, 217, y + 20)), c, clip=cloth)


def market_side(seed, c=TEAL):
    a = Art(220, 600, wrap="y", wob=0)
    a.flat(a.shape(rect(-20, -20, 240, 620)), "#9fb0b0")
    return a


def ice_bed(a, x0, y0, x1, y1, seed):
    a.put(a.shape(rect(x0, y0, x1, y1, 8)), "#d7b285")
    bed = a.put(a.shape(rect(x0 + 9, y0 + 9, x1 - 9, y1 - 9, 6)), ICE, 2.4, "#b8925f")
    rng = np.random.default_rng(seed)
    for _ in range(int((y1 - y0) / 9)):
        x, y = rng.uniform(x0 + 10, x1 - 20), rng.uniform(y0 + 10, y1 - 16)
        a.flat(a.shape([(x, y + 4), (x + 8, y), (x + 13, y + 7), (x + 5, y + 12)]), ICE_D, clip=bed)
    return bed


@sprite("SPR_MarketSide_A", "Market", tiled=True)
def side_a():
    """생선 좌판."""
    a = market_side(1)
    ice_bed(a, -20, 40, 156, 330, 4)
    for i in range(4):
        fish_body(a, 72, 80 + i * 64, 46, *FISHES[i % 3], deg=-6 if i % 2 else 5, ol=3.4)
    ice_bed(a, -20, 366, 156, 560, 5)
    for x, y in ((34, 412), (92, 420), (50, 470), (112, 480), (38, 524), (96, 530)):  # 조개
        a.put(a.shape(curve([(x - 22, y + 8), (x - 16, y - 12), (x, y - 20), (x + 16, y - 12), (x + 22, y + 8), (x, y + 18)], closed=True)), "#e2c3a4", 3)
        for d in (-9, 0, 9):
            a.lines([(x + d * 0.3, y + 12), (x + d, y - 12)], 2.2, "#b8925f")
    edge(a, TEAL, TEAL_D)
    return a


@sprite("SPR_MarketSide_B", "Market", tiled=True)
def side_b():
    """차양 두 장."""
    a = market_side(2)
    for y0, y1, c in ((30, 300, RED), (340, 570, "#8fb4d0")):
        m = a.put(a.shape(rect(-20, y0, 150, y1, 6)), CREAM)
        inner = a.grow(m, -OL * 0.4)
        for y in range(y0, y1, 54):
            a.flat(a.shape(rect(-20, y, 150, y + 27)), c, clip=inner)
        a.lines([(122, y0 + 2), (122, y1 - 2)], 2.6, clip=inner)
    edge(a, RED, RED_D)
    return a


@sprite("SPR_MarketSide_C", "Market", tiled=True)
def side_c():
    """수조와 대야."""
    a = market_side(3)
    a.put(a.shape(rect(-20, 40, 152, 300, 10)), "#7f949c")
    water = a.put(a.shape(rect(-20, 54, 138, 286, 6)), "#9fcbd8", 3)
    for x, y, k, f in ((46, 100, 0, 1), (90, 168, 1, -1), (40, 236, 2, 1)):
        fish_body(a, x, y, 27, *FISHES[k], flip=f, ol=3)
    for x, y in ((104, 92), (112, 74), (24, 176)):
        a.lines(ell(x, y, 6), 2.6, "#e4f2f6", closed=True)
    for x, y, r in ((46, 388, 42), (104, 480, 46)):
        a.put(a.shape(ell(x, y, r, r * 0.86)), RED)
        a.put(a.shape(ell(x, y, r * 0.76, r * 0.62)), "#a9cfdc", 2.8)
        a.put(a.shape(curve([(x - 16, y + 6), (x - 6, y - 10), (x + 10, y - 8), (x + 17, y + 6), (x, y + 14)], closed=True)), "#d9a3c4", 2.8)
    edge(a, TEAL, TEAL_D)
    return a
