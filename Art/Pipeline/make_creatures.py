"""목장 동물과 펫의 생성 원본 (Art/Creatures/<이름>.png, 1024²) → 게임용 256² 스프라이트 (Stand, Happy, Sad) 와 머리 위 표시.

몸은 종마다 한 장만 생성한다 (generate.py creature). 두 번 안에 쓸 그림이 안 나온 종 (소) 은 몸도 여기의 코드가 그린다
(creatures.items.<이름>.procedural). 고양이와 한 세트로 보이게 하는 것은 전부 여기의 코드다:
- 겉선: 고양이와 같은 값 (post.cat_outline) 으로 오린 마스크에서 새로 그린다 (make_sprites.outline). 생성된 가는 선을 덮는다.
- 눈: 원본의 검은 눈 덩어리를 찾아 지우고 납작한 검은 타원으로 다시 그린다 (반짝이는 점이 사라진다).
  기쁨은 같은 자리에 웃는 눈 (위로 굽은 굵은 호), 시무룩은 바깥쪽이 처진 반달 눈이다 (눈이 하나인 닭은 눈꺼풀 선 대신 걱정하는 눈썹). 몸은 세 장이 한 픽셀도 다르지 않다.
- 크기: 종마다 완성된 키 (creatures.items.<이름>.height, 256 캔버스의 px) 하나. 게임이 고양이와 같은 배율로 놓으므로
  겉선 굵기와 텍셀 밀도가 고양이와 같다 (닭 0.5 칸, 소 0.95 칸, 펫 0.42 칸. decisions §9 181).
- 보는 쪽: 다듬은 그림은 모두 오른쪽을 본다 (원본이 왼쪽을 보면 flip).
- 뒤집는 축: 보이는 범위의 가운데가 캔버스의 가운데다 (M11c S22b). 발을 가운데에 두면 (고양이의 규칙) 발이 머리 쪽으로 치우친 닭이
  돌아볼 때마다 0.14 칸씩 옆으로 튀었다.
- 털 색과 귀·코 (creatures.items.<이름>.fur·ears·nose): 원본의 납작한 털 색을 다른 색으로 옮기고, 작아서 안 읽히는 귀와 코를 더 그린다 (수달).
펫은 UI 의 칸에 놓는 그림 (<sprite>_Portrait.png, 아이콘의 규격 128²) 도 낸다 (creatures.items.<이름>.portrait).
머리 위 표시 (하트, 떠오르는 하트, 빈 밥그릇, 말풍선) 는 아이콘과 같은 Painter 로 그린다 (땅에 놓는 달걀·우유와 같은 규격: 발 피벗, 2 px 겉선, 1 배).

  python make_creatures.py                      전부 → 게임 폴더 (Painted/Creatures, 표시는 Painted/Village)
  python make_creatures.py Cow --out DIR --marks-out DIR2
같은 입력이면 같은 바이트다 (postprocess.save_png)."""
import argparse
import json
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

import make_atelier as at
import make_icons as mi
import make_sprites as ms
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_RAW = os.path.normpath(os.path.join(HERE, "..", "Creatures"))
GAME_ART = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted"))
GAME_OUT = os.path.join(GAME_ART, "Creatures")
MARKS_OUT = os.path.join(GAME_ART, "Village")

MOODS = ("Stand", "Happy", "Sad")


def load_spec():
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        return json.load(f)


# ---------- 눈 ----------

def find_eyes(rgb, alpha, e):
    """원본의 눈: 어둡고 둥근 덩어리 (겉선에 닿지 않은 것). (cx, cy, rx, ry) 의 목록을 왼쪽부터 돌려준다.
    흰 반짝임이 눈을 파먹으면 구멍을 메우고 볼록한 범위로 잰다. 못 찾으면 spec 의 eyes 에 직접 적는다."""
    _, _, val = ms._hsv(rgb)
    dark = (val <= e.get("max_val", 0.3)) & (alpha > 0.5)
    lab, n = ndimage.label(dark)
    found = []
    pad = e.get("close", 6)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        # 가장자리를 파먹은 반짝임까지 메운다 (닫기 연산이 덩어리의 끝을 깎지 않게 둘레를 띄우고 한다)
        comp = np.pad(lab[sl] == i, pad + 1)
        comp = ndimage.binary_fill_holes(ndimage.binary_closing(comp, structure=ms._disc(pad)))[pad + 1:-pad - 1, pad + 1:-pad - 1]
        h, w = comp.shape
        area = comp.sum()
        if not (e["min_area"] <= area <= e["max_area"]):
            continue
        if area / (math.pi * (w / 2) * (h / 2)) < e.get("min_fill", 0.8) or not (0.5 <= w / h <= 2.0):
            continue  # 둥글지 않은 덩어리 (선, 무늬) 는 눈이 아니다
        found.append((sl[1].start + w / 2, sl[0].start + h / 2, w / 2, h / 2))
    return sorted(found)


