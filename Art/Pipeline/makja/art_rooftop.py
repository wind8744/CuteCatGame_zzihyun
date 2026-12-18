"""옥상: 초록 방수 바닥, 지붕 사이의 빈 곳과 널빤지 다리, 난간, 실외기, 빨래, 물탱크. 바깥은 저 아래의 동네다."""
import math

import numpy as np

from art_alley import BASE, BRICK, CREAM, paw, shadow_strip, specks
from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star

GREEN, GREEN_D, GREEN_L = "#a1b7a8", "#92a99a", "#afc3b4"
SLAB, SLAB_D, SLAB_L = "#b7b8ae", "#a5a69c", "#c4c5bc"
LIP, LIP_D = "#ecdfca", "#d0bfa6"
DEEP, DEEP_D, DEEP_L = "#6c7690", "#5a6480", "#7c87a0"   # 저 아래의 동네 (낮은 대비)
WOOD, WOOD_D, WOOD_L = "#dcb27f", "#b8895c", "#e9c795"


@sprite("SPR_RooftopGround_A", "Rooftop", tiled=True)
def ground_a():
    """초록 방수 페인트: 롤러 자국과 벗겨진 점."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), GREEN)
    for x, y, w, h in ((30, 40, 120, 26), (190, 120, 130, 24), (60, 220, 140, 26), (230, 290, 110, 24)):
        a.flat(a.shape(rect(x, y, x + w, y + h, 12)), mix(GREEN, GREEN_L, 0.45))
    specks(a, 40, (GREEN_D, GREEN_L), (1.6, 3.2), 13, 350, 350)
    return a


@sprite("SPR_RooftopGround_B", "Rooftop", tiled=True)
def ground_b():
    """콘크리트 슬래브: 큰 네모와 줄눈."""
    a = Art(350, 350, wrap="xy", wob=0)
    a.flat(a.shape(rect(-20, -20, 370, 370)), SLAB_D)
    for r in range(2):
        for c in range(2):
            a.flat(a.shape(rect(c * 175 + 2, r * 175 + 2, c * 175 + 173, r * 175 + 173, 5)), SLAB if (r + c) % 2 else mix(SLAB, SLAB_L, 0.4))
    specks(a, 44, (SLAB_D, SLAB_L), (1.4, 3.0), 14, 350, 350)
    return a


@sprite("SPR_RooftopGap_Void", "Rooftop", tiled=True)
def void():
    """지붕 사이의 빈 곳 (가로로 되풀이). 가운데 80 px 이 길목 두께이고 위아래 18 px 은 두 지붕의 턱이다.
    위 지붕 건물의 앞벽과 창, 그 아래 어두운 골목이 보인다."""
    a = Art(200, 116, wrap="x", wob=0)
    a.flat(a.shape(rect(-20, 0, 220, 116)), INK)
    a.flat(a.shape(rect(-20, 18, 220, 46)), "#75708a")
    a.flat(a.shape(rect(-20, 18, 220, 24)), "#5d5a75")
    for x in (34, 84, 148):
        a.flat(a.shape(rect(x, 29, x + 20, 43, 2)), "#e6c98a" if x == 84 else "#565470")
    a.flat(a.shape(rect(-20, 46, 220, 70)), "#4d5170")
    a.flat(a.shape(rect(-20, 70, 220, 98)), "#383c56")
    for x in (18, 118):
        a.flat(a.shape(rect(x, 82, x + 40, 85.5, 1.5)), "#656b8a")
    a.flat(a.shape(rect(-20, 3, 220, 15)), LIP)
    a.flat(a.shape(rect(-20, 12, 220, 15)), LIP_D)
    for x in (0, 100):
        a.lines([(x, 4), (x, 14)], 2, LIP_D)
    near = a.shape(rect(-20, 101, 220, 113))  # 발 딛는 쪽 턱은 옆의 열린 가장자리와 같은 붉은 빗금: 여기서 떨어진다
    a.flat(near, CREAM)
    for x in range(-40, 240, 40):
        a.flat(a.shape([(x + 10, 101), (x + 30, 101), (x + 20, 113), (x, 113)]), "#ee8577", clip=near)
    return a


@sprite("SPR_RooftopBridge_Plank", "Rooftop", border=(14, 0, 14, 0), tiled=True)
def bridge():
    """널빤지 다리. 세로 판자 한 장이 30 px 이고 가로로 되풀이된다. 빈 곳보다 위아래로 26 px 씩 길다."""
    a = Art(118, 132, wob=0)
    a.flat(a.shape(rect(1, 4, 117, 130, 5)), INK)
    body = a.shape(rect(1 + OL, 4 + OL, 117 - OL, 130 - OL, 3))
    a.flat(body, WOOD_D)
    for i in range(-1, 5):
        x = 14 + i * 30
        a.flat(a.shape(rect(x + 1.4, 0, x + 28.6, 132, 2)), WOOD if i % 3 else WOOD_L, clip=body)
        a.lines([(x + 9, 44), (x + 9, 72)], 1.8, WOOD_D, clip=body)
        a.lines([(x + 20, 62), (x + 20, 92)], 1.8, WOOD_D, clip=body)
    for y in (18, 102):
        a.flat(a.shape(rect(0, y - 2.4, 118, y + 16.4)), INK)
        a.flat(a.shape(rect(1 + OL, y, 117 - OL, y + 14)), "#c99a66")
        for i in range(-1, 5):
            a.flat(a.shape(ell(14 + i * 30 + 15, y + 7, 2.6)), "#6d5238", clip=body)
    return a


@sprite("SPR_RooftopRail_Front", "Rooftop", pivot=(0.5, BASE / 112), border=(20, 0, 20, 0), tiled=True)
def rail_front():
    """가로 난간: 떨어지지 않는 가장자리. 살 간격 40 px."""
    a = Art(160, 112, wob=0)
    yb = 112 - BASE
    shadow_strip(a, 4, 156, yb - 6)
    for x in (20, 60, 100, 140):
        a.put(a.shape(rect(x - 5, 16, x + 5, yb, 2)), "#8fb0c4", 3.4)
    a.flat(a.shape(rect(2, 8, 158, 26, 6)), INK)
    a.flat(a.shape(rect(5.4, 11.4, 154.6, 22.6, 4)), "#b9d3e0")
    a.flat(a.shape(rect(2, 56, 158, 68, 4)), INK)
    a.flat(a.shape(rect(5.4, 59, 154.6, 65, 2)), "#b9d3e0")
    return a


# ---------- 옥상의 물건 ----------

@sprite("SPR_Rooftop_AcUnit", "Rooftop", pivot=(0.5, 8 / 128))
def ac_unit():
    """실외기. 날개(AcFan)는 따로 돌린다 (가운데 자리: 왼쪽에서 58, 아래에서 60 px)."""
    a = Art(160, 128, seed=301, wob=0.5)
    a.flat(a.shape(ell(80, 117, 72, 8)), INK, 0.22)
    for x in (22, 118):
        a.put(a.shape(rect(x, 104, x + 20, 119, 2)), "#8e86a0", 3.2)
    a.put(a.shape([(10, 22), (150, 22), (142, 8), (18, 8)], r=2), "#fbf8f1")
    a.put(a.shape(rect(10, 22, 150, 108, 5)), "#e9e4da")
    a.put(a.shape(ell(58, 68, 35)), "#6f6980", 3.4)
    for y in (40, 52, 64, 76):
        a.lines([(108, y), (138, y)], 4, "#b3aca8")
    a.flat(a.shape(ell(133, 94, 4)), "#8fcf9a")
    return a


@sprite("SPR_Rooftop_AcFan", "Rooftop")
def ac_fan():
    a = Art(64, 64, wob=0)
    for d in (0, 120, 240):
        a.push(32, 32, d)
        a.flat(a.shape(curve([(0, 0), (10, -12), (8, -28), (-6, -28), (-8, -12)], closed=True)), "#cfd8de")
        a.pop()
    a.flat(a.shape(ell(32, 32, 7)), "#f4f1ea")
    return a


@sprite("SPR_Rooftop_Wind", "Rooftop")
def wind():
    """바람결 한 줄 (오른쪽으로 분다)."""
    a = Art(190, 64, seed=302, wob=0.6)
    for p in ([(8, 24), (70, 20), (130, 26), (160, 18), (152, 8), (142, 14)], [(30, 46), (90, 42), (150, 48), (176, 42)]):
        a.flat(a.line(curve(p), 6), CREAM, 0.85)
    return a


def garment(a, kind, x, y, c, sway):
    """빨래 하나. sway 는 바람에 밀린 정도 (0 = 늘어짐, 1 = 옆으로 펄럭)."""
    sk = lambda px, py: (x + px + sway * (py ** 1.15) * 0.62, y + py * (1 - 0.3 * sway) - sway * 0.04 * px)
    if kind == "towel":
        p = [(-26, 0), (26, 0), (26, 74), (-26, 74)]
    elif kind == "shirt":
        p = [(-22, 0), (-10, 0), (0, 8), (10, 0), (22, 0), (42, 20), (30, 36), (22, 28), (22, 78), (-22, 78), (-22, 28), (-30, 36), (-42, 20)]
    elif kind == "pants":
        p = [(-22, 0), (22, 0), (26, 84), (6, 84), (0, 30), (-6, 84), (-26, 84)]
    else:
        p = [(-8, 0), (8, 0), (8, 30), (22, 38), (18, 50), (-8, 48)]
    m = a.put(a.shape([sk(*q) for q in p], r=2.5), c)
    inner = a.grow(m, -OL * 0.4)
    if kind == "towel":
        a.lines([sk(-26, 58), sk(26, 58)], 6, CREAM, clip=inner)
    if kind == "shirt":
        q = sk(0, 44)
        paw(a, q[0], q[1], 11, CREAM)
    for px in (-14, 14) if kind != "sock" else (0,):
        a.put(a.shape(rect(x + px - 3.4, y - 8, x + px + 3.4, y + 8, 2)), "#ffd977", 2.4)


def laundry(sway):
    a = Art(470, 156, seed=303, wob=0.5)
    cord = curve([(4, 22), (110, 34), (210, 37), (310, 34), (416, 22)])
    a.lines(cord, 4.4)
    for kind, x, c in (("towel", 56, "#bfe0d2"), ("shirt", 142, "#f6b9b0"), ("sock", 212, "#ffe19a"), ("pants", 272, "#a9c3d6"), ("towel", 350, "#d7cdee")):
        y = float(np.interp(x, [p[0] for p in cord], [p[1] for p in cord]))
        garment(a, kind, x - 16 * sway, y, c, sway)
    return a


sprite("SPR_Rooftop_Laundry_Still", "Rooftop", pivot=(210 / 470, 1 - 22 / 156))(lambda: laundry(0.0))
sprite("SPR_Rooftop_Laundry_Flutter", "Rooftop", pivot=(210 / 470, 1 - 22 / 156))(lambda: laundry(0.45))
sprite("SPR_Rooftop_Laundry_Flap", "Rooftop", pivot=(210 / 470, 1 - 22 / 156))(lambda: laundry(0.95))


@sprite("SPR_Rooftop_LaundryPole", "Rooftop", pivot=(0.5, 8 / 226))
def laundry_pole():
    a = Art(64, 226, seed=304, wob=0.5)
    a.flat(a.shape(ell(32, 215, 24, 7)), INK, 0.22)
    a.put(a.shape(rect(12, 198, 52, 218, 5)), "#c4beb8")
    a.put(a.shape(rect(26, 22, 38, 204, 4)), "#8fb0c4")
    a.put(a.shape(rect(8, 14, 56, 26, 5)), "#b9d3e0")
    return a


@sprite("SPR_Rooftop_WaterTank", "Rooftop", pivot=(0.5, 8 / 226))
def water_tank():
    """노란 물탱크 (받침대 위)."""
    a = Art(196, 226, seed=305)
    a.flat(a.shape(ell(98, 214, 82, 10)), INK, 0.22)
    for x in (28, 88, 148):
        a.put(a.shape(rect(x, 176, x + 20, 216, 2)), "#8e86a0")
    a.put(a.shape(rect(18, 168, 178, 184, 4)), "#b3aca8")
    m = a.put(a.shape(curve([(24, 60), (20, 116), (26, 168)]) + curve([(170, 168), (176, 116), (172, 60)]) + [(150, 40), (46, 40)], r=4), "#f3cf6d")
    inner = a.grow(m, -OL * 0.4)
    for y in (84, 112, 140):
        a.lines(curve([(16, y), (98, y + 9), (180, y)]), 4, "#d3a94a", clip=inner)
    a.put(a.shape(ell(98, 44, 74, 20)), "#ffe39a")
    a.put(a.shape(ell(98, 34, 26, 10)), "#d3a94a", 3.2)
    a.lines([(60, 168), (60, 196), (36, 196)], 7.5)
    a.lines([(60, 168), (60, 196), (36, 196)], 3, "#b9d3e0")
    return a


@sprite("SPR_Rooftop_PepperPot", "Rooftop", pivot=(0.5, 8 / 136))
def pepper_pot():
    """고무 통에 심은 고추."""
    a = Art(110, 136, seed=306)
    a.flat(a.shape(ell(55, 125, 38, 8)), INK, 0.22)
    a.lines([(55, 88), (55, 30)], 6, "#5f8a5c")
    for x, y, d in ((34, 40, -40), (76, 40, 40), (55, 24, 0), (30, 66, -62), (80, 66, 62)):
        a.push(x, y, d)
        a.put(a.shape(ell(0, 0, 10, 18)), "#8fc07f")
        a.pop()
    for x, y in ((42, 62), (68, 58), (56, 76)):
        a.put(a.shape(curve([(x - 5, y - 8), (x + 5, y - 8), (x + 3, y + 8), (x - 1, y + 15), (x - 4, y + 5)], closed=True)), "#e8705f", 2.8)
    a.put(a.shape([(20, 92), (90, 92), (82, 126), (28, 126)], r=5), "#c97f86")
    a.put(a.shape(rect(15, 84, 95, 98, 6)), "#dd9a9e")
    return a


@sprite("SPR_Rooftop_Dish", "Rooftop", pivot=(0.5, 8 / 116))
def dish():
    a = Art(108, 116, seed=307)
    a.flat(a.shape(ell(54, 106, 28, 7)), INK, 0.22)
    a.put(a.shape([(46, 62), (62, 62), (74, 108), (34, 108)], r=2), "#8e86a0")
    a.push(54, 44, -24)
    a.put(a.shape(ell(0, 0, 44, 33)), "#f4f1ea")
    a.lines(ell(0, 0, 29, 21), 2.4, "#cdc6c0", closed=True)
    a.lines([(0, 0), (26, -22)], 8)
    a.lines([(0, 0), (26, -22)], 3, "#b9d3e0")
    a.put(a.shape(ell(27, -23, 7)), "#f49a8c", 3)
    a.pop()
    return a


# ---------- 지붕 밖 (왼쪽 기준) ----------

def below(a, seed):
    """저 아래의 동네: 지붕과 길을 낮은 대비로. 먹선을 쓰지 않아 멀리 있는 것으로 읽힌다."""
    a.flat(a.shape(rect(-20, -20, 240, 620)), DEEP)
    rng = np.random.default_rng(seed)
    a.flat(a.shape(rect(64, -20, 98, 620)), DEEP_D)
    for y in range(6, 600, 50):
        a.flat(a.shape(rect(79, y, 83, y + 24, 2)), DEEP_L)
    for i, (x0, x1) in enumerate(((-30, 56), (106, 190))):
        y = 14 + i * 40
        while y < 560 - i * 30:
            h = float(rng.uniform(74, 120))
            h = min(h, 590 - y)
            c = (mix(DEEP, "#c98f8a", 0.4), mix(DEEP, "#8fc0a8", 0.35), mix(DEEP, "#e0cfa0", 0.32))[int(rng.integers(3))]
            a.flat(a.shape(rect(x0, y, x1, y + h - 12, 5)), DEEP_D)
            a.flat(a.shape(rect(x0 + 4, y + 2, x1 - 4, y + h - 24, 4)), c)
            a.flat(a.shape(rect((x0 + x1) / 2 - 1, y + 2, (x0 + x1) / 2 + 2, y + h - 24)), DEEP_D)
            y += h


def roof_lip(a, h):
    a.flat(a.shape(rect(172, -20, 220, h + 20)), INK)
    a.flat(a.shape(rect(160, -20, 173, h + 20)), "#4d546f")


@sprite("SPR_RooftopSide_Rail", "Rooftop", tiled=True)
def side_rail():
    """난간이 있는 옆: 떨어지지 않는다."""
    a = Art(220, 600, wrap="y", wob=0)
    below(a, 21)
    roof_lip(a, 600)
    a.flat(a.shape(rect(176, -20, 216, 620)), LIP)
    for y in range(50, 600, 100):
        a.lines([(176, y), (216, y)], 2.2, LIP_D)
    a.flat(a.shape(rect(184, -20, 206, 620)), INK)
    a.flat(a.shape(rect(187.6, -20, 202.4, 620)), "#b9d3e0")
    a.flat(a.shape(rect(198, -20, 202.4, 620)), "#8fb0c4")
    for y in range(50, 600, 100):
        a.put(a.shape(rect(181, y - 10, 209, y + 10, 4)), "#8fb0c4")
    return a


@sprite("SPR_RooftopSide_Open", "Rooftop", tiled=True)
def side_open():
    """난간이 없는 옆: 붉은 빗금 칠이 '여기서 떨어진다' 를 알린다."""
    a = Art(220, 600, wrap="y", wob=0)
    below(a, 22)
    a.flat(a.shape(rect(188, -20, 220, 620)), INK)
    a.flat(a.shape(rect(176, -20, 189, 620)), "#4d546f")
    edge = a.shape(rect(192, -20, 220, 620))
    a.flat(edge, CREAM)
    for y in range(-60, 660, 40):
        a.flat(a.shape([(192, y + 24), (220, y), (220, y + 20), (192, y + 44)]), "#ee8577", clip=edge)
    return a


@sprite("SPR_RooftopSide_Wall", "Rooftop", tiled=True)
def side_wall():
    """옥탑방 벽이 막은 옆: 창과 화분."""
    a = Art(220, 600, wrap="y", wob=0)
    below(a, 23)
    roof_lip(a, 600)
    a.flat(a.shape(rect(176, -20, 216, 620)), LIP)
    for y in range(50, 600, 100):
        a.lines([(176, y), (216, y)], 2.2, LIP_D)
    roof = a.put(a.shape(rect(58, 90, 208, 470, 8)), "#cf9a8c")
    inner = a.grow(roof, -OL * 0.4)
    for y in range(112, 470, 26):
        a.lines([(58, y), (208, y)], 2.4, "#b88276", clip=inner)
    a.put(a.shape(rect(194, 84, 214, 476, 4)), CREAM)
    a.put(a.shape(rect(86, 210, 160, 300, 5)), "#b9d3e0")
    a.lines([(123, 212), (123, 298)], 3)
    a.put(a.shape(rect(104, 370, 146, 420, 3)), "#8e86a0")
    return a
