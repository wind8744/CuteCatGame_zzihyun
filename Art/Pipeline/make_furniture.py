"""집에 놓는 기본 가구 (M10h): 여덟 가지와 집들이 깔개를 코드로 그린다 → 칸에 놓이는 타일 100² (1 칸 = 100 px, 투명 바탕).

문법은 집 안의 시설 (make_home) 과 같다: 납작한 색, 도형마다 굵은 겉선 (village.outline_px), 가는 안쪽 선, 4배로 그려 줄임.
가구마다 그리는 걸음 (steps) 을 한 번만 쓴다. 칸의 타일은 그 걸음을 그대로 굽고, 아이콘은 make_icons 가 같은 걸음을 112² 상자에 키워
다시 굽는다 (make_icons.furniture_icon). 그림과 아이콘이 어긋날 수 없다.

  python make_furniture.py --out DIR                              # 고른 재질과 깔개로 타일 아홉 장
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
도감의 보상 아이콘 (TROPHY_ICONS) 도 여기의 걸음으로 그린다: 타일은 없고 make_icons 가 아이콘만 굽는다.

축제 가구와 트로피의 초안 (M10i S1, DRAFTS): 조개 풍경, 물고기 깃발, 꽃 아치, 트로피 셋의 걸음이 있다. 아직 IDS 에 없어 이 파일도 make_icons 도
굽지 않는다 (게임 폴더의 그림은 그대로다). 시안의 합성 (compose_room) 이 steps_of(이름) 과 tile(이름) 으로 불러 쓴다. M10i S2 가 이어 그린다.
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
    lift 는 그림을 통째로 올리는 px 다 (받침대 위의 금빛 의자, trophy_chair)."""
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


# ---------- 도감의 보상 ----------

GOLD = (255, 208, 88)        # 소나무의 별과 같은 금색
GOLD_LINE = (234, 168, 56)


def trophy_chair(c, m):
    """도감 가구 탭의 보상 (TrophyFurniture) 의 아이콘: 두 단의 나무 받침대 위에 금빛으로 칠한 의자. 의자의 걸음을 그대로 올려 쓴다.
    받침대는 재질 표의 호두색 나무다. 아이콘만 굽는다 (칸의 상자를 넘으므로 타일로는 쓰지 않는다)."""
    wood = furniture_spec()["materials"]["walnut"]
    plinth, grain = _c(wood["body"]), _c(wood["line"])
    lift = 15.0
    top = _base() - lift + 1.0

    def steps(p):
        p.shape(at.rect(13, top + 8.5, 87, top + 20, 3), plinth, lambda d: at.line(d, [(20, top + 14.6), (80, top + 14.6)], grain))
        p.shape(at.rect(22, top, 78, top + 10, 3), plinth)
    return (steps,) + chair(c, {"body": GOLD, "line": GOLD_LINE}, lift)


# 도감의 보상 가운데 화풍 아이콘이 있는 것 (아이템 id → 그리는 함수). make_icons 가 SPR_Icon_<id>.png 로 굽는다.
TROPHY_ICONS = {"TrophyFurniture": trophy_chair}


def trophy_steps(name):
    f = furniture_spec()
    return TROPHY_ICONS[name](f["colors"], f["materials"][f["material"]])


# ---------- 축제 가구와 트로피의 초안 (M10i S1) ----------
# 시안에 쓰는 다섯 (조개 풍경, 물고기 깃발, 꽃 아치, 트로피 둘) 과 금의자의 타일이다. 아직 IDS 에 없어 타일도 아이콘도 굽지 않는다:
# M10i S2 가 열여섯을 채우고 색을 spec 으로 옮긴 뒤 IDS 에 넣는다. 걸음은 그때 그대로 쓴다 (steps_of(이름) 이 이미 이 표를 본다).
# 위가 넓은 것 (깃발의 꼭지, 풍경의 걸이, 아치의 어깨) 은 윗칸의 꺾쇠가 들어오는 두 모서리 (CORNER) 때문에 y 14 위로 올라가지 못한다:
# 칸 안에서는 보이는 키가 74 px 까지다. 가운데 28 px 안에 드는 것 (아치의 꼭대기 꽃) 만 y 4 까지 오른다.
# tall 은 R3 의 시안 (칸보다 키 큰 그림) 에만 쓴다: 발을 그만큼 (px) 내려 그린다 (캔버스가 아래로 그만큼 길어야 한다). 0 이면 칸 안의 그림이다.

