"""마당 (홀 10–18): 한낮. 연두 잔디, 하얀 울타리, 산울타리 테, 하늘색 테라스.

바닥의 무늬에는 먹선도 흰 점도 쓰지 않는다: 먹선은 부딪치는 것, 흰 점은 공의 길이다. 꽃은 옅은 노랑이다.
"""
import math

import numpy as np

import golf_zones as zones
from golf_kit import CREAM, INK, OL, PAD, SS, Art, blob, curve, ell, mix, paw, rect, sprite, strokes

LAWN, LAWN_D, LAWN_L = "#b9d980", "#abce74", "#c6e292"
TUFT, PETAL = "#95bd60", "#f7ec9c"
TILE, TILE_D, TILE_L = "#a9d2df", "#98c5d5", "#bcdfe9"
HEDGE, HEDGE_D, HEDGE_L = "#6fae66", "#558f55", "#8cc67c"
FENCE, FENCE_D = "#fdfbf3", "#cfd8d6"
LEAF = curve([(-19, 0), (0, -10), (19, 0), (0, 10)], closed=True, n=6)
SKY, SKY_L = "#cdeaf6", "#ffffff"
SHADE = "#4f7a3c"
CLAY, CLAY_D, CLAY_L = "#d98a68", "#b96c4f", "#eaa788"
WOOD, WOOD_D = "#d9ad7c", "#ad8052"


def floor(a, m, box, rng):
    """깎은 잔디: 넓은 가로 띠와 풀포기, 노란 꽃."""
    x0, y0, x1, y1 = box
    a.flat(m, LAWN)
    wide = 96
    y = y0 - float(rng.integers(0, wide))
    i = 0
    while y < y1:
        if i % 2:
            edge = [(x, y + 3.5 * math.sin(x / 41 + i)) for x in np.arange(x0 - 20, x1 + 40, 14)]
            back = [(x, y + wide + 3.5 * math.sin(x / 41 + i + 1)) for x in np.arange(x1 + 30, x0 - 30, -14)]
            a.flat(a.shape(edge + back), LAWN_L, clip=m)
        y += wide
        i += 1
    area = (x1 - x0) * (y1 - y0)
    lines = []
    for _ in range(int(area / 11500)):
        x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
        for dx, h in ((-7, 9), (0, 14), (7, 10)):
            lines.append([(x + dx * 0.5, y), (x + dx, y - h)])
    if lines:
        a.flat(strokes(a, lines, 2.4), TUFT, 0.8, clip=m)
    petals, hearts = [], []
    for _ in range(int(area / 42000)):
        x, y = rng.uniform(x0 + 30, x1 - 30), rng.uniform(y0 + 30, y1 - 30)
        for k in range(5):
            t = 2 * math.pi * k / 5 + x
            petals.append(ell(x + 5.2 * math.cos(t), y + 5.2 * math.sin(t), 3.9, n=14))
        hearts.append(ell(x, y, 2.8, n=12))
    if petals:
        a.flat(a.shape(*petals), PETAL, clip=m)
        a.flat(a.shape(*hearts), "#d9ae3e", clip=m)


def light(a, m, runs, rng):
    """한낮의 나무 그늘: 위쪽 한 구석에 잎 그림자가 어른거린다. 구역으로 보이지 않게 아주 옅다."""
    ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    x0, x1, y0 = xs[0] / SS - PAD, xs[-1] / SS - PAD, ys[0] / SS - PAD
    right = rng.random() < 0.5
    out = []
    for _ in range(46):
        r, t = 215 * math.sqrt(rng.random()), rng.uniform(0, math.pi / 2)
        x, y = r * math.cos(t), r * 0.86 * math.sin(t)
        cx, cy, t = (x1 - x) if right else (x0 + x), y0 + y, rng.uniform(0, math.pi)
        out.append([(cx + u * math.cos(t) - v * math.sin(t), cy + u * math.sin(t) + v * math.cos(t)) for u, v in LEAF])
    a.flat(a.shape(*out), SHADE, 0.13, clip=m)


