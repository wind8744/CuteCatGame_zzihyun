"""집에 놓는 기본 가구 (M10h): 여덟 가지와 집들이 깔개를 코드로 그린다 → 칸에 놓이는 타일 100² (1 칸 = 100 px, 투명 바탕).

문법은 집 안의 시설 (make_home) 과 같다: 납작한 색, 도형마다 굵은 겉선 (village.outline_px), 가는 안쪽 선, 4배로 그려 줄임.
가구마다 그리는 걸음 (steps) 을 한 번만 쓴다. 칸의 타일은 그 걸음을 그대로 굽고, 아이콘은 make_icons 가 같은 걸음을 112² 상자에 키워
다시 굽는다 (make_icons.furniture_icon). 그림과 아이콘이 어긋날 수 없다.

  python make_furniture.py --out DIR                              # 고른 재질과 깔개로 타일 아홉 장
  python make_furniture.py --out DIR --material walnut --welcome yarn   # 시안 (게임 폴더에는 쓰지 않는다)
  python make_furniture.py --check                                # 규칙만 본다 (파일을 쓰지 않는다)

게임 폴더는 Painted/Village 이고 PaintedArt.json 에 줄이 있다. 실수로 시안을 들이지 않게 --out 을 꼭 준다.
같은 코드와 spec 이면 같은 바이트 (postprocess.save_png). 색은 spec.json 의 village.furniture 에 있다.

칸 안의 자리 (설계 §4.1, 좌표는 캔버스의 px 이고 (0, 0) 이 왼쪽 위, 칸의 아랫변이 y 100):
- 선 가구: 보이는 그림 (겉선까지) 이 x 14–86, y 4–88 안이다. 발밑의 옅은 그림자만 그 아래 (y 94 까지) 로 내려간다.
  위쪽 두 모서리 (x 36 왼쪽, x 64 오른쪽) 는 y 14 위로 올라가지 않는다: 윗칸을 감싼 꺾쇠의 팔이 거기까지 들어온다.
  x 14–86 은 붙박이 시설의 몸 폭 (make_home.STATION_SPAN) 과 같은 수다: 옆 칸을 감싼 꺾쇠의 획이 이웃 칸으로 0.14 칸까지 들어온다.
- 깔린 것 (깔개 둘): 위에서 본 그림이고 그림자가 없다. 칸의 가운데에 두고 x 10–90 까지 쓴다.
가구는 가구 층 (타일맵, 정렬 4) 에 그려져 늘 고양이 아래다. 그림이 제 칸을 넘지 않아 고양이와 앞뒤가 어긋나는 자리가 없다 (설계 §4.2).
"""
import argparse
import collections
import glob
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

import make_atelier as at
import make_home as mh
import make_village as mv
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
HERO_ART = os.path.normpath(os.path.join(HERE, "..", "..", "Shared", "com.catgames.cats", "Runtime", "Art", "Hero"))

CELL = 100
BOX = (14, 4, 86, 88)        # 선 가구의 보이는 그림이 드는 상자 (x0, y0, x1, y1)
CORNER = (22, 14)            # 위쪽 두 모서리: 상자의 옆변에서 22 px 안은 y 14 위로 올라가지 않는다
RUG_SPAN = (10, 90)          # 깔린 것의 가로 한도
SHADOW_ROW = 94              # 그림자가 내려가는 한도
FLOOR_MIN = 15               # 선 가구의 큰 색과 마루의 색차 (화면값의 ΔE CIE76) 의 아래 한도
FUR_MIN = 15                 # 깔개의 큰 색과 주인공 털의 큰 색의 색차의 아래 한도
BIG_SHARE = 0.10             # 그림의 이만큼을 넘게 차지하는 색이 "큰 색" 이다
# 두 그림의 실루엣이 겹치는 비 (IoU, 제 크기 그대로 발 가운데를 맞춘 것) 의 위 한도. 넘으면 색을 지웠을 때 같은 덩어리로 읽힌다.
# 기준은 M10g 에서 실루엣으로 갈린다고 본 붙박이 시설들이다: 책장·화덕이 0.88, 책장·일감 판이 0.82 다. 가구는 그보다 덜 겹치게 한다.
SILHOUETTE_MAX = 0.85
VISIBLE_ALPHA = 8            # 보인다고 치는 알파 (게임의 들여오기와 같다)

SHADOW = (122, 84, 52)       # 발밑 그림자의 색 (마루보다 짙은 갈색) 과 알파. 겉선이 없는 납작한 타원 하나다
SHADOW_ALPHA = 0.30