def erase(rgb, alpha, eyes, grow):
    """눈 자리를 둘레의 색으로 메운다: 타원을 grow 배로 키운 안쪽의 px 마다 가장 가까운 바깥 px 의 색을 가져온다.
    색은 몸 안에서만 가져온다 (눈이 얼굴의 가장자리에 붙어 있으면 바깥의 배경색이 번진다). 원본의 겉선은 몸의 색이 아니라서 건너뛴다."""
    yy, xx = np.mgrid[0:rgb.shape[0], 0:rgb.shape[1]]
    hole = np.zeros(alpha.shape, bool)
    for cx, cy, rx, ry in eyes:
        hole |= ((xx - cx) / (rx * grow + 3)) ** 2 + ((yy - cy) / (ry * grow + 3)) ** 2 <= 1.0
    _, _, val = ms._hsv(rgb)
    source = (alpha > 0.98) & ~hole & (val > 0.3)
    idx = ndimage.distance_transform_edt(~source, return_distances=False, return_indices=True)
    out = rgb.copy()
    out[hole] = rgb[idx[0][hole], idx[1][hole]]
    return out


def _stroke(d, pts, width, color):
    """끝이 둥근 굵은 선."""
    d.line(pts, fill=color, width=int(round(width)), joint="curve")
    for x, y in (pts[0], pts[-1]):
        d.ellipse([x - width / 2, y - width / 2, x + width / 2, y + width / 2], fill=color)


def draw_eyes(rgb, alpha, eyes, mood, e, color, scale, facing):
    """눈을 그 표정으로 다시 그린다. scale 은 원본 → 스프라이트 배율 (선 굵기를 게임 px 로 정하는 데 쓴다).
    facing 은 원본이 보는 옆쪽 (눈이 하나일 때 어느 쪽이 눈꼬리인지 정한다)."""
    base = erase(rgb, alpha, eyes, e.get("erase", 1.25))
    im = Image.fromarray(np.clip(np.rint(base), 0, 255).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(im)
    mid = sum(x for x, _, _, _ in eyes) / len(eyes)
    line = max(e.get("line", 3.2) / scale, 1.0)   # 웃는 눈·처진 눈의 선 굵기 (게임 px → 원본 px)
    grow = e.get("grow", 1.0)
    for cx, cy, rx, ry in eyes:
        rx, ry = rx * grow, ry * grow
        if len(eyes) > 1:
            outer = -1 if cx < mid else 1          # 눈꼬리 쪽 (-1 왼쪽)
        else:
            outer = 1 if facing == "left" else -1  # 보는 쪽의 반대가 눈꼬리
        if mood == "Stand":
            d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=color)
        elif mood == "Happy":
            # 위로 굽은 호 (∩): 눈 너비보다 조금 넓게, 눈의 가운데쯤에
            w, h = rx * e.get("happy_width", 1.15), ry * e.get("happy_height", 0.8)
            pts = [(cx + w * math.cos(t), cy + h * 0.45 - h * math.sin(t))
                   for t in np.linspace(math.pi, 0.0, 25)]
            _stroke(d, pts, line, color)
        else:
            # 처진 반달: 타원의 아래쪽만 남기고, 자르는 선이 눈꼬리 쪽으로 내려간다. 그 선을 눈보다 길게 그어 눈꺼풀로 읽히게 한다
            slope = e.get("sad_slope", 0.45) * outer
            cut = e.get("sad_cut", -0.1)
            pts = []
            for t in np.linspace(0, 2 * math.pi, 73):
                x, y = rx * math.cos(t), ry * math.sin(t)
                lid = cut * ry + slope * x * ry / rx
                pts.append((cx + x, cy + max(y, lid)))
            d.polygon(pts, fill=color)
            reach = rx * e.get("sad_lid", 1.25)
            if reach > 0:
                y0, y1 = cut * ry - slope * reach * ry / rx, cut * ry + slope * reach * ry / rx
                _stroke(d, [(cx - reach, cy + y0), (cx + reach, cy + y1)], line, color)
            brow = e.get("sad_brow")
            if brow:
                # 눈 위에 띄운 짧은 눈썹: 안쪽 끝이 올라가고 눈꼬리 쪽이 내려간다 (걱정하는 눈썹).
                # 눈이 하나뿐인 옆모습은 굵은 눈꺼풀 선만으로는 째려보는 눈으로 읽힌다 (닭). [띄운 높이, 반 길이, 기울기] (눈 반지름의 배수)
                gap, half, tilt = brow
                _stroke(d, [(cx + outer * rx * half, cy - ry * (gap - tilt)), (cx - outer * rx * half, cy - ry * (gap + tilt))], line, color)
    return np.asarray(im).astype(float)