def high_wall(a, m, segs):
    """높은 벽: 하얀 울타리. 널의 이음매와 기둥이 보인다."""
    a.flat(m, INK)
    inner = a.flat(a.grow(m, -OL), FENCE)
    for x, y, n, deg in segs:
        a.push(x, y, deg)
        k = max(1, round(n / 52))
        a.flat(a.shape(rect(0, 3.0, n, 12)), FENCE_D, clip=inner)
        a.flat(a.shape(*[rect(n * i / k - 1.1, -12, n * i / k + 1.1, 12) for i in range(1, k)]) if k > 1 else np.zeros_like(m), "#9fb0ae", clip=inner)
        a.pop()


def low_wall(a, m, seg, rng):
    """낮은 것: 한 줄로 놓은 벽돌 화단 턱. 틈새로 풀잎과 꽃이 삐져나온다 (먹선이 없어 부딪칠 것이 아니다)."""
    x, y, length, deg = seg
    a.push(x, y, deg)
    out = []
    for u in np.arange(6, length, 34):
        for s in (-1, 1):
            q = u + rng.uniform(-6, 6)
            for d in (-5, 0, 5):
                out.append([(q + d - 2.6, 0), (q + d * 2.1, s * (19 + rng.uniform(-3, 3))), (q + d + 2.6, 0)])
    a.flat(a.shape(*out, r=0.5), HEDGE, 0.95)
    a.pop()
    low_blocks(a, m, seg, (CLAY, CLAY_L, mix(CLAY, CLAY_D, 0.4)), CLAY_D, (44, 38, 48, 41), "#5a3226")


def low_blocks(a, m, seg, colors, dark, sizes, ink):
    """낮은 것의 몸: 모서리가 둥근 토막들. 토막 사이가 벌어지고 선이 가늘어 이어진 벽과 갈린다."""
    x, y, length, deg = seg
    a.flat(m, ink)
    inner = a.grow(m, -2.6)
    a.push(x, y, deg)
    at, k = -10.0, 0
    while at < length + 10:
        w = min(sizes[k % len(sizes)], length + 10 - at)
        if length + 10 - at - w < 16:
            w = length + 10 - at
        a.flat(a.shape(rect(at + 1.5, -7.6, at + w - 1.5, 7.6, 4)), colors[k % len(colors)], clip=inner)
        a.flat(a.shape(rect(at + 5, 3.4, at + w - 5, 6.2, 1.4)), dark, 0.6, clip=inner)
        at, k = at + w, k + 1
    a.pop()


def rim_paint(a, m, path, rng):
    """방을 두르는 산울타리: 잎 뭉치와 노란 꽃."""
    arcs, spots, flowers = [], [], []
    for i in range(0, len(path), 13):
        x, y = path[i]
        arcs.append(ell(x + rng.uniform(-3, 3), y + rng.uniform(-3, 3), 7.5, 6, 10, 200, 340))
        if i % 26 == 0:
            spots.append(blob(x + rng.uniform(-6, 6), y + rng.uniform(-6, 6), 6, 4.6, int(rng.integers(1, 9999)), n=7))
        if rng.random() < 0.12:
            flowers.append(ell(x + rng.uniform(-4, 4), y + rng.uniform(-4, 4), 3.8, n=12))
    a.flat(a.shape(*spots), HEDGE_L, clip=m)
    a.flat(strokes(a, arcs, 2.6), HEDGE_D, clip=m)
    if flowers:
        a.flat(a.shape(*flowers), PETAL, clip=m)


