"""집에 놓는 가구 스물다섯을 코드로 그린다 → 칸에 놓이는 타일 100² (1 칸 = 100 px, 투명 바탕).
기본 여덟과 집들이 깔개 (M10h), 도감의 트로피 여덟과 축제 가구 여덟 (M10i) 이다.

문법은 집 안의 시설 (make_home) 과 같다: 납작한 색, 도형마다 굵은 겉선 (village.outline_px), 가는 안쪽 선, 4배로 그려 줄임.
가구마다 그리는 걸음 (steps) 을 한 번만 쓴다. 칸의 타일은 그 걸음을 그대로 굽고, 아이콘은 make_icons 가 같은 걸음을 112² 상자에 키워
다시 굽는다 (make_icons.furniture_icon). 그림과 아이콘이 어긋날 수 없다.

  python make_furniture.py --out DIR                              # 고른 재질과 깔개로 타일 스물다섯 장
  python make_furniture.py --out DIR --material walnut --welcome yarn --rug frame   # 시안 (게임 폴더에는 쓰지 않는다)
  python make_furniture.py --check                                # 규칙만 본다 (파일을 쓰지 않는다)

게임 폴더는 Painted/Village 이고 PaintedArt.json 에 줄이 있다. 실수로 시안을 들이지 않게 --out 을 꼭 준다.
같은 코드와 spec 이면 같은 바이트 (postprocess.save_png). 색은 spec.json 의 village.furniture 에 있다.

칸 안의 자리 (설계 §4.1, 좌표는 캔버스의 px 이고 (0, 0) 이 왼쪽 위, 칸의 아랫변이 y 100):
- 선 가구: 보이는 그림 (겉선까지) 이 x 14–86, y 4–88 안이다. 발밑의 옅은 그림자만 그 아래 (y 94 까지) 로 내려간다.
  위쪽 두 모서리 (x 36 왼쪽, x 64 오른쪽) 는 y 14 위로 올라가지 않는다: 윗칸을 감싼 꺾쇠의 팔이 거기까지 들어온다.
  x 14–86 은 붙박이 시설의 몸 폭 (make_home.STATION_SPAN) 과 같은 수다: 옆 칸을 감싼 꺾쇠의 획이 이웃 칸으로 0.14 칸까지 들어온다.
- 깔린 것 (깔개 둘): 위에서 본 그림이고 그림자가 없다. 칸의 가운데에 두고 x 10–90 까지 쓴다.
가구는 가구 층 (타일맵, 정렬 4) 에 그려져 늘 고양이 아래다. 그림이 제 칸을 넘지 않아 고양이와 앞뒤가 어긋나는 자리가 없다 (설계 §4.2).

깔개 둘은 M10h 리뷰 뒤에 다시 그렸다 (시안은 RUGS, WELCOME 에 남아 있다). 집들이 깔개는 가방의 물고기 아이콘과 갈리는지를 check 가 본다 (check_against_fish).

트로피 여덟 (EMBLEMS) 은 호두색 두 단 받침 위의 금빛 문양이고 받침 앞면에 분류의 색 명판이 붙는다 (spec 의 trophy_plates). 받침이 같아
타일 전체의 실루엣은 어느 쌍이나 많이 겹친다: check 가 받침을 뺀 문양끼리도 견준다 (TROPHY_IOU_MAX). 받침 (x 13–87) 이 상자보다 넓어 타일은
TROPHY_ZOOM 으로 줄여 놓고 (겉선은 줄지 않는다) 아이콘은 다른 가구처럼 걸음의 범위를 112² 에 맞춘다.
축제 가구 여덟 (FESTIVAL) 은 계절마다 둘이고 계절의 색을 나눠 쓴다. 매달린 줄과 꽃대는 겉선 없는 가는 선이다 (string).
스물다섯을 나눠 굽고 (rendered) 아이콘이 112² 상자 안인지도 본다 (check_icons).
"""
import argparse
import collections
import glob
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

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
WORKERS = 4                  # 스물다섯을 나눠 굽는 프로세스의 수 (rendered)
VISIBLE_ALPHA = 8            # 보인다고 치는 알파 (게임의 들여오기와 같다)
# 집들이 깔개 (물고기 모양) 와 가방의 진짜 물고기 아이콘을 가르는 표시 둘 (M10h 리뷰: 가방에서 물고기와 구별되지 않았다).
# 모양과 하늘색은 고른 것이라 실루엣과 색으로는 벌어지지 않는다 (피라미·빙어의 큰 색과 ΔE 10 안팎, 아이콘의 IoU 0.6–0.75). 그래서 속의 표시를 잰다.
FISH_ICONS = ("Minnow", "Smelt", "Trout", "Carp", "Catfish")
EYE_MAX = 8                  # 깔개의 아이콘 속 어두운 점 (눈) 의 넓이 (128² 의 px) 의 위 한도. 물고기 다섯은 32–45 다
EYE_FISH_MIN = 20            # 물고기 아이콘의 눈은 이보다 넓다 (재는 법이 물고기를 알아보는지 함께 본다)
RIM_PX = 9                   # 가장자리의 고리: 겉선 안쪽 면의 바깥 9 px (128² 에서)
RIM_CREAM_MIN = 0.12         # 고리를 여덟 방향으로 나눈 조각마다 크림색 (바느질의 땀이나 단) 이 차지하는 몫의 아래 한도. 물고기는 0 이다
RIM_FISH_MAX = 0.05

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


def inset(mask_fn, px):
    """도형 mask_fn 을 px (게임 px) 만큼 안으로 줄인 L 판 (4배). 천의 단 (가장자리의 띠) 안쪽 면을 칠할 때 쓴다: d.bitmap((0, 0), 판, fill=색)."""
    im = Image.new("L", (CELL * at.SS, CELL * at.SS), 0)
    mask_fn(ImageDraw.Draw(im))
    r = int(round(px * at.SS))
    yy, xx = np.ogrid[-r:r + 1, -r:r + 1]
    return Image.fromarray(ndimage.grey_erosion(np.asarray(im), footprint=(xx * xx + yy * yy) <= r * r))