# ---------- 코드로 그리는 몸 ----------

COW_WHITE = (252, 248, 240)
COW_BLACK = (52, 46, 50)
COW_PINK = (250, 184, 192)
COW_NOSTRIL = (206, 118, 134)
COW_BLUSH = (255, 170, 184)
COW_HORN = (246, 226, 172)
COW_HOOF = (96, 84, 88)
COW_BELL = (250, 206, 84)
COW_BELL_DARK = (216, 160, 52)
COW_STRAP = (226, 92, 96)


def _ell(cx, cy, rx, ry, rot=0.0, n=96):
    """기울인 타원의 꼭짓점들 (rot 도, 시계 방향)."""
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    return [(cx + rx * math.cos(t) * c - ry * math.sin(t) * s, cy + rx * math.cos(t) * s + ry * math.sin(t) * c)
            for t in np.linspace(0, 2 * math.pi, n, endpoint=False)]


class _Cut:
    """원본 크기 (1024²) 의 그림 한 장: 도형마다 색을 칠하고 같은 굵기의 선을 두른다. 알파는 칠한 곳 전부다.
    겉의 선은 뒤에 make_sprites.outline 이 고양이와 같은 굵기로 다시 그린다. 여기의 선은 몸 안쪽의 경계 (머리와 몸, 다리) 로 남는다."""

    def __init__(self, size, line, color):
        self.im = Image.new("RGB", (size, size), (255, 255, 255))
        self.a = Image.new("L", (size, size), 0)
        self.d, self.da = ImageDraw.Draw(self.im), ImageDraw.Draw(self.a)
        self.line, self.color, self.size = line, tuple(color), size

    def shape(self, pts, fill):
        ring = pts + [pts[0], pts[1]]
        self.d.polygon(pts, fill=fill)
        self.d.line(ring, fill=self.color, width=self.line, joint="curve")
        self.da.polygon(pts, fill=255)
        self.da.line(ring, fill=255, width=self.line, joint="curve")

    def patch(self, pts, inside, fill):
        """inside 도형 안에 든 부분만 칠한다 (무늬). 선을 두르지 않는다."""
        m, clip = Image.new("L", (self.size, self.size), 0), Image.new("L", (self.size, self.size), 0)
        ImageDraw.Draw(m).polygon(pts, fill=255)
        ImageDraw.Draw(clip).polygon(inside, fill=255)
        m = Image.fromarray(np.minimum(np.asarray(m), np.asarray(clip)))
        self.im.paste(Image.new("RGB", (self.size, self.size), fill), (0, 0), m)

    def stroke(self, pts, width=None):
        width = width or self.line
        self.d.line(pts, fill=self.color, width=width, joint="curve")
        self.da.line(pts, fill=255, width=width, joint="curve")
        for x, y in (pts[0], pts[-1]):
            for d in (self.d, self.da):
                d.ellipse([x - width / 2, y - width / 2, x + width / 2, y + width / 2], fill=self.color if d is self.d else 255)

    def arrays(self, blur):
        return np.asarray(self.im).astype(float), ndimage.gaussian_filter(np.asarray(self.a).astype(float) / 255.0, blur)


