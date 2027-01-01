"""아이템 아이콘 (먹을 것 M11b S16, 첫날 것과 재료 M11c S19b, 남은 열하나 M11c 병합 뒤): 전부 코드로 그린다 → 게임용 128² PNG (Painted/Icons/SPR_Icon_<이름>.png).

문법은 공방의 설비 (make_atelier.Painter) 와 같다: 납작한 색, 도형마다 굵은 겉선, 가는 안쪽 선.
그림은 112² 상자에 맞춰 가운데에 놓는다 (넘치는 것만 줄인다. 겉선의 굵기는 그대로다, M11b S18).
FOODS 는 달걀·우유, 공방의 가공품 셋, 요리 여덟이고, BASICS 는 씨앗 봉투 넷, 무·당근·캣닢, 낚싯대, 동전, 톱니와
피라미·송어·버섯·클로버·양배추다 (M11c S19b. 앞의 열은 생성한 그림이었고 뒤의 다섯은 16 px 임시 그림이었다. 한 판에 화풍이 섞여 다시 그렸다,
CatVillage decisions §9 187). 생성 원본 (Art/Icons/icon_*.png, spec 의 village.items.icon_*) 은 이제 읽지 않는다.
GATHERED 는 마지막까지 16 px 임시 그림이던 열하나다: 양배추·토마토 씨앗 봉투, 호박, 토마토, 빙어·잉어·메기, 민들레·산딸기·도토리·솔방울
(같은 대상의 말풍선 먹이 BITES 와 실루엣·색을 맞춘다). 이로써 기르고 낚고 줍고 요리하는 아이템은 모두 코드 그림이다.
WEATHER 는 HUD 의 날씨 그림 셋이다 (M10g: 맑음, 비, 눈. 같은 상자와 겉선). MARKS 는 축제의 표와 깃발, 먹은 표시 셋이다 (M10i).
가구 스물다섯 (기본 여덟과 집들이 깔개 M10h, 트로피 여덟과 축제 가구 여덟 M10i) 은 여기서 그리지 않는다: make_furniture 의 걸음을 같은 상자에 키워
다시 굽는다 (furniture_icon). EXTRAS 는 노점의 집 넓히기 한 장이다. 이로써 아이템의 아이콘은 모두 코드 그림이다.
땅에 놓이는 달걀·우유와 채집물 여섯은 같은 그림을 작은 캔버스에 가는 겉선으로 다시 그린다 (GROUND → Painted/Village/SPR_Produce_<이름>.png).
아이콘을 월드에서 0.2 배로 줄이면 3.6 px 겉선이 0.7 px 가 되어 끊긴다. 땅의 그림은 게임이 1 배로 놓는다.
펫의 말풍선에 담기는 먹이 열두 종은 아이콘을 줄이지 않고 따로 그린다 (BITES → Painted/Village/SPR_Food_<이름>.png, M11c S22b):
긴 변이 26 px 쯤이라 무늬는 한두 개만 남기고 실루엣과 색으로 가린다. 이것도 1 배로 놓는다.
호미와 물뿌리개는 M11 에서 아이템이 없어져 그림도 뺐다 (CatVillage decisions §9 178).
같은 코드면 같은 바이트 (postprocess 의 결정적 PNG 저장을 쓴다).
"""
import argparse
import math
import os
import sys

import numpy as np
from scipy.interpolate import CubicSpline

import make_atelier as at
import make_furniture as mf
import make_village as mv
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
GAME_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Icons"))
GROUND_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Village"))

CANVAS = 128
BOX = 112          # 아이콘이 들어갈 정사각형 (여백 8 px)
OUTLINE_PX = 3.0   # 게임 크기에서의 검은 선 굵기 (고양이 256 그림의 선과 비슷하게 보이도록)

BLACK = (30, 30, 30, 255)   # 눈의 색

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
VISIBLE_ALPHA = 8   # 보인다고 치는 알파 (게임의 들여오기와 같다)
# 땅에 놓이는 것: 게임 이름 → (겉선까지의 키 px, 겉선 px). 100 px 가 한 칸이다. 키는 전의 배율 (달걀 0.2, 우유 0.32) 로 보이던 크기와 같다:
# 달걀은 닭 (0.5 칸) 보다, 우유는 소 (0.95 칸) 보다 작다.
GROUND = {
    "Egg": (22, 2.0),
    "Milk": (36, 2.0),
    # 들판의 두 가지 (M11c S22b): 0.5 배로 놓던 아이콘은 0.56 칸이라 닭 (0.5 칸) 보다 컸다. 그 0.7 배다.
    "Clover": (39, 2.0),
    "Mushroom": (38, 2.0),
    # 나머지 채집물 넷 (M11c 병합 뒤): 아이콘이 화풍 그림이 되어 0.5 배로 놓으면 같은 까닭으로 크다. 모두 0.42 칸 (가장 작은 펫) 아래다.
    "Dandelion": (40, 2.0),
    "Berry": (34, 2.0),
    "Acorn": (35, 2.0),
    "Pinecone": (38, 2.0),
}


def bite(steps, longest, outline):
    """말풍선에 담기는 먹이: 겉선까지의 긴 변이 longest 게임 px 가 되게 줄인다. 키 큰 소품의 규격이지만 위의 빈 줄도 at.MARGIN 이라
    보이는 범위의 가운데가 캔버스의 가운데다 (게임이 스프라이트의 가운데를 말풍선의 가운데에 놓는다)."""
    x0, y0, x1, y1 = _paint(steps, CANVAS, CANVAS, FOOD_OUTLINE).extent
    zoom = (longest - 2 * outline) / max(x1 - x0, y1 - y0)
    width = int(math.ceil((x1 - x0) * zoom + 2 * outline)) + 2 * GROUND_PAD
    width += width % 2
    height = int(math.ceil((y1 - y0) * zoom + 2 * outline)) + 2 * at.MARGIN
    height += height % 2
    base = height - at.MARGIN - outline - 1 / at.SS
    arr = _paint(steps, width, height, outline, (zoom, width / 2 - zoom * (x0 + x1) / 2, base - zoom * y1)).finish().copy()
    arr[height - at.MARGIN:, :, 3] = 0

    # 곡선의 조절점이 선보다 아래에 있는 그림 (메기) 은 몸이 떠 있다. 보이는 줄만 남기고 발바닥 줄과 위의 여백을 다시 맞춘다.
    rows = np.where((arr[:, :, 3] >= VISIBLE_ALPHA).any(axis=1))[0]
    body = arr[rows[0]:rows[-1] + 1]
    top = at.MARGIN + len(body) % 2
    fitted = np.zeros((top + len(body) + at.MARGIN, width, 4), arr.dtype)
    fitted[top:top + len(body)] = body
    return fitted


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


# ---------- 첫날 것과 재료 (M11c S19b) ----------
# 옛 생성 아이콘 열 (씨앗 봉투 넷, 무, 당근, 캣닢, 낚싯대, 동전, 톱니) 과 옛 16 px 그림 다섯 (피라미, 송어, 버섯, 클로버, 양배추) 을
# 먹을 것과 같은 문법으로 그린다 (decisions §9 187: 부엌 창과 가방 한 판에 화풍이 섞이지 않게).
# 서로의 실루엣: 피라미는 작고 가는 은빛에 줄 하나, 송어는 크고 통통한 몸에 점과 분홍 띠와 지느러미.
# 초록 셋은 클로버가 짙은 청록의 하트 잎 셋, 캣닢이 줄기에 마주난 잎과 연보라 꽃이삭, 양배추가 옅은 둥근 통. 씨앗 봉투는 띠의 색과 가운데 그림으로 가른다.
# 요리 속의 같은 재료와 색을 맞춘다: 당근은 CARROT 와 LEAF (당근 케이크), 양배추는 LEAF_LIGHT 에 LEAF 잎맥 (달걀 샐러드),
# 피라미는 FISH (생선 꼬치), 캣닢과 클로버는 LEAF 계열 (샐러드).

RADISH = (240, 100, 128)
RADISH_LINE = (212, 70, 104)
CARROT_LINE = (228, 118, 40)
PUMPKIN = (248, 176, 84)
PUMPKIN_LINE = (226, 142, 56)
CLOVER = (86, 172, 110)
LAVENDER = (204, 180, 238)
LAVENDER_DARK = (170, 140, 214)
PAPER = (252, 238, 206)
TROUT = (140, 188, 152)
TROUT_SPOT = (80, 124, 100)
TROUT_BELLY = (252, 244, 226)
CAP = (238, 112, 100)
COIN = (255, 208, 88)
COIN_LIGHT = (255, 228, 134)
COIN_LINE = (234, 168, 60)
GEAR = (206, 212, 220)
GEAR_LINE = (170, 178, 190)
ROD = (204, 150, 104)
GRIP = (240, 212, 164)
REEL = (182, 194, 208)
REEL_LINE = (128, 140, 158)


