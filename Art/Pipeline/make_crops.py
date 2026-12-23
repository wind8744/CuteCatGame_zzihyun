"""밭의 작물 (M10f, CatVillage decisions §9 197): 여섯 가지 × 네 단계를 코드로 그린다 → 게임 크기 PNG (1 칸 = 100 px, 게임이 1 배로 놓는다).

문법은 아이콘 (make_icons) 과 공방의 설비 (make_atelier.Painter) 와 같다: 납작한 색, 도형마다 굵은 겉선, 가는 안쪽 선. 색은 가방의 수확물 아이콘의 색이다.
그림은 타일 한 칸 (100²) 이고 축은 칸의 가운데다. 어느 단계든 뿌리 자리 (CX, GROUND) 에 같은 흙 둔덕을 앞에 깔아, 단계가 올라도 자리가 튀지 않는다.
보이는 것은 BOX 안에 든다: 이웃 칸과 대상 꺾쇠 (칸의 모서리에서 안쪽으로 6 px 까지) 에 닿지 않는다. 키는 고양이 (70 px) 보다 작다. 벗어나면 멈춘다.
단계는 색이 아니라 모양으로 갈린다: 씨앗은 흙 위의 알, 새싹은 잎 두세 장, 자라는 중은 그 식물의 잎, 다 자란 것에만 수확물이 크게 있다.

  python make_crops.py --out DIR                    # 추천안 (half) 24장
  python make_crops.py --out DIR --variant natural  # 시안: 실물에 가까운 포기 (다 자란 여섯과 캣닙·당근의 네 단계만)
  python make_crops.py --out DIR --variant toy      # 시안: 수확물이 크게 올라앉은 장난감 (위와 같은 장수)

게임 폴더에 실수로 쓰지 않게 --out 을 꼭 준다. 같은 코드면 같은 바이트 (postprocess.save_png).
"""
import argparse
import math
import os
import sys

import numpy as np

import make_atelier as at
import make_icons as mi
import postprocess as pp

CELL = 100            # 칸의 한 변 (게임 px)
CX, GROUND = 50, 80   # 뿌리 자리: 칸의 가로 가운데, 위에서 잰 줄
OUTLINE = 2.2         # 겉선 (땅에 놓는 다른 그림은 2.0, 고양이는 놓인 크기에서 약 1.7)
VEIN = 1.3            # 안쪽 선
BOX = (8, 14, 92, 88)  # 보이는 px 가 들어야 하는 자리 (왼쪽, 위, 오른쪽, 아래)
MAX_HEIGHT = 69       # 보이는 키의 한계 (고양이 70 px 보다 작다)

SOIL = (106, 72, 52)        # 둔덕: 마른 흙과 젖은 흙의 고랑 사이의 짙기라 둘 다에 묻히지 않고 젖음을 속이지 않는다
SOIL_LIGHT = (134, 94, 68)
LEAF, LEAF_DARK, LEAF_LIGHT = mi.LEAF, mi.LEAF_DARK, mi.LEAF_LIGHT
LEAF_VEIN = (74, 142, 74)   # 짙은 잎 위의 잎맥
STAKE = at.WOOD
VINE = (112, 184, 100)      # 호박과 토마토의 잎: 나머지보다 한 톤 짙어 열매가 떠 보인다
UNRIPE = (176, 214, 120)
UNRIPE_LINE = (128, 178, 84)

CROPS = ("Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage")
STAGES = ("Seed", "Sprout", "Growing", "Mature")


# ---------- 조각 ----------

def shape(p, mask, fill, detail=None):
    """땅에 심긴 도형: 땅 줄 아래는 흙 속이라 그리지 않는다 (잘린 자리는 둔덕이 덮는다)."""
    def rooted(d):
        mask(d)
        d.rectangle(at.S(0, GROUND + 1, CELL, CELL), fill=0)
    p.shape(rooted, fill, detail)


