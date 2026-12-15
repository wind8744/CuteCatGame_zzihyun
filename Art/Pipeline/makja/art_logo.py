"""로고 시안 셋과 앱 아이콘 시안 셋 (고르기 전이라 게임 폴더에 넣지 않는다).

  python art_logo.py OUT_DIR    → Logo_{A,B,C}.png (투명), Icon_{A,B,C}.png (1024², 투명 없음), _logo_options.png, _icon_options.png
"""
import math
import os
import sys

from PIL import Image, ImageDraw

from art_alley import BRICK, BRICK_D, BRICK_L, CAP, CREAM, MORTAR, bricks, fish_body, paw
from art_kit import Art, INK, blob, curve, ell, mix, rect, rgb, star
from art_props import ALLY, ALLY_L, CORAL, CORAL_D, CORAL_L, ENEMY, ENEMY_L, GOLD, GOLD_L, flag

HERO = dict(fur="#ffd9ae", mark="#ff9f68", muzzle="#ffffff", ear="#ffb9bd", ring="#ffb7bd", iris=None, line=INK, cheek="#ffab9f")
KKAMI = dict(fur="#2b2834", mark=None, muzzle=None, ear="#ffb0b8", ring="#fff3d8", iris="#ffd86b", line="#2b2834", cheek="#f59ca6")


def head(a, cx, cy, s, c, look=(0, 0), brow=0.0, mouth="flat", deg=0.0, ol=7.0):
    """고양이 얼굴 (고양이 그림의 앞모습과 같은 생김새). s 는 머리 반폭, brow 는 눈썹의 기울기 (진지함)."""
    a.push(cx, cy, deg, s / 100, s / 100)
    k = ol * 1.0
    skull = curve([(0, -92), (58, -82), (96, -36), (103, 14), (84, 60), (40, 82), (0, 86), (-40, 82), (-84, 60), (-103, 14), (-96, -36), (-58, -82)], closed=True)
    ears = [curve([(sx * 24, -80), (sx * 62, -128), (sx * 80, -136), (sx * 93, -116), (sx * 99, -24)]) + [(0, 0)] for sx in (-1, 1)]
    h = a.put(a.shape(skull, *ears), c["fur"], k)  # 머리와 귀를 한 덩어리로 두른다
    inner = a.grow(h, -k * 0.4)
    for sx in (-1, 1):
        a.flat(a.shape(curve([(sx * 48, -84), (sx * 70, -114), (sx * 79, -118), (sx * 84, -102), (sx * 87, -62)]), r=2), c["ear"])
    if c["muzzle"]:
        a.flat(a.shape(curve([(0, -26), (20, 4), (44, 34), (94, 40), (60, 96), (-60, 96), (-94, 40), (-44, 34), (-20, 4)], closed=True)), c["muzzle"], clip=inner)
    if c["mark"]:
        a.flat(a.shape(curve([(-22, -96), (22, -96), (14, -58), (0, -26), (-14, -58)], closed=True)), c["mark"], clip=inner)
        for sx in (-1, 1):
            a.flat(a.shape([(sx * 110, -18), (sx * 80, -10), (sx * 110, 0)], r=1), c["mark"], clip=inner)
    for sx in (-1, 1):
        ex, ey = sx * 46, 8
        if c["iris"]:
            a.put(a.shape(ell(ex, ey, 31)), c["ring"], 3.4 * ol / 7)
            a.flat(a.shape(ell(ex, ey, 25)), c["iris"])
            a.flat(a.shape(ell(ex + look[0] * 9, ey + look[1] * 8, 13, 16)), INK)
        else:
            a.put(a.shape(ell(ex, ey, 31, 32)), c["ring"], 2.6 * ol / 7, "#d98b91")
            a.flat(a.shape(ell(ex + look[0] * 8, ey + look[1] * 6, 19, 24)), INK)
        if brow:
            lid = a.shape([(ex - 40, ey - 44), (ex + 40, ey - 44), (ex + 40, ey - 21 - sx * brow * 10), (ex - 40, ey - 21 + sx * brow * 10)])
            eye = a.shape(ell(ex, ey, 33.5, 34.5))
            a.flat(lid & eye, c["fur"])
            a.lines([(ex - 34, ey - 21 + sx * brow * 8.5), (ex + 34, ey - 21 - sx * brow * 8.5)], 8.5 if not c["iris"] else 5, INK if not c["iris"] else "#f5ead0")
        a.flat(a.shape(ell(sx * 74, 48, 13, 8)), c["cheek"], 0.75, clip=inner)
        for dy, t in ((30, -0.04), (44, 0.12)):
            a.lines([(sx * 88, dy), (sx * 132, dy + 44 * t)], 4.6, INK)
    a.put(a.shape(ell(0, 36, 7, 5)), "#ff9aa4", 2.4)
    ml = INK if c["muzzle"] else "#f5ead0"
    if mouth == "flat":
        a.lines(curve([(-13, 54), (0, 49), (13, 54)]), 4.4, ml)
    elif mouth == "shout":
        m = a.put(a.shape(curve([(-19, 48), (0, 45), (19, 48), (13, 70), (0, 76), (-13, 70)], closed=True)), "#c9566a", 4)
        a.flat(a.shape(ell(0, 74, 11, 8)), "#ff9aa4", clip=a.grow(m, -2))
    elif mouth == "bite":
        a.lines([(-26, 54), (26, 54)], 4.4, ml)
    a.pop()