def oval_points(cx, cy, rx, ry, n=72):
    return [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)]


def curve(p0, p1, p2, n=16):
    """p0 에서 p2 로 가는 둥근 선 (p1 쪽으로 휜다)."""
    return [((1 - t) ** 2 * p0[0] + 2 * t * (1 - t) * p1[0] + t * t * p2[0], (1 - t) ** 2 * p0[1] + 2 * t * (1 - t) * p1[1] + t * t * p2[1])
            for t in np.linspace(0, 1, n)]


def fill_poly(d, pts, color):
    d.polygon([(x * at.SS, y * at.SS) for x, y in pts], fill=color)


def heart_points(cx, cy, width, deg=0):
    """뾰족한 끝이 (cx, cy) 이고 위로 벌어진 하트 잎 (deg 만큼 돌린다)."""
    k = width / 32
    pts = []
    for i in range(96):
        t = 2 * math.pi * i / 96
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x * k, cy - (y + 17) * k))
    return turned(pts, cx, cy, deg)


def leaf(x0, y0, x1, y1, width, color, vein=LEAF_DARK):
    """잎 하나와 가운데 잎맥."""
    def mark(d):
        at.line(d, [(x0, y0), (x0 + (x1 - x0) * 0.7, y0 + (y1 - y0) * 0.7)], vein, 2.4)
    return lambda p: p.shape(at.poly(*leaf_points(x0, y0, x1, y1, width)), color, mark)


def minnow():
    """피라미: 작고 가는 은빛 물고기 (생선 꼬치의 그 생선). 옆줄 하나, 갈라진 꼬리."""
    def t(pts):
        return turned(pts, 64, 64, -14)

    def marks(d):
        fill_poly(d, t([(10, 70), (118, 70), (118, 100), (10, 100)]), FISH_BELLY)
        at.line(d, t([(36, 62), (78, 62)]), FISH_DARK, 3.6)
        at.line(d, t(curve((85, 53), (79, 64), (85, 75), 8)), FISH_DARK, 2.6)
        at.dot(d, *t([(95, 59)])[0], 4.0, BLACK[:3])
    return food(
        lambda p: p.shape(at.poly(*t([(34, 64), (12, 45), (19, 64), (12, 83)])), FISH_DARK),
        lambda p: p.shape(at.poly(*t([(52, 52), (72, 39), (79, 53)])), FISH_DARK),
        lambda p: p.shape(at.poly(*t(oval_points(68, 64, 40, 18))), FISH, marks))


def trout():
    """송어: 크고 통통한 몸, 등의 점, 분홍 옆띠, 등과 배의 지느러미."""
    def marks(d):
        at.band(d, 0, 58, 128, 70, TOMATO_LIGHT)
        at.band(d, 0, 70, 128, 128, TROUT_BELLY)
        for x, y, r in ((40, 50, 3.6), (52, 43, 3.8), (57, 53, 2.8), (66, 47, 3.6), (73, 39, 3.0), (80, 51, 3.4), (31, 61, 2.8)):
            at.dot(d, x, y, r, TROUT_SPOT)
        at.line(d, curve((91, 45), (85, 60), (91, 76), 10), TROUT_SPOT, 2.6)
        at.dot(d, 101, 56, 4.2, BLACK[:3])

    def tail(d):
        for x, y in ((14, 52), (15, 76), (21, 63)):
            at.dot(d, x, y, 2.6, TROUT_SPOT)
    return food(
        lambda p: p.shape(at.poly((30, 64), (8, 40), (13, 64), (8, 88)), TROUT, tail),
        lambda p: p.shape(at.poly((46, 42), (62, 25), (80, 31), (84, 44)), TROUT),
        lambda p: p.shape(at.poly((52, 86), (60, 102), (74, 100), (76, 86)), TOMATO_LIGHT),
        lambda p: p.shape(at.poly(*oval_points(68, 64, 46, 28)), TROUT, marks))


def mushroom():
    """버섯: 붉은 갓에 흰 점, 통통한 흰 대."""
    cap = at.both(lambda d: d.pieslice(at.S(12, 14, 116, 122), 180, 360, fill=255), at.oval(20, 68, 8, 8), at.oval(108, 68, 8, 8),
                  at.rect(20, 62, 108, 76))

    def dots(d):
        for x, y, r in ((38, 50, 8.5), (67, 34, 10), (94, 53, 7.5), (64, 64, 5)):
            at.dot(d, x, y, r, EGG_WHITE)

    def stem(d):
        at.line(d, [(55, 94), (55, 104)], MUSHROOM_LINE, 2.4)
    return food(
        lambda p: p.shape(at.both(at.poly((50, 60), (78, 60), (84, 104), (44, 104)), at.oval(64, 104, 20, 11)), MUSHROOM, stem),
        lambda p: p.shape(cap, CAP, dots))


def clover():
    """클로버: 하트 잎 셋에 밝은 갈매기 무늬, 짧은 줄기."""
    cx, cy = 66, 62

    def leaflet(deg):
        def mark(d):
            at.line(d, turned([(cx - 11, cy - 21), (cx, cy - 30), (cx + 11, cy - 21)], cx, cy, deg), LEAF_LIGHT, 3.4)
        return lambda p: p.shape(at.poly(*heart_points(cx, cy, 52, deg)), CLOVER, mark)
    return food(
        lambda p: p.shape(lambda d: d.line([(x * at.SS, y * at.SS) for x, y in curve((cx, cy), (cx - 2, 96), (cx - 14, 116))],
                                           fill=255, width=int(6 * at.SS), joint="curve"), LEAF_DARK),
        leaflet(120), leaflet(-120), leaflet(0))


def catnip():
    """캣닢: 곧은 줄기에 마주난 뾰족한 잎 넷, 끝에 연보라 꽃이삭 (초록 셋 가운데 이것만 꽃이 있다)."""
    def buds(d):
        for x, y in ((59, 37), (69, 34), (63, 25), (66, 16)):
            at.dot(d, x, y, 2.2, LAVENDER_DARK)
    return food(
        lambda p: p.shape(at.stick(64, 44, 64, 114, 5), LEAF_DARK),
        leaf(64, 98, 22, 78, 27, LEAF), leaf(64, 98, 106, 78, 27, LEAF),
        leaf(64, 74, 27, 50, 26, LEAF), leaf(64, 74, 101, 50, 26, LEAF),
        lambda p: p.shape(at.both(at.oval(64, 36, 11, 9), at.oval(64, 25, 9, 8), at.oval(64, 15, 6.5, 6.5)), LAVENDER, buds))


def cabbage():
    """양배추: 옅은 둥근 통을 감싼 잎 한 장, 아래로 벌어진 겉잎 (달걀 샐러드에 깔린 그 잎의 색)."""
    collar = [(x, 80 + (y - 80) * 0.74) for x, y in ring(64, 80, [52, 46] * 8)]

    def collar_veins(d):
        for x in (20, 40, 88, 108):
            at.line(d, [(64 + (x - 64) * 0.5, 84), (x, 100 + abs(x - 64) * 0.1)], LEAF_DARK, 2.4)

    def wrap(d):
        """통의 왼쪽을 덮은 잎: 통의 원에서 오른쪽으로 비낀 큰 원의 밖을 지운다."""
        at.oval(64, 58, 41, 39)(d)
        d.ellipse(at.S(-16 - 300, 6 - 300, 84 + 300, 134 + 300), outline=0, width=300 * at.SS)

    def veins(d):
        at.line(d, curve((60, 28), (46, 54), (54, 90)), LEAF, 3.0)
        at.line(d, [(51, 50), (38, 42)], LEAF, 2.6)
        at.line(d, [(51, 68), (36, 64)], LEAF, 2.6)
    return food(
        lambda p: p.shape(at.poly(*collar), LEAF, collar_veins),
        lambda p: p.shape(at.oval(64, 58, 41, 39), LEAF_LIGHT, lambda d: at.line(d, curve((92, 40), (101, 58), (93, 78)), LEAF, 3.0)),
        lambda p: p.shape(wrap, LEAF_LIGHT, veins))


