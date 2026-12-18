"""아이템 아이콘 (첫날 M10b S5, 먹을 것 M11b S16): Art/Icons/<icon_*>.png 원본 → 게임용 128² PNG (Painted/Icons/SPR_Icon_<이름>.png).

원본은 `generate.py village icon_* --out ../Icons` 로 만든다 (spec 의 village.items 에 시드와 버린 시도가 있다).
톱니·무·낚싯대는 생성이 세 번씩 모두 다른 물건(원판, 눈 달린 열매, 막대 묶음)으로 나와 코드로 그린다.
달걀·우유, 공방의 가공품 셋, 요리 여덟도 코드로 그린다 (FOODS. 생성 셋을 견줘 보고 버렸다, README "아이콘").
FOODS 의 그림은 112² 상자에 맞춰 가운데에 놓는다 (넘치는 것만 줄인다. 겉선의 굵기는 그대로다, M11b S18).
땅에 놓이는 달걀과 우유는 같은 FOODS 의 그림을 작은 캔버스에 가는 겉선으로 다시 그린다 (GROUND → Painted/Village/SPR_Produce_<이름>.png).
아이콘을 월드에서 0.2 배로 줄이면 3.6 px 겉선이 0.7 px 가 되어 끊긴다. 땅의 그림은 게임이 1 배로 놓는다.
호미와 물뿌리개는 M11 에서 아이템이 없어져 그림도 뺐다 (CatVillage decisions §9 178).
화풍이 납작한 색 + 굵은 검은 선이라 도형으로 그려도 어울린다.
같은 원본이면 같은 바이트 (make_village 의 결정적 PNG 저장을 쓴다).
"""
import argparse
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import CubicSpline

import make_atelier as at
import make_village as mv
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.normpath(os.path.join(HERE, "..", "Icons"))
GAME_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Icons"))
GROUND_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Village"))

CANVAS = 128
BOX = 112          # 아이콘이 들어갈 정사각형 (여백 8 px)
OUTLINE_PX = 3.0   # 게임 크기에서의 검은 선 굵기 (고양이 256 그림의 선과 비슷하게 보이도록)

# 원본 이름 → 게임 이름 (지금 임시 아이콘과 같은 이름이라 아이템 정의는 그림만 바꿔 끼운다)
ICONS = {
    "icon_radish_seeds": "RadishSeeds",
    "icon_carrot_seeds": "CarrotSeeds",
    "icon_carrot": "Carrot",
    "icon_coin": "Coin",
    "icon_catnip_seeds": "CatnipSeeds",
    "icon_pumpkin_seeds": "PumpkinSeeds",
    "icon_catnip": "Catnip",
}


def fit_center(rgb, alpha):
    """잘라 둔 그림을 BOX 안에 비율을 지켜 맞추고 128² 가운데에 둔다."""
    h, w = alpha.shape
    side = "height" if h >= w else "width"
    arr, _ = mv.place(rgb, alpha, [CANVAS, CANVAS], {side: BOX}, (CANVAS - BOX) // 2)
    a = arr[..., 3]
    ys = np.nonzero(a.max(axis=1))[0]
    if len(ys):  # place 는 아래에 붙인다 → 세로 가운데로 옮긴다
        top, bottom = ys[0], ys[-1]
        shift = (CANVAS - (bottom - top + 1)) // 2 - top
        arr = np.roll(arr, shift, axis=0)
    return arr


def gear():
    """톱니 여덟, 가운데 구멍, 굵은 검은 선, 파스텔 회색. 4배로 그려 줄인다."""
    s = 4
    n = CANVAS * s
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = n / 2
    r_out, r_in, r_hole = 54 * s, 40 * s, 15 * s
    teeth = 8
    pts = []
    for i in range(teeth * 4):
        a = 2 * math.pi * i / (teeth * 4) - math.pi / 2
        r = r_out if (i % 4) in (1, 2) else r_in
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    line = int(OUTLINE_PX * s * 1.3)
    d.polygon(pts, fill=(30, 30, 30, 255))
    inner = [(c + (x - c) * (1 - line / r_out), c + (y - c) * (1 - line / r_out)) for x, y in pts]
    d.polygon(inner, fill=(206, 212, 220, 255))
    d.ellipse([c - r_in * 0.72, c - r_in * 0.72, c + r_in * 0.72, c + r_in * 0.72], outline=(170, 178, 190, 255), width=2 * s)
    d.ellipse([c - r_hole - line, c - r_hole - line, c + r_hole + line, c + r_hole + line], fill=(30, 30, 30, 255))
    d.ellipse([c - r_hole, c - r_hole, c + r_hole, c + r_hole], fill=(0, 0, 0, 0))
    return np.asarray(im.resize((CANVAS, CANVAS), Image.LANCZOS))


BLACK = (30, 30, 30, 255)


def _canvas():
    s = 4
    return s, Image.new("RGBA", (CANVAS * s, CANVAS * s), (0, 0, 0, 0))


def _done(im):
    return np.asarray(im.resize((CANVAS, CANVAS), Image.LANCZOS))


def _line_w(s):
    return int(OUTLINE_PX * s * 1.3)


def _stick(d, p0, p1, width, fill, s):
    """굵은 검은 선을 두른 막대 (둥근 끝)."""
    lw = _line_w(s)
    for w, col in ((width + 2 * lw, BLACK), (width, fill)):
        d.line([p0, p1], fill=col, width=int(w))
        for (x, y) in (p0, p1):
            d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=col)