LEAF = (134, 202, 112)
LEAF_BACK = (112, 186, 100)
LEAF_DARK = (96, 170, 88)
POT = (240, 150, 128)
POT_RIM = (226, 122, 102)
PUMPKIN = (248, 176, 84)
PUMPKIN_LINE = (226, 142, 56)
GLOW = (255, 246, 188)
GLOW_EDGE = (198, 106, 40)
FISH = (250, 152, 70)
FISH_LINE = (226, 118, 44)
SAND = (250, 232, 200)
STAR = (255, 208, 88)
TRUNK = (176, 124, 88)
EYE = (40, 30, 28)


def furniture_spec():
    return mv.load_spec()["village"]["furniture"]


def _c(v):
    return tuple(v)


def turned(pts, cx, cy, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]


def oval_points(cx, cy, rx, ry, deg=0, n=72):
    return turned([(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)], cx, cy, deg)


def curve(p0, p1, p2, n=16):
    """p0 에서 p2 로 가는 둥근 선 (p1 쪽으로 휜다)."""
    return [((1 - t) ** 2 * p0[0] + 2 * t * (1 - t) * p1[0] + t * t * p2[0], (1 - t) ** 2 * p0[1] + 2 * t * (1 - t) * p1[1] + t * t * p2[1])
            for t in np.linspace(0, 1, n)]


def fill_poly(d, pts, color):
    d.polygon([(x * at.SS, y * at.SS) for x, y in pts], fill=color)


def ring(d, cx, cy, rx, ry, color, width):
    d.ellipse(at.S(cx - rx, cy - ry, cx + rx, cy + ry), outline=color, width=int(round(width * at.SS)))


# 도형의 맨 아래 (그 아래 겉선 3.5 px 의 끝이 y 88 이다). Painter.base 와 같이 4배 판의 한 px 를 던다.
def _base():
    return BOX[3] - mv.load_spec()["village"].get("outline_px", 3.5) - 1 / at.SS


# ---------- 선 가구 여섯과 쿠션 ----------

def chair(c, m):
    """의자: 둥근 등받이 (가운데가 뚫렸다) 의 좁고 높은 모양. 방석이 하늘색이다. 아홉 가운데 가장 좁다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])

    def back(d):
        d.rounded_rectangle(at.S(30, 19.5, 70, 64), radius=17 * at.SS, fill=255)
        d.rounded_rectangle(at.S(38.5, 28.5, 61.5, 46.5), radius=8 * at.SS, fill=0)

    def steps(p):
        p.shape(back, body)
        for x in (30, 63):                                                   # 앞다리
            p.shape(at.rect(x, 62, x + 7, b, 2.5), body)
        p.shape(at.rect(27.5, 57, 72.5, 67.5, 3.5), body, lambda d: at.line(d, [(32, 64), (68, 64)], line))
        p.shape(at.rect(29, 49.5, 71, 61, 5.5), _c(c["sky"]), lambda d: at.line(d, [(35, 57.5), (65, 57.5)], _c(c["sky_line"])))
    return (steps,)


def table(c, m):
    """탁자: 둥근 상판에 외다리. 민트 식탁보의 물결 진 단이 상판 둘레로 내려온다. 위에 찻잔 하나."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    cx, cy, rx, ry = 50, 46.5, 31.5, 10.5
    drop = 8.5

    def cloth(d):
        d.ellipse(at.S(cx - rx, cy - ry, cx + rx, cy + ry), fill=255)
        d.rectangle(at.S(cx - rx, cy, cx + rx, cy + drop - 3), fill=255)
        n = 7
        for i in range(n):                                                   # 단의 물결
            x = cx - rx + (i + 0.5) * 2 * rx / n
            y = cy + drop - 3 + math.sqrt(max(0.0, 1 - ((x - cx) / rx) ** 2)) * ry
            d.ellipse(at.S(x - rx / n - 0.2, y - 5.2, x + rx / n + 0.2, y + 3.2), fill=255)

    def top(d):
        pts = [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(0.12, math.pi - 0.12, 28)]
        at.line(d, pts, _c(c["mint_line"]), 1.9)

    def cup(d):
        at.band(d, 0, 40.5, 100, 43.5, _c(c["sky"]))

    def steps(p):
        p.shape(at.rect(33, b - 6.5, 67, b, 3), body)
        p.shape(at.rect(44.5, 54, 55.5, b - 4, 2), body, lambda d: at.line(d, [(47.5, 66), (47.5, b - 8)], line))
        p.shape(cloth, _c(c["mint"]), top)
        p.shape(at.oval(63, 44.5, 4, 3), _c(c["cream"]))                     # 찻잔의 손잡이
        p.shape(at.rect(48.5, 36.5, 61.5, 47.5, 4), _c(c["cream"]), cup)
    return (steps,)