def radish():
    """무: 둥근 분홍 뿌리에 흰 꼬리 끝, 넓은 잎 셋."""
    def root(d):
        at.band(d, 0, 105, 128, 128, EGG_WHITE)
        at.line(d, [(80, 58), (89, 62)], RADISH_LINE, 2.6)
        at.line(d, [(40, 84), (49, 88)], RADISH_LINE, 2.6)
    return food(
        leaf(64, 46, 64, 9, 24, LEAF),
        leaf(62, 46, 36, 14, 24, LEAF),
        leaf(66, 46, 92, 14, 24, LEAF),
        lambda p: p.shape(at.both(at.oval(64, 72, 35, 32), at.poly((45, 92), (83, 92), (66, 114), (62, 114))), RADISH, root))


def carrot():
    """당근: 비스듬히 누운 주황 뿌리에 잎 셋 (당근 케이크 위의 그 당근)."""
    def t(pts):
        return turned(pts, 64, 58, 40)

    def tleaf(x1, y1, w):
        pts = t([(64, 26), (x1, y1)])
        return leaf(pts[0][0], pts[0][1], pts[1][0], pts[1][1], w, LEAF)

    def marks(d):
        for a, b in (((50, 50), (61, 52)), ((66, 70), (75, 68)), ((57, 88), (64, 89))):
            at.line(d, t([a, b]), CARROT_LINE, 3.0)
    return food(
        tleaf(43, 2, 15), tleaf(85, 2, 15), tleaf(64, -6, 16),
        lambda p: p.shape(at.both(at.poly(*t(oval_points(64, 36, 19, 14))), at.poly(*t([(45, 36), (83, 36), (67, 116), (61, 116)]))),
                          CARROT, marks))


def seed_packet(band, *emblem):
    """씨앗 봉투: 접힌 윗단의 띠 색과 가운데의 작물 그림이 봉투마다 다르다."""
    def paper(d):
        at.band(d, 0, 0, 128, 31, band)
        at.line(d, [(16, 31), (112, 31)], BLACK[:3], 1.2)
    return food(lambda p: p.shape(at.rect(21, 12, 107, 116, 6), PAPER, paper), *emblem)


def radish_seeds():
    return seed_packet(
        RADISH,
        leaf(62, 64, 43, 42, 19, LEAF), leaf(66, 64, 85, 42, 19, LEAF),
        lambda p: p.shape(at.both(at.oval(64, 80, 23, 20), at.poly((52, 92), (76, 92), (65.5, 107), (62.5, 107))), RADISH))


def carrot_seeds():
    return seed_packet(
        CARROT,
        leaf(62, 56, 46, 43, 13, LEAF), leaf(66, 56, 82, 43, 13, LEAF), leaf(64, 56, 64, 39, 13, LEAF),
        lambda p: p.shape(at.both(at.oval(64, 62, 17, 11), at.poly((47, 62), (81, 62), (66.5, 108), (61.5, 108))), CARROT,
                          lambda d: (at.line(d, [(56, 70), (64, 71)], CARROT_LINE, 2.8), at.line(d, [(63, 85), (69, 84)], CARROT_LINE, 2.8))))


def catnip_seeds():
    return seed_packet(
        LEAF,
        lambda p: p.shape(at.stick(64, 74, 64, 106, 4.5), LEAF_DARK),
        leaf(64, 96, 35, 72, 23, LEAF), leaf(64, 96, 93, 72, 23, LEAF), leaf(64, 82, 64, 38, 25, LEAF))


def pumpkin_seeds():
    def ribs(d):
        at.line(d, curve((53, 62), (43, 81), (53, 100)), PUMPKIN_LINE, 2.6)
        at.line(d, curve((75, 62), (85, 81), (75, 100)), PUMPKIN_LINE, 2.6)
    return seed_packet(
        CUSTARD,
        lambda p: p.shape(at.poly((60, 64), (58, 46), (68, 43), (69, 64)), LEAF_DARK),
        lambda p: p.shape(at.oval(64, 81, 31, 21), PUMPKIN, ribs))


def fishing_rod():
    """낚싯대: 비스듬한 대와 손잡이, 릴, 끝에서 늘어진 줄과 빨갛고 흰 찌."""
    def bob(d):
        at.band(d, 0, 0, 128, 86, TOMATO)
    return food(
        lambda p: p.shape(at.stick(102, 16, 102, 76, 3.2), p.line, outline=False),
        lambda p: p.shape(at.stick(40, 88, 102, 15, 6), ROD),
        lambda p: p.shape(at.oval(56, 93, 11, 11), REEL, lambda d: at.dot(d, 56, 93, 3.6, REEL_LINE)),
        lambda p: p.shape(at.stick(19, 112, 42, 85, 10), GRIP),
        lambda p: p.shape(at.oval(102, 86, 14, 14), EGG_WHITE, bob))


def coin():
    """동전: 금빛 원에 안쪽 테와 발바닥 무늬. HUD 에 늘 떠 있다 (옛 그림과 같은 112² 꽉 찬 원)."""
    def face(d):
        at.dot(d, 64, 64, 41, COIN_LIGHT)
        d.ellipse(at.S(64 - 41, 64 - 41, 64 + 41, 64 + 41), outline=COIN_LINE, width=int(2.6 * at.SS))
        fill_poly(d, ring(64, 75, [15.5, 15, 13.5, 13.5, 15, 15.5, 13, 12.5]), COIN_LINE)
        for x, y, r in ((43, 62, 6.6), (55.5, 48, 7.2), (72.5, 48, 7.2), (85, 62, 6.6)):
            at.dot(d, x, y, r, COIN_LINE)
    return food(lambda p: p.shape(at.oval(64, 64, 52.4, 52.4), COIN, face))


def gear():
    """톱니: 이 여덟에 가운데 구멍. HUD 에 늘 떠 있다 (옛 그림과 같은 106² 크기)."""
    r_tip, r_root, r_hole = 49.4, 36.5, 18.6
    pts = []
    for i in range(8):
        a = -math.pi / 2 + i * math.pi / 4
        for r, da in ((r_root, -0.22), (r_tip, -0.14), (r_tip, 0.14), (r_root, 0.22)):
            pts.append((64 + r * math.cos(a + da), 64 + r * math.sin(a + da)))
        for da in np.linspace(0.3, math.pi / 4 - 0.3, 4):   # 이 사이의 둥근 뿌리
            pts.append((64 + r_root * math.cos(a + da), 64 + r_root * math.sin(a + da)))

    def mask(d):
        at.poly(*pts)(d)
        d.ellipse(at.S(64 - r_hole, 64 - r_hole, 64 + r_hole, 64 + r_hole), fill=0)

    def groove(d):
        d.ellipse(at.S(64 - 28, 64 - 28, 64 + 28, 64 + 28), outline=GEAR_LINE, width=int(2.2 * at.SS))
    return food(lambda p: p.shape(mask, GEAR, groove))


# 게임 이름 → 그리는 함수. 먹을 것이 아닌 것들이다 (M11c S19b). 땅에 놓이는 것은 없다.
BASICS = {
    "RadishSeeds": radish_seeds, "CarrotSeeds": carrot_seeds, "CatnipSeeds": catnip_seeds, "PumpkinSeeds": pumpkin_seeds,
    "Radish": radish, "Carrot": carrot, "Catnip": catnip, "FishingRod": fishing_rod, "Coin": coin, "Gear": gear,
    "Minnow": minnow, "Trout": trout, "Mushroom": mushroom, "Clover": clover, "Cabbage": cabbage,
}


# ---------- 말풍선에 담기는 먹이 (M11c S22b) ----------
# 긴 변 24–28 px 에 겉선 2 px 다. 128² 판의 5 px 이 겨우 1 px 이므로 무늬는 굵게 한두 개만 둔다.
# 물고기 다섯의 실루엣: 피라미는 비스듬한 작은 몸, 잉어는 높은 몸에 부채꼬리, 메기는 큰 머리에 수염, 송어는 등지느러미와 분홍 띠, 빙어는 휜 가는 몸.

BITE_OUTLINE = 2.0
DANDELION = (255, 214, 74)
DANDELION_DARK = (240, 170, 50)
BERRY = (226, 72, 104)
BERRY_LIGHT = (255, 160, 176)
ACORN = (222, 156, 92)
ACORN_LIGHT = (244, 196, 136)
ACORN_CAP = (142, 96, 62)
CONE = (180, 122, 78)
CONE_DARK = (120, 76, 50)
CONE_LIGHT = (226, 170, 120)
CARP = (250, 152, 70)
CARP_LIGHT = (255, 226, 180)
CATFISH = (122, 118, 130)
CATFISH_LIGHT = (204, 200, 208)
SMELT = (214, 232, 250)
SMELT_LINE = (128, 166, 214)