def _blob(d, box, fill, s):
    lw = _line_w(s)
    x0, y0, x1, y1 = box
    d.ellipse([x0 - lw, y0 - lw, x1 + lw, y1 + lw], fill=BLACK)
    d.ellipse(box, fill=fill)


def radish():
    s, im = _canvas()
    d = ImageDraw.Draw(im)
    k = s
    green = (120, 196, 120, 255)
    for box in ((38 * k, 14 * k, 64 * k, 52 * k), (62 * k, 12 * k, 90 * k, 50 * k)):   # 잎 둘
        _blob(d, box, green, s)
    _stick(d, (64 * k, 104 * k), (64 * k, 118 * k), 4 * k, (250, 246, 240, 255), s)    # 꼬리
    _blob(d, (28 * k, 40 * k, 100 * k, 108 * k), (238, 92, 120, 255), s)                # 뿌리
    d.ellipse([42 * k, 54 * k, 56 * k, 66 * k], fill=(255, 190, 205, 255))             # 빛
    d.line([(64 * k, 40 * k), (64 * k, 30 * k)], fill=BLACK, width=_line_w(s))
    return _done(im)


def fishing_rod():
    s, im = _canvas()
    d = ImageDraw.Draw(im)
    k = s
    pts = [(22 * k, 112 * k), (50 * k, 74 * k), (78 * k, 42 * k), (104 * k, 18 * k)]
    for a, b in zip(pts, pts[1:]):
        _stick(d, a, b, 7 * k, (176, 120, 78, 255), s)
    _blob(d, (30 * k, 84 * k, 48 * k, 102 * k), (200, 206, 214, 255), s)                # 릴
    d.line([(104 * k, 18 * k), (104 * k, 74 * k)], fill=BLACK, width=2 * k)              # 줄
    bob = [92 * k, 70 * k, 116 * k, 94 * k]                                              # 찌
    d.ellipse(bob, fill=BLACK)
    inner = [bob[0] + 3 * k, bob[1] + 3 * k, bob[2] - 3 * k, bob[3] - 3 * k]
    d.pieslice(inner, 180, 360, fill=(240, 80, 80, 255))
    d.pieslice(inner, 0, 180, fill=(250, 250, 250, 255))
    return _done(im)


# ---------- 축사·공방·부엌의 먹을 것 (M11b S16) ----------
# 문법은 공방의 설비(make_atelier.Painter)와 같다: 납작한 색, 도형마다 굵은 겉선, 가는 안쪽 선. 좌표는 128² 의 게임 px 이고 그림은 8..120 안에 든다.
# 서로의 실루엣: 치즈는 세모 조각, 숙성 치즈는 짙은 껍질의 둥근 덩이, 우유는 목이 긴 병, 절임 달걀은 넓은 뚜껑의 낮은 병,
# 샐러드는 깊은 그릇에 잎, 달걀 샐러드는 낮은 접시에 반으로 자른 달걀.