def draw_cow(p):
    """젖소: 흰 몸에 검은 무늬, 넓은 분홍 주둥이, 뿔 둘, 목의 방울. 오른쪽을 본다. 눈은 그리지 않는다 (draw_eyes 가 그린다).
    생성한 소는 두 번 다 얼굴이 나오지 않았다 (spec 의 tried). 닭·펫과 같은 민무늬 색에 같은 겉선이라 한 세트로 보인다."""
    k = _Cut(1024, 9, p["outline_color"])
    # 꼬리 (몸의 뒤)
    k.stroke([(214, 560), (176, 574), (150, 606), (140, 640)], 14)
    k.shape(_ell(136, 664, 28, 38, 12), COW_BLACK)
    # 다리 넷 (몸의 뒤로 들어간다) 과 발굽
    for x in (258, 356, 474, 572):
        k.shape([(x - 44, 700), (x + 44, 700), (x + 37, 846), (x + 24, 862), (x - 24, 862), (x - 37, 846)], COW_WHITE)
        k.shape([(x - 39, 822), (x + 39, 822), (x + 37, 846), (x + 24, 862), (x - 24, 862), (x - 37, 846)], COW_HOOF)
    # 몸과 무늬
    body = _ell(416, 600, 236, 198)
    k.shape(body, COW_WHITE)
    for spot in (_ell(292, 500, 100, 76, -18), _ell(318, 742, 84, 44, 8), _ell(520, 760, 60, 40)):
        k.patch(spot, _ell(416, 600, 236 - 5, 198 - 5), COW_BLACK)
    # 귀와 뿔 (머리의 뒤)
    k.shape(_ell(384, 318, 74, 44, 24), COW_BLACK)
    k.shape(_ell(820, 318, 74, 44, -24), COW_WHITE)
    k.patch(_ell(826, 322, 46, 22, -24), _ell(820, 318, 74 - 6, 44 - 6, -24), COW_PINK)
    k.shape(_ell(498, 232, 26, 58, -16), COW_HORN)
    k.shape(_ell(706, 232, 26, 58, 16), COW_HORN)
    # 머리와 그 무늬
    head = _ell(602, 398, 218, 186)
    k.shape(head, COW_WHITE)
    k.patch(_ell(436, 268, 112, 84, -24), _ell(602, 398, 218 - 5, 186 - 5), COW_BLACK)
    # 주둥이와 콧구멍, 볼
    k.shape(_ell(604, 508, 132, 76), COW_PINK)
    for x in (560, 648):
        k.patch(_ell(x, 500, 12, 18), _ell(604, 508, 132, 76), COW_NOSTRIL)
    for x in (452, 756):
        k.patch(_ell(x, 452, 28, 16), head, COW_BLUSH)
    # 방울 (턱 아래)
    k.shape([(566, 590), (640, 590), (640, 606), (566, 606)], COW_STRAP)
    k.shape([(576, 606), (630, 606), (652, 676), (554, 676)], COW_BELL)
    k.patch([(554, 660), (652, 660), (652, 676), (554, 676)], [(576 + 4, 606), (630 - 4, 606), (652 - 6, 676 - 5), (554 + 6, 676 - 5)], COW_BELL_DARK)
    k.shape(_ell(603, 684, 13, 13), COW_BELL_DARK)
    return k.arrays(p["alpha_blur"])


PROCEDURAL = {"cow": draw_cow}


# ---------- 원본 고치기 ----------

def recolor_flat(rgb, alpha, src, dst):
    """납작한 털 색 src 를 dst 로 옮긴다. 선 쪽으로 어두워지는 px 는 밝기의 비를, 흰 털 쪽으로 밝아지는 px 는 섞인 몫을 지킨다
    (가장자리에 옛 색의 테가 남지 않는다). 색상이 다른 것 (분홍 볼, 흰 배, 검은 선) 은 그대로다."""
    src, dst = np.array(src, float), np.array(dst, float)
    hue, sat, val = ms._hsv(rgb)
    sh, ss, sv = (float(v[0, 0]) for v in ms._hsv(src.reshape(1, 1, 3)))
    turn = np.abs((hue - sh + 0.5) % 1.0 - 0.5)
    core = (alpha > 0.5) & (turn <= 0.03) & (sat >= ss * 0.6) & (np.abs(val - sv) <= 0.12)
    near = ndimage.binary_dilation(core, structure=ms._disc(5)) & (turn <= 0.05)
    dark = np.minimum(val / sv, 1.0)[..., None] * dst
    light = np.clip((val - sv) / (1.0 - sv), 0.0, 1.0)[..., None]
    return np.where((near | core)[..., None], dark * (1.0 - light) + 255.0 * light, rgb)


