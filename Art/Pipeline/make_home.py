"""내 집의 그림 (M10g): 농장의 집, 닫힌 목장 길, 집 안의 시설 넷과 침대, 방의 타일을 코드로 그린다 → 게임 크기 PNG (1 칸 = 100 px).
침대에서 자는 고양이 앞에 겹치는 덮개 (M10h, SPR_HomeBed_Cover) 도 여기서 그린다. 이불 속과 이불 위는 village.home.sleep 이 고른다.

문법은 공방의 오두막 (make_atelier) 과 같다: 납작한 색, 도형마다 굵은 겉선 (village.outline_px), 가는 안쪽 선, 4배로 그려 줄임.
굵은 겉선은 누를 수 있는 것 (집, 닫힌 길, 시설, 침대) 에만 쓴다. 방의 타일 (마루, 벽, 벽의 윗면, 창과 액자) 은 바깥의 땅 타일처럼
겉선 없이 그려 배경으로 읽힌다. 색은 spec.json 의 village.home 에 있다 (집 안의 색 interiors, 지붕 roofs, 고른 것 interior·roof).

  python make_home.py --out DIR                          # 고른 색으로 전부
  python make_home.py --out DIR --interior mint --roof coral   # 시안의 다른 색 (게임 폴더에는 쓰지 않는다)

게임 폴더는 Painted/Village 이고 PaintedArt.json 에 줄이 있다. 실수로 시안의 색을 들이지 않게 --out 을 꼭 준다.
같은 코드와 spec 이면 같은 바이트 (postprocess.save_png).

방의 생김 (M10g 설계 §4.3. 칸의 좌표는 왼쪽 아래가 (0, 0), 처음 집은 9 × 7):
- 마루: 바닥 칸마다 SPR_Tile_HomeFloor (변형 _B, _C. 널의 가로 줄은 세 장이 같은 높이라 아무렇게나 붙여도 이어진다).
- 북쪽 벽면: 줄 y 6 에 SPR_Tile_HomeWall (변형 _B), 그 위 줄 y 7 (격자 밖) 에 SPR_Tile_HomeWallTop (벽면의 윗부분 20 px + 벽의 윗면 30 px, 그 위는 투명).
- 벽의 윗면 띠 30 px: 옆벽 칸에 SPR_Tile_HomeEdge_W / _E, 앞벽 칸에 _S, 네 구석 칸에 _SW / _SE / _NW / _NE (북쪽 둘은 줄 y 7).
- 문 칸: SPR_Tile_HomeEdge_Door (띠가 끊긴 문턱과 아래로 나온 깔개).
- 벽의 꾸밈 (시설이 없는 벽 칸의 표시 층): SPR_Tile_HomeDecor_Window (커튼 친 창), _Frame (액자), _Plant (선반의 화분).
"""
import argparse
import glob
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

import make_atelier as at
import make_village as mv
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
HERO_ART = os.path.normpath(os.path.join(HERE, "..", "..", "Shared", "com.catgames.cats", "Runtime", "Art", "Hero"))

CELL = 100
TS = 4                  # 타일을 그리는 배수
HOUSE_W = 312           # 집의 캔버스 폭: 세 칸 + 처마 (출하 상자의 그림이 x 24.11 에서 시작한다, 설계 §5.2)
HOUSE_RIDGE = 260       # 발에서 지붕 마루의 겉선까지의 한도 (집 뒤에 선 고양이의 머리가 보인다)
STATION = (100, 80)     # 시설의 캔버스
STATION_HEIGHT = 75     # 시설의 보이는 키의 한도 (꺾쇠의 윗변이 위 띠 아래에 든다, 설계 §4.3)
TABLE_HEIGHT = 49       # 작업대의 한도 (목표 판에 닿지 않는다, 설계 §4.4)
STATION_SPAN = (14, 86) # 붙어 선 것들 (침대, 작업대, 책장, 일꾼 게시판) 의 몸의 폭 (겉선 앞). 한 칸에 0.8 칸의 그림이다.
                        # 이웃을 감싼 꺾쇠의 획이 이 그림에 걸치지 않는 한도다: 꺾쇠는 그림의 그물에서 0.04 칸 떨어져 놓이고
                        # 획이 바깥으로 0.07 칸, 숨쉬기로 0.03 칸 더 나간다 (ActionTargetMark, HomeArtTests 가 본다).
BED = (100, 120)

DOOR_DARK = (112, 76, 62)
DOOR_FLOOR = (160, 114, 84)
CORK = (238, 206, 148)
PAPER = (255, 253, 246)
NOTE_YELLOW = (255, 236, 160)
NOTE_MINT = (198, 232, 214)
PIN = (238, 112, 100)
STOVE = (122, 124, 140)
STOVE_DARK = (94, 96, 112)
STOVE_LIGHT = (168, 170, 184)
EMBER = (74, 60, 64)
FIRE = (250, 146, 62)
FIRE_LIGHT = (255, 214, 96)
FIRE_ROWS = (50, 56.5)  # 아궁이 문의 불빛 창 (캔버스의 줄). 앞에 선 고양이의 귀 끝 (줄 56) 보다 위, 두 귀 사이 (줄 64) 와는 문의 어두운 면으로 떨어져 있다
STEAM_LINE = (170, 176, 196)
POT = (142, 196, 232)
POT_LINE = (104, 160, 204)
SHEET = (255, 253, 246)
SHEET_LINE = (226, 220, 208)
BLANKET = (246, 170, 186)
BLANKET_LIGHT = (255, 214, 222)
BLANKET_LINE = (228, 140, 160)
BOOKS = ((238, 112, 100), (142, 196, 232), (250, 204, 92), (134, 202, 112), (204, 180, 238), (250, 168, 150))
SIGN = (255, 250, 238)
SIGN_PAW = (240, 140, 150)
LEAF = (134, 202, 112)
LEAF_DARK = (96, 170, 88)


INDOOR_LIGHT = (1.0, 0.94, 0.84)   # 집 안의 빛 (게임의 SO_DaySettings_Main._indoorLight)
FUR_CHEESE = (254, 223, 185)        # 기본 털 (치즈 태비) 의 몸 색: SPR_CatHero_CheeseTabby_Stand 의 가장 넓은 털 색
FLOOR_FUR_MIN = 15                  # 마루와 기본 털의 색차 (화면값의 ΔE CIE76) 의 아래 한도. 10 이던 처음 마루에서는 고양이가 바닥에 묻혔다


