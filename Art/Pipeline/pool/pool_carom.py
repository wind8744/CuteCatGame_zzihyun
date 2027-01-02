"""옆 당구대 (M2): 구멍 없는 당구대, 공 셋과 그 위에서 도는 무늬, 초크 숫자, 난간의 방석, 당점을 고르는 큰 공.

치수는 규칙의 것이다 (Editor/Data/Carom/CaromTable.txt). 난간의 모양과 네 천의 색은 pool_table.py 의 것을 그대로 쓴다.
묶음이 따로라 포켓볼의 아틀라스는 그대로다. 공의 무늬는 시안 셋 (점, 발바닥, 줄) 가운데 점이다: 어느 축으로 돌아도 도는 것이 보이고 가장 작은 폰에서도 뭉치지 않는다.
"""
import math

from pool_pen import INK, WHITE, Pen, circle, mix, rgb, rounded
from pool_table import CLOTHS, CREAM, CUSHION, EDGE, GREEN, LINE, PPU, RAIL, WOOD, WOOD_LIGHT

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

    # 점 눈금: 짧은 난간은 넷으로, 긴 난간은 여덟으로 나눈다. 가장 작은 폰에서도 점으로 보이게 포켓볼의 것보다 크다.
    for x, y in [(k / 4, end) for k in (1, 2, 3) for end in (-0.057, LENGTH + 0.057)] + [(end, LENGTH * k / 8) for k in range(1, 8) for end in (-0.057, WIDTH + 0.057)]:
        pen.inked(CREAM, 0.0035, circle(x, y, 0.0085))
    return pen.done()


def ball(base):
    """포켓볼의 공처럼 납작하다. 흰 공처럼 먹선 밖에 흰 테를 둘러 어느 천에서나 떠오른다: 벽돌색 천의 빨간 공은 색만으로는 안 갈린다."""
    pen = Pen(BALL, BALL, BALL, -0.5, -0.5, WHITE)
    pen.flat(WHITE, circle(0, 0, 0.49))
    pen.flat(INK, circle(0, 0, 0.455))
    pen.flat(base, circle(0, 0, 0.405))
    return pen.done()


def dot(tone, is_round):
    """공의 무늬 하나 (지름 1). 화면이 공의 겉에 붙여 돌린다. 세모는 면이 작아 보여 점보다 크게 그린다."""
    size = 64
    pen = Pen(size, size, size, -0.5, -0.5, tone)
    if is_round:
        pen.flat(tone, circle(0, 0, 0.38))
    else:
        loop = [(0.43 * math.sin(2 * math.pi * k / 3), 0.43 * math.cos(2 * math.pi * k / 3) - 0.03) for k in range(3)]
        pen.flat(tone, loop, ("line", loop + loop[:1], 0.1))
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
FIVE = [(0.16, 0.3), (-0.13, 0.3), (-0.145, 0.1)] + arc(-0.02, -0.11, 0.2, 105, -130)
SIX = [(0.1, 0.3)] + arc(0.02, -0.02, 0.2, 130, 180, 1.3) + arc(0, -0.13, 0.17, 180, 540)
SEVEN = [(-0.17, 0.29), (0.17, 0.29), (-0.05, -0.3)]
EIGHT = arc(0, 0.16, 0.135, -90, 270) + arc(0, -0.14, 0.165, 90, -270)
NINE = [(-x, -y) for x, y in SIX]


