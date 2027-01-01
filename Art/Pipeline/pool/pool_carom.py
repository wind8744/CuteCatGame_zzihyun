"""옆 당구대 (M2): 구멍 없는 당구대, 공 셋과 그 위에서 도는 무늬, 초크 숫자, 난간의 방석, 당점을 고르는 큰 공.

치수는 규칙의 것이다 (Editor/Data/Carom/CaromTable.txt). 난간의 모양과 색은 pool_table.py 의 것을 그대로 쓴다.
묶음이 따로라 포켓볼의 아틀라스는 그대로다. S2 의 임시 그림이다: 천 넷과 공의 무늬는 S5 에서 정한다.
"""
import math

from pool_pen import INK, WHITE, Pen, circle, mix, rgb, rounded
from pool_table import CREAM, CUSHION, EDGE, GREEN, LINE, PPU, RAIL, WOOD, WOOD_LIGHT

WIDTH, LENGTH = 1.0, 1.8
BALL = 128
RED = rgb("df4f47")
YELLOW = rgb("ffd04f")
MILK = rgb("fbf6ea")


def table(colors=GREEN):
    cloth, shade, nose = colors
    pen = Pen(round((WIDTH + 2 * EDGE) * PPU), round((LENGTH + 2 * EDGE) * PPU), PPU, -EDGE, -EDGE)
    pen.inked(WOOD, LINE * 1.3, rounded(-RAIL, -RAIL, WIDTH + RAIL, LENGTH + RAIL, 0.06))
    inner = 0.052
    pen.flat(WOOD_LIGHT, rounded(-inner - 0.012, -inner - 0.012, WIDTH + inner + 0.012, LENGTH + inner + 0.012, 0.045))
    pen.flat(WOOD, rounded(-inner, -inner, WIDTH + inner, LENGTH + inner, 0.035))

    # 쿠션은 구석에서 비스듬히 만난다
    c = CUSHION
    pen.flat(INK, rounded(-c - LINE, -c - LINE, WIDTH + c + LINE, LENGTH + c + LINE, 0.02))
    pen.flat(shade, rounded(-c, -c, WIDTH + c, LENGTH + c, 0.018))
    for shape in ([(0, 0), (0, LENGTH), (-c, LENGTH + c), (-c, -c)], [(WIDTH, 0), (WIDTH, LENGTH), (WIDTH + c, LENGTH + c), (WIDTH + c, -c)],
                  [(0, 0), (WIDTH, 0), (WIDTH + c, -c), (-c, -c)], [(0, LENGTH), (WIDTH, LENGTH), (WIDTH + c, LENGTH + c), (-c, LENGTH + c)]):
        pen.inked(nose, LINE, shape)
    pen.flat(INK, rounded(-LINE / 2, -LINE / 2, WIDTH + LINE / 2, LENGTH + LINE / 2, 0.002))
    pen.flat(cloth, [(0, 0), (WIDTH, 0), (WIDTH, LENGTH), (0, LENGTH)])

    for x, y in [(k / 4, end) for k in (1, 2, 3) for end in (-0.057, LENGTH + 0.057)] + [(end, LENGTH * k / 8) for k in range(1, 8) for end in (-0.057, WIDTH + 0.057)]:
        pen.inked(CREAM, 0.003, circle(x, y, 0.0065))
    return pen.done()


def ball(base):
    """어느 천에서나 떠오르게 먹선 밖에 밝은 테를 둘렀다. 빛은 돌지 않는다."""
    pen = Pen(BALL, BALL, BALL, -0.5, -0.5, MILK)
    pen.flat(MILK, circle(0, 0, 0.49))
    pen.flat(INK, circle(0, 0, 0.452))
    pen.flat(mix(base, INK, 0.16), circle(0, 0, 0.405))
    pen.flat(base, circle(-0.02, 0.025, 0.37))
    return pen.done()


def dot(tone, is_round):
    """공의 무늬 하나 (지름 1). 화면이 공의 겉에 붙여 돌린다."""
    size = 48
    pen = Pen(size, size, size, -0.5, -0.5, tone)
    if is_round:
        pen.flat(tone, circle(0, 0, 0.46))
    else:
        pen.flat(tone, [(0.47 * math.sin(2 * math.pi * k / 3), 0.47 * math.cos(2 * math.pi * k / 3) - 0.06) for k in range(3)])
    return pen.done()


def digit(strokes):
    """초크로 쓴 숫자. 먹 테가 있어 공 위에서도 읽힌다."""
    size = 128
    pen = Pen(size, size, size, -0.5, -0.5)
    for color, width in ((INK, 0.34), (WHITE, 0.17)):
        pen.flat(color, ("line", strokes, width))
        for x, y in (strokes[0], strokes[-1]):
            pen.flat(color, circle(x, y, width / 2))
    return pen.done()


ONE = [(-0.13, 0.17), (0.03, 0.3), (0.03, -0.3)]
TWO = [(0.17 * math.cos(math.radians(a)), 0.13 + 0.17 * math.sin(math.radians(a))) for a in range(165, -41, -15)] + [(-0.17, -0.29), (0.2, -0.29)]