def block_paint(a, m, rng):
    """벽으로 둘러싸인 덩이: 꽃이 가득한 화단."""
    x0, y0, x1, y1 = zones.box_of(m)
    n = int((x1 - x0) * (y1 - y0))
    spot = lambda: (rng.uniform(x0, x1), rng.uniform(y0, y1))
    a.flat(a.shape(*[blob(*spot(), 15, 12, int(rng.integers(1, 9999)), n=7) for _ in range(n // 900 + 1)]), HEDGE_L, 0.8, clip=m)
    a.flat(strokes(a, [ell(*spot(), 9, 7, 10, 200, 340) for _ in range(n // 700 + 1)], 2.6), HEDGE_D, clip=m)
    for color in (PETAL, "#f3b59a", "#c9b8ea"):
        petals, hearts = [], []
        for _ in range(n // 5200 + 1):
            x, y = spot()
            petals += [ell(x + 6.4 * math.cos(1.2566 * k), y + 6.4 * math.sin(1.2566 * k), 5, n=14) for k in range(5)]
            hearts.append(ell(x, y, 3.4, n=12))
        a.flat(a.shape(*petals), color, clip=m)
        a.flat(a.shape(*hearts), "#d9ae3e", clip=m)


def face(a, m, runs):
    """북쪽: 하늘과 나무 우듬지, 그 앞의 하얀 말뚝 울타리."""
    a.flat(m, SKY)


def on_face(a, runs, y, tall, rng):
    out = []
    b = y + tall
    for x0, x1 in runs:
        w = x1 - x0
        clip = a.shape(rect(x0 + 2.2, y + 2.2, x1 - 2.2, b))
        for _ in range(max(1, int(w / 260))):  # 구름
            cx, cy = rng.uniform(x0 + 40, x1 - 40), y + rng.uniform(15, 24)
            a.flat(a.shape(ell(cx - 16, cy + 3, 15, 8), ell(cx, cy - 2, 14, 11), ell(cx + 18, cy + 3, 17, 7)), SKY_L, clip=clip)
        x = x0 - 10.0
        bumps = []
        while x < x1 + 20:
            r = rng.uniform(19, 28)
            bumps.append(ell(x, b - 20, r, r * 1.12))
            x += r * 1.25
        top = a.put(a.shape(*bumps, rect(x0 - 20, b - 24, x1 + 20, b + 6)), HEDGE_L, 2.6, HEDGE_D, clip=clip)
        for _ in range(int(w / 34)):
            q, r = rng.uniform(x0 + 8, x1 - 8), rng.uniform(b - 40, b - 12)
            a.lines(ell(q, r, 6, 5, 8, 200, 340), 2.2, HEDGE_D, clip=top)
        n = max(3, round((w - 6) / 24))
        gap = (w - 6) / n
        if w > 230:  # 울타리 너머로 내다보는 해바라기나 새집
            spots = [x0 + w * k for k in (0.2, 0.5, 0.8)]
            keep = [spots[i] for i in rng.permutation(3)[:2]] if w > 420 else [spots[int(rng.integers(0, 3))]]
            for i, sx in enumerate(keep):
                (sunflowers if i == 0 else birdhouse)(a, sx, b, clip)
            out = []
        a.flat(a.shape(rect(x0, b - 25, x1, b - 17), rect(x0, b - 11, x1, b - 3)), INK, clip=clip)
        a.flat(a.shape(rect(x0, b - 23, x1, b - 19), rect(x0, b - 9, x1, b - 5)), FENCE_D, clip=clip)
        for i in range(n):
            c = x0 + 3 + gap * (i + 0.5)
            a.put(a.shape([(c - 6.4, b + 4), (c - 6.4, b - 31), (c, b - 39), (c + 6.4, b - 31), (c + 6.4, b + 4)]), FENCE, 2.6, clip=clip)
    return out


def sunflowers(a, x, b, clip):
    for dx, top, r in ((-22, 50, 11), (4, 60, 13), (28, 46, 10)):
        a.lines([(x + dx, b), (x + dx, b - top)], 5.4, INK, clip=clip)
        a.lines([(x + dx, b), (x + dx, b - top)], 2.4, HEDGE_L, clip=clip)
        petals = [(x + dx + (r if k % 2 == 0 else r * 0.72) * math.cos(math.pi * k / 9), b - top + (r if k % 2 == 0 else r * 0.72) * math.sin(math.pi * k / 9)) for k in range(18)]
        a.put(a.shape(petals, r=0.8), "#f6cf4e", 2.4, clip=clip)
        a.flat(a.shape(ell(x + dx, b - top, r * 0.46)), "#7a5136", clip=clip)


def birdhouse(a, x, b, clip):
    a.lines([(x, b), (x, b - 40)], 7, clip=clip)
    a.lines([(x, b), (x, b - 40)], 3, WOOD, clip=clip)
    a.put(a.shape(rect(x - 15, b - 62, x + 15, b - 36, 2)), "#f4b6a0", 2.6, clip=clip)
    a.put(a.shape([(x - 21, b - 59), (x, b - 74), (x + 21, b - 59)], r=1), "#7fb3cf", 2.6, clip=clip)
    a.flat(a.shape(ell(x, b - 49, 5)), INK, clip=clip)


# ---------- 벽 밖의 물건 ----------

def ground(a, x, y, rx, ry=8):
    a.flat(a.shape(ell(x, y, rx, ry)), INK, 0.2)


def leaves(a, spots, color, vein):
    for x, y, rx, ry, d in spots:
        a.push(x, y, d)
        m = a.put(a.shape(ell(0, 0, rx, ry)), color, 3.2)
        a.lines([(0, -ry * 0.55), (0, ry * 0.7)], 2.0, vein, clip=m)
        a.pop()


def tomato_pot():
    """지지대를 세운 방울토마토 화분."""
    a = Art(116, 176, seed=621, wob=0.6)
    ground(a, 58, 166, 38)
    for x in (34, 82):
        a.lines([(x, 124), (x + (58 - x) * 0.5, 14)], 7)
        a.lines([(x, 124), (x + (58 - x) * 0.5, 14)], 2.8, WOOD)
    leaves(a, ((30, 92, 14, 22, -58), (86, 92, 14, 22, 58), (36, 60, 13, 20, -40), (80, 62, 13, 20, 42), (58, 36, 13, 21, 0), (58, 84, 15, 22, 6)), HEDGE_L, HEDGE_D)
    for x, y in ((42, 78), (74, 80), (62, 58), (46, 104), (78, 106)):
        a.put(a.shape(ell(x, y, 8.4)), "#e2564a", 3)
    a.put(a.shape([(28, 126), (88, 126), (80, 168), (36, 168)], r=5), CLAY)
    a.put(a.shape(rect(22, 116, 94, 134, 6)), CLAY_L)
    return a


def watering_can():
    a = Art(152, 118, seed=622, wob=0.6)
    ground(a, 78, 108, 50, 7)
    a.put(a.line(curve([(98, 40), (140, 34), (136, 80), (104, 86)]), 11), "#6fb0cc", 3.4)
    a.put(a.shape([(52, 78), (14, 34), (24, 27), (62, 62)], r=2), "#6fb0cc")
    a.push(17, 28, -48)
    a.put(a.shape(rect(-15, -6, 15, 5, 3)), "#8cc7dd", 3.4)
    a.pop()
    body = a.put(a.shape(rect(48, 38, 108, 106, 9)), "#8cc7dd")
    a.flat(a.shape(rect(40, 84, 116, 92)), "#6fb0cc", clip=a.grow(body, -2))
    a.put(a.shape(ell(78, 40, 30, 9)), "#5a93ad", 3.2)
    paw(a, 78, 64, 11, "#e8f6fa")
    return a


def boots():
    """집사의 장화."""
    a = Art(118, 116, seed=623, wob=0.6)
    ground(a, 58, 107, 46, 7)
    for x in (12, 60):
        a.put(a.shape(curve([(x + 4, 14), (x + 30, 14), (x + 32, 62), (x + 48, 80), (x + 48, 104), (x + 2, 104), (x + 2, 60)], closed=True, n=8), r=2), "#f0c04e")
        a.put(a.shape(rect(x - 1, 8, x + 34, 24, 6)), "#f8dc8e", 3.2)
        a.lines([(x + 2, 95), (x + 47, 95)], 3, "#b98a24")
    return a


def laundry():
    """빨랫줄: 이불, 양말, 생선 무늬 수건."""
    a = Art(330, 214, seed=624, wob=0.8)
    ground(a, 26, 203, 20, 6)
    ground(a, 304, 203, 20, 6)
    for x in (26, 304):
        a.put(a.shape(rect(x - 6, 22, x + 6, 204, 4)), WOOD)
        a.put(a.shape(rect(x - 24, 24, x + 24, 35, 4)), WOOD)
    a.lines(curve([(26, 38), (165, 54), (304, 38)]), 4)
    sheet = a.put(a.shape(curve([(52, 44), (134, 52), (132, 100), (136, 152), (92, 148), (50, 152), (54, 96)], closed=True, n=8), r=2), "#f7c9b6")
    for x in range(40, 150, 26):
        a.lines([(x + 12, 40), (x + 8, 160)], 5, "#f3ae95", clip=a.grow(sheet, -2))
    towel = a.put(a.shape(rect(154, 52, 214, 128, 4)), CREAM)
    for y in (70, 98):
        a.flat(a.shape(ell(180, y, 13, 7), [(190, y), (202, y - 8), (202, y + 8)]), "#8cc7dd", clip=towel)
    for x, c in ((232, "#a9d18a"), (262, "#a9d18a")):
        a.put(a.shape(curve([(x, 48), (x + 18, 47), (x + 18, 82), (x + 30, 96), (x + 22, 108), (x + 6, 102), (x, 88)], closed=True, n=8), r=1), c)
        a.lines([(x + 1, 58), (x + 18, 57)], 3, "#6f9d57")
    for x, y in ((62, 45), (124, 50), (164, 53), (204, 51), (240, 48), (270, 44)):
        a.put(a.shape(rect(x - 3.4, y - 9, x + 3.4, y + 8, 2)), "#f0c04e", 2.4)
    return a


def flower_box():
    """길쭉한 나무 화분의 꽃."""
    a = Art(182, 104, seed=625, wob=0.6)
    ground(a, 91, 95, 76, 7)
    for x, h, c in ((28, 30, "#f0c04e"), (60, 22, "#9d8fd0"), (92, 32, "#f4f0e4"), (124, 22, "#f0c04e"), (154, 30, "#9d8fd0")):
        a.lines([(x, 66), (x, h)], 6.5)
        a.lines([(x, 66), (x, h)], 2.8, HEDGE_L)
        a.put(a.shape(*[ell(x + 9 * math.cos(math.pi * 0.4 * k - 1.57), h + 9 * math.sin(math.pi * 0.4 * k - 1.57), 7.4) for k in range(5)]), c, 3)
        a.flat(a.shape(ell(x, h, 4.4)), "#c98a3a" if c != "#f0c04e" else "#8a5a2c")
    leaves(a, ((44, 60, 8, 14, -50), (76, 60, 8, 14, 48), (108, 60, 8, 14, -48), (140, 60, 8, 14, 50)), HEDGE_L, HEDGE_D)
    m = a.put(a.shape(rect(10, 64, 172, 96, 5)), WOOD)
    a.lines([(12, 80), (170, 80)], 2.6, WOOD_D, clip=m)
    return a


def garden_chair():
    a = Art(134, 150, seed=626, wob=0.6)
    ground(a, 67, 140, 52, 7)
    for x in (24, 110):
        a.lines([(x, 92), (x - (8 if x < 60 else -8), 138)], 10)
        a.lines([(x, 92), (x - (8 if x < 60 else -8), 138)], 4, FENCE)
    for i in range(5):
        x = 24 + i * 18
        a.put(a.shape(rect(x, 16 + abs(i - 2) * 5, x + 14, 88, 5)), FENCE, 3.2)
    a.put(a.shape(rect(14, 82, 120, 102, 8)), FENCE)
    a.put(a.shape(ell(67, 82, 38, 11)), "#f3ae95", 3.2)
    return a


def hose():
    """둘둘 말린 물 호스."""
    a = Art(132, 88, seed=627, wob=0.5)
    ground(a, 56, 79, 48, 6)
    tail = curve([(92, 58), (112, 74), (124, 58)])
    a.lines(tail, 12)
    a.lines(tail, 5.4, HEDGE_L)
    a.put(a.shape(ell(54, 44, 46, 34)), HEDGE_L)
    for k in (36, 26):
        a.lines(ell(54, 44, k, k * 0.74), 3, HEDGE_D, closed=True)
    a.put(a.shape(ell(54, 44, 16, 11)), TILE, 3.2)
    a.put(a.shape(rect(118, 44, 129, 60, 3)), "#f0c04e", 2.8)
    return a


def bush():
    a = Art(134, 104, seed=628, wob=0.7)
    ground(a, 67, 95, 54, 7)
    m = a.put(a.shape(ell(36, 62, 30, 30), ell(98, 62, 30, 30), ell(67, 44, 36, 36), rect(16, 62, 118, 94, 16)), HEDGE_L)
    for x, y in ((40, 48), (76, 32), (96, 58), (58, 68), (30, 74), (84, 80)):
        a.lines(ell(x, y, 8, 6, 10, 200, 340), 2.6, HEDGE_D, clip=m)
    for x, y in ((54, 40), (86, 48), (38, 64), (72, 62), (106, 76)):
        a.put(a.shape(ell(x, y, 5.2)), PETAL, 2.2)
    return a


def shovel_pail():
    """모래 놀이 양동이와 삽."""
    a = Art(118, 84, seed=629, wob=0.5)
    ground(a, 56, 75, 44, 6)
    a.push(88, 44, 24)
    a.lines([(0, -28), (0, 10)], 9)
    a.lines([(0, -28), (0, 10)], 3.6, WOOD)
    a.put(a.shape(curve([(-10, 6), (10, 6), (9, 24), (0, 32), (-9, 24)], closed=True, n=6)), "#e2564a", 3)
    a.pop()
    m = a.put(a.shape([(16, 26), (72, 26), (64, 74), (24, 74)], r=3), "#6fb0cc")
    a.flat(a.shape(rect(10, 46, 80, 56)), "#f0c04e", clip=a.grow(m, -2))
    a.put(a.shape(ell(44, 26, 28, 8)), "#ecd9a0", 3)
    return a


def acorns():
    a = Art(76, 46, seed=630, wob=0.4)
    ground(a, 38, 39, 28, 5)
    for x, y, d in ((24, 22, -28), (52, 24, 34)):
        a.push(x, y, d)
        a.put(a.shape(curve([(-10, -2), (10, -2), (7, 12), (0, 18), (-7, 12)], closed=True, n=6)), "#c98f55", 2.8)
        a.put(a.shape(curve([(-13, 0), (-8, -11), (8, -11), (13, 0)], closed=True, n=6)), "#8a5a34", 2.8)
        a.pop()
    return a


def butterfly():
    a = Art(64, 54, seed=631, wob=0.3)
    a.push(32, 28, 14)
    for s in (-1, 1):
        a.put(a.shape(ell(s * 13, -7, 12, 11)), "#f6e08a", 2.6)
        a.put(a.shape(ell(s * 10, 9, 8, 8)), "#f0c04e", 2.6)
    a.lines([(0, -12), (0, 14)], 5)
    a.pop()
    return a


def trowel():
    a = Art(88, 38, seed=636, wob=0.3)
    ground(a, 44, 31, 36, 4)
    a.push(44, 18, -8)
    a.put(a.shape(rect(-40, -5, -12, 5, 5)), "#e2564a", 2.8)
    a.lines([(-12, 0), (2, 0)], 7)
    a.put(a.shape(curve([(0, -9), (20, -9), (38, 0), (20, 9), (0, 9)], closed=True, n=6)), "#c9d6da", 2.8)
    a.pop()
    return a


def snail():
    a = Art(66, 40, seed=637, wob=0.3)
    ground(a, 34, 34, 26, 4)
    a.put(a.shape(curve([(6, 31), (12, 24), (10, 12), (18, 10), (24, 24), (56, 26), (60, 32)], closed=True, n=6)), "#f3dcb4", 2.8)
    a.put(a.shape(ell(38, 18, 14)), "#d98a68", 2.8)
    a.lines(curve([(38, 18), (42, 15), (44, 20), (38, 24), (31, 19), (35, 10)]), 2.2, "#9c553c")
    a.flat(a.shape(ell(14, 16, 1.9)), INK)
    return a


def daisies():
    a = Art(78, 38, seed=638, wob=0.3)
    for x, y in ((18, 20), (42, 14), (62, 23)):
        a.lines([(x, y), (x + 2, 35)], 5)
        a.lines([(x, y), (x + 2, 35)], 2, HEDGE_L)
        a.put(a.shape(*[ell(x + 6.4 * math.cos(1.0472 * k), y + 6.4 * math.sin(1.0472 * k), 4.6, n=16) for k in range(6)]), "#fdfbf3", 2.4)
        a.flat(a.shape(ell(x, y, 3.6)), "#f0c04e")
    return a


def terrace():
    """넓은 빈자리: 돗자리 위의 피크닉."""
    a = Art(470, 380, seed=632, wob=0.7)
    a.push(235, 214, -4)
    m = a.put(a.shape(rect(-190, -96, 190, 120, 8)), "#fbe9d2", 3.2, "#c98d76")
    for x in range(-190, 190, 54):
        a.flat(a.shape(rect(x, -120, x + 27, 140)), "#f3b7a0", 0.75, clip=a.grow(m, -3))
    for y in range(-96, 120, 54):
        a.flat(a.shape(rect(-200, y, 200, y + 27)), "#f3b7a0", 0.5, clip=a.grow(m, -3))
    a.pop()
    im = a.render()
    for make, x, y in ((parasol, 26, 2), (basket, 262, 118), (melon, 180, 214)):
        im.alpha_composite(make().render(), (x, y))
    return im


def parasol():
    a = Art(220, 262, seed=633, wob=0.7)
    ground(a, 110, 250, 42, 7)
    a.lines([(110, 40), (110, 248)], 11)
    a.lines([(110, 40), (110, 248)], 4, FENCE)
    top = a.put(a.shape(curve([(8, 98), (40, 44), (110, 16), (180, 44), (212, 98)]) + [(212, 98), (178, 88), (144, 98), (110, 88), (76, 98), (42, 88)]), "#7fc0d8")
    for x0, x1, k in ((42, 76, 84), (144, 178, 136)):
        a.flat(a.shape([(110, 14), (x0, 100), (x1, 100)]), FENCE, clip=a.grow(top, -2))
    a.put(a.shape(ell(110, 15, 7)), "#f0c04e", 3)
    return a


def basket():
    a = Art(152, 126, seed=634, wob=0.6)
    ground(a, 76, 117, 60, 7)
    a.lines(curve([(28, 62), (40, 18), (76, 8), (112, 18), (124, 62)]), 13)
    a.lines(curve([(28, 62), (40, 18), (76, 8), (112, 18), (124, 62)]), 5.4, WOOD)
    a.put(a.shape(ell(58, 54, 24, 15)), CREAM, 3.2)
    a.put(a.shape(ell(98, 54, 18, 14)), "#e2564a", 3.2)
    m = a.put(a.shape([(14, 60), (138, 60), (126, 116), (26, 116)], r=6), WOOD)
    for y in (76, 90, 104):
        a.lines([(14, y), (138, y)], 2.4, WOOD_D, clip=a.grow(m, -2))
    for x in range(30, 136, 18):
        a.lines([(x, 60), (x, 116)], 2.4, WOOD_D, clip=a.grow(m, -2))
    a.put(a.shape(rect(8, 54, 144, 68, 6)), mix(WOOD, CREAM, 0.35))
    return a


def melon():
    a = Art(132, 74, seed=635, wob=0.5)
    ground(a, 64, 65, 50, 6)
    m = a.put(a.shape(ell(64, 14, 54, 50, 40, 0, 180)), "#5fa35b")
    a.flat(a.shape(ell(64, 14, 46, 42, 40, 0, 180)), "#eef3cf", clip=m)
    a.flat(a.shape(ell(64, 14, 41, 37, 40, 0, 180)), "#e8695c", clip=m)
    for x, y in ((40, 24), (56, 36), (72, 24), (88, 32), (64, 18)):
        a.flat(a.shape(ell(x, y, 2.4, 3.6)), INK)
    return a


FURNITURE = (
    ("terrace", terrace, 1), ("laundry", laundry, 1), ("parasol", parasol, 1), ("tomato", tomato_pot, 2), ("chair", garden_chair, 1), ("basket", basket, 1),
    ("bush", bush, 2), ("can", watering_can, 1), ("boots", boots, 1), ("flowers", flower_box, 1), ("hose", hose, 1), ("melon", melon, 1), ("pail", shovel_pail, 1),
    ("trowel", trowel, 1), ("daisies", daisies, 2), ("snail", snail, 1), ("acorns", acorns, 1), ("butterfly", butterfly, 1),
)
SUITE = ("terrace", ("parasol", "basket", "melon"))


@sprite("SPR_Backyard_Backdrop", "Course", tiled=True, ppu=100, note="방 밖을 채우는 무늬. 사방으로 되풀이 (4 u 마다)")
def backdrop():
    """방 밖을 채우는 하늘색 테라스 타일. 사방으로 이어진다."""
    a = Art(400, 400, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 420, 420)), TILE_D)
    rng = np.random.default_rng(641)
    for x in range(0, 400, 100):
        for y in range(0, 400, 100):
            k = rng.random()
            a.flat(a.shape(rect(x + 3, y + 3, x + 97, y + 97, 9)), TILE_L if k < 0.3 else TILE)
    for x, y in ((50, 50), (250, 150), (150, 250), (350, 350), (350, 50), (50, 350)):
        petals = [ell(x + 13 * math.cos(1.2566 * k - 1.57), y + 13 * math.sin(1.2566 * k - 1.57), 9, n=20) for k in range(5)]
        a.flat(a.shape(*petals), TILE_D)
        a.flat(a.shape(ell(x, y, 6)), TILE_L)
    for x, y in ((250, 350), (150, 50)):
        paw(a, x, y + 2, 17, TILE_D)
    return a


COURSE = dict(
    floor=floor, light=light,
    zones=dict(water=zones.water("#6cc0e4", "#58b1da", "#e9f8fb", "#8fbf72", "#d8f2fa"),
               sand=zones.sand("#f0dfab", "#dcc285", "#fbf1cd", "#d3bd7e"),
               slope=zones.slope("#cfe6a0", "#93bb62"), sun=zones.sun("#fff0a0", "#fffbd6", "#d9ae3e"), nip=zones.nothing),
    slope_marks=zones.slope_marks("#64903f"),
    high=high_wall, low=low_wall, face=face, on_face=on_face, face_tall=80,
    rim=24, rim_color=HEDGE, rim_paint=rim_paint, block_color=HEDGE, block_paint=block_paint,
    shade=(SHADE, 0.34), shadow_high=(9, 15), shadow_low=(3, 5),
    furniture=FURNITURE, suite=SUITE, backdrop=backdrop,
)
