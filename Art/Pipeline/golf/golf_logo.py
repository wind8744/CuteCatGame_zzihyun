"""로고 시안: 「홀인냥」 둘, "Paw in One" 둘. 고르기 전이라 게임 폴더에 넣지 않고 logo/ 에 둔다.

A 는 글자가 곧 놀이다: 홀의 동그라미가 컵, 인의 동그라미가 공, 냥이 고양이다. 영어는 One 의 O 가 컵, in 의 점이 공, P 가 고양이다.
B 는 앞발이다: 인의 내리닫이 (영어는 in 의 i) 가 공을 톡 친 앞발이고, 초록 매트 너머에서 고양이가 내다본다.
글자는 Jua 와 Fredoka One (둘 다 SIL OFL 1.1) 의 면을 통통하게 키우고 자리와 기울기를 손본 것이다.
"""
import numpy as np
from PIL import ImageFont
from scipy import ndimage

from golf_kit import CREAM, FREDOKA, INK, JUA, PAD, SS, Art, curve, ell, mix, rect

from art_logo import HERO, head, stack

GOLD, GOLD_D = "#ffd23f", "#e9a21c"
FUR, MARK = "#ffc98f", "#ff9f68"
GREEN = "#7cc295"
SKY = "#7cc6ec"
DEEP = "#4a3a46"


def glyph(a, ch, x, y, size, deg=0.0, fat=0.0, font=JUA):
    a.push(x, y, deg)
    m = a.text(ch, 0, 0, size, font)
    a.pop()
    return a.grow(m, fat) if fat else m


def bell(a, x, y, r, ol=7.0, deg=-14):
    """공 (놀이 그림의 방울과 같은 생김새)."""
    a.push(x, y, deg, r / 22)
    m = a.put(a.shape(ell(0, 0, 22)), GOLD, ol)
    k = a.grow(m, -ol * 0.4)
    a.flat(a.shape(curve([(-26, -4), (0, 3), (26, -4)]) + curve([(26, -12), (0, -5), (-26, -12)])), INK, clip=k)
    a.flat(a.shape(curve([(-26, -6), (0, 1), (26, -6)]) + curve([(26, -10), (0, -3), (-26, -10)])), GOLD_D, clip=k)
    a.flat(a.shape(ell(0, 9, 4.2)), INK)
    a.lines([(0, 9), (0, 19)], r * 0.13, clip=k)
    a.pop()


def cup(a, x, y, rx, ry, ol=7.0):
    a.put(a.shape(ell(x, y, rx, ry)), CREAM, ol)
    m = a.put(a.shape(ell(x, y, rx * 0.74, ry * 0.72)), DEEP, ol * 0.7)
    return m


def wand(a, x, y, s, deg=0.0):
    """꽂힌 깃털 낚싯대. (x, y) 는 꽂힌 자리."""
    a.push(x, y, deg, s)
    rod = curve([(0, 0), (1, -56), (6, -110), (18, -150)])
    a.lines(rod, 13 * s)
    a.lines(rod, 5.4 * s, CREAM)
    a.lines(curve([(18, -150), (36, -158), (52, -150), (58, -134)]), 4.4 * s)
    for d, c, k in ((34, GOLD, 0.95), (-36, "#9fd6ee", 0.95), (-2, "#3f9fd0", 1.15)):
        a.push(58, -134, d, k)
        f = a.put(a.shape(curve([(0, 0), (10, 11), (13, 28), (9, 45), (0, 58), (-9, 45), (-13, 28), (-10, 11)], closed=True)), c, 5 * s)
        a.lines([(0, 4), (0, 46)], 2.6 * s, mix(c, INK, 0.4), clip=f)
        a.pop()
    a.put(a.shape(ell(58, -134, 9)), GOLD_D, 4.4 * s)
    a.pop()


def ear(x, y, w, h, deg_side):
    """귀 하나 (둥근 세모). 밑변의 가운데가 (x, y)."""
    return curve([(x - w / 2, y + 10), (x - w * 0.36 + deg_side * 0.2, y - h * 0.62), (x + deg_side, y - h), (x + w * 0.36 + deg_side * 0.5, y - h * 0.6), (x + w / 2, y + 10)]) + [(x, y + 24)]


def arm(a, x, y, s, deg=0.0, ol=7.0, long=170):
    """든 앞발. (x, y) 는 발바닥의 가운데."""
    a.push(x, y, deg, s)
    limb = a.shape(rect(-34, 10, 34, long, (0, 0, 20, 20)))
    hand = a.shape(ell(0, 4, 50, 42), ell(-42, -18, 18, 22), ell(-18, -40, 20, 24), ell(18, -40, 20, 24), ell(42, -18, 18, 22), r=4)
    a.pop()
    return limb, hand