CORAL = (246, 136, 118)          # 여름과 봄의 산호 (분홍은 쓰지 않는다: 침대 이불과 문 앞 깔개의 색이다)
CORAL_LINE = (222, 104, 92)
APRICOT = (252, 196, 164)
APRICOT_LINE = (230, 156, 120)
STRING = 2.0                     # 줄의 굵기 (겉선 없는 선 하나). 가장 작은 폰에서 2 px 다
POLE = 7.0                       # 장대의 굵기 (겉선 앞). 의자의 다리와 같다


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


def string(p, pts):
    """매단 줄: 겉선 없는 가는 선 (낚싯줄과 같다). 매달린 것보다 먼저 그려 끝이 그 아래로 들어가게 한다."""
    def mask(d):
        d.line([(x * at.SS, y * at.SS) for x, y in pts], fill=255, width=int(round(STRING * at.SS)), joint="curve")
    p.shape(mask, EYE, outline=False)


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


def fish_flag(c, m, tall=0.0):
    """물고기 깃발 (여름): 왼쪽에 선 크림 장대와 둥근 꼭지, 오른쪽으로 부는 물고기 둘 (위는 크고 하늘색, 아래는 작고 산호색).
    집들이 깔개·어항·물고기 트로피의 물고기와는 장대와 옆으로 부는 바람, 열린 입의 테로 갈린다."""
    b = _base() + tall
    body, line = _c(m["body"]), _c(m["line"])
    cream = _c(c["cream"])
    x, knob = 24.5, 23.5

    def steps(p):
        _windsock(p, x + 2.5, 37.0, 54.5, 22.0, _c(c["sky"]), _c(c["sky_line"]), cream, 2.6)
        _windsock(p, x + 2.5, 64.5 + tall * 0.25, 42.0, 15.0, CORAL, CORAL_LINE, cream, 2.0)
        p.shape(at.rect(x - POLE / 2, knob, x + POLE / 2, b - 3.0, 2), body, lambda d: at.line(d, [(x - 1.4, knob + 9), (x - 1.4, b - 9.5)], line))
        p.shape(at.rect(17.5, b - 6.0, x + 7.5, b, 3), body, lambda d: at.line(d, [(21.0, b - 2.6), (x + 4.0, b - 2.6)], line))   # 받침은 장대의 앞이다
        p.shape(at.oval(x, knob, 5.5, 5.5), _c(c["butter"]))
    return (steps,)


def _shell(p, cx, top, r, color, dark):
    """매달린 조개 하나: 줄이 닿는 꼭지 (cx, top) 에서 아래로 펼쳐진 부채. 끝이 다섯 번 볼록하고 꼭지에서 골 넷이 퍼진다."""
    angles = np.radians((-58, -29, 0, 29, 58))
    rim = [(cx + r * math.sin(a), top + r * math.cos(a)) for a in angles]

    def fan(d):
        d.polygon([(x * at.SS, y * at.SS) for x, y in [(cx - 2.4, top), (cx + 2.4, top)] + rim[::-1]], fill=255)
        for x, y in rim:
            d.ellipse(at.S(x - r * 0.27, y - r * 0.27, x + r * 0.27, y + r * 0.27), fill=255)

    def ribs(d):
        for a in np.radians((-43.5, -14.5, 14.5, 43.5)):
            at.line(d, [(cx + r * 0.30 * math.sin(a), top + r * 0.30 * math.cos(a)), (cx + r * 1.02 * math.sin(a), top + r * 1.02 * math.cos(a))], dark, 1.5)
    p.shape(fan, color, ribs)


