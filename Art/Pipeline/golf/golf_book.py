"""규칙서와 화면의 그림: 책의 겉과 속, 갈피, 홀 칸, 작은 배치 그림, 도장, 결과 띠, 넓은 단추, 동그란 단추, 켜기와 음량, 코스 카드.

3 px = 1 pt (golf_hud.py 와 같다). 그림 안에 글자를 넣지 않는다. 도장은 분홍과 주황을 쓰지 않는다 (덮치기와 고양이의 길의 색이다).
"""
import math
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import hole_text
from courses import COURSES
from golf_hud import ACCENT, ACCENT_D, CREAM, CREAM_D, button
from golf_kit import CATS, FURS, INK, PAD, SS, Art, curve, ell, fish_body, mix, paw, rect, sprite, strokes

COVER, COVER_D, COVER_L = "#4f9a84", "#3a7a68", "#79b9a4"
GOLD, GOLD_D = "#ffd23f", "#e9a21c"
PAPER, PAPER_D, LINE = "#fff8e6", "#ecdcb8", "#cdb88c"
COURSE = {"Living": ("#e9b48a", "#c98d5f"), "Backyard": ("#a9d56f", "#7fae4c"), "Alley": ("#8a78b8", "#66568f"), "Lawn": ("#7fb8c9", "#548d9f")}


def bell(a, x, y, r, ol=5.0, deg=-14):
    """이야기와 책에 나오는 방울공."""
    a.push(x, y, deg, r / 22)
    m = a.put(a.shape(ell(0, 0, 22)), GOLD, ol)
    k = a.grow(m, -ol * 0.4)
    a.flat(a.shape(curve([(-26, -4), (0, 3), (26, -4)]) + curve([(26, -12), (0, -5), (-26, -12)])), INK, clip=k)
    a.flat(a.shape(curve([(-26, -6), (0, 1), (26, -6)]) + curve([(26, -10), (0, -3), (-26, -10)])), GOLD_D, clip=k)
    a.flat(a.shape(ell(0, 9, 4.2)), INK)
    a.lines([(0, 9), (0, 19)], r * 0.13, clip=k)
    a.pop()


# ---------- 책 ----------

@sprite("SPR_Book_Cover", "Book", ppu=100, note="규칙서의 겉. 위쪽의 크림색 딱지에는 컵으로 가는 공이 있다")
def cover():
    a = Art(780, 1010, seed=751, wob=0.8)
    a.flat(a.shape(rect(34, 40, 770, 1000, 34)), INK, 0.18)
    a.put(a.shape(rect(30, 26, 758, 984, 30)), COVER_D, 7)      # 뒤표지
    a.put(a.shape(rect(44, 30, 744, 968, 18)), PAPER, 5)         # 책장
    for k in range(3):
        a.lines([(60, 948 + k * 7), (742, 948 + k * 7)], 2.2, LINE)
    m = a.put(a.shape(rect(20, 16, 744, 936, 30)), COVER, 7)
    inner = a.grow(m, -3.5)
    a.flat(a.shape(rect(0, 0, 84, 1010)), COVER_D, clip=inner)
    a.lines([(84, 16), (84, 940)], 5, clip=inner)
    a.lines(rect(116, 50, 712, 902, 22), 7, GOLD_D, closed=True)
    a.lines(rect(130, 64, 698, 888, 14), 2.6, GOLD_D, closed=True)
    for x, y, d in ((744, 16, 0), (744, 936, 90)):  # 놋쇠 모서리
        a.push(x, y, d)
        a.put(a.shape([(-92, 0), (0, 0), (0, 92)], r=6), GOLD, 5, clip=m)
        a.flat(a.shape(ell(-22, 22, 6)), GOLD_D)
        a.pop()
    a.put(a.shape(rect(172, 150, 656, 332, 22)), PAPER, 6)
    a.lines(rect(186, 164, 642, 318, 13), 2.6, LINE, closed=True)
    # 이름표: 공이 컵으로 간다. 글이 없어 두 언어가 같이 쓴다
    a.lines([(236, 282), (600, 282)], 5, LINE)
    a.flat(a.shape(*[ell(326 + k * 44, 268 - h, 7) for k, h in enumerate((22, 46, 52, 40, 8))]), GOLD_D)
    bell(a, 262, 244, 32, 5)
    a.push(566, 246, 0, 1.45)
    cup_mark(a, COVER_D, PAPER)
    a.pop()
    # 가운데: 컵 위의 앞발과 방울공
    a.put(a.shape(ell(414, 610, 168)), COVER_L, 6)
    a.lines(ell(414, 610, 150), 3, COVER, closed=True)
    paw(a, 414, 640, 82, PAPER)
    bell(a, 414, 492, 48, 6)
    for s in (-1, 1):  # 깃털 둘이 받친다
        a.push(414 + s * 26, 810, s * 74)
        f = a.put(a.shape(curve([(0, 0), (22, -36), (26, -90), (0, -164), (-26, -90), (-22, -36)], closed=True)), "#9fd6ee" if s < 0 else GOLD, 5)
        a.lines([(0, 4), (0, -140)], 4, "#3f86a8" if s < 0 else GOLD_D, clip=f)
        a.pop()
    a.put(a.shape([(600, 930), (648, 930), (648, 1000), (624, 978), (600, 1000)], r=1), "#7d8fd0", 5)  # 갈피끈
    return a


