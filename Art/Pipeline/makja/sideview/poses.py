"""옆으로 달리기 두 장, 옆으로 밀치기, 위로 밀치기, 슬픔: 여섯 마리 × 5장과 정수리 자리 (PoseCrown.json).

python poses.py [고양이 ...]  →  이 폴더의 SPR_<고양이>_<RunSide_A|RunSide_B|ShoveSide|ShoveBack|Sad>.png
(256², 투명, 발 피벗 (128, 252), 아래 여백 4. 옆모습은 오른쪽을 본다)

뒷모습(backview/run_back.py)과 같은 붓·먹선·털 색·몸 치수를 쓴다. 얼굴은 서기 그림에서 잰 자리와 색으로 그리고,
옆모습의 머리는 같은 머리를 조금 돌린 것이다 (눈·무늬의 자리만 옮긴다. 머리 테두리와 너비는 그대로다).
RunSide_A 는 네 발을 뻗은 장면, RunSide_B 는 모은 장면이다. 같은 입력이면 같은 바이트.
numpy·scipy·pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md 의 "필요한 것". 예: ComfyUI 의 venv).
"""
import json
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "backview"))
from art_kit import Art, curve, ell  # noqa: E402
import run_back as RB  # noqa: E402  (털 색·몸 치수·팔다리 붓을 뒷모습과 함께 쓴다)

INK, OL, FLOOR, PINK = RB.INK, RB.OL, RB.FLOOR, RB.PINK
CATS, SHAPES, limb, across = RB.CATS, RB.SHAPES, RB.limb, RB.across
POSES = ("RunSide_A", "RunSide_B", "ShoveSide", "ShoveBack", "Sad")
BLACK = "#050505"
BLOB_DOME = .12     # 몸과 한 덩어리인 머리(모찌의 슬픔)의 정수리가 솟는 정도
TEAR = "#9ed7f2"

# 얼굴 (서기 그림에서 잰 값, 머리 가운데가 원점). head = 반너비·반높이 (뒷모습과 같다)
FACE = {
    "Hero": dict(head=(56, 43), earpink="#fbc5c6", rim="#f3eeee", ear_in=.66),
    "Nabi": dict(head=(64, 48), earpink="#fdbdb7", rim=None, ear_in=.70),
    "Mochi": dict(head=(61, 47), earpink="#fed0be", rim=None, ear_in=.70),
    "Kkami": dict(head=(50, 39), earpink="#ffc4c6", rim=None, ear_in=.74),
}
# 옆모습 몸 (게임 px). head = 머리 가운데, hip·chest = 엉덩이·가슴 가운데와 반지름, leg = 앞·뒷다리 굵기(위, 발), reach = 다리 뻗는 배율,
# tail = 길이 배율
SIDE = {
    "Hero": dict(head=(146, 138), hip=(90, 202, 27), chest=(132, 197, 24), leg=(11, 9.5, 14, 10.5), reach=1.0, tail=1.0),
    "Nabi": dict(head=(146, 128), hip=(88, 199, 28), chest=(131, 193, 25), leg=(11, 9.5, 14, 10.5), reach=1.05, tail=1.3),
    "Mochi": dict(head=(153, 131), hip=(98, 192, 50), chest=(128, 190, 47), leg=(14, 13, 16, 14), reach=(.66, 1.2), tail=.9),
    "Kkami": dict(head=(146, 146), hip=(94, 206, 18), chest=(134, 200, 16.5), leg=(8, 7, 9.5, 7.5), reach=.98, tail=1.12),
}


class Turn:
    """둥근 머리를 옆으로 돌렸을 때 얼굴 위의 자리 (x 만 옮긴다)와 그 자리의 너비 배율."""

    def __init__(self, r, deg):
        self.r, self.t = r, math.radians(deg)

    def x(self, x):
        if self.t == 0:
            return x
        e = .98 * self.r
        if abs(x) > e:
            s = math.copysign(e, x)
            return x + self.x(s) - s
        return self.r * math.sin(math.asin(x / self.r) + self.t)

    def k(self, x):
        if self.t == 0:
            return 1.0
        p = math.asin(max(-.98, min(.98, x / self.r)))
        return max(math.cos(p + self.t), .3) / math.cos(p)

    def pts(self, pts):
        return [(self.x(x), y) for x, y in pts]


def rot(pts, cx, cy, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]


def skull_pts(hw, hh, dome=0.0):
    """머리 테두리 (뒷모습과 같다). dome 을 주면 정수리가 그만큼 둥글게 솟는다 (귀를 접은 모찌의 윗선이 평평해 보이지 않게)."""
    if dome:
        return [(0, -hh * (1 + dome)), (hw * .46, -hh * (.90 + dome * .62)), (hw * .86, -hh * .46), (hw, hh * .18), (hw * .85, hh * .64), (hw * .45, hh * .93),
                (0, hh), (-hw * .45, hh * .93), (-hw * .85, hh * .64), (-hw, hh * .18), (-hw * .86, -hh * .46), (-hw * .46, -hh * (.90 + dome * .62))]
    return [(0, -hh), (hw * .55, -hh * .87), (hw * .92, -hh * .38), (hw, hh * .18), (hw * .85, hh * .64), (hw * .45, hh * .93),
            (0, hh), (-hw * .45, hh * .93), (-hw * .85, hh * .64), (-hw, hh * .18), (-hw * .92, -hh * .38), (-hw * .55, -hh * .87)]


def ear_pts(side, hw, hh, ear, t, lean=0.0, low=1.0, drop=(0.0, 0.0)):
    """뒷모습과 같은 귀. t 로 자리를 옮기고 lean 도만큼 기울인다 (양수면 끝이 오른쪽으로). drop 은 바깥·아래로 내리는 px."""
    eh, ew, es = ear
    eh *= low
    o = hw * es
    raw = [(.90, -hh * .30), (.91, -hh * .80), (.80, -hh * .86 - eh), (.70, -hh * .90 - eh), (.70 - .33 * ew, -hh * .96 - eh * .42), (.50 - .34 * ew, -hh * .86)]
    c0 = side * o * .62
    cx, k = t.x(c0), min(max(t.k(c0), .74), 1.16)
    pts = [(cx + (side * o * u - c0) * k, v) for u, v in raw]
    pts = [(x + side * drop[0], y + drop[1]) for x, y in rot(pts, cx, -hh * .66, lean)]
    return pts, (cx * .4, -hh * .1)