def shell_chime(c, m, tall=0.0):
    """조개 풍경 (여름): 작은 받침에서 올라와 위에서 오른쪽으로 굽은 크림 걸이. 거기서 조개 셋이 길이를 달리해 늘어지고 가운데 줄 끝에 하늘색 유리 방울.
    깃발과는 굽은 걸이와 아래로 늘어진 작은 것들로 갈린다. 줄은 겉선 없는 선이다."""
    b = _base() + tall
    body, line = _c(m["body"]), _c(m["line"])
    x, top, width = 25.0, 20.5, 6.0
    arm = ([(x, b - 3.0), (x, 45.0 + tall * 0.3)]
           + bezier((x, 45.0 + tall * 0.3), (x, top + 9.0), (x + 7.0, top), (x + 21.0, top), 18)[1:]
           + bezier((x + 21.0, top), (59.0, top), (68.0, top), (74.5, top + 5.5), 14)[1:])

    def hanger(d):
        d.line([(u * at.SS, v * at.SS) for u, v in arm], fill=255, width=int(round(width * at.SS)), joint="curve")
        u, v = arm[-1]
        d.ellipse(at.S(u - width / 2, v - width / 2, u + width / 2, v + width / 2), fill=255)

    r = 7.3
    hang = ((45.0, top, 34.5 + tall * 0.25, _c(c["cream"]), line),                         # 줄의 x, 걸이의 y, 조개의 꼭지 y, 색, 골의 색
            (59.3, top, 55.5 + tall * 0.75, APRICOT, APRICOT_LINE),
            (73.7, top + 5.0, 40.5 + tall * 0.45, _c(c["lavender"]), _c(c["lavender_dark"])))
    bead = (59.3, b - 4.6)

    def steps(p):
        for sx, y0, y1, _, _ in hang:
            string(p, [(sx, y0), (sx, y1 + 2)])
        string(p, [(bead[0], hang[1][2] + 6), bead])
        p.shape(hanger, body)
        p.shape(at.rect(17.5, b - 6.5, x + 12.5, b, 3), body, lambda d: at.line(d, [(22.0, b - 2.8), (x + 8.0, b - 2.8)], line))     # 받침은 걸이의 앞이다
        for sx, _, y1, color, dark in hang:
            _shell(p, sx, y1, r, color, dark)
        p.shape(at.oval(bead[0], bead[1], 3.3, 3.9), _c(c["sky"]), lambda d: at.dot(d, bead[0] - 0.9, bead[1] - 1.2, 1.0, _c(c["water_line"])))
    return (steps,)


def _bloom(p, cx, cy, r, color, heart):
    """꽃 한 송이: 꽃잎 다섯이 한 덩어리 (겉선 하나) 이고 가운데에 다른 색의 점."""
    def petals(d):
        for i in range(5):
            a = math.radians(-90 + i * 72)
            x, y = cx + r * 0.50 * math.cos(a), cy + r * 0.50 * math.sin(a)
            d.ellipse(at.S(x - r * 0.56, y - r * 0.56, x + r * 0.56, y + r * 0.56), fill=255)
    p.shape(petals, color, lambda d: at.dot(d, cx, cy, r * 0.34, heart))


ARCH = (50.0, 50.0, 29.0, 10.0)  # 꽃 아치: 가로 가운데, 둥근 윗부분의 가운데 y, 바깥 반지름, 띠의 폭


def flower_arch(c, m, tall=0.0):
    """꽃 아치 (봄): 크림 칠의 ∩ 꼴 띠에 연두 덩굴이 감기고 꽃 다섯이 핀다. 가운데가 바닥까지 뚫려 마루가 보인다 (그런 가구는 이것뿐이다).
    꼭대기의 큰 산호 꽃만 칸의 위까지 오르고 어깨는 y 14 아래다. 그림자는 두 발밑에 따로 깐다 (shadows_of)."""
    b = _base() + tall
    body = _c(m["body"])
    cream, butter = _c(c["cream"]), _c(c["butter"])
    cx, cy, R, band = ARCH
    r, mid = R - band, R - band / 2

    def arch(d):
        d.ellipse(at.S(cx - R, cy - R, cx + R, cy + R), fill=255)
        d.rectangle(at.S(cx - R, cy, cx + R, b), fill=255)
        d.ellipse(at.S(cx - r, cy - r, cx + r, cy + r), fill=0)
        d.rectangle(at.S(cx - r, cy, cx + r, b + 10), fill=0)

    def vine(d):
        pts = [(cx - mid + 1.8 * math.sin(i * 1.5), y) for i, y in enumerate(np.linspace(b - 2, cy, 9 + int(tall / 8)))]   # 왼쪽 다리를 오른다
        for i, a in enumerate(np.linspace(math.pi, 2 * math.pi, 22)[1:-1]):                                                  # 둥근 윗부분
            k = mid + 1.8 * math.sin(i * 1.5 + 2.0)
            pts.append((cx + k * math.cos(a), cy + k * math.sin(a)))
        pts += [(cx + mid + 1.8 * math.sin(i * 1.5 + 0.8), y) for i, y in enumerate(np.linspace(cy, b - 2, 9 + int(tall / 8)))]
        at.line(d, pts, LEAF_DARK, 2.2)

    def on_arc(deg, k):
        a = math.radians(deg)
        return cx + k * math.cos(a), cy + k * math.sin(a)

    def leaf(p, at_xy, to_xy, width=6.6):
        p.shape(at.poly(*mhleaf(*at_xy, *to_xy, width)), LEAF)

    def steps(p):
        p.shape(arch, body, vine)
        for deg, turn, out in ((243, 9, 1), (297, -9, 1), (196, -10, -1), (344, 10, -1)):   # 둥근 윗부분의 잎: 꼭대기 꽃의 양옆은 바깥으로, 어깨 아래는 안으로
            leaf(p, on_arc(deg, mid - out * 1.5), on_arc(deg + turn, mid + out * 8.0))
        for x, y, s in ((cx - mid, 60.0 + tall * 0.4, 1), (cx + mid, 79.0 + tall, -1)):      # 다리의 잎: 안쪽으로
            leaf(p, (x, y), (x + s * 8.5, y - 6.5))
        _bloom(p, cx - mid, 72.5 + tall * 0.8, 5.5, butter, CORAL)
        _bloom(p, cx + mid, 63.0 + tall * 0.4, 5.5, CORAL, butter)
        _bloom(p, *on_arc(217, mid + 0.5), 6.0, cream, butter)
        _bloom(p, *on_arc(323, mid + 0.5), 6.0, butter, CORAL)
        _bloom(p, cx, cy - R + 0.5, 7.6, CORAL, butter)
    return (steps,)


