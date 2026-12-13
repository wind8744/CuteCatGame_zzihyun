"""첫날 아이콘 (M10b S5): Art/Icons/<icon_*>.png 원본 → 게임용 128² PNG (Painted/Icons/SPR_Icon_<이름>.png).

원본은 `generate.py village icon_* --out ../Icons` 로 만든다 (spec 의 village.items 에 시드와 버린 시도가 있다).
톱니·호미·무·낚싯대는 생성이 세 번씩 모두 다른 물건(원판, 망치, 눈 달린 열매, 막대 묶음)으로 나와 코드로 그린다.
화풍이 납작한 색 + 굵은 검은 선이라 도형으로 그려도 어울린다.
같은 원본이면 같은 바이트 (make_village 의 결정적 PNG 저장을 쓴다).
"""
import argparse
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

import make_village as mv
import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.normpath(os.path.join(HERE, "..", "Icons"))
GAME_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Icons"))

CANVAS = 128
BOX = 112          # 아이콘이 들어갈 정사각형 (여백 8 px)
OUTLINE_PX = 3.0   # 게임 크기에서의 검은 선 굵기 (고양이 256 그림의 선과 비슷하게 보이도록)

# 원본 이름 → 게임 이름 (지금 임시 아이콘과 같은 이름이라 아이템 정의는 그림만 바꿔 끼운다)
ICONS = {
    "icon_watering_can": "WateringCan",
    "icon_radish_seeds": "RadishSeeds",
    "icon_carrot_seeds": "CarrotSeeds",
    "icon_carrot": "Carrot",
    "icon_coin": "Coin",
    "icon_catnip_seeds": "CatnipSeeds",
    "icon_pumpkin_seeds": "PumpkinSeeds",
    "icon_catnip": "Catnip",
}


def fit_center(rgb, alpha):
    """잘라 둔 그림을 BOX 안에 비율을 지켜 맞추고 128² 가운데에 둔다."""
    h, w = alpha.shape
    side = "height" if h >= w else "width"
    arr, _ = mv.place(rgb, alpha, [CANVAS, CANVAS], {side: BOX}, (CANVAS - BOX) // 2)
    a = arr[..., 3]
    ys = np.nonzero(a.max(axis=1))[0]
    if len(ys):  # place 는 아래에 붙인다 → 세로 가운데로 옮긴다
        top, bottom = ys[0], ys[-1]
        shift = (CANVAS - (bottom - top + 1)) // 2 - top
        arr = np.roll(arr, shift, axis=0)
    return arr


def gear():
    """톱니 여덟, 가운데 구멍, 굵은 검은 선, 파스텔 회색. 4배로 그려 줄인다."""
    s = 4
    n = CANVAS * s
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = n / 2
    r_out, r_in, r_hole = 54 * s, 40 * s, 15 * s
    teeth = 8
    pts = []
    for i in range(teeth * 4):
        a = 2 * math.pi * i / (teeth * 4) - math.pi / 2
        r = r_out if (i % 4) in (1, 2) else r_in
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    line = int(OUTLINE_PX * s * 1.3)
    d.polygon(pts, fill=(30, 30, 30, 255))
    inner = [(c + (x - c) * (1 - line / r_out), c + (y - c) * (1 - line / r_out)) for x, y in pts]
    d.polygon(inner, fill=(206, 212, 220, 255))
    d.ellipse([c - r_in * 0.72, c - r_in * 0.72, c + r_in * 0.72, c + r_in * 0.72], outline=(170, 178, 190, 255), width=2 * s)
    d.ellipse([c - r_hole - line, c - r_hole - line, c + r_hole + line, c + r_hole + line], fill=(30, 30, 30, 255))
    d.ellipse([c - r_hole, c - r_hole, c + r_hole, c + r_hole], fill=(0, 0, 0, 0))
    return np.asarray(im.resize((CANVAS, CANVAS), Image.LANCZOS))


BLACK = (30, 30, 30, 255)


def _canvas():
    s = 4
    return s, Image.new("RGBA", (CANVAS * s, CANVAS * s), (0, 0, 0, 0))


def _done(im):
    return np.asarray(im.resize((CANVAS, CANVAS), Image.LANCZOS))


def _line_w(s):
    return int(OUTLINE_PX * s * 1.3)


def _stick(d, p0, p1, width, fill, s):
    """굵은 검은 선을 두른 막대 (둥근 끝)."""
    lw = _line_w(s)
    for w, col in ((width + 2 * lw, BLACK), (width, fill)):
        d.line([p0, p1], fill=col, width=int(w))
        for (x, y) in (p0, p1):
            d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=col)