def home_spec():
    return mv.load_spec()["village"]["home"]


def screen(color, light=INDOOR_LIGHT):
    """집 안에서 화면에 보이는 색 (sRGB 0–255). 게임은 Linear 색 공간이라 빛을 선형 값에 곱한다: sRGB 값에 그대로 곱하면 어긋남이 두 배로 나온다."""
    c = np.asarray(color, np.float64) / 255
    lin = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4) * np.asarray(light, np.float64)
    return np.where(lin <= 0.0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - 0.055) * 255


def delta_e(a, b):
    """두 sRGB 색의 색차 (CIE76, D65)."""
    def lab(color):
        c = np.asarray(color, np.float64) / 255
        lin = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
        xyz = np.array([[0.4124564, 0.3575761, 0.1804375], [0.2126729, 0.7151522, 0.0721750], [0.0193339, 0.1191920, 0.9503041]]) @ lin
        f = xyz / np.array([0.95047, 1.0, 1.08883])
        f = np.where(f > 0.008856, np.cbrt(f), 7.787 * f + 16 / 116)
        return np.array([116 * f[1] - 16, 500 * (f[0] - f[1]), 200 * (f[1] - f[2])])
    return float(np.linalg.norm(lab(a) - lab(b)))


def _c(v):
    return tuple(v)


# ---------- 농장의 집 ----------

def _square_window(p, cx, cy, w, h):
    """네모난 창: 나무 테와 십자 살 (오두막의 둥근 창과 갈린다)."""
    p.shape(at.rect(cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2, 6), at.WOOD_DARK)

    def cross(d):
        at.line(d, [(cx - w / 2, cy), (cx + w / 2, cy)], p.line, 2.6)
        at.line(d, [(cx, cy - h / 2), (cx, cy + h / 2)], p.line, 2.6)
    p.shape(at.rect(cx - w / 2 + 6, cy - h / 2 + 6, cx + w / 2 - 6, cy + h / 2 - 6, 3), at.GLASS, cross)


def _paw(d, cx, cy, r, color):
    """발바닥 무늬: 큰 볼록살 하나와 발가락 넷. (cx, cy) 는 큰 볼록살의 윗변 가운데이고 r 는 그 가로 반지름이다."""
    d.ellipse(at.S(cx - r, cy + r * 0.02, cx + r, cy + r * 1.5), fill=color)
    for dx, dy, k in ((-1.36, 0.1, 0.4), (-0.5, -0.7, 0.44), (0.5, -0.7, 0.44), (1.36, 0.1, 0.4)):
        at.dot(d, cx + dx * r, cy + dy * r, r * k, color)


def house(roof):
    """농장의 내 집: 큰 지붕 (키의 반 이상), 가운데의 열린 문, 양옆의 창과 꽃 상자, 문 위의 발바닥 무늬 판. 312 × 288.
    발은 세 칸 덩어리의 아랫변이고 문은 가운데 칸의 아래다 (문 안은 어둡다: 고양이가 문턱을 넘으면 집의 뒤가 되어 그 안으로 사라진다).
    마루의 겉선은 발에서 260 px 를 넘지 않는다. 굴뚝만 더 올라간다."""
    W, H = HOUSE_W, 288
    p = at.Painter(W, H)
    base, cx = p.base, W / 2
    color, line_color = _c(roof["roof"]), _c(roof["line"])
    ridge = H - at.MARGIN - HOUSE_RIDGE + p.ow + 6      # 용마루 (at._ridge 는 y - 5 까지 올라간다) 의 겉선이 한도에 닿는 줄
    eave = 176
    at._chimney(p, 216, 242, 14, 100)
    at._wall(p, 32, eave - 8, W - 32, base)
    # 문: 나무 틀과 어두운 안. 바닥 쪽에 안의 마루가 조금 보인다.
    p.shape(at.rect(cx - 37, 190, cx + 37, base, 4), at.WOOD_DARK)

    def inside(d):
        at.band(d, 0, base - 12, W, base, DOOR_FLOOR)
    p.shape(lambda d: d.rounded_rectangle(at.S(cx - 28, 199, cx + 28, base), radius=24 * at.SS, fill=255,
                                           corners=(True, True, False, False)), DOOR_DARK, inside)
    for s in (-1, 1):
        _square_window(p, cx + s * 84, 214, 46, 42)
        at._flower_box(p, cx + s * 84, 240, 56)
    at._roof(p, 6, W - 6, eave, 72, W - 72, ridge, color, line_color, rows=(0.3, 0.54, 0.78))
    at._ridge(p, 72, W - 72, ridge, line_color)
    # 문 위의 판: 발바닥 무늬의 둥근 네모 판. 얼굴은 그리지 않는다 (흰 고양이 얼굴은 모찌로 읽혔다: 누구의 집인지는 무늬가 말한다).
    fx, fy, rx, ry = cx, 160, 24, 19
    p.shape(at.rect(fx - rx, fy - ry, fx + rx, fy + ry, 11), SIGN, lambda d: _paw(d, fx, fy - 4.5, 9.4, SIGN_PAW))
    return p.finish()


# ---------- 닫힌 목장 길 ----------

def gate():
    """닫힌 나무 문: 기둥 둘, 가로대 둘에 세로 살, 가운데를 잠근 빗장과 자물쇠. 울타리의 색과 겉선 굵기다. 100 × 104."""
    f = mv.load_spec()["village"]["fence"]
    post_c, rail_c = _c(f["post_color"]), _c(f["rail_color"])
    p = at.Painter(100, 104, outline=f["outline"])
    base = p.base
    for y in (base - 58, base - 26):                       # 가로대 (살 뒤)
        p.shape(at.rect(16, y, 84, y + 9, 2), rail_c)
    tops = (base - 66, base - 72, base - 72, base - 66)    # 세로 살: 가운데가 높다
    for i, top in enumerate(tops):
        x = 26 + i * 12.6
        p.shape(at.poly((x, base - 7), (x, top + 6), (x + 5, top), (x + 10, top + 6), (x + 10, base - 7)), post_c)
    for x in (7, 79):                                       # 기둥
        p.shape(at.rect(x, base - 76, x + 14, base, 7), post_c,
                lambda d, x=x: at.line(d, [(x + 7, base - 50), (x + 7, base - 22)], rail_c, 1.6))
    p.shape(at.rect(22, base - 45, 78, base - 37, 3), at.WOOD_DARK)   # 빗장

    def keyhole(d):
        at.dot(d, 50, base - 36, 2.2, p.line)
    p.shape(lambda d: d.arc(at.S(44, base - 52, 56, base - 36), 180, 360, fill=255, width=int(3.2 * at.SS)), at.METAL_LINE)
    p.shape(at.rect(42, base - 44, 58, base - 29, 4), at.METAL, keyhole)
    return p.finish()