# 트로피 (도감의 보상 여덟): 호두색 나무의 두 단 받침 위에 분류의 문양. 좌표는 금의자 아이콘 (trophy_chair) 의 것 그대로다: 받침이 x 13–87 이라
# 칸의 상자를 넘으므로 타일은 TROPHY_ZOOM 으로 줄여 굽고 (tile_view. 겉선은 줄지 않는다), 아이콘은 다른 가구처럼 걸음의 범위를 112² 에 맞춘다.
# 틀 (Q2 의 시안): plaque 금빛 문양과 받침 윗단의 분류색 명판, plain 금빛 문양뿐 (M10h 의 금의자 아이콘 그대로), color 제 색의 문양과 금빛 윗단.
TROPHY_LIFT = 15.0
TROPHY_FRAMES = ("plaque", "plain", "color")
TROPHY_FRAME = "plaque"
PLATES = {"TrophyFish": "sky", "TrophyPets": "lavender", "TrophyFurniture": "mint"}   # 분류의 색 (spec 의 colors)
PLATE = (32.0, 68.0, 1.3, 8.7)   # 명판: x0, x1, 받침 윗단의 윗변에서 y0, y1


def _plinth(frame, plate):
    wood = furniture_spec()["materials"]["walnut"]
    plinth, grain = _c(wood["body"]), _c(wood["line"])
    top = _base() - TROPHY_LIFT + 1.0

    def name_plate(d):
        if frame == "plaque":
            x0, x1, y0, y1 = PLATE
            d.rounded_rectangle(at.S(x0, top + y0, x1, top + y1), radius=2.4 * at.SS, fill=grain)
            d.rounded_rectangle(at.S(x0 + 1.3, top + y0 + 1.3, x1 - 1.3, top + y1 - 1.3), radius=1.5 * at.SS, fill=plate)

    def steps(p):
        p.shape(at.rect(13, top + 8.5, 87, top + 20, 3), plinth, lambda d: at.line(d, [(20, top + 14.6), (80, top + 14.6)], grain))
        if frame == "color":
            p.shape(at.rect(22, top, 78, top + 10, 3), GOLD, lambda d: at.line(d, [(28, top + 4.6), (72, top + 4.6)], GOLD_LINE))
        else:
            p.shape(at.rect(22, top, 78, top + 10, 3), plinth, name_plate)
    return steps