EGG_WHITE = (255, 253, 246)
EGG_SHELL = (252, 232, 204)
EGG_SPECK = (228, 190, 150)
YOLK = (250, 186, 74)
MILK_BLUE = (142, 196, 232)
MILK_BLUE_LIGHT = (206, 230, 246)
BRINE = (206, 230, 176)
BRINE_LIGHT = (226, 242, 206)
LID = (204, 150, 104)
LID_DARK = (176, 122, 82)
RIND = (206, 128, 70)
RIND_LIGHT = (224, 152, 90)
RIND_LINE = (176, 102, 54)
PLATE = (246, 248, 252)
PLATE_LINE = (200, 212, 228)
BOWL = (158, 200, 232)
BOWL_LINE = (120, 168, 208)
LEAF = (134, 202, 112)
LEAF_DARK = (96, 170, 88)
LEAF_LIGHT = (188, 226, 144)
TOMATO = (238, 112, 100)
TOMATO_LIGHT = (250, 168, 150)
FISH = (150, 184, 212)
FISH_BELLY = (226, 236, 244)
FISH_DARK = (104, 138, 170)
STICK = (222, 180, 126)
POT = (110, 112, 128)
POT_DARK = (86, 88, 104)
BROTH = (240, 140, 104)
BROTH_LIGHT = (250, 176, 140)
MUSHROOM = (250, 236, 214)
MUSHROOM_LINE = (214, 178, 140)
STEAM = (255, 255, 255)
CUSTARD = (255, 222, 130)
CUSTARD_LINE = (240, 194, 92)
CARAMEL = (176, 104, 58)
COOKIE = (232, 184, 122)
COOKIE_LINE = (202, 148, 88)
CAKE = (244, 166, 92)
CAKE_LINE = (222, 136, 66)
CREAM = (255, 250, 238)
CARROT = (250, 146, 62)
OMELET = (255, 214, 96)
OMELET_LINE = (238, 178, 62)
MELT = (255, 240, 178)


FOOD_OUTLINE = OUTLINE_PX * 1.2


def food(*steps):
    """그림 한 장의 그리는 순서: steps 가 차례로 Painter 에 그린다 (뒤에 그린 것이 앞). 좌표는 128² 의 게임 px 다. icon 과 ground 가 그린다."""
    return steps


def _paint(steps, width, height, outline, view=None):
    p = at.Painter(width, height, outline, view=view, source=(CANVAS, CANVAS))
    for step in steps:
        step(p)
    return p


def icon(steps):
    """가방 아이콘 128²: 겉선까지 BOX (112²) 안에 들게 맞추고 가운데에 놓는다. 넘치는 그림만 줄이고 작은 그림은 키우지 않는다.
    줄이지 않는 그림은 정수 px 만큼만 옮겨 px 가 그대로다."""
    x0, y0, x1, y1 = _paint(steps, CANVAS, CANVAS, FOOD_OUTLINE).extent
    zoom = min(1.0, (BOX - 2 * FOOD_OUTLINE) / max(x1 - x0, y1 - y0))
    dx, dy = CANVAS / 2 - zoom * (x0 + x1) / 2, CANVAS / 2 - zoom * (y0 + y1) / 2
    if zoom == 1:
        dx, dy = round(dx), round(dy)
    return _paint(steps, CANVAS, CANVAS, FOOD_OUTLINE, (zoom, dx, dy)).finish()