def add_ear(rgb, alpha, ear, line, color):
    """둥근 귀 하나: [cx, cy, rx, ry, 안쪽 반지름의 비, 바깥 색, 안쪽 색, 앞인가]. 뒤의 귀는 몸이 없는 곳에만, 앞의 귀는 몸 위에 그린다."""
    cx, cy, rx, ry, inner, fur, skin, front = ear
    k = _Cut(rgb.shape[0], line, color)
    k.shape(_ell(cx, cy, rx, ry), tuple(fur))
    k.patch(_ell(cx, cy + ry * 0.12, rx * inner, ry * inner), _ell(cx, cy, rx, ry), tuple(skin))
    ear_rgb, ear_alpha = k.arrays(1.0)
    cover = ear_alpha if front else ear_alpha * (1.0 - alpha)
    out = rgb * (1.0 - cover[..., None]) + ear_rgb * cover[..., None]
    return out, np.maximum(alpha, ear_alpha)


def add_nose(rgb, nose, color):
    """원본의 코를 덮는 더 큰 코: [cx, cy, rx, ry]. 위가 넓은 둥근 세모다."""
    cx, cy, rx, ry = nose
    pts = [(cx + rx * math.cos(t) * (1.0 - 0.28 * math.sin(t)), cy + ry * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 72, endpoint=False)]
    im = Image.fromarray(np.clip(np.rint(rgb), 0, 255).astype(np.uint8), "RGB")
    ImageDraw.Draw(im).polygon(pts, fill=tuple(color))
    return np.asarray(im).astype(float)


# ---------- 몸 ----------

def body(spec, name, raw_dir):
    """오린 원본 (rgb, alpha) 과 눈의 목록, 원본 → 스프라이트 배율."""
    c = spec["creatures"]
    item = c["items"][name]
    p = dict(spec["post"], min_component_ratio=spec["post"]["sprite_min_component_ratio"],
             outline_color=c.get("outline_color", spec["post"]["outline_color"]))
    p.update(item.get("post", {}))
    if item.get("procedural"):      # 생성 원본이 없다: 코드가 같은 크기 (1024²) 로 그린다
        rgb, alpha = PROCEDURAL[item["procedural"]](p)
    else:
        rgb, alpha = pp.cutout(os.path.join(raw_dir, f"{name}.png"), p)
    for x0, y0, x1, y1 in item.get("drop_rects", []):   # 몸에 붙어 오려지지 않은 것 (바닥 그림자) 을 지운다
        alpha[y0:y1, x0:x1] = 0.0
    for x0, y0, x1, y1, keep in item.get("drop_shadows", []):
        # 발에 걸친 검은 바닥 그림자: 사각형 안에서 몸의 칠 (선이 아닌 밝은 면) 에서 keep px 보다 먼 것을 지운다.
        # 발의 겉선은 칠에 붙어 있어 남고, 그 밖으로 번진 그림자만 사라진다 (사각형째 지우면 발이 잘린다).
        # 그림자와 배경 사이의 흐린 가장자리도 밝아서 칠로 세어지므로, 가는 것은 먼저 걷어 낸다 (열기)
        _, _, val = ms._hsv(rgb)
        fill = ndimage.binary_opening((alpha > 0.5) & (val > 0.3), structure=ms._disc(4))
        near = ndimage.binary_dilation(fill, structure=ms._disc(keep))
        box = np.zeros(alpha.shape, bool)
        box[y0:y1, x0:x1] = True
        alpha[box & ~near] = 0.0
    for x0, y0, x1, y1, color in item.get("fill_gaps", []):
        # 몸 안에 갇혀 있다가 지워진 배경 조각 (턱 밑의 틈) 을 그 옆의 색으로 메운다. 뚫린 채로 두면 겉선이 구멍 둘레에도 생긴다
        gap = (1.0 - alpha[y0:y1, x0:x1])[..., None]
        rgb[y0:y1, x0:x1] = rgb[y0:y1, x0:x1] * (1.0 - gap) + np.array(color, float) * gap
        alpha[y0:y1, x0:x1] = 1.0
    if item.get("fur"):
        rgb = recolor_flat(rgb, alpha, *item["fur"])
    for ear in item.get("ears", []):
        rgb, alpha = add_ear(rgb, alpha, ear, c["ear_line"], p["outline_color"])
    if item.get("nose"):
        rgb = add_nose(rgb, item["nose"], p["outline_color"])
    eye = dict(c.get("eye", {}), **item.get("eye", {}))
    eyes = [tuple(v) for v in item["eyes"]] if item.get("eyes") else find_eyes(rgb, alpha, eye)
    if not eyes:
        raise SystemExit(f"{name}: 눈을 찾지 못했다. spec 의 creatures.items.{name}.eyes 에 (cx, cy, rx, ry) 를 적는다")
    ys = np.nonzero((alpha > 0.02).any(axis=1))[0]
    # 겉선이 바깥으로 outer 게임 px 씩 자라므로 그만큼 빼고 재야 완성된 키가 height 다 (make_sprites.cat_scale 과 같다)
    scale = (item["height"] - 2 * p["cat_outline"]["outer"]) / (ys.max() + 1 - ys.min())
    return p, item, eye, rgb, alpha, eyes, scale