def inner_ear(pts, k):
    """귓속: 귀의 세모를 밑동 쪽으로 줄인 것."""
    tip = ((pts[2][0] + pts[3][0]) / 2, (pts[2][1] + pts[3][1]) / 2)
    base = ((pts[0][0] + pts[5][0]) / 2, (pts[0][1] + pts[5][1]) / 2)
    gx, gy = (tip[0] + 2 * base[0]) / 3, (tip[1] + 2 * base[1]) / 3
    return [(gx + (x - gx) * k, gy + (y - gy) * k) for x, y in (pts[0], pts[1], tip, pts[4], pts[5])]


def lid(mood, side, cx, cy, rx, ry):
    """눈꺼풀: 눈을 그릴 수 있는 쪽의 다각형과 눈꺼풀 선. 슬픔은 바깥 끝이 처지고, 힘줄 때는 안쪽 끝이 내려온다."""
    if mood == "calm":
        return None, None
    a, b = (-.98, -.22) if mood == "sad" else (-.26, -.99)   # 안쪽 끝, 바깥 끝의 높이 (ry 배율)
    x0, x1 = cx - side * rx * 1.25, cx + side * rx * 1.25    # 안쪽, 바깥
    y0, y1 = cy + ry * a, cy + ry * b
    return [(x0, y0), (x1, y1), (x1, cy + ry * 3), (x0, cy + ry * 3)], [(x0, y0), (x1, y1)]


def eyes(g, kind, t, mood, clip, tear=True):
    """서기 그림의 눈 그리는 법 그대로. clip 은 머리 안쪽."""
    for side in (-1, 1):
        if kind == "hero":
            # 분홍 눈테 속의 크고 검은 눈. 눈동자는 눈테의 안쪽에 붙는다
            sx, k = t.x(side * 26), t.k(side * 26)
            rx, ry, cy = 17.5 * k, 20.5, 8
            allow, line = lid(mood, side, sx, cy, rx, ry)
            m = g.shape(ell(sx, cy, rx, ry)) & clip
            if allow:
                m &= g.shape(allow)
            g.put(m, "#fcc8c9", 1.1, "#b0948c")
            down = 3.0 if mood == "sad" else (1.5 if mood == "push" else 0)
            g.flat(g.shape(ell(t.x(side * 22), cy + 1.5 + down, 9.5 * k, 13.5 - down * .5)), BLACK, clip=g.grow(m, -1.0))
            full = g.shape(ell(sx, cy, rx + .6, ry + .6)) & clip
        elif kind == "nabi":
            sx, k = t.x(side * 24), t.k(side * 24)
            rx, ry, cy = 11.4 * max(k, .86), 11.4, -14
            allow, line = lid(mood, side, sx, cy, rx, ry)
            m = g.shape(ell(sx, cy, rx, ry)) & clip
            if allow:
                m &= g.shape(allow)
            g.flat(m, INK)
            g.flat(g.shape(ell(sx, cy, rx - 2.3, ry - 2.3)), "#96c784", clip=g.grow(m, -2.0) if allow else m)
            look = (1.6 if t.t else 0), (2.4 if mood == "sad" else 0)
            g.flat(g.shape(ell(sx + look[0], cy + look[1], 5.0 * max(k, .86), 6.0)), "#181414", clip=g.grow(m, -2.0) if allow else m)
            full = g.shape(ell(sx, cy, rx, ry)) & clip
        elif kind == "mochi":
            sx, k = t.x(side * 26), max(t.k(side * 26), .84)
            rx, ry, cy = 13.4 * k, 17.4, -2
            allow, line = lid(mood, side, sx, cy, rx, ry)
            m = g.shape(ell(sx, cy, rx, ry)) & clip
            if allow:
                m &= g.shape(allow)
            g.put(m, "#fdfdf8", 1.3, "#3f6b7a")
            inn = g.grow(m, -1.0)
            down = 2.5 if mood == "sad" else 0
            ix, iy = sx + (1.4 if t.t else 0), cy + 2.6 + down
            iris = g.shape(ell(ix, iy, 10.2 * k, 13.2 - down * .4)) & inn
            g.put(iris, "#62bfde", 1.2, "#2c6c8a")
            ii = g.grow(iris, -.8)
            g.flat(g.shape(ell(ix, iy - 8, 12.6 * k, 9)), "#3888ad", clip=ii)
            g.flat(g.shape(ell(ix, iy + 12.2, 9 * k, 6.4)), "#c6edf7", clip=ii)
            if mood != "sad":
                g.put(g.shape(ell(ix + 5.4 * k, iy - 7.4, 4.4, 4.4)) & inn, "#fdf6f2", 1.0, "#2c6c8a")
            else:
                g.put(g.shape(ell(ix + 4.4 * k, iy - 6.4, 2.8, 2.8)) & inn, "#fdf6f2", .9, "#2c6c8a")
            full = g.shape(ell(sx, cy, rx + .7, ry + .7)) & clip
        else:  # kkami: 흰 테 → 먹선 → 노란 홍채 → 눈동자
            sx, k = t.x(side * 22), max(t.k(side * 22), .86)
            rx, ry, cy = 13.2 * k, 13.2, 0
            allow, line = lid(mood, side, sx, cy, rx, ry)
            m = g.shape(ell(sx, cy, rx, ry)) & clip
            if allow:
                m &= g.shape(allow)
            g.flat(m, "#f4f0e4")
            c2 = g.grow(m, -2.2) if allow else m
            g.flat(g.shape(ell(sx, cy, rx - 2.4, ry - 2.4)), INK, clip=c2)
            g.flat(g.shape(ell(sx, cy, rx - 3.7, ry - 3.7)), "#fde68f", clip=g.grow(m, -3.6) if allow else m)
            look = (1.4 if t.t else 0), (2.2 if mood == "sad" else 0)
            g.flat(g.shape(ell(sx + look[0], cy + look[1], 5.3 * k, 6.6)), "#181414", clip=g.grow(m, -3.6) if allow else m)
            full = g.shape(ell(sx, cy, rx, ry)) & clip
        if line:
            g.lines(line, 2.3 if kind != "mochi" else 1.9, INK if kind != "mochi" else "#3f6b7a", clip=full)
        if mood == "sad" and side == 1 and tear:
            # 눈물 한 방울 (바깥쪽 눈 아래)
            tx, ty = sx + rx * .55, cy + ry + 4.5
            g.put(g.shape(curve([(tx, ty - 5.5), (tx + 3.2, ty + .5), (tx, ty + 4), (tx - 3.2, ty + .5)], True)) & clip, TEAR, 1.0, "#4f93b5")