def plant_pot(c, m):
    """화분: 토분 위로 둥글고 큰 잎 다섯이 구름처럼 모였다."""
    b = _base()

    def leaf(p, cx, cy, rx, ry, deg, color):
        base = turned([(cx, cy + ry * 0.78)], cx, cy, deg)[0]
        tip = turned([(cx, cy - ry * 0.42)], cx, cy, deg)[0]
        p.shape(at.poly(*oval_points(cx, cy, rx, ry, deg)), color, lambda d: at.line(d, [base, tip], LEAF_DARK, 1.9))

    def steps(p):
        p.shape(at.oval(50, 47, 12, 11), LEAF_BACK)                            # 잎 사이의 빈틈을 메우는 속잎
        leaf(p, 33.5, 46, 10, 12.5, -52, LEAF_BACK)
        leaf(p, 66.5, 46, 10, 12.5, 52, LEAF_BACK)
        leaf(p, 37.5, 31.5, 10.5, 13, -24, LEAF)
        leaf(p, 62.5, 31.5, 10.5, 13, 24, LEAF)
        leaf(p, 50, 24.5, 11, 13.5, 0, LEAF)
        p.shape(at.poly((38.5, 62), (61.5, 62), (58.5, b), (41.5, b)), POT)
        p.shape(at.rect(35.5, 57, 64.5, 64.5, 2.5), POT_RIM)
    return (steps,)


def catnip_pillow(c, m):
    """캣닙 쿠션: 모서리가 집힌 도톰한 네모. 라벤더색 윗면에 캣닙 잎 둘, 아래로 옆면의 짙은 띠."""
    b = _base()
    x0, x1, y0, y1 = 23.5, 76.5, 47, 75.5

    def cushion(dy):
        tl, tr, br, bl = (x0, y0 + dy), (x1, y0 + dy), (x1 - 1.5, y1 + dy), (x0 + 1.5, y1 + dy)
        pts = (curve(tl, (50, y0 + dy + 5), tr) + curve(tr, (x1 - 5.5, (y0 + y1) / 2 + dy), br)
               + curve(br, (50, y1 + dy - 3.5), bl) + curve(bl, (x0 + 5.5, (y0 + y1) / 2 + dy), tl))
        return at.poly(*pts)

    def sprig(d):
        for s in (-1, 1):
            pts = turned(oval_points(50 + s * 8.6, 61, 8.2, 4.6), 50 + s * 8.6, 61, s * -24)
            fill_poly(d, pts, LEAF)
            at.line(d, [(50 + s * 3, 62.9), (50 + s * 12.5, 58.9)], LEAF_DARK, 1.5)
        at.dot(d, 50, 64.9, 2.2, LEAF_DARK)

    def side():
        """옆면의 띠: 윗면의 아랫변에서 바닥까지. 윗면과 같은 꼴을 통째로 내리면 오목한 옆변 밖으로 모서리가 뿔처럼 나온다."""
        dy = b - y1
        bl, br = (x0 + 1.5, y1), (x1 - 1.5, y1)
        upper = curve((bl[0] + 1, bl[1] - 4), (50, y1 - 7.5), (br[0] - 1, br[1] - 4))
        lower = curve((br[0], br[1] + dy), (50, y1 + dy - 3.5), (bl[0], bl[1] + dy))
        return at.poly(*(upper + lower))

    def steps(p):
        p.shape(side(), _c(c["lavender_dark"]))
        p.shape(cushion(0), _c(c["lavender"]), sprig)
    return (steps,)