def sprite(p, item, eye, rgb, alpha, eyes, scale, mood):
    """그 표정의 256² RGBA."""
    faces = item.get("faces", "right")
    out = draw_eyes(rgb, alpha, eyes, mood, eye, tuple(p["outline_color"]), scale, faces)
    out, a = ms.outline(out, alpha, p, scale)
    if faces == "left":   # 다듬은 그림은 모두 오른쪽을 본다
        out, a = out[:, ::-1], a[:, ::-1]
    out, a = pp.trim(np.ascontiguousarray(out), np.ascontiguousarray(a))
    h, w = a.shape
    room = p["canvas"] - 2 * p["margin"]
    if w * scale > room or h * scale > room:
        raise SystemExit(f"캔버스에 넘친다: {round(w * scale)}x{round(h * scale)} > {room}. height 를 줄인다")
    # 세로는 고양이와 같은 발바닥 줄, 가로는 보이는 범위의 가운데다 (pivot center 는 to_canvas 에서 가로만 바꾼다)
    return pp.to_canvas(out, a, dict(p, pivot="center"), scale)


def portrait(p, item, eye, rgb, alpha, eyes):
    """UI 의 칸에 놓는 그림 (도감): 선 그림을 아이콘의 규격 (128², 겉선까지 가운데 112² 안, 가운데 피벗) 으로 맞춘다.
    월드의 그림은 256² 캔버스에 작게 놓여 있어 칸에 넣으면 점이 된다. 겉선의 굵기는 월드의 그림과 같다 (캔버스 px)."""
    ys, xs = np.nonzero(alpha > 0.02)
    outer = p["cat_outline"]["outer"]
    scale = (mi.BOX - 2 * outer) / max(ys.max() + 1 - ys.min(), xs.max() + 1 - xs.min())
    q = dict(p, canvas=mi.CANVAS, margin=(mi.CANVAS - mi.BOX) // 2, pivot="center")
    out = draw_eyes(rgb, alpha, eyes, "Stand", eye, tuple(p["outline_color"]), scale, item.get("faces", "right"))
    out, a = ms.outline(out, alpha, q, scale)
    if item.get("faces", "right") == "left":
        out, a = out[:, ::-1], a[:, ::-1]
    out, a = pp.trim(np.ascontiguousarray(out), np.ascontiguousarray(a))
    low = pp.to_canvas(out, a, q, scale)          # 아래 가운데에 놓인다. 보이는 범위를 캔버스의 가운데로 옮긴다
    ys, xs = np.nonzero(low[..., 3] > 8)
    dy = (mi.CANVAS - (ys.min() + ys.max() + 1)) // 2
    dx = (mi.CANVAS - (xs.min() + xs.max() + 1)) // 2
    arr = np.zeros_like(low)
    h, w = low.shape[:2]
    arr[max(dy, 0):h + min(dy, 0), max(dx, 0):w + min(dx, 0)] = low[max(-dy, 0):h - max(dy, 0), max(-dx, 0):w - max(dx, 0)]
    return arr


def build(spec, names, raw_dir, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name in names:
        p, item, eye, rgb, alpha, eyes, scale = body(spec, name, raw_dir)
        for mood in MOODS:
            arr = sprite(p, item, eye, rgb, alpha, eyes, scale, mood)
            dst = os.path.join(out_dir, f"{item['sprite']}_{mood}.png")
            pp.save_png(arr, dst)
            made[(name, mood)] = dst
        if item.get("portrait"):
            dst = os.path.join(out_dir, f"{item['sprite']}_Portrait.png")
            pp.save_png(portrait(p, item, eye, rgb, alpha, eyes), dst)
            made[(name, "Portrait")] = dst
        ys, xs = np.nonzero(arr[..., 3] > 8)
        print(f"{name}: 눈 {[tuple(round(v) for v in e) for e in eyes]}  배율 {scale:.4f}  "
              f"보이는 크기 {xs.max() - xs.min() + 1}x{ys.max() - ys.min() + 1}")
    return made


# ---------- 머리 위 표시 ----------

HEART = (248, 122, 148)
DISH = (150, 198, 236)
DISH_DARK = (112, 164, 212)
DISH_INSIDE = (236, 246, 252)
BUBBLE = (255, 250, 238)


def heart_points(cx, cy, size):
    """하트의 꼭짓점들 (가운데 cx, cy, 너비 size)."""
    pts = []
    for t in np.linspace(0, 2 * math.pi, 97):
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x * size / 32, cy - y * size / 32))
    return pts