@sprite("SPR_Book_Card_Frame", "UI", border=(30, 30, 30, 30), note="코스 머리 그림 위에 덮는 테. 늘여 쓴다. 속은 비고 모서리 밖은 책장의 색이다")
def card_frame():
    a = Art(84, 84, wob=0)
    hole = a.shape(rect(5, 5, 79, 79, 20))
    a.flat(a.shape(rect(-20, -20, 104, 104)) & ~hole, PAPER)
    a.flat(hole & ~a.grow(hole, -4.6), INK)
    return a


@sprite("SPR_Book_Page", "UI", border=(48, 60, 48, 48), note="규칙서의 속. 늘여 쓴다. 아래의 두 줄은 겹친 책장이다")
def page():
    a = Art(132, 144, wob=0)
    a.put(a.shape(rect(6, 12, 126, 138, 24)), PAPER_D, 4.6)
    a.lines([(28, 131), (104, 131)], 2, LINE)
    a.put(a.shape(rect(6, 5, 126, 126, 24)), PAPER, 4.6)
    a.lines(rect(17, 16, 115, 115, 15), 2.2, PAPER_D, closed=True)
    return a


def tab(name):
    def make():
        a = Art(144, 132, seed=752, wob=0.4)
        face, dark = COURSE[name]
        m = a.put(a.shape(rect(8, 8, 136, 160, (30, 30, 0, 0))), face, 5)
        a.flat(a.shape(rect(0, 116, 144, 140)), dark, clip=a.grow(m, -2.5))
        x, y = 72, 64
        if name == "Living":
            a.put(a.shape(rect(38, 34, 106, 98, 6)), CREAM, 4.6)
            g = a.put(a.shape(rect(47, 43, 97, 89, 2)), "#bfe3f2", 3)
            a.flat(a.shape(ell(62, 74, 13, 7), ell(74, 69, 11, 9)), "#ffffff", clip=g)
            a.lines([(72, 43), (72, 89)], 4)
        elif name == "Backyard":
            a.put(a.shape([(x + (34 if k % 2 == 0 else 24) * math.cos(math.pi * k / 10), y + (34 if k % 2 == 0 else 24) * math.sin(math.pi * k / 10)) for k in range(20)], r=1.5), GOLD, 4.6)
            a.put(a.shape(ell(x, y, 16)), "#8a5a34", 3.4)
        elif name == "Alley":
            a.flat(a.shape(ell(x, 58, 34)), "#ffdf8e", 0.45)
            a.lines([(x, 104), (x, 66)], 9)
            a.put(a.shape(ell(x, 56, 18)), "#fff1bf", 4.6)
            a.put(a.shape([(x - 28, 48), (x + 28, 48), (x + 12, 28), (x - 12, 28)], r=3), CREAM, 4.6)
        else:
            sky = a.shape(ell(x, 88, 38, 38, 40, 180, 360))
            a.put(sky, GOLD, 4.6)
            rays = [[(x + 48 * math.cos(t), 88 + 48 * math.sin(t)), (x + 58 * math.cos(t), 88 + 58 * math.sin(t))] for t in np.linspace(-math.pi + 0.25, -0.25, 5)]
            a.flat(strokes(a, rays, 6), INK)
            a.lines([(24, 90), (120, 90)], 7)
        return a
    return make