# ---------- 집 안의 시설 넷과 침대 ----------

def craft_table():
    """작업대: 낮은 상에 서랍 하나, 위에 나무망치와 널 조각. 넷 가운데 가장 낮다. 폭은 STATION_SPAN 안이다."""
    p = at.Painter(*STATION)
    b = p.base
    x0, x1 = STATION_SPAN
    p.shape(at.rect(x0 + 14, b - 13, x1 - 14, b - 7, 2), at.WOOD_DARK)
    for x in (x0 + 6, x1 - 16):
        p.shape(at.rect(x, b - 20, x + 10, b, 2), at.WOOD_DARK)

    def drawer(d):
        at.line(d, [(37, b - 23), (37, b - 14)], at.WOOD_LINE)
        at.line(d, [(63, b - 23), (63, b - 14)], at.WOOD_LINE)
        at.dot(d, 50, b - 19, 2.6, at.WOOD_LINE)
    p.shape(at.rect(x0 + 4, b - 25, x1 - 4, b - 14, 2), at.WOOD, drawer)
    p.shape(at.rect(x0, b - 31, x1, b - 24, 3), at.WOOD_LIGHT)          # 상판
    p.shape(at.rect(57, b - 38, 80, b - 31, 2), at.WOOD)                # 널 조각
    p.shape(at.stick(37, b - 35.5, 51, b - 33.6, 4.2), at.WOOD_DARK)    # 망치 자루
    p.shape(at.rect(23, b - 41, 37, b - 31, 2.5), PIN)                  # 망치 머리
    return p.finish()


def bookshelf():
    """책장: 나무 틀에 색색의 책등 두 줄. 위에 화분과 눕힌 책 두 권이 있어 실루엣의 윗변이 울퉁불퉁하다 (옆의 일감 판과 갈린다)."""
    p = at.Painter(*STATION)
    b = p.base
    top = 19
    # 위에 올린 것: 왼쪽에 화분, 오른쪽에 눕힌 책 둘
    p.shape(at.both(at.oval(27, top - 7, 6.5, 5), at.oval(36, top - 8, 6, 5), at.oval(31.5, top - 5, 7, 4)), LEAF,
            lambda d: at.dot(d, 33, top - 8, 1.6, LEAF_DARK))
    p.shape(at.poly((25, top - 5), (39, top - 5), (37, top + 2), (27, top + 2)), (240, 150, 128))
    p.shape(at.rect(52, top - 5.5, 80, top + 1, 1.5), BOOKS[1], lambda d: at.line(d, [(57, top - 5), (57, top)], PAPER, 1.6))
    p.shape(at.rect(55, top - 11, 77, top - 5.5, 1.5), BOOKS[0], lambda d: at.line(d, [(72, top - 10.5), (72, top - 6)], PAPER, 1.6))
    p.shape(at.rect(14, top, 86, b, 3), at.WOOD_DARK)
    x0, x1, y0, mid, y1 = 20, 80, top + 6, 44, b - 7

    def books(d):
        at.band(d, x0, mid, x1, mid + 5, at.WOOD_DARK)
        at.line(d, [(x0, mid), (x1, mid)], at.WOOD_LINE, 1.4)
        at.line(d, [(x0, mid + 5), (x1, mid + 5)], at.WOOD_LINE, 1.4)
        rows = ((mid, ((8.5, 16, 0), (6.5, 13, 2), (9.5, 17, 1), (7.5, 14, 3), (8.5, 16.5, 4), (6.5, 12, 5), (9, 15, 0))),
                (y1, ((7.5, 13.5, 3), (9.5, 16, 4), (6.5, 11.5, 2), (8.5, 15, 0), (7.5, 12.5, 1), (8.5, 15.5, 2), (7, 13.5, 5))))
        for floor, row in rows:
            x = x0 + 1.2
            for w, h, c in row:
                at.band(d, x, floor - h, x + w, floor, BOOKS[c])
                at.line(d, [(x + w, floor - h), (x + w, floor)], at.WOOD_LINE, 1.2)
                at.line(d, [(x + 2, floor - h + 3.5), (x + w - 2, floor - h + 3.5)], PAPER, 1.4)
                x += w + 0.6
    p.shape(at.rect(x0, y0, x1, y1), at.WOOD_LIGHT, books)
    return p.finish()


def work_board():
    """일꾼 게시판: 두 다리로 선 코르크 판에 쪽지 셋과 발바닥 도장. 판 아래가 비어 다리가 보인다. 폭은 STATION_SPAN 안이다."""
    p = at.Painter(*STATION)
    b = p.base
    x0, x1 = STATION_SPAN
    p.shape(at.rect(x0 + 15, b - 12, x1 - 15, b - 6, 2), at.WOOD_DARK)
    for x in (x0 + 11, x1 - 19):
        p.shape(at.rect(x, 46, x + 8, b, 2), at.WOOD_DARK)
    p.shape(at.rect(x0, 5, x1, 54, 5), at.WOOD_DARK)

    def notes(d):
        for (nx, ny, nw, nh, c) in ((23, 15, 17, 24, PAPER), (43, 13, 15, 18, NOTE_YELLOW), (61, 17, 15, 22, NOTE_MINT)):
            at.band(d, nx, ny, nx + nw, ny + nh, c)
            for k in range(2):
                at.line(d, [(nx + 4, ny + 9 + k * 6), (nx + nw - 4, ny + 9 + k * 6)], at.WOOD_LINE, 1.5)
            at.dot(d, nx + nw / 2, ny + 2, 2.6, PIN)
        # 발바닥 도장
        at.dot(d, 50.5, 41, 4.2, PIN)
        for dx, dy in ((-5.5, -4.5), (-1.8, -7.4), (2.6, -7), (6, -3.6)):
            at.dot(d, 50.5 + dx, 41 + dy, 1.8, PIN)
    p.shape(at.rect(x0 + 6, 11, x1 - 6, 48, 2), CORK, notes)
    return p.finish()