def face(g, kind, c, hw, hh, t, mood, inner, skull, tear=True):
    """머리 안의 무늬와 이목구비."""
    cx = t.x(0)
    side_view = t.t != 0
    if kind == "hero":
        if c["pattern"] == "tabby":
            # 이마 무늬: 가운데 하나와 양옆의 짧은 둘 (뒷모습의 세 줄이 앞으로 넘어온 것)
            g.flat(g.shape(curve(t.pts([(-10, -hh - 6), (5, -hh - 6), (4.5, -hh * .55), (-1.5, -9), (-4, -9), (-9, -hh * .5)]), True)), c["mark"], clip=inner & skull)
            for s in (-1, 1):
                g.flat(g.shape(curve(t.pts([(s * 15 - 3, -hh - 4), (s * 25 - 3, -hh), (s * 24 - 3, -hh * .66), (s * 20 - 3, -hh * .40), (s * 17 - 3, -hh * .40), (s * 16 - 3, -hh * .7)]), True)),
                       c["mark"], clip=inner & skull)
            if side_view:
                for y in (-3, 10):  # 돌린 머리의 뒤쪽 뺨 (뒷모습의 뺨 무늬)
                    g.flat(g.shape(curve([(-hw - 5, y - 5), (-hw + 15, y), (-hw + 16, y + 2), (-hw - 5, y + 5)], True)), c["mark"], clip=inner)
        # 흰 주둥이: 눈 사이에서 시작해 아래 뺨 전체로 퍼진다
        g.flat(g.shape(curve(t.pts([(0, -6), (8, 2), (10.5, 15), (17, 25), (36, 29), (hw + 6, 26), (hw + 6, hh + 6), (-hw - 6, hh + 6), (-hw - 6, 26),
                                    (-36, 29), (-17, 25), (-10.5, 15), (-8, 2)]), True)), c["sock"], clip=inner & skull)
        for s in (-1, 1):
            bx, k = t.x(s * 38), t.k(s * 38)
            g.flat(g.shape(ell(bx, 28, 9 * k, 5)), "#f9cfca", clip=inner)
            for i in (-1, 0, 1):
                g.lines([(bx + i * 4 * k - 1.2, 29.6), (bx + i * 4 * k + 1.2, 26.4)], 1.0, "#eba9a8", clip=inner)
        eyes(g, kind, t, mood, inner, tear)
        g.flat(g.shape(ell(cx, 20.5, 2.8, 1.7)), "#f5b3b6")
        if mood == "sad":
            g.lines(curve([(cx - 4.6, 28.2), (cx, 25), (cx + 4.6, 28.2)]), 1.6, "#4a4044")
        elif mood == "push":
            g.put(g.shape(ell(cx + .5, 26.6, 3.6, 3.0)), "#ee8e98", 1.2, "#4a4044")
        else:
            g.lines([(cx - 2.6, 26), (cx, 23.6), (cx + 2.6, 26)], 1.3, "#6a5f62")
        for s in (-1, 1):
            for y, dy in ((9, -3.5), (15.5, 0), (22, 3.5)):
                g.lines([(t.x(s * (hw - 4)), y), (t.x(s * (hw + 9)), y + dy)], 1.5, INK)
    elif kind == "nabi":
        # 서기 그림: 화면 왼쪽 위가 주황(왼쪽 귀까지), 오른쪽 위가 짙은 색(오른쪽 귀까지)
        g.flat(g.shape(curve(t.pts([(-11, -hh * 2.4), (-8, -hh * .80), (-13, -30), (-30, -15), (-50, -7), (-hw - 9, -3), (-hw - 9, -hh * 2.4)]), True)), c["mark"], clip=inner)
        g.flat(g.shape(curve(t.pts([(9, -hh * 2.4), (10, -hh * .80), (13, -37), (27, -21), (45, -14), (58, -17), (hw + 9, -23), (hw + 9, -hh * 2.4)]), True)), c["dark"], clip=inner)
        for s in (-1, 1):
            bx, k = t.x(s * 39), max(t.k(s * 39), .7)
            g.flat(g.shape(ell(bx, 4, 13.5 * k, 8.6)), "#fedbd1", clip=inner)
            for i in (-1, 0, 1):
                g.lines([(bx + i * 5 * k - 1.3, 6.6), (bx + i * 5 * k + 1.3, 1.6)], 2.0, "#fbb3b4", clip=inner)
        eyes(g, kind, t, mood, inner, tear)
        if mood == "sad":
            g.put(g.shape(curve([(cx - 3.4, -6.5), (cx + 3.4, -6.5), (cx, -2.4)], True)), "#fbb3b0", 1.3, INK)
            g.lines(curve([(cx - 6.5, 6.5), (cx, 1.8), (cx + 6.5, 6.5)]), 1.9, INK)
        else:
            # 길게 벌린 입 (서기 그림의 얼굴)
            g.put(g.shape([(cx - 4.8, -9.5), (cx + 4.8, -9.5), (cx + 1.1, 13), (cx - 1.1, 13)], r=1.0), "#fbc2bd", 1.5, INK)
            g.lines([(cx - 9.5, -3.6), (cx, -11), (cx + 9.5, -3.6)], 1.9, INK)
        for s in (-1, 1):
            for y, y1 in ((1, -4), (9, 11), (16, 27)):
                g.lines([(t.x(s * (hw - 9)), y), (t.x(s * (hw + 17)), y1)], 1.9, INK)
    elif kind == "mochi":
        for s in (-1, 1):
            bx, k = t.x(s * 41), max(t.k(s * 41), .7)
            for i, (dy, w) in enumerate(((-5, 9.5), (0, 11), (5, 9))):
                g.lines(curve([(bx - w * k, 22 + dy + s * 1.2), (bx, 21 + dy), (bx + w * k, 22 + dy - s * 1.2)]), 3.0, "#fccdc0", clip=inner)
        eyes(g, kind, t, mood, inner, tear)
        g.put(g.shape(ell(cx, 2.5, 6.2, 4.1)), "#fdd3c8", 1.0, "#f0a69c")
        g.lines([(cx - .2, 1), (cx - .2, 4)], .9, "#f0a69c")
        if mood == "sad":
            g.lines(curve([(cx - 4.4, 14.6), (cx, 11.6), (cx + 4.4, 14.6)]), 1.5, "#8d7c74")
        elif mood == "push":
            g.put(g.shape(ell(cx, 12.5, 3.2, 2.8)), "#ee8e98", 1.1, "#8d7c74")
        else:
            g.flat(g.shape(ell(cx, 11.8, 1.7, 1.5)), "#a8958c")
    else:  # kkami
        for s in (-1, 1):
            bx, k = t.x(s * 36.5), max(t.k(s * 36.5), .7)
            g.flat(g.shape(ell(bx, 16.5, 7 * k, 3.5)), "#fbb0b8", clip=inner)
            for i in (-1, 0, 1):
                g.lines([(bx + i * 3.2 * k - 1, 23.4), (bx + i * 3.2 * k + 1, 20.4)], 1.0, "#8d6a73", clip=inner)
        eyes(g, kind, t, mood, inner, tear)
        g.put(g.shape(ell(cx, 11, 5, 3.6)), "#ffc0c4", 1.2, INK)
        if mood == "sad":
            g.lines(curve([(cx - 4.6, 20.4), (cx, 17.4), (cx + 4.6, 20.4)]), 1.6, "#f3a3ac")
        elif mood == "push":
            g.put(g.shape(ell(cx, 18.4, 2.8, 2.3)), "#ee8e98", 0)
        for s in (-1, 1):
            for y, y1 in ((-3, -8), (14, 19)):
                g.lines([(t.x(s * (hw - 3)), y), (t.x(s * (hw + 13)), y1)], 1.5, "#6a6570")