def fish_tank(c, m):
    """어항: 작은 받침 위의 둥근 유리. 하늘색 물에 주황 물고기 하나, 물풀과 모래. 광택은 그리지 않는다 (화풍 가이드)."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    cx, cy, r, cut, water = 50, 45.5, 26.5, 22, 31

    def bowl(d):
        d.ellipse(at.S(cx - r, cy - r, cx + r, cy + r), fill=255)
        d.rectangle(at.S(0, 0, 100, cut), fill=0)

    def inside(d):
        at.band(d, 0, water, 100, 100, _c(c["sky"]))
        at.line(d, [(0, water), (100, water)], _c(c["water_line"]), 2.2)
        d.ellipse(at.S(cx - 22, 63.5, cx + 22, 76), fill=SAND)               # 모래
        for x0, x1, y1 in ((34.5, 31, 49), (37.5, 39.5, 44.5)):                # 물풀
            at.line(d, [(x0, 66), (x1, y1)], LEAF_DARK, 3.4)
        fill_poly(d, [(57, 49), (67.5, 42.5), (65.5, 49), (67.5, 55.5)], FISH_LINE)   # 물고기: 꼬리, 몸, 눈
        d.ellipse(at.S(43, 43, 61, 55), fill=FISH)
        at.dot(d, 47.4, 47.6, 1.5, EYE)
        ring(d, 44, 37, 2.2, 2.2, _c(c["water_line"]), 1.3)                  # 물방울

    def steps(p):
        for x in (33.5, 60):                                                 # 받침
            p.shape(at.rect(x, 72, x + 6.5, b, 2), body)
        p.shape(at.rect(29.5, 68.5, 70.5, 76, 2.5), body, lambda d: at.line(d, [(34, 72.6), (66, 72.6)], line))
        p.shape(bowl, _c(c["glass"]), inside)
        p.shape(at.rect(35.5, 17.5, 64.5, 23.5, 3), _c(c["glass_rim"]))
    return (steps,)


def pumpkin_lamp(c, m):
    """호박 등불: 납작하고 둥근 호박에 꼭지와 잎 하나. 웃는 얼굴의 구멍이 노랗게 빛난다 (빛나는 가구는 이것뿐이다)."""
    b = _base()
    cy = 62.5
    ry = b - cy

    def body(d):
        for cx, rx, k in ((35.5, 16, 0.93), (64.5, 16, 0.93), (50, 17.5, 1.0)):
            d.ellipse(at.S(cx - rx, b - 2 * ry * k, cx + rx, b), fill=255)

    def face(d):
        for s in (-1, 1):                                                    # 골
            at.line(d, curve((50 + s * 12, 43.5), (50 + s * 20, cy), (50 + s * 12, b - 1.5)), PUMPKIN_LINE, 1.9)
        for grow, color in ((1.6, GLOW_EDGE), (0, GLOW)):                    # 세모 눈 둘과 웃는 입
            for s in (-1, 1):
                x = 50 + s * 11.5
                fill_poly(d, [(x - 5.2 - grow, 61 + grow * 0.8), (x, 52 - grow * 1.5), (x + 5.2 + grow, 61 + grow * 0.8)], color)
            top = curve((36.5 - grow, 66.5 - grow), (50, 70.5 - grow), (63.5 + grow, 66.5 - grow), 14)
            low = curve((63.5 + grow, 66.5 - grow), (50, 81 + grow * 1.7), (36.5 - grow, 66.5 - grow), 14)
            fill_poly(d, top + low, color)
        fill_poly(d, [(46.8, 67), (53.2, 67), (53.2, 72.6), (46.8, 72.6)], PUMPKIN)   # 이 하나
        at.line(d, [(46.8, 68.6), (46.8, 72.6), (53.2, 72.6), (53.2, 68.6)], GLOW_EDGE, 1.6)

    def steps(p):
        p.shape(at.poly(*mhleaf(55, 37, 69, 31, 9.5)), LEAF, lambda d: at.line(d, [(57, 36.2), (65, 32.8)], LEAF_DARK, 1.6))
        p.shape(at.poly((45.5, 44), (46.5, 31.5), (54.5, 29.5), (55, 44)), LEAF_DARK)
        p.shape(body, PUMPKIN, face)
    return (steps,)


def mhleaf(x0, y0, x1, y1, width):
    """(x0, y0) 밑동에서 (x1, y1) 끝으로 뻗은 통통한 잎 (make_icons.leaf_points 와 같은 꼴)."""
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


def star_points(cx, cy, outer, inner):
    return [(cx + (outer if i % 2 == 0 else inner) * math.sin(i * math.pi / 5), cy - (outer if i % 2 == 0 else inner) * math.cos(i * math.pi / 5))
            for i in range(10)]


def pine_tree(c, m):
    """소나무: 세 단의 둥근 세모, 작은 화분, 꼭대기의 노란 별. 가장 크다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    pine, pine_line = _c(c["pine"]), _c(c["pine_line"])

    def tier(p, half, y_low, y_top):
        """아랫변이 아래로 둥글게 처진 세모."""
        pts = [(50, y_top)] + curve((50 + half, y_low - 3), (50, y_low + 5), (50 - half, y_low - 3), 18)
        p.shape(at.poly(*pts), pine, lambda d: at.line(d, curve((50 - half * 0.42, y_low - 6.5), (50 - half * 0.2, y_low - 4), (50 - half * 0.02, y_low - 5.5), 8), pine_line, 1.9))

    def steps(p):
        p.shape(at.rect(46.5, 66, 53.5, 78, 1.5), TRUNK)
        p.shape(at.poly((40, 75), (60, 75), (58, b), (42, b)), body, lambda d: at.line(d, [(40, 79.2), (60, 79.2)], line))
        tier(p, 28.5, 71, 40)
        tier(p, 23, 54, 26)
        tier(p, 17.5, 38, 13)
        p.shape(at.poly(*star_points(50, 17, 9.5, 4.9)), STAR)
    return (steps,)