def mound(p, half=20):
    """뿌리 자리의 흙 둔덕 (겉선 없음). 모든 단계에 같은 자리로 놓인다: 심긴 것은 맨 앞에, 얹힌 것 (호박) 은 맨 뒤에."""
    lumps = at.both(at.oval(CX, GROUND + 1, half, 4.6), at.oval(CX - half * 0.5, GROUND - 1, half * 0.36, 4),
                    at.oval(CX + half * 0.45, GROUND - 0.6, half * 0.4, 4), at.oval(CX, GROUND - 1.4, half * 0.34, 4))

    def crumbs(d):
        for x, y in ((-0.55, 0.6), (0.08, 2.4), (0.6, 0.4)):
            at.line(d, [(CX + x * half - 2, GROUND + y), (CX + x * half + 2, GROUND + y)], SOIL_LIGHT, 1.4)
    p.shape(lumps, SOIL, crumbs, outline=False)


def blade(p, x0, y0, x1, y1, width, color=LEAF, vein=LEAF_DARK):
    """통통한 잎 한 장과 잎맥."""
    shape(p, at.poly(*mi.leaf_points(x0, y0, x1, y1, width)), color,
          lambda d: at.line(d, [(x0, y0), (x0 + (x1 - x0) * 0.68, y0 + (y1 - y0) * 0.68)], vein, VEIN))


def pair(p, y, dx, dy, width, color=LEAF, vein=LEAF_DARK, x=CX):
    """줄기의 (x, y) 에서 마주난 잎 둘."""
    for s in (-1, 1):
        blade(p, x, y, x + s * dx, y - dy, width, color, vein)


def stalk(p, x0, y0, x1, y1, width=3.4, color=LEAF_DARK):
    shape(p, at.stick(x0, y0, x1, y1, width), color)


def frond(p, x0, y0, x1, y1, size, color=LEAF):
    """당근의 깃털 잎: 줄기 하나에 작은 잎이 마주 붙고 끝에 하나. 한 덩이의 실루엣이다."""
    dx, dy = x1 - x0, y1 - y0
    n = math.hypot(dx, dy)
    ux, uy, vx, vy = dx / n, dy / n, -dy / n, dx / n
    parts = [at.stick(x0, y0, x1, y1, 2.6)]
    for t, k in ((0.42, 0.85), (0.66, 1.0), (0.88, 0.8)):
        bx, by = x0 + dx * t, y0 + dy * t
        for s in (-1, 1):
            reach = size * 1.35 * k
            parts.append(at.poly(*mi.leaf_points(bx - ux * size * 0.3, by - uy * size * 0.3,
                                                 bx + s * vx * reach + ux * size * 0.7, by + s * vy * reach + uy * size * 0.7, size * 0.95 * k)))
    parts.append(at.poly(*mi.leaf_points(x0 + dx * 0.8, y0 + dy * 0.8, x1 + ux * size * 0.7, y1 + uy * size * 0.7, size)))
    shape(p, at.both(*parts), color, lambda d: at.line(d, [(x0, y0), (x1, y1)], LEAF_DARK, VEIN))


def broad(p, cx, cy, r, deg=0, color=LEAF, vein=LEAF_DARK, squash=0.86):
    """호박의 넓은 잎: 다섯 갈래로 얕게 팬 둥근 잎. 밑동이 아래, deg 로 기운다."""
    pts = [(x, cy + (y - cy) * squash) for x, y in mi.ring(cx, cy, [r, r * 0.8] * 5)]
    pts = mi.turned(pts, cx, cy, deg - 90)
    base = mi.turned([(cx, cy + r * 0.7)], cx, cy, deg)[0]

    def veins(d):
        for a in (-48, 0, 48):
            tip = mi.turned([(cx, cy - r * 0.6)], cx, cy, deg + a)[0]
            at.line(d, [base, tip], vein, VEIN)
    shape(p, at.poly(*pts), color, veins)


