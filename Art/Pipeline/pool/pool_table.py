"""당구대: 나무 난간, 쿠션, 천, 구멍의 가죽, 쥐구멍과 마개, 구멍의 앞 테, 목걸이, 자는 고양이의 방석.

치수는 규칙의 것이다 (허브 §6.1, Editor/Data/Tables). 공이 튕기지 않고 빠지는 데에는 쿠션을 그리지 않는다: 난간에 닿은 공의 중심이
구멍에서 어귀 안에 드는 마지막 자리가 곧 쿠션의 끝이다. 게임의 검은 원과 불빛은 화면이 그 위에 그린다.
"""
import math

from pool_pen import INK, WHITE, Pen, circle, mix, rgb, rounded

WIDTH, LENGTH, BALL = 1.0, 1.65, 0.045
CORNER, CORNER_MOUTH = 0.015, 0.090
SIDE_MOUTH = 0.087
HOLE = 0.055

PPU = 1000
EDGE = 0.085
RAIL = 0.078
CUSHION = 0.032
LINE = 0.0045

WOOD = rgb("b27a58")
WOOD_LIGHT = rgb("cc9670")
LEATHER = rgb("59423f")
CORK = rgb("e3b884")
CREAM = rgb("f7ecd2")

# 천의 색 넷 (허브 §10.3): 천, 쿠션의 밑, 쿠션의 코. 천의 색은 게임의 PoolPalette.ClothOf 와 같아야 한다 (시험이 본다).
# 두 편의 호와 조준선이 초록에서보다 덜 읽히지 않는 색만 쓴다 (ClothContrastTests).
GREEN = (rgb("7fb09f"), rgb("6c9e8d"), rgb("5b8d7c"))
CLOTHS = {
    "Navy": (rgb("313e66"), rgb("28345a"), rgb("202a4c")),
    "Brick": (rgb("8f4d40"), rgb("7d4137"), rgb("6b362e")),
    "DawnViolet": (rgb("b8a4cc"), rgb("a591bb"), rgb("917da9")),
}

# 난간에 닿은 공이 빠지는 끝자리: 구멍에서 난간을 따라 잰 거리
CORNER_END = CORNER + math.sqrt(CORNER_MOUTH ** 2 - (BALL - CORNER) ** 2)
SIDE_END = math.sqrt(SIDE_MOUTH ** 2 - BALL ** 2)
JAW = 0.02


def table(is_open, colors=GREEN):
    cloth, shade, nose = colors
    pen = Pen(round((WIDTH + 2 * EDGE) * PPU), round((LENGTH + 2 * EDGE) * PPU), PPU, -EDGE, -EDGE)
    pen.inked(WOOD, LINE * 1.3, rounded(-RAIL, -RAIL, WIDTH + RAIL, LENGTH + RAIL, 0.06))
    inner = 0.052
    pen.flat(WOOD_LIGHT, rounded(-inner - 0.012, -inner - 0.012, WIDTH + inner + 0.012, LENGTH + inner + 0.012, 0.045))
    pen.flat(WOOD, rounded(-inner, -inner, WIDTH + inner, LENGTH + inner, 0.035))
    corners = [(x, y) for x in (CORNER, WIDTH - CORNER) for y in (CORNER, LENGTH - CORNER)]
    sides = [(0.0, LENGTH / 2), (WIDTH, LENGTH / 2)]
    for x, y in corners + sides:
        pen.inked(LEATHER, LINE, circle(x, y, 0.074))
    if is_open:
        pen.inked(LEATHER, LINE, circle(0.5, LENGTH, 0.074))

    # 쿠션이 없는 데까지 천이 이어진다
    c = CUSHION
    pen.flat(INK, rounded(-c - LINE, -c - LINE, WIDTH + c + LINE, LENGTH + c + LINE, 0.02))
    pen.flat(shade, rounded(-c, -c, WIDTH + c, LENGTH + c, 0.018))
    pen.flat(cloth, [(0, 0), (WIDTH, 0), (WIDTH, LENGTH), (0, LENGTH)])
    for shape in cushions(is_open):
        pen.inked(nose, LINE, shape)

    # 난간의 점
    for x, y in [(k / 4, end) for k in (1, 2, 3) for end in (-0.057, LENGTH + 0.057)] + [(end, LENGTH * k / 8) for k in (1, 2, 3, 5, 6, 7) for end in (-0.057, WIDTH + 0.057)]:
        if not (y > LENGTH and x == 0.5):
            pen.inked(CREAM, 0.003, circle(x, y, 0.0055))
    if not is_open:
        plug(pen)
    return pen.done()


def cushions(is_open):
    """쿠션 조각들. 끝은 구멍 쪽으로 벌어진다."""
    c, a, s, j = CUSHION, CORNER_END, SIDE_END, JAW
    middle = LENGTH / 2
    pieces = []
    for low, high in ((a, middle - s), (middle + s, LENGTH - a)):
        pieces.append([(0, low), (0, high), (-c, high + j), (-c, low - j)])
        pieces.append([(WIDTH, low), (WIDTH, high), (WIDTH + c, high + j), (WIDTH + c, low - j)])
    pieces.append([(a, 0), (WIDTH - a, 0), (WIDTH - a + j, -c), (a - j, -c)])
    for low, high in ((a, 0.5 - s), (0.5 + s, WIDTH - a)) if is_open else ((a, WIDTH - a),):
        pieces.append([(low, LENGTH), (high, LENGTH), (high + j, LENGTH + c), (low - j, LENGTH + c)])
    return pieces


