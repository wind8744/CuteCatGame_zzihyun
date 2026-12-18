"""거실: 마룻바닥, 러그, 소파·책장·탁자 길목, 캣타워, 장난감 쥐, 순찰하는 청소기와 충전대, 창문 빛."""
import math

import numpy as np

from art_alley import BASE, CREAM, paw, shadow_strip, specks
from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star
from art_props import vacuum, yarn

FLOOR, FLOOR_D, FLOOR_L = "#b7a89b", "#a5968a", "#c2b4a7"
MAT, MAT_L, MAT_D = "#d3ae9c", "#dcb9a6", "#a8806e"  # 퍼즐 매트: 조각 둘과 이음매
WOOD, WOOD_D, WOOD_L = "#c9976b", "#a87850", "#ddb086"
SAGE, SAGE_D, SAGE_L = "#9dbfb0", "#7da394", "#b9d5c8"
LILAC, LILAC_D, LILAC_L = "#bba9d0", "#9a87b3", "#d7caE6"
BOOKS = ("#e8877c", "#8fb4d0", "#f3cf6d", "#9dbfb0", "#d9a3c4", "#fff6e3", "#9a87b3")


@sprite("SPR_LivingGround_A", "Living", tiled=True)
def ground_a():
    """마룻널: 세로로 긴 널. 틈은 바탕보다 조금만 짙다."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), FLOOR_D)
    rng = np.random.default_rng(31)
    for c in range(7):
        cut = (60, 235, 130, 300, 20, 190, 95)[c]
        for k in range(2):
            y0 = cut + k * 175
            t = float(rng.choice([0.0, 0.25, 0.5, -0.3]))
            col = mix(FLOOR, FLOOR_L, t) if t >= 0 else mix(FLOOR, FLOOR_D, -t)
            a.flat(a.shape(rect(c * 50 + 1.3, y0 + 1.3, c * 50 + 48.7, y0 + 173.7, 3)), col)
            x = c * 50 + 14 + float(rng.uniform(0, 18))
            a.lines(curve([(x, y0 + 40), (x + 3, y0 + 64), (x, y0 + 92)]), 2, mix(col, FLOOR_D, 0.6))
    return a


@sprite("SPR_LivingGround_B", "Living", tiled=True)
def ground_b():
    """폭신한 퍼즐 매트: 살구빛 네모 조각을 맞춘 바닥. 골목의 회보라와 갈리는 따뜻한 색이고, 이음매는 조각보다 뚜렷이 짙다."""
    a = Art(350, 350, wrap="xy", wob=0)
    c0, c1, seam = MAT, MAT_L, MAT_D
    a.flat(a.shape(rect(-20, -20, 370, 370)), seam)
    for r in range(2):
        for c in range(2):
            x, y = c * 175, r * 175
            a.flat(a.shape(rect(x + 2.5, y + 2.5, x + 172.5, y + 172.5, 9)), c0 if (r + c) % 2 else c1)
    # 조각마다 오른쪽과 아래로 내민 꼭지 (이웃 조각에 물린다)
    for r in range(2):
        for c in range(2):
            col = c0 if (r + c) % 2 else c1
            x, y = c * 175, r * 175
            a.flat(a.shape(ell(x + 177, y + 88, 18.5)), seam)
            a.flat(a.shape(ell(x + 177, y + 88, 14), rect(x + 160, y + 79, x + 176, y + 97)), col)
            a.flat(a.shape(ell(x + 88, y + 177, 18.5)), seam)
            a.flat(a.shape(ell(x + 88, y + 177, 14), rect(x + 79, y + 160, x + 97, y + 176)), col)
    return a


@sprite("SPR_Living_Rug", "Living")
def rug():
    """러그 (먹선 없이 낮은 대비)."""
    a = Art(500, 340, seed=321, wob=1.0)
    e = "#9b8fae"
    for i in range(17):
        y = 26 + i * 18
        for x0, x1 in ((6, 30), (470, 494)):
            a.lines([(x0, y), (x1, y)], 5, "#cfc3d6")
    a.put(a.shape(rect(24, 10, 476, 330, 16)), "#b9aec6", 3.4, e)
    a.flat(a.shape(rect(44, 30, 456, 310, 12)), "#c9bfd2")
    a.flat(a.shape(rect(58, 44, 442, 296, 10)), "#b9aec6")
    for x in (130, 250, 370):
        for y in (110, 230):
            paw(a, x, y, 26, "#c9bfd2")
    return a


@sprite("SPR_Living_WindowLight", "Living")
def window_light():
    """창문 빛 (바닥에 비스듬히 떨어진 네 칸, 반투명)."""
    a = Art(380, 260, wob=0)
    for i in range(2):
        for j in range(2):
            x, y = 24 + i * 140 + j * 44, 14 + j * 120
            a.flat(a.shape([(x, y), (x + 128, y), (x + 168, y + 108), (x + 40, y + 108)], r=3), "#fff1c9", 0.34)
    return a


@sprite("SPR_Living_DustTrail", "Living", tiled=True)
def dust_trail():
    """청소기의 길: 먼지가 닦인 밝은 띠와 부스러기 (세로로 되풀이)."""
    a = Art(110, 120, wrap="y", wob=0)
    a.flat(a.shape(rect(14, -20, 96, 140)), CREAM, 0.26)
    for x in (30, 80):  # 바퀴 자국 둘 (화살표로 그리면 밟으면 빨라지는 길로 읽힌다)
        for y in range(0, 120, 30):
            a.flat(a.shape(rect(x - 4, y + 5, x + 4, y + 23, 4)), CREAM, 0.6)
    for x, y, r in ((9, 20, 5), (103, 52, 6), (6, 88, 4), (104, 106, 4)):
        a.flat(a.shape(blob(x, y, r, r * 0.8, 3)), "#8b7f78", 0.8)
    return a


# ---------- 길목 ----------

@sprite("SPR_LivingChoke_Sofa", "Living", pivot=(0.5, BASE / 160), border=(48, 0, 48, 0), tiled=True)
def sofa():
    """소파. 양끝 팔걸이는 고정이고 가운데 방석(90 px)이 되풀이된다. 좁은 벽은 책장을 쓴다."""
    a = Art(276, 160, wob=0)
    w, yb = 276, 160 - BASE
    shadow_strip(a, 4, w - 4, yb)
    a.flat(a.shape(rect(14, 6, w - 14, yb - 6, 16)), INK)
    back = a.shape(rect(17.6, 9.6, w - 17.6, 92, 12))
    a.flat(back, SAGE)
    a.flat(a.shape(rect(17.6, 9.6, w - 17.6, 24, (12, 12, 0, 0))), SAGE_L)
    a.flat(a.shape(rect(40, 106, w - 40, yb - 9, 0)), SAGE_D)
    for i in range(-1, 4):
        x = 48 + i * 90
        if x < 40 or x > 200:
            continue
        a.flat(a.shape(rect(x - 1.8, 62, x + 91.8, 112, 10)), INK)
        a.flat(a.shape(rect(x + 1.8, 65.6, x + 88.2, 108.4, 8)), SAGE_L)
        a.flat(a.shape(ell(x + 45, 42, 4)), SAGE_D)
        a.flat(a.shape(rect(x - 1.2, 24, x + 1.2, 62)), SAGE_D, clip=back)
    for x0, x1 in ((2, 46), (w - 46, w - 2)):
        a.put(a.shape(rect(x0 + 3, 48, x1 - 3, yb - 3, (18, 18, 6, 6))), SAGE)
        a.lines(ell((x0 + x1) / 2, 68, 10), 2.6, SAGE_D, closed=True)
    return a


@sprite("SPR_LivingChoke_Shelf", "Living", pivot=(0.5, BASE / 148), border=(20, 0, 20, 0), tiled=True)
def shelf():
    """낮은 책장. 어떤 폭으로도 늘어난다 (가운데 120 px 이 되풀이)."""
    a = Art(160, 148, wob=0)
    w, yb = 160, 148 - BASE
    shadow_strip(a, 2, w - 2, yb)
    a.flat(a.shape(rect(1, 4, w - 1, yb, 5)), INK)
    a.flat(a.shape(rect(1 + OL, 4 + OL, w - 1 - OL, 40, 3)), WOOD_L)
    a.flat(a.shape(rect(1 + OL, 43, w - 1 - OL, yb - OL, (0, 0, 3, 3))), WOOD)
    inner = a.shape(rect(13, 52, w - 13, yb - 12))
    a.flat(inner, "#7d5a42")
    x, i = 20 - 120, 0
    ws, hs = (16, 13, 19, 15, 12, 17, 14, 14), (58, 50, 62, 46, 60, 54, 48, 57)  # 합 120
    while x < w:
        bw, bh = ws[i % 8], hs[i % 8]
        a.flat(a.shape(rect(x, yb - 12 - bh, x + bw, yb - 12)), INK, clip=inner)
        a.flat(a.shape(rect(x + 1.4, yb - 12 - bh + 2, x + bw - 1.4, yb - 12)), BOOKS[i % 8 % 7], clip=inner)
        a.flat(a.shape(rect(x + 1.4, yb - 12 - bh + 12, x + bw - 1.4, yb - 12 - bh + 17)), CREAM if i % 8 != 5 else "#e8877c", clip=inner)
        x, i = x + bw, i + 1
    return a


@sprite("SPR_LivingChoke_Table", "Living", pivot=(0.5, BASE / 160), border=(30, 0, 30, 0), tiled=True)
def table():
    """찻상: 식탁보를 덮은 탁자."""
    a = Art(220, 160, wob=0)
    w, yb = 220, 160 - BASE
    shadow_strip(a, 10, w - 10, yb)
    for x in (12, w - 34):
        a.put(a.shape(rect(x, 90, x + 22, yb, 3)), WOOD_D)
    a.flat(a.shape(rect(30, 80, w - 30, yb - 16)), "#5c4a4a")
    a.flat(a.shape(rect(2, 8, w - 2, 108, 10)), INK)
    top = a.shape(rect(5.6, 11.6, w - 5.6, 78, 8))
    a.flat(top, CREAM)
    for i in range(-1, 12):
        a.flat(a.shape(rect(30 + i * 20, 8, 40 + i * 20, 80)), "#f6cfc6", clip=top)
    drop = a.shape(rect(5.6, 81, w - 5.6, 104, (0, 0, 6, 6)))
    a.flat(drop, "#f2a79b")
    for i in range(-1, 12):
        a.flat(a.shape(rect(30 + i * 20, 80, 40 + i * 20, 106)), "#e08c80", clip=drop)
    return a


@sprite("SPR_LivingChoke_TableLeg", "Living", pivot=(0.5, BASE / 190))
def table_leg():
    """큰 탁자의 다리 하나 (좁은 두 틈을 만드는 벽 조각, 폭 0.5 u)."""
    a = Art(64, 190, seed=322, wob=0.5)
    yb = 190 - BASE
    a.flat(a.shape(ell(32, yb, 28, 8)), INK, 0.22)
    m = a.put(a.shape([(8, 8), (56, 8), (48, yb), (16, yb)], r=3), WOOD)
    inner = a.grow(m, -2)
    a.flat(a.shape(rect(0, 0, 64, 34)), WOOD_L, clip=inner)
    a.lines([(0, 35), (64, 35)], 2.6, clip=inner)
    a.lines(curve([(26, 60), (30, 96), (26, 140)]), 2.4, WOOD_D, clip=inner)
    a.put(a.shape(rect(12, yb - 20, 52, yb, 6)), "#f2a79b")
    return a


# ---------- 거실의 물건 ----------

@sprite("SPR_Living_Plant", "Living", pivot=(0.5, 8 / 190))
def plant():
    a = Art(150, 190, seed=323)
    a.flat(a.shape(ell(75, 179, 38, 8)), INK, 0.22)
    for x, y, r, d in ((36, 66, 30, -38), (112, 62, 31, 36), (75, 42, 33, 0), (46, 106, 24, -60), (106, 106, 24, 58)):
        a.lines([(75, 140), (x, y)], 8)
        a.lines([(75, 140), (x, y)], 3, "#7fb07a")
        a.push(x, y, d)
        leaf = a.put(a.shape(curve([(0, -r), (r * 0.9, -r * 0.3), (r * 0.7, r * 0.7), (0, r * 0.45), (-r * 0.7, r * 0.7), (-r * 0.9, -r * 0.3)], closed=True)), "#8fbf8a")
        a.lines([(0, -r * 0.6), (0, r * 0.42)], 2.4, "#5f9464", clip=leaf)
        for s in (-1, 1):
            a.lines([(0, -r * 0.1), (s * r * 0.5, -r * 0.32)], 2.0, "#5f9464", clip=leaf)
        a.pop()
    a.put(a.shape([(44, 136), (106, 136), (98, 180), (52, 180)], r=6), CREAM)
    a.lines([(50, 156), (100, 156)], 6, "#f2a79b")
    return a


@sprite("SPR_Living_CatTower", "Living", pivot=(0.5, 8 / 310))
def cat_tower():
    a = Art(190, 310, seed=324)
    a.flat(a.shape(ell(95, 298, 80, 9)), INK, 0.22)
    a.put(a.shape(rect(16, 274, 174, 300, 8)), LILAC)
    for x0, y0, y1 in ((36, 160, 276), (126, 92, 276)):
        m = a.put(a.shape(rect(x0, y0, x0 + 26, y1, 4)), "#e6cfa6")
        for y in range(int(y0) + 8, int(y1), 11):
            a.lines([(x0, y), (x0 + 26, y + 5)], 2.4, "#c2a274", clip=a.grow(m, -2))
    a.put(a.shape(rect(10, 148, 96, 170, 9)), LILAC)
    a.put(a.shape(rect(10, 140, 96, 154, 7)), LILAC_L)
    house = a.put(a.shape(rect(84, 178, 178, 254, 14)), LILAC)
    a.put(a.shape(ell(131, 222, 25, 25)), "#5b4a63", 3.2)
    a.put(a.shape(rect(80, 66, 182, 96, 14)), LILAC)
    a.put(a.shape(ell(131, 66, 51, 15)), LILAC_L)
    a.lines([(30, 170), (30, 204)], 3)
    a.put(a.shape(ell(30, 212, 10)), "#f3cf6d", 3.2)
    return a


@sprite("SPR_Living_ToyMouse", "Living", pivot=(0.5, 8 / 60))
def toy_mouse():
    a = Art(108, 60, seed=325)
    a.flat(a.shape(ell(48, 51, 34, 6)), INK, 0.22)
    tail = curve([(74, 44), (90, 48), (98, 36), (90, 26)])
    a.lines(tail, 7.6)
    a.lines(tail, 3, "#f2a79b")
    a.put(a.shape(curve([(10, 44), (24, 22), (52, 14), (78, 30), (76, 50), (40, 53)], closed=True)), "#c4c0cc")
    a.put(a.shape(ell(42, 18, 11)), "#f6b9b0", 3)
    a.flat(a.shape(ell(26, 34, 3)), INK)
    a.put(a.shape(ell(10, 43, 5)), "#f49a8c", 2.6)
    return a


@sprite("SPR_Living_Cushion", "Living", pivot=(0.5, 8 / 84))
def cushion():
    a = Art(124, 84, seed=326)
    a.flat(a.shape(ell(62, 73, 54, 8)), INK, 0.22)
    a.put(a.shape(curve([(10, 24), (62, 14), (114, 24), (116, 48), (110, 70), (62, 76), (14, 70), (8, 48)], closed=True)), "#f3cf6d")
    a.put(a.shape(ell(62, 42, 34, 15)), "#ffe9ac", 2.6, "#d3a94a")
    return a


@sprite("SPR_Living_YarnBasket", "Living", pivot=(0.5, 8 / 106))
def yarn_basket():
    a = Art(130, 106, seed=327)
    a.flat(a.shape(ell(65, 96, 50, 7)), INK, 0.22)
    yarn(a, 42, 42, 25, tail=False, ol=3.2)
    a.put(a.shape(ell(86, 42, 26)), "#8fb4d0", 3.2)
    for k in (-8, 2, 12):
        a.lines(curve([(64, 42 + k), (86, 34 + k), (108, 42 + k)]), 2.4, "#6486ad")
    m = a.put(a.shape([(12, 52), (118, 52), (106, 98), (24, 98)], r=6), "#dcb27f")
    for y in (66, 80):
        a.lines([(12, y), (118, y)], 2.6, "#b08551", clip=a.grow(m, -2))
    a.put(a.shape(rect(8, 46, 122, 60, 6)), "#e9c795")
    return a


@sprite("SPR_Vacuum_Patrol", "Living", pivot=(0.5, 40 / 130))
def vacuum_patrol():
    """순찰하는 청소기. 소품 청소기와 색·눈썹이 달라 '누구의 편도 아닌 것' 으로 갈린다."""
    a = Art(176, 130, seed=328, wob=0.4)
    vacuum(a, 88, 62, 1.0, "#f49a8c", "#fbc6bb", "stern")
    return a


@sprite("SPR_Vacuum_Dock", "Living", pivot=(0.5, 8 / 106))
def vacuum_dock():
    a = Art(140, 106, seed=329)
    a.flat(a.shape(ell(70, 96, 60, 7)), INK, 0.22)
    a.put(a.shape([(8, 78), (132, 78), (138, 98), (2, 98)], r=3), "#8e86a0")
    a.put(a.shape(rect(28, 12, 112, 84, 12)), "#e9e4da")
    a.put(a.shape(rect(46, 44, 94, 84, (10, 10, 0, 0))), "#6f6980", 3)
    a.flat(a.shape([(74, 18), (62, 31), (69, 31), (65, 41), (79, 27), (71, 27)]), "#f3b63f")
    return a


# ---------- 벽 쪽 (왼쪽 기준) ----------

def skirting(a):
    a.flat(a.shape(rect(172, -20, 220, 620)), INK)
    a.flat(a.shape(rect(175.6, -20, 200, 620)), CREAM)
    a.flat(a.shape(rect(194, -20, 200, 620)), "#e6d6bd")
    a.flat(a.shape(rect(203, -20, 216.4, 620)), WOOD)
    for y in range(75, 600, 150):
        a.lines([(203, y), (217, y)], 2.4, WOOD_D)


def living_side(c="#c3cfc4", d="#b4c2b6"):
    a = Art(220, 600, wrap="y", wob=0)
    a.flat(a.shape(rect(-20, -20, 240, 620)), c)
    for y in range(0, 600, 50):
        for x in (24, 74, 124):
            a.flat(a.shape(ell(x + (25 if (y // 50) % 2 else 0), y + 25, 5)), d)
    return a


@sprite("SPR_LivingSide_A", "Living", tiled=True)
def side_a():
    """텔레비전 장."""
    a = living_side()
    a.put(a.shape(rect(-20, 60, 152, 400, 8)), WOOD)
    a.put(a.shape(rect(-20, 70, 126, 390, 4)), WOOD_L, 2.6)
    a.put(a.shape(rect(22, 110, 58, 320, 5)), "#4f4a5c")
    a.put(a.shape(rect(52, 124, 66, 306, 4)), "#8fb4d0", 3)
    a.put(a.shape(ell(96, 346, 20, 18)), "#f2a79b")
    a.flat(a.shape(ell(96, 346, 9, 8)), "#8fbf8a")
    a.put(a.shape(rect(84, 160, 108, 220, 5)), "#6f6980", 3)
    a.put(a.shape(rect(24, 450, 140, 560, 10)), "#d9a3c4")
    a.put(a.shape(rect(38, 464, 126, 546, 8)), "#e8c3da", 2.6, "#b97fa3")
    skirting(a)
    return a


@sprite("SPR_LivingSide_B", "Living", tiled=True)
def side_b():
    """창과 커튼."""
    a = living_side("#cdc6d6", "#c0b7cb")
    a.put(a.shape(rect(92, 70, 160, 440, 6)), CREAM)
    a.put(a.shape(rect(108, 90, 146, 420, 3)), "#bfe0ee", 3)
    a.lines([(108, 255), (146, 255)], 7)
    a.lines([(108, 255), (146, 255)], 2.4, CREAM)
    for y0, y1 in ((36, 132), (378, 474)):
        a.put(a.shape(curve([(76, y0), (168, y0 + 4), (164, (y0 + y1) / 2), (168, y1 - 4), (76, y1), (82, (y0 + y1) / 2)], closed=True)), "#f6b9b0")
        for k in (1, 2, 3):
            a.lines([(86, y0 + k * 24), (158, y0 + k * 24)], 2.4, "#dd938a")
    a.put(a.shape(ell(52, 540, 30, 26)), CREAM)
    a.put(a.shape(*[ell(52 + 19 * math.cos(t), 536 + 16 * math.sin(t), 13) for t in np.linspace(0, 2 * math.pi, 6)[:-1]], ell(52, 536, 14)), "#8fbf8a", 3)
    skirting(a)
    return a


@sprite("SPR_LivingSide_C", "Living", tiled=True)
def side_c():
    """책장 위와 액자."""
    a = living_side()
    a.put(a.shape(rect(64, 40, 160, 360, 6)), WOOD)
    inner = a.put(a.shape(rect(76, 52, 148, 348, 3)), "#7d5a42", 2.6)
    ws = (24, 18, 30, 22, 26, 20, 28)
    y, i = 56, 0
    while y < 330:
        h = min(ws[i % 7], 344 - y)
        a.put(a.shape(rect(80, y, 140 - (i * 7) % 18, y + h - 3, 2)), BOOKS[i % 7], 2.2, clip=inner)
        y, i = y + h, i + 1
    for y, c in ((410, "#8fb4d0"), (496, "#f3cf6d")):
        a.put(a.shape(rect(66, y, 152, y + 66, 4)), WOOD_D)
        a.put(a.shape(rect(76, y + 10, 142, y + 56, 2)), c, 2.6)
        paw(a, 109, y + 35, 15, CREAM)
    skirting(a)
    return a