def spike(p, cx, y, k=1.0):
    """캣닙의 꽃이삭: 아이콘과 같은 세 마디. (cx, y) 가 맨 아래."""
    def buds(d):
        for x, h in ((-3, 5), (3.4, 8), (-1.2, 14), (1.8, 20)):
            at.dot(d, cx + x * k, y - h * k, 1.5 * k ** 0.5, mi.LAVENDER_DARK)
    shape(p, at.both(at.oval(cx, y - 6 * k, 8 * k, 6.4 * k), at.oval(cx, y - 14 * k, 6.6 * k, 6 * k),
                     at.oval(cx, y - 21 * k, 4.8 * k, 4.8 * k)), mi.LAVENDER, buds)


def carrot_crown(p, top, half, deep=GROUND + 3):
    """흙 위로 올라온 당근의 어깨 (아래는 둔덕이 가린다)."""
    def marks(d):
        h = deep - top
        for x0, x1, t in ((-0.8, -0.2, 0.32), (0.14, 0.7, 0.5), (-0.56, -0.1, 0.68)):
            at.line(d, [(CX + x0 * half, top + h * t), (CX + x1 * half, top + h * t + 0.6)], mi.CARROT_LINE, 1.7)
    shape(p, at.both(at.oval(CX, top + half * 0.7, half, half * 0.7),
                     at.poly((CX - half, top + half * 0.7), (CX + half, top + half * 0.7), (CX + half * 0.4, deep), (CX - half * 0.4, deep))),
          mi.CARROT, marks)


def tomato_fruit(p, cx, cy, r, ripe=True):
    body, groove = (mi.TOMATO, mi.TOMATO_DARK) if ripe else (UNRIPE, UNRIPE_LINE)

    def ribs(d):
        at.line(d, mi.curve((cx + r * 0.2, cy - r * 0.7), (cx + r * 0.66, cy - r * 0.2), (cx + r * 0.52, cy + r * 0.5)), groove, VEIN)
    shape(p, at.poly(*mi.tomato_body(cx, cy, r, r * 0.9)), body, ribs)
    if ripe:
        # 작은 열매의 꼭지는 겉선을 두르면 검은 점이 된다: 겉선 없이 밝은 별만 얹는다 (붉은색이 안 보여도 밝기로 갈린다)
        p.shape(mi.calyx(cx, cy - r * 0.72, r * 0.62, r * 0.34, 4), LEAF, outline=False)


def pumpkin_body(p, cx, base, half, high, ripe=True):
    """골 진 세 덩이와 꼭지 (아이콘의 호박)."""
    fill, rib = (mi.PUMPKIN, mi.PUMPKIN_LINE) if ripe else (UNRIPE, UNRIPE_LINE)
    cy = base - high / 2
    for s in (-1, 1):
        x = cx + s * half * 0.55
        shape(p, at.oval(x, cy + high * 0.03, half * 0.47, high * 0.46), fill,
              lambda d, s=s, x=x: at.line(d, mi.curve((x + s * 1, cy - high * 0.32), (x + s * half * 0.3, cy), (x + s * 1, cy + high * 0.34)), rib, VEIN + 0.2))
    shape(p, at.oval(cx, cy, half * 0.46, high * 0.5), fill,
          lambda d: [at.line(d, mi.curve((cx + s * half * 0.14, cy - high * 0.4), (cx + s * half * 0.27, cy), (cx + s * half * 0.14, cy + high * 0.4)), rib, VEIN) for s in (-1, 1)])
    t = cy - high * 0.46
    k = max(0.55, half / 32)
    shape(p, at.poly((cx - 4 * k, t + 3 * k), (cx - 3 * k, t - 8 * k), (cx + 5 * k, t - 10 * k), (cx + 4 * k, t + 3 * k)), LEAF_DARK)


def radish_body(p, cy, rx, ry):
    def marks(d):
        at.line(d, [(CX + rx * 0.45, cy - ry * 0.4), (CX + rx * 0.75, cy - ry * 0.3)], mi.RADISH_LINE, 1.6)
        at.line(d, [(CX - rx * 0.72, cy + ry * 0.05), (CX - rx * 0.42, cy + ry * 0.14)], mi.RADISH_LINE, 1.6)
    shape(p, at.oval(CX, cy, rx, ry), mi.RADISH, marks)