def mark_heart():
    """오늘 돌본 동물, 오늘 먹은 펫, 떠오르는 하트: 분홍 하트."""
    return mi.food(lambda p: p.shape(at.poly(*heart_points(64, 62, 100)), HEART))


def mark_sulk():
    """삐친 펫: 빈 밥그릇 (비스듬히 내려다본 밝은 속이 비어 있다). 배고픈 펫 앞의 동작 버튼의 배지 (UiKit 의 ActionBowl) 와 같은 그릇이다."""
    body = at.both(lambda d: d.pieslice(at.S(10, -12, 118, 100), 0, 180, fill=255), at.rect(40, 90, 88, 106, 5))
    return mi.food(
        lambda p: p.shape(body, DISH, lambda d: at.band(d, 0, 78, 128, 128, DISH_DARK)),
        lambda p: p.shape(at.oval(64, 44, 57, 16), DISH_INSIDE))


def mark_bubble():
    """먹이를 줄 수 있는 펫: 빈 말풍선 (게임이 그 안에 먹이의 그림을 놓는다). 꼬리 끝이 발(피벗)이다."""
    def bubble(d):
        d.rounded_rectangle(at.S(10, 4, 118, 100), radius=32 * at.SS, fill=255)
        d.polygon([(x * at.SS, y * at.SS) for x, y in ((50, 94), (78, 94), (64, 120))], fill=255)
    return mi.food(lambda p: p.shape(bubble, BUBBLE))


# 게임 이름 → (그리는 함수, 겉선까지의 키 px). 100 px 가 한 칸이고 게임이 1 배로 놓는다.
# 머리 위에 머무는 둘 (Heart, Sulk) 은 폭 22 px 쯤으로 작고, 반응으로 잠깐 떠오르는 하트 (HeartPop) 는 그보다 크다 (M11c S22b).
# 말풍선은 몸통의 속이 42x35 px 쯤이라 긴 변 28 px 의 먹이 (make_icons.BITES) 가 들어간다
# (몸통의 가운데가 꼬리 끝에서 29 px: CreatureFeelSettings 의 값과 맞춘다).
MARKS = {
    "Heart": (mark_heart, 20),
    "HeartPop": (mark_heart, 26),
    "Sulk": (mark_sulk, 18),
    "Bubble": (mark_bubble, 48),
}
MARK_OUTLINE = 2.0


def build_marks(out_dir):
    """머리 위 표시 → out_dir/SPR_Mark_<이름>.png (키 큰 소품의 규격: 발 피벗, 맨 아래 겉선이 발바닥 줄)."""
    os.makedirs(out_dir, exist_ok=True)
    made = {}
    for name, (draw, height) in MARKS.items():
        dst = os.path.join(out_dir, f"SPR_Mark_{name}.png")
        pp.save_png(mi.ground(draw(), height, MARK_OUTLINE), dst)
        made[name] = dst
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("names", nargs="*", help="종의 이름 (없으면 spec 의 creatures.items 전부)")
    ap.add_argument("--raw", default=DEFAULT_RAW, help="생성 원본의 폴더 (기본 Art/Creatures)")
    ap.add_argument("--out", default=GAME_OUT)
    ap.add_argument("--marks-out", default=MARKS_OUT, help="머리 위 표시 (SPR_Mark_*) 를 둘 폴더")
    a = ap.parse_args(argv)
    spec = load_spec()
    made = build(spec, a.names or list(spec["creatures"]["items"]), a.raw, a.out)
    print(f"{len(made)} 장 → {a.out}")
    made = build_marks(a.marks_out)
    print(f"{len(made)} 장 → {a.marks_out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