def bite_dandelion():
    """민들레: 톱니 둘레의 노란 꽃과 짧은 줄기, 잎 하나."""
    def heart(d):
        at.dot(d, 64, 46, 17, DANDELION_DARK)
    return food(
        lambda p: p.shape(at.stick(64, 70, 64, 120, 11), LEAF_DARK),
        lambda p: p.shape(at.poly(*leaf_points(64, 116, 104, 88, 26)), LEAF),
        lambda p: p.shape(at.poly(*ring(64, 46, [44, 35] * 9)), DANDELION, heart))


def bite_clover():
    """클로버: 무늬 없는 하트 잎 셋과 굵은 줄기."""
    cx, cy = 64, 62
    return food(
        lambda p: p.shape(at.stick(cx, cy, cx - 10, 120, 11), LEAF_DARK),
        *[(lambda deg: lambda p: p.shape(at.poly(*heart_points(cx, cy, 58, deg)), CLOVER))(deg) for deg in (116, -116, 0)])


def bite_berry():
    """산딸기: 알 셋과 잎. 알마다 흰 점 하나."""
    def ball(x, y, r):
        return lambda p: p.shape(at.oval(x, y, r, r), BERRY, lambda d: at.dot(d, x - r * 0.32, y - r * 0.36, r * 0.3, BERRY_LIGHT))
    return food(
        lambda p: p.shape(at.poly(*leaf_points(64, 36, 22, 14, 30)), LEAF),
        lambda p: p.shape(at.poly(*leaf_points(64, 36, 106, 14, 30)), LEAF),
        ball(36, 80, 28), ball(92, 80, 28), ball(64, 56, 28))


def bite_acorn():
    """도토리: 짙은 모자와 꼭지, 뾰족한 밝은 열매."""
    nut = at.both(lambda d: d.pieslice(at.S(26, 10, 102, 106), 0, 180, fill=255), at.poly((34, 76), (94, 76), (64, 118)))
    cap = at.both(lambda d: d.pieslice(at.S(16, 18, 112, 98), 180, 360, fill=255), at.rect(16, 52, 112, 68, 8))
    return food(
        lambda p: p.shape(at.stick(64, 22, 70, 8, 12), ACORN_CAP),
        lambda p: p.shape(nut, ACORN, lambda d: at.line(d, [(48, 74), (52, 92)], ACORN_LIGHT, 9)),
        lambda p: p.shape(cap, ACORN_CAP))


def bite_pinecone():
    """솔방울: 위가 좁은 덩이에 엇갈린 비늘. 가장자리에도 비늘 끝이 조금씩 나온다."""
    rows = ((28, 1, 15), (47, 2, 17), (70, 3, 15), (91, 3, 13), (107, 1, 15))   # 높이, 비늘의 수, 비늘의 반지름

    def scales(d):
        for y, n, r in rows:
            for i in range(n):
                yield d, 64 + (i - (n - 1) / 2) * r * 1.95, y, r

    def cone(d):
        at.poly(*egg_points(64, 66, 34, 46))(d)
        for d, x, y, r in scales(d):
            at.oval(x, y, r, r)(d)

    def tips(d):
        for d, x, y, r in scales(d):
            d.arc(at.S(x - r, y - r, x + r, y + r), 15, 165, fill=CONE_DARK, width=int(6 * at.SS))
            at.dot(d, x, y - 1, 4.5, CONE_LIGHT)
    return food(
        lambda p: p.shape(at.stick(64, 20, 70, 6, 12), CONE_DARK),
        lambda p: p.shape(cone, CONE, tips))


def bite_mushroom():
    """버섯: 흰 점 셋의 붉은 갓과 굵은 대."""
    cap = at.both(lambda d: d.pieslice(at.S(8, 10, 120, 126), 180, 360, fill=255), at.rect(8, 60, 120, 78, 9))

    def dots(d):
        for x, y, r in ((36, 52, 11), (66, 32, 12), (95, 54, 10)):
            at.dot(d, x, y, r, EGG_WHITE)
    return food(
        lambda p: p.shape(at.rect(42, 66, 86, 118, 14), MUSHROOM),
        lambda p: p.shape(cap, CAP, dots))


def bite_carrot():
    """당근: 비스듬한 굵은 뿌리와 잎 둘."""
    def t(pts):
        return turned(pts, 64, 64, 38)

    def tleaf(x1, y1):
        pts = t([(64, 32), (x1, y1)])
        return lambda p: p.shape(at.poly(*leaf_points(pts[0][0], pts[0][1], pts[1][0], pts[1][1], 27)), LEAF)
    root = at.both(at.poly(*t([(40, 44), (88, 44), (70, 118), (58, 118)])), at.oval(*t([(64, 44)])[0], 24, 24), at.oval(*t([(64, 117)])[0], 6, 6))
    return food(
        tleaf(44, -6), tleaf(86, -6),
        lambda p: p.shape(root, CARROT, lambda d: at.line(d, t([(44, 64), (62, 68)]), CARROT_LINE, 6)))


def _bite_eye(d, x, y):
    at.dot(d, x, y, 6.5, BLACK[:3])


def bite_minnow():
    """피라미: 비스듬한 작은 몸, 파란 등과 흰 배."""
    def t(pts):
        return turned(pts, 64, 64, -24)

    def marks(d):
        fill_poly(d, t([(0, 72), (128, 72), (128, 120), (0, 120)]), FISH_BELLY)
        _bite_eye(d, *t([(93, 60)])[0])
    return food(
        lambda p: p.shape(at.poly(*t([(40, 64), (6, 40), (14, 64), (6, 88)])), FISH_DARK),
        lambda p: p.shape(at.poly(*t(oval_points(70, 64, 46, 24))), FISH, marks))


def bite_carp():
    """잉어: 높은 주황 몸, 밝은 배, 큰 부채꼬리."""
    def marks(d):
        at.band(d, 0, 80, 128, 128, CARP_LIGHT)
        _bite_eye(d, 100, 60)
    return food(
        lambda p: p.shape(at.both(at.oval(18, 46, 14, 18), at.oval(18, 82, 14, 18), at.poly((14, 44), (50, 64), (14, 84))), CARP),
        lambda p: p.shape(at.poly((48, 40), (60, 14), (88, 24), (90, 42)), CARP),
        lambda p: p.shape(at.oval(76, 66, 44, 37), CARP, marks))


def bite_catfish():
    """메기: 크고 둥근 머리에서 가늘어지는 회색 몸, 앞으로 늘어진 긴 수염 둘."""
    body = at.both(at.oval(70, 58, 34, 32), at.poly((70, 26), (14, 50), (14, 68), (70, 90)))

    def marks(d):
        at.band(d, 0, 74, 128, 128, CATFISH_LIGHT)
        _bite_eye(d, 80, 48)

    def whisker(*pts):
        return lambda p: p.shape(lambda d: d.line([(x * at.SS, y * at.SS) for x, y in curve(*pts)], fill=255, width=int(8 * at.SS), joint="curve"),
                                 p.line, outline=False)
    return food(
        lambda p: p.shape(at.both(at.oval(12, 46, 11, 15), at.oval(12, 72, 11, 15)), CATFISH),
        lambda p: p.shape(body, CATFISH, marks),
        whisker((100, 62), (124, 58), (122, 92)), whisker((90, 84), (104, 94), (96, 116)))


def bite_trout():
    """송어: 초록 등과 분홍 띠, 세모 등지느러미, 등의 점 둘."""
    def marks(d):
        at.band(d, 0, 60, 128, 76, TOMATO_LIGHT)
        at.band(d, 0, 76, 128, 128, TROUT_BELLY)
        at.dot(d, 52, 49, 6, TROUT_SPOT)
        at.dot(d, 72, 46, 6, TROUT_SPOT)
        _bite_eye(d, 100, 56)
    return food(
        lambda p: p.shape(at.poly((46, 64), (2, 32), (12, 64), (2, 96)), TROUT),
        lambda p: p.shape(at.poly((48, 44), (58, 16), (84, 42)), TROUT),
        lambda p: p.shape(at.oval(76, 64, 44, 29), TROUT, marks))


def bite_smelt():
    """빙어: 활처럼 휜 가는 몸, 옅은 하늘색에 파란 옆줄."""
    spine = curve((30, 78), (70, 40), (114, 66), 24)

    def body(d):
        n = len(spine)
        for i, (x, y) in enumerate(spine):
            r = 7 + 11 * math.sin(math.pi * min(1.0, (i / (n - 1)) * 0.86 + 0.06)) ** 0.8
            d.ellipse(at.S(x - r, y - r, x + r, y + r), fill=255)

    def marks(d):
        at.line(d, [(x, y + 3) for x, y in spine[3:15]], SMELT_LINE, 6)
        _bite_eye(d, 100, 58)
    return food(
        lambda p: p.shape(at.poly((40, 72), (0, 70), (14, 88), (16, 112)), SMELT_LINE),
        lambda p: p.shape(body, SMELT, marks))