def head(g, cat, hx, hy, tilt=0.0, turn=0.0, mood="calm", ears=(0.0, 0.0, 1.0), body=None, merge=False):
    """앞·옆을 보는 머리. ears = (왼쪽 귀 기울기, 오른쪽 귀 기울기, 높이 배율[, 바깥으로, 아래로]). 돌려준다: 정수리의 그림 좌표."""
    c = CATS[cat]
    h, f = SHAPES[c["shape"]], FACE[c["shape"]]
    kind = c["shape"].lower()
    hw, hh = f["head"]
    t = Turn(hw * 1.04, turn)
    g.push(hx, hy, tilt)
    dome = BLOB_DOME if merge else 0
    skull = g.shape(curve(skull_pts(hw, hh, dome), True))
    ear_m, ear_p = None, []
    for side, lean in ((-1, ears[0]), (1, ears[1])):
        pts, anchor = ear_pts(side, hw, hh, h["ear"], t, lean, ears[2], ears[3:5] if len(ears) > 3 else (0, 0))
        e = g.shape(curve(pts) + [anchor], r=2.2)
        ear_m = e if ear_m is None else ear_m | e
        ear_p.append((pts, e))
    m = skull | ear_m
    if merge:
        # 몸과 한 덩어리 (모찌): 머리 테두리를 따로 두르지 않고 귀만 얹는다
        g.flat(g.grow(ear_m, OL * .6) & ~g.grow(skull, -OL), INK)
        g.flat(g.grow(m, -OL * .4), c["fur"])
    else:
        g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    tear = mood != "sad_dry"
    mood = "sad" if mood == "sad_dry" else mood
    face(g, kind, c, hw, hh, t, mood, inner, skull, tear)
    for pts, e in ear_p:
        clip = inner & e & ~g.grow(skull, 1.2)
        if f["rim"]:
            g.flat(g.shape(curve(inner_ear(pts, f["ear_in"] + .15), True)), f["rim"], clip=clip)
        g.flat(g.shape(curve(inner_ear(pts, f["ear_in"]), True), r=1.5), f["earpink"], clip=clip)
    if c["pattern"] in ("tuxedo", "black") and body is not None:
        # 털과 먹선이 같은 색: 몸 위를 지나는 머리 테두리만 밝은 선으로 바꾼다 (뒷모습과 같은 방법)
        g.flat(g.grow(m, 1.6) & ~g.grow(m, -.8), c["line"], clip=g.grow(body, -1.5))
    crown = g._tx([(0, -hh * (1 + dome))])[0]
    g.pop()
    return crown


def over(g, c, m, color, under):
    """몸 위에 얹는 다리: under(몸 안쪽) 에서는 먹선을 긋지 않아 허벅지가 몸에 녹아든다."""
    g.flat(g.grow(m, OL * .6) & ~under, INK)
    g.flat(g.grow(m, -OL * .4) | (m & under), color)
    return g.grow(m, -OL * .4) | (m & under)


def leg(g, pts, r0, r1, foot=1.0):
    """다리와 앞을 보는 발."""
    m, p = limb(g, pts, r0, r1, n=16)
    x, y = pts[-1]
    return m | g.shape(ell(x + r1 * .42 * foot, y + r1 * .06, r1 * 1.22, r1 * 1.0)), p


def sock(g, c, pts, r, clip, k=1.5):
    x, y = pts[-1]
    g.flat(g.shape(ell(x + r * .3, y + r * .2, r * k * 1.25, r * k)), c["sock"], clip=clip)


def tail_marks(g, c, tp, r1, clip):
    if c["pattern"] == "tabby":
        for a, b in ((.26, .35), (.44, .53), (.62, .71)):
            g.flat(across(g, tp, a, b), c["mark"], clip=clip)
    elif c["pattern"] == "calico":
        g.flat(across(g, tp, .30, .46), c["dark"], clip=clip)
        g.flat(across(g, tp, .46, 1.0) | g.shape(ell(*tp[-1], r1 + 4)), c["mark"], clip=clip)
    if c["pattern"] in ("tabby", "tuxedo"):
        g.flat(across(g, tp, .82, 1.0) | g.shape(ell(tp[-1][0], tp[-1][1], r1 + 4)), c["sock"], clip=clip)


