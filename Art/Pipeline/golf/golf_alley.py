"""골목 (홀 19–27): 저녁. 남보라 보도블록, 연보라 갓돌, 불 켜진 창, 기와지붕.

밤이라도 공, 컵, 분홍 발이 읽혀야 한다: 바닥의 밝기는 분홍과 3:1 이 되게 어둡게 묶어 두고 (golf_check.py 가 잰다), 바닥에 먹색에 가까운 것을 두지 않는다.
"""
import math

import numpy as np

import golf_zones as zones
from golf_backyard import ground, leaves, low_blocks
from golf_kit import CREAM, INK, OL, PAD, SS, Art, blob, curve, ell, fish_body, mix, paw, rect, sprite, strokes

import art_alley

PAVE, PAVE_D, PAVE_L, JOINT = "#464163", "#403b5b", "#4b466a", "#3f3a58"
DECAL = "#544f75"
CAP, CAP_D, CAP_J = "#cdc0dd", "#a99cc2", "#8f82aa"
WALL, WALL_D, WALL_L = "#6c5a86", "#5f4e78", "#79678f"
LIT, LIT_D = "#ffdf8e", "#f0b95a"
ROOF, ROOF_D, ROOF_L = "#33304f", "#292642", "#3e3a5e"
RIM, RIM_D, RIM_L = "#7f6b99", "#69567f", "#9582ae"
SHADE = "#17142a"
BRICK, BRICK_L, BRICK_D = "#d07f66", "#e09a7e", "#a85c49"
DUSK = (0.80, 0.76, 0.95)