def arc(x, y, radius, start, stop, tall=1.0):
    """가운데 (x, y) 둘레의 호. 각도는 도, 반시계가 +."""
    steps = max(2, round(abs(stop - start) / 15))
    turns = [math.radians(start + (stop - start) * k / steps) for k in range(steps + 1)]
    return [(x + radius * math.cos(a), y + radius * tall * math.sin(a)) for a in turns]


THREE = arc(0, 0.15, 0.15, 150, -80) + arc(0, -0.14, 0.165, 80, -150)
FOUR = [(0.08, -0.3), (0.08, 0.3), (-0.2, -0.12), (0.2, -0.12)]
FIVE = [(0.16, 0.29), (-0.13, 0.29), (-0.15, 0.03)] + arc(0, -0.11, 0.18, 120, -145)
SIX = [(0.1, 0.3)] + arc(0.02, -0.02, 0.2, 130, 180, 1.3) + arc(0, -0.13, 0.17, 180, 540)
SEVEN = [(-0.17, 0.29), (0.17, 0.29), (-0.05, -0.3)]
EIGHT = arc(0, 0.16, 0.135, -90, 270) + arc(0, -0.14, 0.165, 90, -270)
NINE = [(-x, -y) for x, y in SIX]


def pillow():
    """난간에 걸쳐 둔 방석의 앞. 고양이의 가슴 앞에 서고, 편의 표시는 화면이 그 위에 놓는다."""
    pen = Pen(216, 100, PPU, -0.108, -0.05)
    rose = rgb("eccabc")
    pen.inked(rose, 0.0045, rounded(-0.098, -0.036, 0.098, 0.036, 0.034))
    pen.flat(mix(rose, rgb("b5786a"), 0.45), rounded(-0.089, -0.0285, 0.089, 0.0285, 0.027))
    pen.flat(mix(rose, WHITE, 0.35), rounded(-0.086, -0.0255, 0.086, 0.0255, 0.0245))
    return pen.done()


# 큰 공에서 당점의 끝 (반지름의 몫). 게임의 TipLayout.EdgeShare 와 같다.
TIP_EDGE = 0.74


def tip_ball():
    """당점을 고르는 큰 공 (지름 72 pt). 가는 십자와 당점의 끝을 그어 둔다."""
    size = 256
    pen = Pen(size, size, size, -0.5, -0.5)
    pen.flat(INK, circle(0, 0, 0.495))
    pen.flat(MILK, circle(0, 0, 0.465))
    faint = mix(MILK, INK, 0.2)
    far = 0.5 * TIP_EDGE
    pen.flat(faint, ("line", circle(0, 0, far), 0.012), ("line", [(-far, 0), (far, 0)], 0.01), ("line", [(0, -far), (0, far)], 0.01))
    return pen.done()


def bead():
    """쿠션을 세는 알 (지름 1). 흰 그림이라 화면이 색을 입힌다. 철사에 꿰여 있어 가운데에 구멍이 보인다."""
    size = 96
    pen = Pen(size, size, size, -0.5, -0.5)
    pen.flat(INK, circle(0, 0, 0.47))
    pen.flat(mix(WHITE, INK, 0.2), circle(0, 0, 0.385))
    pen.flat(WHITE, circle(-0.025, 0.03, 0.335))
    pen.flat(INK, circle(0, 0, 0.09))
    return pen.done()


def entry(name, draw, ppu, pivot=None):
    return {"name": "SPR_Carom_" + name, "group": "Carom", "pivot": pivot or [0.5, 0.5], "ppu": ppu, "draw": draw}


SPRITES = [
    entry("Table", table, PPU, [EDGE / (WIDTH + 2 * EDGE), EDGE / (LENGTH + 2 * EDGE)]),
    entry("BallMine", lambda: ball(rgb("ffffff")), BALL),
    entry("BallRival", lambda: ball(YELLOW), BALL),
    entry("BallRed", lambda: ball(RED), BALL),
    entry("DotMine", lambda: dot(rgb("d9762b"), True), 48),
    entry("DotRival", lambda: dot(rgb("2f62a8"), False), 48),
    entry("DotRed", lambda: dot(rgb("ffd8c4"), True), 48),
    entry("One", lambda: digit(ONE), 128),
    entry("Two", lambda: digit(TWO), 128),
    entry("Three", lambda: digit(THREE), 128),
    entry("Four", lambda: digit(FOUR), 128),
    entry("Five", lambda: digit(FIVE), 128),
    entry("Six", lambda: digit(SIX), 128),
    entry("Seven", lambda: digit(SEVEN), 128),
    entry("Eight", lambda: digit(EIGHT), 128),
    entry("Nine", lambda: digit(NINE), 128),
    entry("Pillow", pillow, PPU),
    entry("TipBall", tip_ball, 256),
    entry("Bead", bead, 96),
]
