"""거실 (홀 1–9): 늦은 아침. 살구빛 마루, 크림색 걸레받이, 줄무늬 벽지, 세이지색 양탄자.

여기의 함수는 courses.py 의 표에서만 불린다. 바닥의 무늬에는 먹선을 쓰지 않는다: 먹선이 있는 것만 부딪친다.
"""
import numpy as np

from golf_kit import CREAM, CREAM_D, INK, OL, PAD, SS, Art, curve, ell, fish_body, mix, paw, rect, strokes  # makja 의 길도 여기서 열린다

import art_living

FLOOR, FLOOR_D, FLOOR_L = "#e0bd93", "#d3ad81", "#e8caa4"
CARPET, CARPET_D, CARPET_L = "#9db7a2", "#92ad98", "#a8c0ac"
PAPER, PAPER_D = "#f8dcc0", "#f3cfae"
TRIM, TRIM_D = "#c9976b", "#a87850"
SHADE = "#8f5f45"
FOIL, FOIL_D, FOIL_L, FOIL_EDGE = "#c3ccd6", "#a9b5c3", "#e3e9ee", "#7e8c9d"
BOOKS = ("#d9695c", "#5f93bd", "#efc25a", "#6fa58a", "#9a7fb8")


def floor(a, m, box, rng):
    """마룻널: 세로로 긴 널. 이음매와 결은 바탕보다 조금만 짙다."""
    x0, y0, x1, y1 = box
    a.flat(m, FLOOR_D)
    wide, tall = 62, 330
    shades = {0: [], 1: [], 2: []}
    grain = []
    for c in range(int(x0 // wide) - 1, int(x1 // wide) + 2):
        cut = float(rng.integers(0, tall))
        for r in range(-1, int((y1 - y0) // tall) + 2):
            y = y0 + cut + (r - 1) * tall
            shades[int(rng.choice([0, 0, 1, 1, 2]))].append(rect(c * wide + 1.2, y + 1.2, c * wide + wide - 1.2, y + tall - 1.2, 3))
            for _ in range(1 + int(rng.random() < 0.4)):
                gx, gy = c * wide + rng.uniform(12, wide - 12), y + rng.uniform(30, tall - 90)
                grain.append(curve([(gx, gy), (gx + rng.uniform(-3, 3), gy + 26), (gx, gy + rng.uniform(44, 64))], n=5))
    for k, color in ((0, FLOOR), (1, mix(FLOOR, FLOOR_L, 0.45)), (2, mix(FLOOR, FLOOR_D, 0.3))):
        if shades[k]:
            a.flat(a.shape(*shades[k]), color, clip=m)
    lines = None
    for g in grain:
        g = a.line(g, 2)
        lines = g if lines is None else lines | g
    a.flat(lines, FLOOR_D, 0.75, clip=m)


def light(a, m, runs, rng):
    """늦은 아침의 볕 기운: 벽지의 창에서 비스듬히 길게 떨어지는 옅은 띠. 볕 장치(노란 네모)와 헷갈리지 않게 끝을 두지 않는다."""
    for x, y in runs:
        for x0, x1 in ((x - 46, x - 5), (x + 5, x + 46)):  # 창 두 칸
            a.flat(a.shape([(x0, y), (x1, y), (x1 + 760, y + 1500), (x0 + 700, y + 1500)]), "#fff2d2", 0.24, clip=m)


def foil(a, m, zone, rng):
    """은박지: 구겨진 면 셋의 은색. 벽에 닿지 않은 옆변은 은박지 갑의 톱니로 뜯은 자국이다 (이 끝이 규칙의 가장자리).
    둘레는 얇은 청회색 선이다. 먹선이 아니므로 부딪칠 것으로 보이지 않는다."""
    ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    x0, x1, y0, y1 = (v / SS - PAD for v in (xs[0], xs[-1] + 1, ys[0], ys[-1] + 1))
    teeth = max(4, round((y1 - y0) / 13))
    t = (y1 - y0) / teeth
    left = [(x0 + (0 if i % 2 else 6), y0 + i * t / 2) for i in range(2 * teeth + 1)]
    right = [(x1 - (0 if i % 2 else 6), y1 - i * t / 2) for i in range(2 * teeth + 1)]
    m = m & a.shape(left[::-1] + right[::-1])
    a.flat(m, FOIL)
    step = 44
    nx, ny = max(2, round((x1 - x0) / step)), max(2, round((y1 - y0) / step))
    pts = {}
    for i in range(nx + 1):
        for j in range(ny + 1):
            jx = rng.uniform(-0.36, 0.36) if 0 < i < nx else 0
            jy = rng.uniform(-0.36, 0.36) if 0 < j < ny else 0
            pts[i, j] = (x0 + (i + jx) * (x1 - x0) / nx, y0 + (j + jy) * (y1 - y0) / ny)
    light_, dark, edges = [], [], []
    for i in range(nx):
        for j in range(ny):
            p, q, r, s = pts[i, j], pts[i + 1, j], pts[i + 1, j + 1], pts[i, j + 1]
            for tri in (((p, q, r), (p, r, s)) if rng.random() < 0.5 else ((p, q, s), (q, r, s))):
                k = rng.random()
                (light_ if k < 0.3 else dark if k < 0.52 else edges).append(list(tri))
    a.flat(a.shape(*light_), FOIL_L, clip=m)
    a.flat(a.shape(*dark), FOIL_D, clip=m)
    a.flat(m & ~a.grow(m, -3), FOIL_EDGE)


def high_wall(a, m, segs=()):
    """높은 벽: 크림색 걸레받이. 먹선의 바깥이 곧 부딪치는 자리다."""
    a.flat(m, INK)
    a.flat(a.grow(m, -OL), CREAM)


def low_wall(a, m, seg, rng):
    """낮은 것: 바닥에 눕혀 늘어놓은 책. 책장(종이)이 옆으로 비죽이 나오고 책마다 떨어져 있어 한 줄로 이어진 벽과 갈린다.

    종이는 먹선도 그림자도 없는 납작한 바닥 무늬라 부딪치는 자리는 그대로 책등의 띠다. seg 는 (x0, y0, 길이, 각도).
    """
    x, y, length, deg = seg
    sizes, at, k, books = (58, 70, 50, 64, 76, 54), -10.0, int(rng.integers(0, 5)), []
    while at < length + 10:
        w = sizes[k % 6]
        if length + 10 - at - w < 26:
            w = length + 10 - at
        books.append((at, w, BOOKS[k % 5], -1 if k % 2 else 1))
        at, k = at + w, k + 1
    a.push(x, y, deg)
    out, lines = [], []
    for at, w, _, s in books:  # 비죽 나온 책장
        u0, u1 = max(at + 5, 2), min(at + w - 5, length - 2)
        if u1 - u0 > 12:
            out.append([(u0, 0), (u0 + 2, s * 21), (u1 - 3, s * 23), (u1, 0)])
            lines += [[(u0 + 4, s * 15), (u1 - 5, s * 16.5)], [(u0 + 4, s * 18.4), (u1 - 5, s * 20)]]
    a.flat(a.shape(*out), "#fff8e6")
    a.flat(strokes(a, lines, 1.4), "#d9c39a")
    a.flat(m, "#4a2f2a")
    inner = a.grow(m, -2.6)
    for at, w, color, s in books:
        a.flat(a.shape(rect(at + 1.6, -7.6, at + w - 1.6, 7.6, 3)), color, clip=inner)
        a.flat(a.shape(rect(at + 8, -7.6, at + 12, 7.6), rect(at + w - 12, -7.6, at + w - 8, 7.6)), mix(color, CREAM, 0.75), clip=inner)
    a.pop()


def face(a, m, runs):
    """북쪽 벽의 벽지: 세로 줄무늬와 아래의 굽도리."""
    a.flat(m, PAPER)
    a.flat(a.shape(*[rect(x, -20, x + 16, a.h + 20) for x in range(6, a.w, 40)]), PAPER_D, clip=m)


def on_face(a, runs, y, tall, rng):
    """벽지에 거는 것: 창 하나와 액자. runs 는 벽지가 이어진 곳 (x0, x1), y 는 벽지의 위. 창의 가운데를 돌려준다."""
    windows = []
    for x0, x1 in runs:
        w, c, k = x1 - x0, y + tall / 2, tall / 80
        if w < 90:
            continue
        left = rng.random() < 0.5  # 창과 액자의 자리는 홀마다 다르다
        spot = float(rng.uniform(0.18, 0.34))
        cx = x0 + w * ((spot if left else 1 - spot) if w > 420 else 0.5)
        if w >= 160:
            for s in (-1, 1):  # 커튼
                a.put(a.shape(curve([(cx + s * 50, y + 9), (cx + s * 76, y + 9), (cx + s * 80, y + tall - 8), (cx + s * 62, y + tall - 6), (cx + s * 56, c)], closed=True)), "#f3b98f", 2.8)
            a.put(a.shape(rect(cx - 56, y + 11, cx + 56, y + tall - 9, 4)), CREAM, 3.2)
            a.put(a.shape(rect(cx - 47, y + 19, cx - 4, y + tall - 17, 2), rect(cx + 4, y + 19, cx + 47, y + tall - 17, 2)), "#cfe9f1", 2.4)
            a.flat(a.shape(ell(cx - 24, c + 9 * k, 13, 6), ell(cx - 17, c + 5 * k, 9, 7), ell(cx + 27, c - 4 * k, 11, 5)), "#ffffff")
            a.lines([(cx - 84, y + 8), (cx + 84, y + 8)], 6)
            a.lines([(cx - 83, y + 8), (cx + 83, y + 8)], 2, TRIM)
            windows.append((cx, y + tall))
        if w > 420:
            far = x0 + w * float(rng.uniform(0.62, 0.8))
            far = far if left else x0 + x1 - far
            for i, fx in enumerate((far - 41, far + 41)[::int(rng.choice([-1, 1]))]):
                h2 = (25, 19)[i]
                a.put(a.shape(rect(fx - 28, c - h2, fx + 28, c + h2, 3)), (TRIM, "#8fb4a0")[i], 3)
                a.flat(a.shape(rect(fx - 20, c - h2 + 8, fx + 20, c + h2 - 8)), CREAM)
                if i == 0:
                    fish_body(a, fx, c, 11, "#7dbdd6", "#e6f3f2", ol=1.8)
                else:
                    a.put(a.shape(ell(fx, c, 7)), "#efc25a", 1.8)
    return windows


# ---------- 벽 밖의 가구 (실제 크기의 그림 도장) ----------

def sofa():
    a = Art(372, 190, seed=611, wob=0.7)
    main, dark, pale = "#e8a27c", "#cf8661", "#f3bd9b"
    a.flat(a.shape(ell(186, 178, 172, 9)), INK, 0.2)
    for x in (40, 332):
        a.put(a.shape(rect(x - 9, 156, x + 9, 180, 4)), TRIM_D)
    a.put(a.shape(rect(26, 10, 346, 130, 26)), main)
    for x in (30, 190):
        a.put(a.shape(rect(x + 12, 26, x + 144, 108, 18)), pale, 3)
    a.put(a.shape(rect(26, 112, 346, 166, 12)), dark)
    for x in (44, 187):
        a.put(a.shape(rect(x, 92, x + 141, 136, 14)), pale)
    for x in (6, 318):
        a.put(a.shape(rect(x, 70, x + 48, 166, 20)), main)
    a.push(92, 84, -12)
    a.put(a.shape(curve([(-30, -26), (0, -22), (30, -26), (27, 0), (30, 26), (0, 22), (-30, 26), (-27, 0)], closed=True)), "#f6e2a8", 3)
    paw(a, 0, 2, 13, "#e3bf62")
    a.pop()
    return a


def table():
    """둥근 찻상과 찻잔."""
    a = Art(196, 136, seed=612, wob=0.7)
    a.flat(a.shape(ell(98, 124, 82, 8)), INK, 0.2)
    for x in (44, 152):
        a.put(a.shape([(x - 8, 60), (x + 8, 60), (x + 6, 124), (x - 6, 124)], r=2), TRIM_D)
    a.put(a.shape(ell(98, 60, 90, 32), ell(98, 68, 90, 32)), TRIM)
    a.put(a.shape(ell(98, 56, 90, 32)), "#ddb086")
    a.put(a.shape(ell(70, 56, 25, 9)), CREAM, 3)
    a.put(a.shape(ell(92, 42, 8, 8)), CREAM, 3)
    a.put(a.shape(rect(52, 28, 88, 56, (3, 3, 14, 14))), "#9cc4d4", 3)
    a.put(a.shape(rect(112, 50, 158, 62, 3)), "#d9695c", 3)
    return a


def lamp():
    a = Art(112, 236, seed=613, wob=0.7)
    a.flat(a.shape(ell(56, 226, 34, 7)), INK, 0.2)
    a.lines([(56, 80), (56, 218)], 10)
    a.lines([(56, 80), (56, 218)], 3.4, TRIM)
    a.put(a.shape(ell(56, 218, 30, 9)), TRIM)
    a.put(a.shape([(32, 12), (80, 12), (104, 88), (8, 88)], r=5), "#f7dd9c")
    a.lines([(12, 78), (100, 78)], 5, "#e9bd62")
    return a


def yarn_loose():
    a = Art(96, 60, seed=614, wob=0.5)
    a.flat(a.shape(ell(34, 52, 26, 5)), INK, 0.2)
    t = curve([(46, 48), (62, 54), (72, 42), (86, 50)])
    a.lines(t, 7.2)
    a.lines(t, 2.8, "#8fb4d0")
    a.put(a.shape(ell(34, 30, 23)), "#8fb4d0", 3.4)
    for k in (-10, 0, 10):
        a.lines(curve([(15, 34 + k), (34, 26 + k), (53, 30 + k)]), 2.4, "#6486ad", clip=a.shape(ell(34, 30, 20)))
    return a


def slippers():
    """집사의 실내화."""
    a = Art(108, 62, seed=615, wob=0.5)
    for x, y, deg in ((32, 30, -9), (76, 33, 5)):
        a.push(x, y, deg)
        a.flat(a.shape(ell(1, 24, 17, 5)), INK, 0.2)
        a.put(a.shape(curve([(0, -25), (14, -16), (14, 4), (12, 22), (0, 27), (-12, 22), (-14, 4), (-14, -16)], closed=True)), CREAM_D, 3.2)
        a.put(a.shape(curve([(0, -25), (14, -16), (15, 2), (0, 7), (-15, 2), (-14, -16)], closed=True)), "#9cc4d4", 3.2)
        a.flat(a.shape(ell(0, -8, 4)), CREAM)
        a.pop()
    return a


def fish_toy():
    a = Art(92, 62, seed=616, wob=0.5)
    a.flat(a.shape(ell(44, 54, 32, 5)), INK, 0.2)
    fish_body(a, 44, 31, 30, "#efc25a", "#fbe6a6", ol=3.2)
    return a


def lounge():
    """넓은 빈자리에 통째로 놓는 응접 자리: 깔개 위의 소파, 찻상, 등, 화분."""
    a = Art(566, 520, seed=617, wob=0.7)
    a.flat(a.shape(rect(26, 196, 540, 506, 26)), "#d9cfe0")
    a.flat(a.shape(rect(42, 212, 524, 490, 18)), "#cbbfd6")
    a.flat(a.shape(rect(50, 220, 516, 482, 14)), "#d9cfe0")
    for x in range(100, 500, 92):
        for y in (400, 452):
            paw(a, x + (46 if y == 452 else 0), y, 15, "#cbbfd6")
    im = a.render()
    for make, x, y in ((lamp, 6, 0), (sofa, 98, 78), (art_living.plant, 424, 44), (table, 186, 300), (yarn_loose, 416, 372)):
        im.alpha_composite(make().render(), (x, y))
    return im


# 이름, 그리는 함수, 한 홀에 몇 개까지. 큰 것부터 자리를 찾고, 자리가 없으면 놓지 않는다.
FURNITURE = (
    ("lounge", lounge, 1), ("sofa", sofa, 1), ("tower", art_living.cat_tower, 1), ("lamp", lamp, 1), ("plant", art_living.plant, 2), ("table", table, 1),
    ("basket", art_living.yarn_basket, 1), ("cushion", art_living.cushion, 1), ("slippers", slippers, 1), ("yarn", yarn_loose, 1),
    ("fish", fish_toy, 1), ("mouse", art_living.toy_mouse, 1),
)


def backdrop():
    """방 밖을 채우는 양탄자. 사방으로 이어진다."""
    a = Art(400, 400, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 420, 420)), CARPET)
    for x in range(0, 400, 100):
        for y in range(0, 400, 100):
            odd = (x + y) // 100 % 2
            a.flat(a.shape([(x + 50, y + 4), (x + 96, y + 50), (x + 50, y + 96), (x + 4, y + 50)], r=6), CARPET_L if odd else CARPET_D)
            if odd:
                paw(a, x + 50, y + 52, 15, CARPET)
    return a
