"""고양이 당구의 그림을 만든다. 지금은 임시 단추와, 시제품(M1 S3)이 색을 입혀 쓰는 흰 도형뿐이다.

  python pool_build.py

나오는 곳: Games/CatPool/Assets/_Project/Art/<묶음>/SPR_*.png 와 이 폴더의 PoolArt.json (들여오기 표).
pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도 같은 바이트.

표의 pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, ppu 는 픽셀 단위,
tiled 는 되풀이하는 조각이다 (아틀라스에 넣지 않는다). 화면 그림은 3 px 이 1 pt 다.
"""
import json
import math
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "../../../Games/CatPool/Assets/_Project/Art")
SMOOTH = 4
INK = (0x26, 0x20, 0x24, 255)
PAPER = (0xFF, 0xF8, 0xE6, 255)


def button():
    size, radius, line = 144, 54, 8
    im = Image.new("RGBA", (size * SMOOTH, size * SMOOTH), INK[:3] + (0,))
    box = (0, 0, size * SMOOTH - 1, size * SMOOTH - 1)
    ImageDraw.Draw(im).rounded_rectangle(box, radius * SMOOTH, PAPER, INK, line * SMOOTH)
    return im.resize((size, size), Image.LANCZOS)


WHITE = (255, 255, 255, 255)


def canvas(size):
    """SMOOTH 배로 그릴 투명한 판. 가장자리에 검은 테가 섞이지 않게 투명한 곳도 흰색이다."""
    im = Image.new("RGBA", (size * SMOOTH, size * SMOOTH), (255, 255, 255, 0))
    return im, ImageDraw.Draw(im)


def done(im, size):
    return im.resize((size, size), Image.LANCZOS)


def scaled(points, size):
    return [(x * size * SMOOTH, y * size * SMOOTH) for x, y in points]


def square():
    im, _ = canvas(16)
    im.paste(WHITE, (0, 0, *im.size))
    return done(im, 16)


def disc(size=128):
    im, d = canvas(size)
    d.ellipse((2, 2, im.width - 3, im.height - 3), WHITE)
    return done(im, size)


def ring(size=256, line=20):
    im, d = canvas(size)
    d.ellipse((2, 2, im.width - 3, im.height - 3), None, WHITE, line * SMOOTH)
    return done(im, size)


def glow(size=128):
    im = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    for y in range(size):
        for x in range(size):
            far = math.hypot(x + 0.5 - size / 2, y + 0.5 - size / 2) / (size / 2)
            im.putpixel((x, y), (255, 255, 255, round(255 * max(0.0, 1 - far) ** 1.4)))
    return im


def ball(size=128):
    im, d = canvas(size)
    d.ellipse((2, 2, im.width - 3, im.height - 3), (232, 232, 232, 255), INK, 7 * SMOOTH)
    d.ellipse(scaled([(0.24, 0.17), (0.50, 0.38)], size)[0] + scaled([(0.24, 0.17), (0.50, 0.38)], size)[1], WHITE)
    return done(im, size)


def mark_disc(size=128):
    im, d = canvas(size)
    edge = 6 * SMOOTH
    d.ellipse((edge, edge, im.width - edge, im.height - edge), WHITE, INK, 13 * SMOOTH)
    return done(im, size)


def polygon(points, size, line):
    """둥근 모서리의 먹선이 있는 다각형. 먹 판을 먼저, 흰 판을 그 안에 그린다."""
    im, d = canvas(size)
    loop = scaled(points, size)
    for color, width in ((INK, line * 2), (WHITE, 0)):
        d.polygon(loop, color)
        if width:
            d.line(loop + loop[:2], color, width * SMOOTH, "curve")
            for x, y in loop:
                d.ellipse((x - width * SMOOTH / 2, y - width * SMOOTH / 2, x + width * SMOOTH / 2, y + width * SMOOTH / 2), color)
    return done(im, size)


def mark_triangle(size=128):
    return polygon([(0.5, 0.17), (0.87, 0.80), (0.13, 0.80)], size, 13)