def _blob(d, box, fill, s):
    lw = _line_w(s)
    x0, y0, x1, y1 = box
    d.ellipse([x0 - lw, y0 - lw, x1 + lw, y1 + lw], fill=BLACK)
    d.ellipse(box, fill=fill)


def hoe():
    """자루 끝에서 아래로 늘어진 넓적한 날 (ㄱ 자). 날이 자루와 같은 방향이면 망치로 읽힌다."""
    s, im = _canvas()
    d = ImageDraw.Draw(im)
    k = s
    lw = _line_w(s)
    _stick(d, (24 * k, 112 * k), (84 * k, 26 * k), 9 * k, (205, 160, 112, 255), s)   # 자루
    blade = [(80 * k, 20 * k), (98 * k, 28 * k), (112 * k, 66 * k), (84 * k, 70 * k)]
    d.polygon(blade, fill=BLACK)
    inner = [(83 * k, 26 * k), (95 * k, 31 * k), (106 * k, 62 * k), (87 * k, 64 * k)]
    d.polygon([(x, y) for x, y in inner], fill=(190, 198, 208, 255))
    d.line([(90 * k, 34 * k), (99 * k, 58 * k)], fill=(235, 240, 245, 255), width=3 * k)
    _stick(d, (80 * k, 30 * k), (88 * k, 22 * k), 10 * k, (150, 156, 166, 255), s)    # 이음쇠
    return _done(im)


def radish():
    s, im = _canvas()
    d = ImageDraw.Draw(im)
    k = s
    green = (120, 196, 120, 255)
    for box in ((38 * k, 14 * k, 64 * k, 52 * k), (62 * k, 12 * k, 90 * k, 50 * k)):   # 잎 둘
        _blob(d, box, green, s)
    _stick(d, (64 * k, 104 * k), (64 * k, 118 * k), 4 * k, (250, 246, 240, 255), s)    # 꼬리
    _blob(d, (28 * k, 40 * k, 100 * k, 108 * k), (238, 92, 120, 255), s)                # 뿌리
    d.ellipse([42 * k, 54 * k, 56 * k, 66 * k], fill=(255, 190, 205, 255))             # 빛
    d.line([(64 * k, 40 * k), (64 * k, 30 * k)], fill=BLACK, width=_line_w(s))
    return _done(im)


def fishing_rod():
    s, im = _canvas()
    d = ImageDraw.Draw(im)
    k = s
    pts = [(22 * k, 112 * k), (50 * k, 74 * k), (78 * k, 42 * k), (104 * k, 18 * k)]
    for a, b in zip(pts, pts[1:]):
        _stick(d, a, b, 7 * k, (176, 120, 78, 255), s)
    _blob(d, (30 * k, 84 * k, 48 * k, 102 * k), (200, 206, 214, 255), s)                # 릴
    d.line([(104 * k, 18 * k), (104 * k, 74 * k)], fill=BLACK, width=2 * k)              # 줄
    bob = [92 * k, 70 * k, 116 * k, 94 * k]                                              # 찌
    d.ellipse(bob, fill=BLACK)
    inner = [bob[0] + 3 * k, bob[1] + 3 * k, bob[2] - 3 * k, bob[3] - 3 * k]
    d.pieslice(inner, 180, 360, fill=(240, 80, 80, 255))
    d.pieslice(inner, 0, 180, fill=(250, 250, 250, 255))
    return _done(im)


def build(out_dir):
    spec = mv.load_spec()
    items, post = spec["village"]["items"], spec["post"]
    os.makedirs(out_dir, exist_ok=True)
    old_src = mv.SRC
    mv.SRC = SRC
    made = {}
    try:
        for src, name in ICONS.items():
            rgb, alpha = mv.cut_prop(src, items[src], post, {"height": BOX}, OUTLINE_PX)
            arr = fit_center(rgb, alpha)
            p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
            pp.save_png(arr, p)
            made[name] = p
    finally:
        mv.SRC = old_src
    for name, draw in (("Gear", gear), ("Hoe", hoe), ("Radish", radish), ("FishingRod", fishing_rod)):
        p = os.path.join(out_dir, f"SPR_Icon_{name}.png")
        pp.save_png(draw(), p)
        made[name] = p
    return made


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=GAME_OUT)
    a = ap.parse_args(argv)
    made = build(a.out)
    print(f"{len(made)} 장 → {a.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
