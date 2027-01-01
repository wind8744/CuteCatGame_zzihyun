"""고양이 당구의 그림을 만든다. 여기에는 색을 입혀 쓰는 흰 도형(표시)과 단추가 있고, 나머지는 곁의 파일에 나뉘어 있다.

  python pool_build.py

  pool_table.py  당구대, 쥐구멍과 마개, 방석   pool_balls.py  공 아홉과 흰 공
  pool_carom.py  옆 당구대: 구멍 없는 당구대, 공 셋과 무늬, 초크 숫자, 난간의 방석, 당점을 고르는 공
  pool_paws.py   털마다의 앞발과 꼬리                         pool_room.py   하늘 넷, 창살, 창턱, 마루, 칠판, 띠, 초크
  pool_title.py  타이틀의 창가: 벽, 창, 큐걸이, 벽시계, 팻말     pool_hand.py  엔딩의 사장님 손 셋과 소매
  pool_bust.py   앉은 고양이와 칠판의 윗몸 (공통 고양이 그림에서 자른다)
  pool_logo.py   로고 (GameName.cs 의 지금 이름)               pool_icon.py  앱 아이콘

나오는 곳: Games/CatPool/Assets/_Project/Art/<묶음>/SPR_*.png 와 이 폴더의 PoolArt.json (들여오기 표).
pillow, numpy, scipy 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도 같은 바이트.

표의 pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, ppu 는 픽셀 단위,
tiled 는 되풀이하는 조각이다 (아틀라스에 넣지 않는다). 화면 그림은 3 px 이 1 pt 다.
"""
import json
import math
import os

from PIL import Image, ImageDraw

import pool_balls
import pool_bust
import pool_carom
import pool_hand
import pool_icon
import pool_logo
import pool_paws
import pool_room
import pool_table
import pool_title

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


def dial():
    """벽시계의 숫자판 (지름 286 pt). 타이틀의 벽시계와 같은 나무 테를 둘렀다. 숫자와 바늘은 화면이 놓는다."""
    size, line, rim = 858, 6, 15
    im = Image.new("RGBA", (size * SMOOTH, size * SMOOTH), INK[:3] + (0,))
    d = ImageDraw.Draw(im)
    for inset, color in ((0, INK), (line, pool_table.WOOD), (line + rim, INK), (2 * line + rim, PAPER)):
        d.ellipse((inset * SMOOTH + 2, inset * SMOOTH + 2, im.width - inset * SMOOTH - 3, im.height - inset * SMOOTH - 3), color)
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


def ring_ink(size=256):
    """먹선 사이에 낀 고리. 같은 색의 구멍 고리 곁에서도 갈린다."""
    im, d = canvas(size)
    for inset, color, width in ((2, INK, 46), (10, WHITE, 28)):
        edge = inset * SMOOTH
        d.ellipse((edge, edge, im.width - 1 - edge, im.height - 1 - edge), None, color, width * SMOOTH)
    return done(im, size)


def arcs(d, size, far, count, share, color, width):
    """같은 간격의 호 토막들. far 는 한가운데 선의 반지름, share 는 토막이 차지하는 몫이다."""
    middle = size * SMOOTH / 2
    r, w = far * SMOOTH, width * SMOOTH
    step = 360 / count
    for i in range(count):
        start = i * step + step / 2 - step * share / 2
        end = start + step * share
        d.arc((middle - r - w / 2, middle - r - w / 2, middle + r + w / 2, middle + r + w / 2), start, end, color, round(w))
        for angle in (math.radians(start), math.radians(end)):
            x, y = middle + r * math.cos(angle), middle + r * math.sin(angle)
            d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), color)


def ghost_ring(size=256):
    """흰 공이 가서 닿을 자리. 가는 흰 고리의 안팎에 먹선이 있어 흰 공 위에서도 보인다."""
    im, d = canvas(size)
    for inset, color, width in ((2, INK, 26), (8, WHITE, 14)):
        edge = inset * SMOOTH
        d.ellipse((edge, edge, im.width - 1 - edge, im.height - 1 - edge), None, color, width * SMOOTH)
    return done(im, size)