def floor(a, m, box, rng):
    """보도블록: 두 장씩 짝을 지어 가로세로로 번갈아 놓인다. 줄눈과 바탕의 차이는 작다."""
    x0, y0, x1, y1 = box
    a.flat(m, JOINT)
    s = 74
    tones = {PAVE: [], PAVE_D: [], PAVE_L: []}
    for i in range(int(x0 // s) - 1, int(x1 // s) + 2):
        for j in range(int(y0 // s) - 1, int(y1 // s) + 2):
            x, y = i * s, j * s
            for k in range(2):
                q = rect(x + k * s / 2 + 1.1, y + 1.1, x + (k + 1) * s / 2 - 1.1, y + s - 1.1, 3) if (i + j) % 2 else rect(x + 1.1, y + k * s / 2 + 1.1, x + s - 1.1, y + (k + 1) * s / 2 - 1.1, 3)
                r = rng.random()
                tones[PAVE if r < 0.62 else PAVE_D if r < 0.82 else PAVE_L].append(q)
    for c, qs in tones.items():
        if qs:
            a.flat(a.shape(*qs), c, clip=m)
    # 맨홀: 바닥과 같은 색조의 납작한 무늬. 벽에서 떨어진 자리를 찾는다
    if (x1 - x0) > 300:
        r = 47
        for _ in range(60):
            cx, cy = rng.uniform(x0 + 70, x1 - 70), rng.uniform(y0 + 70, y1 - 70)
            q = a.shape(ell(cx, cy, r + 12))
            if not (q & ~m).any():
                a.flat(a.shape(ell(cx, cy, r)), JOINT)
                a.flat(a.shape(ell(cx, cy, r - 5)), DECAL)
                a.flat(a.shape(ell(cx, cy, r - 11)), PAVE_D)
                a.flat(a.shape(*[ell(cx + 29 * math.cos(t), cy + 29 * math.sin(t), 3.2, n=14) for t in np.arange(0, 6.2, math.pi / 5)]), DECAL)
                paw(a, cx, cy + 2, 17, DECAL)
                break


def light(a, m, runs, rng):
    """창에서 새어 나온 불빛: 바닥에 떨어지는 옅은 노란 사다리꼴. 끝이 두 단으로 옅어진다."""
    for tall, k in ((210, 0.05), (120, 0.06)):
        spots = [[(x - 40, y - 4), (x + 40, y - 4)] + curve([(x + 40 + tall * 0.14, y + tall), (x, y + tall + 16), (x - 40 - tall * 0.14, y + tall)], n=8) for x, y in runs]
        if spots:
            a.flat(a.shape(*spots), LIT, k, clip=m)


def high_wall(a, m, segs):
    """높은 벽: 담의 갓돌. 밝은 연보라라 어두운 바닥에서 먼저 보인다."""
    a.flat(m, INK)
    inner = a.flat(a.grow(m, -OL), CAP)
    for x, y, n, deg in segs:
        a.push(x, y, deg)
        k = max(1, round(n / 64))
        a.flat(a.shape(rect(0, 2.8, n, 12)), CAP_D, clip=inner)
        if k > 1:
            a.flat(a.shape(*[rect(n * i / k - 1.2, -12, n * i / k + 1.2, 12) for i in range(1, k)]), CAP_J, clip=inner)
        a.pop()


def low_wall(a, m, seg, rng):
    """낮은 것: 한 줄로 놓인 붉은 벽돌. 부스러기가 옆으로 흩어져 있다."""
    x, y, length, deg = seg
    a.push(x, y, deg)
    a.flat(a.shape(*[blob(u + rng.uniform(-9, 9), s * rng.uniform(13, 18), rng.uniform(3, 6), rng.uniform(2.4, 4), int(rng.integers(1, 9999)), n=6)
                     for u in np.arange(4, length, 26) for s in (-1, 1)]), BRICK_D, 0.8)
    a.pop()
    low_blocks(a, m, seg, (BRICK, BRICK_L, mix(BRICK, BRICK_D, 0.35)), BRICK_D, (42, 42, 36, 46), INK)


def rim_paint(a, m, path, rng):
    """방을 두르는 담의 옆면: 벽돌 한 줄."""
    joints, pale = [], []
    for i in range(0, len(path) - 6, 17):
        (x, y), (u, v) = path[i], path[i + 5]
        n = math.hypot(u - x, v - y) or 1.0
        tx, ty = (u - x) / n, (v - y) / n
        joints.append([(x - ty * 20, y + tx * 20), (x + ty * 20, y - tx * 20)])
        if rng.random() < 0.3:
            q = path[min(i + 8, len(path) - 1)]
            pale.append(ell(q[0], q[1], 13, n=4, a0=45, a1=405))
    a.flat(a.shape(*pale) if pale else np.zeros_like(m), RIM_L, clip=m)
    a.flat(strokes(a, joints, 2.4), RIM_D, clip=m)


def block_paint(a, m, rng):
    """벽으로 둘러싸인 덩이: 낮은 창고의 양철 지붕과 불 켜진 천창."""
    x0, y0, x1, y1 = zones.box_of(m)
    a.flat(a.shape(*[rect(x, y0 - 5, x + 9, y1 + 5) for x in np.arange(x0 + 4, x1, 22)]), RIM, clip=m)
    a.flat(a.shape(*[rect(x + 9, y0 - 5, x + 11.4, y1 + 5) for x in np.arange(x0 + 4, x1, 22)]), mix(RIM_D, SHADE, 0.25), clip=m)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    q = a.shape(rect(cx - 52, cy - 36, cx + 52, cy + 36))
    if not (q & ~m).any():
        a.put(a.shape(rect(cx - 40, cy - 25, cx + 40, cy + 25, 4)), "#8b77a6", 3.2)
        glass = a.put(a.shape(rect(cx - 32, cy - 17, cx + 32, cy + 17, 1)), LIT, 2.4)
        a.lines([(cx, cy - 18), (cx, cy + 18)], 3.4, "#8b77a6", clip=glass)
        a.lines([(cx - 33, cy), (cx + 33, cy)], 3.4, "#8b77a6", clip=glass)


def face(a, m, runs):
    """북쪽: 집의 벽돌 벽."""
    a.flat(m, WALL_D)
    ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    lab_top = ys[0] / SS - PAD
    x0, x1, y1 = xs[0] / SS - PAD, xs[-1] / SS - PAD, ys[-1] / SS - PAD
    rng = np.random.default_rng(int(x0) * 7 + int(y1))
    main, light_ = [], []
    r = 0
    y = lab_top
    while y < y1 + 10:
        x = x0 - (0 if r % 2 else 19)
        while x < x1 + 10:
            (light_ if rng.random() < 0.16 else main).append(rect(x + 1, y + 1, x + 37, y + 15, 2))
            x += 38
        y += 16
        r += 1
    a.flat(a.shape(*main), WALL, clip=m)
    if light_:
        a.flat(a.shape(*light_), WALL_L, clip=m)


def on_face(a, runs, y, tall, rng):
    """불 켜진 창(하나에는 고양이 그림자), 외등, 생선 가게 등, 화분 선반. 창의 가운데를 돌려준다."""
    lit = []
    for x0, x1 in runs:
        w, c = x1 - x0, y + tall / 2
        if w < 90:
            continue
        n = 1 if w < 330 else 2 if w < 560 else 3
        kinds = [int(v) for v in rng.permutation(4)]
        for i in range(n):
            cx = x0 + w * (i + 0.5) / n + rng.uniform(-14, 14)
            window(a, cx, c, tall, kinds[i])
            lit.append((cx, y + tall))
        for i in range(1, n):  # 창과 창 사이
            q = x0 + w * i / n
            (street_lamp if (i + kinds[0]) % 2 else fish_sign)(a, q, y, tall)
    return lit


def window(a, cx, c, tall, kind):
    h = tall / 2 - 13
    a.put(a.shape(rect(cx - 46, c - h, cx + 46, c + h + 1, 3)), "#8b77a6", 3.2)
    glass = a.put(a.shape(rect(cx - 39, c - h + 7, cx + 39, c + h - 6, 1)), LIT, 2.4)
    if kind == 0:  # 창가의 고양이 그림자
        a.flat(a.shape(ell(cx + 16, c + 14, 15, 17), ell(cx + 16, c - 2, 11, 10), [(cx + 6, c - 4), (cx + 7, c - 18), (cx + 15, c - 10)], [(cx + 26, c - 4), (cx + 25, c - 18), (cx + 17, c - 10)],), "#6b5170", clip=glass)
    elif kind == 1:  # 커튼
        for s in (-1, 1):
            a.flat(a.shape(curve([(cx + s * 42, c - 40), (cx + s * 12, c - 40), (cx + s * 24, c), (cx + s * 40, c + 30)], closed=True, n=6)), LIT_D, clip=glass)
    elif kind == 2:  # 화분
        a.flat(a.shape([(cx - 26, c + 12), (cx - 8, c + 12), (cx - 11, c + 30), (cx - 23, c + 30)]), "#a85c49", clip=glass)
        a.flat(a.shape(ell(cx - 24, c + 2, 6, 11), ell(cx - 10, c + 2, 6, 11), ell(cx - 17, c - 4, 6, 12)), "#5f7a5a", clip=glass)
    else:  # 갓등
        a.flat(a.shape(rect(cx - 1.4, c - 40, cx + 1.4, c - 14), [(cx - 15, c - 3), (cx + 15, c - 3), (cx + 7, c - 16), (cx - 7, c - 16)]), "#a85c49", clip=glass)
    a.lines([(cx, c - h + 6), (cx, c + h - 6)], 3.6, "#8b77a6", clip=glass)
    a.put(a.shape(rect(cx - 52, c + h - 3, cx + 52, c + h + 5, 2)), CAP, 2.8)


def street_lamp(a, x, y, tall):
    c = y + tall / 2
    a.flat(a.shape(ell(x, c + 4, 31)), LIT, 0.2, clip=a.shape(rect(x - 40, y + 3, x + 40, y + tall)))
    a.lines(curve([(x, y + tall - 6), (x, y + 24), (x + 1, y + 20)]), 7)
    a.lines(curve([(x, y + tall - 6), (x, y + 24)]), 2.8, CAP)
    a.put(a.shape([(x - 15, c - 6), (x + 15, c - 6), (x + 8, c - 20), (x - 8, c - 20)], r=2), "#8b77a6", 3)
    a.put(a.shape(ell(x, c + 1, 9.5)), "#fff1bf", 3)


def fish_sign(a, x, y, tall):
    """생선 모양 간판 (글자 없음)."""
    c = y + tall / 2
    a.lines([(x - 26, y + 14), (x + 26, y + 14)], 6)
    for s in (-14, 14):
        a.lines([(x + s, y + 14), (x + s, c - 8)], 3)
    a.put(a.shape(rect(x - 31, c - 14, x + 31, c + 24, 8)), LIT, 3)
    fish_body(a, x - 1, c + 5, 12, "#5a8fb0", "#e6f3f2", ol=2)


# ---------- 벽 밖의 물건 ----------

def vending():
    """음료 자판기: 불이 켜져 있다."""
    a = Art(134, 214, seed=651, wob=0.6)
    ground(a, 67, 204, 56, 7)
    a.put(a.shape(rect(12, 12, 122, 202, 8)), "#6fb6c9")
    glass = a.put(a.shape(rect(22, 24, 112, 122, 5)), "#fff3c4", 3.2)
    for y in (56, 88, 120):
        for i, c in enumerate(("#e2564a", "#f0c04e", "#6fae66", "#7f9ddb")):
            x = 34 + i * 22
            a.put(a.shape(rect(x - 7, y - 23, x + 7, y - 2, 3)), c if (i + y) % 3 else CREAM, 2.2, clip=glass)
        a.lines([(22, y), (112, y)], 2.8, "#8a7a5a", clip=glass)
    a.put(a.shape(rect(24, 134, 62, 148, 4)), CREAM, 2.8)
    a.put(a.shape(ell(98, 144, 7)), "#f0c04e", 2.8)
    a.put(a.shape(rect(24, 162, 110, 188, 5)), "#3f5f74", 3.2)
    return a


def lamp_post():
    """켜진 가로등."""
    a = Art(118, 252, seed=652, wob=0.5)
    ground(a, 46, 243, 24, 6)
    a.flat(a.shape(ell(78, 50, 38)), LIT, 0.3)
    a.flat(a.shape(ell(78, 50, 26)), LIT, 0.4)
    pole = curve([(46, 240), (46, 60), (50, 28), (76, 22)])
    a.lines(pole, 11)
    a.lines(pole, 4, "#8b8fae")
    a.put(a.shape([(60, 40), (96, 40), (88, 20), (68, 20)], r=3), "#8b8fae")
    a.put(a.shape(ell(78, 48, 12)), "#fff6d0", 3.4)
    a.put(a.shape(rect(33, 228, 59, 243, 4)), "#8b8fae")
    return a


def bicycle():
    a = Art(212, 142, seed=653, wob=0.6)
    ground(a, 106, 132, 90, 6)
    for x in (48, 164):
        a.lines(ell(x, 94, 34), 11, closed=True)
        a.lines(ell(x, 94, 34), 3.4, "#c9c6d8", closed=True)
        for t in range(0, 180, 45):
            c, s = 31 * math.cos(math.radians(t)), 31 * math.sin(math.radians(t))
            a.lines([(x - c, 94 - s), (x + c, 94 + s)], 1.8, "#8b8fae")
    body = ([(48, 94), (78, 50), (138, 50), (104, 94), (48, 94)], [(78, 50), (104, 94)], [(164, 94), (136, 40), (134, 26)])
    for p in body:
        a.lines(p, 11)
    for p in body:
        a.lines(p, 4.6, "#6fb6c9")
    a.lines([(78, 50), (74, 34)], 9)
    a.put(a.shape(curve([(56, 28), (76, 24), (94, 30), (78, 38), (60, 38)], closed=True, n=6)), "#7a5a4a", 3.2)
    a.lines(curve([(120, 26), (134, 24), (150, 30)]), 8)
    a.put(a.shape([(146, 34), (188, 34), (182, 62), (152, 62)], r=3), "#c98f55", 3.2)
    a.put(a.shape(ell(104, 94, 8)), "#f0c04e", 3)
    return a


def crates():
    """생선 상자 셋."""
    a = Art(152, 146, seed=654, wob=0.6)
    ground(a, 76, 136, 64, 7)
    for x, y, w, c in ((10, 88, 66, "#6f8fc9"), (78, 88, 64, "#c98f55"), (38, 40, 70, "#6fae8e")):
        m = a.put(a.shape(rect(x, y, x + w, y + 46, 4)), c)
        for k in (0.3, 0.62):
            a.lines([(x + 9, y + 46 * k), (x + w - 9, y + 46 * k)], 5, mix(c, INK, 0.35), clip=m)
    fish_body(a, 72, 33, 17, "#8fc4d6", "#eef6f4", ol=3)
    return a


def box_stack():
    a = Art(164, 152, seed=655, wob=0.7)
    ground(a, 82, 142, 70, 7)
    art_alley.carton(a, 14, 140, 82, 60, 16, label="paw")
    art_alley.carton(a, 96, 140, 56, 44, 12)
    art_alley.carton(a, 36, 64, 62, 42, 12, label="fish")
    return a


def bench():
    """동네 평상."""
    a = Art(212, 106, seed=656, wob=0.6)
    ground(a, 106, 96, 92, 7)
    for x in (24, 98, 172):
        a.put(a.shape(rect(x, 52, x + 16, 96, 3)), "#8a6448")
    m = a.put(a.shape([(24, 18), (188, 18), (204, 56), (8, 56)], r=3), "#d0a06d")
    for k in range(1, 6):
        x = 24 + 164 * k / 6
        a.lines([(x, 18), (8 + 196 * k / 6, 56)], 2.4, "#a37546", clip=m)
    a.put(a.shape(rect(8, 54, 204, 66, 3)), "#b98754")
    a.put(a.shape(ell(148, 34, 20, 9)), "#e2564a", 3)
    a.put(a.shape(ell(66, 34, 17, 8)), CREAM, 3)
    a.put(a.shape(rect(58, 18, 74, 34, 4)), "#8fc4d6", 3)
    return a


def cone():
    a = Art(76, 88, seed=657, wob=0.5)
    ground(a, 38, 79, 30, 6)
    m = a.put(a.shape([(31, 10), (45, 10), (58, 70), (18, 70)], r=4), "#6f9ddb")
    for y in (30, 52):
        a.flat(a.shape(rect(0, y, 76, y + 10)), CREAM, clip=a.grow(m, -2))
    a.put(a.shape(rect(8, 66, 68, 80, 4)), "#5680bd")
    return a


def milk_bowl():
    """누가 내놓은 밥그릇."""
    a = Art(98, 56, seed=658, wob=0.4)
    ground(a, 48, 49, 38, 5)
    a.put(a.shape([(8, 22), (88, 22), (76, 50), (20, 50)], r=5), "#6fb6c9")
    a.put(a.shape(ell(48, 22, 40, 11)), "#fdfbf3", 3.2)
    paw(a, 48, 38, 8, "#d9eff4")
    return a


def tyre():
    a = Art(96, 88, seed=659, wob=0.5)
    ground(a, 48, 79, 36, 6)
    a.put(a.shape(ell(48, 44, 36)), "#6a6680")
    a.lines(ell(48, 44, 28), 3, "#514d66", closed=True)
    a.put(a.shape(ell(48, 44, 17)), "#a9a4c0", 3.2)
    a.flat(a.shape(ell(48, 44, 6)), INK)
    return a


def tin_can():
    """누워 있는 빈 깡통."""
    a = Art(66, 38, seed=660, wob=0.3)
    ground(a, 34, 32, 26, 4)
    m = a.put(a.shape(rect(12, 6, 52, 32, 5)), "#6fae8e", 2.8)
    a.flat(a.shape(rect(24, 0, 38, 40)), CREAM, clip=a.grow(m, -1.6))
    a.put(a.shape(ell(52, 19, 6, 13)), "#d9d4e4", 2.8)
    return a


def fish_bone():
    a = Art(84, 38, seed=662, wob=0.3)
    ground(a, 42, 32, 32, 4)
    bone = ([(26, 19), (66, 19)], [(38, 10), (36, 28)], [(48, 11), (46, 27)], [(57, 13), (56, 25)])
    a.flat(strokes(a, bone, 9), INK)
    a.put(a.shape(curve([(6, 20), (16, 8), (28, 12), (28, 26), (16, 31)], closed=True, n=6)), CREAM, 2.8)
    a.put(a.shape([(62, 19), (78, 8), (74, 19), (78, 30)], r=1), CREAM, 2.8)
    a.flat(strokes(a, bone, 4), CREAM)
    a.flat(a.shape(ell(15, 18, 2.4)), INK)
    return a


def maple():
    """바람에 날려 온 잎 둘."""
    a = Art(70, 38, seed=663, wob=0.3)
    for x, y, d, c in ((21, 18, -30, "#e0a35a"), (48, 21, 50, "#c98a5a")):
        a.push(x, y, d)
        m = a.put(a.shape(curve([(-15, 0), (0, -10), (15, 0), (0, 10)], closed=True, n=6)), c, 2.6)
        a.lines([(-22, 0), (10, 0)], 2.2, mix(c, INK, 0.45))
        a.pop()
    return a


FURNITURE = (
    ("vending", vending, 1), ("lamp", lamp_post, 2), ("bicycle", bicycle, 1), ("boxes", box_stack, 1), ("bench", bench, 1), ("crates", crates, 1),
    ("can", art_alley.trash_can, 1), ("pallet", art_alley.pallet, 1), ("pot", art_alley.pot_a, 2), ("lettuce", art_alley.pot_b, 1), ("bag", art_alley.trash_bag, 1),
    ("tyre", tyre, 1), ("cone", cone, 2), ("bone", fish_bone, 1), ("tin", tin_can, 1), ("bowl", milk_bowl, 1), ("maple", maple, 1),
)


@sprite("SPR_Alley_Backdrop", "Course", tiled=True, ppu=100, note="방 밖을 채우는 무늬. 사방으로 되풀이 (4 u 마다)")
def backdrop():
    """방 밖을 채우는 기와지붕. 사방으로 이어진다."""
    a = Art(400, 400, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 420, 420)), ROOF_D)
    rng = np.random.default_rng(661)
    w, h = 50, 40
    tone = rng.random((10, 8))
    for r in range(-1, 11):
        for c in range(-1, 9):
            x, y = c * w + (w / 2 if r % 2 else 0), r * h
            k = tone[r % 10, c % 8]
            tile = [(x + 2, y - 6), (x + w - 2, y - 6)] + ell(x + w / 2, y + 16, w / 2 - 2, 21, 16, 0, 180)
            a.flat(a.shape(tile), ROOF_L if k < 0.16 else ROOF)
    for x, y in ((75, 97), (275, 257)):
        paw(a, x, y - 40, 13, ROOF_D)
    return a


COURSE = dict(
    floor=floor, light=light,
    zones=dict(water=zones.water("#3f86b8", "#3574a6", "#a9dcec", "#37335a", "#8fcbe4"),
               sand=zones.sand("#b9a27d", "#97815f", "#d2bd95", "#857256"),
               slope=zones.slope("#5b567e", "#3f3a5b"), sun=zones.sun("#f5d06f", "#ffeaa6", "#fff6d2", 0.9), nip=zones.nothing),
    slope_marks=zones.slope_marks("#a79fd0"),
    high=high_wall, low=low_wall, face=face, on_face=on_face, face_tall=80,
    rim=24, rim_color=RIM, rim_paint=rim_paint, block_color=RIM_D, block_paint=block_paint,
    shade=(SHADE, 0.42), shadow_high=(9, 15), shadow_low=(3, 5),
    furniture=FURNITURE, tint=DUSK, backdrop=backdrop,
)