def ground(steps, visible_height, outline):
    """땅에 놓는 작은 그림: 겉선까지의 키가 visible_height 게임 px 가 되게 줄여 꼭 맞는 짝수 캔버스에 그린다 (키 큰 소품의 규격: 발 피벗,
    맨 아래 겉선이 캔버스 아래 at.MARGIN 줄). 겉선은 outline px 로 다시 두른다 (게임이 1 배로 놓으므로 화면의 선이 그 굵기다)."""
    x0, y0, x1, y1 = _paint(steps, CANVAS, CANVAS, FOOD_OUTLINE).extent
    zoom = (visible_height - 2 * outline) / (y1 - y0)
    width = int(math.ceil((x1 - x0) * zoom + 2 * outline)) + 2 * GROUND_PAD
    width += width % 2
    height = visible_height + at.MARGIN + GROUND_PAD
    height += height % 2
    # 도형의 맨 아래가 Painter.base (그 아래 outline 줄이 겉선, 그 아래가 발바닥 줄) 에 온다.
    base = height - at.MARGIN - outline - 1 / at.SS
    arr = _paint(steps, width, height, outline, (zoom, width / 2 - zoom * (x0 + x1) / 2, base - zoom * y1)).finish().copy()
    arr[height - at.MARGIN:, :, 3] = 0   # 줄인 가장자리의 옅은 번짐이 발바닥 줄 아래에 남지 않게
    return arr


GROUND_PAD = 2
# 땅에 놓이는 것: 게임 이름 → (겉선까지의 키 px, 겉선 px). 100 px 가 한 칸이다. 키는 전의 배율 (달걀 0.2, 우유 0.32) 로 보이던 크기와 같다:
# 달걀은 닭 (0.33 칸) 보다, 우유는 소 (0.66 칸) 보다 작다.
GROUND = {
    "Egg": (22, 2.0),
    "Milk": (36, 2.0),
}


def ring(cx, cy, pts):
    """가운데에서 각도마다 반지름을 준 둥근 덩어리 (닫힌 주기 스플라인). pts 는 같은 간격의 반지름들."""
    n = len(pts)
    ang = np.linspace(0, 2 * math.pi, n + 1)
    f = CubicSpline(ang, list(pts) + [pts[0]], bc_type="periodic")
    t = np.linspace(0, 2 * math.pi, 160, endpoint=False)
    r = f(t)
    return [(cx + a * math.cos(b), cy + a * math.sin(b)) for a, b in zip(r, t)]


def turned(pts, cx, cy, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]


def egg_points(cx, cy, rx, ry, deg=0):
    """위가 조금 좁은 달걀."""
    pts = []
    for i in range(96):
        t = 2 * math.pi * i / 96
        y = -math.cos(t)
        pts.append((cx + rx * math.sin(t) * (1 + 0.16 * y), cy + ry * y))
    return turned(pts, cx, cy, deg)


def leaf_points(x0, y0, x1, y1, width):
    """(x0, y0) 밑동에서 (x1, y1) 끝으로 뻗은 통통한 잎."""
    dx, dy = x1 - x0, y1 - y0
    n = math.hypot(dx, dy)
    ux, uy, vx, vy = dx / n, dy / n, -dy / n, dx / n
    side = []
    for i in range(33):
        t = i / 32
        w = width / 2 * math.sin(math.pi * t ** 0.8) ** 0.75 if 0 < t < 1 else 0
        side.append((t * n, w))
    return ([(x0 + ux * a + vx * w, y0 + uy * a + vy * w) for a, w in side]
            + [(x0 + ux * a - vx * w, y0 + uy * a - vy * w) for a, w in side[::-1]])


def half_egg(p, cx, cy, rx, ry, deg=0):
    """반으로 자른 달걀: 흰자와 노른자."""
    def yolk(d):
        d.ellipse(at.S(cx - rx * 0.5, cy - rx * 0.42, cx + rx * 0.5, cy + rx * 0.58), fill=YOLK)
    p.shape(at.poly(*egg_points(cx, cy, rx, ry, deg)), EGG_WHITE, yolk)


def plate(p, cy=104, rx=53, ry=12):
    """앞에서 본 납작한 접시."""
    def rim(d):
        d.arc(at.S(64 - rx + 9, cy - ry - 2, 64 + rx - 9, cy + ry - 6), 10, 170, fill=PLATE_LINE, width=int(2.2 * at.SS))
    p.shape(at.oval(64, cy, rx, ry), PLATE, rim)