def arm_paint(a, limb, hand, x, y, s, deg=0.0, ol=7.0):
    a.flat(limb, FUR)
    a.push(x, y, deg, s)
    for yy in (78, 112, 146):
        for k in (-1, 1):
            a.flat(a.shape([(k * 40, yy - 9), (k * 40, yy + 9), (k * 12, yy)], r=2), MARK, clip=limb)
    a.pop()
    a.flat(a.grow(hand, ol * 0.5) & (limb | hand), INK)
    a.flat(hand, "#ffffff")
    a.push(x, y, deg, s)
    a.flat(a.shape(curve([(-30, 20), (-20, -1), (0, -10), (20, -1), (30, 20), (13, 30), (0, 26), (-13, 30)], closed=True)), "#ff9aa4")
    for px, py, r in ((-42, -18, 8), (-18, -39, 9.4), (18, -39, 9.4), (42, -18, 8)):
        a.flat(a.shape(ell(px, py, r, r * 1.25)), "#ff9aa4")
    a.pop()


def stripes(a, m, spots):
    for x, y, deg, k in spots:
        a.push(x, y, deg)
        for d in (0, 24):
            a.flat(a.shape([(-k, d - 6), (k, d - 3), (k, d + 3), (-k, d + 6)], r=1), MARK, clip=m)
        a.pop()


def bb(a, m):
    """면의 상자 (px): 왼, 위, 오른, 아래."""
    ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    return tuple(v / SS - PAD for v in (xs[0], ys[0], xs[-1] + 1, ys[-1] + 1))


def pieces(m):
    """떨어진 덩어리들 (위에서 아래 차례)."""
    lab, n = ndimage.label(m)
    out = [lab == k for k in range(1, n + 1)]
    return sorted(out, key=lambda q: np.flatnonzero(q.any(1))[0])


def ears_of(a, spots):
    """귀의 면. spots 는 밑변의 가운데 x, y, 폭, 높이, 끝이 쏠리는 쪽."""
    m = None
    for q in spots:
        e = a.shape(ear(*q), r=3)
        m = e if m is None else m | e
    return m


def ears_paint(a, m, clip_above):
    a.flat(m, FUR)
    a.flat(a.grow(m, -13) & a.shape(rect(0, 0, a.w, clip_above)), "#ffb9bd")


def row(a, text, x, y, size, degs, gap, font):
    """글자를 한 줄로 놓는다. 글자 면의 목록과 오른쪽 끝을 준다."""
    f = ImageFont.truetype(font, 1000)
    out = []
    for i, ch in enumerate(text):
        w = f.getlength(ch) * size / 1000
        a.push(x + w / 2, y, degs[i % len(degs)])
        # 글자의 밑줄을 맞춘다 (text 는 글자의 상자를 가운데에 놓는다)
        x0, y0, x1, y1 = f.getbbox(ch, anchor="ls")
        out.append(a.text(ch, 0, (y0 + y1) / 2 * size / 1000, size, font))
        a.pop()
        x += w + gap
    return out, x - gap


def ko_a():
    """글자가 곧 놀이다: 홀은 컵, 인의 동그라미는 공, 냥은 고양이."""
    a = Art(1040, 610, seed=801, wob=0.8)
    h, i, n = (glyph(a, c, x, 390, 320, d) for c, x, d in (("홀", 212, -4), ("인", 520, 2), ("냥", 824, 4)))
    e = ears_of(a, ((742, 282, 54, 78, -7), (912, 286, 54, 78, 8)))
    disc = a.shape(ell(481, 334, 84))
    stack(a, [h, i | disc, n | e])
    a.flat(h, GREEN)
    a.flat(i, SKY)
    a.flat(n, FUR)
    ears_paint(a, e, 264)
    stripes(a, n, ((722, 318, 4, 22), (910, 330, 4, 15), (716, 478, 4, 24), (930, 478, 4, 24)))
    bell(a, 481, 334, 80, 8)
    cup(a, 208, 326, 76, 32, 8)
    wand(a, 206, 332, 1.36)
    return a


def plaque(a, x0, y0, x1, y1, deg):
    """나무 테를 두른 초록 매트."""
    a.push((x0 + x1) / 2, (y0 + y1) / 2, deg)
    w, h = (x1 - x0) / 2, (y1 - y0) / 2
    a.put(a.shape(rect(-w, -h + 14, w, h + 14, 62)), "#a87850", 12)
    a.put(a.shape(rect(-w, -h, w, h, 62)), "#d9a876", 12)
    a.put(a.shape(rect(-w + 22, -h + 22, w - 22, h - 22, 44)), GREEN, 7)
    a.pop()


def label(a, masks):
    """매트 위의 크림색 글자."""
    m = masks[0]
    for q in masks[1:]:
        m = m | q
    a.flat(a.grow(m, 9), INK)
    a.flat(np.roll(a.grow(m, 9), 7 * SS, axis=0), INK)
    a.flat(m, CREAM)


def arc_dots(a, pts):
    for k, (x, y) in enumerate(pts):
        a.put(a.shape(ell(x, y, 7.5)), "#ffffff", 6)