def _wisp(x, y0, y1, sway, width):
    """김 한 가닥: (x, y0) 에서 y1 까지 오르며 좌우로 sway 만큼 흔들리는 줄 (끝이 둥글다)."""
    n = 16
    pts = [(x + sway * math.sin(i / n * math.pi * 2), y0 + (y1 - y0) * i / n) for i in range(n + 1)]

    def mask(d):
        d.line([(a * at.SS, b * at.SS) for a, b in pts], fill=255, width=int(round(width * at.SS)), joint="curve")
        for a, b in (pts[0], pts[-1]):
            d.ellipse(at.S(a - width / 2, b - width / 2, a + width / 2, b + width / 2), fill=255)
    return mask


def stove():
    """화덕: 쇠 몸통, 위로 솟은 연통, 상판의 파란 두 귀 냄비와 김 두 가닥. 무엇인지는 위쪽에서 읽힌다.
    불은 아궁이 문 위쪽의 작은 둥근 창으로만 비친다 (불꽃의 모양이 없다). 앞 칸에 선 고양이는 화덕의 발에서 귀 끝이 20 px, 두 귀 사이가 12 px 까지
    올라온다: 창은 그 위에 있고 머리와는 문의 어두운 면 8 px 로 떨어져 있다. 가운데에 크게 뚫린 불구멍과 솟은 불꽃은 두 귀 사이로 이어져
    머리에 불이 붙은 것처럼 보였다 (M10g 리뷰). 김은 겉선 없는 가는 줄이다 (겉선을 두르면 12 px 안에서 덩어리가 된다)."""
    p = at.Painter(*STATION)
    b = p.base
    p.shape(at.rect(64, 5, 78, 35, 2), at.METAL, lambda d: at.band(d, 0, 12, 100, 17, at.METAL_LINE))
    for x, y1 in ((29, 4.5), (42, 6)):                                            # 김
        p.shape(_wisp(x, 12.5, y1, 2.0, 3.0), STEAM_LINE, outline=False)
    for x in (20, 52):                                                          # 냄비의 두 귀
        p.shape(at.oval(x, 26.5, 4.2, 3), POT_LINE)
    p.shape(at.rect(22, 20.5, 50, 37, 5), POT, lambda d: at.band(d, 0, 29.5, 100, 37, POT_LINE))
    p.shape(at.rect(19, 17.5, 53, 22.5, 2.5), POT_LINE)

    def body(d):
        at.band(d, 0, b - 9, 100, b, STOVE_DARK)
        for x in (21, 79):
            at.dot(d, x, 46, 2, STOVE_LIGHT)
    p.shape(at.rect(13, 36, 87, b, 5), STOVE, body)
    p.shape(at.rect(9, 33, 91, 41, 3), STOVE_LIGHT)

    def door(d):
        x0, y0, x1, y1 = 41, FIRE_ROWS[0], 59, FIRE_ROWS[1]                       # 불빛이 비치는 둥근 창
        d.rounded_rectangle(at.S(x0 - 1.4, y0 - 1.4, x1 + 1.4, y1 + 1.4), radius=7.4 * at.SS, fill=EMBER, corners=(True, True, False, False))
        d.rounded_rectangle(at.S(x0, y0, x1, y1), radius=6 * at.SS, fill=FIRE, corners=(True, True, False, False))
        d.rounded_rectangle(at.S(x0 + 4, y0 + 3, x1 - 4, y1), radius=4 * at.SS, fill=FIRE_LIGHT, corners=(True, True, False, False))
        at.line(d, [(43, 63), (57, 63)], STOVE_LIGHT, 2.6)                        # 손잡이
    p.shape(lambda d: d.rounded_rectangle(at.S(33, 45.5, 67, b - 3), radius=11 * at.SS, fill=255, corners=(True, True, False, False)),
            STOVE_DARK, door)
    return p.finish()


def bed():
    """침대: 고양이 귀가 달린 머리판, 흰 베개, 접어 내린 분홍 이불과 발바닥 무늬, 낮은 발판. 머리가 북쪽 벽에 닿는다. 폭은 STATION_SPAN 이다."""
    p = at.Painter(*BED)
    b = p.base
    head = 20
    x0, x1 = STATION_SPAN
    p.shape(at.both(at.rect(x0, head, x1, head + 40, 14), at.poly((x0 + 4, head + 14), (x0 + 6, 5), (x0 + 25, head + 2)),
                    at.poly((x1 - 4, head + 14), (x1 - 6, 5), (x1 - 25, head + 2))), at.WOOD,
            lambda d: at.line(d, [(x0 + 16, head + 11), (x1 - 16, head + 11)], at.WOOD_LINE))
    p.shape(at.rect(x0, head + 22, x1, b, 6), at.WOOD_DARK)
    p.shape(at.rect(x0 + 5, head + 18, x1 - 5, b - 9, 7), SHEET)
    p.shape(at.rect(x0 + 15, head + 22, x1 - 15, head + 40, 8), SHEET, lambda d: at.line(d, [(x0 + 24, head + 35), (x1 - 24, head + 35)], SHEET_LINE, 1.6))

    def quilt(d):
        at.band(d, 0, head + 43, 100, head + 53, BLANKET_LIGHT)
        at.line(d, [(x0 + 5, head + 53), (x1 - 5, head + 53)], BLANKET_LINE, 1.5)
        cx, cy = 50, b - 25
        at.dot(d, cx, cy + 2.5, 7.2, SHEET)
        for dx, dy in ((-9.6, -5), (-3.4, -10.4), (3.8, -10.4), (10, -5)):
            at.dot(d, cx + dx, cy + dy, 3.1, SHEET)
    p.shape(at.rect(x0 + 5, head + 43, x1 - 5, b - 9, 7), BLANKET, quilt)
    _footboard(p)
    return p.finish()