def tab_of(face, dark, icon):
    """코스가 아닌 장의 갈피: 조문 모음, 공 모음, 크레딧."""
    def make():
        a = Art(144, 132, seed=752, wob=0.4)
        m = a.put(a.shape(rect(8, 8, 136, 160, (30, 30, 0, 0))), face, 5)
        a.flat(a.shape(rect(0, 116, 144, 140)), dark, clip=a.grow(m, -2.5))
        icon(a, 72, 64)
        return a
    return make


def tab_rules(a, x, y):
    a.put(a.shape(rect(x - 30, y - 36, x + 30, y + 36, 7)), PAPER, 4.6)
    for k, w in enumerate((40, 40, 26)):
        a.lines([(x - 20, y - 18 + k * 17), (x - 20 + w, y - 18 + k * 17)], 6)


def tab_balls(a, x, y):
    a.put(a.shape(ell(x + 18, y - 14, 20)), "#6fb1de", 4.6)
    a.lines(curve([(x + 3, y - 20), (x + 18, y - 10), (x + 34, y - 16)]), 3.4)
    bell(a, x - 11, y + 10, 26, 4.6)


def tab_credits(a, x, y):
    paw(a, x, y + 8, 34, PAPER)


for _name, _face, _dark, _icon in (("Rules", COVER_L, COVER, tab_rules), ("Balls", "#ffe9a0", GOLD_D, tab_balls), ("Credits", "#9b8a78", "#76675a", tab_credits)):
    sprite(f"SPR_Book_Tab_{_name}", "UI", note="조문, 공, 크레딧의 갈피. 쓰는 법은 코스의 갈피와 같다")(tab_of(_face, _dark, _icon))


for _name in COURSE:
    sprite(f"SPR_Book_Tab_{_name}", "UI", note="코스의 갈피. 아래쪽은 책장 뒤로 들어간다. 고른 것은 위로 12 px 올린다")(tab(_name))


def slot(face, line, dash):
    def make():
        a = Art(96, 96, wob=0)
        a.flat(a.shape(rect(4, 4, 92, 92, 18)), line)
        a.flat(a.shape(rect(8.6, 8.6, 87.4, 87.4, 14)), face)
        if dash:
            a.lines(rect(15, 15, 81, 81, 9), 3, line, closed=True, alpha=0.5)
        return a
    return make


sprite("SPR_Book_Slot_Open", "UI", border=(26, 26, 26, 26), note="홀 칸 (가 본 홀)")(slot("#ffffff", INK, False))
sprite("SPR_Book_Slot_Now", "UI", border=(26, 26, 26, 26), note="홀 칸 (지금 할 차례)")(slot("#fff0b0", INK, False))
sprite("SPR_Book_Slot_Locked", "UI", border=(26, 26, 26, 26), note="홀 칸 (아직 못 간 홀)")(slot("#efe4cb", "#a3946f", True))