def cabbage_head(p, cy, rx, ry):
    """옅은 통과 왼쪽을 덮은 잎 (아이콘의 양배추)."""
    shape(p, at.oval(CX, cy, rx, ry), LEAF_LIGHT,
          lambda d: at.line(d, mi.curve((CX + rx * 0.68, cy - ry * 0.5), (CX + rx * 0.9, cy), (CX + rx * 0.68, cy + ry * 0.55)), LEAF, VEIN + 0.3))
    k = rx / 41

    def wrap(d):
        at.oval(CX, cy, rx, ry)(d)
        d.ellipse(at.S(CX - 80 * k - 200, cy - 52 * k - 200, CX + 20 * k + 200, cy + 76 * k + 200), outline=0, width=200 * at.SS)

    def veins(d):
        at.line(d, mi.curve((CX - 4 * k, cy - 30 * k), (CX - 18 * k, cy - 4 * k), (CX - 10 * k, cy + 32 * k)), LEAF, VEIN + 0.4)
        at.line(d, [(CX - 13 * k, cy - 8 * k), (CX - 26 * k, cy - 16 * k)], LEAF, VEIN + 0.2)
        at.line(d, [(CX - 13 * k, cy + 10 * k), (CX - 28 * k, cy + 6 * k)], LEAF, VEIN + 0.2)
    shape(p, wrap, LEAF_LIGHT, veins)


def ruffle(p, cx, cy, r, deg=0, color=LEAF, vein=LEAF_DARK, wide=1.0):
    """양배추의 겉잎: 가장자리가 물결치는 둥근 잎. (cx, cy) 가 밑동이고 deg 쪽으로 뻗는다 (0 = 위)."""
    mid = (cx, cy - r)
    pts = [(cx + (x - cx) * wide, y) for x, y in mi.ring(mid[0], mid[1], [r, r * 0.9] * 7)]
    pts = mi.turned(pts, cx, cy, deg)

    def veins(d):
        at.line(d, mi.turned([(cx, cy), (cx, cy - r * 1.6)], cx, cy, deg), vein, VEIN + 0.4)
        for s in (-1, 1):
            at.line(d, mi.turned([(cx, cy - r * 0.7), (cx + s * r * 0.5 * wide, cy - r * 1.2)], cx, cy, deg), vein, VEIN)
    shape(p, at.poly(*pts), color, veins)


SEEDS = {
    # 작물 → (알의 색, 무늬 색, 알의 자리와 기울기, 알의 반지름 둘). 모양·크기·수가 다 다르다
    "Catnip": ((214, 190, 226), None, ((-12, -1, 0), (-4, -4, 0), (3, 1, 0), (11, -3, 0)), (3.1, 2.9)),
    "Carrot": ((240, 196, 134), (190, 134, 74), ((-11, 0, -35), (0, -3, 20), (11, 1, -20)), (5.4, 2.7)),
    "Pumpkin": ((255, 244, 214), (222, 196, 146), ((-14, 0, -62), (0, -3, 78), (14, 0, 58)), (3.9, 6.2)),
    "Tomato": ((250, 214, 120), (206, 150, 62), ((-11, 1, 0), (0, -4, 0), (11, 1, 0)), (4.4, 4.2)),
    "Radish": ((240, 156, 156), None, ((-9, 1, 0), (1, -3, 0), (10, 2, 0)), (4.0, 3.8)),
    "Cabbage": ((186, 218, 140), None, ((-13, -1, 0), (-5, -5, 0), (4, 1, 0), (12, -3, 0)), (3.8, 3.7)),
}