def side_body(g, cat, legs, tail, lift=0.0, pitch=0.0, stretch=1.0, paw=1.0, belly=1.0):
    """옆모습의 몸: 먼 쪽 다리 → 꼬리+몸통 → 가까운 쪽 다리. legs = (앞 가까운, 앞 먼, 뒤 가까운, 뒤 먼) 의 (무릎, 발) 상대 자리.
    돌려준다: 몸 전체의 면 (머리 테두리를 밝게 바꿀 때 쓴다)."""
    c = CATS[cat]
    h, s = SHAPES[c["shape"]], SIDE[c["shape"]]
    (hipx, hipy, rh), (chx, chy, rc) = s["hip"], s["chest"]
    mid = (hipx + chx) / 2
    hipx, chx = mid + (hipx - mid) * stretch, mid + (chx - mid) * stretch
    hipy, chy = hipy - lift + pitch, chy - lift - pitch
    fr0, fr1, hr0, hr1 = s["leg"]
    reach = s["reach"] if isinstance(s["reach"], tuple) else (s["reach"], s["reach"])   # 앞다리, 뒷다리
    sh = (chx + rc * .18, chy + rc * .42)          # 어깨
    hp = (hipx - rh * .08, hipy + rh * .34)        # 엉덩이 관절
    dark = c["pattern"] in ("tuxedo", "black")

    def build(joint, spec, r0, r1, far):
        (kx, ky), (px, py, up) = spec
        j = (joint[0] + (5 if far else 0), joint[1] - (3 if far else 0))
        big = paw if joint is sh else 1.0
        k = reach[0] if joint is sh else reach[1]
        if joint is hp and px > 0:
            k = reach[0]                   # 모은 뒷발은 배 밑으로 (통통한 몸에서도 앞발과 엇갈리지 않게)
        return leg(g, [j, (j[0] + kx * k, j[1] + ky), (joint[0] + px * k, FLOOR - r1 - up)], r0, r1 * big)

    fn, ff, hn, hf = legs
    far_legs = [build(sh, ff, fr0 * .94, fr1 * .94, True), build(hp, hf, hr0 * .92, hr1 * .94, True)]
    near_legs = [build(sh, fn, fr0, fr1, False), build(hp, hn, hr0, hr1, False)]

    # 먼 쪽 다리 (몸 뒤)
    for m, p in far_legs:
        g.put(m, c["fur"], OL, INK)
        if c["pattern"] in ("tabby", "tuxedo"):
            sock(g, c, p, fr1, g.grow(m, -OL * .4))

    # 꼬리 + 몸통을 한 덩어리로
    t0, t1 = h["tail"][0], h["tail"][1]
    root = (hipx - rh * .62, hipy - rh * .46)
    tm, tp = limb(g, [(root[0] + 10, root[1] + 5)] + [(root[0] + x * (1 + (s["tail"] - 1) * .45), root[1] + y * s["tail"]) for x, y in tail], t0 + 1, t1)
    torso, _ = limb(g, [(hipx, hipy), ((hipx + chx) / 2, (hipy + chy) / 2 - 1.5), (chx, chy)], rh, rc, n=12)
    m = g._round(torso | tm, 2.6)
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    only_tail = inner & tm & ~torso
    tail_marks(g, c, tp, t1, only_tail)
    tin = inner & torso
    top = min(hipy - rh, chy - rc)
    if c["pattern"] == "tabby":
        for i, u in enumerate((.10, .36, .62)):
            x = hipx + (chx - hipx) * u - 4
            y = hipy + (chy - hipy) * u - rh - 4
            g.flat(g.shape(curve([(x - 5, y), (x + 5, y), (x + 5.5, y + 16), (x + 2.5, y + 27 - i * 2), (x + .5, y + 27 - i * 2), (x - 3.5, y + 15)], True)), c["mark"], clip=tin)
    elif c["pattern"] == "calico":
        g.flat(g.shape(ell(hipx - 6, hipy - 7, 22, 17)), c["mark"], clip=tin)
        g.flat(g.shape(ell(chx - 16, top + 6, 17, 13)), c["dark"], clip=tin)
    if c["pattern"] in ("tabby", "tuxedo"):
        # 흰 배: 서기 그림의 흰 가슴이 옆에서 보이는 만큼 (몸통의 아래쪽과 가슴 앞의 초승달)
        # belly 가 작으면 배는 얇아지고 가슴 앞만 남는다 (다리를 모은 장면에서 다리 사이에 흰 조각이 남지 않게)
        up = .50 - (1 - belly) * .36
        upper, _ = limb(g, [(hipx - 7, hipy - rh * up), (mid - 6, (hipy + chy) / 2 - rh * (up + .06)), (chx - 8, chy - rc * .66)], rh, rc, n=12)
        g.flat(tin & ~upper, c["sock"])

    # 가까운 쪽 다리 (몸 위)
    body = m
    under = g.grow(torso, -5)
    for (lm, p), r1 in zip(near_legs, (fr1, hr1)):
        fill = over(g, c, lm, c["fur"], under)
        if c["pattern"] in ("tabby", "tuxedo"):
            sock(g, c, p, r1, fill)
        body = body | lm
    for lm, _ in far_legs:
        body = body | lm
    return body, (hipx, hipy, chx, chy)


# 다리 자세: (무릎의 상대 자리), (발의 x, 발의 y 를 바닥에서 띄운 높이) — 어깨·엉덩이 관절 기준
RUN_LEGS = {
    "A": (((18, 12), (35, 0, 6)), ((22, 8), (45, 0, 17)), ((-17, 13), (-33, 0, 1)), ((-21, 8), (-43, 0, 13))),   # 뻗기
    "B": (((-1, 16), (-7, 0, 0)), ((7, 14), (9, 0, 9)), ((8, 16), (15, 0, 0)), ((0, 15), (-3, 0, 8))),            # 모으기
}
RUN_TAIL = {
    "A": [(-18, -8), (-36, -26), (-44, -50), (-40, -74)],
    "B": [(-13, -14), (-26, -36), (-30, -60), (-22, -82)],
}