def _leaping_fish(body, line, belly=None):
    """뛰어오른 물고기: 머리를 왼쪽 위로 든 U 꼴의 몸이 배로 받침에 닿고, 오른쪽에서 꼬리가 위로 서서 둘로 갈라진다.
    등지느러미는 두지 않는다: U 의 안쪽에 솟은 세모는 벌린 부리로 읽혔다 (S1)."""
    n = 30
    path = bezier((28.5, 36.0), (27.0, 69.5), (67.5, 67.0), (65.5, 33.0), n)

    def half(t):
        if t < 0.28:
            return 10.8 * min(1.0, (t / 0.12) ** 0.5)
        return 10.8 - 6.2 * ((t - 0.28) / 0.72) ** 1.15
    halves = [half(i / (n - 1)) for i in range(n)]
    back, under = ribbon(path, halves)                                                  # 등 (U 의 안쪽), 배 (바깥쪽)
    tx, ty = path[-1]
    tail = [(tx + 4.4, ty - 1.0), (tx + 15.0, 12.5), (tx + 1.2, 22.5), (tx - 13.0, 9.5), (tx - 4.4, ty - 0.5)]

    def marks(d):
        if belly:
            fill_poly(d, [(x + (ux - x) * 0.30, y + (uy - y) * 0.30) for (x, y), (ux, uy) in zip(path[:26], under[:26])] + under[25::-1], belly)
        ex, ey = path[4]
        at.dot(d, ex + 2.6, ey - 1.0, 2.0, EYE)
        at.line(d, curve(back[8], (path[8][0] - 2.5, path[8][1] + 2.0), (under[8][0] + 3.0, under[8][1] - 3.0), 10), line, 1.9)   # 아가미
        at.line(d, [(tx + 0.4, ty + 2.0), (tx + 1.0, 26.0)], line, 1.7)
        fx, fy = path[13]
        fill_poly(d, mhleaf(fx - 1.0, fy + 1.0, fx + 8.5, fy + 5.5, 5.6), line)                    # 가슴지느러미
    return lambda p: p.shape(at.poly(*(back + tail[::-1] + under[::-1])), body, marks)


def _paw_print(body, line):
    """발바닥: 넓은 볼록살 위에 둥근 돌기 넷. 여덟 가운데 가장 넓고 위의 윤곽이 네 번 볼록하다."""
    foot = _base() - TROPHY_LIFT
    toes = ((27.0, 38.5, 7.4), (41.0, 24.0, 8.0), (59.0, 24.0, 8.0), (73.0, 38.5, 7.4))

    def pad(d):
        d.ellipse(at.S(31.0, foot - 33.5, 69.0, foot), fill=255)
        d.ellipse(at.S(29.0, foot - 22.5, 52.0, foot), fill=255)
        d.ellipse(at.S(48.0, foot - 22.5, 71.0, foot), fill=255)

    def steps(p):
        for x, y, r in toes:
            p.shape(at.oval(x, y, r, r * 1.12), body)
        p.shape(pad, body, lambda d: at.line(d, curve((41.0, foot - 8.0), (50.0, foot - 4.0), (59.0, foot - 8.0), 10), line, 1.9))
    return steps


def trophy(name, c, m, frame=None):
    """트로피 하나의 걸음 (받침과 문양). frame 을 주지 않으면 TROPHY_FRAME 이다."""
    frame = frame or TROPHY_FRAME
    gold = {"body": GOLD, "line": GOLD_LINE}
    plinth = _plinth(frame, _c(c[PLATES[name]]))
    if name == "TrophyFurniture":
        return (plinth,) + chair(c, m if frame == "color" else gold, TROPHY_LIFT)
    if name == "TrophyFish":
        fish = _leaping_fish(_c(c["sky"]), _c(c["sky_line"]), _c(c["cream"])) if frame == "color" else _leaping_fish(GOLD, GOLD_LINE)
        return (plinth, fish)
    if name == "TrophyPets":
        return (plinth, _paw_print(_c(c["lavender"]), _c(c["lavender_dark"])) if frame == "color" else _paw_print(GOLD, GOLD_LINE))
    raise KeyError(name)


def trophy_view(zoom):
    """트로피의 걸음 (받침 x 13–87) 을 zoom 배로 줄여 칸에 놓는 view: 가로 가운데를 맞추고 받침의 아랫변을 다른 가구의 발 (y 88 의 겉선) 에 둔다."""
    return zoom, CELL / 2 - zoom * 50, _base() - zoom * (_base() - TROPHY_LIFT + 21.0)


# 금의자의 등받이 어깨가 위쪽 모서리 (CORNER) 에 걸리지 않는 가장 큰 값이다 (0.01 씩 올려 쟀다): 0.84 부터 모서리를 넘고 0.86 부터 상자의 폭도 넘는다.
# 이 값에서 셋은 70 × 70–79 px 다 (설계가 어림한 72 × 83 은 모서리의 규칙에 걸린다).
TROPHY_ZOOM = 0.83

