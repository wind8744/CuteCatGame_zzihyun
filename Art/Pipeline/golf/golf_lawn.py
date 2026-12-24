"""새벽의 골프장 (홀 28–36): 푸른 어스름에서 해돋이까지 한 홀씩 밝아진다.

색은 전부 t = (홀 − 28) / 8 의 마디에서 나온다. 바닥은 빗살로 깎은 잔디, 벽은 다듬은 산울타리, 북쪽은 하늘과 언덕이다.
"""
import math

import numpy as np

import golf_living as living
import golf_zones as zones
from golf_backyard import ground, low_blocks
from golf_kit import CREAM, INK, OL, PAD, SS, Art, blob, curve, ell, key_color, mix, paw, rect, sprite, strokes

FIRST, LAST = 28, 36

# (t, 색) 의 마디. 앞의 셋은 밤이라 분홍과 3:1 이 되게 어둡다
KEYS = dict(
    turf=((0, "#2e465a"), (0.25, "#304955"), (0.5, "#5d8570"), (0.75, "#9fc07a"), (1, "#d3dc8f")),
    turf_l=((0, "#334d62"), (0.25, "#354f5c"), (0.5, "#698f77"), (0.75, "#adcb85"), (1, "#e3e8a6")),
    turf_d=((0, "#293f51"), (0.25, "#2b424d"), (0.5, "#527766"), (0.75, "#91b46f"), (1, "#c2ce7d")),
    rough=((0, "#22364a"), (0.25, "#264350"), (0.5, "#41695f"), (0.75, "#6f9a68"), (1, "#a3b56a")),
    rough_d=((0, "#1b2d40"), (0.25, "#1f3947"), (0.5, "#385d55"), (0.75, "#618b5c"), (1, "#8fa35c")),
    rough_l=((0, "#2a4157"), (0.25, "#305060"), (0.5, "#4c766a"), (0.75, "#7ca873"), (1, "#b6c57a")),
    hedge=((0, "#7fb3a8"), (0.25, "#7fb79f"), (0.5, "#84bd8c"), (0.75, "#7dbb74"), (1, "#7fb866")),
    hedge_d=((0, "#5b8e8a"), (0.25, "#5b9280"), (0.5, "#5f986d"), (0.75, "#599556"), (1, "#5c924c")),
    hedge_l=((0, "#a5d0c4"), (0.25, "#a5d4bb"), (0.5, "#aad8a8"), (0.75, "#a4d592"), (1, "#a8d384")),
    sky=((0, "#2b3f6b"), (0.25, "#456097"), (0.5, "#8d8fc4"), (0.75, "#f0b6a8"), (1, "#ffd9a0")),
    glow=((0, "#4a6695"), (0.25, "#7f8fc0"), (0.5, "#e0a9b8"), (0.75, "#fbd09a"), (1, "#fff0b8")),
    hill=((0, "#24405a"), (0.25, "#2f5568"), (0.5, "#4f7d7c"), (0.75, "#79a583"), (1, "#a2bd7a")),
    stone=((0, "#8b93b5"), (0.25, "#99a0bd"), (0.5, "#bdb3c4"), (0.75, "#dcc7b4"), (1, "#ecd6ae")),
    stone_d=((0, "#6a7296"), (0.25, "#777f9f"), (0.5, "#988fa6"), (0.75, "#b9a28f"), (1, "#c9ae84")),
    mark=((0, "#8fb6cf"), (0.25, "#93bfc0"), (0.5, "#35564c"), (0.75, "#5f8344"), (1, "#8d8a3c")),
    shade=((0, "#0f1a2c"), (0.25, "#11202c"), (0.5, "#1f3b35"), (0.75, "#3f5f33"), (1, "#6f6a2c")),
    water=((0, "#3a7aa8"), (0.25, "#4389ae"), (0.5, "#5fa2bd"), (0.75, "#6fb9d0"), (1, "#7cc6d6")),
    water_d=((0, "#316b98"), (0.25, "#3a7a9e"), (0.5, "#5293af"), (0.75, "#5fabc4"), (1, "#6bb8ca")),
    water_l=((0, "#a4d4ea"), (0.25, "#aedae8"), (0.5, "#d3edf0"), (0.75, "#ecf6ee"), (1, "#fff4d2")),
    sand=((0, "#a8a294"), (0.25, "#b5ab96"), (0.5, "#d2c39c"), (0.75, "#ecd9a6"), (1, "#f8e6b0")),
    sand_d=((0, "#878276"), (0.25, "#958b78"), (0.5, "#b3a37c"), (0.75, "#d2b980"), (1, "#dfc382")),
    sand_l=((0, "#beb8a8"), (0.25, "#cbc1aa"), (0.5, "#e4d7b2"), (0.75, "#f8eac2"), (1, "#fff5d2")),
)
# 해가 뜨는 동안에는 잔디의 밝기가 mark 의 마디와 만나 표시가 묻힌다. 세 홀은 제 색을 쓴다 (비탈의 다섯 단 모두에 2.5:1 이상)
MARKS = {31: "#fff6e0", 32: INK, 33: INK}
TINTS = ((0, (0.62, 0.72, 0.95)), (0.25, (0.70, 0.78, 0.95)), (0.5, (0.86, 0.86, 0.95)), (0.75, (0.98, 0.94, 0.90)), (1, (1.0, 0.97, 0.86)))