@sprite("SPR_Book_Lock", "UI", note="잠긴 홀과 잠긴 공의 표시")
def lock():
    a = Art(72, 84, wob=0)
    a.lines([(22, 42)] + ell(36, 28, 14, 16, 20, 180, 360) + [(50, 42)], 12)
    a.lines([(22, 42)] + ell(36, 28, 14, 16, 20, 180, 360) + [(50, 42)], 4.6, "#cfc3a4")
    a.put(a.shape(rect(10, 38, 62, 78, 9)), "#e9d8a8", 4.6)
    paw(a, 36, 60, 11, "#8f8468")
    return a


# ---------- 작은 배치 그림 ----------

MINI_W, MINI_H, MINI_U = 150, 256, 16.6
MINI_COLORS = dict(water="#58b1da", sand="#ecd49a", foil="#c9d0da", sun="#ffe58a", nip="#5fae62")
MINI_FLOOR = {"Living": "#e6c49c", "Backyard": "#c3e28e", "Alley": "#8d84b4", "Lawn": "#a9cdb0"}


def mini_scale(h):
    x0, y0, x1, y1 = h.bounds()
    return min(MINI_U, (MINI_H - 12) / (y1 - y0), (MINI_W - 10) / (x1 - x0))


def mini_spot(h, k, x, y):
    """방의 좌표가 작은 배치 그림의 어느 픽셀인가."""
    x0, y0, x1, y1 = h.bounds()
    return MINI_W / 2 + (x - (x0 + x1) / 2) * k, MINI_H / 2 - (y - (y0 + y1) / 2) * k


def mini(h, course):
    def make():
        a = Art(MINI_W, MINI_H, wob=0)
        k = mini_scale(h)

        def at(x, y):
            return mini_spot(h, k, x, y)

        lines = {hi: [[at(w.x1, w.y1), at(w.x2, w.y2)] for w in h.walls if w.high == hi] for hi in (True, False)}
        wall = strokes(a, lines[True], 5)
        label, _ = ndimage.label(~wall)
        room = np.zeros_like(wall)
        for spot in (h.tee, h.cup, *[b[:2] for b in h.boxes], *[b[2:4] for b in h.boxes]):
            x, y = at(*spot)
            room |= label == label[int((y + PAD) * SS), int((x + PAD) * SS)]
        body = ndimage.binary_fill_holes(wall)
        a.flat(body, INK)
        a.flat(room | (wall & body), MINI_FLOOR[course])
        room = a.grow(room, 3)
        for z in sorted(h.zones, key=lambda z: ("slope", "sand", "water", "foil", "sun", "nip").index(z.kind)):
            if z.circle:
                x, y = at(*z.values[:2])
                m = a.shape(ell(x, y, z.values[2] * k))
            else:
                (l, b), (r, t) = at(*z.values[:2]), at(*z.values[2:])
                m = a.shape(rect(l, t, r, b))
            if z.kind == "slope":
                a.flat(m & room, mix(MINI_FLOOR[course], INK, 0.16))
                px, py = z.pull[0], -z.pull[1]
                (l, b), (r, t) = at(*z.values[:2]), at(*z.values[2:])
                a.push((l + r) / 2, (t + b) / 2, math.degrees(math.atan2(py, px)))
                for u in (-14, 0, 14):
                    a.lines([(u - 5, -9), (u + 4, 0), (u - 5, 9)], 3.4, mix(MINI_FLOOR[course], INK, 0.55))
                a.pop()
            else:
                a.flat(m & room, MINI_COLORS[z.kind])
        a.flat(strokes(a, lines[False], 5), "#a85c49")
        a.flat(strokes(a, lines[True], 5), INK)
        for b in h.boxes:
            for x, y in (at(*b[:2]), at(*b[2:4])):
                a.put(a.shape(rect(x - 7, y - 7, x + 7, y + 7, 2)), "#dcaa72", 2.8)
        for spots, color in ((h.mochis, "#f6c9a4"), (h.nabis, "#3f9c86"), (h.kkamis, "#3b3560")):
            for q in spots:
                x, y = at(*q[:2])
                a.put(a.shape(ell(x, y, 8), [(x - 8, y - 2), (x - 7, y - 12), (x, y - 6)], [(x + 8, y - 2), (x + 7, y - 12), (x, y - 6)]), color, 2.4, INK if color != "#3b3560" else "#ffe27a")
        x, y = at(*h.cup)
        a.put(a.shape(ell(x, y, 7.6)), INK, 3, CREAM)
        a.lines([(x, y), (x, y - 21)], 3)
        a.put(a.shape([(x, y - 23), (x + 14, y - 17), (x, y - 11)]), "#6fb9de", 2.4)
        x, y = at(*h.tee)
        a.put(a.shape(ell(x, y, 6)), GOLD, 3)
        return a
    return make