def seeds(p, crop):
    """갈아 엎은 자리에 놓인 씨앗 알."""
    color, mark, spots, (rx, ry) = SEEDS[crop]
    mound(p, 23)
    for dx, dy, deg in spots:
        cx, cy = CX + dx, GROUND - 3 + dy
        body = mi.egg_points(cx, cy, rx, ry, deg) if crop == "Pumpkin" else mi.turned(mi.oval_points(cx, cy, rx, ry), cx, cy, deg)

        def lines(d, cx=cx, cy=cy, deg=deg):
            if crop == "Carrot":
                at.line(d, mi.turned([(cx - rx * 0.6, cy), (cx + rx * 0.6, cy)], cx, cy, deg), mark, 1.2)
            elif crop == "Pumpkin":
                at.line(d, mi.turned([(cx, cy - ry * 0.35), (cx, cy + ry * 0.5)], cx, cy, deg), mark, 1.3)
            elif crop == "Tomato":
                at.dot(d, cx, cy, 1.4, mark)
        shape(p, at.poly(*body), color, lines if mark else None)


# ---------- 추천안 half: 그 식물의 잎 위로 수확물이 반쯤 올라온다 ----------

def half_catnip(p, stage):
    if stage == "Sprout":
        stalk(p, CX, GROUND, CX, 66)
        blade(p, CX, 72, CX, 53, 12)
        pair(p, 74, 16, 9, 11)
    elif stage == "Growing":
        stalk(p, CX, GROUND, CX, 50)
        blade(p, CX, 56, CX, 36, 12)
        pair(p, 60, 17, 12, 12.5)
        pair(p, 74, 24, 10, 14)
    else:
        for s in (-1, 1):
            stalk(p, CX + s * 3, 74, CX + s * 20, 44)
            spike(p, CX + s * 21, 46, 0.78)
        stalk(p, CX, GROUND, CX, 40)
        pair(p, 60, 19, 9, 13)
        spike(p, CX, 48, 1.12)
        pair(p, 75, 30, 11, 16)
    mound(p)


def half_carrot(p, stage):
    if stage == "Sprout":
        for s in (-1, 1):
            blade(p, CX, 78, CX + s * 13, 62, 5.5)
        frond(p, CX, 78, CX, 58, 5)
    elif stage == "Growing":
        for x, y in ((-24, 58), (24, 58), (-13, 45), (13, 45), (0, 40)):
            frond(p, CX, 78, CX + x, y, 6.2)
    else:
        for x, y in ((-19, 34), (19, 34), (0, 26)):
            frond(p, CX, 50, CX + x, y, 7.4)
        carrot_crown(p, 42, 17)
    mound(p, 18)


def half_pumpkin(p, stage):
    if stage == "Sprout":
        stalk(p, CX, GROUND, CX, 70, 3.8)
        for s in (-1, 1):
            shape(p, at.poly(*mi.turned(mi.oval_points(CX + s * 10, 65, 10, 6.6), CX + s * 10, 65, -s * 22)), VINE,
                  lambda d, s=s: at.line(d, [(CX + s * 3, 68), (CX + s * 13, 64)], LEAF_VEIN, VEIN))
    elif stage == "Growing":
        stalk(p, CX, GROUND, CX, 50, 3.6)
        broad(p, CX, 47, 15, 0, VINE, LEAF_VEIN)
        broad(p, CX - 20, 62, 15, -28, VINE, LEAF_VEIN)
        broad(p, CX + 20, 62, 15, 28, VINE, LEAF_VEIN)
    else:
        mound(p, 38)
        broad(p, CX - 23, 42, 16, -28, VINE, LEAF_VEIN)
        broad(p, CX + 23, 42, 16, 28, VINE, LEAF_VEIN)
        pumpkin_body(p, CX, GROUND + 1, 33, 42)
        return
    mound(p)