def time_of(number):
    return min(1.0, max(0.0, (number - FIRST) / (LAST - FIRST)))


def palette(t):
    p = {k: key_color(v, t) for k, v in KEYS.items()}
    for (t0, c0), (t1, c1) in zip(TINTS, TINTS[1:]):
        if t <= t1:
            k = (t - t0) / (t1 - t0)
            p["tint"] = tuple(x + (y - x) * k for x, y in zip(c0, c1))
            break
    return p


def floor_of(p):
    def floor(a, m, box, rng):
        """빗살로 깎은 페어웨이: 비스듬한 넓은 띠 두 겹이 마름모를 만든다."""
        x0, y0, x1, y1 = box
        a.flat(m, p["turf"])
        w = 118
        tall = y1 - y0 + 40
        off = float(rng.integers(0, w))
        right = a.shape(*[[(x, y0 - 20), (x + w, y0 - 20), (x + w + tall * 0.6, y1 + 20), (x + tall * 0.6, y1 + 20)] for x in np.arange(x0 - tall - off, x1 + w, 2 * w)])
        left = a.shape(*[[(x, y0 - 20), (x + w, y0 - 20), (x + w - tall * 0.6, y1 + 20), (x - tall * 0.6, y1 + 20)] for x in np.arange(x0 - off, x1 + tall + w, 2 * w)])
        a.flat(right & left, p["turf_l"], clip=m)
        a.flat(~(right | left), p["turf_d"], clip=m)
        area = (x1 - x0) * (y1 - y0)
        blades = []
        for _ in range(int(area / 15000)):
            x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
            blades += [[(x + d * 0.4, y), (x + d, y - h)] for d, h in ((-5, 7), (0, 10), (5, 7))]
        a.flat(strokes(a, blades, 2.2), mix(p["turf_d"], p["shade"], 0.12), 0.8, clip=m)
    return floor


def light_of(p, t):
    def light(a, m, runs, rng):
        """해가 뜨면 북쪽에서 내려오는 긴 빛. 푸른 어스름에는 아래에 낮은 안개가 있다."""
        ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
        x0, x1, y0, y1 = (v / SS - PAD for v in (xs[0], xs[-1], ys[0], ys[-1]))
        if t >= 0.6:
            k = (t - 0.6) / 0.4
            cx = x0 + (x1 - x0) * rng.uniform(0.35, 0.65)
            for d, w in ((-0.52, 0.10), (-0.2, 0.13), (0.14, 0.11), (0.46, 0.12)):
                n = (y1 - y0) * 1.1
                a.flat(a.shape([(cx + d * 60, y0 - 6), (cx + d * 60 + 10, y0 - 6), (cx + (d + w) * n, y0 + n), (cx + (d - w * 0.3) * n, y0 + n)]), "#fff3bf", 0.10 + 0.16 * k, clip=m)
        else:
            k = 1 - t / 0.6
            for i in range(3):
                y = y0 + (y1 - y0) * (0.2 + 0.3 * i) + rng.uniform(-40, 40)
                n = rng.uniform(170, 300)
                x = rng.uniform(x0 - 60, x1 - n + 60)
                a.flat(a.shape(rect(x, y, x + n, y + 15, 7.5), rect(x + 46, y + 19, x + n + 50, y + 31, 6)), p["turf_l"], 0.75 * k, clip=m)
    return light