for _course, _c in COURSES.items():
    for _n in _c["holes"]:
        sprite(f"SPR_Mini_{_n:02d}", "UI", note="규칙서의 작은 배치 그림. 홀의 글에서 굽는다")(mini(hole_text.load(_n), _course))

# 오늘의 홀은 티와 컵이 바탕 홀과 다르다. 바탕 홀의 그림을 쓰면 틀린 자리를 보인다
_course_of = {n: name for name, c in COURSES.items() for n in c["holes"]}
for _i, _h in enumerate(hole_text.load_daily()):
    sprite(f"SPR_DailyMini_{_i + 1:02d}", "UI", note="오늘의 홀의 작은 배치 그림. 도는 차례대로. 뒤집기는 게임이 한다")(mini(_h, _course_of[_h.number]))


# ---------- 도장 ----------

STAMPS = {"Cup": ("#2f8c80", "#d5efe6"), "Flag": ("#3f6fb5", "#d9e6f8"), "Paw": ("#7a4fa0", "#ebdcf6")}
_MEANING = {"Cup": "넣었다", "Flag": "파", "Paw": "고양이의 한 수"}


def cup_mark(a, color, pale):
    """깃털 낚싯대가 꽂힌 컵 (한 색). 규칙서 표지처럼 크게 그릴 때만 쓴다: 작으면 야자나무로 보인다."""
    a.flat(a.shape(ell(0, 24, 27, 12)), color)
    a.flat(a.shape(ell(0, 23, 19.5, 6.6)), pale)
    a.flat(a.shape(ell(7, 19, 7.5)), color)
    a.lines([(-9, 24), (-17, -32)], 6.5, color)
    a.lines(curve([(-17, -32), (-4, -38), (9, -27)]), 3.4, color)
    for deg, size in ((50, 0.92), (0, 1.06), (-50, 0.92)):
        a.push(9, -28, deg, size)
        a.flat(a.shape(curve([(0, 0), (6, 10), (6, 20), (0, 29), (-6, 20), (-6, 10)], closed=True)), color)
        a.pop()


def bell_mark(a, color, pale):
    """고리가 달린 방울 (한 색). 도장의 "넣었다" 그림이다. 규칙서에서는 12 pt 라 덩어리 하나와 홈으로만 그린다."""
    a.flat(a.shape(ell(0, -23, 10)), color)
    a.flat(a.shape(ell(0, -23, 4.4)), pale)
    a.flat(a.shape(ell(0, 5, 26)), color)
    a.lines(curve([(-27, 1), (0, 6), (27, 1)]), 4.4, pale)
    a.flat(a.shape(ell(0, 16, 5)), pale)
    a.lines([(0, 16), (0, 32)], 4.4, pale)