# 게임 이름 (ItemDefinition 의 뒷이름) → (그리는 함수, 겉선까지의 긴 변 px). 펫 셋이 먹는 것 전부다 (PlaceholderPets 의 먹이 목록).
BITES = {
    "Dandelion": (bite_dandelion, 28), "Clover": (bite_clover, 27), "Berry": (bite_berry, 26), "Acorn": (bite_acorn, 26),
    "Pinecone": (bite_pinecone, 28), "Mushroom": (bite_mushroom, 26), "Carrot": (bite_carrot, 28), "Minnow": (bite_minnow, 27),
    "Carp": (bite_carp, 28), "Catfish": (bite_catfish, 28), "Trout": (bite_trout, 28), "Smelt": (bite_smelt, 28),
}


# ---------- 남은 아이콘 열하나 (M11c 병합 뒤 손질) ----------
# 마지막까지 16 px 임시 그림이던 것: 씨앗 봉투 둘, 작물 둘, 물고기 셋, 채집물 넷. 위의 첫날 것과 같은 문법이고,
# 같은 대상의 말풍선 먹이 (BITES) 와 실루엣·색을 맞춘다 (같은 색 이름을 쓴다). 화풍 가이드대로 광택은 넣지 않고 무늬로 결을 낸다.
# 물고기 다섯의 실루엣: 피라미는 곧고 가는 파란 몸, 송어는 점과 분홍 띠, 잉어는 높은 주황 몸에 비늘과 부채꼬리,
# 메기는 넓적한 머리에 긴 수염과 둥근 꼬리, 빙어는 활처럼 휜 아주 옅은 몸에 파란 옆줄.
# 붉은 둘: 토마토는 둥근 빨강에 별 꼭지, 산딸기는 알 셋에 잎 둘. 노랑·주황 셋: 민들레는 톱니 꽃, 호박은 골 진 넓은 덩이, 도토리는 모자.

TOMATO_DARK = (214, 84, 78)
PUMPKIN_LIGHT = (255, 206, 128)
CARP_LINE = (230, 118, 44)
CATFISH_DARK = (96, 92, 106)
SMELT_BELLY = (244, 250, 255)
DANDELION_LIGHT = (255, 236, 142)
BERRY_DARK = (192, 48, 82)
ACORN_LINE = (198, 132, 70)
ACORN_CAP_LIGHT = (176, 124, 82)


def toothed_leaf_points(x0, y0, x1, y1, width, teeth):
    """민들레 잎: leaf_points 의 통통한 잎에 teeth 개의 뒤로 젖힌 톱니를 낸다."""
    dx, dy = x1 - x0, y1 - y0
    n = math.hypot(dx, dy)
    ux, uy, vx, vy = dx / n, dy / n, -dy / n, dx / n
    side = []
    for i in range(97):
        t = i / 96
        w = width / 2 * math.sin(math.pi * t ** 0.8) ** 0.75 if 0 < t < 1 else 0
        saw = (t * teeth) % 1.0                      # 0 에서 1 로 차오르다 뚝 떨어지는 톱날
        w *= 0.62 + 0.38 * saw if 0.12 < t < 0.9 else 1.0
        side.append((t * n, w))
    return ([(x0 + ux * a + vx * w, y0 + uy * a + vy * w) for a, w in side]
            + [(x0 + ux * a - vx * w, y0 + uy * a - vy * w) for a, w in side[::-1]])


def calyx(cx, cy, length, width, deg=0):
    """토마토의 별 꼭지: (cx, cy) 에서 다섯 갈래로 뻗은 뾰족한 잎."""
    def mask(d):
        for i in range(5):
            a = math.radians(deg - 90 + 72 * i + 36)
            fill_poly(d, leaf_points(cx, cy, cx + length * math.cos(a), cy + length * 0.62 * math.sin(a), width), 255)
        d.ellipse(at.S(cx - width * 0.45, cy - width * 0.38, cx + width * 0.45, cy + width * 0.38), fill=255)
    return mask


def tomato_body(cx, cy, rx, ry):
    """살짝 납작하고 꼭지 자리가 조금 파인 토마토 (좌우 대칭)."""
    return [(x, y + 0.08 * ry * math.exp(-((x - cx) / (rx * 0.32)) ** 2) * (y < cy)) for x, y in oval_points(cx, cy, rx, ry, 96)]


def tomato():
    """토마토: 둥근 빨강, 위에 다섯 갈래 꼭지와 짧은 꼭지 줄기, 꼭지에서 내려오는 옅은 골."""
    cx, cy = 64, 70

    def grooves(d):
        for side in (-1, 1):
            at.line(d, curve((cx + side * 8, 34), (cx + side * 30, 52), (cx + side * 26, 88)), TOMATO_DARK, 2.6)
    return food(
        lambda p: p.shape(at.poly(*tomato_body(cx, cy, 48, 42)), TOMATO, grooves),
        lambda p: p.shape(calyx(cx, 32, 26, 12, 4), LEAF, lambda d: at.dot(d, cx, 32, 4, LEAF_DARK)),
        lambda p: p.shape(at.stick(cx, 28, cx + 5, 16, 6), LEAF_DARK))


def pumpkin():
    """호박: 골 진 넓은 주황 덩이 (가운데 골이 앞), 짧고 굵은 꼭지와 잎 하나 (호박 씨앗 봉투의 그 호박)."""
    def side_ribs(cx, sign):
        return lambda d: at.line(d, curve((cx + sign * 4, 50), (cx + sign * 16, 76), (cx + sign * 4, 104)), PUMPKIN_LINE, 2.6)

    def middle(d):
        at.line(d, curve((56, 48), (50, 76), (56, 106)), PUMPKIN_LINE, 2.4)
        at.line(d, curve((72, 48), (78, 76), (72, 106)), PUMPKIN_LINE, 2.4)
    return food(
        lambda p: p.shape(at.poly(*leaf_points(70, 40, 108, 24, 24)), LEAF, lambda d: at.line(d, [(70, 40), (96, 29)], LEAF_DARK, 2.4)),
        lambda p: p.shape(at.oval(34, 78, 28, 31), PUMPKIN, side_ribs(30, -1)),
        lambda p: p.shape(at.oval(94, 78, 28, 31), PUMPKIN, side_ribs(98, 1)),
        lambda p: p.shape(at.oval(64, 77, 27, 34), PUMPKIN, middle),
        lambda p: p.shape(at.both(at.poly((57, 48), (59, 30), (71, 26), (71, 48)), at.oval(64, 48, 8, 4)), LEAF_DARK))


def tomato_seeds():
    return seed_packet(
        TOMATO,
        lambda p: p.shape(at.poly(*tomato_body(64, 83, 25, 22)), TOMATO,
                          lambda d: [at.line(d, curve((64 + s * 5, 66), (64 + s * 16, 74), (64 + s * 14, 92)), TOMATO_DARK, 2.2) for s in (-1, 1)]),
        lambda p: p.shape(calyx(64, 64, 15, 8), LEAF),
        lambda p: p.shape(at.stick(64, 61, 67, 51, 4.5), LEAF_DARK))


def cabbage_seeds():
    collar = [(x, 88 + (y - 88) * 0.6) for x, y in ring(64, 88, [31, 26] * 7)]
    return seed_packet(
        LEAF_LIGHT,
        lambda p: p.shape(at.poly(*collar), LEAF),
        lambda p: p.shape(at.oval(64, 76, 23, 22), LEAF_LIGHT,
                          lambda d: (at.line(d, curve((62, 56), (52, 72), (58, 94)), LEAF, 2.6),
                                     at.line(d, curve((74, 62), (80, 74), (74, 88)), LEAF, 2.2))))