def high_of(p):
    def high_wall(a, m, segs):
        """높은 벽: 네모나게 다듬은 산울타리. 잎의 곡선은 벽 안에만 있다."""
        a.flat(m, INK)
        inner = a.flat(a.grow(m, -OL), p["hedge"])
        rng = np.random.default_rng(int(sum(s[2] for s in segs)))
        for x, y, n, deg in segs:
            a.push(x, y, deg)
            a.flat(a.shape(rect(0, 3.4, n, 12)), p["hedge_d"], clip=inner)
            tops, arcs = [], []
            for u in np.arange(4, n, 17):
                tops.append(ell(u + rng.uniform(-2, 2), -3.4, 6.4, 3.6, 16))
                arcs.append(ell(u + 8 + rng.uniform(-2, 2), 2.4, 5.4, 4, 8, 20, 160))
            if tops:
                a.flat(a.shape(*tops), p["hedge_l"], clip=inner)
                a.flat(strokes(a, arcs, 1.9), p["hedge_d"], clip=inner)
            a.pop()
    return high_wall


def low_of(p):
    def low_wall(a, m, seg, rng):
        """낮은 것: 눕혀 놓은 통나무. 옆으로 풀이 삐져나온다."""
        x, y, length, deg = seg
        a.push(x, y, deg)
        out = []
        for u in np.arange(6, length, 30):
            for s in (-1, 1):
                q = u + rng.uniform(-7, 7)
                out += [[(q + d - 2.4, 0), (q + d * 2.0, s * (18 + rng.uniform(-3, 3))), (q + d + 2.4, 0)] for d in (-4, 1, 5)]
        a.flat(a.shape(*out, r=0.5), p["hedge"], 0.95)
        a.pop()
        base = mix("#c9966a", p["shade"], 0.12)
        low_blocks(a, m, seg, (base, mix(base, CREAM, 0.22), mix(base, "#7a4f32", 0.2)), "#8a5f3f", (92, 74, 104), mix("#4a2f22", INK, 0.4))
        a.push(x, y, deg)  # 통나무의 잘린 면
        for u in (0, length):
            a.flat(a.shape(ell(u, 0, 5.6)), "#f0d3a0")
            a.flat(a.shape(ell(u, 0, 2.4)), "#c9966a")
        a.pop()
    return low_wall


