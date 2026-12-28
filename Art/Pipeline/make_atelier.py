"""공방의 그림 (M11b S9 초벌, S16 다듬음): 설비 셋과 오두막 두 단계를 코드로 그린다 → 게임 크기 PNG (1 칸 = 100 px, 발 피벗).

생성(animagine-xl-4.0-opt, 마을 소품의 화풍 문구)은 한 번씩 뽑아 보고 버렸다: 오두막 (시드 5401) 은 비스듬한 스케치에
창이 눈처럼 나왔고, 치즈 통 (5101) 은 화면을 꽉 채운 가는 선의 빈 통, 절임 단지 (5201) 는 웃는 얼굴이 달린 병이었다.
1단계와 2단계가 같은 건물로 읽혀야 하기도 해서 표지판·울타리처럼 코드로 그린다.
문법은 표지판(make_village.sign_piece)과 같다: 납작한 색, 도형마다 굵은 겉선(village.outline_px), 가는 안쪽 선, 4배로 그려 줄임.
맨 아래 겉선이 발바닥 줄(캔버스 아래 post.margin)이다. 같은 입력이면 같은 바이트 (postprocess.save_png).

  python make_atelier.py --out DIR          # 추천안 B: 설비 셋 + 오두막 1·2단계
  python make_atelier.py --out DIR --all    # 시안 A·C 의 조각(수레, 가판, 우유 통, 마루)까지

게임 폴더는 Painted/Village 이고 PaintedArt.json 에 줄이 있다 (S11). 시안 조각을 실수로 들이지 않게 --out 을 꼭 준다.
Painter 와 cheese_* 는 음식 아이콘(make_icons)도 쓴다.
"""
import argparse
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.interpolate import PchipInterpolator

import make_village as mv
import postprocess as pp

SS = 4
MARGIN = 4            # 발바닥 줄 (post.margin 과 같다)
INNER = 1.7           # 안쪽 선 굵기 (표지판의 inner_line 과 같다)

WOOD = (232, 196, 144)
WOOD_DARK = (214, 176, 124)
WOOD_LINE = (198, 156, 106)
WOOD_LIGHT = (250, 232, 196)
WALL = (255, 246, 228)
WALL_LINE = (236, 220, 192)
ROOF = (250, 208, 110)
ROOF_LINE = (234, 180, 84)
CHEESE = (250, 204, 92)
CHEESE_LIGHT = (255, 228, 136)
CHEESE_HOLE = (226, 160, 62)
RIND = (214, 138, 78)
RIND_LINE = (176, 102, 54)
MILK = (255, 251, 240)
METAL = (182, 194, 208)
METAL_LINE = (128, 140, 158)
CLAY = (198, 136, 100)
CLAY_DARK = (172, 112, 82)
CLAY_LIGHT = (232, 180, 140)
GLASS = (206, 232, 240)
STRIPE = (255, 250, 236)