def egg():
    def specks(d):
        for x, y, r in ((50, 52, 2.6), (74, 44, 2.2), (82, 70, 2.8), (56, 84, 2.4), (68, 64, 1.8)):
            at.dot(d, x, y, r, EGG_SPECK)
    return food(lambda p: p.shape(at.poly(*egg_points(64, 64, 41, 50, 8)), EGG_SHELL, specks))


def milk():
    body = at.both(at.rect(32, 52, 96, 116, 14), at.poly((33, 64), (50, 36), (78, 36), (95, 64)), at.rect(50, 24, 78, 42))

    def fill(d):
        at.band(d, 0, 0, 128, 45, MILK_BLUE_LIGHT)          # 병목의 빈 유리
        at.band(d, 0, 70, 128, 98, MILK_BLUE)               # 띠 상표
        d.polygon([(x * at.SS, y * at.SS) for x, y in leaf_points(64, 93, 64, 71, 0.01)], fill=EGG_WHITE)
        at.dot(d, 64, 86, 7, EGG_WHITE)                     # 띠 위의 우유 방울
        d.polygon([(x * at.SS, y * at.SS) for x, y in ((58.2, 82), (64, 73.5), (69.8, 82))], fill=EGG_WHITE)
    return food(
        lambda p: p.shape(body, EGG_WHITE, fill),
        lambda p: p.shape(at.rect(46, 13, 82, 28, 5), MILK_BLUE))


def cheese():
    """세모 조각: 밝은 윗면과 구멍 난 앞면 (표지판과 오두막의 치즈와 같은 꼴)."""
    def holes(d):
        for x, y, r in ((40, 90, 9.5), (76, 96, 7.5), (100, 78, 7), (62, 78, 4.5)):
            at.dot(d, x, y, r, at.CHEESE_HOLE)
    return food(
        lambda p: p.shape(at.poly((13, 64), (84, 24), (115, 46), (115, 64)), at.CHEESE_LIGHT),
        lambda p: p.shape(at.rect(13, 64, 115, 108, 4), at.CHEESE, holes))


def aged_cheese():
    """짙은 껍질의 둥근 덩이: 앞의 한 조각을 잘라 내 노란 속이 보인다."""
    cx, top, bottom, rx, ry = 64, 46, 86, 52, 23

    def rind(d):
        at.band(d, 0, 0, 128, 128, RIND)
        d.arc(at.S(cx - rx, top + 12, cx + rx, top + 12 + 2 * ry), 0, 180, fill=RIND_LINE, width=int(2.4 * at.SS))

    def face(d):
        d.ellipse(at.S(cx - rx + 9, top - ry + 5, cx + rx - 9, top + ry - 5), outline=RIND_LINE, width=int(2.0 * at.SS))
    # 잘라 낸 자리: 가운데에서 앞 가장자리의 두 점으로. 두 속면이 세로로 선다.
    a = (cx + rx * math.cos(math.radians(112)), top + ry * math.sin(math.radians(112)))
    b = (cx + rx * math.cos(math.radians(38)), top + ry * math.sin(math.radians(38)))
    h = bottom - top
    # 조각이 빠진 바닥은 비운다 (가운데에서 두 속면의 아래 끝을 지나 아래로).
    floor = at.S(cx, bottom) + at.S(b[0], b[1] + h) + at.S(b[0], 128) + at.S(a[0], 128) + at.S(a[0], a[1] + h)

    def drum(d):
        at.both(at.oval(cx, top, rx, ry), at.rect(cx - rx, top, cx + rx, bottom), at.oval(cx, bottom, rx, ry))(d)
        d.polygon(floor, fill=0)

    def holes_left(d):
        at.dot(d, 57, 72, 3.2, at.CHEESE_HOLE)

    def holes_right(d):
        at.dot(d, 77, 74, 5, at.CHEESE_HOLE)
        at.dot(d, 92, 90, 3.6, at.CHEESE_HOLE)
    return food(
        lambda p: p.shape(drum, RIND, rind),
        lambda p: p.shape(at.oval(cx, top, rx, ry), RIND_LIGHT, face),
        lambda p: p.shape(at.poly((cx, top), b, (b[0], b[1] + h), (cx, top + h)), at.CHEESE_LIGHT, holes_right),
        lambda p: p.shape(at.poly((cx, top), a, (a[0], a[1] + h), (cx, top + h)), at.CHEESE, holes_left))