def half_tomato(p, stage):
    if stage == "Sprout":
        stalk(p, CX, GROUND, CX, 56)
        pair(p, 60, 11, 9, 7.5, VINE, LEAF_VEIN)
        pair(p, 71, 15, 3, 8, VINE, LEAF_VEIN)
    else:
        top = 19 if stage == "Mature" else 32
        shape(p, at.rect(CX - 2.6, top, CX + 2.6, GROUND + 2, 1.5), STAKE)
        if stage == "Growing":
            pair(p, 50, 18, 9, 10, VINE, LEAF_VEIN)
            pair(p, 62, 22, 5, 11, VINE, LEAF_VEIN)
            pair(p, 74, 21, 0, 11, VINE, LEAF_VEIN)
            tomato_fruit(p, CX - 9, 62, 5.5, False)
            tomato_fruit(p, CX + 10, 54, 5.5, False)
        else:
            pair(p, 36, 19, 9, 11, VINE, LEAF_VEIN)
            pair(p, 50, 30, 11, 13, VINE, LEAF_VEIN)
            pair(p, 72, 30, 6, 13, VINE, LEAF_VEIN)
            tomato_fruit(p, CX + 15, 46, 12)
            tomato_fruit(p, CX - 15, 52, 12)
            tomato_fruit(p, CX + 7, 68, 12.5)
    mound(p)


def half_radish(p, stage):
    if stage == "Sprout":
        stalk(p, CX, GROUND, CX, 70, 3.4, mi.RADISH)
        for s in (-1, 1):
            shape(p, at.poly(*mi.heart_points(CX, 70, 15, s * 50)), LEAF)
    elif stage == "Growing":
        for x, y, w in ((-24, 58, 15), (24, 58, 15), (-13, 42, 16), (13, 42, 16)):
            blade(p, CX, 79, CX + x, y, w, vein=mi.RADISH)
    else:
        for x, y, w in ((-24, 32, 15), (24, 32, 15), (0, 21, 17)):
            blade(p, CX, 56, CX + x, y, w)
        radish_body(p, 65, 23, 19)
    mound(p, 22)


def half_cabbage(p, stage):
    if stage == "Sprout":
        for deg in (-50, 50):
            ruffle(p, CX, 76, 10, deg, LEAF_LIGHT, LEAF)
    elif stage == "Growing":
        # 속이 차기 전: 벌어진 잎 다섯. 둥근 통 (다 자람) 과 실루엣이 다르다
        for deg, r in ((0, 18), (-26, 17.5), (26, 17.5), (-58, 16.5), (58, 16.5)):
            ruffle(p, CX, 77, r, deg, wide=0.62)
    else:
        mound(p, 36)
        for deg in (-63, 63, -30, 30):
            ruffle(p, CX, 71, 18, deg)
        cabbage_head(p, 54, 24, 24)
    mound(p, 22)


HALF = {"Catnip": half_catnip, "Carrot": half_carrot, "Pumpkin": half_pumpkin, "Tomato": half_tomato,
        "Radish": half_radish, "Cabbage": half_cabbage}


# ---------- 시안 natural: 실물에 가까운 포기. 잎이 주인이고 수확물은 잎 사이로 보인다 ----------

def natural_catnip(p, stage):
    if stage == "Sprout":
        stalk(p, CX, GROUND, CX, 64, 2.4)
        pair(p, 74, 12, 5, 8)
        pair(p, 66, 9, 8, 7)
    else:
        tall = stage == "Mature"
        lean = ((-24, 42), (24, 42), (-12, 33), (12, 33), (0, 29)) if tall else ((-18, 56), (18, 56), (0, 46))
        for x, y in lean:
            stalk(p, CX + x * 0.2, 78, CX + x, y, 2.4)
            for t in (0.35, 0.62, 0.86):
                lx, ly = CX + x * (0.2 + 0.8 * t), 78 + (y - 78) * t
                pair(p, ly, 10 - 3 * t, 4, 7, x=lx)
            if tall:
                spike(p, CX + x, y + 4, 0.52)
    mound(p, 18)