class Painter:
    """게임 px 로 도형을 받아 4배 판에 그린다. shape 하나마다 겉선이 둘린다 (뒤에 그린 것이 앞).

    view = (zoom, dx, dy) 를 주면 도형을 source (폭, 높이) 의 판에 그린 뒤 zoom 배로 줄이고 (dx, dy) 게임 px 만큼 옮겨 이 캔버스에 놓는다
    (M11b S18: 아이콘을 상자 안에 맞추고, 같은 그림을 땅에 놓는 작은 크기로 다시 그린다). 겉선은 놓은 뒤에 두르므로 줄여도 굵기가 그대로다.
    extent 는 지금까지 그린 도형들이 차지한 범위 (source 의 게임 px, 겉선은 넣지 않는다) 다.
    """

    def __init__(self, width, height, outline=None, view=None, source=None):
        v = mv.load_spec()["village"]
        self.w, self.h = width, height
        self.line = tuple(v["sign"]["outline_color"])
        self.ow = outline or v.get("outline_px", 3.5)
        self.view = view
        self.src = source or (width, height)
        self.extent = None
        # 도형의 맨 아래. 그 아래 ow 줄은 겉선이다. PIL 은 끝 좌표의 px 까지 칠하므로 4배 판의 한 px (1 / SS) 를 덜어야
        # 겉선이 발바닥 줄 아래로 번지지 않는다 (덜지 않으면 그 아래 줄에 옅은 한 줄이 남아 PaintedArtBuilder 가 막는다).
        self.base = height - MARGIN - self.ow - 1 / SS
        self._paste, self._finish = mv._sign_canvas({"outline": self.ow, "outline_color": self.line}, width, height, SS)

    def shape(self, mask_fn, fill, detail_fn=None, outline=True):
        """mask_fn(d) 가 흰 도형을 그리고, detail_fn(d) 가 fill 로 칠한 면 위에 안쪽 무늬를 그린다.
        outline 이 False 면 겉선을 두르지 않는다 (낚싯줄처럼 그 자체가 선인 것, make_icons)."""
        mask = Image.new("L", (self.src[0] * SS, self.src[1] * SS), 0)
        mask_fn(ImageDraw.Draw(mask))
        face = Image.new("RGB", mask.size, fill)
        if detail_fn:
            detail_fn(ImageDraw.Draw(face))
        box = mask.getbbox()
        if box:
            box = [v / SS for v in box]
            e = self.extent
            self.extent = box if e is None else [min(e[0], box[0]), min(e[1], box[1]), max(e[2], box[2]), max(e[3], box[3])]
        if self.view:
            mask, face = self._place(mask, face, fill)
        self._paste(mask, face, outline)

    def _place(self, mask, face, fill):
        """source 판의 도형과 속 그림을 view 대로 줄이고 옮겨 이 캔버스의 판에 놓는다. zoom 이 1 이면 px 가 그대로 옮겨진다."""
        zoom, dx, dy = self.view
        if zoom != 1:
            size = (max(1, round(mask.width * zoom)), max(1, round(mask.height * zoom)))
            mask, face = mask.resize(size, Image.LANCZOS), face.resize(size, Image.LANCZOS)
        at = (round(dx * SS), round(dy * SS))
        placed_mask = Image.new("L", (self.w * SS, self.h * SS), 0)
        placed_mask.paste(mask, at)
        placed_face = Image.new("RGB", placed_mask.size, fill)
        placed_face.paste(face, at)
        return placed_mask, placed_face

    def finish(self):
        return self._finish()


def S(*v):
    return [x * SS for x in v]


def rect(x0, y0, x1, y1, r=0):
    return lambda d: d.rounded_rectangle(S(x0, y0, x1, y1), radius=r * SS, fill=255)


def oval(cx, cy, rx, ry):
    return lambda d: d.ellipse(S(cx - rx, cy - ry, cx + rx, cy + ry), fill=255)


def poly(*pts):
    return lambda d: d.polygon([(x * SS, y * SS) for x, y in pts], fill=255)