def ko_b():
    """앞발: 인의 내리닫이가 공을 톡 치려고 든 앞발이다. 고양이가 매트 너머에서 내다본다."""
    a = Art(1040, 680, seed=802, wob=0.8)
    head(a, 806, 212, 114, HERO, look=(-0.9, -0.5), deg=6, ol=9)
    plaque(a, 60, 262, 980, 618, -1.5)
    h, i, n = (glyph(a, c, x, 440, 250, d, f) for c, x, d, f in (("홀", 238, -3, 1), ("인", 516, 0, 4), ("냥", 796, 3, 4)))
    x0, y0, x1, y1 = bb(a, i)
    cut = a.shape(rect(x0 + (x1 - x0) * 0.72, y0 - 5, x1 + 5, y0 + (y1 - y0) * 0.72))
    label(a, [h, i & ~cut, n])
    ax, ay = x1 - 4, 236
    limb, hand = arm(a, ax, ay, 1.06, 2, long=(y0 + (y1 - y0) * 0.7 - 236) / 1.06)
    a.flat(a.grow(limb | hand, 9), INK)
    arm_paint(a, limb, hand, ax, ay, 1.06, 2)
    arc_dots(a, ((484, 128), (420, 104), (354, 104)))
    bell(a, 268, 132, 58, 9)
    for x, y, d in ((ax - 52, 134, -24), (ax - 2, 116, 4), (ax + 46, 138, 30)):
        a.push(x, y, d)
        a.lines([(0, 0), (0, -26)], 15)
        a.lines([(0, 0), (0, -26)], 6, CREAM)
        a.pop()
    return a


def en_a():
    """One 의 O 가 컵, in 의 점이 공, P 가 고양이다."""
    a = Art(1100, 760, seed=803, wob=0.8)
    p, x = row(a, "Paw", 60, 330, 280, (-4, 2, -2), 4, FREDOKA)
    n, _ = row(a, "in", x + 74, 326, 280, (3, 3), 6, FREDOKA)
    o, _ = row(a, "One", 330, 664, 330, (-3, 2, -2), 4, FREDOKA)
    px0, py0, px1, _ = bb(a, p[0])
    e = ears_of(a, ((px0 + 36, py0 + 24, 72, 66, -12), (px1 - 50, py0 + 26, 72, 66, 16)))
    dot, stem = pieces(n[0])
    dx0, dy0, dx1, dy1 = bb(a, dot)
    cx, cy = (dx0 + dx1) / 2, (dy0 + dy1) / 2 - 16
    ball = a.shape(ell(cx, cy, 50))
    stack(a, p + [e, stem, ball, n[1]] + o)
    for m in p:
        a.flat(m, FUR)
    ears_paint(a, e, py0 + 4)
    stripes(a, p[0], ((px0 + 12, py0 + 92, -4, 26), (px0 + 12, py0 + 172, -4, 26)))
    ax0, ay0, ax1, ay1 = bb(a, p[1])
    stripes(a, p[1], ((ax0 + 6, (ay0 + ay1) / 2 - 10, 2, 24),))
    wx0, wy0, wx1, _ = bb(a, p[2])
    stripes(a, p[2], ((wx1 - 10, wy0 + 44, -2, 26),))
    a.flat(stem | n[1], SKY)
    for m in o:
        a.flat(m, GREEN)
    bell(a, cx, cy, 47, 8)
    ox0, oy0, ox1, oy1 = bb(a, o[0])
    ox, oy = (ox0 + ox1) / 2, (oy0 + oy1) / 2
    cup(a, ox, oy, 66, 72, 8)
    wand(a, ox - 2, oy + 22, 1.4, 17)
    return a


def en_b():
    """in 의 i 가 앞발이고 그 점이 공이다. 고양이가 매트 너머에서 내다본다."""
    a = Art(1240, 640, seed=804, wob=0.8)
    head(a, 1010, 190, 112, HERO, look=(-0.9, -0.5), deg=6, ol=9)
    plaque(a, 40, 236, 1200, 574, -1.2)
    p, x = row(a, "Paw", 104, 482, 186, (-3, 2, -2), 3, FREDOKA)
    n, x = row(a, "in", x + 60, 480, 186, (0, 2), 12, FREDOKA)
    o, _ = row(a, "One", x + 50, 478, 186, (-2, 2, -2), 3, FREDOKA)
    label(a, p + [n[1]] + o)
    _, stem = pieces(n[0])
    x0, y0, x1, y1 = bb(a, stem)
    ax, ay = (x0 + x1) / 2, 222
    limb, hand = arm(a, ax, ay, 0.98, 0, long=(y1 - 222) / 0.98 - 12)
    a.flat(a.grow(limb | hand, 9), INK)
    arm_paint(a, limb, hand, ax, ay, 0.98, 0)
    bell(a, ax - 6, 92, 50, 9)
    arc_dots(a, ((ax - 88, 82), (ax - 146, 96), (ax - 200, 126)))
    return a


LOGOS = {"Logo_Ko_A": ko_a, "Logo_Ko_B": ko_b, "Logo_En_A": en_a, "Logo_En_B": en_b}


def build(names=None):
    for name, make in LOGOS.items():
        if not names or name in names:
            yield name, make().render(scale=1)


if __name__ == "__main__":
    import os
    import sys
    from golf_kit import HERE
    for name, im in build(sys.argv[1:]):
        os.makedirs(os.path.join(HERE, "logo"), exist_ok=True)
        im.save(os.path.join(HERE, "logo", name + ".png"), compress_level=9)