def natural_carrot(p, stage):
    if stage == "Sprout":
        for s in (-1, 1):
            blade(p, CX, 79, CX + s * 9, 63, 4.5)
        blade(p, CX, 79, CX, 60, 4.5)
    elif stage == "Growing":
        for x, y in ((-22, 60), (22, 60), (-10, 48), (10, 48)):
            frond(p, CX, 78, CX + x, y, 5)
    else:
        for x, y in ((-31, 52), (31, 52), (-24, 36), (24, 36), (-10, 26), (10, 26)):
            frond(p, CX, 74, CX + x, y, 6.2)
        carrot_crown(p, 68, 13)
    mound(p, 18)


def natural_pumpkin(p, stage):
    mound(p, 30)
    shape(p, at.poly(*mi.curve((16, 70), (40, 50), (82, 66)), *mi.curve((82, 69), (40, 54), (16, 73))), LEAF_DARK)
    broad(p, 28, 44, 15, -14, VINE, LEAF_VEIN)
    broad(p, 54, 36, 16, 4, VINE, LEAF_VEIN)
    broad(p, 77, 50, 13.5, 22, VINE, LEAF_VEIN)
    broad(p, 22, 68, 12, -30, VINE, LEAF_VEIN)
    pumpkin_body(p, 55, GROUND + 1, 24, 29)


def natural_tomato(p, stage):
    shape(p, at.rect(CX - 2, 19, CX + 2, GROUND + 2, 1.5), STAKE)
    for y, dx, dy, w in ((33, 14, 5, 8), (42, 22, 7, 10), (54, 27, 5, 11), (66, 28, 1, 11), (75, 20, -1, 9)):
        pair(p, y, dx, dy, w, VINE, LEAF_VEIN)
    for x, y in ((-11, 44), (10, 38), (15, 56), (-15, 62), (3, 67)):
        tomato_fruit(p, CX + x, y, 6.4)
    mound(p, 18)


def natural_radish(p, stage):
    for x, y, w in ((-32, 54, 15), (32, 54, 15), (-22, 32, 16), (22, 32, 16), (0, 22, 17)):
        blade(p, CX, 72, CX + x, y, w, vein=mi.RADISH)
    radish_body(p, 77, 13, 11)
    mound(p, 18)


def natural_cabbage(p, stage):
    for deg, r in ((-62, 18.5), (62, 18.5), (-34, 21), (34, 21), (0, 23)):
        ruffle(p, CX, 71, r, deg)
    ruffle(p, CX, 74, 13, -52, LEAF_LIGHT, LEAF)
    ruffle(p, CX, 74, 13, 52, LEAF_LIGHT, LEAF)
    cabbage_head(p, 62, 17, 17)
    mound(p, 24)


NATURAL = {"Catnip": natural_catnip, "Carrot": natural_carrot, "Pumpkin": natural_pumpkin, "Tomato": natural_tomato,
           "Radish": natural_radish, "Cabbage": natural_cabbage}


# ---------- 시안 toy: 가방의 수확물이 그대로 흙 위에 올라앉는다 ----------

def set_icon(p, steps, height, base=GROUND + 2):
    """아이콘의 그림을 키가 height 게임 px 가 되게 줄여 뿌리 자리에 세운다."""
    x0, y0, x1, y1 = mi._paint(steps, mi.CANVAS, mi.CANVAS, mi.FOOD_OUTLINE).extent
    zoom = height / (y1 - y0)
    p.view, p.src = (zoom, CX - zoom * (x0 + x1) / 2, base - zoom * y1), (mi.CANVAS, mi.CANVAS)
    for step in steps:
        step(p)
    p.view, p.src = None, (CELL, CELL)


def toy_buds(p, k):
    """통통한 떡잎 둘 (모든 작물이 같다)."""
    stalk(p, CX, GROUND, CX, GROUND - 12 * k, 4)
    for s in (-1, 1):
        x, y = CX + s * 9 * k, GROUND - 16 * k
        shape(p, at.poly(*mi.turned(mi.oval_points(x, y, 10 * k, 7 * k), x, y, -s * 28)), LEAF)


