"""당구장: 창밖의 하늘 넷과 골목의 지붕, 창살, 창턱, 마루, 칠판, 세기 띠, 창턱의 초크.

하늘은 아래 가장자리를 창턱에 맞추고 화면 폭을 덮게 키운다. 태블릿에서는 아래 4분의 1만 보이므로 지붕이 거기 있고,
폰에서는 칠판의 위가 보이므로 달이 그 높이에 있다. 달은 따로 있는 그림이다: 칠판에 걸려 조금만 보일 화면에서는 뺀다.
"""
import math
import random

from PIL import ImageChops

from pool_pen import INK, Pen, circle, mix, rgb, rounded, smooth

# 넷이 2048 아틀라스 한 장에 두 줄로 든다 (사이 여백까지)
SKY_WIDTH, SKY_HEIGHT = 1000, 500


def sky(bands, roof, window, moon=None, stars=0, rain=False, seed=1, is_still=False):
    """bands 는 위에서 아래로 하늘의 색 넷. moon 의 자리에는 별이 없다. is_still 이면 빗줄기만 뺀다 (지붕은 같은 자리에 있다)."""
    chance = random.Random(seed)
    pen = Pen(SKY_WIDTH, SKY_HEIGHT, SKY_HEIGHT, 0.0, 0.0, bands[0])
    pen.flat(bands[0], [(0, 0), (2, 0), (2, 1), (0, 1)])
    for color, top in zip(bands[1:], (0.66, 0.40, 0.22)):
        edge = smooth([(x * 0.2 - 0.2, top + (0.022 if x % 2 else -0.022)) for x in range(13)])
        pen.flat(color, edge + [(2.2, 0), (-0.2, 0)])
    for _ in range(stars):
        x, y, far = chance.uniform(0.02, 1.98), chance.uniform(0.36, 0.98), chance.choice((0.004, 0.006, 0.008))
        if not moon or math.hypot(x - moon[0], y - moon[1]) > moon[2] * 1.5:
            pen.flat(rgb("fff3c4"), circle(x, y, far, count=12))
    if rain:
        for _ in range(170):
            x, y = chance.uniform(0, 2.1), chance.uniform(0.05, 1)
            if is_still:
                continue
            pen.flat(rgb("a9bccf"), ("line", [(x, y), (x - 0.018, y - 0.05)], 0.0045))
    town(pen, roof, window, bands[-1], chance)
    return pen.done()


# 하늘마다의 달: 자리와 반지름 (하늘의 높이가 1), 색, 초승달인가
MOONS = {
    "Dusk": (1.66 + 0.05, 0.60, 0.075, rgb("fff0bd"), False),
    "Night": (0.24, 0.62, 0.08, rgb("fff0bd"), True),
    "Dawn": (1.72, 0.60, 0.06, rgb("e9f3f6"), True),
}
MOON_SIZE = 96


def moon_corner(name):
    """달 그림의 왼아래가 하늘 그림의 어디인가 (픽셀)."""
    return tuple(round(at * SKY_HEIGHT - MOON_SIZE / 2) for at in MOONS[name][:2])


def moon(name):
    x, y, far, color, is_crescent = MOONS[name]
    left, bottom = moon_corner(name)
    pen = Pen(MOON_SIZE, MOON_SIZE, SKY_HEIGHT, left / SKY_HEIGHT, bottom / SKY_HEIGHT, color)
    away = ImageChops.invert(pen.mask(circle(x + far * 0.45, y + far * 0.2, far * 0.85))) if is_crescent else None
    pen.flat(color, circle(x, y, far), clip=away)
    return pen.done()


def moon_entry(name):
    """피벗이 하늘의 피벗 (아래의 한가운데) 과 같은 자리라, 하늘과 같은 자리와 크기로 놓으면 제자리에 뜬다."""
    left, bottom = moon_corner(name)
    return room("Moon_" + name, lambda: moon(name), SKY_WIDTH, ((SKY_WIDTH / 2 - left) / MOON_SIZE, -bottom / MOON_SIZE), group="Sky")