def stamp(kind, inked):
    """고무 도장 자국. 테의 모양도 셋이 다르다: 동그라미, 물결 네모, 톱니."""
    def make():
        a = Art(120, 120, seed=761, wob=0.5 if inked else 0)
        color, pale = STAMPS[kind] if inked else ("#c6b68e", "#f3e9d0")
        c = 60
        a.push(c, c, {"Cup": -8, "Flag": 6, "Paw": -4}[kind] if inked else 0)
        if kind == "Cup":
            edge = ell(0, 0, 50)
        elif kind == "Flag":
            edge = rect(-45, -45, 45, 45, 17)
        else:
            edge = [((52 if i % 2 == 0 else 45) * math.cos(math.pi * i / 14), (52 if i % 2 == 0 else 45) * math.sin(math.pi * i / 14)) for i in range(28)]
        m = a.shape(edge, r=1.5)
        a.flat(m, color)
        a.flat(a.grow(m, -5), pale)
        a.flat(a.grow(m, -8.4) & ~a.grow(m, -10.6), color)
        if kind == "Cup":
            bell_mark(a, color, pale)
        elif kind == "Flag":
            a.lines([(-11, 25), (-11, -25)], 6, color)
            a.flat(a.shape(curve([(-9, -26), (8, -22), (24, -25)]) + curve([(24, -4), (8, -1), (-9, -5)])), color)
            a.flat(a.shape(ell(-11, 26, 15, 5)), color)
        else:
            paw(a, 0, 6, 26, color)
        a.pop()
        return a
    return make


for _kind in STAMPS:
    sprite(f"SPR_Stamp_{_kind}", "UI", note=f"도장: {_MEANING[_kind]}. 찍힐 때 1.5 배에서 1.0 배로")(stamp(_kind, True))
    sprite(f"SPR_Stamp_{_kind}_Empty", "UI", note=f"아직 없는 도장: {_MEANING[_kind]}")(stamp(_kind, False))


@sprite("SPR_Stamp_Handle", "UI", pivot=(0.5, 12 / 190), note="도장을 찍는 손잡이. 피벗은 바닥: 도장 자리로 떨어졌다가 올라간다")
def handle():
    a = Art(140, 190, seed=762, wob=0.5)
    a.put(a.shape(curve([(70, 12), (100, 30), (96, 60), (84, 84), (88, 120), (52, 120), (56, 84), (44, 60), (40, 30)], closed=True)), "#c98f55", 5)
    a.lines(curve([(56, 34), (60, 24), (70, 21)]), 5, "#eebf86")
    a.put(a.shape(rect(26, 116, 114, 150, 10)), "#a87041", 5)
    a.put(a.shape(rect(18, 148, 122, 176, 7)), "#5b5670", 5)
    return a


# ---------- 결과 띠와 단추 ----------

@sprite("SPR_Result_Band", "UI", border=(66, 60, 66, 66), note="아래에서 올라오는 결과 띠. 늘여 쓴다")
def band():
    a = Art(168, 162, wob=0)
    a.put(a.shape(rect(6, 14, 162, 156, 44)), CREAM_D, 5)
    a.put(a.shape(rect(6, 6, 162, 144, 44)), CREAM, 5)
    a.lines(rect(18, 18, 150, 132, 33), 3, CREAM_D, closed=True)
    return a


@sprite("SPR_Result_Ribbon", "UI", border=(66, 0, 66, 0), note="타수의 이름 (홀인원, 버디 …) 을 얹는 띠. 가로로만 늘인다. 글자는 가운데 66 px 안에")
def ribbon():
    a = Art(204, 120, wob=0)
    for s in (-1, 1):
        a.put(a.shape([(102 + s * 44, 34), (102 + s * 96, 34), (102 + s * 78, 70), (102 + s * 96, 108), (102 + s * 44, 108)], r=2), "#3f8f86", 5)
    a.put(a.shape(rect(34, 10, 170, 90, 8)), "#6fbfae", 5)
    a.flat(a.shape(rect(-10, 17, 214, 21), rect(-10, 79, 214, 83)), "#c9ece2", clip=a.shape(rect(37, 13, 167, 87)))
    return a


def wide(face, edge, pressed):
    def make():
        a = Art(132, 144, wob=0)
        dy = 11 if pressed else 0
        if not pressed:
            a.put(a.shape(rect(6, 16, 126, 138, 40)), edge, 5)
        a.put(a.shape(rect(6, 6 + dy, 126, 126 + dy, 40)), face, 5)
        a.lines(curve([(32, 19 + dy), (66, 18 + dy), (100, 19 + dy)]), 4, mix(face, "#ffffff", 0.6))
        return a
    return make