def pickled_egg():
    """넓은 뚜껑의 낮은 유리병: 연두색 절임 물에 달걀 둘."""
    def brine(d):
        at.band(d, 0, 0, 128, 52, BRINE_LIGHT)

    return food(
        lambda p: p.shape(at.rect(17, 36, 111, 117, 25), BRINE, brine),
        lambda p: p.shape(at.poly(*egg_points(46, 80, 18, 23, -14)), EGG_WHITE),
        lambda p: p.shape(at.poly(*egg_points(81, 85, 18, 22, 22)), EGG_WHITE),
        lambda p: p.shape(at.rect(21, 13, 107, 37, 7), LID,
                          lambda d: at.band(d, 0, 29, 128, 40, LID_DARK)))


def fish_skewer():
    """꼬치에 꿴 구운 생선 한 마리."""
    deg = -38
    def t(pts):
        return turned(pts, 64, 64, deg)
    body = [(64 + 38 * math.cos(a) - 2, 64 + 25 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 80, endpoint=False)]
    tail = [(34, 64), (12, 46), (17, 64), (12, 82)]

    def marks(d):
        belly = t([(20, 72), (110, 72), (110, 100), (20, 100)])
        d.polygon([(x * at.SS, y * at.SS) for x, y in belly], fill=FISH_BELLY)
        for x in (45, 57, 69):
            at.line(d, t([(x + 4, 47), (x - 2, 68)]), FISH_DARK, 4.4)
        at.dot(d, *t([(83, 60)])[0], 3.8, BLACK[:3])
    return food(
        lambda p: p.shape(at.stick(*t([(-2, 64)])[0], *t([(130, 64)])[0], 6), STICK),
        lambda p: p.shape(at.poly(*t(tail)), FISH_DARK),
        lambda p: p.shape(at.poly(*t(body)), FISH, marks))


def salad():
    """깊은 그릇에 솟은 잎과 토막 채소 (캣닢과 토끼풀)."""
    def vein(x0, y0, x1, y1):
        return lambda d: at.line(d, [(x0, y0), (x0 + (x1 - x0) * 0.72, y0 + (y1 - y0) * 0.72)], LEAF_DARK, 2.4)

    def leaf(x0, y0, x1, y1, w, color):
        return lambda p: p.shape(at.poly(*leaf_points(x0, y0, x1, y1, w)), color, vein(x0, y0, x1, y1))

    def stripe(d):
        at.band(d, 0, 84, 128, 91, EGG_WHITE)
    bowl = at.both(lambda d: d.pieslice(at.S(12, 14, 116, 118), 0, 180, fill=255), at.rect(44, 104, 84, 119, 4))
    return food(
        leaf(40, 72, 16, 34, 30, LEAF),
        leaf(88, 72, 112, 34, 30, LEAF),
        leaf(64, 74, 62, 10, 38, LEAF_LIGHT),
        leaf(50, 76, 36, 26, 27, LEAF_LIGHT),
        leaf(78, 76, 92, 26, 27, LEAF),
        lambda p: p.shape(at.oval(52, 62, 11, 11), TOMATO),
        lambda p: p.shape(at.oval(77, 63, 11, 11), TOMATO),
        lambda p: p.shape(bowl, BOWL, stripe))