# ---------- 깔린 것: 깔개와 집들이 깔개 ----------

def rug(c, m):
    """깔개: 모서리가 둥근 긴 네모. 민트 바탕에 크림 띠 둘과 가운데의 크림 마름모, 짧은 두 변에 올이 갈린 크림 술. 위에서 본 그림이다.
    처음의 타원은 술을 달아도 접시나 사탕으로 읽혔다 (S1). 곧은 변에 붙은 술과 가로지르는 띠, 짠 무늬의 마름모가 "짠 깔개" 를 말한다.
    술은 끝이 둥근 가닥 넷의 띠 하나이고, 가닥 사이는 겉선 색의 금이 가른다 (가닥마다 겉선을 두르면 서로 붙어 덩어리가 된다)."""
    x0, x1, y0, y1 = 23.5, 76.5, 30.5, 69.5
    mint, cream = _c(c["mint"]), _c(c["cream"])
    strands, reach = 4, 8.0
    step = (y1 - y0 - 5) / strands

    def fringe(s):
        x = x1 if s > 0 else x0

        def mask(d):
            for i in range(strands):
                y = y0 + 2.5 + i * step
                d.rounded_rectangle(at.S(min(x - s * 8, x + s * reach), y, max(x - s * 8, x + s * reach), y + step), radius=step * 0.5 * at.SS, fill=255)
        return mask

    def parted(s):
        x = x1 if s > 0 else x0

        def lines(d):
            for i in range(1, strands):
                y = y0 + 2.5 + i * step
                at.line(d, [(x, y), (x + s * (reach - 3.2), y)], EYE, 2.2)
        return lines

    def weave(d):
        for x in (x0 + 7.5, x1 - 7.5):
            at.band(d, x - 2.2, 0, x + 2.2, 100, cream)
        fill_poly(d, [(50, 37.5), (65, 50), (50, 62.5), (35, 50)], cream)
        fill_poly(d, [(50, 43.5), (57.8, 50), (50, 56.5), (42.2, 50)], mint)

    def steps(p):
        for s in (-1, 1):
            p.shape(fringe(s), cream, parted(s))
        p.shape(at.rect(x0, y0, x1, y1, 7), mint, weave)
    return (steps,)


def welcome_fish(c, m):
    """집들이 깔개 (가): 물고기 모양. 하늘색 몸에 크림 줄 둘, 가장자리를 따라 박음질. 위에서 본 그림이다."""
    sky, cream, dark = _c(c["sky"]), _c(c["cream"]), _c(c["sky_line"])
    cx, cy, rx, ry = 44, 50, 29.5, 19.5

    def marks(d):
        for x, w in ((43, 6.5), (57, 5.5)):                                  # 크림 줄 (몸의 둥근 결을 따라 휜다)
            pts = curve((x, cy - ry - 2), (x + 6.5, cy), (x, cy + ry + 2), 18)
            at.line(d, pts, cream, w)
        pts = oval_points(cx, cy, rx - 4.2, ry - 4.2, 0, 44)                 # 박음질
        for i in range(0, len(pts), 2):
            at.line(d, [pts[i], pts[(i + 1) % len(pts)]], dark, 1.5)
        at.dot(d, 25.5, 45.5, 2.6, EYE)

    def tail(d):
        at.line(d, [(76.5, 43), (82.5, 37.8)], sky, 1.7)
        at.line(d, [(76.5, 57), (82.5, 62.2)], sky, 1.7)

    def steps(p):
        p.shape(at.poly((68, 50), (85.5, 32.5), (80.5, 50), (85.5, 67.5)), dark, tail)
        p.shape(at.oval(cx, cy, rx, ry), sky, marks)
    return (steps,)