def run_side(cat, frame):
    c = CATS[cat]
    s = SIDE[c["shape"]]
    g = Art(256, 256, seed=5, wob=0.35)
    a = frame == "A"
    body, _ = side_body(g, cat, RUN_LEGS[frame], RUN_TAIL[frame], lift=0 if a else 3, pitch=0 if a else -2.5, stretch=1.05 if a else .93, belly=1 if a else .25)
    hx, hy = s["head"]
    crown = head(g, cat, hx, hy, tilt=3, turn=14, body=body)   # 머리는 두 장에서 같은 자리 (깃발이 흔들리지 않는다)
    return g, crown


def shove_side(cat):
    """몸을 던진다: 뒷발로 바닥을 차고, 몸이 길게 기울고, 두 앞발을 턱 아래로 힘껏 내민다."""
    c = CATS[cat]
    s = SIDE[c["shape"]]
    g = Art(256, 256, seed=5, wob=0.35)
    legs = (((30, -2), (64, 0, 36)), ((30, -10), (62, 0, 54)), ((-20, 14), (-40, 0, 0)), ((-22, 6), (-50, 0, 12)))
    body, _ = side_body(g, cat, legs, [(-13, -15), (-29, -35), (-39, -58), (-41, -82)], lift=5, pitch=8, stretch=1.10, paw=1.3)
    hx, hy = s["head"]
    crown = head(g, cat, hx + 6, hy + 4, tilt=11, turn=15, mood="push", ears=(-16, -22, .96), body=body)
    return g, crown


def back_head(g, cat, hx, hy, tilt, lean, body):
    """뒤통수 (run_back.py 의 머리와 같은 모양·무늬). lean 은 귀를 바깥으로 눕히는 각도."""
    c = CATS[cat]
    h = SHAPES[c["shape"]]
    hw, hh = h["head"]
    t = Turn(hw, 0)
    g.push(hx, hy, tilt)
    ears = None
    for side in (-1, 1):
        pts, anchor = ear_pts(side, hw, hh, h["ear"], t, side * lean)
        e = g.shape(curve(pts) + [(0, 0)], r=2.2)
        ears = e if ears is None else ears | e
    skull = g.shape(curve(skull_pts(hw, hh), True))
    m = skull | ears
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    if c["ear"]:
        g.flat(ears & ~skull, c["ear"], clip=inner)
    if c["pattern"] == "tabby":
        g.flat(g.shape(curve([(-9, -hh - 6), (9, -hh - 6), (8.5, -hh * .45), (3, hh * .22), (0, hh * .34), (-3, hh * .22), (-8.5, -hh * .45)], True)), c["mark"], clip=inner & skull)
        for side in (-1, 1):
            g.flat(g.shape(curve([(side * 17, -hh - 4), (side * 29, -hh), (side * 28, -hh * .42), (side * 22, -hh * .02), (side * 19, -hh * .02), (side * 18, -hh * .5)], True)),
                   c["mark"], clip=inner & skull)
            for y in (6, 19):
                g.flat(g.shape(curve([(side * (hw + 5), y - 5), (side * (hw - 18), y), (side * (hw - 19), y + 2), (side * (hw + 5), y + 5)], True)), c["mark"], clip=inner)
    elif c["pattern"] == "calico":
        g.flat(g.shape(curve([(12, -hh * 2), (hw + 8, -hh * 2), (hw + 10, hh * .1), (hw * .74, hh * .26), (hw * .42, hh * .02), (hw * .22, -hh * .42), (10, -hh * .9)], True)),
               c["mark"], clip=inner)
        g.flat(g.shape(curve([(-15, -hh * 2), (-hw - 8, -hh * 2), (-hw - 10, -hh * .15), (-hw * .80, hh * .0), (-hw * .50, -hh * .12), (-hw * .32, -hh * .45), (-14, -hh * .9)], True)),
               c["dark"], clip=inner)
    if c["pattern"] in ("tuxedo", "black"):
        g.flat(g.grow(m, 1.6) & ~g.grow(m, -.8), c["line"], clip=g.grow(body, -1.5))
    crown = g._tx([(0, -hh)])[0]
    g.pop()
    return crown