DRAFTS = {"ShellChime": shell_chime, "FishFlag": fish_flag, "FlowerArch": flower_arch,
          "TrophyFish": lambda c, m, **k: trophy("TrophyFish", c, m, **k), "TrophyPets": lambda c, m, **k: trophy("TrophyPets", c, m, **k),
          "TrophyFurniture": lambda c, m, **k: trophy("TrophyFurniture", c, m, **k)}


def tile_view(name):
    """그 가구의 걸음을 타일에 놓는 view (없으면 None: 걸음의 좌표가 곧 타일의 좌표다)."""
    return trophy_view(TROPHY_ZOOM) if name.startswith("Trophy") else None


def shadows_of(name, tall=0.0):
    """그림자의 자리를 따로 적은 가구의 그림자들 (shadow_of 의 꼴). 없으면 None: 걸음이 차지한 폭의 발밑에 하나를 깐다."""
    ow, b = mv.load_spec()["village"].get("outline_px", 3.5), _base() + tall
    foot = lambda x0, x1: shadow_of((x0, 0, x1, b), ow)[:3] + (shadow_of((x0, 0, x1, _base()), ow)[3],)
    if name == "FlowerArch":                                                 # 두 발밑에 따로
        cx, _, R, band = ARCH
        return [foot(cx - R, cx - R + band), foot(cx + R - band, cx + R)]
    if name == "ShellChime":                                                 # 받침 밑에만 (조개는 공중에 있다)
        return [foot(17.5, 37.5)]
    if name == "FishFlag":
        return [foot(17.5, 32.0)]
    return None


WELCOME = {"fish": welcome_fish, "fish_stitch": welcome_fish_stitch, "fish_hem": welcome_fish_hem, "fish_fringe": welcome_fish_fringe,
           "yarn": welcome_yarn, "flower": welcome_flower}

# 게임의 가구 id → (그리는 함수, 깔린 것인가). 차례는 가구 표 (PlaceholderDecor) 와 같다. WelcomeRug 는 spec 의 welcome 이 고른 모양이다.
STANDING = {"Chair": chair, "Table": table, "PlantPot": plant_pot, "CatnipPillow": catnip_pillow, "FishTank": fish_tank,
            "PumpkinLamp": pumpkin_lamp, "PineTree": pine_tree}
FLAT = ("Rug", "WelcomeRug")
IDS = ("Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree", "WelcomeRug")
TILE_PREFIX = "SPR_Tile_Furniture"


def steps_of(name, material=None, welcome=None, rug=None):
    """그 가구를 그리는 걸음. material·welcome·rug 를 주지 않으면 spec 이 고른 것이다. 좌표는 100² 캔버스의 게임 px."""
    f = furniture_spec()
    c, m = f["colors"], f["materials"][material or f["material"]]
    if name == "WelcomeRug":
        return WELCOME[welcome or f["welcome"]](c, m)
    if name == "Rug":
        return RUGS[rug or f["rug"]](c, m)
    return (STANDING.get(name) or DRAFTS[name])(c, m)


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


def tile(name, material=None, welcome=None, shadow=True, rug=None):
    """칸에 놓이는 타일 100² (RGBA). 선 가구는 발밑에 옅은 그림자 타원 하나를 깐다 (겉선 없음, 반투명).
    발이 둘로 갈린 것과 한쪽으로 뻗은 것은 그림자의 자리를 따로 적는다 (shadows_of). 받침이 상자보다 넓은 트로피는 줄여 놓는다 (tile_view)."""
    view = tile_view(name)
    p = paint(steps_of(name, material, welcome, rug), view=view)
    arr = p.finish()
    if name in FLAT or not shadow:
        return arr
    return shadowed(arr, shadows_of(name) or [shadow_of(placed(p.extent, view), p.ow)], p.line)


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
    if "WelcomeRug" in report:
        report["WelcomeRug"]["fish"] = check_against_fish(problems)
    if problems:
        raise ValueError("가구의 그림이 규칙을 어긴다:\n  " + "\n  ".join(problems))
    return report


def pieces(material=None, welcome=None, rug=None):
    """{이름: RGBA 타일}. material·welcome·rug 를 주지 않으면 spec 이 고른 것이다."""
    return {TILE_PREFIX + name: tile(name, material, welcome, rug=rug) for name in IDS}


def build(out_dir, material=None, welcome=None, rug=None):
    f = furniture_spec()
    tiles = pieces(material, welcome, rug)
    chosen = (material or f["material"]) == f["material"] and (welcome or f["welcome"]) == f["welcome"] and (rug or f["rug"]) == f["rug"]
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