def carp():
    """잉어: 높은 주황 몸에 비늘 무늬와 밝은 배, 크게 벌어진 부채꼬리, 높은 등지느러미."""
    def scales(d):
        at.band(d, 0, 80, 128, 128, CARP_LIGHT)
        for row, y in enumerate((46, 58, 70)):
            for x in range(46 + 6 * (row % 2), 96, 12):
                d.arc(at.S(x - 6, y - 6, x + 6, y + 6), 20, 160, fill=CARP_LINE, width=int(2.2 * at.SS))
        at.line(d, curve((98, 44), (92, 62), (98, 82), 10), CARP_LINE, 2.6)
        at.dot(d, 106, 58, 4.2, BLACK[:3])

    def rays(d):
        for y in (46, 58, 70, 82):
            at.line(d, [(40, 64 + (y - 64) * 0.3), (14, y + (y - 64) * 0.4)], CARP_LINE, 2.2)
    return food(
        lambda p: p.shape(at.both(at.oval(16, 44, 12, 17), at.oval(16, 84, 12, 17), at.poly((12, 40), (44, 64), (12, 88))), CARP, rays),
        lambda p: p.shape(at.poly((46, 40), (56, 20), (74, 16), (90, 38)), CARP,
                          lambda d: [at.line(d, [(x, 38), (x + 6, 22)], CARP_LINE, 2.0) for x in (56, 68, 80)]),
        lambda p: p.shape(at.poly((58, 90), (64, 106), (78, 104), (80, 90)), CARP),
        lambda p: p.shape(at.oval(74, 64, 44, 33), CARP, scales))


def catfish():
    """메기: 넓적하고 둥근 머리에서 가늘어지는 회색 몸, 둥근 부채 꼬리, 턱 밑에서 앞으로 늘어진 긴 수염 둘, 배를 따라 긴 뒷지느러미."""
    body = at.both(at.oval(84, 64, 30, 25), at.poly((84, 39), (26, 56), (26, 72), (84, 89)))

    def marks(d):
        at.band(d, 0, 74, 128, 128, CATFISH_LIGHT)
        for x, y, r in ((50, 56, 3.2), (62, 50, 3.6), (40, 62, 2.6), (72, 58, 2.4)):
            at.dot(d, x, y, r, CATFISH_DARK)
        at.line(d, curve((104, 74), (110, 76), (114, 70), 8), CATFISH_DARK, 2.4)   # 넓은 입
        at.dot(d, 100, 56, 4.0, BLACK[:3])

    def whisker(*pts):
        """겉선을 두른 가는 수염. 겉선이 없는 선은 icon() 이 겉선 몫까지 쳐서 가운데에 놓아 그림이 한쪽으로 밀린다."""
        def mask(d):
            ends = curve(*pts)
            d.line([(x * at.SS, y * at.SS) for x, y in ends], fill=255, width=int(2.0 * at.SS), joint="curve")
            at.dot(d, *ends[-1], 1.0, 255)
        return lambda p: p.shape(mask, CATFISH_DARK)
    return food(
        lambda p: p.shape(at.both(at.oval(20, 64, 10, 18), at.poly((18, 52), (34, 60), (34, 68), (18, 76))), CATFISH_DARK,
                          lambda d: [at.line(d, [(30, 64), (13, y)], CATFISH, 2.0) for y in (54, 64, 74)]),
        lambda p: p.shape(at.poly((36, 76), (80, 84), (72, 96), (40, 90)), CATFISH_DARK),
        lambda p: p.shape(at.poly((56, 42), (64, 30), (76, 40)), CATFISH_DARK),
        whisker((104, 70), (130, 64), (124, 92)), whisker((100, 78), (124, 86), (114, 106)),
        lambda p: p.shape(body, CATFISH, marks))


def smelt():
    """빙어: 가늘고 긴 몸이 살짝 휘었다. 아주 옅은 하늘색에 파란 옆줄, 아가미 선, 등지느러미 둘 (뒤의 것은 작은 기름지느러미), 깊게 갈라진 꼬리."""
    spine = curve((24, 72), (66, 50), (112, 62), 32)
    n = len(spine)

    def radius(i):
        return 3 + 12 * math.sin(math.pi * min(1.0, (i / (n - 1)) * 0.86 + 0.07)) ** 0.7

    def body(d):
        for i, (x, y) in enumerate(spine):
            r = radius(i)
            d.ellipse(at.S(x - r, y - r, x + r, y + r), fill=255)

    def marks(d):
        fill_poly(d, [(x, y + radius(i) * 0.3) for i, (x, y) in enumerate(spine)] + [(130, 130), (-2, 130)], SMELT_BELLY)
        at.line(d, [(x, y + 1) for x, y in spine[3:26]], SMELT_LINE, 3.4)
        at.line(d, curve((96, 50), (91, 60), (95, 70), 8), SMELT_LINE, 2.2)
        at.dot(d, 104, 58, 3.8, BLACK[:3])
    return food(
        lambda p: p.shape(at.poly((30, 72), (8, 56), (16, 74), (10, 92)), SMELT_LINE),
        lambda p: p.shape(at.poly((58, 50), (64, 36), (76, 47)), SMELT_LINE),
        lambda p: p.shape(at.poly((36, 63), (38, 55), (45, 60)), SMELT_LINE),
        lambda p: p.shape(at.poly((70, 66), (64, 80), (80, 70)), SMELT_LINE),
        lambda p: p.shape(body, SMELT, marks))


def dandelion():
    """민들레: 톱니 둘레의 노란 꽃 (안쪽의 짧은 꽃잎과 짙은 가운데), 곧은 줄기, 톱니 잎 둘."""
    cx, cy = 64, 44

    def florets(d):
        fill_poly(d, ring(cx, cy, [27, 21] * 10), DANDELION_LIGHT)
        for i in range(20):
            a = 2 * math.pi * i / 20 + 0.16
            at.line(d, [(cx + 22 * math.cos(a), cy + 22 * math.sin(a)), (cx + 33 * math.cos(a), cy + 33 * math.sin(a))], DANDELION_DARK, 2.2)
        at.dot(d, cx, cy, 11, DANDELION_DARK)
        for x, y in ((cx - 4, cy - 3), (cx + 4, cy - 2), (cx, cy + 4)):
            at.dot(d, x, y, 1.8, DANDELION)
    return food(
        lambda p: p.shape(at.stick(cx, 70, cx - 2, 118, 6), LEAF_DARK),
        lambda p: p.shape(at.poly(*toothed_leaf_points(cx - 2, 118, 16, 80, 26, 4)), LEAF, lambda d: at.line(d, [(cx - 2, 118), (28, 88)], LEAF_DARK, 2.4)),
        lambda p: p.shape(at.poly(*toothed_leaf_points(cx - 2, 118, 112, 84, 26, 4)), LEAF, lambda d: at.line(d, [(cx - 2, 118), (100, 92)], LEAF_DARK, 2.4)),
        lambda p: p.shape(at.poly(*ring(cx, cy, [40, 32] * 10)), DANDELION, florets))


def berry():
    """산딸기: 잎 둘 위에 알 셋 (위의 알이 앞). 알마다 작은 알갱이 무늬."""
    def ball(x, y, r):
        def bumps(d):
            for k, (ax, ay) in enumerate(((-0.42, -0.3), (0.12, -0.5), (0.5, -0.06), (-0.18, 0.12), (0.26, 0.42), (-0.5, 0.36))):
                at.dot(d, x + ax * r, y + ay * r, r * 0.13, BERRY_DARK if k % 2 else BERRY_LIGHT)
        return lambda p: p.shape(at.oval(x, y, r, r), BERRY, bumps)

    def vein(x0, y0, x1, y1):
        return lambda d: at.line(d, [(x0, y0), (x0 + (x1 - x0) * 0.72, y0 + (y1 - y0) * 0.72)], LEAF_DARK, 2.4)
    return food(
        lambda p: p.shape(at.poly(*leaf_points(64, 40, 20, 18, 30)), LEAF, vein(64, 40, 20, 18)),
        lambda p: p.shape(at.poly(*leaf_points(64, 40, 108, 18, 30)), LEAF, vein(64, 40, 108, 18)),
        ball(36, 84, 26), ball(92, 84, 26), ball(64, 62, 26))


def acorn():
    """도토리: 비늘 무늬의 짙은 모자와 꼭지, 아래로 뾰족한 밝은 열매에 결 두 줄."""
    nut = at.both(lambda d: d.pieslice(at.S(28, 14, 100, 106), 0, 180, fill=255), at.poly((35, 76), (93, 76), (64, 118)))
    cap = at.both(lambda d: d.pieslice(at.S(18, 20, 110, 96), 180, 360, fill=255), at.rect(18, 52, 110, 66, 7))

    def grain(d):
        at.line(d, curve((46, 72), (44, 92), (58, 108)), ACORN_LINE, 2.4)
        at.line(d, curve((82, 72), (84, 92), (70, 108)), ACORN_LINE, 2.4)

    def scales(d):
        for row, y in enumerate((34, 46, 58)):
            for x in range(30 + 7 * (row % 2), 104, 14):
                d.arc(at.S(x - 7, y - 7, x + 7, y + 7), 20, 160, fill=ACORN_CAP_LIGHT, width=int(2.2 * at.SS))
    return food(
        lambda p: p.shape(at.stick(64, 24, 70, 10, 9), ACORN_CAP),
        lambda p: p.shape(nut, ACORN, grain),
        lambda p: p.shape(cap, ACORN_CAP, scales))