def welcome_yarn(c, m):
    """집들이 깔개 (나): 털실 뭉치 무늬의 둥근 깔개 (라벤더). 풀린 실 한 가닥이 옆으로 나와 있다."""
    lav, cream, dark = _c(c["lavender"]), _c(c["cream"]), _c(c["lavender_dark"])
    cx, cy, r = 44, 50, 23

    def wound(d):
        for k in (-0.55, 0, 0.55):                                           # 감긴 실: 한쪽으로 휜 줄 셋과 가로지르는 줄 둘
            at.line(d, curve((cx - r, cy + k * r * 1.5 - 6), (cx, cy + k * r * 1.5 + 9), (cx + r, cy + k * r * 1.5 - 6), 18), cream, 2.6)
        for k in (-0.4, 0.4):
            at.line(d, curve((cx + k * r * 1.6 - 5, cy - r), (cx + k * r * 1.6 + 8, cy), (cx + k * r * 1.6 - 5, cy + r), 18), dark, 2.2)

    def strand(d):
        pts = curve((cx + r - 4, cy + 12), (cx + r + 10, cy + 22), (cx + r + 13, cy + 8), 14) + curve((cx + r + 13, cy + 8), (cx + r + 16, cy - 4), (cx + r + 21, cy + 4), 12)
        d.line([(x * at.SS, y * at.SS) for x, y in pts], fill=255, width=int(4.4 * at.SS), joint="curve")
        for x, y in (pts[0], pts[-1]):
            d.ellipse(at.S(x - 2.2, y - 2.2, x + 2.2, y + 2.2), fill=255)

    def steps(p):
        p.shape(strand, dark)
        p.shape(at.oval(cx, cy, r, r), lav, wound)
    return (steps,)


def welcome_flower(c, m):
    """집들이 깔개 (다): 꽃 모양. 버터색 꽃잎 여섯과 하늘색 가운데."""
    butter, line, sky = _c(c["butter"]), _c(c["butter_line"]), _c(c["sky"])
    cx, cy = 50, 50

    def petals(d):
        for i in range(6):
            a = math.radians(i * 60)
            d.ellipse(at.S(cx + 17.5 * math.cos(a) - 11, cy + 13.2 * math.sin(a) - 9, cx + 17.5 * math.cos(a) + 11, cy + 13.2 * math.sin(a) + 9), fill=255)
        d.ellipse(at.S(cx - 16, cy - 12, cx + 16, cy + 12), fill=255)

    def veins(d):
        for i in range(6):
            a = math.radians(i * 60)
            at.line(d, [(cx + 13 * math.cos(a), cy + 9.8 * math.sin(a)), (cx + 22.5 * math.cos(a), cy + 17 * math.sin(a))], line, 1.7)

    def steps(p):
        p.shape(petals, butter, veins)
        p.shape(at.oval(cx, cy, 10.5, 8), sky, lambda d: ring(d, cx, cy, 5.6, 4.2, _c(c["cream"]), 1.7))
    return (steps,)


WELCOME = {"fish": welcome_fish, "yarn": welcome_yarn, "flower": welcome_flower}

# 게임의 가구 id → (그리는 함수, 깔린 것인가). 차례는 가구 표 (PlaceholderDecor) 와 같다. WelcomeRug 는 spec 의 welcome 이 고른 모양이다.
STANDING = {"Chair": chair, "Table": table, "PlantPot": plant_pot, "CatnipPillow": catnip_pillow, "FishTank": fish_tank,
            "PumpkinLamp": pumpkin_lamp, "PineTree": pine_tree}
FLAT = ("Rug", "WelcomeRug")
IDS = ("Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree", "WelcomeRug")
TILE_PREFIX = "SPR_Tile_Furniture"


def steps_of(name, material=None, welcome=None):
    """그 가구를 그리는 걸음. material·welcome 을 주지 않으면 spec 이 고른 것이다. 좌표는 100² 캔버스의 게임 px."""
    f = furniture_spec()
    c, m = f["colors"], f["materials"][material or f["material"]]
    if name == "WelcomeRug":
        return WELCOME[welcome or f["welcome"]](c, m)
    if name == "Rug":
        return rug(c, m)
    return STANDING[name](c, m)


def paint(steps, outline=None, view=None, size=CELL):
    p = at.Painter(size, size, outline, view=view, source=(CELL, CELL))
    for step in steps:
        step(p)
    return p


def tile(name, material=None, welcome=None, shadow=True):
    """칸에 놓이는 타일 100² (RGBA). 선 가구는 발밑에 옅은 그림자 타원 하나를 깐다 (겉선 없음, 반투명)."""
    p = paint(steps_of(name, material, welcome))
    arr = p.finish()
    if name in FLAT or not shadow:
        return arr
    x0, _, x1, y1 = p.extent
    half = (x1 - x0) / 2 + p.ow - 1.5
    cx, cy, ry = (x0 + x1) / 2, y1 + p.ow - 2.0, SHADOW_ROW - (y1 + p.ow) + 1.5
    k = at.SS
    im = Image.new("L", (CELL * k, CELL * k), 0)
    ImageDraw.Draw(im).ellipse([(cx - half) * k, (cy - ry) * k, (cx + half) * k, (cy + ry) * k], fill=255)
    sa = np.asarray(im, np.float32).reshape(CELL, k, CELL, k).mean((1, 3)) / 255 * SHADOW_ALPHA
    a = arr[..., 3:].astype(np.float32) / 255
    out_a = a + sa[..., None] * (1 - a)
    rgb = (arr[..., :3] * a + np.array(SHADOW, np.float32) * sa[..., None] * (1 - a)) / np.maximum(out_a, 1e-6)
    out = np.clip(np.rint(np.dstack([rgb, out_a * 255])), 0, 255).astype(np.uint8)
    out[out[..., 3] == 0, :3] = p.line
    return out