def plug(pen):
    """코르크 마개가 꽂힌 쥐구멍. 천으로는 나오지 않는다: 공은 여기서 튕긴다."""
    clip = pen.mask([(0, LENGTH + LINE), (WIDTH, LENGTH + LINE), (WIDTH, LENGTH + EDGE), (0, LENGTH + EDGE)])
    pen.inked(LEATHER, LINE, circle(0.5, LENGTH, 0.066), clip=clip)
    pen.inked(CORK, LINE, circle(0.5, LENGTH, 0.05), clip=clip)
    for x, y in ((-0.028, 0.014), (-0.008, 0.032), (0.012, 0.012), (0.026, 0.026), (-0.02, 0.036)):
        pen.flat(rgb("bd8c5a"), circle(0.5 + x, LENGTH + y, 0.0038, 0.0026))


def mouse_hole(colors=GREEN):
    """마개가 빠진 먼 난간의 한가운데. 보통 대의 그림 위에 꼭 맞게 얹는다."""
    whole = table(True, colors)
    left, right = round((0.5 - 0.13 + EDGE) * PPU), round((0.5 + 0.13 + EDGE) * PPU)
    return whole.crop((left, 0, right, round((EDGE + 0.01) * PPU)))


def lip():
    """구멍의 앞 테. 편의 색을 입힌다. 구멍 속으로 내려가는 고양이를 가린다."""
    pen = Pen(200, 48, PPU, -0.1, -0.024)
    arc = [(x / 100, 0.005 - 0.009 * (1 - (x / 7.2) ** 2)) for x in [-7.2 + i * 0.36 for i in range(41)]]
    pen.inked(WHITE, 0.0045, ("line", arc, 0.024))
    return pen.done()


def collar(half):
    """목걸이의 띠. 편의 색을 입힌다. 턱 밑으로 휘어 윗몸의 잘린 데를 덮고, 한가운데에 편의 표시가 방울로 달린다. half 는 목의 폭의 반이다."""
    pen = Pen(round((half + 0.02) * 2 * PPU), 64, PPU, -half - 0.02, -0.032)
    steps = 20
    arc = [(half * i / steps, -0.004 + 0.012 * (i / steps) ** 2) for i in range(-steps, steps + 1)]
    pen.inked(WHITE, 0.0045, ("line", arc, 0.015))
    return pen.done()


def mat():
    """자는 고양이의 방석. 반지름이 푹신한 몸의 0.10 이라 공이 멎는 데가 곧 방석의 가장자리다."""
    pen = Pen(220, 220, PPU, -0.11, -0.11)
    rose = rgb("eccabc")
    pen.inked(rose, 0.0045, circle(0, 0, 0.0955))
    pen.flat(mix(rose, rgb("b5786a"), 0.45), circle(0, 0, 0.083))
    pen.flat(mix(rose, WHITE, 0.35), circle(0, 0, 0.080))
    return pen.done()


PLAIN_PIVOT = [EDGE / (WIDTH + 2 * EDGE), EDGE / (LENGTH + 2 * EDGE)]
HOLE_PIVOT = [0.5, 0.01 / (EDGE + 0.01)]


def dressed(name, colors):
    """다른 천의 당구대. 한 장이 아틀라스 한 쪽이라 천마다 묶음이 따로다."""
    group = "Cloth" + name
    return [
        {"name": "SPR_Table_Plain" + name, "group": group, "pivot": PLAIN_PIVOT, "ppu": PPU, "draw": lambda: table(False, colors)},
        {"name": "SPR_Table_MouseHole" + name, "group": group, "pivot": HOLE_PIVOT, "ppu": PPU, "draw": lambda: mouse_hole(colors)},
    ]


SPRITES = [
    {"name": "SPR_Table_Plain", "group": "Table", "pivot": PLAIN_PIVOT, "ppu": PPU, "draw": lambda: table(False)},
    {"name": "SPR_Table_MouseHole", "group": "Table", "pivot": HOLE_PIVOT, "ppu": PPU, "draw": mouse_hole},
    {"name": "SPR_Table_Lip", "group": "Table", "pivot": [0.5, 0.5], "ppu": PPU, "draw": lip},
    {"name": "SPR_Table_Collar", "group": "Table", "pivot": [0.5, 0.5], "ppu": PPU, "draw": lambda: collar(0.052)},
    {"name": "SPR_Table_CollarWide", "group": "Table", "pivot": [0.5, 0.5], "ppu": PPU, "draw": lambda: collar(0.077)},
    {"name": "SPR_Table_Mat", "group": "Table", "pivot": [0.5, 0.5], "ppu": PPU, "draw": mat},
] + [sprite for name, colors in CLOTHS.items() for sprite in dressed(name, colors)]