def dash_ring(size=256):
    """끊긴 고리: 아직 거기 없는 것 (앉아 볼 자리, 떠난 자리, 공이 설 자리)."""
    im, d = canvas(size)
    arcs(d, size, 114, 10, 0.5, INK, 24)
    arcs(d, size, 114, 10, 0.5, WHITE, 13)
    return done(im, size)


def aim_ring(size=256):
    """상대가 노리는 것 하나를 두르는 네 토막."""
    im, d = canvas(size)
    arcs(d, size, 110, 4, 0.52, INK, 34)
    arcs(d, size, 110, 4, 0.52, WHITE, 18)
    return done(im, size)


def rays(size=256):
    """방금 열렸다: 둘레로 뻗는 짧은 빛살."""
    im, d = canvas(size)
    middle = size * SMOOTH / 2
    for color, width in ((INK, 20), (WHITE, 11)):
        w = width * SMOOTH
        for i in range(12):
            angle = 2 * math.pi * (i + 0.5) / 12
            ends = [(middle + far * SMOOTH * math.cos(angle), middle + far * SMOOTH * math.sin(angle)) for far in (94, 114)]
            d.line(ends, color, w)
            for x, y in ends:
                d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), color)
    return done(im, size)


def cross(size=128):
    """잃었다: 가위표."""
    im, d = canvas(size)
    for color, width in ((INK, 44), (WHITE, 24)):
        w = width * SMOOTH
        for a, b in (((0.22, 0.22), (0.78, 0.78)), ((0.22, 0.78), (0.78, 0.22))):
            ends = scaled([a, b], size)
            d.line(ends, color, w)
            for x, y in ends:
                d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), color)
    return done(im, size)


def chalk_ring(size=256):
    """분필로 그은 고리: 공을 삼킨 구멍. 토막이 고르지 않다."""
    im, d = canvas(size)
    middle = size * SMOOTH / 2
    for i, (start, sweep, far) in enumerate(((4, 58, 112), (66, 40, 116), (110, 72, 111), (186, 34, 115), (225, 66, 112), (296, 60, 116))):
        r = far * SMOOTH
        d.arc((middle - r, middle - r, middle + r, middle + r), start, start + sweep, WHITE, (12 + 4 * (i % 2)) * SMOOTH)
    return done(im, size)


def dust(size=96):
    """초크 가루 한 뭉치."""
    im, d = canvas(size)
    for x, y, r in ((0.40, 0.55, 0.24), (0.62, 0.47, 0.22), (0.50, 0.34, 0.18), (0.16, 0.30, 0.05), (0.86, 0.72, 0.06), (0.80, 0.18, 0.04), (0.24, 0.85, 0.05)):
        box = scaled([(x - r, y - r), (x + r, y + r)], size)
        d.ellipse(box[0] + box[1], WHITE)
    return done(im, size)


def lock(size=96):
    """아직 못 얻었다: 자물쇠."""
    im, d = canvas(size)
    for color, grow in ((INK, 7), (WHITE, 0)):
        g = grow * SMOOTH
        w = 12 * SMOOTH + g * 2
        left, top, right, bottom = 27 * SMOOTH, 14 * SMOOTH, 69 * SMOOTH, 56 * SMOOTH
        d.arc((left - g, top - g, right + g, bottom + g), 180, 360, color, w)
        for x in (left - g, right + g - w):
            d.rectangle((x, 34 * SMOOTH, x + w, 52 * SMOOTH), color)
        d.rounded_rectangle((17 * SMOOTH - g, 45 * SMOOTH - g, 79 * SMOOTH + g, 83 * SMOOTH + g), 8 * SMOOTH + g, color)
    d.ellipse((42 * SMOOTH, 57 * SMOOTH, 54 * SMOOTH, 69 * SMOOTH), INK)
    return done(im, size)


# 앉은 구멍의 테 (당구대의 단위). 규칙의 검은 원 (0.055) 을 다 보이고 그 밖에 선다. 그림의 폭은 SeatedCat.RimWidth, 창의 폭은 SeatedCat.WindowWidth 와 같다.
SEAT_IN, SEAT_OUT, SEAT_LINE = 0.0555, 0.073, 0.0045
SEAT_WIDTH, WINDOW_WIDTH = 0.156, 0.36