def letter(a, ch, x, y, size, deg=0, fat=0.022):
    """로고 글자: 먹선 → 크림 테 → 먹선 → 색. 글자마다 기울기를 준다."""
    a.push(x, y, deg)
    m = a.text(ch, 0, 0, size)
    m = a.grow(m, size * fat) if fat else m  # Jua 를 조금 더 통통하게
    a.pop()
    return m


def stack(a, masks, shadow=9):
    """글자들의 바깥 테를 한 덩어리로 두른다 (겹친 글자 사이가 지저분하지 않게)."""
    allm = masks[0]
    for m in masks[1:]:
        allm = allm | m
    out = a.grow(allm, 20)
    if shadow:
        import numpy as np
        a.flat(np.roll(out, shadow * 4, axis=0), INK)
    a.flat(out, INK)
    a.flat(a.grow(allm, 14.5), CREAM)
    a.flat(a.grow(allm, 6), INK)


def logo_a():
    """「냥막자」: 냥 = 고양이(귀와 꼬리), 막 = 벽돌 벽, 자 = 달려 나가는 글자."""
    a = Art(930, 430, seed=401, wob=0.8)
    n = letter(a, "냥", 170, 238, 300, -7)
    m = letter(a, "막", 436, 226, 300, 3)
    j = letter(a, "자", 700, 240, 300, 9)
    ears = a.shape(curve([(60, 158), (62, 100), (76, 80), (98, 92), (124, 138)]) + [(100, 170)]) | a.shape(curve([(178, 116), (194, 60), (210, 44), (228, 60), (240, 112)]) + [(210, 140)])
    stack(a, [n | ears, m, j])
    a.flat(ears, "#ffc98f")
    for p in (curve([(74, 130), (76, 106), (82, 98), (94, 108), (104, 126)]), curve([(194, 100), (204, 72), (210, 64), (218, 74), (226, 98)])):
        a.flat(a.shape(p), "#ffb9bd")
    a.flat(n, "#ffc98f")
    for x, y in ((56, 150), (74, 300), (270, 262)):
        a.push(x, y, -7)
        for k in (0, 22):
            a.flat(a.shape([(-34, k - 5), (34, k - 8), (34, k + 1), (-34, k + 4)]), "#ff9f68", clip=n)
        a.pop()
    a.flat(m, MORTAR)
    bricks(a, 290, 80, 590, 380, 3, bw=52, rh=27, clip=m)
    a.flat(j, "#7cc6ec")
    for y, x1, w in ((170, 908, 44), (216, 922, 34), (330, 900, 50)):  # 달려 나간 자국
        a.lines([(x1 - w, y), (x1, y - 4)], 13)
        a.lines([(x1 - w, y), (x1, y - 4)], 6, CREAM)
    return a