def shove_back(cat, kind="one"):
    """위로 밀치기 (왼쪽 뒷발로 땅을 차고 몸을 오른쪽 위로 던진다).
    kind "one": 오른쪽 앞발만 머리 옆으로 곧게 내지르고 왼팔은 뒤로 젖힌다. "two": 두 앞발을 좁게 모아 머리 위로 민다 (버린 시안, draft/)."""
    c = CATS[cat]
    h = SHAPES[c["shape"]]
    s = -1
    g = Art(256, 256, seed=5, wob=0.35)
    hw, hh = h["head"]
    eh = h["ear"][0]
    sh, ru, ln = h["torso"]
    lw, sk, lx = h["leg"]
    sk *= 1.10
    lx *= 1.06
    aw = h["arm"][0]
    one = kind == "one"
    sy = FLOOR - 15.5 * sk
    hip = sy - 38
    neck = hip - ln - 8                    # 달릴 때보다 몸이 길게 보인다
    tilt = 11 if one else 5
    hx, hy = 128 + (10 if one else 4), neck - hh + 8
    sc = 128 + (8 if one else 3)           # 어깨의 가운데 (엉덩이보다 오른쪽: 몸이 기운다)
    bx = 128 + s * (10 if one else 8)
    out = hw + aw * .80 + max(0, 58 - hw) * 1.1   # 내지르는 팔의 자리. 머리가 좁은 고양이는 귀와 붙지 않게 더 바깥으로
    ex, ey, pr = hx + out + 19, hy - hh * .92 - eh * .62, aw * .86
    g.push(min(0, 249 - (ex + pr * 1.1 + 2.5)) if one else 0, 0)   # 머리가 넓은 고양이는 캔버스를 넘지 않게 통째로 왼쪽으로

    g.push(hx, hy, tilt)
    for side in (-1, 1):
        for y, dy in ((3, -3), (11, 0)):
            g.lines(curve([(side * (hw - 5), y), (side * (hw + 5), y + dy * .4), (side * (hw + 11), y + dy)]), 1.7, INK)
    g.pop()

    torso = g.shape(curve([(sc - sh, neck - 8), (sc + sh, neck - 8), (bx + ru, hip - 2), (bx + ru * .70, hip + 15), (bx, hip + 18), (bx - ru * .70, hip + 13), (bx - ru, hip - 4)], True))
    kick, _ = limb(g, [(bx + s * ru * .45, hip + 1), (128 + s * (lx * .86), hip + 18), (128 + s * lx, sy - 2)], lw * .74, lw * .52)
    px = bx - s * ru * .60
    plant, _ = limb(g, [(px, hip), (px + 8, hip + 11), (px + 5, FLOOR - lw * .5)], lw * .62, lw * .5)
    plant |= g.shape(ell(px + 7, FLOOR - lw * .42, lw * .66, lw * .42))
    arms, paws = None, []
    if one:
        # 내지르는 팔: 뺨 옆을 지나 귀보다 높이, 머리와 같은 쪽으로 기운다. 끝은 미는 손바닥처럼 넓다
        arms, _ = limb(g, [(sc + sh * .7, neck + 6), (hx + hw * .94, hy + hh * .30), (hx + out + 7, hy - hh * .30), (ex, ey)], aw * .56, aw * .78)
        arms |= g.shape(rot(ell(ex + 1, ey - 1, pr * 1.1, pr * .9), ex, ey, tilt))
        paws.append((ex, ey, pr))
        # 젖힌 팔: 어깨에서 바깥으로 나갔다가 팔꿈치를 꺾어 아래로
        bxp, byp = sc - sh - aw * 1.25, neck + 23
        back, _ = limb(g, [(sc - sh * .7, neck + 5), (sc - sh - aw * .95, neck + 3), (bxp, byp)], aw * .54, aw * .60)
        arms |= back
        paws.append((bxp, byp, aw * .60))
    else:
        for side in (-1, 1):
            ex, ey = hx + side * aw * .70 + 5, hy - hh - aw * .30
            a, _ = limb(g, [(sc + side * sh * .6, neck + 6), (hx + side * aw * .9, hy), (ex, ey)], aw * .56, aw * .74)
            arms = a if arms is None else arms | a
            paws.append((ex, ey, aw * .74))
    # 꼬리는 차는 발의 반대쪽으로 낮게
    t0, t1, tx, ty = h["tail"]
    tx = min(tx, 80)
    tail, tp = limb(g, [(bx, hip - 8), (bx - s * (ru + 4), hip + 2), (128 - s * (tx - 18), hip + 5), (128 - s * (tx - 2), hip),
                        (128 - s * (tx + 7), hip - 10), (128 - s * (tx + 9), hip - 23)], t0, t1)
    m = g._round(torso | kick | plant | arms | tail, 2.6)
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)

    only_tail = inner & tail & ~torso & ~arms & ~plant
    if c["pattern"] == "tabby":
        for a, b in ((.30, .39), (.47, .56), (.64, .73)):
            g.flat(across(g, tp, a, b), c["mark"], clip=only_tail)
        for dy, w in ((-17, 20), (-3, 19)):
            x = bx + s * (ru + 2) - s * (5 if dy < -10 else 0)
            g.flat(g.shape(curve([(x, hip + dy - 4), (x - s * w, hip + dy + .5), (x - s * w, hip + dy + 2), (x, hip + dy + 5)], True)), c["mark"], clip=inner & torso & ~arms)
    elif c["pattern"] == "calico":
        g.flat(g.shape(ell(sc - 18, hip - 21, 16, 13)), c["dark"], clip=inner & torso)
        g.flat(g.shape(ell(bx + ru - 5, hip - 1, 19, 13)), c["mark"], clip=inner & (torso | plant))
        g.flat(across(g, tp, .34, .50), c["dark"], clip=only_tail)
        g.flat(across(g, tp, .50, 1.0) | g.shape(ell(*tp[-1], t1 + 4)), c["mark"], clip=only_tail)
    if c["pattern"] in ("tabby", "tuxedo"):
        g.flat(across(g, tp, .82, 1.0) | g.shape(ell(tp[-1][0], tp[-1][1] - 3, t1 + 4)), c["sock"], clip=only_tail)
        for ex, ey, r in paws:
            g.flat(g.shape(ell(ex, ey, r + 6, r + 6)), c["sock"], clip=inner & arms & ~torso)
        g.flat(g.shape(ell(px + 7, FLOOR - 4, 22, 11)), c["sock"], clip=inner & plant)
    body = inner

    RB.sole(g, c, 128 + s * lx, sy, -s * 18, sk)
    if c["pattern"] == "black":
        rim = g.shape(ell(128 + s * lx, sy, 15.5 * sk + 2.2, 15.2 * sk + 2.2)) & ~g.shape(ell(128 + s * lx, sy, 15.5 * sk - .2, 15.2 * sk - .2))
        g.flat(rim, c["line"], clip=body & kick & ~g.shape([(0, sy - 3), (256, sy - 3), (256, 256), (0, 256)]))
    crown = back_head(g, cat, hx, hy, tilt, 5, body)
    g.pop()
    return g, crown


# 앉은 몸 (슬픔): 어깨·바닥의 반너비, 머리 가운데 높이, 뒷발이 보이는가, 꼬리를 두는 쪽
SIT = {
    "Hero": dict(tw=25, bw=35, hy=163, feet=True, tail=1),
    "Nabi": dict(tw=30, bw=40, hy=160, feet=False, tail=1),
    "Mochi": dict(tw=50, bw=86, hy=156, feet=False, tail=-1),
    "Kkami": dict(tw=22, bw=33, hy=154, feet=False, tail=-1),
}