def town(pen, roof, window, air, chance):
    """가게 앞 골목의 지붕들: 뒷줄은 하늘에 반쯤 묻힌 언덕 동네, 앞줄은 박공집과 옥상집, 전봇대와 늘어진 전깃줄."""
    far = mix(roof, air, 0.55)
    x = -0.03
    while x < 2.0:
        wide = chance.uniform(0.09, 0.15)
        tall = 0.125 + 0.035 * math.sin(x * 4.1 + 0.6) + chance.uniform(0, 0.02)
        if chance.random() < 0.55:
            pen.flat(far, [(x, 0), (x + wide, 0), (x + wide, tall), (x + wide / 2, tall + 0.03), (x, tall)])
        else:
            pen.flat(far, [(x, 0), (x + wide, 0), (x + wide, tall + 0.012), (x, tall + 0.012)])
        x += wide - 0.004
    ground = mix(roof, INK, 0.25)
    x, k = -0.06, 0
    while x < 2.0:
        wide = chance.uniform(0.17, 0.25)
        tall = chance.uniform(0.055, 0.095)
        if k % 3 != 1:
            eave = 0.012
            pen.flat(roof, [(x, 0), (x + wide, 0), (x + wide, tall), (x, tall)])
            pen.flat(ground, [(x - eave, tall - 0.004), (x + wide + eave, tall - 0.004), (x + wide * 0.62, tall + 0.05), (x + wide * 0.38, tall + 0.05)])
        else:
            # 옥상집: 난간과 물탱크와 안테나
            top = tall + 0.03
            pen.flat(roof, [(x, 0), (x + wide, 0), (x + wide, top), (x, top)])
            pen.flat(ground, [(x - 0.006, top), (x + wide + 0.006, top), (x + wide + 0.006, top + 0.012), (x - 0.006, top + 0.012)])
            tank = x + wide * 0.3
            pen.flat(ground, *[("line", [(tank + d, top), (tank + d, top + 0.03)], 0.005) for d in (-0.022, 0.022)])
            pen.flat(roof, rounded(tank - 0.032, top + 0.024, tank + 0.032, top + 0.066, 0.01))
            mast = x + wide * 0.76
            pen.flat(ground, ("line", [(mast, top), (mast, top + 0.075)], 0.0045), *[("line", [(mast - d, top + h), (mast + d, top + h)], 0.004) for d, h in ((0.026, 0.055), (0.018, 0.068))])
        if window:
            for share in (0.24, 0.6):
                if chance.random() < 0.62:
                    u = x + wide * share
                    pen.flat(window, [(u, tall - 0.05), (u + 0.028, tall - 0.05), (u + 0.028, tall - 0.02), (u, tall - 0.02)])
                    pen.flat(roof, ("line", [(u + 0.014, tall - 0.055), (u + 0.014, tall - 0.015)], 0.004))
        x += wide + 0.004
        k += 1
    poles = (0.655, 1.415)
    hang = [(-0.1, 0.262)] + [(x, 0.262) for x in poles] + [(2.1, 0.262)]
    for drop in (0.0, 0.026):
        for (x0, y0), (x1, y1) in zip(hang, hang[1:]):
            wire = [(x0 + (x1 - x0) * i / 16, y0 - drop - 0.05 * 4 * (i / 16) * (1 - i / 16)) for i in range(17)]
            pen.flat(ground, ("line", wire, 0.0034))
    for x in poles:
        pen.flat(ground, [(x - 0.0075, 0), (x + 0.0075, 0), (x + 0.0055, 0.29), (x - 0.0055, 0.29)])
        for y, half in ((0.262, 0.04), (0.236, 0.03)):
            pen.flat(ground, ("line", [(x - half, y), (x + half, y)], 0.008))
        pen.flat(ground, rounded(x + 0.006, 0.17, x + 0.034, 0.215, 0.006))


def mullion():
    """칠판 뒤 큰 창의 창살. 하늘과 창밖의 고양이보다 앞이다. 위아래로 늘인다."""
    pen = Pen(24, 96, 96)
    pen.flat(INK, [(0, -1), (0.25, -1), (0.25, 2), (0, 2)])
    pen.flat(rgb("a06d50"), [(0.045, -1), (0.205, -1), (0.205, 2), (0.045, 2)])
    return pen.done()


def dusk():
    return sky([rgb("5b5a9e"), rgb("8b6fb3"), rgb("d58bab"), rgb("f7b48f")], rgb("4a3f66"), rgb("ffe08a"), MOONS["Dusk"], 14, seed=3)


def night():
    return sky([rgb("1f2750"), rgb("28336a"), rgb("33407c"), rgb("3e4c8a")], rgb("161a38"), rgb("ffd66e"), MOONS["Night"], 70, seed=5)


def rainy(is_still=False):
    return sky([rgb("48566b"), rgb("536379"), rgb("5f7087"), rgb("6c7d93")], rgb("333e50"), rgb("e8cf8d"), None, 0, True, 7, is_still)


def dawn():
    return sky([rgb("6fa3cf"), rgb("8cbadb"), rgb("b3d3e0"), rgb("f4dccb")], rgb("587292"), None, MOONS["Dawn"], 6, seed=9)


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
    moon_entry("Dusk"),
    moon_entry("Night"),
    moon_entry("Dawn"),
    room("Room_Sill", sill, 96, border=[8, 0, 8, 0]),
    room("Room_Board", board, 96, border=[30, 30, 30, 30]),
    room("Room_Band", band, 96, border=[45, 45, 45, 45]),
    room("Room_Chalk", chalk, 96),
    room("Room_Sash", sash, 96, border=[22, 22, 22, 22]),
    room("Room_Mullion", mullion, 96, border=[0, 8, 0, 8]),
    room("Room_Floor", floor, 512, tiled=True),
] + [room("Room_Chalk" + name, lambda top=top, worn=worn: chalk(top, worn), 96) for name, (top, worn) in CHALKS.items()]