def logo_b():
    """「뚫냥막냥」: 윗줄은 뚫는 쪽(하늘), 아랫줄은 막는 쪽(주황 벽돌). 사이를 별이 가른다."""
    a = Art(800, 670, seed=402, wob=0.8)
    u = [letter(a, "뚫", 262, 190, 300, -8, 0), letter(a, "냥", 548, 160, 270, -4)]
    d = [letter(a, "막", 310, 474, 270, 4), letter(a, "냥", 574, 478, 270, 7)]
    b = a.shape([(112 + (x - 95) * 1.0, 350 + (y - 95) * 1.0) for x, y in star(95, 95, 94, 52, 10, jitter=0.14, seed=4)], r=2)
    stack(a, u + d)
    a.put(b, GOLD, 9)
    a.flat(a.shape([(112 + (x - 95) * 0.6, 350 + (y - 95) * 0.6) for x, y in star(95, 95, 94, 52, 10, jitter=0.14, seed=4)], r=2), CREAM)
    a.flat(u[0], "#7cc6ec")
    a.flat(u[1], "#a9dcf4")
    a.flat(d[0], MORTAR)
    bricks(a, 150, 320, 470, 640, 5, bw=50, rh=26, clip=d[0])
    a.flat(d[1], "#ffb27a")
    head(a, 722, 340, 50, HERO, brow=0.8, deg=10, ol=9)
    return a


def logo_c():
    """「골목대장 냥」: 초록 골목 표지판에 골목대장, 그 위로 큰 냥과 완장."""
    a = Art(860, 640, seed=403, wob=0.8)
    a.push(0, 40)
    a.put(a.shape(rect(96, 250, 122, 596, 6)), "#9aa5ab", 9)
    a.put(a.shape(rect(738, 250, 764, 596, 6)), "#9aa5ab", 9)
    a.push(430, 400, -2)
    a.put(a.shape(rect(-394, -114, 394, 122, 34)), "#3d7565", 12)
    a.put(a.shape(rect(-394, -118, 394, 108, 34)), "#6fb8a1", 12)
    a.lines(rect(-372, -97, 372, 87, 22), 7, CREAM, closed=True)
    a.pop()
    ms = [letter(a, ch, x, y, 190, d, 0.006) for ch, x, y, d in (("골", 160, 408, -5), ("목", 336, 398, 2), ("대", 516, 396, -3), ("장", 694, 388, 4))]
    for m in ms:
        a.flat(a.grow(m, 8), INK)
        a.flat(m, CREAM)
    n = letter(a, "냥", 430, 158, 260, -4)
    ears = a.shape(curve([(318, 96), (318, 40), (330, 24), (352, 36), (378, 76)]) + [(350, 110)]) | a.shape(curve([(466, 66), (480, 16), (496, 2), (514, 18), (526, 66)]) + [(496, 96)])
    stack(a, [n | ears], shadow=7)
    a.flat(ears | n, GOLD)
    for p in (curve([(331, 70), (332, 48), (337, 41), (349, 50), (358, 66)]), curve([(481, 54), (490, 28), (496, 21), (504, 30), (511, 54)])):
        a.flat(a.shape(p), "#ffb9bd")
    for x, dg in ((208, -12), (652, 12)):  # 별 두 개: 대장
        a.push(x, 190, dg)
        a.put(a.shape(star(0, 0, 50, 24, 5), r=4), CORAL, 9)
        a.pop()
    a.pop()
    return a


# ---------- 앱 아이콘 (512 단위로 그려 1024 로 낸다) ----------

def rays(a, c, cx, cy, n=14, rot=0):
    for i in range(n):
        t0, t1 = math.radians(rot + 360 * i / n), math.radians(rot + 360 * (i + 0.5) / n)
        a.flat(a.shape([(cx, cy), (cx + 600 * math.cos(t0), cy + 600 * math.sin(t0)), (cx + 600 * math.cos(t1), cy + 600 * math.sin(t1))]), c)


def arm(a, x, y, s, c, deg=0, pads="#ff9aa4"):
    """보는 사람 쪽으로 뻗은 앞발."""
    a.push(x, y, deg, s, s)
    a.put(a.shape(ell(0, -4, 58, 56), rect(-44, 0, 44, 260)), c, 8)
    paw(a, 0, 0, 36, pads)
    a.pop()


def icon_a():
    """막는 얼굴: 벽돌 틈을 혼자 막고 선 진지한 고양이, 두 앞발이 이쪽을 민다."""
    a = Art(512, 512, seed=411, wob=0.8)
    a.flat(a.shape(rect(-20, -20, 532, 532)), "#8fd0ef")
    rays(a, "#a6dbf4", 256, 250)
    for x0, x1 in ((-30, 92), (420, 542)):
        m = a.put(a.shape(rect(x0, 118, x1, 540, 6)), MORTAR, 10)
        bricks(a, x0, 150, x1 + 10, 540, 7, bw=76, rh=44, clip=a.grow(m, -4))
        a.put(a.shape(rect(x0 - 10, 84, x1 + (10 if x0 < 0 else 0), 146, 10)), CAP, 10)
    a.put(a.shape(curve([(150, 560), (158, 420), (256, 360), (354, 420), (362, 560)])), HERO["fur"], 10)
    a.flat(a.shape(ell(256, 480, 58, 90)), "#ffffff")
    head(a, 256, 252, 168, HERO, brow=1.0, mouth="flat", ol=6)
    arm(a, 122, 418, 1.28, "#ffffff", 10)
    arm(a, 390, 418, 1.28, "#ffffff", -10)
    return a