# ---------- 검사 ----------

def visible_box(arr):
    """보이는 범위 (x0, y0, x1, y1): 끝은 바깥 변이다."""
    ys, xs = np.where(arr[..., 3] >= VISIBLE_ALPHA)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def big_colors(arr, share=BIG_SHARE):
    """그림의 큰 색들 [(색, 비)]: 겉선을 뺀 불투명한 면에서 share 를 넘게 차지하는 색 (8 단계로 뭉쳐 센다)."""
    px = arr[arr[..., 3] > 250][:, :3].astype(int)
    line = np.array(mv.load_spec()["village"]["sign"]["outline_color"])
    px = px[np.abs(px - line).sum(1) > 60]
    counts = collections.Counter(map(tuple, (px // 8) * 8 + 4))
    out = []
    for q, n in counts.most_common():
        if n / len(px) < share:
            break
        near = px[(np.abs(px - np.array(q)) <= 4).all(1)]
        out.append((tuple(int(v) for v in np.rint(near.mean(0))), n / len(px)))
    return out


def fur_colors():
    """주인공 세 털의 큰 색들 {털: [색]} (선 그림에서 센다). 그림이 없으면 빈 표다."""
    out = {}
    for path in sorted(glob.glob(os.path.join(HERO_ART, "SPR_CatHero_*_Stand.png"))):
        fur = os.path.basename(path).split("_")[2]
        out[fur] = [color for color, _ in big_colors(np.asarray(Image.open(path).convert("RGBA")), 0.08)]
    return out


def silhouette(arr):
    """보이는 범위만 자른 실루엣 (bool)."""
    x0, y0, x1, y1 = visible_box(arr)
    return arr[y0:y1, x0:x1, 3] >= 128


def overlap(a, b):
    """두 실루엣의 겹치는 비 (IoU). 발 (아랫변) 의 가운데를 맞춘다."""
    h, w = max(a.shape[0], b.shape[0]), max(a.shape[1], b.shape[1]) + 1
    canvas = np.zeros((2, h, w), bool)
    for i, s in enumerate((a, b)):
        x = (w - s.shape[1]) // 2
        canvas[i, h - s.shape[0]:, x:x + s.shape[1]] = s
    return float((canvas[0] & canvas[1]).sum() / (canvas[0] | canvas[1]).sum())


def check(tiles, floor):
    """설계 §2 의 2: 상자, 마루와의 색차, 깔개와 털의 색차, 실루엣. 어기면 멈춘다. 잰 값을 돌려준다 {이름: {...}}."""
    report, problems = {}, []
    floor_screen = mh.screen(floor)
    furs = fur_colors()
    for name, arr in tiles.items():
        if arr.shape != (CELL, CELL, 4):
            problems.append(f"{name}: 타일은 100² 이어야 한다 {arr.shape}")
        bare = tile(name, shadow=False) if name not in FLAT else arr
        x0, y0, x1, y1 = visible_box(bare)
        row = {"box": (x0, y0, x1, y1), "size": (x1 - x0, y1 - y0)}
        if name in FLAT:
            if x0 < RUG_SPAN[0] or x1 > RUG_SPAN[1] or y0 < RUG_SPAN[0] or y1 > RUG_SPAN[1]:
                problems.append(f"{name}: 깔린 그림 {row['box']} 이 칸의 {RUG_SPAN} 을 넘는다")
            if abs((x0 + x1) / 2 - CELL / 2) > 1 or abs((y0 + y1) / 2 - CELL / 2) > 1:
                problems.append(f"{name}: 깔린 그림 {row['box']} 이 칸의 가운데가 아니다")
            worst = None
            for color, share in big_colors(arr)[:1]:                         # 바탕: 가장 넓은 색 (크림 띠와 술은 바탕이 아니다)
                for fur, colors in furs.items():
                    for fc in colors:
                        de = mh.delta_e(mh.screen(color), mh.screen(fc))
                        if worst is None or de < worst[0]:
                            worst = (de, color, fur, fc)
            if worst is not None:
                row["fur"] = worst
                if worst[0] < FUR_MIN:
                    problems.append(f"{name}: 깔개의 바탕 {worst[1]} 이 {worst[2]} 의 털 {worst[3]} 과 너무 가깝다: ΔE {worst[0]:.1f} < {FUR_MIN}")
        else:
            if x0 < BOX[0] or y0 < BOX[1] or x1 > BOX[2] or y1 > BOX[3]:
                problems.append(f"{name}: 보이는 그림 {row['box']} 이 상자 {BOX} 를 넘는다")
            vis = bare[..., 3] >= VISIBLE_ALPHA
            corners = vis[:CORNER[1], :BOX[0] + CORNER[0]].any() or vis[:CORNER[1], BOX[2] - CORNER[0]:].any()
            if corners:
                problems.append(f"{name}: 위쪽 모서리 (옆변에서 {CORNER[0]} px 안) 가 y {CORNER[1]} 위로 올라간다")
            full = visible_box(arr)
            if full[3] > SHADOW_ROW or full[0] < BOX[0] - 2 or full[2] > BOX[2] + 2:
                problems.append(f"{name}: 그림자가 한도를 넘는다 {full}")
        worst = min(((mh.delta_e(mh.screen(color), floor_screen), color) for color, _ in big_colors(arr)), default=None)
        row["floor"] = worst
        if name not in FLAT and worst is not None and worst[0] < FLOOR_MIN:
            problems.append(f"{name}: 큰 색 {worst[1]} 이 마루와 너무 가깝다: ΔE {worst[0]:.1f} < {FLOOR_MIN}")
        report[name] = row
    # 실루엣: 가구끼리, 그리고 붙박이 시설 넷·침대와
    shapes = {name: silhouette(tile(name, shadow=False) if name not in FLAT else arr) for name, arr in tiles.items()}
    fixed = {name: silhouette(draw()) for name, (draw, _) in mh.STATIONS.items()}
    fixed["SPR_HomeBed_Default"] = silhouette(mh.bed())
    names = list(shapes)
    for i, a in enumerate(names):
        pairs = [(overlap(shapes[a], shapes[b]), b) for b in names if b != a] + [(overlap(shapes[a], s), b) for b, s in fixed.items()]
        worst = max(pairs)
        report[a]["silhouette"] = worst
        if worst[0] > SILHOUETTE_MAX:
            problems.append(f"{a}: 실루엣이 {worst[1]} 과 너무 겹친다 (IoU {worst[0]:.2f} > {SILHOUETTE_MAX})")
    if problems:
        raise ValueError("가구의 그림이 규칙을 어긴다:\n  " + "\n  ".join(problems))
    return report


def pieces(material=None, welcome=None):
    """{이름: RGBA 타일}. material·welcome 을 주지 않으면 spec 이 고른 것이다."""
    return {TILE_PREFIX + name: tile(name, material, welcome) for name in IDS}


def build(out_dir, material=None, welcome=None):
    f = furniture_spec()
    tiles = pieces(material, welcome)
    chosen = (material or f["material"]) == f["material"] and (welcome or f["welcome"]) == f["welcome"]
    report = None
    if chosen:                                                               # 시안의 재질·모양은 막지 않는다
        floor = mh.home_spec()["interiors"][mh.home_spec()["interior"]]["floor"]
        report = check({name[len(TILE_PREFIX):]: arr for name, arr in tiles.items()}, floor)
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
        for name, arr in tiles.items():
            pp.save_png(arr, os.path.join(out_dir, name + ".png"))
    return tiles, report


def print_report(report):
    print("이름            보이는 box (x0, y0, x1, y1)   폭×키    마루와 ΔE   털과 ΔE   가장 겹치는 실루엣")
    for name, row in report.items():
        fur = f"{row['fur'][0]:5.1f}" if "fur" in row else "    –"
        floor = f"{row['floor'][0]:5.1f}" if row["floor"] else "    –"
        print(f"{name:14s}  {str(row['box']):24s}  {row['size'][0]:3d}×{row['size'][1]:<3d}  {floor}       {fur}     {row['silhouette'][1]} {row['silhouette'][0]:.2f}")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", help="PNG 를 둘 폴더")
    ap.add_argument("--check", action="store_true", help="파일을 쓰지 않고 규칙만 본다")
    ap.add_argument("--material", help="재질 (spec 의 village.furniture.materials). 없으면 고른 것")
    ap.add_argument("--welcome", choices=sorted(WELCOME), help="집들이 깔개의 모양. 없으면 고른 것")
    a = ap.parse_args(argv)
    if not a.out and not a.check:
        ap.error("--out 이나 --check 를 준다")
    tiles, report = build(None if a.check else a.out, a.material, a.welcome)
    if report:
        print_report(report)
    if a.out and not a.check:
        print(f"{len(tiles)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