def pinecone():
    """솔방울: 위가 좁은 덩이에 엇갈린 비늘 다섯 줄 (말풍선의 솔방울보다 한 줄 많다), 짧은 꼭지."""
    rows = ((30, 1, 12), (45, 2, 13), (61, 3, 13), (77, 3, 13), (92, 3, 12), (106, 2, 11))   # 높이, 비늘의 수, 비늘의 반지름

    def scales():
        for y, n, r in rows:
            for i in range(n):
                yield 64 + (i - (n - 1) / 2) * r * 1.9, y, r

    def cone(d):
        at.poly(*egg_points(64, 68, 34, 46))(d)
        for x, y, r in scales():
            at.oval(x, y, r, r)(d)

    def tips(d):
        for x, y, r in scales():
            d.arc(at.S(x - r, y - r, x + r, y + r), 20, 160, fill=CONE_DARK, width=int(3.2 * at.SS))
            at.dot(d, x, y - 2, 3.2, CONE_LIGHT)
    return food(
        lambda p: p.shape(at.stick(64, 22, 69, 8, 8), CONE_DARK),
        lambda p: p.shape(cone, CONE, tips))


# 게임 이름 → 그리는 함수. 남은 열하나 (M11c 병합 뒤). 채집물 넷은 땅의 그림 (GROUND) 도 이 그림에서 나온다.
GATHERED = {
    "CabbageSeeds": cabbage_seeds, "TomatoSeeds": tomato_seeds, "Pumpkin": pumpkin, "Tomato": tomato,
    "Smelt": smelt, "Carp": carp, "Catfish": catfish,
    "Dandelion": dandelion, "Berry": berry, "Acorn": acorn, "Pinecone": pinecone,
}


# ---------- 날씨 (M10g): HUD 의 날씨 판에 늘 떠 있다 ----------
# 판 위에서 30 px 쯤으로 보이므로 큰 덩어리 둘로만 가른다: 해는 둥근 원과 짧은 살, 비는 잿빛 구름과 기운 물방울 셋, 눈은 흰 구름과 눈송이 셋.
# 얼굴은 그리지 않는다. 구름의 색도 달라 (비는 잿빛, 눈은 흰빛) 물방울과 눈송이가 뭉개져도 갈린다.

SUN = (255, 208, 88)
SUN_LIGHT = (255, 232, 144)
SUN_RAY = (250, 176, 70)
RAIN_CLOUD = (176, 192, 214)
RAIN_CLOUD_LINE = (142, 160, 188)
SNOW_CLOUD = (218, 232, 250)
SNOW_CLOUD_LINE = (180, 204, 236)
DROP = (112, 176, 236)
FLAKE = (255, 255, 255)


def weather_clear():
    """맑음: 노란 원과 짧은 살 여덟."""
    def rays(p):
        for i in range(8):
            a = i * math.pi / 4
            c, s = math.cos(a), math.sin(a)
            p.shape(at.stick(64 + 42 * c, 64 + 42 * s, 64 + 49 * c, 64 + 49 * s, 10), SUN_RAY)
    return food(rays, lambda p: p.shape(at.oval(64, 64, 29, 29), SUN, lambda d: at.dot(d, 64, 64, 20, SUN_LIGHT)))


def _cloud(p, cy, color, line_color):
    """뭉게구름 하나: 봉우리 셋과 평평한 밑. (64, cy) 가 밑변의 가운데다."""
    lumps = at.both(at.rect(18, cy - 30, 110, cy, 15), at.oval(48, cy - 34, 22, 20), at.oval(78, cy - 30, 19, 17), at.oval(30, cy - 18, 15, 14))
    p.shape(lumps, color, lambda d: at.line(d, [(40, cy - 9), (88, cy - 9)], line_color, 2.6))


def weather_rain():
    """비: 잿빛 구름 아래로 비스듬한 물방울 셋."""
    def drops(p):
        for x, y in ((38, 86), (64, 96), (90, 86)):
            pts = [(x + 7, y - 13)] + [(x + 7.4 * math.cos(a) - 1, y + 4 + 7.4 * math.sin(a)) for a in np.linspace(-0.5, math.pi + 0.9, 20)]
            p.shape(at.poly(*pts), DROP)
    return food(drops, lambda p: _cloud(p, 70, RAIN_CLOUD, RAIN_CLOUD_LINE))


def weather_snow():
    """눈: 옅은 하늘빛 구름 아래로 큰 눈송이 둘 (여섯 갈래). 30 px 에서도 갈래가 보이게 수를 줄여 키웠다 (셋이던 때는 서로 붙어 뭉개졌다).
    구름은 크림 판 위에서 떠 보이게 판보다 푸르고, 비의 잿빛 구름보다는 밝다."""
    def flakes(p):
        for x, y in ((42, 96), (86, 96)):
            arms = [at.stick(x - 13 * math.cos(a), y - 13 * math.sin(a), x + 13 * math.cos(a), y + 13 * math.sin(a), 7)
                    for a in (math.pi / 2, math.pi / 6, -math.pi / 6)]
            p.shape(at.both(*arms), FLAKE)
    return food(flakes, lambda p: _cloud(p, 70, SNOW_CLOUD, SNOW_CLOUD_LINE))


# 게임 이름 → 그리는 함수. 스프라이트의 이름이 임시 그림 (PlaceholderSeasons 의 SPR_Icon_Weather*) 과 같다.
WEATHER = {"WeatherClear": weather_clear, "WeatherRain": weather_rain, "WeatherSnow": weather_snow}


# ---------- 축제의 표와 깃발, 먹은 표시 (M10i) ----------
# 화면의 작은 자리 (가장 작게 39 px) 에 서는 셋이다: 속 그림은 하나씩만 둔다. 색은 축제 가구와 같은 것을 쓴다 (분홍은 쓰지 않는다).

TICKET = (255, 236, 160)
TICKET_LINE = (240, 204, 110)
STAMP = (246, 136, 118)
FLAG_SKY = (142, 196, 232)
LANTERN = (250, 168, 84)
LANTERN_LINE = (226, 132, 52)
LANTERN_CAP = (134, 90, 64)
STRING = (120, 84, 62)


def ticket():
    """축제의 표: 양옆에 반원 홈이 난 가로로 긴 표 한 장, 가운데에 발바닥 도장. 조금 기울어 있다 (동전의 곧은 원과 갈린다)."""
    cx, cy, w, h, r, notch, deg = 64.0, 64.0, 106.0, 64.0, 9.0, 10.5, -13
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2

    def arc(ox, oy, radius, a0, a1, n=10):
        return [(ox + radius * math.cos(a), oy + radius * math.sin(a)) for a in np.linspace(math.radians(a0), math.radians(a1), n)]
    edge = (arc(x0 + r, y0 + r, r, 180, 270) + arc(x1 - r, y0 + r, r, 270, 360) + arc(x1, cy, notch, 270, 90, 14)
            + arc(x1 - r, y1 - r, r, 0, 90) + arc(x0 + r, y1 - r, r, 90, 180) + arc(x0, cy, notch, 90, -90, 14))
    place = lambda pts: turned(pts, cx, cy, deg)

    def stamp(d):
        for x in (x0 + 22.5, x1 - 22.5):                                     # 뜯는 자리의 점선
            for y in np.arange(y0 + 9.0, y1 - 6.0, 11.0):
                at.line(d, place([(x, y), (x, y + 5.5)]), TICKET_LINE, 2.6)
        fill_poly(d, place(ring(cx, cy + 9.5, [13.5, 13, 11.8, 11.8, 13, 13.5, 11.4, 11])), STAMP)
        for x, y, rad in ((-18.0, -1.5, 5.8), (-7.0, -13.5, 6.4), (7.0, -13.5, 6.4), (18.0, -1.5, 5.8)):
            px, py = place([(cx + x, cy + y)])[0]
            at.dot(d, px, py, rad, STAMP)
    return food(lambda p: p.shape(at.poly(*place(edge)), TICKET, stamp))