# 앞 테가 시작하는 높이 (구멍의 한가운데에서 아래로). 볼이 테의 위에 얹히고 턱 밑에서야 테가 앞에 선다.
SEAT_FRONT = 0.03


def seat_rim(is_front, size=256):
    """앉은 구멍을 두른 테. 앞쪽 (is_front) 은 고양이의 목 앞에 겹쳐 선다."""
    im, d = canvas(size)
    im.paste(INK[:3] + (0,), (0, 0, *im.size))
    k = size * SMOOTH / SEAT_WIDTH
    middle = im.width / 2
    for far, color in ((SEAT_OUT + SEAT_LINE, INK), (SEAT_OUT, WHITE), (SEAT_IN + SEAT_LINE * 0.8, INK), (SEAT_IN - 0.0005, INK[:3] + (0,))):
        d.ellipse((middle - far * k, middle - far * k, middle + far * k, middle + far * k), color)
    if is_front:
        d.rectangle((0, 0, im.width, middle + SEAT_FRONT * k), INK[:3] + (0,))
    return done(im, size)


def seat_window(size=256):
    """앉은 고양이가 보이는 데: 앞 테가 시작하는 높이까지는 다, 아래는 테의 안쪽만. 구멍 속으로 내려가면 앞 테 뒤로 사라진다."""
    im, d = canvas(size)
    k = size * SMOOTH / WINDOW_WIDTH
    middle, far = im.width / 2, 0.067
    d.rectangle((0, 0, im.width, middle + SEAT_FRONT * k), WHITE)
    d.ellipse((middle - far * k, middle - far * k, middle + far * k, middle + far * k), WHITE)
    return done(im, size)


def shape(name, size, draw, border=0):
    """표시의 도형. ppu 가 크기와 같아서 지름이나 변이 1 이다."""
    return {"name": name, "group": "Shapes", "pivot": [0.5, 0.5], "ppu": size, "border": border if isinstance(border, list) else [border] * 4, "draw": draw}


SPRITES = [
    {"name": "SPR_Button_Plain", "group": "UI", "pivot": [0.5, 0.5], "ppu": 100, "border": [60, 60, 60, 60], "draw": button},
    {"name": "SPR_Clock_Dial", "group": "UI", "pivot": [0.5, 0.5], "ppu": 100, "border": [0, 0, 0, 0], "draw": dial},
    shape("SPR_Shape_Square", 16, square),
    shape("SPR_Shape_Disc", 128, disc),
    shape("SPR_Shape_Ring", 256, ring),
    shape("SPR_Shape_Glow", 128, glow),
    shape("SPR_Shape_MarkDisc", 128, mark_disc),
    shape("SPR_Shape_MarkTriangle", 128, mark_triangle),
    shape("SPR_Shape_Chevron", 96, chevron),
    shape("SPR_Shape_Arm", 96, lambda: rounded(96, 44, 9), 45),
    shape("SPR_Shape_PawPrint", 128, paw_print),
    shape("SPR_Shape_Star", 96, star),
    shape("SPR_Shape_RingInk", 256, ring_ink),
    shape("SPR_Shape_GhostRing", 256, ghost_ring),
    shape("SPR_Shape_DashRing", 256, dash_ring),
    shape("SPR_Shape_AimRing", 256, aim_ring),
    shape("SPR_Shape_Rays", 256, rays),
    shape("SPR_Shape_Cross", 128, cross),
    shape("SPR_Shape_ChalkRing", 256, chalk_ring),
    shape("SPR_Shape_Dust", 96, dust),
    shape("SPR_Shape_SeatRim", 256, lambda: seat_rim(False)),
    shape("SPR_Shape_SeatFront", 256, lambda: seat_rim(True)),
    shape("SPR_Shape_SeatWindow", 256, seat_window),
    shape("SPR_Shape_Lock", 96, lock),
    shape("SPR_Shape_Plate", 96, lambda: rounded(96, 44, 0), 45),
] + pool_table.SPRITES + pool_balls.SPRITES + pool_paws.SPRITES + pool_bust.SPRITES + pool_room.SPRITES + pool_title.SPRITES + pool_hand.SPRITES + pool_logo.SPRITES + pool_icon.SPRITES + pool_carom.SPRITES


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