def _footboard(p):
    """침대의 발치 판. 침대와 덮개가 같은 도형을 맨 나중에 그려 두 그림의 픽셀이 같다."""
    b = p.base
    x0, x1 = STATION_SPAN
    p.shape(at.rect(x0, b - 13, x1, b, 5), at.WOOD, lambda d: at.line(d, [(x0 + 13, b - 6.5), (x1 - 13, b - 6.5)], at.WOOD_LINE))


# 침대에서 자는 고양이 (M10h): 자는 그림 (주인공의 Sleep, 256² 을 CAT_SCALE 배) 의 발 줄과 가로 가운데를 침대 캔버스의 이 자리에 놓고,
# 그 위에 덮개를 겹친다. 게임의 자는 자리가 같은 값을 쓴다 (값이 바뀌면 함께 고친다).
CAT_SCALE = 0.4375       # 게임이 주인공을 놓는 배율 (PaintedCats.BodyScale)
SLEEP_TUCKED = (46, 100)   # 이불 속 (덮개 bed_cover(True)): (가로 가운데, 발 줄)
SLEEP_ON_TOP = (46, 108)   # 이불 위 (덮개 bed_cover(False)): 꼬리가 발치 판 뒤로 간다
QUILT_SPAN = (13.5, 86.5)  # 덮는 이불의 폭 (겉선 앞). 침대의 이불 (62 px) 로는 웅크린 몸 (79 px) 이 양옆으로 비어져 나온다
QUILT_TOP = 63             # 덮는 이불의 윗변 가운데 (침대 캔버스의 줄). 그 위로 베개와 머리가 남는다
HEAD_MIN = 600             # 덮개를 겹친 뒤에도 보여야 하는 자는 그림의 넓이 (px): 머리가 이불 위에 남았는지 본다


def bed_cover(tucked=True):
    """침대에서 자는 고양이 앞에 겹치는 덮개 (침대와 같은 캔버스, 같은 발 자리). tucked 면 몸을 덮는 볼록한 이불과 발치 판 (이불 속),
    아니면 발치 판만이다 (이불 위에 웅크린다). 이불은 침대의 폭까지 늘어져 웅크린 몸을 다 덮고, 접힌 단이 몸의 둥근 윗변을 따라간다."""
    p = at.Painter(*BED)
    b = p.base
    if tucked:
        x0, x1 = QUILT_SPAN
        top, side = QUILT_TOP, QUILT_TOP + 7
        arch = [(x0 + (x1 - x0) * t, side - (side - top) * math.sin(math.pi * t) ** 0.8) for t in np.linspace(0, 1, 40)]

        def quilt(d):
            d.polygon([(x * at.SS, (y + 9.5) * at.SS) for x, y in arch] + [(100 * at.SS, 0), (0, 0)], fill=BLANKET_LIGHT)
            at.line(d, [(x, y + 9.5) for x, y in arch], BLANKET_LINE, 1.5)
            cx, cy = 50, b - 22
            at.dot(d, cx, cy + 2.5, 7.2, SHEET)
            for dx, dy in ((-9.6, -5), (-3.4, -10.4), (3.8, -10.4), (10, -5)):
                at.dot(d, cx + dx, cy + dy, 3.1, SHEET)
        p.shape(at.poly(*(arch + [(x1, b - 9), (x0, b - 9)])), BLANKET, quilt)
    _footboard(p)
    return p.finish()


# ---------- 방의 타일 ----------