def festival():
    """축제의 깃발: 늘어진 줄에 삼각 깃발 셋 (산호·버터·하늘) 과 가운데에 매단 종이 등 하나."""
    sag = lambda x: 20.0 + 15.0 * (1 - ((x - 64.0) / 56.0) ** 2)               # 줄의 높이

    def rope(p):
        pts = [(x, sag(x)) for x in np.linspace(8, 120, 24)]
        p.shape(lambda d: d.line([(a * at.SS, b * at.SS) for a, b in pts], fill=255, width=int(3.2 * at.SS), joint="curve"), STRING, outline=False)
        p.shape(at.stick(64, sag(64), 64, 70, 3.2), STRING, outline=False)

    def flags(p):
        for x, color in ((24.0, STAMP), (64.0, TICKET), (104.0, FLAG_SKY)):
            half = 16.5
            p.shape(at.poly((x - half, sag(x - half) - 1.5), (x + half, sag(x + half) - 1.5), (x + (64 - x) * 0.06, sag(x) + 36.0)), color)

    def lamp(p):
        def ribs(d):
            for k in (-0.55, 0.0, 0.55):
                at.line(d, curve((64 + k * 12, 75.5), (64 + k * 34, 93.0), (64 + k * 12, 110.5)), LANTERN_LINE, 2.6)
        p.shape(at.oval(64, 93, 23, 19), LANTERN, ribs)
        for y in (72.5, 108.5):
            p.shape(at.rect(54, y, 74, y + 7, 2.5), LANTERN_CAP)
    return food(rope, flags, lamp)


def fed():
    """먹은 표시: 김이 두 가닥 오르는 밥그릇. 하늘색 그릇에 크림색 밥이 수북하다."""
    def steam(x):
        pts = [(x + 4.5 * math.sin(i * 0.55), 44 - i * 2.3) for i in range(13)]

        def mask(d):
            d.line([(a * at.SS, b * at.SS) for a, b in pts], fill=255, width=int(6.5 * at.SS), joint="curve")
            for a, b in (pts[0], pts[-1]):
                d.ellipse(at.S(a - 3.25, b - 3.25, a + 3.25, b + 3.25), fill=255)
        return lambda p: p.shape(mask, STEAM)

    def bowl(d):
        d.pieslice(at.S(12, 26, 116, 114), 0, 180, fill=255)
        d.rounded_rectangle(at.S(44, 106, 84, 118), radius=4 * at.SS, fill=255)
    return food(
        steam(46), steam(82),
        lambda p: p.shape(at.oval(64, 66, 41, 18), CREAM, lambda d: at.line(d, curve((44, 57), (52, 52), (62, 54)), CUSTARD, 3.0)),
        lambda p: p.shape(bowl, BOWL, lambda d: at.band(d, 0, 84, 128, 93, BOWL_LINE)),
        lambda p: p.shape(at.rect(8, 64, 120, 75, 5.5), BOWL))


# 게임 이름 → 그리는 함수. 스프라이트의 이름이 임시 그림 (PlaceholderFestival 의 SPR_Icon_Ticket·SPR_Icon_Festival, PlaceholderCooking 의 SPR_Icon_Fed) 과 같다.
MARKS = {"Ticket": ticket, "Festival": festival, "Fed": fed}


# ---------- 가구 (M10h): 칸에 놓이는 타일과 같은 걸음 ----------

# 가장자리를 부드럽게 줄일 때 번지는 몫 (px). 없으면 캣닙 쿠션의 왼쪽이 상자를 1 px 넘는다 (게임의 상자 검사가 잡는다).
ICON_SLACK = 0.5


def furniture_icon(steps):
    """가구의 아이콘 128²: 칸의 타일을 그리는 걸음 (make_furniture, 100² 의 좌표) 을 겉선까지 BOX (112²) 에 들게 키우거나 줄여 가운데에 놓는다.
    겉선은 놓은 뒤에 다른 아이콘과 같은 굵기로 두른다. 발밑의 그림자는 타일에만 있다. 그림과 아이콘이 한 원본이라 어긋날 수 없다."""
    x0, y0, x1, y1 = mf.paint(steps, FOOD_OUTLINE).extent
    zoom = (BOX - ICON_SLACK - 2 * FOOD_OUTLINE) / max(x1 - x0, y1 - y0)
    view = (zoom, CANVAS / 2 - zoom * (x0 + x1) / 2, CANVAS / 2 - zoom * (y0 + y1) / 2)
    return mf.paint(steps, FOOD_OUTLINE, view, CANVAS).finish()


HOME_DOOR = (112, 76, 62)
PLUS = (104, 174, 100)
PLUS_MARK = (255, 252, 240)


def home_expansion():
    """집 넓히기 (가구 노점의 줄에 가구와 함께 선다): 하늘색 지붕의 내 집과 초록 더하기 딱지. 지붕의 색은 농장의 집 (village.home.roof), 딱지는 넓히기 표지판의 것이다."""
    home = mv.load_spec()["village"]["home"]
    roof = home["roofs"][home["roof"]]
    roof_color, roof_line = tuple(roof["roof"]), tuple(roof["line"])

    def wall(p):
        def door(d):
            d.rounded_rectangle(at.S(46, 76, 72, 120), radius=12 * at.SS, fill=at.WOOD_DARK, corners=(True, True, False, False))
            d.rounded_rectangle(at.S(50.5, 80.5, 67.5, 120), radius=8 * at.SS, fill=HOME_DOOR, corners=(True, True, False, False))
        p.shape(at.rect(24, 58, 96, 108, 4), at.WALL, door)

    def top(p):
        def rows(d):
            for y, half in ((40, 22), (53, 36)):
                at.line(d, curve((59 - half, y), (59, y + 3.5), (59 + half, y)), roof_line, 2.4)
        p.shape(at.poly((10, 66), (48, 21), (70, 21), (108, 66)), roof_color, rows)

    def plus(p):
        def mark(d):
            for x0, y0, x1, y1 in ((85.5, 92, 110.5, 100), (94, 83.5, 102, 108.5)):
                d.rounded_rectangle(at.S(x0, y0, x1, y1), radius=4 * at.SS, fill=PLUS_MARK)
        p.shape(at.oval(98, 96, 20, 20), PLUS, mark)
    return food(wall, top, plus)


# 가구의 아이콘: 게임의 가구 id (make_furniture.IDS). 집 넓히기는 아이템이 아니지만 같은 창의 같은 줄에 선다.
EXTRAS = {"HomeExpansion": home_expansion}


# 게임 이름 → 그리는 함수 (전부 코드로 그린다)
FOODS = {
    "Egg": egg, "Milk": milk, "Cheese": cheese, "PickledEgg": pickled_egg, "AgedCheese": aged_cheese,
    "FishSkewer": fish_skewer, "Salad": salad, "HotPot": hot_pot, "Pudding": pudding, "CatnipCookie": catnip_cookie,
    "CarrotCake": carrot_cake, "CheeseOmelet": cheese_omelet, "EggSalad": egg_salad,
}


def drawing(name):
    """그 이름의 아이콘을 그리는 함수 (BASICS, GATHERED, FOODS, WEATHER, MARKS, EXTRAS 가운데 하나)."""
    return {**BASICS, **GATHERED, **FOODS, **WEATHER, **MARKS, **EXTRAS}[name]


def build(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, draw in list(BASICS.items()) + list(GATHERED.items()) + list(FOODS.items()) + list(WEATHER.items()) + list(MARKS.items()) + list(EXTRAS.items()):
        p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
        pp.save_png(icon(draw()), p)
        made[name] = p
    for name in mf.IDS:                                   # 가구: 타일과 같은 걸음을 상자에 맞춰 다시 굽는다
        p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
        pp.save_png(furniture_icon(mf.steps_of(name)), p)
        made[name] = p
    return made


def build_ground(out_dir):
    """땅에 놓는 작은 그림들 → out_dir/SPR_Produce_<이름>.png."""
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, (visible_height, outline) in GROUND.items():
        p = os.path.join(out_dir, f"SPR_Produce_{name}.png")
        pp.save_png(ground(drawing(name)(), visible_height, outline), p)
        made[name] = p
    return made


def build_bites(out_dir):
    """말풍선에 담기는 먹이들 → out_dir/SPR_Food_<이름>.png."""
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, (draw, longest) in BITES.items():
        p = os.path.join(out_dir, f"SPR_Food_{name}.png")
        pp.save_png(bite(draw(), longest, BITE_OUTLINE), p)
        made[name] = p
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=GAME_OUT)
    ap.add_argument("--ground-out", default=GROUND_OUT, help="땅에 놓는 작은 그림 (SPR_Produce_*) 과 말풍선의 먹이 (SPR_Food_*) 를 둘 폴더")
    a = ap.parse_args(argv)
    made = build(a.out)
    print(f"{len(made)} 장 → {a.out}")
    made = dict(build_ground(a.ground_out), **{f"Food{k}": v for k, v in build_bites(a.ground_out).items()})
    print(f"{len(made)} 장 → {a.ground_out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