def dashes(d, pts, color, width, on, off, closed=False):
    """pts 를 따라가는 끊긴 선 (바느질의 땀): on px 긋고 off px 띈다. 땀의 끝은 둥글다. 닫힌 길은 땀의 수를 정수로 맞춰 이음매가 없다."""
    pts = [tuple(p) for p in pts] + ([tuple(pts[0])] if closed else [])
    seg = [math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts, pts[1:])]
    total = sum(seg)
    n = max(1, int(round(total / (on + off))) if closed else int((total + off) // (on + off)))
    pitch = total / n if closed else on + off
    start = 0.0 if closed else (total - (n * (on + off) - off)) / 2

    def at_length(t):
        for (a, b), length in zip(zip(pts, pts[1:]), seg):
            if t <= length or (a, b) == (pts[-2], pts[-1]):
                k = 0.0 if length == 0 else min(1.0, t / length)
                return a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k
            t -= length

    for i in range(n):
        t0 = start + i * pitch
        stitch = [at_length(t0 + on * k / 4) for k in range(5)]
        at.line(d, stitch, color, width)
        for x, y in (stitch[0], stitch[-1]):
            at.dot(d, x, y, width / 2, color)


THREAD, THREAD_EDGE = 2.0, 0.85  # 술 한 가닥의 굵기와 그 둘레의 가는 겉선


def strands(p, ends, color):
    """가는 술 가닥들: ends 는 [((x0, y0), (x1, y1))] 이고 끝이 둥글다. 실마다 굵은 겉선을 두르면 서로 붙어 덩어리가 되므로
    겉선 색의 조금 굵은 선 위에 실을 얹는다 (겉선 없이 그린다). 몸보다 먼저 그려 밑동이 몸 아래로 들어가게 한다."""
    def lines(width, fill):
        def draw(d):
            for a, b in ends:
                d.line(at.S(*a, *b), fill=fill, width=int(round(width * at.SS)))
                for x, y in (a, b):
                    d.ellipse(at.S(x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=fill)
        return draw
    p.shape(lines(THREAD + 2 * THREAD_EDGE, 255), EYE, lines(THREAD, color), outline=False)


# 도형의 맨 아래 (그 아래 겉선 3.5 px 의 끝이 y 88 이다). Painter.base 와 같이 4배 판의 한 px 를 던다.
def _base():
    return BOX[3] - mv.load_spec()["village"].get("outline_px", 3.5) - 1 / at.SS


# ---------- 선 가구 여섯과 쿠션 ----------

def chair(c, m, lift=0.0):
    """의자: 둥근 등받이 (가운데가 뚫렸다) 의 좁고 높은 모양. 방석이 하늘색이다. 아홉 가운데 가장 좁다.
    lift 는 그림을 통째로 올리는 px 다."""
    b = _base() - lift
    body, line = _c(m["body"]), _c(m["line"])

    def back(d):
        d.rounded_rectangle(at.S(30, 19.5 - lift, 70, 64 - lift), radius=17 * at.SS, fill=255)
        d.rounded_rectangle(at.S(38.5, 28.5 - lift, 61.5, 46.5 - lift), radius=8 * at.SS, fill=0)

    def steps(p):
        p.shape(back, body)
        for x in (30, 63):                                                   # 앞다리
            p.shape(at.rect(x, 62 - lift, x + 7, b, 2.5), body)
        p.shape(at.rect(27.5, 57 - lift, 72.5, 67.5 - lift, 3.5), body, lambda d: at.line(d, [(32, 64 - lift), (68, 64 - lift)], line))
        p.shape(at.rect(29, 49.5 - lift, 71, 61 - lift, 5.5), _c(c["sky"]), lambda d: at.line(d, [(35, 57.5 - lift), (65, 57.5 - lift)], _c(c["sky_line"])))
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
    """깔개 (처음 것, 시안으로 남긴다): 모서리가 둥근 긴 네모. 민트 바탕에 크림 띠 둘과 가운데의 크림 마름모, 짧은 두 변에 올이 갈린 크림 술. 위에서 본 그림이다.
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


RUG_BODY = (19.5, 23.5, 80.5, 76.5)   # 짠 깔개의 몸 (겉선까지 68 × 60: 띠가 아니라 깔개의 비례). 술까지 79 px
RUG_REACH = 5.6                      # 술이 몸의 겉선 밖으로 나오는 길이


def _fringe(p, ends_x, y0, y1, color, reach=RUG_REACH):
    """곧은 변에 달린 가는 술: ends_x 는 [(변의 x, 방향 ±1)], 변의 y0–y1 을 실 가닥이 빈틈없이 채운다.
    둥글게 부푼 가닥 넷은 사탕 포장의 주름으로 읽혔고 (M10h 리뷰), 틈을 두고 선 가닥은 부품의 다리로 읽혔다: 서로 닿게 촘촘히 세운다."""
    ow = mv.load_spec()["village"].get("outline_px", 3.5)
    pitch = THREAD + 2 * THREAD_EDGE
    count = int(round((y1 - y0) / pitch))
    ys = np.linspace(y0 + pitch / 2, y1 - pitch / 2, count)
    strands(p, [((x - s * 2, y), (x + s * (ow + reach - THREAD / 2 - THREAD_EDGE), y)) for x, s in ends_x for y in ys], color)


def _rug_fringe(p, cream):
    x0, y0, x1, y1 = RUG_BODY
    _fringe(p, ((x0, -1), (x1, 1)), y0 + 1.5, y1 - 1.5, cream)


def _rug_frame(d, color, gap, width, radius=3.0):
    """몸의 둘레를 따라 도는 띠 (몸의 변에서 gap 만큼 안): 고양이가 가운데를 덮어도 가장자리에 남는 무늬다."""
    x0, y0, x1, y1 = RUG_BODY
    d.rounded_rectangle(at.S(x0 + gap, y0 + gap, x1 - gap, y1 - gap), radius=radius * at.SS, outline=color, width=int(round(width * at.SS)))


def _diamond(d, cx, cy, half_w, half_h, color):
    fill_poly(d, [(cx, cy - half_h), (cx + half_w, cy), (cx, cy + half_h), (cx - half_w, cy)], color)


def rug_frame(c, m):
    """깔개 (가): 민트 바탕, 둘레를 도는 크림 띠 하나, 가운데의 크림 마름모. 짧은 두 변에 가는 술."""
    mint, cream = _c(c["mint"]), _c(c["cream"])

    def weave(d):
        _rug_frame(d, cream, 5.2, 3.0)
        _diamond(d, 50, 50, 13.5, 10.5, cream)
        _diamond(d, 50, 50, 7.0, 5.4, mint)

    def steps(p):
        _rug_fringe(p, cream)
        p.shape(at.rect(*RUG_BODY, 6), mint, weave)
    return (steps,)


def rug_border(c, m):
    """깔개 (나): 짙은 민트의 넓은 테두리에 크림 구슬 무늬가 돌고, 그 안의 밝은 민트 마당에 크림 마름모. 짧은 두 변에 가는 술."""
    mint, cream, deep = _c(c["mint"]), _c(c["cream"]), _c(c["mint_line"])
    x0, y0, x1, y1 = RUG_BODY
    band = 8.4

    def weave(d):
        d.rounded_rectangle(at.S(x0 + band, y0 + band, x1 - band, y1 - band), radius=2.5 * at.SS, fill=mint)
        _rug_frame(d, cream, band - 1.1, 2.2, 3.2)
        mid = band / 2 - 0.4
        for x in np.linspace(x0 + mid + 4.6, x1 - mid - 4.6, 7):               # 긴 두 변의 구슬
            for y in (y0 + mid, y1 - mid):
                at.dot(d, x, y, 1.75, cream)
        for y in np.linspace(y0 + mid + 6.5, y1 - mid - 6.5, 4):               # 짧은 두 변의 구슬
            for x in (x0 + mid, x1 - mid):
                at.dot(d, x, y, 1.75, cream)
        _diamond(d, 50, 50, 11.5, 9.0, cream)
        _diamond(d, 50, 50, 5.6, 4.4, mint)

    def steps(p):
        _rug_fringe(p, cream)
        p.shape(at.rect(*RUG_BODY, 6), deep, weave)
    return (steps,)


def rug_zigzag(c, m):
    """깔개 (다): 민트 바탕, 긴 두 변을 따라 크림 톱니 띠, 짧은 두 변 안쪽에 크림 줄 하나씩, 가운데의 마름모. 짧은 두 변에 가는 술."""
    mint, cream = _c(c["mint"]), _c(c["cream"])
    x0, y0, x1, y1 = RUG_BODY

    def weave(d):
        teeth, depth = 8, 6.4
        xs = np.linspace(x0 + 4, x1 - 4, teeth + 1)
        for y, s in ((y0, 1), (y1, -1)):
            for a, b in zip(xs, xs[1:]):
                fill_poly(d, [(a, y), (b, y), ((a + b) / 2, y + s * depth)], cream)
            at.band(d, x0, min(y, y + s * 1.6), x1, max(y, y + s * 1.6), cream)
        for x in (x0 + 6.5, x1 - 6.5):
            at.band(d, x - 1.5, y0, x + 1.5, y1, cream)
        _diamond(d, 50, 50, 12.5, 9.5, cream)
        _diamond(d, 50, 50, 6.4, 4.8, mint)

    def steps(p):
        _rug_fringe(p, cream)
        p.shape(at.rect(*RUG_BODY, 6), mint, weave)
    return (steps,)


RUGS = {"band": rug, "frame": rug_frame, "border": rug_border, "zigzag": rug_zigzag}


# 집들이 깔개의 물고기 (새 시안 셋이 함께 쓰는 틀): 타원 몸과 꼬리. 눈은 점이 아니라 단추다 (점 눈은 가방의 진짜 물고기와 같았다, M10h 리뷰).
FISH_BODY = (44, 50, 29.5, 19.5)     # cx, cy, rx, ry
FISH_TAIL = ((68, 50), (85.5, 32.5), (80.5, 50), (85.5, 67.5))
FISH_STRIPES = ((43, 6.5), (57, 5.5))


def _fish_stripes(d, color, x_shift=0.0):
    cx, cy, rx, ry = FISH_BODY
    for x, w in FISH_STRIPES:                                                # 크림 줄 (몸의 둥근 결을 따라 휜다)
        at.line(d, curve((x + x_shift, cy - ry - 2), (x + x_shift + 6.5, cy), (x + x_shift, cy + ry + 2), 18), color, w)


def _fish_button(d, x, y, face, rim):
    """단추 눈: 크림 단추에 가는 테와 구멍 둘."""
    at.dot(d, x, y, 4.3, rim)
    at.dot(d, x, y, 3.0, face)
    for dx in (-1.15, 1.15):
        at.dot(d, x + dx, y, 0.8, rim)


def _fish_tail_stitch(d, color, width, on, off):
    for s in (-1, 1):
        dashes(d, [(73.6, 50 + s * 3.2), (82.6, 50 + s * 12.4)], color, width, on, off)


def welcome_fish_stitch(c, m):
    """집들이 깔개 (가): 물고기 모양의 천. 꼬리도 몸과 같은 하늘색 천이고, 가장자리를 따라 또렷한 크림 땀이 돈다. 눈은 단추."""
    sky, cream, dark = _c(c["sky"]), _c(c["cream"]), _c(c["sky_line"])
    cx, cy, rx, ry = FISH_BODY

    def marks(d):
        _fish_stripes(d, cream)
        dashes(d, oval_points(cx, cy, rx - 4.8, ry - 4.8, 0, 96), cream, 2.6, 4.4, 3.6, closed=True)
        _fish_button(d, 25.5, 45.5, cream, dark)

    def steps(p):
        p.shape(at.poly(*FISH_TAIL), sky, lambda d: _fish_tail_stitch(d, cream, 2.6, 4.4, 3.6))
        p.shape(at.oval(cx, cy, rx, ry), sky, marks)
    return (steps,)


def welcome_fish_hem(c, m):
    """집들이 깔개 (나): 물고기 모양의 천에 크림색 단을 둘렀다. 단 위로 하늘색 땀이 돌고, 꼬리는 같은 하늘색 천에 크림 땀이다. 눈은 단추."""
    sky, cream, dark = _c(c["sky"]), _c(c["cream"]), _c(c["sky_line"])
    cx, cy, rx, ry = FISH_BODY
    hem = 4.8

    def marks(d):
        d.ellipse(at.S(cx - rx + hem, cy - ry + hem, cx + rx - hem, cy + ry - hem), fill=sky)
        _fish_stripes(d, cream)
        dashes(d, oval_points(cx, cy, rx - hem / 2, ry - hem / 2, 0, 96), dark, 1.7, 3.2, 3.0, closed=True)
        _fish_button(d, 26.5, 45.5, cream, dark)

    def steps(p):
        p.shape(at.poly(*FISH_TAIL), sky, lambda d: _fish_tail_stitch(d, cream, 2.6, 4.4, 3.6))
        p.shape(at.oval(cx, cy, rx, ry), cream, marks)
    return (steps,)


def welcome_fish_fringe(c, m):
    """집들이 깔개 (다): 크림색 단을 두른 물고기 모양의 천. 꼬리는 부채꼴이고 그 끝에 깔개의 술이 달렸다. 눈은 단추."""
    sky, cream, dark = _c(c["sky"]), _c(c["cream"]), _c(c["sky_line"])
    cx, cy, rx, ry = 42.5, 50, 28.5, 19.5
    hem = 4.8
    fan = ((63, 50), (79.5, 33), (79.5, 67))

    def marks(d):
        d.ellipse(at.S(cx - rx + hem, cy - ry + hem, cx + rx - hem, cy + ry - hem), fill=sky)
        _fish_stripes(d, cream, -1.5)
        dashes(d, oval_points(cx, cy, rx - hem / 2, ry - hem / 2, 0, 96), dark, 1.7, 3.2, 3.0, closed=True)
        _fish_button(d, 25.0, 45.5, cream, dark)

    def tail(d):
        at.band(d, 74.6, 0, 100, 100, cream)                                 # 꼬리 끝의 크림 단

    def steps(p):
        _fringe(p, ((79.5, 1),), 34.4, 65.6, cream)
        p.shape(at.poly(*fan), sky, tail)
        p.shape(at.oval(cx, cy, rx, ry), cream, marks)
    return (steps,)


def welcome_fish(c, m):
    """집들이 깔개 (처음 것, 시안으로 남긴다): 물고기 모양. 하늘색 몸에 크림 줄 둘, 가장자리를 따라 박음질. 위에서 본 그림이다.
    점 눈과 짙은 꼬리가 가방의 진짜 물고기 아이콘과 같아 구별되지 않았다 (M10h 리뷰)."""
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


# ---------- 축제 가구 여덟 (M10i) ----------
# 축제의 가게에서 표로만 얻는 가구다. 계절마다 둘이고 한 쌍으로 읽히게 계절의 색을 나눠 쓴다 (봄: 산호·버터·연두, 여름: 하늘·산호·크림,
# 가을: 단풍 주황·밤색·버터, 겨울: 얼음 하늘·푸른 기의 흰색). 분홍은 쓰지 않는다 (침대 이불과 문 앞 깔개의 색이다).
# 위가 넓은 것 (깃발의 꼭지, 풍경의 걸이) 은 윗칸의 꺾쇠가 들어오는 두 모서리 (CORNER) 때문에 y 14 위로 올라가지 못해 보이는 키가 74 px 까지다.
# 꼭대기가 가운데 28 px 안으로 모이는 것 (튤립, 아치의 꽃, 잎 등불, 초롱의 고리, 눈고양이의 귀) 만 그 위로 오른다.

STRING = 2.0                     # 줄과 꽃대의 굵기 (겉선 없는 선 하나). 가장 작은 폰에서 2 px 다
POLE = 7.0                       # 장대와 기둥의 굵기 (겉선 앞). 의자의 다리와 같다


def bezier(p0, p1, p2, p3, n=20):
    return [tuple((1 - t) ** 3 * a + 3 * t * (1 - t) ** 2 * b + 3 * t * t * (1 - t) * c + t ** 3 * d for a, b, c, d in zip(p0, p1, p2, p3))
            for t in np.linspace(0, 1, n)]


def ribbon(path, halves):
    """가운데 선 path 를 따라가는 띠의 두 변 (가는 쪽의 왼쪽 변, 오른쪽 변). halves 는 점마다의 반 폭이다."""
    n = len(path)
    left, right = [], []
    for i, (x, y) in enumerate(path):
        (ax, ay), (bx, by) = path[max(i - 1, 0)], path[min(i + 1, n - 1)]
        length = math.hypot(bx - ax, by - ay) or 1.0
        nx, ny = (by - ay) / length, -(bx - ax) / length
        left.append((x + nx * halves[i], y + ny * halves[i]))
        right.append((x - nx * halves[i], y - ny * halves[i]))
    return left, right


def string(p, pts, color=EYE, width=STRING):
    """매단 줄이나 꽃대: 겉선 없는 가는 선 (낚싯줄과 같다). 매달린 것보다 먼저 그려 끝이 그 아래로 들어가게 한다."""
    def mask(d):
        d.line([(x * at.SS, y * at.SS) for x, y in pts], fill=255, width=int(round(width * at.SS)), joint="curve")
    p.shape(mask, color, outline=False)


def _tulip(p, cx, cy, w, h, deg, color, dark):
    """튤립 한 송이: 아래가 둥근 컵이고 위가 뾰족한 꽃잎 셋으로 갈라진다. (cx, cy) 가 컵의 가운데, w 가 반 폭, h 가 가운데에서 꽃잎 끝까지다."""
    top = [(-w, -h * 0.12), (-w * 0.92, -h * 0.66), (-w * 0.62, -h), (-w * 0.30, -h * 0.50), (0, -h * 1.08),
           (w * 0.30, -h * 0.50), (w * 0.62, -h), (w * 0.92, -h * 0.66), (w, -h * 0.12)]
    low = [(w * math.cos(a), -h * 0.12 + h * 0.88 * math.sin(a)) for a in np.linspace(0, math.pi, 22)[1:-1]]
    place = lambda pts: turned([(cx + x, cy + y) for x, y in pts], cx, cy, deg)

    def petals(d):
        for s in (-1, 1):
            at.line(d, place(curve((s * w * 0.30, -h * 0.50), (s * w * 0.42, h * 0.05), (s * w * 0.14, h * 0.58), 10)), dark, 1.7)
    p.shape(at.poly(*place(top + low)), color, petals)


def tulip_vase(c, m):
    """튤립 꽃병 (봄): 목이 잘록한 둥근 병에 튤립 세 송이가 부채로 벌어진다. 꽃 머리 셋이 따로 서고 그 사이로 마루가 보인다.
    화분과는 따로 선 꽃 머리 셋과 흰 병으로 갈린다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    heads = ((30.5, 33.0, 7.6, 10.5, -24, _c(c["butter"]), _c(c["butter_line"])), (69.5, 33.0, 7.6, 10.5, 24, _c(c["lavender"]), _c(c["lavender_dark"])),
             (50.0, 20.5, 8.4, 11.5, 0, _c(c["coral"]), _c(c["coral_line"])))
    vase = at.both(at.oval(50, 68.2, 17, 16), at.rect(44, 47.5, 56, 60, 2))

    def band(d):
        at.band(d, 0, 64.0, 100, 70.5, _c(c["sky"]))
        at.line(d, [(0, 72.6), (100, 72.6)], line, 1.6)

    def steps(p):
        for cx, cy, w, h, deg, _, _ in heads:                                 # 꽃대: 병의 입에서 꽃 밑까지
            foot = turned([(cx, cy + h * 0.70)], cx, cy, deg)[0]
            string(p, curve((50 + (cx - 50) * 0.10, 47.0), (50 + (cx - 50) * 0.55, 46.0 - abs(cx - 50) * 0.05), foot, 12), LEAF_DARK, 2.6)
        for s in (-1, 1):                                                    # 병의 입에서 옆으로 늘어진 잎
            p.shape(at.poly(*mhleaf(50 + s * 3.5, 48.5, 50 + s * 24.5, 52.5, 9.0)), LEAF,
                    lambda d, s=s: at.line(d, [(50 + s * 7, 49.3), (50 + s * 19, 51.7)], LEAF_DARK, 1.6))
        for cx, cy, w, h, deg, color, dark in heads:
            _tulip(p, cx, cy, w, h, deg, color, dark)
        p.shape(vase, body, band)
        p.shape(at.rect(41.5, 44.5, 58.5, 50.5, 2.5), body)
    return (steps,)


def _bloom(p, cx, cy, r, color, heart):
    """꽃 한 송이: 꽃잎 다섯이 한 덩어리 (겉선 하나) 이고 가운데에 다른 색의 점."""
    def petals(d):
        for i in range(5):
            a = math.radians(-90 + i * 72)
            x, y = cx + r * 0.50 * math.cos(a), cy + r * 0.50 * math.sin(a)
            d.ellipse(at.S(x - r * 0.56, y - r * 0.56, x + r * 0.56, y + r * 0.56), fill=255)
    p.shape(petals, color, lambda d: at.dot(d, cx, cy, r * 0.34, heart))


ARCH = (50.0, 51.0, 29.5, 11.5)  # 꽃 아치: 가로 가운데, 둥근 윗부분의 가운데 y, 바깥 반지름, 띠의 폭
VINE = 5.0                       # 꽃 아치의 덩굴: 띠의 가운데를 도는 곧은 띠의 굵기 (34 px 의 알약에서 2 px 가까이 남는다)


def flower_arch(c, m):
    """꽃 아치 (봄): 크림 칠의 ∩ 꼴 띠의 가운데를 연두 덩굴의 띠가 따라 돌고 큰 꽃 셋이 위쪽에 핀다 (꼭대기의 산호 꽃, 양 어깨의 크림과 버터).
    가운데가 바닥까지 뚫려 마루가 보인다 (그런 가구는 이것뿐이다). 다리는 크림 띠가 드러나게 잎을 하나씩만 단다. 그림자는 두 발밑에 따로 깐다 (shadows_of).
    덩굴은 곧은 띠 하나다 (VINE): 구불구불한 가는 줄은 아이콘을 34 px 로 줄인 알약에서 잡음이 됐고, 크림뿐인 다리는 창의 크림 바탕에 묻혔다
    (M10i 의 아트 리뷰). 띠가 다리에 색을 준다."""
    b = _base()
    body = _c(m["body"])
    cream, butter, coral = _c(c["cream"]), _c(c["butter"]), _c(c["coral"])
    cx, cy, R, band = ARCH
    r, mid = R - band, R - band / 2

    def arch(d):
        d.ellipse(at.S(cx - R, cy - R, cx + R, cy + R), fill=255)
        d.rectangle(at.S(cx - R, cy, cx + R, b), fill=255)
        d.ellipse(at.S(cx - r, cy - r, cx + r, cy + r), fill=0)
        d.rectangle(at.S(cx - r, cy, cx + r, b + 10), fill=0)

    def vine(d):
        top = [(cx + mid * math.cos(a), cy + mid * math.sin(a)) for a in np.linspace(math.pi, 2 * math.pi, 30)[1:-1]]
        at.line(d, [(cx - mid, b + 6), (cx - mid, cy)] + top + [(cx + mid, cy), (cx + mid, b + 6)], LEAF_DARK, VINE)

    def on_arc(deg, k):
        a = math.radians(deg)
        return cx + k * math.cos(a), cy + k * math.sin(a)

    def steps(p):
        p.shape(arch, body, vine)
        for s in (1, -1):                                                    # 다리의 잎: 하나씩, 안쪽으로 내밀어 크림 띠가 드러난다
            p.shape(at.poly(*mhleaf(cx - s * (mid + 0.5), 73.0, cx - s * (mid - 10.5), 66.0, 6.6)), LEAF)
        for deg, turn in ((243, 10), (297, -10)):                            # 꼭대기 꽃의 양옆으로 내민 잎
            p.shape(at.poly(*mhleaf(*on_arc(deg, mid - 1.0), *on_arc(deg + turn * 0.4, mid + 9.5), 7.0)), LEAF)
        _bloom(p, *on_arc(207, mid - 0.5), 7.4, cream, butter)
        _bloom(p, *on_arc(333, mid - 0.5), 7.4, butter, coral)
        _bloom(p, cx, cy - R + 1.5, 9.4, coral, butter)
    return (steps,)


def _shell(p, cx, top, r, color, dark):
    """매달린 조개 하나 (가리비): 줄이 닿는 꼭대기 (cx, top) 아래로 부채가 위로 펼쳐지고, 맨 아래의 좁은 밑동 양옆에 작은 귀가 난다.
    위의 끝이 다섯 번 볼록하고 밑동에서 골 넷이 퍼진다. r 은 밑동에서 부채의 끝까지다."""
    by = top + r * 1.42                                                       # 밑동의 y
    angles = np.radians((-62, -31, 0, 31, 62))
    rim = [(cx + r * math.sin(a), by - r * math.cos(a)) for a in angles]

    def fan(d):
        d.polygon([(x * at.SS, y * at.SS) for x, y in [(cx + 2.8, by), (cx - 2.8, by)] + rim], fill=255)
        for x, y in rim:
            d.ellipse(at.S(x - r * 0.28, y - r * 0.28, x + r * 0.28, y + r * 0.28), fill=255)
        d.rounded_rectangle(at.S(cx - r * 0.50, by - r * 0.20, cx + r * 0.50, by + r * 0.14), radius=1.2 * at.SS, fill=255)   # 귀

    def ribs(d):
        for a in np.radians((-46.5, -15.5, 15.5, 46.5)):
            at.line(d, [(cx + r * 0.24 * math.sin(a), by - r * 0.24 * math.cos(a)), (cx + r * 1.06 * math.sin(a), by - r * 1.06 * math.cos(a))], dark, 1.7)
    p.shape(fan, color, ribs)


def shell_chime(c, m):
    """조개 풍경 (여름): 작은 받침에서 올라와 위에서 오른쪽으로 굽은 크림 걸이. 거기서 큰 조개 둘이 길이를 달리해 늘어지고 (살구, 라벤더)
    높은 조개 아래에 하늘색 유리 방울이 달린다. 깃발과는 굽은 걸이와 아래로 늘어진 것들로 갈린다. 줄은 겉선 없는 선이다.
    조개는 셋이던 것을 둘로 줄여 키웠다 (M10i S2): 지름 15 px 의 셋은 골이 보이지 않는 덩어리였다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    x, top, width = 25.0, 20.5, 6.0
    arm = ([(x, b - 3.0), (x, 45.0)] + bezier((x, 45.0), (x, top + 9.0), (x + 7.0, top), (x + 21.0, top), 18)[1:]
           + bezier((x + 21.0, top), (59.0, top), (68.0, top), (74.5, top + 5.5), 14)[1:])

    def hanger(d):
        d.line([(u * at.SS, v * at.SS) for u, v in arm], fill=255, width=int(round(width * at.SS)), joint="curve")
        u, v = arm[-1]
        d.ellipse(at.S(u - width / 2, v - width / 2, u + width / 2, v + width / 2), fill=255)

    r = 11.0
    high = (46.5, top, 29.5, _c(c["apricot"]), _c(c["apricot_line"]))          # 줄의 x, 걸이의 y, 조개의 꼭대기 y, 색, 골의 색
    low = (69.3, top + 3.5, 49.0, _c(c["lavender"]), _c(c["lavender_dark"]))
    bead = (46.5, 70.0)

    def steps(p):
        for sx, y0, y1, _, _ in (high, low):
            string(p, [(sx, y0), (sx, y1 + 2)])
        string(p, [(bead[0], high[2] + r), bead])
        p.shape(hanger, body)
        p.shape(at.rect(17.5, b - 6.5, x + 12.5, b, 3), body, lambda d: at.line(d, [(22.0, b - 2.8), (x + 8.0, b - 2.8)], line))     # 받침은 걸이의 앞이다
        for sx, _, y1, color, dark in (high, low):
            _shell(p, sx, y1, r, color, dark)
        p.shape(at.oval(bead[0], bead[1], 3.8, 4.4), _c(c["sky"]), lambda d: at.dot(d, bead[0] - 1.0, bead[1] - 1.3, 1.1, _c(c["water_line"])))
    return (steps,)


def _windsock(p, x0, yc, length, height, color, dark, cream, sag):
    """장대에 단 물고기 깃발 하나 (잉어 깃발의 꼴): 입이 (x0, yc) 에서 장대에 붙고 오른쪽으로 분다. 열린 입의 크림 테, 눈, 크림 배, 갈라진 꼬리.
    몸은 가운데가 조금 처졌다가 꼬리에서 들린다 (sag): 바람에 부푼 자루다."""
    n, body = 22, length * 0.74
    ts = np.linspace(0, 1, n)
    path = [(x0 + body * t, yc + sag * math.sin(t * math.pi * 1.2)) for t in ts]
    halves = [height / 2 * (1 - 0.54 * t ** 1.4) for t in ts]
    up, down = ribbon(path, halves)
    (tx, ty), end, flare = path[-1], x0 + length, height * 0.5
    tail = [(end, ty - flare), (end - length * 0.10, ty - 0.5), (end, ty + flare * 0.92)]

    def marks(d):
        fill_poly(d, [(x, y + h * 0.16) for (x, y), h in zip(path, halves)] + down[::-1], cream)   # 배
        fill_poly(d, up[:3] + down[2::-1], cream)                                                    # 입의 테
        at.line(d, [up[2], down[2]], dark, 1.7)
        ex, ey = path[5][0], path[5][1] - halves[5] * 0.30
        at.dot(d, ex, ey, height * 0.150, cream)
        at.dot(d, ex, ey, height * 0.082, EYE)
        for i in (10, 14):                                                                           # 비늘 두 줄
            (ax, ay), (bx, by) = up[i], path[i]
            at.line(d, curve((ax - 1.0, ay + 1.2), (ax + 3.2, (ay + by) / 2), (bx - 1.0, by + halves[i] * 0.10), 8), dark, 1.6)
        at.line(d, [(tx + 1.5, ty - 0.5), (end - length * 0.13, ty - 0.5)], dark, 1.6)               # 꼬리의 가운데 금
    p.shape(at.poly(*(up + tail + down[::-1])), color, marks)


# 물고기 깃발의 시안: 물고기마다 (가운데 y, 길이, 키, 처짐). 위가 하늘색, 아래가 산호색이다. two 는 S1 의 것 (물고기가 장대의 2/3 를 덮어 장대가 짧아 보였다),
# apart 는 둘을 줄이고 사이를 띄운 것 (둘 사이로 마루가 보이고 장대의 아래 1/3 이 드러난다), one 은 큰 물고기 하나 (깔끔하지만 흔한 깃발의 실루엣이 된다).
FLAGS = {"two": ((37.0, 54.5, 22.0, 2.6), (64.5, 42.0, 15.0, 2.0)),
         "apart": ((31.5, 52.0, 15.5, 2.0), (53.5, 37.0, 11.5, 1.4)),
         "one": ((37.0, 54.5, 22.0, 2.6),)}
FLAG = "apart"


def fish_flag(c, m, layout=None):
    """물고기 깃발 (여름): 왼쪽에 선 크림 장대와 둥근 꼭지, 오른쪽으로 부는 물고기 둘 (위는 크고 하늘색, 아래는 작고 산호색).
    집들이 깔개·어항·물고기 트로피의 물고기와는 장대와 옆으로 부는 바람, 열린 입의 테로 갈린다. layout 을 주면 시안이다 (FLAGS)."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    cream = _c(c["cream"])
    x, knob = 24.5, 23.5
    colors = ((_c(c["sky"]), _c(c["sky_line"])), (_c(c["coral"]), _c(c["coral_line"])))

    def steps(p):
        for (yc, length, height, sag), (color, dark) in zip(FLAGS[layout or FLAG], colors):
            _windsock(p, x + 2.5, yc, length, height, color, dark, cream, sag)
        p.shape(at.rect(x - POLE / 2, knob, x + POLE / 2, b - 3.0, 2), body, lambda d: at.line(d, [(x - 1.4, knob + 9), (x - 1.4, b - 9.5)], line))
        p.shape(at.rect(17.5, b - 6.0, x + 7.5, b, 3), body, lambda d: at.line(d, [(21.0, b - 2.6), (x + 4.0, b - 2.6)], line))   # 받침은 장대의 앞이다
        p.shape(at.oval(x, knob, 5.5, 5.5), _c(c["butter"]))
    return (steps,)


def _maple(bx, by, size, lean=0.0, wide=1.0):
    """단풍잎의 윤곽: 잎자루가 닿는 밑동 (bx, by) 위로 넓은 몸에서 뾰족한 갈래 셋 (가운데, 양 어깨) 이 솟고, 어깨의 갈래마다 안팎에 작은 이가 난다.
    아래에는 옆으로 내민 작은 갈래 둘. size 는 밑동에서 꼭대기까지, lean 은 통째로 기울이는 각 (도), wide 는 가로의 배다.
    별과는 넓게 이어진 몸과 평평한 밑으로, 손가락처럼 갈라진 잎과는 갈래가 길이의 반쯤에서 붙는 것으로 갈린다."""
    half = [(0.00, 1.00), (0.12, 0.70), (0.085, 0.53), (0.27, 0.74), (0.285, 0.58), (0.50, 0.66), (0.40, 0.46), (0.48, 0.36),
            (0.27, 0.27), (0.36, 0.13), (0.12, 0.10), (0.0, 0.04)]
    pts = [(bx + wide * size * x, by - size * y) for x, y in half]
    pts = pts + [(2 * bx - x, y) for x, y in pts[-2:0:-1]]
    return turned(pts, bx, by, lean)


def leaf_lamp(c, m):
    """나뭇잎 등불 (가을): 둥근 받침과 가는 기둥 위에 단풍잎 갓, 그 앞에 불꽃이 든 둥근 등. 잎은 단풍 주황이고 등은 버터색으로 빛난다.
    호박 등불은 낮고 둥글고 얼굴이 있다. 소나무는 초록 세모 층이다. 이것은 가는 기둥 위의 넓고 뾰족한 잎과 그 가운데의 불빛이다.
    잎만 있던 그림은 막대에 꽂은 단풍잎으로 읽혔다 (M10i S2 의 눈가림): 불빛을 잎 속의 무늬에서 앞의 등으로 꺼냈다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    maple, maple_line = _c(c["maple"]), _c(c["maple_line"])
    cx, by, size, wide = 50.0, 53.0, 45.5, 1.22
    gx, gy, gr = cx, by - 12.5, 11.5

    def veins(d):
        for x, y in ((0.0, 0.94), (0.44, 0.63), (-0.44, 0.63)):               # 잎맥: 등의 밖에서 갈래의 끝 가까이까지
            at.line(d, [(cx + wide * size * x * 0.62, by - size * (0.30 + (y - 0.30) * 0.62)), (cx + wide * size * x * 0.93, by - size * (0.30 + (y - 0.30) * 0.93))],
                    maple_line, 1.8)

    def flame(d):
        at.dot(d, gx, gy, gr - 2.6, GLOW)
        tip = [(gx, gy - 6.8)] + [(gx + 4.2 * math.cos(a), gy + 1.6 + 4.6 * math.sin(a)) for a in np.linspace(-0.45, math.pi + 0.45, 18)]
        fill_poly(d, tip, _c(c["flame"]))
        at.dot(d, gx, gy + 2.4, 1.9, _c(c["butter"]))

    def steps(p):
        p.shape(at.rect(cx - POLE / 2, by - 6, cx + POLE / 2, b - 3.0, 2), body, lambda d: at.line(d, [(cx - 1.4, by + 4), (cx - 1.4, b - 9.5)], line))
        p.shape(at.rect(34.5, b - 6.5, 65.5, b, 3), body, lambda d: at.line(d, [(39.0, b - 2.8), (61.0, b - 2.8)], line))
        p.shape(at.poly(*_maple(cx, by, size, 0, wide)), maple, veins)
        p.shape(at.rect(cx - 6.5, by - 3.5, cx + 6.5, by + 2.5, 2.5), body)      # 등을 받친 목
        p.shape(at.oval(gx, gy, gr, gr), _c(c["butter"]), flame)
    return (steps,)


def _acorn(p, cx, cy, deg, nut, cap, cap_line, k=1.0):
    """도토리 한 알: 밤색의 통통한 몸 (아래가 뾰족하다) 에 짙은 깍지와 꼭지. (cx, cy) 가 몸의 가운데이고 깍지가 위다. k 는 크기의 배다."""
    place = lambda pts: turned([(cx + x * k, cy + y * k) for x, y in pts], cx, cy, deg)
    body = ([(7.4 * math.cos(a), -1.0 + 8.0 * math.sin(a)) for a in np.linspace(math.pi, 2 * math.pi, 16)]
            + curve((7.4, -1.0), (7.0, 6.5), (0.0, 11.0), 8)[1:] + curve((0.0, 11.0), (-7.0, 6.5), (-7.4, -1.0), 8)[1:-1])
    hat = [(8.6 * math.cos(a), -2.0 + 7.6 * math.sin(a)) for a in np.linspace(math.pi, 2 * math.pi, 18)]

    def marks(d):
        fill_poly(d, place(hat + curve((8.6, -2.0), (0.0, 1.4), (-8.6, -2.0), 8)), cap)
        at.line(d, place(curve((-8.6, -2.0), (0.0, 1.4), (8.6, -2.0), 8)), cap_line, 1.7)
        for x in (-3.4, 1.8):                                                 # 깍지의 비늘
            at.line(d, place([(x, -7.2), (x + 2.0, -3.6)]), cap_line, 1.4)
        at.line(d, place(curve((-4.0, 2.6), (-4.6, 5.4), (-2.6, 7.6), 6)), tuple(int(round(v + (255 - v) * 0.30)) for v in nut), 1.6)   # 몸의 빛
    p.shape(at.poly(*place([(-1.6, -9.0), (-1.2, -12.6), (1.8, -12.6), (1.6, -9.0)])), cap)       # 꼭지
    p.shape(at.poly(*place(body)), nut, marks)


def acorn_basket(c, m):
    """도토리 바구니 (가을): 넓고 낮은 크림 바구니에 큰 도토리 셋이 솟고, 위를 넘는 반원 손잡이와 더미 사이로 마루가 보인다. 앞에 단풍잎 한 장.
    호박 등불은 매끈한 공 하나다. 바구니는 손잡이의 고리와 도토리의 울퉁불퉁한 윗선으로 갈린다."""
    b = _base()
    body, line = _c(m["body"]), _c(m["line"])
    nut, cap, cap_line = _c(c["chestnut"]), _c(c["chestnut_cap"]), _c(c["chestnut_line"])
    rim = 63.5

    def handle(d):
        d.ellipse(at.S(50 - 29.5, rim - 43.5, 50 + 29.5, rim + 43.5), fill=255)
        d.ellipse(at.S(50 - 23.5, rim - 37.5, 50 + 23.5, rim + 37.5), fill=0)
        d.rectangle(at.S(0, rim + 2, 100, 100), fill=0)

    def weave(d):
        at.line(d, [(0, rim + 11.5), (100, rim + 11.5)], line, 1.7)
        for row, y in enumerate((rim + 4.5, rim + 11.5)):                                        # 엇갈린 세로 살
            for x in np.arange(29.0 + (row % 2) * 5.5, 74.0, 11.0):
                at.line(d, [(x, y + 1.4), (x, y + 5.8)], line, 1.7)

    def steps(p):
        p.shape(handle, body)
        for cx, cy, deg, k in ((34.5, 56.0, -30, 1.0), (65.5, 56.0, 30, 1.0), (50.0, 50.5, 0, 1.12)):
            _acorn(p, cx, cy, deg, nut, cap, cap_line, k)
        p.shape(at.poly((23.5, rim + 2.0), (76.5, rim + 2.0), (72.0, b), (28.0, b)), body, weave)
        p.shape(at.rect(19.5, rim - 2.0, 80.5, rim + 4.5, 3), body, lambda d: at.line(d, [(24.5, rim + 1.6), (75.5, rim + 1.6)], line, 1.6))
        p.shape(at.poly(*_maple(69.5, 84.0, 15.5, 22)), _c(c["maple"]))
    return (steps,)


def ice_lantern(c, m):
    """얼음 초롱 (겨울): 모서리를 깎은 네모난 얼음 덩어리. 눈이 얹힌 지붕과 고리 손잡이, 앞면의 아치 창 안에 촛불.
    어항은 둥글고 물과 물고기가 있다. 초롱은 각지고 창 안에 불이 있다. 두 등불과는 차가운 색으로 갈린다."""
    b = _base()
    body = _c(m["body"])
    ice, ice_line, snow, snow_line = _c(c["ice"]), _c(c["ice_line"]), _c(c["snow"]), _c(c["snow_line"])
    x0, x1, y0, k = 27.0, 73.0, 41.0, 6.0
    wx0, wx1, wy0, wy1 = 39.0, 61.0, 51.5, b - 6.5

    def ringed(d):
        d.ellipse(at.S(50 - 10.5, 24.5 - 10.5, 50 + 10.5, 24.5 + 10.5), fill=255)
        d.ellipse(at.S(50 - 6.2, 24.5 - 6.2, 50 + 6.2, 24.5 + 6.2), fill=0)

    def window(d):
        for grow, color in ((1.9, ice_line), (0, _c(c["butter"]))):
            d.rounded_rectangle(at.S(wx0 - grow, wy0 - grow, wx1 + grow, wy1 + grow), radius=(11 + grow) * at.SS, fill=color, corners=(True, True, False, False))
        flame = [(50.0, wy0 + 4.5)] + [(50 + 5.0 * math.cos(a), wy1 - 10.5 + 5.6 * math.sin(a)) for a in np.linspace(-0.45, math.pi + 0.45, 18)]
        fill_poly(d, flame, _c(c["flame"]))
        at.dot(d, 50.0, wy1 - 9.5, 2.3, _c(c["butter"]))
        d.rectangle(at.S(47.0, wy1 - 5.0, 53.0, wy1), fill=_c(c["cream"]))
        for x in (x0 + 5.5, x1 - 5.5):                                       # 깎은 모서리의 금
            at.line(d, [(x, y0 + 10.5), (x, b - 8.5)], ice_line, 1.7)

    def cap(d):
        d.polygon([(v * at.SS, w * at.SS) for v, w in ((34.0, 31.5), (66.0, 31.5), (77.0, 42.5), (23.0, 42.5))], fill=255)
        d.rounded_rectangle(at.S(23.0, 38.0, 77.0, 44.0), radius=3.0 * at.SS, fill=255)
        for x, r in ((31.0, 4.6), (50.0, 4.2), (69.0, 4.6)):                  # 처마에서 흘러내린 눈
            d.ellipse(at.S(x - r, 44.0 - r * 0.9, x + r, 44.0 + r * 0.9), fill=255)

    def steps(p):
        p.shape(ringed, body)
        p.shape(at.poly((x0 + k, y0), (x1 - k, y0), (x1, y0 + k), (x1, b - k), (x1 - k, b), (x0 + k, b), (x0, b - k), (x0, y0 + k)), ice, window)
        p.shape(cap, snow, lambda d: at.line(d, [(37.5, 35.5), (47.0, 35.5)], snow_line, 1.8))
    return (steps,)


def snow_cat(c, m):
    """눈고양이 (겨울): 눈덩이 둘 (아래가 크다) 에 세모 귀 둘, 옆으로 나온 나뭇가지 꼬리, 나부끼는 하늘색 목도리, 배의 숯 단추 둘. 발밑에 눈 더미.
    진짜 고양이와는 팔다리 없는 공 둘, 숯 점 눈으로 갈리고, 크림 칠 가구와는 푸른 기와 공 모양으로 갈린다."""
    b = _base()
    snow, shade = _c(c["snow"]), _c(c["snow_line"])
    sky, sky_line = _c(c["sky"]), _c(c["sky_line"])

    def face(d):
        for x in (43.6, 56.4):
            at.dot(d, x, 36.4, 2.4, EYE)
        fill_poly(d, [(47.6, 40.4), (52.4, 40.4), (50.0, 43.4)], _c(c["coral"]))
        for s in (-1, 1):
            at.line(d, curve((50.0, 43.4), (50 + s * 1.2, 46.4), (50 + s * 4.0, 45.6), 8), EYE, 1.4)

    def stripes(pts):
        return lambda d: [at.line(d, seg, sky_line, 2.0) for seg in pts]

    def steps(p):
        p.shape(at.oval(50, b - 4.0, 27.0, 4.0), snow)
        p.shape(at.both(at.stick(66.0, 70.0, 79.0, 55.5, 3.6), at.stick(73.0, 62.0, 79.5, 64.5, 3.2)), TRUNK)
        def belly(d):
            at.line(d, curve((36.5, 75.5), (45.0, 81.5), (57.0, 79.5), 10), shade, 1.9)
            for y in (62.0, 71.0):                                            # 숯 단추 둘: 눈사람의 표시다 (없으면 그냥 흰 고양이로 읽혔다)
                at.dot(d, 50.0, y, 2.2, EYE)
        p.shape(at.oval(50, 66.4, 20.0, 17.6), snow, belly)
        p.shape(at.stick(38.5, 52.5, 26.5, 63.5, 7.6), sky, stripes([[(34.0, 53.5), (38.0, 57.5)], [(29.5, 58.0), (33.5, 62.0)]]))   # 목도리의 나부끼는 끝
        for s in (-1, 1):                                                    # 귀
            p.shape(at.poly((50 + s * 13.5, 30.0), (50 + s * 9.5, 13.5), (50 + s * 1.5, 25.5)), snow,
                    lambda d, s=s: fill_poly(d, [(50 + s * 10.6, 26.0), (50 + s * 9.0, 18.8), (50 + s * 5.2, 24.4)], shade))
        p.shape(at.oval(50, 37.5, 16.0, 14.0), snow, face)
        p.shape(at.rect(35.0, 47.5, 65.0, 55.0, 3.6), sky, stripes([[(x, 47.0), (x, 55.5)] for x in (41.5, 48.5, 55.5, 62.0)]))
    return (steps,)


# ---------- 도감의 트로피 여덟 (M10i) ----------
# 호두색 나무의 두 단 받침 위에 금빛 문양, 받침 윗단의 앞면에 분류의 색 명판 (M10i 의 Q2). 좌표는 M10h 의 금의자 아이콘의 것 그대로다: 받침이 x 13–87 이라
# 칸의 상자를 넘으므로 타일은 TROPHY_ZOOM 으로 줄여 굽고 (tile_view. 겉선은 줄지 않는다), 아이콘은 다른 가구처럼 걸음의 범위를 112² 에 맞춘다.
# 잠긴 보상은 도감에서 검은 실루엣으로 보인다: 문양마다 실루엣의 특징을 하나씩 준다 (check 가 받침을 뺀 문양끼리의 IoU 를 본다).

GOLD = (255, 208, 88)            # 소나무의 별과 같은 금색
GOLD_LINE = (234, 168, 56)
TROPHY_LIFT = 15.0               # 문양의 발이 놓이는 높이 (받침 윗단의 윗면)
PLATE = (32.0, 68.0, 1.3, 8.7)   # 명판: x0, x1, 받침 윗단의 윗변에서 y0, y1
PILLAR = 4.0                     # 문양을 받침에서 띄우는 기둥의 반 폭 (당근, 물고기, 냄비)


def _foot():
    return _base() - TROPHY_LIFT


TIER = (22.0, 78.0, 10.0)        # 받침의 윗단: x0, x1, 키 (윗변에서). 명판이 붙는 앞면이다


def _plinth_top():
    return _foot() + 1.0


def _plinth(plate):
    wood = furniture_spec()["materials"]["walnut"]
    plinth, grain = _c(wood["body"]), _c(wood["line"])
    top = _plinth_top()

    def name_plate(d):
        x0, x1, y0, y1 = PLATE
        d.rounded_rectangle(at.S(x0, top + y0, x1, top + y1), radius=2.4 * at.SS, fill=grain)
        d.rounded_rectangle(at.S(x0 + 1.3, top + y0 + 1.3, x1 - 1.3, top + y1 - 1.3), radius=1.5 * at.SS, fill=plate)

    def steps(p):
        p.shape(at.rect(13, top + 8.5, 87, top + 20, 3), plinth, lambda d: at.line(d, [(20, top + 14.6), (80, top + 14.6)], grain))
        p.shape(at.rect(TIER[0], top, TIER[1], top + TIER[2], 3), plinth, name_plate)
    return steps


def _carrot(p):
    """당근 (작물): 짧은 기둥 위에 비스듬히 누운 가늘고 긴 뿌리와 그 머리의 한 점에서 갈라지는 가는 잎 셋. 뾰족한 끝이 받침에서 떨어져 있어
    검게 칠해도 쐐기와 잎의 갈래가 남는다 (곧게 세워 끝이 받침에 묻힌 것은 실루엣이 새싹이나 튤립으로 읽혔다). 잎만 제 색 (연두) 이다: 금빛 한 가지로는
    뿌리와 잎이 갈리지 않아 꽃봉오리나 옥수수로 읽혔다 (M10i S2 의 눈가림).
    뿌리의 반 폭은 12 다 (길이 48 의 넷에 하나). 처음의 굵고 짧은 쐐기 (반 폭 17, 길이 37) 에 통통한 잎은 도감의 잠긴 실루엣 (45 px) 에서 깃털이나
    덤불로 읽혔다 (M10i 의 아트 리뷰). 9 는 색 그림이 가벼웠고 13 은 실루엣의 쐐기가 무뎠다."""
    foot = _foot()
    tx, ty, deg = 16.5, 58.5, 46.0                                            # 뿌리의 끝과 기운 각. 아래의 좌표는 끝에서 잰 것이다 (위가 +)
    half, length = 12.0, 48.0                                                 # 뿌리의 어깨의 반 폭과 끝에서 어깨까지
    place = lambda pts: turned([(tx + x, ty - y) for x, y in pts], tx, ty, deg)
    px, py = place([(1.5, length * 0.5)])[0]
    p.shape(at.rect(px - PILLAR, py, px + PILLAR, foot, 2), GOLD)             # 기둥
    crown = place([(0.0, length + 0.5)])[0]
    for x, y in ((-15.0, length + 16.0), (15.0, length + 16.0), (0.0, length + 19.5)):
        tip = place([(x, y)])[0]
        p.shape(at.poly(*mhleaf(crown[0], crown[1], tip[0], tip[1], 6.5)), LEAF)
    root = (curve((-half, length - 3.0), (0.0, length + 6.5), (half, length - 3.0), 14)
            + curve((half, length - 3.0), (half * 0.80, length * 0.42), (0.9, 0.0), 12)
            + curve((-0.9, 0.0), (-half * 0.80, length * 0.42), (-half, length - 3.0), 12))

    def grooves(d):
        for x0, x1, y in ((-half * 0.80, -half * 0.20, length - 8.0), (half * 0.15, half * 0.78, length - 14.5),
                          (-half * 0.62, -half * 0.10, length - 22.0), (half * 0.05, half * 0.48, length - 29.5)):
            at.line(d, place([(x0, y), (x1, y)]), GOLD_LINE, 1.9)
    p.shape(at.poly(*place(root)), GOLD, grooves)


def _fish(p):
    """물고기 (물고기): 옆에서 본 물고기가 짧은 기둥 위에서 등을 둥글게 휜다. 통통한 몸통, 잘록한 꼬리자루, 둘로 갈라진 세모 꼬리, 등의 지느러미 하나.
    꼬리가 받침에서 떨어져 있어 검게 칠해도 달걀꼴 몸 + 갈라진 꼬리로 물고기다 (꼬리로 받침을 디딘 것은 꼬리가 받침에 묻혀 새나 나팔로 읽혔다, M10i S2 의 눈가림).
    좌표는 물고기의 등뼈를 따라간다 (s: 꼬리 끝 -31 에서 주둥이 24, y: 등이 음수)."""
    foot, k, clear = _foot(), 1.16, 10.5                                      # clear: 가장 낮은 곳 (꼬리와 주둥이) 과 받침 사이
    s0, s1, a0, a1 = -31.0, 24.0, math.radians(20), math.radians(-16)          # 등뼈가 가리키는 쪽: 꼬리에서는 위로, 머리에서는 아래로
    grid = np.linspace(s0, s1, 111)
    angle = a0 + (a1 - a0) * (grid - s0) / (s1 - s0)
    step = grid[1] - grid[0]
    xs = np.concatenate([[0.0], np.cumsum(np.cos((angle[:-1] + angle[1:]) / 2)) * step])
    ys = np.concatenate([[0.0], np.cumsum(-np.sin((angle[:-1] + angle[1:]) / 2)) * step])

    def raw(s, y):
        """등뼈의 자리 s 에서 등 쪽으로 -y 만큼 떨어진 점 (받침에 놓기 전의 좌표)."""
        a = a0 + (a1 - a0) * (s - s0) / (s1 - s0)
        return k * (float(np.interp(s, grid, xs)) + y * math.sin(a)), k * (float(np.interp(s, grid, ys)) + y * math.cos(a))
    back = [(24.0, 0.5), (22.0, -5.0), (16.0, -10.0), (7.0, -13.0), (-3.0, -12.0), (-12.0, -7.5), (-19.5, -3.6)]
    belly = [(-19.5, 3.6), (-12.0, 8.5), (-3.0, 13.0), (7.0, 13.5), (16.0, 10.5), (22.0, 6.0), (24.0, 0.5)]
    tail = [(-19.5, -3.6), (-31.0, -14.5), (-26.5, 0.0), (-31.0, 14.5), (-19.5, 3.6)]
    dorsal = [(10.0, -11.5), (-7.0, -22.0), (-9.0, -9.0)]

    def smooth(pts, n=7):
        """꺾인 선의 모서리를 둥글린다 (이웃 가운데점 사이를 이차 곡선으로)."""
        mids = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for a, b in zip(pts, pts[1:])]
        out = [pts[0]]
        for i in range(1, len(pts) - 1):
            out += curve(mids[i - 1], pts[i], mids[i], n)
        return out + [pts[-1]]
    every = [raw(s, y) for s, y in smooth(back) + tail + smooth(belly)]
    low, left, right = max(y for _, y in every), min(x for x, _ in every), max(x for x, _ in every)
    dx, dy = 50.0 - (left + right) / 2, foot - clear - low
    at_ = lambda pts: [(x + dx, y + dy) for x, y in (raw(s, y) for s, y in pts)]

    def marks(d):
        at.dot(d, *at_([(16.0, -3.6)])[0], 2.3, EYE)
        at.line(d, at_(curve((10.5, -10.5), (7.0, 0.0), (10.5, 10.5), 10)), GOLD_LINE, 1.9)                       # 아가미
        at.line(d, at_([(23.5, 2.0), (19.5, 3.4)]), GOLD_LINE, 1.7)                                              # 입
        for y in (-7.0, 0.0, 7.0):                                                                               # 꼬리의 살
            at.line(d, at_([(-22.0, y * 0.25), (-28.0, y)]), GOLD_LINE, 1.6)
        for s in (-1.0, -9.0):                                                                                   # 비늘
            at.line(d, at_(curve((s, -5.5), (s - 3.2, 0.0), (s, 5.5), 8)), GOLD_LINE, 1.6)
    px, py = at_([(1.0, 9.0)])[0]
    p.shape(at.rect(px - PILLAR, py, px + PILLAR, foot, 2), GOLD)             # 기둥
    p.shape(at.poly(*at_(dorsal)), GOLD)
    p.shape(at.poly(*at_(smooth(back) + tail[1:-1] + smooth(belly))), GOLD, marks)


def _mushroom(p):
    """버섯 (채집): 큰 것과 작은 것 한 쌍. 넓은 갓 아래가 잘록하고 대가 길다. 한쪽으로 기운 하나뿐인 문양이다."""
    foot = _foot()

    def one(cx, top, half, rise, stalk, spots):
        def cap(d):
            d.pieslice(at.S(cx - half, top, cx + half, top + 2 * rise), 180, 360, fill=255)
            d.ellipse(at.S(cx - half, top + rise - half * 0.20, cx + half, top + rise + half * 0.20), fill=255)
        low = top + rise
        p.shape(at.poly(*(curve((cx - stalk * 0.78, low), (cx - stalk * 0.66, (low + foot) / 2), (cx - stalk, foot), 10)
                          + curve((cx + stalk, foot), (cx + stalk * 0.66, (low + foot) / 2), (cx + stalk * 0.78, low), 10))), GOLD,
                lambda d: at.line(d, [(cx - stalk * 0.45, low + half * 0.20 + 4.0), (cx + stalk * 0.45, low + half * 0.20 + 4.0)], GOLD_LINE, 1.8))
        p.shape(cap, GOLD, lambda d: [at.dot(d, x, y, r, GOLD_LINE) for x, y, r in spots])
    one(70.5, 43.0, 12.0, 11.0, 4.6, ((67.0, 49.0, 2.4), (74.5, 47.0, 2.0)))
    one(43.0, 9.0, 25.5, 25.0, 9.0, ((31.5, 25.0, 4.4), (47.5, 17.5, 5.2), (58.0, 28.5, 3.4)))


def _egg_cup(p):
    """둥지에 놓인 달걀 (목장): 매끈하고 둥근 큰 알 하나. 돌기가 없는 문양이고, 아래에 짚 끝이 양옆으로 셋씩 부채로 삐죽한 낮은 둥지가 받친다.
    컵에 세운 달걀은 도토리나 체스 말로, 분류로는 아침밥 (요리) 으로 읽혔고, 끝이 뾰족한 알은 레몬이나 불꽃으로 읽혔다 (M10i S2 의 눈가림).
    둥지의 테가 매끈한 초승달이던 것은 금빛이라 금괴나 바나나로 읽혔다 (M10i 의 아트 리뷰): 옆의 윤곽을 짚 끝으로 바꿨다. 알을 넘는 앞쪽의 테는
    매끈하게 둔다 (거기까지 톱니로 하면 깨진 알껍데기로 읽혔다)."""
    foot, cy = _foot(), 64.0                                                  # cy: 짚 끝이 퍼지는 부채의 가운데
    egg = [(50 + 18.5 * math.cos(a) * (1 + 0.10 * math.sin(a)), 35.0 + 25.0 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 72, endpoint=False)]
    fan = lambda deg, r: (r * math.cos(math.radians(deg)), cy - r * math.sin(math.radians(deg)))
    # 가운데에서 잰 오른쪽 윤곽: 발에서 올라가며 짚 끝 셋 (각 6°, 31°, 47°) 과 그 사이의 골, 알 옆의 안쪽 모서리
    side = [(22.0, foot), fan(-6, 27.5), fan(6, 34.5), fan(19, 25.5), fan(31, 35.5), fan(42, 25.0), fan(47, 30.0), (16.5, 54.0)]
    rim = curve((16.5, 54.0), (0.0, 61.0), (-16.5, 54.0), 10)
    nest = [(50 + x, y) for x, y in side] + [(50 + x, y) for x, y in rim[1:-1]] + [(50 - x, y) for x, y in side[::-1]]

    def straw(d):
        for x0, y0, x1, y1 in ((-24.0, 58.5, -13.0, 64.0), (-17.0, 66.0, -8.0, 62.0), (-4.5, 65.0, 6.0, 63.0), (10.0, 62.0, 18.0, 66.0), (14.0, 63.5, 24.5, 58.5)):
            at.line(d, [(50 + x0, y0), (50 + x1, y1)], GOLD_LINE, 1.8)
    p.shape(at.poly(*egg), GOLD, lambda d: at.line(d, curve((38.5, 31.5), (38.0, 23.0), (43.5, 17.0), 8), GOLD_LINE, 1.9))
    p.shape(at.poly(*nest), GOLD, straw)


COOKPOT = (0.88, 0.80, 10.0)     # 냄비: 그림의 가로와 세로의 배율 (가로 가운데와 바닥에서 줄인다), 바닥과 받침 사이 (기둥이 드러나는 길이)


def _pot(p):
    """뚜껑 덮인 양손 냄비 (요리): 넓고 낮은 몸, 양옆으로 길게 내민 굵은 귀, 뚜껑의 큰 꼭지. 여덟 가운데 가장 넓고 낮다.
    짧은 기둥 위에 올린다 (COOKPOT): 받침에 바로 앉힌 넓은 몸은 검게 칠하면 받침과 한 덩어리가 됐다 (M10i 의 아트 리뷰). 그만큼 몸을 줄였다.
    아래의 좌표는 줄이기 전의 것이고 X·Y 가 옮긴다. 기둥이 드러나는 길이는 아이콘에서 7 px 쯤이다.
    세로를 더 줄인 까닭: 띄운 냄비는 귀가 발바닥의 바깥 돌기의 높이에 와서 타일 전체의 실루엣이 발바닥 트로피와 겹친다. 가로세로를 같이 0.86 으로 줄이면
    IoU 가 0.86 으로 한도 (SILHOUETTE_MAX) 를 넘었다. 낮고 넓은 몸은 0.84 다."""
    foot = _foot()
    kx, ky, clear = COOKPOT
    low, kr = foot - clear, min(kx, ky)
    X = lambda x: 50 + kx * (x - 50)
    Y = lambda y: low - ky * (foot - y)

    def lid(d):
        d.pieslice(at.S(X(23.0), Y(33.0), X(77.0), Y(54.0)), 180, 360, fill=255)
        d.rounded_rectangle(at.S(X(20.5), Y(39.5), X(79.5), Y(45.5)), radius=3 * kr * at.SS, fill=255)
    p.shape(at.rect(50 - PILLAR, low - 6.0, 50 + PILLAR, foot, 2), GOLD)      # 기둥
    for s in (-1, 1):
        p.shape(at.rect(X(50 + s * 29.0 - 8.5), Y(48.5), X(50 + s * 29.0 + 8.5), Y(58.0), 4.0 * kr), GOLD)
    p.shape(at.rect(X(23.5), Y(42.0), X(76.5), low, 9 * kr), GOLD, lambda d: at.line(d, curve((X(30.5), Y(62.0)), (50.0, Y(65.0)), (X(69.5), Y(62.0)), 10), GOLD_LINE, 1.9))
    p.shape(at.rect(X(45.5), Y(24.5), X(54.5), Y(35.5), 3.0 * kr), GOLD)
    p.shape(at.oval(50, Y(25.5), 8.0 * kr, 5.0 * kr), GOLD)
    p.shape(lid, GOLD, lambda d: at.line(d, [(X(26.5), Y(42.3)), (X(73.5), Y(42.3))], GOLD_LINE, 1.8))


def _chair(p):
    """의자 (가구): 옆에서 본 의자. 높은 등받이, 하늘색 방석을 얹은 좌판, 다리 둘과 그 사이의 빈 곳. 검게 칠해도 h 꼴이다.
    M10h 의 금의자 (가구의 의자를 앞에서 본 걸음 그대로) 는 좌판과 다리가 받침에 붙어 실루엣이 비석이나 아치문으로 읽혔다 (M10i S2 의 눈가림)."""
    foot = _foot()
    c = furniture_spec()["colors"]
    p.shape(at.rect(33.0, 44.0, 40.5, foot, 2), GOLD)                        # 뒷다리
    p.shape(at.rect(63.0, 44.0, 70.5, foot, 2), GOLD)                        # 앞다리
    p.shape(at.poly(*(curve((30.5, 47.0), (29.5, 30.0), (31.5, 17.5), 8) + curve((31.5, 17.5), (36.0, 12.5), (40.5, 17.5), 8)
                      + curve((40.5, 17.5), (40.0, 30.0), (41.5, 47.0), 8))), GOLD,
            lambda d: at.line(d, curve((35.3, 21.0), (35.0, 30.0), (35.8, 38.5), 8), GOLD_LINE, 1.9))
    p.shape(at.rect(29.5, 41.0, 74.5, 49.5, 3.5), GOLD, lambda d: at.line(d, [(34.5, 46.4), (69.5, 46.4)], GOLD_LINE, 1.8))
    p.shape(at.rect(40.5, 33.5, 73.0, 42.5, 4.2), _c(c["sky"]), lambda d: at.line(d, [(45.5, 39.2), (68.0, 39.2)], _c(c["sky_line"]), 1.8))


def _paw(p):
    """발바닥 (애완동물): 볼록살 위에 길쭉한 돌기 넷이 부채로 솟는다. 위가 네 번 볼록하다."""
    foot = _foot()

    def pad(d):
        d.ellipse(at.S(33.0, foot - 31.0, 67.0, foot), fill=255)
        d.ellipse(at.S(30.5, foot - 20.5, 52.0, foot), fill=255)
        d.ellipse(at.S(48.0, foot - 20.5, 69.5, foot), fill=255)
    for x, y, r, deg in ((25.5, 41.0, 6.8, -24), (40.5, 23.5, 7.4, -8), (59.5, 23.5, 7.4, 8), (74.5, 41.0, 6.8, 24)):
        p.shape(at.poly(*oval_points(x, y, r, r * 1.42, deg)), GOLD)
    p.shape(pad, GOLD, lambda d: at.line(d, curve((41.5, foot - 7.5), (50.0, foot - 3.8), (58.5, foot - 7.5), 10), GOLD_LINE, 1.9))


def _heart(p):
    """하트 (이웃): 위가 둘로 갈라지고 아래가 뾰족하다. 분홍은 쓰지 않는다 (금빛 하트)."""
    foot, k = _foot(), 1.78
    pts = [(50 + k * 16 * math.sin(t) ** 3, foot + 0.5 - k * 17 - k * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)))
           for t in np.linspace(0, 2 * math.pi, 72, endpoint=False)]
    p.shape(at.poly(*pts), GOLD, lambda d: at.line(d, curve((66.0, 28.0), (71.5, 37.0), (64.5, 47.5), 10), GOLD_LINE, 1.9))


# 트로피의 id → (문양을 그리는 함수, 명판의 색: spec 의 trophy_plates 가 가리키는 colors 의 이름). 차례는 가구 표와 같다.
EMBLEMS = {"TrophyCrops": _carrot, "TrophyFish": _fish, "TrophyForage": _mushroom, "TrophyRanch": _egg_cup, "TrophyDishes": _pot,
           "TrophyFurniture": _chair, "TrophyPets": _paw, "TrophyResidents": _heart}


def trophy(name, c, m):
    """트로피 하나의 걸음: 문양과 받침 (명판까지). 문양만 보려면 emblem(name), 받침만 보려면 plinth(name) 이다.
    받침을 문양의 앞에 그린다: 문양을 뒤에 그리면 그 발의 겉선이 받침 윗단의 앞면으로 내려와 명판의 윗줄을 문양마다 다르게 먹었다
    (M10i 의 아트 리뷰). 이제 문양은 받침의 윗선에서 끝나고 명판은 여덟이 같다 (check_plates)."""
    return (EMBLEMS[name], plinth(name)[0])


def plinth(name):
    """문양을 뺀 받침의 걸음 (명판이 온전한지 볼 때)."""
    f = furniture_spec()
    return (_plinth(_c(f["colors"][f["trophy_plates"][name]])),)


def emblem(name):
    """받침을 뺀 문양의 걸음 (실루엣을 견줄 때)."""
    return (EMBLEMS[name],)


def trophy_view(zoom):
    """트로피의 걸음 (받침 x 13–87) 을 zoom 배로 줄여 칸에 놓는 view: 가로 가운데를 맞추고 받침의 아랫변을 다른 가구의 발 (y 88 의 겉선) 에 둔다."""
    return zoom, CELL / 2 - zoom * 50, _base() - zoom * (_foot() + 21.0)


# 금의자의 등받이 어깨가 위쪽 모서리 (CORNER) 에 걸리지 않는 가장 큰 값이다 (0.01 씩 올려 쟀다): 0.84 부터 모서리를 넘고 0.86 부터 상자의 폭도 넘는다.
TROPHY_ZOOM = 0.83
TROPHY_IOU_MAX = 0.75            # 문양끼리의 실루엣 (받침을 뺀 것, 타일의 자리) 이 겹치는 몫의 위 한도. 여덟을 그린 뒤의 가장 큰 쌍이 0.73 (달걀–발바닥) 이다


def tile_view(name):
    """그 가구의 걸음을 타일에 놓는 view (없으면 None: 걸음의 좌표가 곧 타일의 좌표다)."""
    return trophy_view(TROPHY_ZOOM) if name in EMBLEMS else None


def shadows_of(name):
    """그림자의 자리를 따로 적은 가구의 그림자들 (shadow_of 의 꼴). 없으면 None: 걸음이 차지한 폭의 발밑에 하나를 깐다."""
    ow, b = mv.load_spec()["village"].get("outline_px", 3.5), _base()
    if name == "FlowerArch":                                                 # 두 발밑에 따로
        cx, _, R, band = ARCH
        return [shadow_of((cx - R, 0, cx - R + band, b), ow), shadow_of((cx + R - band, 0, cx + R, b), ow)]
    if name == "ShellChime":                                                 # 받침 밑에만 (조개는 공중에 있다)
        return [shadow_of((17.5, 0, 37.5, b), ow)]
    if name == "FishFlag":
        return [shadow_of((17.5, 0, 32.0, b), ow)]
    if name == "LeafLamp":                                                   # 받침 밑에만 (갓은 공중에 있다)
        return [shadow_of((34.5, 0, 65.5, b), ow)]
    if name == "TulipVase":
        return [shadow_of((33.0, 0, 67.0, b), ow)]
    return None


FESTIVAL = {"TulipVase": tulip_vase, "FlowerArch": flower_arch, "ShellChime": shell_chime, "FishFlag": fish_flag,
            "AcornBasket": acorn_basket, "LeafLamp": leaf_lamp, "IceLantern": ice_lantern, "SnowCat": snow_cat}


WELCOME = {"fish": welcome_fish, "fish_stitch": welcome_fish_stitch, "fish_hem": welcome_fish_hem, "fish_fringe": welcome_fish_fringe,
           "yarn": welcome_yarn, "flower": welcome_flower}

# 게임의 가구 id → 그리는 함수. IDS 의 차례는 가구 표 (PlaceholderDecor) 와 같다: 기본 여덟, 트로피 여덟 (EMBLEMS), 축제 여덟 (FESTIVAL), 집들이 깔개.
# Rug 와 WelcomeRug 는 spec 의 rug·welcome 이 고른 모양이다.
STANDING = {"Chair": chair, "Table": table, "PlantPot": plant_pot, "CatnipPillow": catnip_pillow, "FishTank": fish_tank,
            "PumpkinLamp": pumpkin_lamp, "PineTree": pine_tree}
FLAT = ("Rug", "WelcomeRug")
BASIC = ("Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree")
IDS = BASIC + tuple(EMBLEMS) + tuple(FESTIVAL) + ("WelcomeRug",)
TILE_PREFIX = "SPR_Tile_Furniture"


def steps_of(name, material=None, welcome=None, rug=None):
    """그 가구를 그리는 걸음. material·welcome·rug 를 주지 않으면 spec 이 고른 것이다. 좌표는 100² 캔버스의 게임 px."""
    f = furniture_spec()
    c, m = f["colors"], f["materials"][material or f["material"]]
    if name == "WelcomeRug":
        return WELCOME[welcome or f["welcome"]](c, m)
    if name == "Rug":
        return RUGS[rug or f["rug"]](c, m)
    if name in EMBLEMS:
        return trophy(name, c, m)
    return (STANDING.get(name) or FESTIVAL[name])(c, m)


def paint(steps, outline=None, view=None, size=CELL):
    p = at.Painter(size, size, outline, view=view, source=(CELL, CELL))
    for step in steps:
        step(p)
    return p


def shadow_of(extent, ow):
    """걸음이 차지한 범위 (Painter.extent) 의 발밑에 깔 그림자 하나 (가로 가운데, 세로 가운데, 가로 반지름, 세로 반지름: 게임 px)."""
    x0, _, x1, y1 = extent
    return (x0 + x1) / 2, y1 + ow - 2.0, (x1 - x0) / 2 + ow - 1.5, SHADOW_ROW - (y1 + ow) + 1.5


def shadowed(arr, shadows, line, density=1):
    """그림 arr (RGBA) 아래에 옅은 그림자 타원들 (shadow_of 의 꼴) 을 깐다 (겉선 없음, 반투명). density 는 arr 의 1 게임 px 가 몇 px 인가다 (시안의 2배 굽기)."""
    k = at.SS
    h, w = arr.shape[:2]
    im = Image.new("L", (w * k, h * k), 0)
    d = ImageDraw.Draw(im)
    s = k * density
    for cx, cy, half, ry in shadows:
        d.ellipse([(cx - half) * s, (cy - ry) * s, (cx + half) * s, (cy + ry) * s], fill=255)
    sa = np.asarray(im, np.float32).reshape(h, k, w, k).mean((1, 3)) / 255 * SHADOW_ALPHA
    a = arr[..., 3:].astype(np.float32) / 255
    out_a = a + sa[..., None] * (1 - a)
    rgb = (arr[..., :3] * a + np.array(SHADOW, np.float32) * sa[..., None] * (1 - a)) / np.maximum(out_a, 1e-6)
    out = np.clip(np.rint(np.dstack([rgb, out_a * 255])), 0, 255).astype(np.uint8)
    out[out[..., 3] == 0, :3] = line
    return out


def render(name, material=None, welcome=None, rug=None):
    """가구 하나를 한 번 굽는다 → (그림자 없는 그림, 칸에 놓이는 타일). 둘 다 100² RGBA 이고 깔린 것은 둘이 같다.
    선 가구는 발밑에 옅은 그림자 타원 하나를 깐다 (겉선 없음, 반투명). 발이 둘로 갈린 것과 한쪽으로 뻗은 것은 그림자의 자리를 따로 적는다 (shadows_of).
    받침이 상자보다 넓은 트로피는 줄여 놓는다 (tile_view)."""
    view = tile_view(name)
    p = paint(steps_of(name, material, welcome, rug), view=view)
    bare = p.finish()
    if name in FLAT:
        return bare, bare
    return bare, shadowed(bare, shadows_of(name) or [shadow_of(placed(p.extent, view), p.ow)], p.line)


def tile(name, material=None, welcome=None, shadow=True, rug=None):
    """칸에 놓이는 타일 100² (RGBA). shadow 가 False 면 발밑의 그림자를 뺀 그림이다 (상자와 실루엣을 잴 때)."""
    bare, full = render(name, material, welcome, rug)
    return full if shadow else bare


def placed(extent, view):
    """걸음이 차지한 범위를 view 로 옮긴 것 (타일의 좌표)."""
    if not view:
        return extent
    zoom, dx, dy = view
    x0, y0, x1, y1 = extent
    return x0 * zoom + dx, y0 * zoom + dy, x1 * zoom + dx, y1 * zoom + dy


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


def cloth_cues(icon):
    """아이콘 (128² RGBA) 에서 물고기와 천을 가르는 두 값: (속의 어두운 점의 넓이, 가장자리 고리의 여덟 조각 가운데 크림색 몫이 가장 작은 조각의 몫).
    어두운 점은 바깥 겉선에 이어지지 않은 겉선 색의 덩어리 (눈) 다. 고리는 겉선 안쪽 면의 바깥 RIM_PX 다."""
    shape = icon[..., 3] >= 128
    rgb = icon[..., :3].astype(int)
    dark = shape & (rgb.sum(2) < 150)
    lab, count = ndimage.label(dark)
    outer = set(np.unique(lab[ndimage.binary_dilation(~shape) & shape])) - {0}
    eye = max((int((lab == i).sum()) for i in range(1, count + 1) if i not in outer), default=0)
    face = ndimage.binary_fill_holes(shape & ~dark) & ~(dark & np.isin(lab, list(outer)))
    depth = ndimage.distance_transform_edt(face)
    ring = (depth > 0) & (depth <= RIM_PX)
    cream = (np.abs(rgb - np.array(furniture_spec()["colors"]["cream"])).max(2) <= 10)
    ys, xs = np.where(shape)
    yy, xx = np.mgrid[0:icon.shape[0], 0:icon.shape[1]]
    angle = (np.degrees(np.arctan2(yy - ys.mean(), xx - xs.mean())) + 360) % 360
    shares = []
    for k in range(8):
        piece = ring & (angle >= k * 45) & (angle < (k + 1) * 45)
        if piece.sum() > 20:
            shares.append(float(cream[piece].mean()))
    return eye, min(shares, default=0.0)


def check_against_fish(problems):
    """집들이 깔개의 아이콘을 가방의 물고기 아이콘 다섯과 견준다. 잰 값 {"eye", "rim", "silhouette": (IoU, 물고기), "color": (ΔE, 물고기)}.
    막는 것은 속의 표시 둘 (눈 점이 없다, 가장자리를 크림색이 돈다) 과 실루엣의 한도다. 큰 색의 ΔE 는 적기만 한다 (하늘색은 고른 색이다)."""
    import make_icons as mi                                              # make_icons 가 이 파일을 읽으므로 쓸 때 부른다
    icon = mi.furniture_icon(steps_of("WelcomeRug"))
    eye, rim = cloth_cues(icon)
    if eye > EYE_MAX:
        problems.append(f"WelcomeRug: 아이콘 속에 물고기의 눈 같은 어두운 점이 있다 (넓이 {eye} > {EYE_MAX})")
    if rim < RIM_CREAM_MIN:
        problems.append(f"WelcomeRug: 가장자리를 도는 크림색 (땀·단) 이 끊긴 곳이 있다 (가장 적은 조각 {rim:.2f} < {RIM_CREAM_MIN})")
    base = big_colors(icon)[0][0]
    shape = silhouette(icon)
    worst_shape, worst_color = None, None
    for name in FISH_ICONS:
        fish = mi.icon(mi.drawing(name)())
        fish_eye, fish_rim = cloth_cues(fish)
        if fish_eye < EYE_FISH_MIN or fish_rim > RIM_FISH_MAX:
            problems.append(f"WelcomeRug: 재는 법이 물고기 {name} 을 알아보지 못한다 (눈 {fish_eye}, 가장자리 {fish_rim:.2f}). 한도를 다시 잡는다")
        iou = overlap(shape, silhouette(fish))
        if worst_shape is None or iou > worst_shape[0]:
            worst_shape = (iou, name)
        de = min(mh.delta_e(base, color) for color, _ in big_colors(fish))
        if worst_color is None or de < worst_color[0]:
            worst_color = (de, name)
    if worst_shape[0] > SILHOUETTE_MAX:
        problems.append(f"WelcomeRug: 아이콘의 실루엣이 물고기 {worst_shape[1]} 과 너무 겹친다 (IoU {worst_shape[0]:.2f} > {SILHOUETTE_MAX})")
    return {"eye": eye, "rim": rim, "silhouette": worst_shape, "color": worst_color}


def check_emblems(names, report, problems):
    """트로피의 문양 (받침을 뺀 것) 끼리의 실루엣. 받침이 같아 타일 전체의 IoU 는 어느 쌍이나 높다: 잠긴 보상이 검은 실루엣으로 보이는 도감에서
    여덟을 가르는 것은 문양뿐이다. 타일의 자리와 크기로 그려 발의 가운데를 맞춰 견준다."""
    shapes = {name: silhouette(paint(emblem(name), view=tile_view(name)).finish()) for name in names}
    for a in shapes:
        worst = max(((overlap(shapes[a], shapes[b]), b) for b in shapes if b != a), default=None)
        report[a]["emblem"] = worst
        if worst is not None and worst[0] > TROPHY_IOU_MAX:
            problems.append(f"{a}: 문양의 실루엣이 {worst[1]} 의 문양과 너무 겹친다 (IoU {worst[0]:.2f} > {TROPHY_IOU_MAX})")


def check_plates(names, bares, report, problems):
    """트로피의 명판: 받침 윗단의 앞면 (명판과 그 둘레의 나무) 이 문양 없이 받침만 그린 것과 px 까지 같은가. 문양의 겉선이 앞면으로 내려오면
    명판의 윗줄이 트로피마다 다르게 먹힌다 (M10i 의 아트 리뷰: 타일의 y 70 줄이 0–22 px). 다른 px 의 수를 적고, 하나라도 있으면 막는다."""
    x0, x1, height = TIER
    for name in names:
        view = tile_view(name)
        left, top, right, bottom = placed((x0, _plinth_top(), x1, _plinth_top() + height), view)
        face = np.s_[math.ceil(top):math.floor(bottom), math.ceil(left):math.floor(right)]
        alone = paint(plinth(name), view=view).finish()
        eaten = int((bares[name][face] != alone[face]).any(-1).sum())
        report[name]["plate"] = eaten
        if eaten:
            problems.append(f"{name}: 받침 윗단의 앞면 (명판) 이 받침만 그린 것과 {eaten} px 다르다. 문양이 명판을 가린다")


def check_icons(icons, report, problems):
    """가구의 아이콘 {이름: 128² RGBA} (make_icons.furniture_icon) 이 가운데의 112² 상자 안인가. 게임의 아이콘 시험이 보는 것과 같다."""
    import make_icons as mi                                              # make_icons 가 이 파일을 읽으므로 쓸 때 부른다
    edge = (mi.CANVAS - mi.BOX) // 2
    for name, icon in icons.items():
        box = visible_box(icon)
        report[name]["icon"] = box
        if min(box[:2]) < edge or max(box[2:]) > mi.CANVAS - edge:
            problems.append(f"{name}: 아이콘의 보이는 그림 {box} 이 {mi.BOX}² 상자 ({edge}–{mi.CANVAS - edge}) 를 넘는다")


def check(tiles, floor, bares=None, icons=None):
    """설계 §2 의 2: 상자, 마루와의 색차, 깔개와 털의 색차, 실루엣. 어기면 멈춘다. 잰 값을 돌려준다 {이름: {...}}.
    bares 는 그림자를 뺀 그림들이다 (render 가 함께 낸다. 없는 이름은 고른 재질로 다시 굽는다). icons 를 주면 아이콘의 상자도 본다."""
    report, problems = {}, []
    floor_screen = mh.screen(floor)
    furs = fur_colors()
    bares = {name: (bares or {}).get(name, arr if name in FLAT else None) for name, arr in tiles.items()}
    bares = {name: tile(name, shadow=False) if bare is None else bare for name, bare in bares.items()}
    for name, arr in tiles.items():
        if arr.shape != (CELL, CELL, 4):
            problems.append(f"{name}: 타일은 100² 이어야 한다 {arr.shape}")
        bare = bares[name]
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
    shapes = {name: silhouette(bare) for name, bare in bares.items()}
    fixed = {name: silhouette(draw()) for name, (draw, _) in mh.STATIONS.items()}
    fixed["SPR_HomeBed_Default"] = silhouette(mh.bed())
    names = list(shapes)
    for i, a in enumerate(names):
        pairs = [(overlap(shapes[a], shapes[b]), b) for b in names if b != a] + [(overlap(shapes[a], s), b) for b, s in fixed.items()]
        worst = max(pairs)
        report[a]["silhouette"] = worst
        if worst[0] > SILHOUETTE_MAX:
            problems.append(f"{a}: 실루엣이 {worst[1]} 과 너무 겹친다 (IoU {worst[0]:.2f} > {SILHOUETTE_MAX})")
    check_emblems([name for name in tiles if name in EMBLEMS], report, problems)
    check_plates([name for name in tiles if name in EMBLEMS], bares, report, problems)
    if icons:
        check_icons(icons, report, problems)
    if "WelcomeRug" in report:
        report["WelcomeRug"]["fish"] = check_against_fish(problems)
    if problems:
        raise ValueError("가구의 그림이 규칙을 어긴다:\n  " + "\n  ".join(problems))
    return report


def _render(job):
    name, material, welcome, rug, icon = job
    out = render(name, material, welcome, rug)
    if icon:
        import make_icons as mi                                          # make_icons 가 이 파일을 읽으므로 쓸 때 부른다
        out += (mi.furniture_icon(steps_of(name, material, welcome, rug)),)
    return name, out


def rendered(material=None, welcome=None, rug=None, icons=False, workers=WORKERS):
    """스물다섯을 나눠 굽는다 → {가구 id: (그림자 없는 그림, 타일)}. icons 면 아이콘 128² 도 붙는다 (검사용).
    서로 기대지 않아 프로세스 몇으로 나눈다 (차례는 IDS 그대로이고 그림은 나누지 않은 것과 같다)."""
    import multiprocessing as mp
    jobs = [(name, material, welcome, rug, icons) for name in IDS]
    with mp.get_context("spawn").Pool(workers) as pool:
        return dict(pool.map(_render, jobs))


def pieces(material=None, welcome=None, rug=None):
    """{이름: RGBA 타일}. material·welcome·rug 를 주지 않으면 spec 이 고른 것이다."""
    return {TILE_PREFIX + name: tile(name, material, welcome, rug=rug) for name in IDS}


def build(out_dir, material=None, welcome=None, rug=None):
    f = furniture_spec()
    chosen = (material or f["material"]) == f["material"] and (welcome or f["welcome"]) == f["welcome"] and (rug or f["rug"]) == f["rug"]
    made = rendered(material, welcome, rug, icons=chosen)
    tiles = {TILE_PREFIX + name: out[1] for name, out in made.items()}
    report = None
    if chosen:                                                               # 시안의 재질·모양은 막지 않는다
        floor = mh.home_spec()["interiors"][mh.home_spec()["interior"]]["floor"]
        report = check({name: out[1] for name, out in made.items()}, floor, {name: out[0] for name, out in made.items()}, {name: out[2] for name, out in made.items()})
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
        for name, arr in tiles.items():
            pp.save_png(arr, os.path.join(out_dir, name + ".png"))
    return tiles, report


def print_report(report):
    print("이름              보이는 box (x0, y0, x1, y1)   폭×키    마루와 ΔE   털과 ΔE   가장 겹치는 실루엣                가장 겹치는 문양           명판을 가린 px")
    for name, row in report.items():
        fur = f"{row['fur'][0]:5.1f}" if "fur" in row else "    –"
        floor = f"{row['floor'][0]:5.1f}" if row["floor"] else "    –"
        mark = f"{row['emblem'][1]} {row['emblem'][0]:.2f}" if row.get("emblem") else ""
        near = f"{row['silhouette'][1]} {row['silhouette'][0]:.2f}"
        plate = row.get("plate", "")
        print(f"{name:16s}  {str(row['box']):24s}  {row['size'][0]:3d}×{row['size'][1]:<3d}  {floor}       {fur}     {near:32s}  {mark:26s} {plate}".rstrip())
    fish = report.get("WelcomeRug", {}).get("fish")
    if fish:
        print(f"집들이 깔개의 아이콘과 물고기 아이콘 다섯: 속의 어두운 점 {fish['eye']} (한도 {EYE_MAX}), 가장자리의 크림 {fish['rim']:.2f} (한도 {RIM_CREAM_MIN}), "
              f"가장 겹치는 실루엣 {fish['silhouette'][1]} {fish['silhouette'][0]:.2f}, 가장 가까운 큰 색 {fish['color'][1]} ΔE {fish['color'][0]:.1f}")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", help="PNG 를 둘 폴더")
    ap.add_argument("--check", action="store_true", help="파일을 쓰지 않고 규칙만 본다")
    ap.add_argument("--material", help="재질 (spec 의 village.furniture.materials). 없으면 고른 것")
    ap.add_argument("--welcome", choices=sorted(WELCOME), help="집들이 깔개의 모양. 없으면 고른 것")
    ap.add_argument("--rug", choices=sorted(RUGS), help="깔개의 무늬. 없으면 고른 것")
    a = ap.parse_args(argv)
    if not a.out and not a.check:
        ap.error("--out 이나 --check 를 준다")
    tiles, report = build(None if a.check else a.out, a.material, a.welcome, a.rug)
    if report:
        print_report(report)
    if a.out and not a.check:
        print(f"{len(tiles)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