def stick(x0, y0, x1, y1, width):
    def f(d):
        d.line(S(x0, y0, x1, y1), fill=255, width=int(round(width * SS)))
        for x, y in ((x0, y0), (x1, y1)):
            d.ellipse(S(x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=255)
    return f


def both(*fns):
    def f(d):
        for fn in fns:
            fn(d)
    return f


def line(d, pts, color, width=INNER):
    d.line([(x * SS, y * SS) for x, y in pts], fill=color, width=max(1, int(round(width * SS))), joint="curve")


def band(d, x0, y0, x1, y1, color):
    d.rectangle(S(x0, y0, x1, y1), fill=color)


def dot(d, cx, cy, r, color):
    d.ellipse(S(cx - r, cy - r, cx + r, cy + r), fill=color)


# ---------- 치즈 조각들 (선반, 수레, 가판이 같이 쓴다) ----------

def cheese_wheel(p, x0, y1, w, h, color=CHEESE, rind_color=CHEESE_HOLE):
    """옆에서 본 치즈 한 덩이: (x0, y1) 이 왼쪽 아래."""
    def rind(d):
        line(d, [(x0 + 5, y1 - h * 0.45), (x0 + w - 5, y1 - h * 0.45)], rind_color, 2)
    p.shape(rect(x0, y1 - h, x0 + w, y1, min(h, w) * 0.36), color, rind)


def aged_wheel_cut(p, x0, y1, w, h):
    """옆에서 본 숙성 치즈 한 덩이의 오른쪽 끝을 잘라 낸 것: 짙은 껍질 옆에 구멍 난 노란 속이 보인다 (빵이 아니라 치즈로 읽힌다, M11b S18)."""
    cut = x0 + w * 0.56
    cheese_wheel(p, x0, y1, w, h, RIND, RIND_LINE)

    def holes(d):
        for hx, hy, hr in ((0.36, 0.62, 0.15), (0.68, 0.30, 0.11)):
            dot(d, cut + (x0 + w - cut) * hx, y1 - h * hy, h * hr, CHEESE_HOLE)
    p.shape(rect(cut, y1 - h, x0 + w, y1, 2), CHEESE, holes)


def cheese_wedge(p, x0, y1, w, h):
    """치즈 한 조각: 오른쪽이 높은 세모."""
    def holes(d):
        for hx, hy, hr in ((0.72, 0.36, 0.10), (0.52, 0.17, 0.07), (0.84, 0.68, 0.06)):
            dot(d, x0 + w * hx, y1 - h * hy, w * hr, CHEESE_HOLE)
    p.shape(poly((x0, y1), (x0 + w, y1), (x0 + w, y1 - h)), CHEESE_LIGHT, holes)


def cheese_block(p, x0, y1, w, h):
    """표지판의 치즈와 같은 조각: 밝은 세모 윗면과 구멍 난 앞면."""
    face = y1 - h * 0.56
    def holes(d):
        for hx, hy, hr in ((0.24, 0.24, 0.09), (0.58, 0.16, 0.07), (0.80, 0.34, 0.07)):
            dot(d, x0 + w * hx, y1 - h * hy, w * hr, CHEESE_HOLE)
    p.shape(poly((x0, face), (x0 + w * 0.72, y1 - h), (x0 + w, y1 - h * 0.8), (x0 + w, face)), CHEESE_LIGHT)
    p.shape(rect(x0, face, x0 + w, y1, 2), CHEESE, holes)


def mini_jar(p, cx, y1, w, h):
    """가판에 올린 작은 단지."""
    p.shape(oval(cx, y1 - h * 0.45, w / 2, h * 0.45), CLAY)
    p.shape(rect(cx - w * 0.36, y1 - h, cx + w * 0.36, y1 - h * 0.8, 2), CLAY_DARK)


def milk_can_at(p, cx, y1, w, h):
    """우유 통: 어깨가 좁아지는 금속 통과 뚜껑."""
    neck = w * 0.32
    def seams(d):
        line(d, [(cx - w / 2, y1 - h * 0.18), (cx + w / 2, y1 - h * 0.18)], METAL_LINE, 1.5)
    p.shape(both(rect(cx - w / 2, y1 - h * 0.66, cx + w / 2, y1, w * 0.16),
                 poly((cx - w / 2 + 1, y1 - h * 0.6), (cx - neck, y1 - h * 0.88), (cx + neck, y1 - h * 0.88),
                      (cx + w / 2 - 1, y1 - h * 0.6))), METAL, seams)
    p.shape(rect(cx - neck - 3, y1 - h, cx + neck + 3, y1 - h * 0.86, 2), METAL_LINE)


# ---------- 설비 셋 ----------

def cheese_vat():
    """치즈 통: 쇠테 둘을 두른 나무 통에 우유가 차 있고 젓는 주걱이 꽂혀 있다. 124 × 124, 통은 한 칸 너비."""
    p = Painter(124, 124)
    cx, base = 62, p.base
    top = base - 66
    def staves(d):
        for o in (-30, -10, 10, 30):
            line(d, [(cx + o, top), (cx + o * 0.86, base)], WOOD_LINE)
        for y in (top + 20, base - 16):
            band(d, 0, y - 4.5, 124, y + 4.5, METAL)
            for yy in (y - 4.5, y + 4.5):
                line(d, [(0, yy), (124, yy)], METAL_LINE, 1.5)
    p.shape(poly((cx - 50, top), (cx + 50, top), (cx + 43, base), (cx - 43, base)), WOOD, staves)
    p.shape(oval(cx, top, 52, 15), WOOD_DARK)
    p.shape(oval(cx, top + 1, 41, 9), MILK)
    p.shape(stick(cx + 12, top - 1, cx + 34, top - 34, 7), WOOD_DARK)
    return p.finish()


def pickle_jar():
    """절임 단지: 배가 부른 옹기에 납작한 뚜껑과 꼭지, 어깨에 물결 무늬 한 줄, 배에 달걀 이름표. 108 × 128."""
    p = Painter(108, 128)
    cx, base = 54, p.base
    mouth = 44
    prof = PchipInterpolator([0.0, 0.12, 0.42, 0.78, 1.0], [27, 37, 46, 37, 26])
    ts = np.linspace(0, 1, 40)
    right = [(cx + float(prof(t)), mouth + (base - mouth) * t) for t in ts]
    left = [(cx - float(prof(t)), mouth + (base - mouth) * t) for t in ts[::-1]]
    def glaze(d):
        line(d, [(cx - 50 + i * 2, mouth + 12 + 2.4 * math.sin(i * 0.52)) for i in range(51)], CLAY_LIGHT, 2.2)
        band(d, 0, base - 9, 108, base, CLAY_DARK)
    p.shape(poly(*(right + left)), CLAY, glaze)
    # 배의 이름표: 달걀 하나 (무엇을 넣는 항아리인지 멀리서 읽힌다)
    def label(d):
        ey = base - 35
        pts = [(cx + 10 * math.sin(a) * (1 - 0.16 * math.cos(a)), ey - 13 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 48)]
        d.polygon([(x * SS, y * SS) for x, y in pts], fill=MILK)
        line(d, pts + pts[:2], p.line, 2.4)
    p.shape(oval(cx, base - 35, 20, 20), CLAY_LIGHT, label)
    p.shape(rect(cx - 30, mouth - 7, cx + 30, mouth + 4, 4), CLAY_DARK)
    p.shape(oval(cx, mouth - 11, 37, 8.5), CLAY)
    p.shape(oval(cx, mouth - 20, 9, 5.5), CLAY_DARK)
    return p.finish()


def aging_shelf():
    """숙성 선반: 두 단 나무 선반에 치즈 덩이와 조각. 128 × 148."""
    p = Painter(128, 148)
    base = p.base
    top, mid, low = 28, 80, base - 20
    p.shape(rect(14, top + 4, 114, base - 10), WOOD_LIGHT)
    for y in (top, mid, low):
        p.shape(rect(12, y, 116, y + 9, 2), WOOD)
    for x in (8, 108):
        def grain(d, x=x):
            line(d, [(x + 6, top + 14), (x + 6, top + 40)], WOOD_LINE)
            line(d, [(x + 6, mid + 20), (x + 6, mid + 38)], WOOD_LINE)
        p.shape(rect(x, top - 4, x + 12, base, 3), WOOD_DARK, grain)
    # 윗단은 갓 넣은 노란 치즈, 아랫단은 껍질이 짙어진 숙성 치즈 (아이콘의 숙성 치즈와 같은 색). 왼쪽 덩이는 끝을 잘라 노란 속이 보인다.
    cheese_block(p, 25, mid, 40, 30)
    cheese_wheel(p, 74, mid, 28, 22)
    aged_wheel_cut(p, 25, low, 41, 22)
    cheese_wheel(p, 75, low, 27, 22, RIND, RIND_LINE)
    return p.finish()


# ---------- 오두막 (추천안 B) ----------

WALL_FOOT = (232, 212, 180)


def _wall(p, x0, y0, x1, base, color=WALL, line_color=WALL_LINE, foot_color=WALL_FOOT):
    """널판 벽과 아랫단의 띠. 색을 주지 않으면 오두막의 색이다 (집은 make_home 이 제 색으로 부른다)."""
    def planks(d):
        x = x0 + 24
        while x < x1 - 6:
            line(d, [(x, y0), (x, base)], line_color)
            x += 24
        band(d, x0, base - 11, x1, base, foot_color)
    p.shape(rect(x0, y0, x1, base), color, planks)


def _roof(p, ex0, ex1, eave, rx0, rx1, ridge, color=ROOF, line_color=ROOF_LINE, rows=(0.36, 0.66)):
    """앞에서 본 지붕: 처마(ex0..ex1, eave)에서 용마루(rx0..rx1, ridge)까지의 사다리꼴, 비늘 줄 (rows 는 용마루에서 처마까지의 비율).
    색을 주지 않으면 오두막의 치즈색이다."""
    def tiles(d):
        band(d, 0, eave - 11, p.w, eave, line_color)
        for row, t in enumerate(rows):
            y = ridge + (eave - ridge) * t
            x = ex0 - 10 + (row * 17)
            while x < ex1:
                d.arc(S(x, y - 9, x + 34, y + 9), 0, 180, fill=line_color, width=int(round(2.0 * SS)))
                x += 34
    p.shape(poly((ex0, eave), (rx0, ridge), (rx1, ridge), (ex1, eave)), color, tiles)


def _ridge(p, x0, x1, y, color=ROOF_LINE):
    """용마루: 지붕 꼭대기에 얹은 둥근 기와 한 줄."""
    p.shape(rect(x0 - 7, y - 5, x1 + 7, y + 6, 5), color)


def _flower_box(p, cx, y, w):
    """창 아래의 꽃 상자: 잎과 꽃 셋."""
    x0, x1 = cx - w / 2, cx + w / 2
    def petals(d):
        for i, c in enumerate(((246, 150, 172), (255, 252, 244), (246, 150, 172))):
            dot(d, x0 + w * (0.19 + 0.31 * i), y - 5 - (i % 2) * 2, 5.4, c)
            dot(d, x0 + w * (0.19 + 0.31 * i), y - 5 - (i % 2) * 2, 2.0, CHEESE)
    p.shape(both(*(oval(x0 + w * t, y - 2, w * 0.17, 11) for t in (0.15, 0.38, 0.62, 0.85))), (134, 202, 112), petals)
    p.shape(rect(x0, y + 2, x1, y + 12, 2), WOOD_DARK)


def _chimney(p, x0, x1, y0, y1):
    p.shape(rect(x0, y0, x1, y1), (236, 214, 186))
    p.shape(rect(x0 - 4, y0 - 6, x1 + 4, y0 + 6, 2), WOOD_DARK)


def _window(p, cx, cy, r):
    p.shape(oval(cx, cy, r, r), WOOD_DARK)
    def cross(d):
        line(d, [(cx - r, cy), (cx + r, cy)], p.line, 2.6)
        line(d, [(cx, cy - r), (cx, cy + r)], p.line, 2.6)
    p.shape(oval(cx, cy, r - 7, r - 7), GLASS, cross)


def _cheese_board(p, x0, y0, x1, y1):
    """벽에 건 치즈 그림판 (표지판의 치즈 그림을 그대로 쓴다)."""
    g = mv.load_spec()["village"]["sign"]
    def icon(d):
        mv._sign_icon(d, "cheese", (x0 + x1) / 2 * SS, ((y0 + y1) / 2 + 1) * SS, 1.32 * SS, g["icon_colors"], p.line,
                      g["inner_line"] * SS)
    p.shape(rect(x0, y0, x1, y1, 6), tuple(g["board_color"]), icon)


def hut(level):
    """공방 오두막. 1단계: 치즈색 지붕의 작은 집 (둥근 창 하나와 치즈 그림판). 2단계: 같은 집이 커지고 오른쪽에 달개 지붕의 곁채가 붙는다.
    문은 없다 (들어가지 않는 건물, 축사와 같다). 236 × 252 / 320 × 276."""
    if level == 1:
        p = Painter(236, 252)
        base = p.base
        _wall(p, 34, 132, 202, base)
        _chimney(p, 148, 172, 30, 96)
        _roof(p, 10, 226, 142, 52, 184, 58)
        _ridge(p, 52, 184, 58)
        _window(p, 82, 183, 22)
        _flower_box(p, 82, 214, 52)
        _cheese_board(p, 124, 162, 184, 212)
        return p.finish()
    p = Painter(320, 276)
    base = p.base
    # 곁채 (오른쪽): 벽, 여는 창(치즈를 내놓는 턱), 달개 지붕
    _wall(p, 204, 184, 300, base)
    p.shape(rect(220, 202, 284, 238, 4), WOOD_LIGHT)
    cheese_block(p, 226, 238, 27, 23)
    cheese_wheel(p, 258, 238, 22, 18, RIND, RIND_LINE)
    p.shape(rect(214, 236, 290, 245, 2), WOOD_DARK)
    def lean(d):
        line(d, [(196, 158), (312, 196)], ROOF_LINE, 2.0)
    p.shape(poly((196, 148), (316, 188), (316, 212), (196, 172)), ROOF, lean)
    # 본채 (1단계와 같은 차림: 창이 왼쪽, 치즈 그림판이 오른쪽)
    _wall(p, 28, 142, 212, base)
    _chimney(p, 154, 180, 30, 100)
    _roof(p, 4, 236, 152, 48, 190, 60)
    _ridge(p, 48, 190, 60)
    _window(p, 80, 201, 24)
    _flower_box(p, 80, 235, 56)
    _cheese_board(p, 126, 176, 192, 232)
    return p.finish()


# ---------- 시안 A·C 의 조각 ----------

def _awning(p, tx0, tx1, ty, bx0, bx1, by, stripes=6):
    """줄무늬 차양: 위(tx0..tx1, ty) 가 좁고 아래(bx0..bx1, by) 가 넓다. 아랫단은 둥근 물결."""
    n = stripes
    r = (bx1 - bx0) / n / 2
    def mask(d):
        d.polygon([(tx0 * SS, ty * SS), (tx1 * SS, ty * SS), (bx1 * SS, by * SS), (bx0 * SS, by * SS)], fill=255)
        for i in range(n):
            cx = bx0 + r + i * 2 * r
            d.ellipse(S(cx - r, by - r * 0.7, cx + r, by + r * 0.7), fill=255)
    def stripe(d):
        for i in range(n):
            if i % 2:
                x0b, x1b = bx0 + i * 2 * r, bx0 + (i + 1) * 2 * r
                wt = (tx1 - tx0) / n
                x0t, x1t = tx0 + i * wt, tx0 + (i + 1) * wt
                d.polygon([(x0t * SS, (ty - 2) * SS), (x1t * SS, (ty - 2) * SS), (x1b * SS, (by + r) * SS),
                           (x0b * SS, (by + r) * SS)], fill=STRIPE)
    p.shape(mask, ROOF, stripe)


def cart():
    """시안 C: 큰 바퀴 둘의 손수레에 줄무늬 차양, 치즈와 우유 통. 250 × 200."""
    p = Painter(250, 200)
    base = p.base
    top = base - 84
    for x in (50, 198):
        p.shape(stick(x, top, x, 50, 7), WOOD_DARK)
    p.shape(stick(212, base - 66, 240, base - 94, 7), WOOD_DARK)
    cheese_wheel(p, 66, top, 46, 24)
    cheese_wedge(p, 118, top, 26, 18)
    milk_can_at(p, 168, top, 30, 46)
    def planks(d):
        line(d, [(34, base - 62), (214, base - 62)], WOOD_LINE)
        for x in (92, 152):
            line(d, [(x, top), (x, base - 62)], WOOD_LINE)
    p.shape(rect(34, top, 214, base - 40, 3), WOOD, planks)
    for cx in (74, 176):
        cy = base - 30
        p.shape(oval(cx, cy, 30, 30), WOOD_DARK)
        def spokes(d, cx=cx, cy=cy):
            for a in range(4):
                dx, dy = 20 * math.cos(a * math.pi / 4), 20 * math.sin(a * math.pi / 4)
                line(d, [(cx - dx, cy - dy), (cx + dx, cy + dy)], WOOD_LINE, 2.2)
        p.shape(oval(cx, cy, 20, 20), WOOD_LIGHT, spokes)
        p.shape(oval(cx, cy, 6, 6), WOOD_DARK)
    _awning(p, 38, 210, 18, 22, 226, 52)
    return p.finish()


def stall():
    """시안 C 의 2단계에 서는 가판: 나무 판매대에 줄무늬 차양, 단지와 치즈. 212 × 200."""
    p = Painter(212, 200)
    base = p.base
    top = base - 70
    for x in (30, 182):
        p.shape(stick(x, top, x, 52, 7), WOOD_DARK)
    mini_jar(p, 58, top, 30, 34)
    mini_jar(p, 92, top, 26, 28)
    cheese_wheel(p, 116, top, 40, 22)
    cheese_wedge(p, 160, top, 24, 17)
    def planks(d):
        for y in (base - 40, base - 20):
            line(d, [(24, y), (188, y)], WOOD_LINE)
    p.shape(rect(24, top + 8, 188, base, 2), WOOD, planks)
    p.shape(rect(16, top, 196, top + 12, 3), WOOD_DARK)
    _awning(p, 30, 182, 18, 14, 198, 56)
    return p.finish()


def milk_can():
    """시안 A 의 마당에 두는 우유 통. 56 × 80."""
    p = Painter(56, 80)
    milk_can_at(p, 28, p.base, 34, 62)
    return p.finish()


def deck(width):
    """시안 A 의 마루: 풀밭에 깐 널판 (땅 장식, 위에서 본 납작한 판). width × 96, 판은 가로로 놓이고 이음이 엇갈린다."""
    p = Painter(width, 96)
    base = p.base
    def boards(d):
        rows = 4
        hgt = (base - 8) / rows
        for r in range(1, rows):
            line(d, [(6, 8 + r * hgt), (width - 6, 8 + r * hgt)], WOOD_LINE)
        for r in range(rows):
            x = 70 + (r % 2) * 56
            while x < width - 30:
                line(d, [(x, 8 + r * hgt), (x, 8 + (r + 1) * hgt)], WOOD_LINE)
                x += 128
    p.shape(rect(6, 8, width - 6, base, 5), (236, 204, 156), boards)
    return p.finish()


PIECES = {
    "SPR_AtelierStation_CheeseVat": cheese_vat,
    "SPR_AtelierStation_PickleJar": pickle_jar,
    "SPR_AtelierStation_AgingShelf": aging_shelf,
    "SPR_AtelierHut_Level1": lambda: hut(1),
    "SPR_AtelierHut_Level2": lambda: hut(2),
}
EXTRA = {
    "SPR_AtelierCart_Default": cart,
    "SPR_AtelierStall_Default": stall,
    "SPR_AtelierMilkCan_Default": milk_can,
    "SPR_AtelierDeck_Level1": lambda: deck(380),
    "SPR_AtelierDeck_Level2": lambda: deck(580),
}


def build(out_dir, everything=False):
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, draw in list(PIECES.items()) + (list(EXTRA.items()) if everything else []):
        path = os.path.join(out_dir, name + ".png")
        pp.save_png(draw(), path)
        made[name] = path
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", required=True, help="PNG 를 둘 폴더")
    ap.add_argument("--all", action="store_true", help="시안 A·C 의 조각까지 그린다")
    a = ap.parse_args(argv)
    made = build(a.out, a.all)
    print(f"{len(made)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
