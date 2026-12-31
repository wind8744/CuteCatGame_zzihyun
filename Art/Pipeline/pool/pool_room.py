"""당구장: 창밖의 하늘 넷, 창턱, 마루, 칠판, 세기 띠, 창턱의 초크.

하늘은 아래 가장자리를 창턱에 맞추고 화면 폭을 덮게 키운다. 태블릿에서는 아래 4분의 1만 보이므로 지붕이 거기 있고,
폰에서는 칠판의 위가 보이므로 달이 그 높이에 있다.
"""
import random

from PIL import ImageChops

from pool_pen import INK, Pen, circle, rgb, rounded, smooth

# 넷이 2048 아틀라스 한 장에 두 줄로 든다 (사이 여백까지)
SKY_WIDTH, SKY_HEIGHT = 1000, 500


def sky(bands, roof, window, moon=None, stars=0, rain=False, seed=1, is_still=False):
    """bands 는 위에서 아래로 하늘의 색 넷. is_still 이면 빗줄기만 뺀다 (지붕은 같은 자리에 있다)."""
    chance = random.Random(seed)
    pen = Pen(SKY_WIDTH, SKY_HEIGHT, SKY_HEIGHT, 0.0, 0.0, bands[0])
    pen.flat(bands[0], [(0, 0), (2, 0), (2, 1), (0, 1)])
    for color, top in zip(bands[1:], (0.66, 0.40, 0.22)):
        edge = smooth([(x * 0.2 - 0.2, top + (0.022 if x % 2 else -0.022)) for x in range(13)])
        pen.flat(color, edge + [(2.2, 0), (-0.2, 0)])
    for _ in range(stars):
        x, y = chance.uniform(0.02, 1.98), chance.uniform(0.2, 0.98)
        pen.flat(rgb("fff3c4"), circle(x, y, chance.choice((0.004, 0.006, 0.008)), count=12))
    if moon:
        x, y, far, color, is_crescent = moon
        away = ImageChops.invert(pen.mask(circle(x + far * 0.45, y + far * 0.2, far * 0.85))) if is_crescent else None
        pen.flat(color, circle(x, y, far), clip=away)
    if rain:
        for _ in range(170):
            x, y = chance.uniform(0, 2.1), chance.uniform(0.05, 1)
            if is_still:
                continue
            pen.flat(rgb("a9bccf"), ("line", [(x, y), (x - 0.018, y - 0.05)], 0.0045))
    x = -0.05
    while x < 2.0:
        wide = chance.uniform(0.13, 0.22)
        tall = chance.uniform(0.07, 0.135)
        pen.flat(roof, [(x, 0), (x + wide, 0), (x + wide, tall), (x + wide / 2, tall + 0.035), (x, tall)])
        if window and chance.random() < 0.6:
            u = x + wide * chance.uniform(0.3, 0.6)
            pen.flat(window, [(u, tall - 0.045), (u + 0.022, tall - 0.045), (u + 0.022, tall - 0.015), (u, tall - 0.015)])
        x += wide

    # 창살
    for x in (0.43, 1.57):
        pen.inked(rgb("a06d50"), 0.006, [(x - 0.013, -0.1), (x + 0.013, -0.1), (x + 0.013, 1.1), (x - 0.013, 1.1)])
    return pen.done()


def dusk():
    return sky([rgb("5b5a9e"), rgb("8b6fb3"), rgb("d58bab"), rgb("f7b48f")], rgb("4a3f66"), rgb("ffe08a"), (1.66 + 0.05, 0.60, 0.075, rgb("fff0bd"), False), 14, seed=3)


def night():
    return sky([rgb("1f2750"), rgb("28336a"), rgb("33407c"), rgb("3e4c8a")], rgb("161a38"), rgb("ffd66e"), (0.24, 0.62, 0.08, rgb("fff0bd"), True), 70, seed=5)


def rainy(is_still=False):
    return sky([rgb("48566b"), rgb("536379"), rgb("5f7087"), rgb("6c7d93")], rgb("333e50"), rgb("e8cf8d"), None, 0, True, 7, is_still)


def dawn():
    return sky([rgb("6fa3cf"), rgb("8cbadb"), rgb("b3d3e0"), rgb("f4dccb")], rgb("587292"), None, (1.72, 0.60, 0.06, rgb("e9f3f6"), True), 6, seed=9)


def sill():
    pen = Pen(96, 96, 96)
    pen.inked(rgb("b27a58"), 0.05, [(-0.2, 0.12), (1.2, 0.12), (1.2, 0.86), (-0.2, 0.86)])
    pen.flat(rgb("cc9670"), [(-0.2, 0.60), (1.2, 0.60), (1.2, 0.86), (-0.2, 0.86)])
    return pen.done()