def pillow():
    """난간에 걸쳐 둔 방석의 앞. 고양이의 가슴 앞에 서고, 편의 표시는 화면이 그 위에 놓는다. 네 귀가 뾰족해 단추가 아니라 방석으로 보인다."""
    pen = Pen(216, 100, PPU, -0.108, -0.05)
    rose = rgb("eccabc")

    def puffed(wide, tall, ear):
        """불룩한 네모: 변은 밖으로 부풀고 귀는 조금 더 나온다."""
        out = []
        for (ax, ay), (bx, by), (nx, ny) in (((-1, 1), (1, 1), (0, 1)), ((1, 1), (1, -1), (1, 0)), ((1, -1), (-1, -1), (0, -1)), ((-1, -1), (-1, 1), (-1, 0))):
            for k in range(25):
                t = k / 24
                puff = math.sin(math.pi * t) ** 0.6 * 0.006 - ear * (math.sin(math.pi * t) ** 0.25 - 1)
                out.append(((ax + (bx - ax) * t) * wide + nx * puff, (ay + (by - ay) * t) * tall + ny * puff))
        return out

    pen.inked(rose, 0.0045, puffed(0.092, 0.03, 0.004))
    pen.flat(mix(rose, rgb("b5786a"), 0.45), puffed(0.083, 0.0225, 0.001))
    pen.flat(mix(rose, WHITE, 0.35), puffed(0.08, 0.0195, 0.001))
    return pen.done()


# 큰 공에서 당점의 끝 (반지름의 몫). 게임의 TipLayout.EdgeShare 와 같다.
TIP_EDGE = 0.74


def tip_ball():
    """당점을 고르는 큰 공 (지름 72 pt). 당점의 끝은 고리로, 점이 붙는 한가운데는 작은 고리로 그어 둔다."""
    size = 256
    pen = Pen(size, size, size, -0.5, -0.5)
    pen.flat(INK, circle(0, 0, 0.495))
    pen.flat(MILK, circle(0, 0, 0.465))
    pen.flat(WHITE, circle(0, 0, 0.5 * TIP_EDGE))
    faint = mix(WHITE, INK, 0.22)
    far = 0.5 * TIP_EDGE
    near = 0.07
    pen.flat(faint, ("line", circle(0, 0, far), 0.012), ("line", circle(0, 0, near), 0.012))
    pen.flat(faint, *[("line", [(x * near, y * near), (x * far, y * far)], 0.01) for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))])
    return pen.done()


def bead():
    """쿠션을 세는 알이자 이긴 구슬 (지름 1). 흰 그림이라 화면이 색을 입힌다. 철사가 드나드는 양옆의 구멍이 비스듬히 보인다."""
    size = 96
    pen = Pen(size, size, size, -0.5, -0.5)
    pen.flat(INK, circle(0, 0, 0.47))
    face = circle(0, 0, 0.385)
    pen.flat(WHITE, face)
    pen.flat(mix(WHITE, INK, 0.3), circle(-0.36, 0, 0.085, 0.15), circle(0.36, 0, 0.085, 0.15), clip=pen.mask(face))
    return pen.done()


TABLE_PIVOT = [EDGE / (WIDTH + 2 * EDGE), EDGE / (LENGTH + 2 * EDGE)]


def entry(name, draw, ppu, pivot=None, group="Carom"):
    return {"name": "SPR_Carom_" + name, "group": group, "pivot": pivot or [0.5, 0.5], "ppu": ppu, "draw": draw}


def dressed(name, colors):
    """다른 천의 당구대. 한 장이 아틀라스 한 쪽이라 천마다 묶음이 따로다 (pool_table.py 와 같다)."""
    return entry("Table" + name, lambda: table(colors), PPU, TABLE_PIVOT, "CaromCloth" + name)


SPRITES = [
    entry("Table", table, PPU, TABLE_PIVOT),
    entry("BallMine", lambda: ball(rgb("ffffff")), BALL),
    entry("BallRival", lambda: ball(YELLOW), BALL),
    entry("BallRed", lambda: ball(RED), BALL),
    entry("DotMine", lambda: dot(rgb("d9762b"), True), 64),
    entry("DotRival", lambda: dot(rgb("2f62a8"), False), 64),
    entry("DotRed", lambda: dot(rgb("ffd8c4"), True), 64),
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
] + [dressed(name, colors) for name, colors in CLOTHS.items()]
