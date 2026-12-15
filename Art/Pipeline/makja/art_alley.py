"""뒷골목: 바닥, 벽돌 담, 길목 벽, 무너지는 상자 더미, 쓰레기통과 화분, 출발선과 결승 아치. 길목 번호는 네 맵이 함께 쓴다."""
import math

import numpy as np

from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star

ASPHALT, ASPHALT_D, ASPHALT_L = "#aaa7b1", "#9c98a5", "#b7b4bd"
PAVER, PAVER_D, PAVER_L = "#b8b1ae", "#a69e9d", "#c4bebb"
BRICK, BRICK_D, BRICK_L, MORTAR = "#d18f7d", "#c27f6f", "#dda18d", "#a9675c"
CAP, CAP_D = "#f1dfc6", "#dcc4a6"
CARD, CARD_D, CARD_L, TAPE = "#dca86f", "#c28c55", "#ecc08c", "#f6dfb4"
CREAM = "#fff6e3"
BASE = 12  # 길목 조각 아래의 그림자 띠 (피벗은 그 위)


def specks(a, n, colors, size, seed, w, h, margin=0):
    rng = np.random.default_rng(seed)
    for i in range(n):
        x, y = rng.uniform(margin, w - margin), rng.uniform(margin, h - margin)
        s = rng.uniform(*size)
        a.flat(a.shape(ell(x, y, s, s * 0.7, 10)), colors[i % len(colors)])


def shadow_strip(a, x0, x1, y, h=BASE):
    """길목 벽 밑의 납작한 그늘 (반투명 한 색)."""
    a.flat(a.shape(rect(x0, y - 4, x1, y + h - 1, (0, 0, 6, 6))), INK, 0.22)


# ---------- 바닥 ----------

@sprite("SPR_AlleyGround_A", "Alley", tiled=True)
def ground_a():
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), ASPHALT)
    for i, (x, y, rx, ry) in enumerate(((80, 70, 70, 34), (260, 190, 84, 40), (110, 285, 60, 26))):
        a.flat(a.shape(blob(x, y, rx, ry, 20 + i, 0.2)), mix(ASPHALT, ASPHALT_L, 0.26))
    specks(a, 90, (ASPHALT_D, ASPHALT_L, ASPHALT_D), (1.4, 3.0), 3, 350, 350)
    return a


