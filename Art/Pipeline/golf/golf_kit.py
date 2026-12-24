"""고양이 골프 그림의 바탕: 냥막자의 붓(../makja/art_kit.py)을 그대로 가져다 쓰고, 이 게임의 경로와 그림 목록만 따로 둔다.

좌표는 그림 px (100 = 1 u, y 는 아래로). 결과는 결정적이다.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "makja"))

from art_kit import INK, OL, PAD, SS, THIN, Art, blob, curve, ell, mix, rect, rgb, star  # noqa: E402,F401
from art_alley import CREAM, fish_body, paw  # noqa: E402,F401

GAME = os.path.join(ROOT, "Games", "CatGolf", "Assets", "_Project")
ART = os.path.join(GAME, "Art")
HOLES = os.path.join(GAME, "Scripts", "Editor", "Data", "Holes")
TUNING = os.path.join(GAME, "Scripts", "Editor", "Data", "ShotTuning.txt")
CATS = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art")
FONTS = os.path.join(ROOT, "Shared", "com.catgames.ui", "Runtime", "Fonts")
JUA = os.path.join(FONTS, "FNT_Jua.ttf")
FREDOKA = os.path.join(FONTS, "FNT_FredokaOne.ttf")
TABLE = os.path.join(HERE, "GolfArt.json")


def use_output(args=None):
    """--out DIR (와 --table FILE) 를 읽어 그림과 표가 나오는 곳을 바꾼다. 남은 인자를 돌려준다.

    게임의 Art 폴더를 건드리지 않고 다른 곳에 굽거나, 거기에 구운 것을 재고 본다. DIR 의 짜임은 게임의 Art 폴더와 같다.
    표를 안 주면 DIR 옆의 GolfArt.next.json 이다. 다른 모듈은 ART 와 TABLE 을 들여오지 말고 golf_kit.ART 로 읽는다.
    """
    global ART, TABLE
    import argparse
    ap = argparse.ArgumentParser(add_help=False)
    ap.add_argument("--out", default="")
    ap.add_argument("--table", default="")
    o, rest = ap.parse_known_args(sys.argv[1:] if args is None else args)
    if o.out:
        ART = os.path.abspath(o.out)
        TABLE = os.path.join(os.path.dirname(ART), "GolfArt.next.json")
    if o.table:
        TABLE = os.path.abspath(o.table)
    return rest

CREAM_D = "#e9d8bc"

# 분홍은 "덮치기" 하나만 뜻한다. 다른 그림에 이 색을 쓰지 않는다.
PINK = "#ff5c93"

# 주인공의 털 (자세 그림에서 읽은 색): 바탕, 무늬, 발자국에 쓰는 짙은 색
FURS = {
    "CheeseTabby": dict(fur="#ffd9ae", mark="#ff9f68", foot="#f08a3c", rim="#7a3d14"),
    "GreyTabby": dict(fur="#b9bac2", mark="#7d7d8a", foot="#7f8796", rim="#33363f"),
    "Tuxedo": dict(fur="#2b2a33", mark="#454452", foot="#45424f", rim="#fff6e3"),
}

SPRITES = {}  # 이름 → 만드는 함수와 들여오기 값


def sprite(name, group, pivot=(0.5, 0.5), border=None, tiled=False, ppu=100, note=None):
    """그림 한 장을 등록한다. ppu 200 이면 같은 좌표로 그려 두 배로 낸다 (작은 놀이 그림).
    pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px (나온 그림의 px)."""
    def deco(fn):
        if name in SPRITES:
            raise SystemExit(f"이름이 겹친다: {name}")
        SPRITES[name] = dict(fn=fn, group=group, pivot=pivot, border=border, tiled=tiled, ppu=ppu, note=note)
        return fn
    return deco


def tinted(im, tint):
    """그림 전체를 그 시간의 빛으로 물들인다 (곱하기). tint 는 (r, g, b) 0–1."""
    p = np.asarray(im).astype(np.float64)
    p[..., :3] *= tint
    return Image.fromarray(np.clip(np.rint(p), 0, 255).astype(np.uint8), "RGBA")


def strokes(a, polylines, w):
    """둥근 끝 선 여럿을 한 면으로 (a.line 을 하나씩 부르는 것과 같고 훨씬 빠르다)."""
    im = Image.new("L", (a.W, a.H), 0)
    d = ImageDraw.Draw(im)
    r = w * SS / 2
    for pts in polylines:
        p = a._tx(pts)
        for ox, oy in a._offsets():
            q = [((x + ox + PAD) * SS, (y + oy + PAD) * SS) for x, y in p]
            for (x0, y0), (x1, y1) in zip(q, q[1:]):
                n = float(np.hypot(x1 - x0, y1 - y0)) or 1.0
                nx, ny = -(y1 - y0) / n * r, (x1 - x0) / n * r
                d.polygon([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)], fill=255)
            for x, y in q:
                d.ellipse([x - r, y - r, x + r, y + r], fill=255)
    return np.asarray(im) > 0


def key_color(keys, t):
    """색의 마디 [(t, 색), …] 사이를 잇는다."""
    for (t0, c0), (t1, c1) in zip(keys, keys[1:]):
        if t <= t1:
            return mix(c0, c1, 0 if t1 == t0 else max(0.0, (t - t0) / (t1 - t0)))
    return rgb(keys[-1][1])


def halo(a, m, px):
    """면을 px 만큼 키우고 사이에 남는 바늘구멍을 메운다 (발바닥 둘레의 테)."""
    return a.grow(a.grow(m, px + 2.5), -2.5)


def draw(name):
    s = SPRITES[name]
    art = s["fn"]()
    return art if isinstance(art, Image.Image) else art.render(scale=s["ppu"] // 100)