def sad(cat):
    """슬픔: 서기 그림처럼 앞을 보고 앉아, 고개를 떨구고 귀를 눕히고 꼬리를 바닥에 늘어뜨린다."""
    c = CATS[cat]
    h, f, q = SHAPES[c["shape"]], FACE[c["shape"]], SIT[c["shape"]]
    g = Art(256, 256, seed=5, wob=0.35)
    hw, hh = f["head"]
    tw, bw, hy = q["tw"], q["bw"], q["hy"]
    dark = c["pattern"] in ("tuxedo", "black")
    thin = c["line"] if dark else INK
    top = hy + hh * .55
    blob = c["shape"] == "Mochi"
    base = FLOOR - 1.2                     # 평평한 바닥선은 둥근 발보다 먹선이 아래로 번진다

    # 꼬리 (몸 뒤, 바닥에)
    d = q["tail"]
    t0, t1 = h["tail"][0], h["tail"][1]
    tl = h["tail"][2] * (.62 if not blob else .26)
    x0 = 128 + d * (bw - 8)
    tm, tp = limb(g, [(x0, base - t0 - 6), (x0 + d * tl * .38, base - t0 - 1.5), (x0 + d * tl * .76, base - t1 - .5), (x0 + d * tl, base - t1 - 5)], t0 + 1.5, t1)
    g.put(tm, c["fur"], OL, INK)
    tail_marks(g, c, tp, t1, g.grow(tm, -OL * .4))

    # 몸: 처진 어깨에서 바닥까지. 뒷발은 옆으로 나온 둥근 덩어리
    torso = g.shape(curve([(128 - tw * .7, top - 4), (128 + tw * .7, top - 4), (128 + tw * 1.05, top + 12), (128 + bw * .97, base - 22), (128 + bw, base - 9), (128 + bw * .72, base),
                           (128 - bw * .72, base), (128 - bw, base - 9), (128 - bw * .97, base - 22), (128 - tw * 1.05, top + 12)], True))
    feet = None
    if q["feet"]:
        for side in (-1, 1):
            e = g.shape(rot(ell(128 + side * (bw + 4), base - 11.5, 14, 11.5), 128 + side * (bw + 4), base - 11.5, side * -14))
            feet = e if feet is None else feet | e
        torso |= feet
    if blob:
        # 모찌는 서기 그림처럼 머리와 몸이 한 덩어리로 퍼진다
        torso = g.shape(ell(128, base - 40, bw, 43)) & g.shape([(0, 0), (256, 0), (256, base), (0, base)])
        torso = g._round(torso | g.shape(ell(128 - 62, base - 10, 20, 10)) | g.shape(ell(128 + 34, base - 8, 17, 8)), 4)
        g.push(128, hy, 0)
        skull = g.shape(curve(skull_pts(hw, hh, BLOB_DOME), True))
        g.pop()
        torso = g._round(torso | skull, 9) | torso
    m = g._round(torso, 2.6)
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    if c["pattern"] in ("tabby", "tuxedo"):
        # 흰 가슴과 흰 발 (서기 그림)
        g.flat(g.shape(curve([(128 - 15, top - 4), (128 + 15, top - 4), (128 + 17, top + 22), (128 + 9, base - 22), (128, base - 17), (128 - 9, base - 22), (128 - 17, top + 22)], True)),
               c["sock"], clip=inner)
        for side in (-1, 1):
            g.flat(g.shape(ell(128 + side * (bw + 4), base - 10, 16, 14)), c["sock"], clip=inner & feet)
            g.flat(g.shape(ell(128 + side * 10, base, 9.5, 8.5)), c["sock"], clip=inner)
            fx, fy = 128 + side * (bw + 4), base - 10
            g.flat(g.shape(ell(fx, fy + 2.5, 3.6, 3.0)), PINK, clip=inner)
            for bx in (-4.6, 0, 4.6):
                g.flat(g.shape(ell(fx + bx, fy - 3.2 + abs(bx) * .25, 1.7, 1.9)), PINK, clip=inner)
    if c["pattern"] == "tabby":
        for side in (-1, 1):
            for y in (base - 31, base - 20):
                x = 128 + side * 13
                g.flat(g.shape(curve([(x - side * 2, y + 1.6), (x + side * 12, y - 4.6), (x + side * 13, y - .6), (x - side * 2, y + 6)], True)), c["mark"], clip=inner)
    elif c["pattern"] == "calico":
        g.flat(g.shape(ell(128 + bw, base - 22, 14, 17)), c["mark"], clip=inner)
    # 앞다리 사이의 선
    if blob:
        g.lines(curve([(128 - 44, base - 21), (128 - 34, base - 12), (128 - 30, base - 2)]), 2.2, thin, clip=inner)
        g.lines(curve([(128 + 12, base - 14), (128 + 18, base - 8), (128 + 19, base - 1)]), 2.0, thin, clip=inner)
    else:
        for x, up in ((-bw * .42, 13), (0, 16), (bw * .42, 13)):
            g.lines([(128 + x * 1.12, base - up), (128 + x, base + 1)], 2.3, thin, clip=inner)

    tear = c["shape"] != "Kkami"
    droop = dict(Hero=(-52, 52, .84, -3, 7), Nabi=(-52, 52, .84, -3, 8), Mochi=(-48, 48, 1.0, 0, 12), Kkami=(-56, 56, .78, -4, 9))[c["shape"]]
    crown = head(g, cat, 128, hy, tilt=0, mood="sad" if tear else "sad_dry", ears=droop, body=m, merge=blob)
    return g, crown


DRAW = {"RunSide_A": lambda cat: run_side(cat, "A"), "RunSide_B": lambda cat: run_side(cat, "B"), "ShoveSide": shove_side, "ShoveBack": shove_back, "Sad": sad}


def draw(cat, pose):
    g, crown = DRAW[pose](cat)
    im = g.render()
    x = int(round(min(max(crown[0], 0), 255)))
    col = np.asarray(im)[:, x, 3] > 127
    return im, dict(x=x, y=int(np.argmax(col)))


if __name__ == "__main__":
    cats = sys.argv[1:] or list(CATS)
    path = os.path.join(HERE, "PoseCrown.json")
    crowns = {}
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            crowns = json.load(f)["crowns"]
    for cat in cats:
        for pose in POSES:
            if pose not in DRAW:
                continue
            im, crown = draw(cat, pose)
            name = f"SPR_{cat}_{pose}"
            im.save(os.path.join(HERE, name + ".png"))
            print(name, "상자", im.getbbox(), "정수리", crown)
            crowns[name] = crown
    with open(path, "w", encoding="utf-8") as f:
        json.dump(dict(_note="깃발을 꽂을 정수리. 256x256 그림의 왼쪽 위가 (0, 0), px. 피벗은 (128, 252)", crowns=dict(sorted(crowns.items()))), f, ensure_ascii=False, indent=2)
        f.write("\n")