def hot_pot():
    """두 귀의 냄비: 붉은 국물에 버섯과 생선 토막, 김 두 가닥."""
    def steam(x):
        pts = [(x + 4 * math.sin(i * 0.5), 33 - i * 1.75) for i in range(13)]
        def mask(d):
            d.line([(a * at.SS, b * at.SS) for a, b in pts], fill=255, width=int(5.5 * at.SS), joint="curve")
            for a, b in (pts[0], pts[-1]):
                d.ellipse(at.S(a - 2.75, b - 2.75, a + 2.75, b + 2.75), fill=255)
        return lambda p: p.shape(mask, STEAM)

    def band(d):
        at.band(d, 0, 98, 128, 128, POT_DARK)
    return food(
        steam(48), steam(80),
        lambda p: p.shape(at.rect(8, 66, 120, 82, 8), POT_DARK),
        lambda p: p.shape(at.rect(20, 56, 108, 116, 20), POT, band),
        lambda p: p.shape(at.oval(64, 57, 47, 15), POT),
        lambda p: p.shape(at.oval(64, 57, 38, 9.5), BROTH),
        lambda p: p.shape(at.both(at.rect(40, 48, 50, 60, 3), lambda d: d.pieslice(at.S(30, 35, 60, 63), 180, 360, fill=255)), MUSHROOM),
        lambda p: p.shape(at.oval(80, 53, 13, 8), FISH_BELLY, lambda d: at.line(d, [(70, 50), (90, 50)], FISH, 4)))


def pudding():
    """캐러멜을 얹은 커스터드, 접시."""
    body = at.poly((37, 40), (91, 40), (106, 98), (22, 98))
    drip = at.both(at.poly((36, 42), (92, 42), (97, 58), (31, 58)), at.oval(64, 40, 28, 10),
                   at.oval(39, 58, 8, 9), at.oval(56, 58, 9, 5), at.oval(73, 60, 9, 11), at.oval(90, 57, 7, 6))
    return food(
        plate,
        lambda p: p.shape(at.both(body, at.oval(64, 98, 42, 9)), CUSTARD),
        lambda p: p.shape(drip, CARAMEL))


def catnip_cookie():
    """고양이 얼굴 꼴의 쿠키에 캣닢 잎 조각."""
    head = at.both(at.oval(64, 72, 50, 43), at.poly((14, 74), (18, 24), (21, 18), (27, 17), (62, 40)),
                   at.poly((114, 74), (110, 24), (107, 18), (101, 17), (66, 40)))

    def bits(d):
        for x, y in ((34, 34), (94, 34)):
            at.dot(d, x, y, 5, COOKIE_LINE)
        for x0, y0, x1, y1 in ((34, 76, 48, 62), (58, 60, 72, 70), (84, 58, 98, 70), (46, 96, 60, 86), (74, 92, 92, 90)):
            d.polygon([(x * at.SS, y * at.SS) for x, y in leaf_points(x0, y0, x1, y1, 10)], fill=LEAF_DARK)
        for x, y in ((56, 78), (78, 80), (30, 88), (68, 104), (66, 48)):
            at.dot(d, x, y, 2.4, COOKIE_LINE)
    return food(lambda p: p.shape(head, COOKIE, bits))


def carrot_cake():
    """두 켜의 당근 케이크 한 조각: 흰 크림과 위에 꽂은 작은 당근."""
    def layers(d):
        at.band(d, 0, 76, 128, 84, CREAM)
        for x, y in ((36, 66), (58, 70), (82, 65), (46, 94), (70, 92), (92, 95)):
            at.line(d, [(x - 4, y + 2), (x + 4, y - 2)], CARROT if y > 80 else CAKE_LINE, 3.4)
    icing = at.both(at.rect(22, 42, 106, 58, 7), at.oval(34, 58, 9, 9), at.oval(56, 57, 9, 6), at.oval(77, 59, 9, 10), at.oval(96, 57, 8, 6))
    return food(
        plate,
        lambda p: p.shape(at.rect(24, 48, 104, 103, 5), CAKE, layers),
        lambda p: p.shape(at.poly(*leaf_points(62, 24, 46, 9, 12)), LEAF),
        lambda p: p.shape(at.poly(*leaf_points(66, 24, 82, 9, 12)), LEAF),
        lambda p: p.shape(at.poly(*leaf_points(64, 24, 64, 5, 12)), LEAF),
        lambda p: p.shape(at.both(at.oval(64, 30, 12, 10), at.poly((52, 30), (76, 30), (66, 54), (62, 54))), CARROT),
        lambda p: p.shape(icing, CREAM))