def chevron(size=96):
    im, d = canvas(size)
    loop = scaled([(0.32, 0.18), (0.68, 0.5), (0.32, 0.82)], size)
    width = 16 * SMOOTH
    d.line(loop, WHITE, width, "curve")
    for x, y in loop:
        d.ellipse((x - width / 2, y - width / 2, x + width / 2, y + width / 2), WHITE)
    return done(im, size)


def paw(size=128):
    """오른쪽으로 뻗은 앞발의 끝."""
    im, d = canvas(size)
    d.ellipse((2, 2, im.width - 3, im.height - 3), WHITE, INK, 9 * SMOOTH)
    for y in (0.37, 0.63):
        ends = scaled([(0.70, y), (0.93, y)], size)
        d.line(ends, INK, 7 * SMOOTH)
    return done(im, size)


def rounded(size, radius, line):
    im, d = canvas(size)
    d.rounded_rectangle((0, 0, im.width - 1, im.height - 1), radius * SMOOTH, WHITE, INK if line else None, line * SMOOTH)
    return done(im, size)


def paw_print(size=128):
    im, d = canvas(size)
    for x, y, rx, ry in ((0.5, 0.66, 0.23, 0.19), (0.19, 0.46, 0.095, 0.12), (0.38, 0.25, 0.095, 0.13), (0.62, 0.25, 0.095, 0.13), (0.81, 0.46, 0.095, 0.12)):
        box = scaled([(x - rx, y - ry), (x + rx, y + ry)], size)
        d.ellipse(box[0] + box[1], WHITE)
    return done(im, size)


def star(size=96):
    im, d = canvas(size)
    points = []
    for i in range(8):
        far = 0.48 if i % 2 == 0 else 0.15
        angle = i * math.pi / 4
        points.append((0.5 + far * math.sin(angle), 0.5 - far * math.cos(angle)))
    d.polygon(scaled(points, size), WHITE)
    return done(im, size)


def shape(name, size, draw, border=0):
    """시제품의 도형. ppu 가 크기와 같아서 지름이나 변이 1 이다."""
    return {"name": name, "group": "Shapes", "pivot": [0.5, 0.5], "ppu": size, "border": [border] * 4, "draw": draw}


SPRITES = [
    {"name": "SPR_Button_Plain", "group": "UI", "pivot": [0.5, 0.5], "ppu": 100, "border": [60, 60, 60, 60], "draw": button},
    shape("SPR_Shape_Square", 16, square),
    shape("SPR_Shape_Disc", 128, disc),
    shape("SPR_Shape_Ring", 256, ring),
    shape("SPR_Shape_Glow", 128, glow),
    shape("SPR_Shape_Ball", 128, ball),
    shape("SPR_Shape_MarkDisc", 128, mark_disc),
    shape("SPR_Shape_MarkTriangle", 128, mark_triangle),
    shape("SPR_Shape_Chevron", 96, chevron),
    shape("SPR_Shape_Paw", 128, paw),
    shape("SPR_Shape_Arm", 96, lambda: rounded(96, 44, 9), 45),
    shape("SPR_Shape_PawPrint", 128, paw_print),
    shape("SPR_Shape_Star", 96, star),
    shape("SPR_Shape_Panel", 96, lambda: rounded(96, 40, 5), 44),
    shape("SPR_Shape_Plate", 96, lambda: rounded(96, 44, 0), 45),
]


def main():
    rows = []
    for sprite in SPRITES:
        row = dict(sprite)
        im = row.pop("draw")()
        row["size"] = list(im.size)
        folder = os.path.join(ART, row["group"])
        os.makedirs(folder, exist_ok=True)
        im.save(os.path.join(folder, row["name"] + ".png"), optimize=False, compress_level=9)
        rows.append(row)
    with open(os.path.join(HERE, "PoolArt.json"), "w", encoding="utf-8") as f:
        f.write('{\n  "sprites": [\n    ' + ",\n    ".join(json.dumps(r, ensure_ascii=False) for r in rows) + "\n  ]\n}\n")


if __name__ == "__main__":
    main()
