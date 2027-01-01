"""타이틀의 창가 (허브 §12): 벽과 굽도리, 창의 겉틀과 창짝, 창턱, 큐걸이, 벽시계와 바늘, 창에 건 팻말, 이름 칠판의 끈.

불을 끄고 문을 닫은 가게다. 색은 불을 켠 낮의 색으로 그리고, 어두운 정도와 빛깔은 화면이 하늘마다 입힌다 (TitleRoom).
밑의 당구대와 공은 놀이의 그림을 그대로 쓴다. 단위는 pt 이고 3 px 이 1 pt 다.
"""
import math

from pool_pen import INK, Pen, circle, rgb, rounded
from pool_table import CREAM, WOOD, WOOD_LIGHT

PT = 3
LINE = 1.7
DARK = rgb("8f5b40")


def pen(width, height, under=INK):
    return Pen(width * PT, height * PT, PT, under=under)


def box(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def wall():
    """되풀이하는 벽지: 옅은 세로줄 둘. 폭과 높이가 되풀이되어도 이음매가 안 보인다."""
    base, stripe = rgb("eadfc6"), rgb("e2d4b7")
    p = pen(32, 32, base)
    p.flat(base, box(-1, -1, 33, 33))
    p.flat(stripe, box(6, -1, 10, 33), box(13, -1, 14.4, 33))
    return p.done()


def skirt():
    """벽의 아랫단: 널빤지를 세워 댄 띠와 굽도리. 옆으로 되풀이한다."""
    p = pen(32, 60, WOOD)
    p.flat(WOOD, box(-1, -1, 33, 61))
    p.flat(WOOD_LIGHT, box(-1, 47, 33, 61))
    p.flat(INK, box(-1, 58.4, 33, 61), box(-1, 45.6, 33, 47.2))
    p.flat(DARK, box(15.3, 0, 16.7, 45.6))
    p.flat(DARK, box(-1, -1, 33, 9))
    p.flat(INK, box(-1, 8.4, 33, 10))
    return p.done()


def base():
    """벽과 마루 사이의 굽도리. 옆으로 되풀이한다."""
    p = pen(32, 14, WOOD)
    p.flat(WOOD, box(-1, -1, 33, 15))
    p.flat(WOOD_LIGHT, box(-1, 9, 33, 15))
    p.flat(INK, box(-1, 12.4, 33, 15), box(-1, -1, 33, 1.6))
    return p.done()


def frame():
    """벽에 박힌 창틀. 가운데는 비어 있고 창짝이 그 안에서 오르내린다. 늘여 쓴다 (테 14 pt)."""
    p = pen(48, 48)
    p.flat(INK, rounded(0, 0, 48, 48, 4))
    p.flat(WOOD, rounded(LINE, LINE, 48 - LINE, 48 - LINE, 3))
    p.flat(WOOD_LIGHT, box(LINE, 41, 48 - LINE, 48 - LINE))
    p.flat(INK, box(9.4, 9.4, 38.6, 38.6))
    im = p.done()
    im.paste((*INK[:3], 0), (11 * PT, 11 * PT, 37 * PT, 37 * PT))
    return im


def sash():
    """창짝. 가운데가 유리다. 늘여 쓴다 (테 8 pt)."""
    p = pen(32, 32)
    p.flat(INK, box(0, 0, 32, 32))
    p.flat(WOOD_LIGHT, box(LINE, LINE, 32 - LINE, 32 - LINE))
    p.flat(INK, box(7.3, 7.3, 24.7, 24.7))
    im = p.done()
    im.paste((*INK[:3], 0), (9 * PT, 9 * PT, 23 * PT, 23 * PT))
    return im


def rack(width=78, height=150):
    """큐걸이: 위아래의 나무 받침에 큐 넷. 고양이는 큐를 쓰지 않으니 밤새 그대로 걸려 있다."""
    p = pen(width, height)
    low, high = 12, 116
    p.inked(WOOD, LINE, rounded(4, low - 8, width - 4, low + 5, 3))
    p.flat(WOOD_LIGHT, rounded(5.5, low, width - 5.5, low + 4, 1.5))
    for i, (butt, wrap) in enumerate((("6b4032", "d9674f"), ("3f4a5c", "e9c46a"), ("7a4a34", "7fb09f"), ("4c3b52", "f3e7cf"))):
        x = 13 + i * 17.4
        top = high + (26, 22, 27, 23)[i]
        p.inked(rgb("f0d9ae"), LINE, [(x - 2.6, low + 5), (x + 2.6, low + 5), (x + 1.5, top), (x - 1.5, top)])
        p.flat(rgb(butt), [(x - 2.6, low + 5), (x + 2.6, low + 5), (x + 2.2, low + 43), (x - 2.2, low + 43)])
        p.flat(rgb(wrap), box(x - 2.45, low + 20, x + 2.45, low + 27))
        p.flat(CREAM, box(x - 1.6, top - 6, x + 1.6, top - 3.4))
        p.flat(rgb("5aa6d0"), box(x - 1.5, top - 3.4, x + 1.5, top))
    p.inked(WOOD, LINE, rounded(4, high - 6, width - 4, high + 6, 3))
    p.flat(WOOD_LIGHT, rounded(5.5, high + 1, width - 5.5, high + 5, 1.5))
    return p.done()


def clock(size=54):
    """벽시계. 긴 바늘은 늘 열두 시고 짧은 바늘은 화면이 지금 시각으로 돌린다."""
    p = pen(size, size)
    m = size / 2
    p.inked(WOOD, LINE, circle(m, m, m - 2.2))
    p.inked(CREAM, LINE * 0.8, circle(m, m, m - 7))
    for i in range(12):
        a = math.radians(30 * i)
        near, far = (13.5 if i % 3 == 0 else 15.4), 17.2
        p.flat(INK, ("line", [(m + near * math.sin(a), m + near * math.cos(a)), (m + far * math.sin(a), m + far * math.cos(a))], 2 if i % 3 == 0 else 1.2))
    p.flat(INK, ("line", [(m, m), (m, m + 13.4)], 1.9))
    return p.done()


def clock_hand():
    """짧은 바늘. 피벗이 시계의 한가운데다."""
    p = pen(12, 24)
    p.flat(INK, ("line", [(6, 6), (6, 15)], 3), circle(6, 6, 3), [(2.6, 14), (9.4, 14), (6, 20)])
    return p.done()


def sign():
    """창에 건 팻말: 달과 잠. 글자가 없어서 어느 말로도 "닫았다" 다."""
    p = pen(58, 60)
    p.flat(INK, ("line", [(10, 32), (29, 55), (48, 32)], 1.6))
    p.inked(rgb("8a8078"), LINE * 0.7, circle(29, 55, 2.4))
    p.inked(WOOD, LINE, rounded(4, 5, 54, 34, 6))
    p.flat(rgb("333d39"), rounded(7.4, 8.4, 50.6, 30.6, 4))
    moon = p.mask(circle(22, 19.5, 8))
    from PIL import ImageChops
    p.flat(rgb("ffe08a"), circle(22, 19.5, 8), clip=ImageChops.multiply(moon, ImageChops.invert(p.mask(circle(26, 21.6, 7)))))
    for x, y, s in ((32.5, 14.5, 4.6), (40.5, 20, 6)):
        z = [(x, y + s), (x + s, y + s), (x, y), (x + s, y)]
        p.flat(rgb("f5f1e4"), *[("line", z[i:i + 2], 1.7) for i in range(3)])
    return p.done()


def cord():
    """이름 칠판을 매단 끈과 고리. 위로는 화면 밖까지 늘인다."""
    p = pen(12, 24)
    p.flat(INK, box(4.2, 6, 7.8, 25))
    p.flat(rgb("e6d3ab"), box(5.2, 6, 6.8, 25))
    p.inked(rgb("e9c46a"), LINE * 0.8, circle(6, 5.5, 3.4))
    p.flat(WOOD, circle(6, 5.5, 1.4))
    return p.done()


def title(name, draw, pivot=(0.5, 0.5), border=None, tiled=False):
    entry = {"name": "SPR_Title_" + name, "group": "Title", "pivot": list(pivot), "ppu": 100 * PT, "draw": draw}
    if border:
        entry["border"] = [side * PT for side in border]
    if tiled:
        entry["tiled"] = True
    return entry


SPRITES = [
    title("Wall", wall, tiled=True),
    title("Skirt", skirt, tiled=True),
    title("Base", base, tiled=True),
    title("Frame", frame, border=(14, 14, 14, 14)),
    title("Sash", sash, border=(10, 10, 10, 10)),
    title("Rack", rack),
    title("Clock", clock),
    title("ClockHand", clock_hand, (0.5, 0.25)),
    title("Sign", sign, (0.5, 55 / 60)),
    title("Cord", cord, (0.5, 5.5 / 24), border=(0, 12, 0, 6)),
]