class Tile:
    """타일 한 칸 (100²) 을 TS 배로 그려 줄인다. 겉선이 없다. 좌표는 게임 px 이고 (0, 0) 이 왼쪽 위다."""

    def __init__(self, fill=None):
        self.im = Image.new("RGBA", (CELL * TS, CELL * TS), (tuple(fill) + (255,)) if fill else (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def box(self, x0, y0, x1, y1, color, r=0, corners=None):
        xy = [round(x0 * TS), round(y0 * TS), round(x1 * TS) - 1, round(y1 * TS) - 1]
        if r:
            self.d.rounded_rectangle(xy, radius=r * TS, fill=tuple(color) + (255,), corners=corners)
        else:
            self.d.rectangle(xy, fill=tuple(color) + (255,))

    def line(self, pts, color, width):
        self.d.line([(x * TS, y * TS) for x, y in pts], fill=tuple(color) + (255,), width=max(1, round(width * TS)), joint="curve")

    def dot(self, cx, cy, r, color):
        self.d.ellipse([(cx - r) * TS, (cy - r) * TS, (cx + r) * TS, (cy + r) * TS], fill=tuple(color) + (255,))

    def oval(self, cx, cy, rx, ry, color):
        self.d.ellipse([(cx - rx) * TS, (cy - ry) * TS, (cx + rx) * TS, (cy + ry) * TS], fill=tuple(color) + (255,))

    def poly(self, pts, color):
        self.d.polygon([(x * TS, y * TS) for x, y in pts], fill=tuple(color) + (255,))

    def finish(self, bleed=None):
        """RGBA 100². 투명한 곳의 색은 bleed (Bilinear 가 가장자리에서 검은 테를 섞지 않게) 또는 0 이다."""
        a = np.asarray(self.im, np.float32)
        al = a[..., 3:] / 255
        pre = (a[..., :3] * al).reshape(CELL, TS, CELL, TS, 3).mean((1, 3))
        al = al.reshape(CELL, TS, CELL, TS, 1).mean((1, 3))
        rgb = np.where(al > 1e-4, pre / np.maximum(al, 1e-6), 0.0)
        out = np.clip(np.rint(np.dstack([rgb, al * 255])), 0, 255).astype(np.uint8)
        out[out[..., 3] == 0, :3] = tuple(bleed) if bleed else (0, 0, 0)
        return out


# 널은 한 칸에 석 줄이다. 줄 사이의 금은 칸의 경계를 피해 세 장이 같은 높이에 둔다: 아무렇게나 붙여도 이어진다.
SEAMS = (100 / 6, 50.0, 500 / 6)
# 변형마다 널의 이음 (줄 0–3, x) 과 나뭇결 (x0, x1, y). 줄 0 과 3 은 위아래 칸과 이어지는 반 줄이라 이음을 두지 않고, 이음은 칸의 경계에서 10 px 안쪽에만 둔다.
FLOORS = {
    "": {"joints": ((1, 38), (2, 76)), "grain": ((56, 74, 30), (14, 30, 68), (70, 86, 92))},
    "_B": {"joints": ((2, 24),), "grain": ((16, 36, 8), (48, 62, 36), (60, 80, 64))},
    "_C": {"joints": ((1, 68),), "grain": ((22, 38, 26), (54, 72, 60), (12, 26, 94))},
}


def floor_tile(c, variant):
    t = Tile(c["floor"])
    for y in SEAMS:
        t.line([(-2, y), (CELL + 2, y)], c["floor_line"], 2.0)
    bands = (0,) + SEAMS + (CELL,)
    for row, x in variant["joints"]:
        t.line([(x, bands[row] + 1), (x, bands[row + 1] - 1)], c["floor_line"], 2.0)
    for x0, x1, y in variant["grain"]:
        t.line([(x0, y), (x1, y)], c["floor_grain"], 1.6)
    return t.finish()


WALL_FACE = 120          # 북쪽 벽면의 키 (px): 아랫장 100 + 윗장의 아래 20
TOP = 30                 # 벽 윗면의 띠
BASEBOARD = 9
PANEL = 44               # 아랫단 널벽의 키 (걸레받이 위)
BOARDS = (12.5, 37.5, 62.5, 87.5)


def _wallpaper(t, c, y0, y1, marks):
    t.box(0, y0, CELL, y1, c["wall"])
    for mx, my in marks:
        if y0 <= my <= y1:
            t.dot(mx, my, 2.6, c["wall_mark"])
            for k in range(4):
                a = math.pi / 4 + k * math.pi / 2
                t.dot(mx + 5.2 * math.cos(a), my + 5.2 * math.sin(a), 1.7, c["wall_mark"])


# 벽지의 무늬 자리 (아랫장의 px). 아랫장 둘과 윗장이 같은 격자 (50 × 40 의 엇갈림) 를 쓴다.
MARKS = [(x + (25 if row % 2 else 0), 30 - row * 20) for row in range(-1, 3) for x in (12.5, 62.5)]


def wall_tile(c, variant):
    """북쪽 벽면의 아랫장 (불투명): 벽지, 허리 몰딩, 세로 널의 아랫단, 걸레받이. 변형 _B 는 널에 옹이가 있다."""
    t = Tile(c["wall"])
    floor = CELL
    panel_top = floor - BASEBOARD - PANEL
    _wallpaper(t, c, 0, panel_top, MARKS)
    t.box(0, panel_top, CELL, floor - BASEBOARD, c["panel"])
    for x in BOARDS:
        t.line([(x, panel_top + 2), (x, floor - BASEBOARD)], c["panel_line"], 1.8)
    if variant == "_B":
        t.oval(50, floor - BASEBOARD - 16, 2.6, 4.2, c["panel_line"])
    t.box(0, panel_top - 5, CELL, panel_top + 1, c["rail"])
    t.line([(-2, panel_top + 1), (CELL + 2, panel_top + 1)], c["rail_line"], 1.6)
    t.box(0, floor - BASEBOARD, CELL, floor, c["rail"])
    t.line([(-2, floor - BASEBOARD), (CELL + 2, floor - BASEBOARD)], c["rail_line"], 1.6)
    return t.finish()


def wall_top_tile(c):
    """북쪽 벽면의 윗장 (격자 밖의 줄): 벽지의 끝 20 px 와 그 위에 얹힌 벽의 윗면 30 px. 그 위는 방 밖의 어둠이다."""
    t = Tile()
    face = CELL - (WALL_FACE - CELL)
    _wallpaper(t, c, face, CELL, [(x, y + CELL) for x, y in MARKS])
    t.box(0, face - TOP, CELL, face, c["top"])
    t.line([(-2, face), (CELL + 2, face)], c["top_line"], 2.0)
    return t.finish(c["top"])


def edge_tile(c, piece):
    """벽의 윗면만 보이는 띠 (옆벽, 앞벽, 구석). 방 쪽 변에 가는 금 하나."""
    t = Tile()
    top, ln = c["top"], c["top_line"]
    if piece == "W":
        t.box(CELL - TOP, 0, CELL, CELL, top)
        t.line([(CELL - 1, -2), (CELL - 1, CELL + 2)], ln, 2.0)
    elif piece == "E":
        t.box(0, 0, TOP, CELL, top)
        t.line([(1, -2), (1, CELL + 2)], ln, 2.0)
    elif piece == "S":
        t.box(0, 0, CELL, TOP, top)
        t.line([(-2, 1), (CELL + 2, 1)], ln, 2.0)
    elif piece == "SW":
        t.box(CELL - TOP, 0, CELL, TOP, top)
    elif piece == "SE":
        t.box(0, 0, TOP, TOP, top)
    elif piece == "NW":
        t.box(CELL - TOP, CELL - (WALL_FACE - CELL) - TOP, CELL, CELL, top)
        t.line([(CELL - 1, CELL - (WALL_FACE - CELL)), (CELL - 1, CELL + 2)], ln, 2.0)
    elif piece == "NE":
        t.box(0, CELL - (WALL_FACE - CELL) - TOP, TOP, CELL, top)
        t.line([(1, CELL - (WALL_FACE - CELL)), (1, CELL + 2)], ln, 2.0)
    else:
        raise SystemExit(f"모르는 띠: {piece}")
    return t.finish(top)


def door_tile(c):
    """문 칸: 앞벽의 띠가 문설주 둘로 끊기고, 그 사이의 문턱 위로 발바닥 무늬의 깔개가 방 밖으로 나와 있다."""
    t = Tile()
    jamb = 13
    t.box(jamb, 0, CELL - jamb, TOP, c["sill"])
    t.line([(jamb, 1), (CELL - jamb, 1)], c["top_line"], 2.0)
    t.box(jamb + 5, 5, CELL - jamb - 5, 60, c["mat_line"], r=9)
    t.box(jamb + 7, 7, CELL - jamb - 7, 58, c["mat"], r=7)
    t.oval(50, 36, 8.4, 7.2, c["mat_light"])                # 깔개의 발바닥 무늬
    for dx, dy in ((-11, -6), (-4, -12.4), (4, -12.4), (11, -6)):
        t.oval(50 + dx, 36 + dy, 3.4, 3.8, c["mat_light"])
    for x0, x1 in ((0, jamb), (CELL - jamb, CELL)):
        t.box(x0, 0, x1, TOP, c["top"])
    t.line([(-2, 1), (jamb, 1)], c["top_line"], 2.0)
    t.line([(CELL - jamb, 1), (CELL + 2, 1)], c["top_line"], 2.0)
    t.line([(jamb, 0), (jamb, TOP)], c["top_line"], 2.0)
    t.line([(CELL - jamb, 0), (CELL - jamb, TOP)], c["top_line"], 2.0)
    return t.finish(c["top"])


def decor_tile(c, piece):
    """벽의 꾸밈 (표시 층, 겉선 없음). 좌표는 벽면 아랫장의 px 다."""
    t = Tile()
    wood, wood_line = at.WOOD_DARK, at.WOOD_LINE
    if piece == "Window":
        # 커튼 친 창: 밖은 보이지 않는다 (실내의 빛에는 낮밤이 없다). 나무 틀 안에 주름진 커튼 두 폭이 가운데에서 만나고, 물결 진 밑단 아래로 창턱이 보인다.
        t.box(15, 8, 85, 60, wood, r=4)
        t.box(20, 13, 80, 55, c["wall_mark"])
        folds = 6
        step = 60 / folds
        for i in range(folds):                                   # 밑단의 물결: 주름마다 둥근 끝
            t.oval(20 + step * (i + 0.5), 46.5, step / 2, 4.6, c["curtain"])
        t.box(20, 13, 80, 46.5, c["curtain"])
        for i in range(1, folds):
            x = 20 + step * i
            t.line([(x, 19), (x, 46)], c["curtain_line"], 2.6 if i == folds // 2 else 1.6)
        t.box(20, 13, 80, 19, c["curtain_line"])
        t.box(11, 4, 89, 10, wood, r=3)                          # 위의 봉과 아래의 창턱
        t.line([(13, 10), (87, 10)], wood_line, 1.4)
        t.box(11, 57, 89, 63, wood, r=3)
        t.line([(13, 57), (87, 57)], wood_line, 1.4)
    elif piece == "Frame":
        # 액자: 파란 물고기 한 마리
        t.line([(38, 14), (50, 4), (62, 14)], wood_line, 1.6)
        t.dot(50, 4, 2.4, wood_line)
        t.box(26, 13, 74, 53, wood, r=3)
        t.box(31, 18, 69, 48, at.WALL)
        t.oval(47, 33, 11, 7, (142, 196, 232))
        t.poly([(56, 33), (65, 26), (65, 40)], (142, 196, 232))
        t.dot(42, 31.5, 1.6, (40, 30, 28))
    elif piece == "Plant":
        # 벽 선반의 화분
        for ang, ln in ((-62, 17), (-24, 20), (0, 22), (24, 20), (62, 17)):
            a = math.radians(ang - 90)
            x1, y1 = 50 + ln * math.cos(a), 36 + ln * math.sin(a)
            t.line([(50, 36), (x1, y1)], LEAF_DARK, 2.0)
            t.oval(x1, y1, 5.2, 5.2, LEAF)
        t.poly([(40, 34), (60, 34), (57, 47), (43, 47)], (240, 150, 128))
        t.box(38, 31, 62, 36, (226, 122, 102), r=2)
        t.box(28, 47, 72, 52, wood, r=2)
        t.line([(30, 47), (70, 47)], wood_line, 1.4)
    else:
        raise SystemExit(f"모르는 꾸밈: {piece}")
    return t.finish()


EDGES = ("W", "E", "S", "SW", "SE", "NW", "NE")
DECOR = ("Window", "Frame", "Plant")


# ---------- 굽기 ----------

def check(name, arr, kind):
    """규격 (PaintedArtRules) 을 여기서도 본다: 타일 100², 키 큰 그림은 짝수 캔버스에 512 × 384 이하이고 보이는 맨 아래 줄이 발바닥 줄이다."""
    h, w = arr.shape[:2]
    if kind == "Tile":
        if (w, h) != (CELL, CELL):
            raise ValueError(f"{name}: 타일은 100² 이어야 한다 ({w}×{h})")
        return
    if w % 2 or h % 2 or w > 512 or h > 384:
        raise ValueError(f"{name}: 키 큰 그림의 캔버스 {w}×{h} 가 규격 밖이다")
    rows = np.where((arr[..., 3] > 0).any(1))[0]
    if h - 1 - rows.max() != at.MARGIN:
        raise ValueError(f"{name}: 맨 아래 줄이 발바닥 줄 ({at.MARGIN}) 이 아니다 ({h - 1 - rows.max()})")


def visible_height(arr):
    rows = np.where((arr[..., 3] > 0).any(1))[0]
    return int(rows.max() - rows.min() + 1)


def sleep_alpha(path, at_xy):
    """자는 그림 한 장을 게임의 배율로 줄여 침대 캔버스에 놓은 알파 (0–1, BED 의 크기). at_xy 는 (가로 가운데, 발 줄)."""
    im = Image.open(path).convert("RGBA").getchannel("A")
    size = round(im.width * CAT_SCALE)
    small = np.asarray(im.resize((size, size), Image.LANCZOS), np.float32) / 255
    w, h = BED
    out = np.zeros((h, w), np.float32)
    x, y = int(round(at_xy[0] - size / 2)), int(round(at_xy[1] - (im.height - at.MARGIN) * CAT_SCALE))
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + size, w), min(y + size, h)
    out[y0:y1, x0:x1] = small[y0 - y:y1 - y, x0 - x:x1 - x]
    return out, (x < 0 or x + size > w) and bool((small[:, :max(0, -x)] > 0.5).any() or (small[:, w - x:] > 0.5).any())


def check_sleep(bed_arr, cover_arr, tucked):
    """덮개와 자는 그림 (설계 §5.1). 발치 판이 침대 그림의 것과 같은 픽셀이고, 주인공의 자는 그림마다 침대의 폭 안에 들며,
    덮개를 겹친 뒤에도 머리가 보이고, 이불 속이면 이불의 윗변 아래로 몸이 비어져 나오지 않는다. 잰 값을 돌려준다 {털: (보이는 넓이, 비어져 나온 넓이)}."""
    foot = bed_cover(False)
    solid = foot[..., 3] == 255
    if not (cover_arr[solid] == bed_arr[solid]).all():
        raise ValueError("SPR_HomeBed_Cover: 발치 판이 침대 그림의 것과 다른 픽셀이다")
    paths = sorted(glob.glob(os.path.join(HERO_ART, "SPR_CatHero_*_Sleep.png")))
    if not paths:
        raise ValueError(f"자는 그림을 찾지 못했다: {HERO_ART}")
    cols = np.where((bed_arr[..., 3] > 127).any(0) | (cover_arr[..., 3] > 127).any(0))[0]
    cover = cover_arr[..., 3].astype(np.float32) / 255
    out = {}
    for path in paths:
        fur = os.path.basename(path).split("_")[2]
        a, clipped = sleep_alpha(path, SLEEP_TUCKED if tucked else SLEEP_ON_TOP)
        seen = np.where(a > 0.5)[1]
        if clipped or seen.min() < cols.min() - 1 or seen.max() > cols.max() + 1:
            raise ValueError(f"{fur}: 자는 그림 (x {seen.min()}–{seen.max()}) 이 침대의 폭 ({cols.min()}–{cols.max()}) 을 넘는다")
        shown = (a > 0.5) & (cover < 0.5)
        below = int(shown[QUILT_TOP + 14:].sum()) if tucked else 0
        out[fur] = (int(shown.sum()), below)
        if shown.sum() < HEAD_MIN:
            raise ValueError(f"{fur}: 덮개 위로 보이는 자는 그림이 {int(shown.sum())} px 뿐이다 (머리가 이불에 묻혔다. 한도 {HEAD_MIN})")
        if below:
            raise ValueError(f"{fur}: 이불 아래로 몸이 {below} px 비어져 나온다")
    return out


def room_tiles(c):
    """방의 타일 {이름: RGBA}. c 는 집 안의 색 (spec 의 village.home.interiors 의 한 줄)."""
    out = {}
    for suffix, variant in FLOORS.items():
        out["SPR_Tile_HomeFloor" + suffix] = floor_tile(c, variant)
    for suffix in ("", "_B"):
        out["SPR_Tile_HomeWall" + suffix] = wall_tile(c, suffix)
    out["SPR_Tile_HomeWallTop"] = wall_top_tile(c)
    for piece in EDGES:
        out["SPR_Tile_HomeEdge_" + piece] = edge_tile(c, piece)
    out["SPR_Tile_HomeEdge_Door"] = door_tile(c)
    for piece in DECOR:
        out["SPR_Tile_HomeDecor_" + piece] = decor_tile(c, piece)
    return out


STATIONS = {"SPR_HomeStation_CraftTable": (craft_table, TABLE_HEIGHT), "SPR_HomeStation_Bookshelf": (bookshelf, STATION_HEIGHT),
            "SPR_HomeStation_WorkBoard": (work_board, STATION_HEIGHT), "SPR_HomeStation_Stove": (stove, STATION_HEIGHT)}


def pieces(interior=None, roof=None):
    """{이름: (RGBA, 종류)}. interior·roof 를 주지 않으면 spec 에서 고른 것이다. 규격을 벗어나면 멈춘다."""
    h = home_spec()
    c = h["interiors"][interior or h["interior"]]
    apart = delta_e(screen(c["floor"]), screen(FUR_CHEESE))
    if (interior or h["interior"]) == h["interior"] and apart < FLOOR_FUR_MIN:    # 시안의 색 (--interior) 은 막지 않는다
        raise ValueError(f"마루 {c['floor']} 가 기본 털과 너무 가깝다: ΔE {apart:.1f} < {FLOOR_FUR_MIN}")
    r = h["roofs"][roof or h["roof"]]
    out = {"SPR_House_Home": (house(r), "TallProp"), "SPR_Gate_Closed": (gate(), "TallProp")}
    for name, (draw, limit) in STATIONS.items():
        out[name] = (draw(), "TallProp")
        if visible_height(out[name][0]) > limit:
            raise ValueError(f"{name}: 보이는 키 {visible_height(out[name][0])} 가 {limit} 을 넘는다")
    out["SPR_HomeBed_Default"] = (bed(), "TallProp")
    out["SPR_HomeBed_Cover"] = (bed_cover(h["sleep"] == "tucked"), "TallProp")
    check_sleep(out["SPR_HomeBed_Default"][0], out["SPR_HomeBed_Cover"][0], h["sleep"] == "tucked")
    out.update({name: (arr, "Tile") for name, arr in room_tiles(c).items()})
    for name, (arr, kind) in out.items():
        check(name, arr, kind)
    ridge = HOUSE_RIDGE + 0   # 집: 굴뚝을 뺀 지붕 (가운데 세로줄) 이 한도 안인가
    house_arr = out["SPR_House_Home"][0]
    column = np.where(house_arr[:, house_arr.shape[1] // 3, 3] > 0)[0]
    if house_arr.shape[1] > HOUSE_W or house_arr.shape[0] - at.MARGIN - column.min() > ridge:
        raise ValueError(f"SPR_House_Home: 폭 {house_arr.shape[1]} 또는 마루의 키 {house_arr.shape[0] - at.MARGIN - column.min()} 가 한도 ({HOUSE_W}, {ridge}) 를 넘는다")
    return out


def build(out_dir, interior=None, roof=None):
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, (arr, _) in pieces(interior, roof).items():
        path = os.path.join(out_dir, name + ".png")
        pp.save_png(arr, path)
        made[name] = path
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", required=True, help="PNG 를 둘 폴더")
    ap.add_argument("--interior", help="집 안의 색 (spec 의 village.home.interiors). 없으면 고른 것")
    ap.add_argument("--roof", help="지붕의 색 (spec 의 village.home.roofs). 없으면 고른 것")
    a = ap.parse_args(argv)
    made = build(a.out, a.interior, a.roof)
    print(f"{len(made)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