def cheese_omelet():
    """접은 오믈렛: 반달에 녹은 치즈가 흐르고 토마토 소스 한 줄."""
    moon = at.both(lambda d: d.pieslice(at.S(12, 40, 116, 136), 180, 360, fill=255), at.oval(19, 88, 7, 7), at.oval(109, 88, 7, 7),
                   at.rect(19, 82, 109, 95))
    melt = at.both(at.oval(64, 92, 46, 8), at.oval(32, 97, 9, 8), at.oval(59, 100, 11, 10), at.oval(89, 97, 10, 8))

    def sauce(d):
        at.line(d, [(16, 86), (112, 86)], OMELET_LINE, 2.4)
        pts = [(38 + i * 1.3, 65 + 7.5 * math.sin(i * 0.42) - 5 * math.sin(i * math.pi / 40)) for i in range(41)]
        at.line(d, pts, TOMATO, 7)
        for x, y in (pts[0], pts[-1]):
            at.dot(d, x, y, 3.5, TOMATO)
    return food(
        lambda p: plate(p, 102, 56, 14),
        lambda p: p.shape(melt, MELT),
        lambda p: p.shape(moon, OMELET, sauce))


def egg_salad():
    """낮은 접시에 양배추 잎을 깔고 반으로 자른 달걀 셋."""
    frill = [(x, 70 + (y - 70) * 0.74) for x, y in ring(64, 70, [54, 47] * 9)]

    def veins(d):
        for x in (18, 36, 64, 92, 110):
            at.line(d, [(64 + (x - 64) * 0.4, 70), (x, 40 + abs(x - 64) * 0.5)], LEAF, 2.6)
    return food(
        lambda p: plate(p, 101, 56, 15),
        lambda p: p.shape(at.poly(*frill), LEAF_LIGHT, veins),
        lambda p: half_egg(p, 64, 66, 18, 23),
        lambda p: half_egg(p, 37, 81, 18, 23, -14),
        lambda p: half_egg(p, 91, 81, 18, 23, 14))


# 게임 이름 → 그리는 함수 (전부 코드로 그린다)
FOODS = {
    "Egg": egg, "Milk": milk, "Cheese": cheese, "PickledEgg": pickled_egg, "AgedCheese": aged_cheese,
    "FishSkewer": fish_skewer, "Salad": salad, "HotPot": hot_pot, "Pudding": pudding, "CatnipCookie": catnip_cookie,
    "CarrotCake": carrot_cake, "CheeseOmelet": cheese_omelet, "EggSalad": egg_salad,
}


def build(out_dir):
    spec = mv.load_spec()
    items, post = spec["village"]["items"], spec["post"]
    os.makedirs(out_dir, exist_ok=True)
    old_src = mv.SRC
    mv.SRC = SRC
    made = {}
    try:
        for src, name in ICONS.items():
            rgb, alpha = mv.cut_prop(src, items[src], post, {"height": BOX}, OUTLINE_PX)
            arr = fit_center(rgb, alpha)
            p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
            pp.save_png(arr, p)
            made[name] = p
    finally:
        mv.SRC = old_src
    for name, draw in (("Gear", gear), ("Radish", radish), ("FishingRod", fishing_rod)):
        p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
        pp.save_png(draw(), p)
        made[name] = p
    for name, draw in FOODS.items():
        p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
        pp.save_png(icon(draw()), p)
        made[name] = p
    return made


def build_ground(out_dir):
    """땅에 놓는 작은 그림들 → out_dir/SPR_Produce_<이름>.png."""
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, (visible_height, outline) in GROUND.items():
        p = os.path.join(out_dir, f"SPR_Produce_{name}.png")
        pp.save_png(ground(FOODS[name](), visible_height, outline), p)
        made[name] = p
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=GAME_OUT)
    ap.add_argument("--ground-out", default=GROUND_OUT, help="땅에 놓는 작은 그림 (SPR_Produce_*) 을 둘 폴더")
    a = ap.parse_args(argv)
    made = build(a.out)
    print(f"{len(made)} 장 → {a.out}")
    made = build_ground(a.ground_out)
    print(f"{len(made)} 장 → {a.ground_out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
