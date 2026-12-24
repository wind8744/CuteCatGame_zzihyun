"""앱 아이콘 시안 셋 (1024 × 1024, 알파 없음, 글자 없음). 시안은 icon/ 에 두고, 고른 것 하나(지금은 B)를 golf_app.py 가 게임 폴더에 넣는다.

A 컵 속에서 올려다본 고양이. B 공을 덮은 앞발. C 깃발 대신 꽂힌 꼬리.
모서리는 iOS 가 둥글게 자른다: 중요한 것은 가운데 80 % 안에 둔다.
"""
import math

from golf_kit import CREAM, INK, Art, curve, ell, mix, paw, rect
from golf_logo import FUR, MARK, arm, arm_paint

from art_logo import HERO, head
from golf_book import bell

GREEN, GREEN_L, GREEN_D = "#7cc295", "#8fd0a5", "#5aa277"


def turf(a):
    a.flat(a.shape(rect(-30, -30, 1054, 1054)), GREEN)
    for x in range(-1100, 1200, 300):
        a.flat(a.shape([(x, -30), (x + 150, -30), (x + 1230, 1054), (x + 1080, 1054)]), GREEN_L)


def icon_a():
    """컵의 바닥에서 올려다본다: 동그란 하늘을 고양이가 가득 채우고 공을 내려다본다."""
    a = Art(1024, 1024, seed=801, wob=1.0)
    a.flat(a.shape(rect(-30, -30, 1054, 1054)), "#4a3a46")
    a.flat(a.shape(ell(512, 470, 486)), "#5e4b59")
    a.put(a.shape(ell(512, 446, 436)), CREAM, 18)
    sky = a.put(a.shape(ell(512, 446, 384)), "#8fd3ee", 16)
    a.flat(a.shape(ell(250, 250, 90, 40), ell(320, 226, 70, 50), ell(800, 330, 80, 34)), "#ffffff", clip=sky)
    head(a, 512, 470, 292, HERO, look=(0, 0.95), ol=20)
    for s in (-1, 1):  # 테를 짚은 두 앞발
        a.push(512 + s * 262, 776, s * -14)
        m = a.put(a.shape(rect(-84, -76, 84, 66, 66), ell(-50, 40, 40, 44), ell(0, 52, 42, 46), ell(50, 40, 40, 44), r=6), "#ffffff", 18)
        for x in (-25, 25):
            a.lines([(x, 44), (x, 80)], 13, clip=a.grow(m, -6))
        a.pop()
    bell(a, 512, 850, 112, 17, -12)
    return a


def icon_b():
    """풀밭 위의 공을 앞발이 꾹 덮었다."""
    a = Art(1024, 1024, seed=802, wob=1.0)
    turf(a)
    a.flat(a.shape(ell(540, 800, 330, 80)), INK, 0.18)
    bell(a, 470, 640, 268, 22, -16)
    limb, hand = arm(a, 612, 330, 3.7, 208, long=240)
    a.flat(a.grow(limb | hand, 20), INK)
    arm_paint(a, limb, hand, 612, 330, 3.7, 208, ol=18)
    for x, y, d in ((150, 420, -62), (120, 580, -90), (170, 740, -118)):
        a.push(x, y, d)
        a.lines([(0, 18), (0, -44)], 46)
        a.lines([(0, 18), (0, -44)], 20, CREAM)
        a.pop()
    return a


def icon_c():
    """컵에 꽂힌 것은 깃발이 아니라 꼬리다. 귀 둘이 테 위로 나와 있다."""
    a = Art(1024, 1024, seed=803, wob=1.0)
    turf(a)
    a.put(a.shape(ell(512, 740, 400, 176)), CREAM, 20)
    hole = a.put(a.shape(ell(512, 740, 322, 126)), "#4a3a46", 18)
    tail = curve([(610, 800), (636, 640), (706, 520), (716, 380), (640, 262), (520, 226), (430, 262)])
    a.lines(tail, 158)
    t = a.line(tail, 118)
    a.flat(t, FUR)
    inner = a.grow(t, -1)
    for q in (0.12, 0.26, 0.40, 0.54, 0.68):  # 꼬리를 가로지르는 줄무늬
        k = int(q * (len(tail) - 1))
        (x0, y0), (x1, y1) = tail[k - 2], tail[k + 2]
        a.push(*tail[k], math.degrees(math.atan2(y1 - y0, x1 - x0)))
        a.flat(a.shape(rect(-21, -90, 21, 90)), MARK, clip=inner)
        a.pop()
    k = int(0.82 * (len(tail) - 1))
    a.flat(a.line(tail[k:], 118), "#ffffff", clip=inner)
    ears = [curve([(cx - 74, 800), (cx - 62 + s * 6, 660), (cx + s * 22, 590), (cx + 62 + s * 6, 660), (cx + 74, 800)], closed=True) for cx, s in ((290, -1), (454, 1))]
    top = a.shape(ell(372, 806, 206, 116), *ears, r=6)
    front = a.shape(ell(512, 740, 322, 126), rect(190, 200, 834, 740))
    a.put(top & front, FUR, 18)
    for cx, s in ((290, -1), (454, 1)):
        a.flat(a.shape(curve([(cx - 34, 750), (cx - 26 + s * 6, 676), (cx + s * 16, 636), (cx + 30 + s * 6, 676), (cx + 36, 750)], closed=True)), "#ffb9bd", clip=front)
    for x, w in ((330, 14), (372, 16), (414, 14)):
        a.flat(a.shape([(x - w, 690), (x + w, 690), (x + w * 0.4, 752), (x - w * 0.4, 752)], r=4), MARK, clip=a.grow(top & front, -9))
    ring = a.shape(ell(512, 740, 400, 176)) & ~a.shape(ell(512, 740, 330, 134)) & a.shape(rect(0, 772, 1024, 1024))
    a.flat(ring, CREAM)
    a.lines(ell(512, 740, 322, 126, 60, 12, 168), 18)
    bell(a, 806, 846, 104, 17, 14)
    return a


ICONS = {"Icon_A": icon_a, "Icon_B": icon_b, "Icon_C": icon_c}


def build(names=None):
    for name, make in ICONS.items():
        if not names or name in names:
            yield name, make().render(scale=1).convert("RGB")