def rim_of(p):
    def rim_paint(a, m, path, rng):
        """방을 두르는 자연석 한 줄."""
        joints, pale = [], []
        i = 0
        while i < len(path) - 6:
            (x, y), (u, v) = path[i], path[i + 5]
            n = math.hypot(u - x, v - y) or 1.0
            tx, ty = (u - x) / n, (v - y) / n
            joints.append(curve([(x - ty * 20, y + tx * 20), (x + tx * 3, y + ty * 3), (x + ty * 20, y - tx * 20)], n=5))
            step = int(rng.integers(15, 27))
            q = path[min(i + step // 2, len(path) - 1)]
            pale.append(ell(q[0] - 2, q[1] - 2, 6.5, 4.4, 14))
            i += step
        a.flat(a.shape(*pale), mix(p["stone"], "#ffffff", 0.22), clip=m)
        a.flat(strokes(a, joints, 2.6), p["stone_d"], clip=m)
    return rim_paint


def block_of(p):
    def block_paint(a, m, rng):
        """벽으로 둘러싸인 덩이: 우거진 덤불."""
        x0, y0, x1, y1 = zones.box_of(m)
        n = int((x1 - x0) * (y1 - y0))
        spot = lambda: (rng.uniform(x0, x1), rng.uniform(y0, y1))
        a.flat(a.shape(*[blob(*spot(), 19, 15, int(rng.integers(1, 9999)), n=7) for _ in range(n // 1100 + 1)]), p["hedge"], clip=m)
        a.flat(strokes(a, [ell(*spot(), 10, 8, 10, 200, 340) for _ in range(n // 800 + 1)], 2.8), mix(p["hedge_d"], p["shade"], 0.25), clip=m)
    return block_paint


def face_of(p):
    def face(a, m, runs):
        a.flat(m, p["sky"])
    return face


def on_face_of(p, t):
    def on_face(a, runs, y, tall, rng):
        """북쪽: 밝아 오는 하늘. 별과 달이 지고 해가 언덕 위로 한 홀씩 올라온다."""
        b = y + tall
        for x0, x1 in runs:
            w = x1 - x0
            clip = a.shape(rect(x0 + 2.2, y + 2.2, x1 - 2.2, b))
            sx = x0 + w * (0.5 if w < 300 else 0.62)
            for k, h in ((0.45, 46), (1.0, 30)):
                a.flat(a.shape(ell(sx, b - 6, w * (0.36 + 0.3 * k) + 30, h * (0.7 + 0.5 * t) + 14)), mix(p["sky"], p["glow"], k * 0.8), clip=clip)
            if t < 0.5:  # 별과 그믐달
                for _ in range(int(w / 34)):
                    q, r = rng.uniform(x0 + 8, x1 - 8), rng.uniform(y + 8, y + 38)
                    s = rng.uniform(1.6, 3.4)
                    a.flat(a.shape([(q - s, r), (q, r - s * 1.3), (q + s, r), (q, r + s * 1.3)]), "#e9efff", 1.0 - 1.5 * t, clip=clip)
                mx = x0 + w * 0.2
                a.flat(a.shape(ell(mx, y + 27, 13)) & ~a.shape(ell(mx + 7, y + 23, 12)), "#fff2c8", 1.0 - t, clip=clip)
            if t >= 0.5:  # 해
                up = (t - 0.5) / 0.5
                cy = b - 14 - 26 * up
                if up > 0.6:
                    a.flat(a.shape(*[[(sx + 27 * math.cos(q - 0.09), cy + 27 * math.sin(q - 0.09)), (sx + 40 * math.cos(q), cy + 40 * math.sin(q)), (sx + 27 * math.cos(q + 0.09), cy + 27 * math.sin(q + 0.09))]
                                     for q in np.arange(-math.pi, 0.01, math.pi / 9)]), "#fff6cf", clip=clip)
                a.put(a.shape(ell(sx, cy, 21)), "#ffe27a", 2.6, mix("#ffe27a", "#c9603c", 0.6), clip=clip)
            if w > 240:  # 구름
                for k in ((0.12, 0.86) if w > 420 else (0.12,)):
                    q, r = x0 + w * k + rng.uniform(-10, 20), y + rng.uniform(26, 36)
                    a.flat(a.shape(rect(q - 34, r, q + 34, r + 8, 4), rect(q - 16, r - 7, q + 20, r + 3, 5)), mix(p["glow"], "#ffffff", 0.35), 0.85, clip=clip)
            far = [(x0 - 10, b + 5)] + curve([(x0 - 10, b - 18), (x0 + w * 0.2, b - 30), (x0 + w * 0.42, b - 17), (x0 + w * 0.7, b - 27), (x1 + 10, b - 15)]) + [(x1 + 10, b + 5)]
            a.put(a.shape(far), mix(p["hill"], p["sky"], 0.38), 2.2, mix(p["hill"], p["shade"], 0.4), clip=clip)
            near = [(x0 - 10, b + 5)] + curve([(x0 - 10, b - 9), (x0 + w * 0.3, b - 7), (x0 + w * 0.55, b - 19), (x0 + w * 0.8, b - 8), (x1 + 10, b - 14)]) + [(x1 + 10, b + 5)]
            a.put(a.shape(near), p["hill"], 2.2, mix(p["hill"], p["shade"], 0.5), clip=clip)
            spots = (0.33, 0.56, 0.86) if w > 420 else (0.45,)
            for k in spots:  # 멀리 꽂힌 깃털
                q = x0 + w * k + rng.uniform(-14, 14)
                a.lines([(q, b - 7), (q + 1, b - 36)], 3.4, INK, clip=clip)
                a.push(q + 1, b - 37, 62)
                a.put(a.shape(curve([(0, 0), (5, -8), (4, -18), (0, -24), (-4, -18), (-5, -8)], closed=True, n=6)), "#6fb9de" if k != 0.56 else "#ffd23f", 2.2, clip=clip)
                a.pop()
        return []
    return on_face


# ---------- 벽 밖의 물건 ----------

def tree():
    a = Art(158, 214, seed=671, wob=0.8)
    ground(a, 79, 203, 46, 7)
    a.put(a.shape([(68, 130), (90, 130), (96, 202), (62, 202)], r=3), "#a87850")
    m = a.put(a.shape(ell(79, 60, 48, 46), ell(44, 96, 36, 34), ell(114, 96, 36, 34), ell(79, 106, 40, 32)), "#8cc98a")
    for x, y in ((62, 38), (96, 52), (44, 88), (78, 78), (112, 96), (66, 114), (98, 120)):
        a.lines(ell(x, y, 10, 7, 10, 200, 340), 2.8, "#5f9f66", clip=m)
    return a


def cart():
    """골프 카트 (옆모습). 바구니에 털실공."""
    a = Art(252, 206, seed=672, wob=0.7)
    ground(a, 126, 195, 108, 8)
    for x in (62, 188):
        a.lines([(x, 34), (x + (6 if x < 100 else -8), 122)], 9)
        a.lines([(x, 34), (x + (6 if x < 100 else -8), 122)], 3.4, CREAM)
    a.put(a.shape(rect(40, 18, 212, 38, 10)), "#fdf6e6")
    a.put(a.shape(rect(84, 92, 132, 134, 8)), "#e2a06f")
    a.put(a.shape(curve([(22, 116), (70, 116), (84, 134), (150, 134), (170, 108), (222, 112), (236, 134), (234, 170), (20, 170)], closed=True, n=8), r=2), "#8fc4d6")
    a.lines([(150, 112), (166, 84)], 8)
    a.lines(ell(168, 82, 13, 8), 5, closed=True)
    a.put(a.shape(ell(222, 134, 7)), "#fff1bf", 3)
    for x in (66, 190):
        a.put(a.shape(ell(x, 170, 26)), "#5b5670")
        a.put(a.shape(ell(x, 170, 11)), "#d9d4e4", 3.2)
    a.put(a.shape(rect(18, 92, 62, 120, 5)), "#dcb27f", 3.2)
    a.put(a.shape(ell(34, 88, 13)), "#ef8a7a", 3)
    a.put(a.shape(ell(52, 90, 10)), "#f0c04e", 3)
    return a


def long_bag():
    """집사의 긴 가방: 골프채가 꽂혀 있다."""
    a = Art(114, 230, seed=673, wob=0.6)
    ground(a, 56, 220, 34, 7)
    a.push(56, 220, 5)
    for x, y, c in ((-16, -204, "#c9c6d8"), (2, -214, "#ef8a7a"), (18, -200, "#c9c6d8")):
        a.lines([(x * 0.7, -150), (x, y + 8)], 8)
        a.lines([(x * 0.7, -150), (x, y + 8)], 3, "#e9e4da")
        a.put(a.shape(ell(x + 5, y + 6, 13, 9)), c, 3.2)
    m = a.put(a.shape([(-28, -156), (28, -156), (24, -4), (-24, -4)], r=7), "#6f9ddb")
    a.put(a.shape(rect(-31, -164, 31, -144, 7)), "#fdf6e6")
    a.put(a.shape(rect(-16, -84, 18, -26, 8)), "#8fb7e6", 3.2)
    paw(a, 1, -54, 11, "#6f9ddb")
    a.lines([(-26, -114), (26, -114)], 5, "#4f78b3", clip=a.grow(m, -2))
    a.lines(curve([(28, -140), (47, -100), (27, -52)]), 9)
    a.lines(curve([(28, -140), (47, -100), (27, -52)]), 3.4, "#fdf6e6")
    a.pop()
    return a


def bench():
    a = Art(196, 124, seed=674, wob=0.6)
    ground(a, 98, 114, 84, 7)
    for x in (30, 156):
        a.put(a.shape(rect(x, 24, x + 11, 112, 3)), "#6a7296")
    for y in (18, 40):
        a.put(a.shape(rect(12, y, 184, y + 16, 4)), "#d9a876")
    a.put(a.shape(rect(6, 68, 190, 86, 5)), "#e6bd8c")
    a.put(a.shape(ell(140, 62, 10)), "#ffffff", 3)
    for x, y in ((136, 59), (143, 61), (139, 66)):
        a.flat(a.shape(ell(x, y, 1.5)), "#a9a4c0")
    return a


def feather_flag():
    """깃발 대신 깃털이 꽂힌 막대."""
    a = Art(98, 206, seed=675, wob=0.5)
    ground(a, 34, 197, 24, 5)
    a.lines([(34, 196), (34, 22)], 9)
    a.lines([(34, 196), (34, 22)], 3.4, CREAM)
    for d, c, k in ((118, "#ffd23f", 0.86), (66, "#9fd6ee", 0.9), (90, "#3f9fd0", 1.15)):
        a.push(36, 30, d, k)
        f = a.put(a.shape(curve([(0, 0), (10, -11), (13, -28), (9, -45), (0, -58), (-9, -45), (-13, -28), (-10, -11)], closed=True)), c, 3.2)
        a.lines([(0, -4), (0, -46)], 2.2, mix(c, INK, 0.4), clip=f)
        a.pop()
    a.put(a.shape(ell(34, 24, 8)), "#e9a21c", 3)
    return a


def topiary():
    """고양이 귀 모양으로 다듬은 나무."""
    a = Art(118, 156, seed=676, wob=0.7)
    ground(a, 59, 146, 34, 6)
    a.put(a.shape(rect(52, 88, 66, 124, 2)), "#a87850")
    m = a.put(a.shape(ell(59, 58, 40, 37), curve([(22, 48), (20, 12), (50, 26)], closed=True, n=5), curve([(96, 48), (98, 12), (68, 26)], closed=True, n=5), r=3), "#8cc98a")
    for x, y in ((44, 46), (74, 42), (60, 66), (36, 68), (84, 66)):
        a.lines(ell(x, y, 8, 6, 10, 200, 340), 2.6, "#5f9f66", clip=m)
    a.put(a.shape([(30, 118), (88, 118), (80, 148), (38, 148)], r=5), "#e9e0d0")
    return a


def ball_bucket():
    """연습 공이 가득 든 바구니."""
    a = Art(106, 98, seed=677, wob=0.5)
    ground(a, 53, 89, 38, 6)
    a.lines(curve([(18, 42), (53, 4), (88, 42)]), 7)
    for x, y in ((34, 34), (53, 28), (72, 34), (44, 42), (63, 42)):
        a.put(a.shape(ell(x, y, 11.5)), "#fdfbf3", 3)
    m = a.put(a.shape([(14, 42), (92, 42), (82, 90), (24, 90)], r=4), "#ef8a7a")
    for x in (30, 45, 60, 75):
        a.lines([(x, 42), (x, 90)], 3, "#cf6a5c", clip=a.grow(m, -2))
    return a


def mushrooms():
    a = Art(84, 64, seed=678, wob=0.5)
    ground(a, 42, 56, 30, 5)
    for x, y, r in ((30, 32, 19), (60, 42, 13)):
        a.put(a.shape(rect(x - r * 0.34, y - 2, x + r * 0.34, 56, 3)), "#fdf6e6", 3)
        a.put(a.shape(ell(x, y, r, r * 0.86, 30, 180, 360)), "#d98a68", 3)
        a.flat(a.shape(ell(x - r * 0.4, y - r * 0.34, r * 0.17), ell(x + r * 0.3, y - r * 0.42, r * 0.2)), "#fdf6e6")
    return a


def bush():
    a = Art(126, 92, seed=679, wob=0.7)
    ground(a, 63, 83, 50, 6)
    m = a.put(a.shape(ell(34, 54, 27, 26), ell(92, 54, 27, 26), ell(63, 40, 32, 31), rect(16, 54, 110, 82, 14)), "#8cc98a")
    for x, y in ((38, 44), (70, 30), (90, 52), (56, 58), (30, 66)):
        a.lines(ell(x, y, 8, 6, 10, 200, 340), 2.6, "#5f9f66", clip=m)
    return a


def tee_pegs():
    a = Art(86, 50, seed=680, wob=0.4)
    ground(a, 43, 42, 32, 5)
    for x, d, c in ((24, -20, "#ef8a7a"), (46, 8, "#6f9ddb"), (66, 26, "#f0c04e")):
        a.push(x, 24, d)
        a.put(a.shape([(-9, -14), (9, -14), (2.6, -4), (1.4, 17), (-1.4, 17), (-2.6, -4)], r=1), c, 2.8)
        a.pop()
    return a


def rest_stop():
    """넓은 빈자리: 카트와 긴 가방, 나무."""
    a = Art(500, 440, seed=681, wob=0.7)
    a.flat(a.shape(curve([(60, 250), (240, 214), (440, 250), (464, 340), (300, 414), (90, 392), (36, 320)], closed=True)), "#c9b58c", 0.55)
    im = a.render()
    for make, x, y in ((tree, 30, 4), (tree, 330, 24), (cart, 150, 134), (long_bag, 60, 176), (bench, 250, 290)):
        im.alpha_composite(make().render(), (x, y))
    return im


FURNITURE = (
    ("rest", rest_stop, 1), ("cart", cart, 1), ("tree", tree, 2), ("bag", long_bag, 1), ("flag", feather_flag, 1), ("bench", bench, 1), ("topiary", topiary, 2),
    ("bush", bush, 2), ("bucket", ball_bucket, 1), ("mushroom", mushrooms, 2), ("pegs", tee_pegs, 1),
)
SUITE = ("rest", ("cart", "bag", "bench"))


def backdrop(number):
    """방 밖의 거친 풀. 사방으로 이어지고, 홀마다 그 시각의 색이다."""
    p = palette(time_of(number))
    a = Art(400, 400, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 420, 420)), p["rough"])
    for y in range(0, 400, 100):  # 넘실거리는 풀결
        a.flat(a.shape([(x, y + 12 * math.sin(math.pi * x / 100)) for x in range(-20, 421, 10)] + [(x, y + 50 + 12 * math.sin(math.pi * x / 100 + 0.9)) for x in range(420, -21, -10)]), p["rough_l"], 0.55)
    rng = np.random.default_rng(691)
    tufts = []
    for i in range(8):
        for j in range(8):
            x, y = i * 50 + (25 if j % 2 else 0) + rng.uniform(-8, 8), j * 50 + rng.uniform(-8, 8)
            tufts += [[(x + d * 0.35, y), (x + d, y - h)] for d, h in ((-7, 9), (0, 14), (7, 9))]
    a.flat(strokes(a, tufts, 3), p["rough_d"])
    return a


def course(number):
    t = time_of(number)
    p = palette(t)
    return dict(
        floor=floor_of(p), light=light_of(p, t),
        zones=dict(foil=living.foil, water=zones.water(p["water"], p["water_d"], p["water_l"], mix(p["turf_d"], p["shade"], 0.25), p["water_l"]),
                   sand=zones.sand(p["sand"], p["sand_d"], p["sand_l"], p["sand_d"]),
                   slope=zones.slope(mix(p["turf_l"], "#ffffff", 0.03 if t < 0.3 else 0.10), mix(p["turf_d"], p["shade"], 0.16)),
                   sun=zones.sun(key_color(((0, "#c9a878"), (0.5, "#ffdf90"), (1, "#fff3a8")), t), "#fff8d8"), nip=zones.nothing),
        slope_marks=zones.slope_marks(MARKS.get(number, p["mark"])),
        high=high_of(p), low=low_of(p), face=face_of(p), on_face=on_face_of(p, t), face_tall=80,
        rim=22, rim_color=p["stone"], rim_paint=rim_of(p), block_color=p["hedge_d"], block_paint=block_of(p),
        shade=(p["shade"], 0.36), shadow_high=(9, 15), shadow_low=(3, 5),
        furniture=FURNITURE, suite=SUITE, tint=p["tint"], backdrop=lambda: backdrop(number),
    )


sprite("SPR_Lawn_Backdrop", "Course", tiled=True, ppu=100, note="골프장의 가운데 밝기 (32번) 의 무늬. 홀마다의 것을 못 쓸 때와 코스 화면에 쓴다")(lambda: backdrop(32))
for _n in range(FIRST, LAST + 1):
    sprite(f"SPR_Lawn_Backdrop{_n}", "Course", tiled=True, ppu=100, note=f"홀 {_n} 의 방 밖을 채우는 무늬. 사방으로 되풀이 (4 u 마다). 홀마다 밝기가 다르다")(lambda n=_n: backdrop(n))