for _name, _face, _edge in (("Plain", CREAM, CREAM_D), ("Accent", ACCENT, ACCENT_D)):
    for _state in ("Normal", "Pressed"):
        sprite(f"SPR_WideButton_{_name}_{_state}", "UI", border=(54, 60, 54, 54), note="넓은 단추. 늘여 쓴다. 눌리면 글자도 11 px 내린다")(wide(_edge if _state == "Pressed" else _face, _edge, _state == "Pressed"))


def icon_close(a, x, y):
    for s in (-1, 1):
        a.lines([(x - 21, y - 21 * s), (x + 21, y + 21 * s)], 13)


def icon_back(a, x, y):
    a.lines([(x + 12, y - 27), (x - 17, y), (x + 12, y + 27)], 13)


def icon_skip(a, x, y):
    for d in (-24, 4):
        a.flat(a.shape([(x + d, y - 25), (x + d + 25, y), (x + d, y + 25)], r=3), INK)
    a.lines([(x + 35, y - 21), (x + 35, y + 21)], 8)


def icon_gear(a, x, y):
    teeth = []
    for i in range(8):
        t = math.pi * i / 4
        for r, d in ((26, -0.24), (37, -0.17), (37, 0.17), (26, 0.24)):
            teeth.append((x + r * math.cos(t + d), y + r * math.sin(t + d)))
    a.flat(a.shape(teeth, r=2) & ~a.shape(ell(x, y, 12)), INK)


def icon_book(a, x, y):
    a.put(a.shape(rect(x - 31, y - 33, x + 29, y + 33, 7)), COVER, 5.4)
    a.lines([(x - 18, y - 32), (x - 18, y + 32)], 5)
    paw(a, x + 6, y + 3, 14, PAPER)


def icon_daily(a, x, y):
    m = a.put(a.shape(rect(x - 34, y - 28, x + 34, y + 36, 9)), "#ffffff", 5.4)
    a.flat(a.shape(rect(x - 40, y - 34, x + 40, y - 11)), "#6fb1de", clip=a.grow(m, -2.7))
    a.lines([(x - 34, y - 10), (x + 34, y - 10)], 4.6)
    for s in (-17, 17):
        a.lines([(x + s, y - 37), (x + s, y - 22)], 8)
    paw(a, x, y + 14, 14, INK)


def icon_balls(a, x, y):
    a.put(a.shape(ell(x + 16, y - 12, 19)), "#6fb1de", 5)
    a.lines(curve([(x + 2, y - 18), (x + 16, y - 8), (x + 31, y - 14)]), 3.4)
    bell(a, x - 11, y + 10, 24, 5)


def icon_fur(a, x, y):
    """털 고르기: 고양이 얼굴의 테에 털색 셋."""
    ears = [[(x + s * 8, y - 18), (x + s * 27, y - 37), (x + s * 34, y - 2)] for s in (-1, 1)]
    m = a.put(a.shape(ell(x, y + 6, 35, 29), *ears, r=2), "#ffd9ae", 5.4)
    k = a.grow(m, -2.7)
    a.flat(a.shape(rect(x - 12, y - 60, x + 12, y + 60)), "#b9bac2", clip=k)
    a.flat(a.shape(rect(x + 12, y - 60, x + 60, y + 60)), "#4a4855", clip=k)
    for d, c in ((-17, INK), (17, "#fff6e3")):
        a.flat(a.shape(ell(x + d, y + 6, 4.6, 6)), c)


def icon_home(a, x, y):
    a.flat(a.shape([(x - 37, y + 1), (x, y - 34), (x + 37, y + 1), (x + 26, y + 1), (x + 26, y + 31), (x - 26, y + 31), (x - 26, y + 1)], r=3) & ~a.shape(rect(x - 9, y + 6, x + 9, y + 40, (9, 9, 0, 0))), INK)