def icon_b():
    """뚫는 얼굴: 생선 깃발을 문 고양이."""
    a = Art(512, 512, seed=412, wob=0.8)
    a.flat(a.shape(rect(-20, -20, 532, 532)), "#f7a192")
    rays(a, "#fab3a5", 256, 330, rot=8)
    a.push(330, 176, 14, 1.75, 1.75)
    a.push(-18.5, -100)
    a.put(a.shape(rect(13, 12, 24, 190, 4)), "#b8895c", 5)
    import numpy as np
    xs = np.linspace(22, 118, 15)
    amp = lambda x: 7 * math.sin((x - 22) / 96 * math.pi * 1.8 + 0.2) * (x - 22) / 96
    a.put(a.shape([(x, 22 + amp(x)) for x in xs] + [(102, 54 + amp(102))] + [(x, 88 + amp(x)) for x in xs[::-1]]), GOLD, 5)
    fish_body(a, 60, 56 + amp(60), 26, "#7dbdd6", "#e6f3f2", ol=3.4)
    a.pop()
    a.pop()
    head(a, 226, 318, 166, HERO, look=(0.5, -0.5), brow=0.7, mouth="shout", deg=-6, ol=6)
    arm(a, 420, 440, 1.15, "#ffffff", -14)
    return a


def icon_c():
    """맞부딪침: 하늘 편과 주황 편, 머리와 머리 사이의 별."""
    a = Art(512, 512, seed=413, wob=0.8)
    a.flat(a.shape(rect(-20, -20, 532, 532)), "#7cc6ec")
    a.flat(a.shape([(300, -20), (540, -20), (540, 540), (212, 540)]), "#ffac73")
    s = star(0, 0, 250, 152, 13, jitter=0.1, seed=6)
    a.put(a.shape([(256 + x, 250 + y) for x, y in s], r=3), GOLD, 11)
    a.flat(a.shape([(256 + x * 0.78, 250 + y * 0.78) for x, y in s], r=3), CREAM)
    head(a, 128, 296, 112, HERO, look=(0.9, 0), brow=1.0, mouth="flat", deg=10, ol=7)
    head(a, 384, 296, 112, KKAMI, look=(-0.9, 0), brow=1.0, mouth="flat", deg=-10, ol=7)
    return a


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    logos = []
    for n, fn in (("A_NyangMakja", logo_a), ("B_DdulNyangMakNyang", logo_b), ("C_GolmokDaejangNyang", logo_c)):
        im = fn().render(2)
        im.save(os.path.join(out, f"Logo_{n}.png"))
        logos.append(im)
    icons = []
    for n, fn in (("A_Block", icon_a), ("B_Run", icon_b), ("C_Clash", icon_c)):
        im = fn().render(2).convert("RGB")
        im.save(os.path.join(out, f"Icon_{n}.png"))
        icons.append(im)
    s = Image.new("RGB", (2400, 900), rgb("#a6dbf4"))
    for i, im in enumerate(logos):
        k = min(740 / im.width, 800 / im.height)
        o = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
        s.paste(o, (i * 800 + 400 - o.width // 2, 450 - o.height // 2), o)
    s.save(os.path.join(out, "_logo_options.png"))
    s = Image.new("RGB", (1980, 900), (236, 232, 228))
    for i, im in enumerate(icons):
        for size, x, y in ((600, i * 650 + 40, 40), (180, i * 650 + 40, 680), (87, i * 650 + 260, 726), (60, i * 650 + 390, 740)):
            m = Image.new("L", (size * 4, size * 4), 0)
            ImageDraw.Draw(m).rounded_rectangle((0, 0, size * 4, size * 4), size * 4 * 0.224, fill=255)
            s.paste(im.resize((size, size), Image.LANCZOS), (x, y), m.resize((size, size), Image.LANCZOS))
    s.save(os.path.join(out, "_icon_options.png"))


if __name__ == "__main__":
    main()