def toy_catnip(p, stage):
    if stage == "Sprout":
        toy_buds(p, 1)
    elif stage == "Growing":
        stalk(p, CX, GROUND, CX, 60, 4.4)
        toy_buds(p, 1.3)
        shape(p, at.poly(*mi.egg_points(CX, 50, 9, 11)), LEAF_LIGHT)
    else:
        stalk(p, CX, GROUND, CX, 60, 5)
        toy_buds(p, 1.7)
        spike(p, CX, 62, 1.62)
    mound(p, 19)


def toy_carrot(p, stage):
    if stage == "Sprout":
        toy_buds(p, 1)
    else:
        big = stage == "Mature"
        half, top, leaf_len = (19, 38, 17) if big else (10, 62, 13)
        for deg in (-34, 34, 0):
            tip = mi.turned([(CX, top + 2 - leaf_len)], CX, top + 2, deg)[0]
            blade(p, CX, top + 2, tip[0], tip[1], leaf_len * 0.62)

        def marks(d):
            for x0, x1, t in ((-0.8, -0.2, 0.3), (0.2, 0.62, 0.5), (-0.42, 0.0, 0.7)):
                at.line(d, [(CX + x0 * half, top + (GROUND - top) * t), (CX + x1 * half, top + (GROUND - top) * t + 1)], mi.CARROT_LINE, 1.8)
        shape(p, at.both(at.oval(CX, top + half * 0.62, half, half * 0.62),
                         at.poly((CX - half, top + half * 0.62), (CX + half, top + half * 0.62), (CX + 4, GROUND + 2), (CX - 4, GROUND + 2))),
              mi.CARROT if big else UNRIPE, marks if big else None)
    mound(p, 17)


def toy_icon(name, height):
    def draw(p, stage):
        set_icon(p, mi.drawing(name)(), height)
        mound(p, 19)
    return draw


TOY = {"Catnip": toy_catnip, "Carrot": toy_carrot, "Pumpkin": toy_icon("Pumpkin", 52), "Tomato": toy_icon("Tomato", 58),
       "Radish": toy_icon("Radish", 60), "Cabbage": toy_icon("Cabbage", 58)}


# ---------- 굽기 ----------

VARIANTS = {"half": HALF, "natural": NATURAL, "toy": TOY}
DEFAULT = "half"
STAGED = ("Catnip", "Carrot")   # 추천안이 아닌 시안이 네 단계를 다 그린 작물


def pieces(variant):
    """그 시안이 그리는 (작물, 단계) 들."""
    return [(c, s) for c in CROPS for s in STAGES if variant == DEFAULT or c in STAGED or s == "Mature"]


def draw(variant, crop, stage):
    """한 장 → RGBA 100². 자리나 키가 규칙을 벗어나면 멈춘다."""
    p = at.Painter(CELL, CELL, OUTLINE)
    if stage == "Seed":
        seeds(p, crop)
    else:
        VARIANTS[variant][crop](p, stage)
    arr = p.finish()
    ys, xs = np.where(arr[:, :, 3] > 0)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    if box[0] < BOX[0] or box[1] < BOX[1] or box[2] > BOX[2] or box[3] > BOX[3] or box[3] - box[1] > MAX_HEIGHT:
        raise ValueError(f"{variant} {crop} {stage}: 보이는 자리 {tuple(int(v) for v in box)} 가 {BOX} (키 {MAX_HEIGHT}) 를 벗어난다")
    return arr


def file_name(crop, stage):
    return f"SPR_Tile_Crop{crop}_{stage}.png"   # 지금 타일의 스프라이트와 같은 이름 (시험이 이 이름을 본다)


def build(out_dir, variant=DEFAULT):
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for crop, stage in pieces(variant):
        path = os.path.join(out_dir, file_name(crop, stage))
        pp.save_png(draw(variant, crop, stage), path)
        made[(crop, stage)] = path
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", required=True, help="PNG 를 둘 폴더")
    ap.add_argument("--variant", choices=sorted(VARIANTS), default=DEFAULT)
    a = ap.parse_args(argv)
    made = build(a.out, a.variant)
    print(f"{len(made)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