for _name, _icon in (("Close", icon_close), ("Back", icon_back), ("Skip", icon_skip), ("Settings", icon_gear), ("Book", icon_book), ("Daily", icon_daily), ("Balls", icon_balls), ("Fur", icon_fur), ("Home", icon_home)):
    for _state in ("Normal", "Pressed"):
        sprite(f"SPR_{_name}Button_{_state}", "UI")(button(_icon)(_state == "Pressed"))


def toggle(on):
    def make():
        a = Art(156, 96, wob=0)
        a.put(a.shape(rect(6, 16, 150, 80, 32)), ACCENT if on else "#d8ccb0", 5)
        if on:
            a.lines([(38, 49), (48, 59), (66, 38)], 8)
        else:
            a.lines([(100, 39), (118, 57)], 7, "#8f8468")
            a.lines([(118, 39), (100, 57)], 7, "#8f8468")
        a.put(a.shape(ell(110 if on else 46, 48, 37)), CREAM, 5)
        paw(a, 110 if on else 46, 51, 15, "#5b9a72" if on else "#a99c7c")
        return a
    return make


sprite("SPR_Toggle_On", "UI", note="켜기. 켜짐은 체크, 꺼짐은 가위표라 색이 없어도 갈린다")(toggle(True))
sprite("SPR_Toggle_Off", "UI")(toggle(False))


def bar(face):
    def make():
        a = Art(72, 48, wob=0)
        a.put(a.shape(rect(5, 8, 67, 40, 16)), face, 4.6)
        return a
    return make


sprite("SPR_Slider_Track", "UI", border=(26, 0, 26, 0), note="음량의 바탕. 가로로 늘인다")(bar("#e4d6b6"))
sprite("SPR_Slider_Fill", "UI", border=(26, 0, 26, 0), note="음량의 찬 만큼. 바탕과 같은 높이")(bar(ACCENT))


@sprite("SPR_Slider_Knob", "UI", note="음량의 손잡이: 방울공")
def knob():
    a = Art(96, 96, wob=0)
    bell(a, 48, 48, 38, 5)
    return a


def day(done):
    def make():
        a = Art(66, 66, wob=0)
        if done:
            a.flat(a.shape(ell(33, 33, 30)), INK)
            bell(a, 33, 33, 20, 3)
        else:
            a.flat(a.shape(ell(33, 33, 8)), "#cdb88c")
        return a
    return make


sprite("SPR_Daily_Cup", "UI", note="최근 28일: 넣은 날. 컵에 든 방울이다 (발바닥은 고양이의 한 수라 쓰지 않는다)")(day(True))
sprite("SPR_Daily_None", "UI", note="최근 28일: 안 한 날 (탓하지 않는 작은 점)")(day(False))


# ---------- 타이틀과 새 표시 ----------

@sprite("SPR_New_Mark", "UI", note="아직 안 본 것이 있다는 작은 표시. 분홍은 덮치기의 색이라 쓰지 않는다")
def new_mark():
    a = Art(60, 60, wob=0)
    a.put(a.shape(ell(30, 30, 22)), GOLD, 5)
    a.flat(a.shape(ell(23, 22, 5, 4)), "#fff6c8")
    return a


def fur_icon(fur):
    """털 고르기의 그림: 앉은 자세를 그대로 오린다. 털마다의 아틀라스를 읽지 않고도 셋을 나란히 보인다."""
    def make():
        return Image.open(os.path.join(CATS, "Hero", f"SPR_CatHero_{fur}_Stand.png")).convert("RGBA").crop((58, 82, 202, 256))
    return make


for _fur in FURS:
    sprite(f"SPR_FurIcon_{_fur}", "UI", note="털 고르기의 그림. 주인공의 앉은 자세에서 오렸다")(fur_icon(_fur))