def floor():
    """마루의 되풀이하는 조각. 옅어서 여백의 표시를 묻지 않는다."""
    base, seam = rgb("f0e2c8"), rgb("e2cfae")
    pen = Pen(256, 256, 256, 0.0, 0.0, base)
    pen.flat(base, [(0, 0), (1, 0), (1, 1), (0, 1)])
    for i in range(4):
        x = i / 4 + 0.125
        pen.flat(seam, [(x - 0.006, 0), (x + 0.006, 0), (x + 0.006, 1), (x - 0.006, 1)])
        y = (0.2, 0.7, 0.45, 0.95)[i]
        pen.flat(seam, [(x, y - 0.006), (x + 0.25, y - 0.006), (x + 0.25, y + 0.006), (x, y + 0.006)])
        if i == 3:
            pen.flat(seam, [(0, y - 0.006), (0.125, y - 0.006), (0.125, y + 0.006), (0, y + 0.006)])
    return pen.done()


def board():
    """나무 테의 칠판. 늘여 쓴다."""
    pen = Pen(96, 96, 96)
    pen.flat(INK, rounded(0.005, 0.005, 0.995, 0.995, 0.24))
    pen.flat(rgb("b27a58"), rounded(0.045, 0.045, 0.955, 0.955, 0.205))
    pen.flat(INK, rounded(0.115, 0.115, 0.885, 0.885, 0.15))
    pen.flat(rgb("333d39"), rounded(0.145, 0.145, 0.855, 0.855, 0.125))
    return pen.done()


def band():
    """세기 띠의 나무 홈. 늘여 쓴다."""
    pen = Pen(96, 96, 96)
    pen.flat(INK, rounded(0.005, 0.005, 0.995, 0.995, 0.45))
    pen.flat(rgb("b27a58"), rounded(0.05, 0.05, 0.95, 0.95, 0.42))
    pen.flat(rgb("333d39"), rounded(0.13, 0.13, 0.87, 0.87, 0.36))
    return pen.done()


# 초크의 색 다섯 (허브 §10.3): 바른 면과 파인 데. 발자국과 가루는 이보다 옅다 (게임의 PoolPalette.ChalkOf).
CHALKS = {
    "Pink": ("f59bbb", "d97a9c"),
    "Orange": ("ffae5e", "e08c3c"),
    "Yellow": ("ffdc6b", "dfb743"),
    "White": ("f5f1e4", "d3cdbb"),
}


def chalk(top="7fc4e8", worn="5aa6d0"):
    """창턱에 놓인 초크."""
    pen = Pen(96, 96, 96)
    pen.inked(rgb("f3e7cf"), 0.05, rounded(0.12, 0.08, 0.88, 0.80, 0.08))
    pen.inked(rgb(top), 0.05, rounded(0.12, 0.62, 0.88, 0.90, 0.08))
    pen.flat(rgb(worn), circle(0.5, 0.78, 0.16, 0.05))
    return pen.done()


def sash():
    """창짝의 나무 틀. 가운데는 비어 하늘이 보인다. 늘여 쓴다."""
    pen = Pen(96, 96, 96)
    pen.flat(INK, rounded(0.005, 0.005, 0.995, 0.995, 0.06))
    pen.flat(rgb("cc9670"), rounded(0.04, 0.04, 0.96, 0.96, 0.04))
    pen.flat(INK, rounded(0.165, 0.165, 0.835, 0.835, 0.03))
    whole = pen.done()
    whole.paste((*INK[:3], 0), (19, 19, 77, 77))
    return whole


def room(name, draw, ppu, pivot=(0.5, 0.5), border=None, tiled=False, group="Room"):
    entry = {"name": "SPR_" + name, "group": group, "pivot": list(pivot), "ppu": ppu, "draw": draw}
    if border:
        entry["border"] = border
    if tiled:
        entry["tiled"] = True
    return entry


SPRITES = [
    room("Sky_Dusk", dusk, SKY_WIDTH, (0.5, 0.0), group="Sky"),
    room("Sky_Night", night, SKY_WIDTH, (0.5, 0.0), group="Sky"),
    room("Sky_Rain", rainy, SKY_WIDTH, (0.5, 0.0), group="Sky"),
    room("Sky_RainStill", lambda: rainy(True), SKY_WIDTH, (0.5, 0.0), group="Sky"),
    room("Sky_Dawn", dawn, SKY_WIDTH, (0.5, 0.0), group="Sky"),
    room("Room_Sill", sill, 96, border=[8, 0, 8, 0]),
    room("Room_Board", board, 96, border=[30, 30, 30, 30]),
    room("Room_Band", band, 96, border=[45, 45, 45, 45]),
    room("Room_Chalk", chalk, 96),
    room("Room_Sash", sash, 96, border=[22, 22, 22, 22]),
    room("Room_Floor", floor, 512, tiled=True),
] + [room("Room_Chalk" + name, lambda top=top, worn=worn: chalk(top, worn), 96) for name, (top, worn) in CHALKS.items()]