@sprite("SPR_AlleyGround_B", "Alley", tiled=True)
def ground_b():
    """보도블록. 줄눈은 바탕보다 조금만 짙어 고양이의 먹선과 헷갈리지 않는다."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), PAVER_D)
    rng = np.random.default_rng(8)
    bw, bh = 70, 50
    for r in range(7):
        off = 0 if r % 2 == 0 else bw / 2
        for c in range(5):
            x, y = c * bw + off, r * bh
            t = rng.uniform()
            col = PAVER if t < 0.66 else mix(PAVER, PAVER_L, 0.7) if t < 0.86 else mix(PAVER, PAVER_D, 0.35)
            a.flat(a.shape(rect(x + 1.6, y + 1.6, x + bw - 1.6, y + bh - 1.6, 6)), col)
    specks(a, 34, (PAVER_D, PAVER_L), (1.4, 2.6), 4, 350, 350)
    return a


@sprite("SPR_AlleyGround_Seam", "Alley", tiled=True)
def ground_seam():
    """아스팔트와 보도블록이 만나는 곳의 경계석 줄 (가로로 되풀이)."""
    a = Art(100, 36, wrap="x", wob=0)
    a.flat(a.shape(rect(-20, 2, 120, 34)), "#8d8794")
    for x in (-50, 0, 50):
        a.flat(a.shape(rect(x + 1.5, 5, x + 48.5, 31, 4)), "#c9c4c2")
    return a


def crack(pts, branches, w, h):
    a = Art(w, h, wob=1.4, seed=5)
    a.lines(pts, 3.4, ASPHALT_D)
    for b in branches:
        a.lines(b, 2.6, ASPHALT_D)
    return a


@sprite("SPR_AlleyDecal_CrackA", "Alley")
def crack_a():
    return crack([(8, 20), (40, 34), (62, 26), (96, 50), (128, 44), (152, 62)], [[(62, 26), (74, 8)], [(96, 50), (90, 76)]], 160, 84)


@sprite("SPR_AlleyDecal_CrackB", "Alley")
def crack_b():
    return crack([(20, 8), (30, 40), (18, 66), (40, 96), (34, 122)], [[(30, 40), (56, 50), (66, 44)], [(40, 96), (62, 108)]], 76, 130)


@sprite("SPR_AlleyDecal_Patch", "Alley")
def patch():
    a = Art(170, 120, seed=3)
    m = a.shape(rect(8, 8, 162, 112, 14))
    a.put(m, mix(ASPHALT, ASPHALT_D, 0.55), 3.0, ASPHALT_D)
    specks(a, 14, (ASPHALT_D, ASPHALT), (1.4, 2.6), 9, 170, 120, 22)
    return a


@sprite("SPR_AlleyDecal_Puddle", "Alley")
def puddle():
    a = Art(180, 96, seed=4)
    m = a.shape(blob(90, 48, 78, 36, 6, 0.14))
    a.put(m, "#a9c3cf", 3.0, "#8c97a6")
    a.flat(a.shape(blob(72, 38, 34, 9, 2, 0.1)), "#c9dde3", clip=m)
    a.flat(a.shape(blob(122, 58, 16, 5, 3, 0.1)), "#c9dde3", clip=m)
    return a


@sprite("SPR_AlleyDecal_ChalkArrow", "Alley")
def chalk_arrow():
    """분필로 그은 위쪽 화살표. 바닥에서 달리는 방향을 알린다."""
    a = Art(130, 170, seed=12, wob=1.8)
    a.flat(a.line([(64, 158), (66, 24)], 11) | a.line([(22, 72), (66, 18), (108, 70)], 11), CREAM, 0.72)
    return a


@sprite("SPR_AlleyDecal_ChalkFish", "Alley")
def chalk_fish():
    a = Art(180, 110, seed=14, wob=1.8)
    body = curve([(18, 55), (56, 22), (108, 34), (134, 55), (108, 78), (56, 88)], closed=True)
    ls = a.line(body, 7, True) | a.line([(130, 55), (164, 28), (160, 55), (166, 84), (130, 55)], 7) | a.line(ell(46, 48, 3), 5, True)
    for x in (74, 92, 110):
        ls |= a.line(curve([(x, 42), (x + 7, 55), (x, 68)]), 5)
    a.flat(ls, CREAM, 0.72)
    return a


@sprite("SPR_AlleyDecal_Manhole", "Alley")
def manhole():
    """맨홀. 가운데에 발바닥 무늬. 선은 바닥 톤의 짙은 색이라 밟는 물건으로 읽힌다."""
    a = Art(140, 100, seed=6, wob=0.6)
    dark, mid, light = "#77737f", "#8f8b97", "#a19da8"
    a.flat(a.shape(ell(70, 50, 66, 46)), dark)
    a.flat(a.shape(ell(70, 49, 60, 41)), light)
    inner = a.flat(a.shape(ell(70, 49, 52, 35)), mid)
    for i in range(16):
        t = math.radians(i * 22.5)
        a.flat(a.shape(ell(70 + 45 * math.cos(t), 49 + 29.5 * math.sin(t), 4.2, 3.2, 12)), light, clip=inner)
    paw(a, 70, 52, 20, light, sy=0.72)
    return a


def paw(a, x, y, s, color, sy=1.0, alpha=1.0, put=None):
    """발바닥 도장: 큰 볼록살 하나와 발가락 넷."""
    parts = [curve([(x - s * 0.62, y + s * 0.42 * sy), (x - s * 0.36, y - s * 0.08 * sy), (x, y - s * 0.26 * sy), (x + s * 0.36, y - s * 0.08 * sy),
                    (x + s * 0.62, y + s * 0.42 * sy), (x + s * 0.28, y + s * 0.62 * sy), (x, y + s * 0.54 * sy), (x - s * 0.28, y + s * 0.62 * sy)], closed=True)]
    for dx, dy, r in ((-0.78, -0.26, 0.2), (-0.3, -0.7, 0.23), (0.3, -0.7, 0.23), (0.78, -0.26, 0.2)):
        parts.append(ell(x + dx * s, y + dy * s * sy, r * s, r * s * 1.2 * sy, 24))
    m = a.shape(*parts)
    if put:
        a.put(m, color, put)
    else:
        a.flat(m, color, alpha)
    return m


@sprite("SPR_AlleyDecal_Drain", "Alley")
def drain():
    a = Art(150, 66, seed=7, wob=0.6)
    a.flat(a.shape(rect(4, 6, 146, 60, 8)), "#77737f")
    a.flat(a.shape(rect(10, 11, 140, 54, 5)), "#a19da8")
    for i in range(8):
        a.flat(a.shape(rect(18 + i * 15, 17, 26 + i * 15, 48, 4)), "#6b6773")
    return a


@sprite("SPR_AlleyDecal_PawPrints", "Alley")
def paw_prints():
    a = Art(110, 190, seed=8)
    for i, (x, y) in enumerate(((34, 164), (74, 128), (36, 88), (76, 50))):
        a.push(x, y, -8 if i % 2 == 0 else 8)
        paw(a, 0, 0, 20, ASPHALT_L, 0.85, 0.85)
        a.pop()
    return a


# ---------- 길목 ----------

def bricks(a, x0, y0, x1, y1, seed, bw=40, rh=21, clip=None, period=None):
    """벽돌 줄. 줄눈은 얇고 짙은 벽돌색, 벽돌 몇 장만 밝거나 어둡다. period 만큼 되풀이된다."""
    a.flat(a.shape(rect(x0, y0, x1, y1)), MORTAR, clip=clip)
    rng = np.random.default_rng(seed)
    period = period or int((x1 - x0) / bw + 2)
    rows = int(math.ceil((y1 - y0) / rh))
    pick = rng.uniform(size=(rows, period))
    for r in range(rows):
        off = 0 if r % 2 == 0 else -bw / 2
        for c in range(int((x1 - x0) / bw) + 3):
            x = x0 + off + c * bw
            t = pick[r, c % period]
            col = BRICK if t < 0.6 else BRICK_L if t < 0.82 else BRICK_D
            m = a.shape(rect(x + 1.3, y0 + r * rh + 1.3, x + bw - 1.3, y0 + (r + 1) * rh - 1.3, 2.5))
            a.flat(m, col, clip=a.shape(rect(x0, y0, x1, y1)) if clip is None else clip)


@sprite("SPR_AlleyChoke_Wall", "Alley", pivot=(0.5, BASE / 148), border=(20, 0, 20, 0), tiled=True)
def choke_wall():
    """길목 벽. 가운데 120 px 이 되풀이되고 양끝 20 px 은 고정이라 어떤 폭으로도 늘어난다. 윗면(밝은 갓돌)과 앞면(벽돌)."""
    a = Art(160, 148, wob=0)
    w, yb = 160, 148 - BASE
    shadow_strip(a, 2, w - 2, yb)
    a.flat(a.shape(rect(1, 4, w - 1, yb, 6)), INK)
    face = a.shape(rect(1 + OL, 50, w - 1 - OL, yb - OL, (0, 0, 3, 3)))
    bricks(a, 0, 52, w, 52 + 84, 5, clip=face, period=3)
    a.flat(a.shape(rect(0, 50, w, 60)), BRICK_D, clip=face)
    cap = a.shape(rect(1 + OL, 4 + OL, w - 1 - OL, 48, 4))
    a.flat(cap, CAP)
    a.flat(a.shape(rect(0, 39, w, 48)), CAP_D, clip=cap)
    for x in (50, 110):
        a.lines([(x, 6), (x, 46)], 2.2, CAP_D, clip=cap)
    return a


@sprite("SPR_Gap_Post", "Common", pivot=(0.5, BASE / 186))
def choke_post():
    """틈의 양쪽에 서는 기둥 (네 맵이 함께 쓴다). 네모난 벽 사이에서 '여기가 열린 곳' 을 노랑으로 가리킨다."""
    a = Art(48, 186, wob=0.5)
    yb = 186 - BASE
    a.flat(a.shape(ell(24, yb, 21, 8)), INK, 0.22)
    body = a.put(a.shape(rect(9, 24, 39, yb, (6, 6, 10, 10))), "#ffd977")
    for i in range(5):
        y = 46 + i * 34
        a.flat(a.shape([(0, y + 13), (48, y - 9), (48, y + 7), (0, y + 29)]), "#5b5364", clip=a.grow(body, -OL * 0.4))
    a.put(a.shape(ell(24, 22, 17, 14)), "#ffe9ac")
    return a


@sprite("SPR_Gap_Mark", "Common", border=(10, 0, 10, 0), tiled=True)
def gap_mark():
    """열린 틈의 바닥에 까는 밝은 띠 (네 맵이 함께 쓴다). 가로로 되풀이된다. 사선 한 무늬가 40 px."""
    a = Art(100, 84, wob=0)
    for i in range(-3, 5):
        x = 10 + i * 40
        a.flat(a.shape([(x, 78), (x + 20, 78), (x + 48, 6), (x + 28, 6)]), CREAM, 0.5)
    return a


# ---------- 상자 더미 3단계 ----------

def carton(a, x, y, w, h, top, color=CARD, tape=True, label=None):
    """골판지 상자 하나. (x, y) 는 앞면 왼쪽 아래, top 은 윗면의 깊이."""
    front = a.put(a.shape(rect(x, y - h, x + w, y, 3)), color)
    lid = a.put(a.shape([(x, y - h), (x + w, y - h), (x + w - 5, y - h - top), (x + 5, y - h - top)]), CARD_L)
    if tape:
        a.flat(a.shape(rect(x + w / 2 - 7, y - h - top, x + w / 2 + 7, y - h)), TAPE, clip=a.grow(lid, -2))
        a.flat(a.shape(rect(x + w / 2 - 7, y - h, x + w / 2 + 7, y - h + h * 0.3)), TAPE, clip=a.grow(front, -2))
    if label == "fish":
        little_fish(a, x + w * 0.5, y - h * 0.34, w * 0.26, CARD_D)
    elif label == "paw":
        paw(a, x + w * 0.72, y - h * 0.3, min(w, h) * 0.17, CARD_D)
    elif label == "up":
        for k in (0, 1):
            cx = x + w * (0.22 + 0.2 * k)
            a.lines([(cx, y - 8), (cx, y - 24)], 3, CARD_D)
            a.lines([(cx - 6, y - 18), (cx, y - 25), (cx + 6, y - 18)], 3, CARD_D)


def little_fish(a, x, y, s, color, flip=1):
    a.flat(a.shape(ell(x, y, s * 0.72, s * 0.4), [(x + flip * s * 0.5, y), (x + flip * s * 1.1, y - s * 0.42), (x + flip * s * 1.1, y + s * 0.42)]), color)


@sprite("SPR_AlleyBoxPile_1", "Alley", pivot=(0.5, 14 / 226))
def box_1():
    a = Art(196, 226, seed=21)
    a.flat(a.shape(ell(98, 208, 88, 13)), INK, 0.22)
    carton(a, 14, 212, 88, 66, 20, label="fish")
    carton(a, 100, 212, 80, 58, 20, "#d39c62", label="up")
    carton(a, 28, 130, 70, 48, 16, "#e2b27b")
    carton(a, 97, 138, 74, 52, 16, label="paw")
    carton(a, 62, 70, 66, 42, 14, "#d39c62", label=None)
    return a


@sprite("SPR_AlleyBoxPile_2", "Alley", pivot=(0.5, 14 / 226))
def box_2():
    """한 번 맞은 더미: 위쪽이 기울고 테이프가 터졌다. 금색 떨림선이 '한 번 더' 를 알린다."""
    a = Art(196, 226, seed=22)
    a.flat(a.shape(ell(98, 208, 90, 13)), INK, 0.22)
    carton(a, 10, 212, 88, 62, 18, label="fish")
    a.lines([(26, 178), (38, 190), (32, 200)], 3, CARD_D)
    carton(a, 100, 212, 82, 54, 18, "#d39c62", label="up")
    a.push(62, 134, 9)
    carton(a, -36, 0, 70, 48, 15, "#e2b27b")
    a.pop()
    a.push(140, 142, 15)
    carton(a, -38, -2, 74, 50, 15, label="paw")
    a.pop()
    a.push(118, 74, 27)
    carton(a, -34, 0, 64, 40, 13, "#d39c62", tape=False)
    a.put(a.shape([(-34, -42), (-2, -42), (-10, -62), (-44, -56)]), CARD_L)
    a.put(a.shape([(30, -42), (2, -42), (12, -60), (42, -54)]), CARD_L)
    a.pop()
    for p in ([(20, 92), (10, 78)], [(34, 78), (30, 60)], [(178, 78), (190, 70)]):
        a.lines(p, 6, INK)
        a.lines(p, 3, "#ffd977")
    return a


@sprite("SPR_AlleyBoxPile_3", "Alley", pivot=(0.5, 0.5))
def box_3():
    """무너진 뒤: 납작해진 골판지. 밟고 지나가는 바닥이라 먹선 없이 낮은 대비로 둔다 (새 틈)."""
    a = Art(210, 130, seed=23)
    edge = "#a88662"
    for x, y, w, h, deg, c in ((58, 46, 84, 46, -12, "#cbab86"), (146, 42, 88, 44, 9, "#c4a27c"), (104, 84, 108, 50, -4, "#d3b48f"), (38, 94, 46, 30, 20, "#c4a27c"), (174, 92, 48, 30, -18, "#cbab86")):
        a.push(x, y, deg)
        m = a.put(a.shape(rect(-w / 2, -h / 2, w / 2, h / 2, 4)), c, 2.6, edge)
        a.flat(a.shape(rect(-5, -h / 2, 5, h / 2)), "#dcc7a4", clip=a.grow(m, -2))
        a.lines([(-w / 2, -h / 6), (w / 2, -h / 6)], 1.8, edge, clip=a.grow(m, -2))
        a.pop()
    return a


# ---------- 골목의 물건 ----------

@sprite("SPR_Alley_TrashCan", "Alley", pivot=(0.5, 8 / 130))
def trash_can():
    a = Art(104, 130, seed=31)
    a.flat(a.shape(ell(52, 118, 42, 9)), INK, 0.22)
    body = a.put(a.shape(curve([(16, 42), (20, 84), (24, 116), (52, 122), (80, 116), (84, 84), (88, 42)]) + [(88, 40), (16, 40)]), "#a3b7bd")
    for x in (34, 52, 70):
        a.lines([(x, 56), (x + (x - 52) * -0.08, 112)], 3.2, "#7f949c", clip=a.grow(body, -2))
    a.lines(curve([(17, 70), (52, 77), (87, 70)]), 2.4, "#7f949c", clip=a.grow(body, -2))
    a.put(a.shape(ell(52, 38, 46, 15)), "#c5d4d7")
    a.lines(curve([(18, 42), (52, 50), (86, 42)]), 2.2, "#7f949c")
    a.put(a.line(curve([(40, 27), (44, 15), (60, 15), (64, 27)]), 7), "#c5d4d7", 3.4)
    return a


@sprite("SPR_Alley_TrashBag", "Alley", pivot=(0.5, 8 / 104))
def trash_bag():
    a = Art(104, 104, seed=32)
    a.flat(a.shape(ell(52, 92, 44, 9)), INK, 0.22)
    body = a.put(a.shape(curve([(44, 30), (22, 46), (8, 74), (20, 94), (52, 97), (84, 94), (96, 72), (80, 46), (58, 30)], closed=True)), "#b9c98f")
    a.put(a.shape([(44, 32), (34, 10), (48, 18), (54, 8), (60, 18), (72, 12), (58, 32)], r=2), "#cfdba9")
    a.lines([(42, 33), (61, 33)], 5, "#e98f82")
    for p in ([(40, 46), (30, 64), (32, 76)], [(58, 48), (66, 66), (62, 82)]):
        a.lines(curve(p), 2.4, "#93a56a", clip=body)
    return a


def flower_pot(a, cx, base, pot, s=1.0):
    a.flat(a.shape(ell(cx, base, 30 * s, 7 * s)), INK, 0.22)
    return pot


@sprite("SPR_Alley_FlowerPot_A", "Alley", pivot=(0.5, 8 / 126))
def pot_a():
    """흙 화분에 넓은 잎."""
    a = Art(100, 126, seed=33)
    a.flat(a.shape(ell(50, 115, 30, 7)), INK, 0.22)
    for x, y, rx, ry, d in ((28, 44, 12, 25, -32), (72, 44, 12, 25, 32), (50, 34, 13, 28, 0), (36, 60, 10, 18, -50), (64, 60, 10, 18, 50)):
        a.push(x, y, d)
        a.put(a.shape(ell(0, 0, rx, ry)), "#8fbf8a")
        a.lines([(0, -ry * 0.5), (0, ry * 0.7)], 2.0, "#5f9464")
        a.pop()
    a.put(a.shape([(26, 82), (74, 82), (68, 116), (32, 116)], r=4), "#dd8f74")
    a.put(a.shape(rect(21, 70, 79, 86, 5)), "#eaa588")
    return a


@sprite("SPR_Alley_FlowerPot_B", "Alley", pivot=(0.5, 8 / 112))
def pot_b():
    """스티로폼 상자 텃밭: 상추 셋."""
    a = Art(140, 112, seed=34)
    a.flat(a.shape(ell(70, 101, 60, 8)), INK, 0.22)
    for x, c in ((34, "#a7d08a"), (70, "#8fc07f"), (106, "#a7d08a")):
        for dx, dy, d in ((-13, -2, -34), (13, -2, 34), (0, -10, 0)):
            a.push(x + dx, 44 + dy, d)
            a.put(a.shape(blob(0, 0, 13, 20, 7, 0.1, 10)), c)
            a.lines([(0, -8), (0, 14)], 2, "#6fa063")
            a.pop()
    a.put(a.shape(rect(10, 60, 130, 104, 7)), "#f4f1ea")
    a.put(a.shape(rect(6, 56, 134, 72, 6)), "#ffffff")
    a.lines([(28, 88), (60, 88)], 3, "#b9d3dc")
    return a


@sprite("SPR_Alley_Pallet", "Alley", pivot=(0.5, 8 / 116))
def pallet():
    """담에 기대 세운 나무 팔레트."""
    a = Art(140, 116, seed=35)
    a.flat(a.shape(ell(70, 106, 62, 7)), INK, 0.22)
    for x in (14, 60, 106):
        a.put(a.shape(rect(x, 10, x + 20, 108, 2)), "#b8895c")
    for i in range(4):
        y = 12 + i * 24
        m = a.put(a.shape(rect(6, y, 134, y + 16, 3)), "#dcb27f" if i % 2 == 0 else "#d0a36d")
        a.lines([(30 + i * 9, y + 8), (64 + i * 9, y + 8)], 1.8, "#b08551", clip=m)
        for x in (24, 70, 116):
            a.flat(a.shape(ell(x, y + 8, 2.2)), "#7f5f3f")
    return a


@sprite("SPR_Alley_Poster_A", "Alley")
def poster_a():
    """벽보: 고양이를 찾습니다, 가 아니라 생선을 찾습니다 (글자 없이 그림만)."""
    a = Art(64, 78, seed=36, wob=1.1)
    a.push(32, 39, -4)
    a.put(a.shape(rect(-24, -32, 24, 32, 2)), CREAM, 3.0)
    a.flat(a.shape(rect(-18, -26, 18, 4, 2)), "#f6b9b0")
    little_fish(a, -2, -11, 13, "#ffffff")
    for y, w in ((12, 17), (19, 12), (26, 15)):
        a.lines([(-w, y), (w, y)], 2.4, "#b9a994")
    a.pop()
    return a


@sprite("SPR_Alley_Poster_B", "Alley")
def poster_b():
    a = Art(70, 62, seed=37, wob=1.1)
    a.push(35, 31, 5)
    a.put(a.shape(rect(-28, -23, 28, 23, 2)), "#bfe0d2", 3.0)
    paw(a, -10, 2, 15, "#ffffff")
    for y in (-10, -2, 6):
        a.lines([(8, y), (21, y)], 2.4, "#7fa998")
    a.pop()
    return a


# ---------- 출발과 결승 ----------

@sprite("SPR_Alley_StartLine", "Alley", border=(10, 0, 10, 0), tiled=True)
def start_line():
    """출발선: 흰 줄 하나와 짧은 빗금. 가로로 되풀이된다."""
    a = Art(120, 56, wob=0)
    a.flat(a.shape(rect(-10, 6, 130, 22)), CREAM, 0.86)
    for i in range(4):
        x = 10 + i * 25 + 5
        a.flat(a.shape(rect(x, 30, x + 14, 50)), CREAM, 0.6)
    return a


@sprite("SPR_Alley_FinishLine", "Alley", border=(10, 0, 10, 0), tiled=True)
def finish_line():
    """결승선: 바둑판 두 줄. 가로 80 px 마다 되풀이된다."""
    a = Art(100, 80, wob=0)
    a.flat(a.shape(rect(-10, 0, 110, 80)), CREAM)
    for r in range(4):
        for c in range(-1, 6):
            if (r + c) % 2 == 0:
                a.flat(a.shape(rect(10 + c * 20, r * 20, 30 + c * 20, (r + 1) * 20)), "#6d6577")
    return a


@sprite("SPR_FinishArch_Post", "Common", pivot=(0.5, 10 / 330))
def arch_post():
    a = Art(84, 330, seed=41, wob=0.8)
    a.flat(a.shape(ell(42, 318, 36, 9)), INK, 0.22)
    a.put(a.shape(rect(12, 290, 72, 320, 7)), "#b7a3c4")
    pole = a.put(a.shape(rect(28, 22, 56, 300, 6)), CREAM)
    for i in range(8):
        y = 30 + i * 40
        a.flat(a.shape([(20, y + 22), (64, y - 2), (64, y + 16), (20, y + 40)]), "#f2a79b", clip=a.grow(pole, -OL * 0.4))
    a.put(a.shape(ell(42, 20, 17)), "#ffd977")
    return a


def fish_body(a, x, y, s, color, belly, flip=1, deg=0, ol=OL, eye=True):
    """도톰한 생선. 길이는 약 2.3 s. flip=1 이면 머리가 왼쪽."""
    a.push(x, y, deg, flip, 1)
    tail = a.shape(curve([(s * 0.62, 0), (s * 1.2, -s * 0.52), (s * 1.06, 0), (s * 1.2, s * 0.52)], closed=True))
    a.put(tail, color, ol)
    a.put(a.shape(curve([(-s * 0.15, -s * 0.44), (s * 0.12, -s * 0.78), (s * 0.4, -s * 0.36)], closed=True)), color, ol)
    b = a.put(a.shape(curve([(-s * 1.05, s * 0.02), (-s * 0.62, -s * 0.44), (0, -s * 0.54), (s * 0.5, -s * 0.28), (s * 0.82, 0), (s * 0.5, s * 0.3), (0, s * 0.52), (-s * 0.62, s * 0.44)], closed=True)), color, ol)
    inner = a.grow(b, -ol * 0.4)
    a.flat(a.shape(ell(-s * 0.1, s * 0.52, s * 0.85, s * 0.36)), belly, clip=inner)
    a.lines(curve([(-s * 0.38, -s * 0.36), (-s * 0.26, 0), (-s * 0.38, s * 0.36)]), max(1.8, ol * 0.6), INK, clip=inner)
    if eye:
        a.flat(a.shape(ell(-s * 0.66, -s * 0.1, s * 0.13)), INK)
    a.pop()
    return b


@sprite("SPR_FinishArch_Banner", "Common", pivot=(0.5, 0.5))
def arch_banner():
    """결승 아치의 가로 띠: 바둑판 띠, 가운데 큰 생선, 아래로 생선 깃발 줄. 고양이보다 앞에 그린다."""
    a = Art(840, 230, seed=42, wob=0.9)
    cols = ("#f6b9b0", "#bfe0d2", "#ffe19a", "#c9bfe6")
    cord = curve([(30, 92), (160, 120), (300, 130), (420, 132), (540, 130), (680, 120), (810, 92)])
    a.lines(cord, 5)
    for i, x in enumerate((92, 168, 244, 596, 672, 748)):
        y = float(np.interp(x, [p[0] for p in cord], [p[1] for p in cord]))
        a.push(x, y, (-1 if x < 420 else 1) * 5)
        a.put(a.shape([(-27, 0), (27, 0), (20, 46), (0, 70), (-20, 46)], r=4), cols[i % 4])
        little_fish(a, -2, 26, 13, "#ffffff")
        a.pop()
    band = a.put(a.shape(curve([(26, 70), (230, 34), (420, 26), (610, 34), (814, 70)]) + curve([(814, 108), (610, 74), (420, 66), (230, 74), (26, 108)])), CREAM)
    inner = a.grow(band, -OL * 0.4)
    for r in range(2):
        for c in range(40):
            if (r + c) % 2:
                continue
            x0, x1 = 26 + c * 20, 46 + c * 20
            f = lambda x: np.interp(x, (26, 230, 420, 610, 814), (70, 35, 27, 35, 70)) + r * 20
            a.flat(a.shape([(x0, f(x0)), (x1, f(x1)), (x1, f(x1) + 20), (x0, f(x0) + 20)]), "#6d6577", clip=inner)
    a.put(a.shape(ell(420, 96, 96, 74)), "#ffd977")
    a.put(a.shape(ell(420, 96, 80, 59)), CREAM, 2.6)
    fish_body(a, 414, 98, 52, "#8fc3d6", "#e6f3f2")
    return a


# ---------- 길목 번호 (네 맵 공통) ----------

def _plaque(n):
    def make():
        a = Art(72, 72, seed=50 + n, wob=0.5)
        a.put(a.shape(ell(36, 36, 31)), "#ffd977")
        a.put(a.shape(ell(36, 36, 23)), CREAM, 2.4)
        a.flat(a.text(str(n), 36, 36, 36), INK)
        return a
    return make


for _n in range(1, 6):
    sprite(f"SPR_ChokeNumber_{_n}", "Common")(_plaque(_n))


# ---------- 담 밖 풍경 (왼쪽 기준. 오른쪽은 뒤집는다) ----------
# 220 px 폭: 안쪽(오른쪽) 50 px 이 담, 나머지가 이웃집 뒷마당이다. iPhone 은 담만 보이고 iPad 는 전부 보인다.

YARD, YARD_D = "#a7ad9b", "#979d8b"


def side_wall(a, h):
    """골목 쪽 담: 안쪽 벽돌 옆면 한 줄과 갓돌."""
    a.flat(a.shape(rect(160, -20, 220, h + 20)), INK)
    bx0, bx1 = 203, 216.5
    a.flat(a.shape(rect(bx0, -20, bx1, h + 20)), MORTAR)
    rng = np.random.default_rng(6)
    for i in range(h // 25):
        a.flat(a.shape(rect(bx0 + 0.5, i * 25 + 1.3, bx1 - 0.5, i * 25 + 23.7, 2)), (BRICK, BRICK_D, BRICK_L, BRICK)[int(rng.integers(4))])
    a.flat(a.shape(rect(164, -20, 200, h + 20)), CAP)
    a.flat(a.shape(rect(192, -20, 200, h + 20)), CAP_D)
    for y in range(30, h, 60):
        a.lines([(164, y), (200, y)], 2.2, CAP_D)


def side(seed):
    a = Art(220, 600, wrap="y", wob=0, seed=seed)
    a.flat(a.shape(rect(-20, -20, 240, 620)), YARD)
    specks(a, 46, (YARD_D, mix(YARD, "#ffffff", 0.2)), (1.6, 3.4), seed, 158, 600)
    return a


def bush(a, x, y, r, c="#9dbb88", d="#7fa06d"):
    a.put(a.shape(*[ell(x + dx * r, y + dy * r, k * r) for dx, dy, k in ((-0.45, 0.12, 0.5), (0.45, 0.12, 0.5), (0, -0.22, 0.58), (0, 0.22, 0.5))]), c)
    for dx, dy in ((-0.35, -0.2), (0.25, -0.35), (0.1, 0.25)):
        a.lines(curve([(x + dx * r - 6, y + dy * r), (x + dx * r, y + dy * r - 5), (x + dx * r + 6, y + dy * r)]), 2.4, d)


@sprite("SPR_AlleySide_A", "Alley", tiled=True)
def side_a():
    """기와지붕 처마와 굴뚝."""
    a = side(61)
    roof = a.put(a.shape(rect(-20, 70, 118, 440, 6)), "#93a3ad")
    inner = a.grow(roof, -OL * 0.4)
    for i in range(8):
        y = 92 + i * 46
        for x in range(-10, 130, 32):
            a.lines(ell(x + 16, y, 16, 12, 12, 0, 180), 3, "#73848f", clip=inner)
    a.flat(a.shape(rect(96, 60, 120, 450)), "#7f919c", clip=inner)
    a.lines([(96, 72), (96, 438)], 2.2, INK)
    a.put(a.shape(rect(30, 178, 84, 250, 4)), BRICK)
    a.put(a.shape(rect(24, 164, 90, 190, 4)), CAP)
    a.put(a.shape(ell(57, 176, 15, 7)), "#5b5364", 2.4)
    bush(a, 46, 520, 40)
    bush(a, 104, 542, 28, "#adc898")
    side_wall(a, 600)
    return a


@sprite("SPR_AlleySide_B", "Alley", tiled=True)
def side_b():
    """장독대와 텃밭."""
    a = side(62)
    a.put(a.shape(rect(14, 40, 144, 224, 8)), "#c8c3bb")
    for x, y, r in ((48, 92, 27), (106, 84, 22), (54, 168, 24), (110, 160, 29)):
        a.put(a.shape(curve([(x - r * 0.7, y - r * 0.5), (x - r, y + r * 0.2), (x - r * 0.66, y + r), (x + r * 0.66, y + r), (x + r, y + r * 0.2), (x + r * 0.7, y - r * 0.5)], closed=True)), "#a3705a")
        a.put(a.shape(ell(x, y - r * 0.6, r * 0.82, r * 0.4)), "#bd8a70")
        a.flat(a.shape(ell(x, y - r * 0.68, r * 0.3, r * 0.12)), "#8c5c49")
    for k in range(3):
        y = 300 + k * 86
        a.put(a.shape(rect(14, y, 146, y + 52, 14)), "#a98a70", 3.0, "#7d6552")
        for x in (38, 80, 122):
            for d in (-30, 30, 0):
                a.push(x, y + 24, d)
                a.put(a.shape(ell(0, -12, 7, 14)), "#9cc084", 2.8)
                a.pop()
    side_wall(a, 600)
    return a


@sprite("SPR_AlleySide_C", "Alley", tiled=True)
def side_c():
    """빨랫줄과 자전거 바퀴 더미, 평상."""
    a = side(63)
    a.put(a.shape(rect(18, 330, 142, 520, 6)), "#d7b285")
    for i in range(1, 6):
        a.lines([(18 + i * 20.6, 332), (18 + i * 20.6, 518)], 2.2, "#b08c5f")
    a.put(a.shape(ell(58, 400, 26, 18)), "#f6b9b0")
    a.lines(ell(58, 400, 15, 10), 2.2, "#d98d84", closed=True)
    a.put(a.shape(ell(106, 466, 21, 15)), "#f4f1ea")
    a.flat(a.shape(ell(106, 466, 13, 8)), "#dd8f74")
    for x in (30, 136):
        a.put(a.shape(rect(x - 5, 46, x + 5, 240, 3)), "#b8895c")
    a.lines(curve([(30, 70), (84, 84), (136, 70)]), 3.4)
    for x, w, h, c in ((48, 30, 62, "#bfe0d2"), (92, 34, 50, "#ffe19a")):
        a.put(a.shape(rect(x, 80, x + w, 80 + h, 4)), c)
    a.lines(curve([(30, 168), (84, 182), (136, 168)]), 3.4)
    a.put(a.shape([(46, 180), (74, 180), (86, 192), (78, 204), (72, 200), (72, 232), (48, 232), (48, 200), (42, 204), (34, 192)], r=2), "#f2a79b")
    a.put(a.shape([(98, 178), (122, 176), (122, 226), (112, 226), (110, 196), (108, 226), (98, 226)], r=2), "#a9c3d6")
    side_wall(a, 600)
    return a
