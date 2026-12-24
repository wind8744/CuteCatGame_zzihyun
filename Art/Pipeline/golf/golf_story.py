"""코스 사이의 그림 다섯, 코스 카드 넷, 엔딩의 손과 신발.

그림 안에 글자를 넣지 않는다. 사람은 손과 신발만 나온다. 주인공의 털은 플레이어가 고르므로 그리지 않고, 고양이가 설 자리를 note 에 적는다.
소품은 홀 바깥의 가구와 같은 붓이다 (golf_living, golf_backyard, golf_alley, golf_lawn): 코스에서 본 물건이 이야기에도 나온다.
"""
import math

import numpy as np
from PIL import Image

import art_living
import golf_alley as alley
import golf_backyard as backyard
import golf_lawn as lawn
import golf_living as living
from golf_book import bell
from golf_kit import CREAM, INK, SS, Art, curve, ell, mix, paw, rect, sprite, strokes, tinted
from golf_logo import wand

W, H = 1024, 1280
SKIN, SKIN_D = "#ffe6cf", "#e9b892"
SLEEVE, SLEEVE_D = "#8fb4a0", "#6d927f"
BAG, BAG_D, BAG_L = "#6f9ddb", "#4f78b3", "#8fb7e6"
FRAME = 26


class Picture:
    """여러 장을 겹친 한 장. draw() 가 부르는 render 만 있으면 된다."""

    def __init__(self, base, frame=True):
        self.im = base.render(scale=1) if isinstance(base, Art) else base
        self.frame = frame

    def put(self, make, x, y, k=1.0, deg=0.0, flip=False, tint=None):
        """소품을 놓는다. (x, y) 는 밑변의 가운데, k 는 배율."""
        art = make() if callable(make) else make
        im = art.render(scale=2) if isinstance(art, Art) else art.resize((art.width * 2, art.height * 2), Image.LANCZOS)
        im = im.crop(im.getbbox())
        if flip:
            im = im.transpose(Image.FLIP_LEFT_RIGHT)
        im = im.resize((round(im.width * k / 2), round(im.height * k / 2)), Image.LANCZOS)
        if deg:
            im = im.rotate(deg, Image.BICUBIC, expand=True)
        if tint:
            im = tinted(im, tint)
        layer = Image.new("RGBA", self.im.size)
        layer.paste(im, (round(x - im.width / 2), round(y - im.height)))
        self.im = Image.alpha_composite(self.im, layer)
        return self

    def over(self, art):
        self.im = Image.alpha_composite(self.im, art.render(scale=1))
        return self

    def render(self, scale=1):
        if not self.frame:
            return self.im
        w, h = self.im.size
        a = Art(w, h, wob=0)
        a.flat(a.shape(rect(5, 5, w - 5, h - 5, FRAME)), INK)
        edge = a.render()
        b = Art(w, h, wob=0)
        b.flat(b.shape(rect(11.5, 11.5, w - 11.5, h - 11.5, FRAME - 6)), INK)
        keep = np.asarray(b.render())[..., 3:].astype(float) / 255
        e, p = np.asarray(edge).astype(float), np.asarray(self.im).astype(float)
        out = np.dstack([p[..., :3] * keep + e[..., :3] * (1 - keep), e[..., 3]])
        return Image.fromarray(np.clip(np.rint(out), 0, 255).astype(np.uint8), "RGBA")


def bounce(a, pts, color=CREAM):
    """공이 온 길: 작아지는 점."""
    for i, (x, y) in enumerate(pts):
        a.put(a.shape(ell(x, y, 6 + 3.2 * i / len(pts))), color, 4)


# ---------- 손, 신발, 가방 ----------

def sleeve(a, pts, cuff, folds=()):
    """소매. 끝은 그림 밖으로 나가 열려 있다: 화면이나 액자의 가장자리가 팔을 자른다."""
    m = a.put(a.shape(curve(pts, closed=True), r=4), SLEEVE, 6)
    for f in folds:
        a.lines(curve(f), 5, SLEEVE_D, clip=a.grow(m, -4))
    a.put(a.shape(cuff, r=4), CREAM, 5.4)
    return m


PICK_LONG = 680  # 손 위로 더 있는 팔 (px). 가장 긴 화면에서도 소매가 화면의 위 끝을 넘는다


@sprite("SPR_Hand_Pick", "Story", pivot=(150 / 420, 1 - (372 + PICK_LONG) / (460 + PICK_LONG)), ppu=100, note="엔딩: 위에서 내려와 컵의 공을 집은 손. 피벗은 집은 공의 가운데: 여기에 지금 쓰는 공을 1.6 배로 손 뒤에 그린다. 소매는 위 끝까지 열려 있다")
def hand_pick():
    a = Art(420, 460 + PICK_LONG, seed=771, wob=0.7)
    a.push(-22, PICK_LONG)
    thumb = curve([(196, 262), (150, 288), (118, 330), (116, 366), (134, 372), (150, 348), (188, 322), (228, 314)], closed=True)
    a.put(a.shape(thumb, r=3), SKIN, 6)
    parts = [curve([(208, 200), (290, 206), (322, 268), (300, 318), (238, 326), (196, 288)], closed=True),
             curve([(252, 270), (252, 330), (232, 382), (208, 396), (196, 380), (208, 344), (208, 292)], closed=True),
             curve([(290, 268), (290, 330), (266, 384), (242, 396), (230, 380), (246, 340), (246, 288)], closed=True),
             curve([(322, 262), (326, 318), (304, 366), (280, 378), (268, 362), (284, 326), (284, 280)], closed=True)]
    m = a.put(a.shape(*parts, r=3), SKIN, 6)
    k = a.grow(m, -2)
    for p in ([(250, 296), (246, 338), (232, 372)], [(288, 290), (284, 330), (268, 364)]):
        a.lines(curve(p), 4, clip=k)
    a.lines(curve([(206, 384), (214, 388), (220, 380)]), 3.4, SKIN_D)
    far = -PICK_LONG - 60
    sleeve(a, [(206, 196), (206, 120), (212, -60), (218, -300), (222, far), (404, far), (394, -300), (376, -60), (344, 120), (324, 206)],
           curve([(196, 182), (264, 190), (334, 196), (328, 230), (262, 226), (194, 216)], closed=True),
           ([(222, 84), (252, 96), (286, 92)], [(366, 20), (336, 36), (300, 34)], [(226, -170), (262, -156), (300, -164)], [(392, -330), (356, -312), (318, -318)], [(228, -480), (262, -468), (292, -474)]))
    a.pop()
    return a


ROLL_LONG = 630  # 손 오른쪽으로 더 있는 팔 (px)


@sprite("SPR_Hand_Roll", "Story", pivot=(70 / (470 + ROLL_LONG), 1 - 206 / 300), ppu=100, note="엔딩: 공을 고양이 쪽으로 굴려 준 편 손. 왼쪽을 본다. 피벗은 손가락 끝 앞, 공이 떠나는 자리. 소매는 오른쪽 끝까지 열려 있다")
def hand_roll():
    a = Art(470 + ROLL_LONG, 300, seed=772, wob=0.7)
    far = 470 + ROLL_LONG + 60
    a.flat(a.shape(ell(250, 262, 170, 18), rect(250, 246, far, 284)), INK, 0.16)
    a.put(a.shape(curve([(228, 150), (196, 100), (168, 92), (160, 112), (182, 152), (214, 196)], closed=True), r=3), SKIN, 6)
    fingers = [curve([(236, 158 + d), (150 - e, 164 + d), (104 - e, 178 + d), (98 - e, 196 + d), (116 - e, 206 + d), (170 - e, 200 + d), (240, 204 + d)], closed=True) for d, e in ((-6, -10), (14, 8), (32, 0), (50, -26))]
    m = a.put(a.shape(*fingers, curve([(218, 146), (300, 150), (334, 200), (306, 252), (230, 256), (204, 204)], closed=True), r=3), SKIN, 6)
    k = a.grow(m, -2)
    for p in ([(112, 199), (170, 194), (226, 196)], [(116, 218), (170, 213), (226, 214)], [(142, 236), (180, 232), (228, 232)]):
        a.lines(curve(p), 4, clip=k)
    sleeve(a, [(330, 138), (440, 112), (620, 86), (860, 62), (far, 40), (far, 262), (860, 262), (620, 264), (440, 264), (336, 262)],
           curve([(312, 140), (350, 134), (356, 200), (350, 264), (312, 262), (318, 200)], closed=True),
           ([(436, 124), (448, 152), (442, 182)], [(520, 256), (510, 228), (516, 202)], [(690, 88), (704, 122), (696, 158)], [(850, 256), (838, 222), (846, 188)], [(1000, 62), (1014, 100), (1006, 142)]))
    return a


@sprite("SPR_Golf_Shoes", "Story", pivot=(0.5, 22 / 190), ppu=100, note="엔딩: 집사의 골프화 두 짝. 피벗은 바닥의 가운데")
def shoes():
    a = Art(360, 190, seed=773, wob=0.7)
    a.flat(a.shape(ell(180, 168, 160, 14)), INK, 0.18)
    for x, y in ((150, -18), (8, 0)):
        a.push(x, y)
        for t in range(5):
            a.put(a.shape([(24 + t * 30, 158), (34 + t * 30, 158), (31 + t * 30, 171), (27 + t * 30, 171)]), "#8b93b5", 3)
        a.put(a.shape(curve([(14, 52), (60, 44), (78, 78), (122, 96), (176, 112), (190, 146), (100, 154), (12, 150), (6, 100)], closed=True), r=3), "#fdfbf3", 6)
        q = a.shape(curve([(14, 52), (60, 44), (78, 78), (122, 96), (176, 112), (190, 146), (100, 154), (12, 150), (6, 100)], closed=True), r=3)
        a.flat(a.shape(curve([(70, 74), (120, 94), (96, 152), (52, 152)], closed=True)), BAG, clip=a.grow(q, -3))
        a.put(a.shape(rect(6, 142, 192, 160, 8)), "#c9b58c", 5)
        for u in (0, 16, 32):
            a.lines([(74 + u, 80 + u * 0.46), (90 + u * 0.9, 66 + u * 0.52)], 5)
        a.put(a.shape(ell(38, 49, 25, 9)), "#5b5670", 5)
        a.pop()
    return a


def long_bag(lean=0.0):
    """집사의 긴 가방: 크게."""
    a = Art(440, 740, seed=774, wob=0.8)
    a.push(220, 720, lean)
    for x, y, c in ((-46, -652, "#d9d4e4"), (4, -676, "#ef8a7a"), (50, -640, "#d9d4e4")):
        a.lines([(x * 0.7, -480), (x, y + 20)], 17)
        a.lines([(x * 0.7, -480), (x, y + 20)], 7, "#e9e4da")
        a.put(a.shape(ell(x + 10, y + 14, 30, 20)), c, 6)
    a.lines(curve([(82, -430), (136, -300), (78, -140)]), 24)
    a.lines(curve([(82, -430), (136, -300), (78, -140)]), 12, CREAM)
    m = a.put(a.shape([(-86, -500), (86, -500), (74, -8), (-74, -8)], r=18), BAG, 6)
    k = a.grow(m, -3)
    a.flat(a.shape(rect(-100, -372, 100, -350), rect(-100, -60, 100, -44)), BAG_D, clip=k)
    a.put(a.shape(rect(-94, -522, 94, -468, 20)), CREAM, 6)
    a.put(a.shape(rect(-52, -290, 56, -100, 22)), BAG_L, 5.4)
    a.lines([(-30, -258), (34, -258)], 5)
    paw(a, 2, -172, 32, BAG_D)
    a.pop()
    return a


# ---------- 다섯 장 ----------

@sprite("SPR_Story_1", "Story", ppu=100, note="처음: 현관. 가방에서 떨어진 공이 굴러온다. 고양이는 왼쪽 아래(가로 24 %, 아래에서 9 %)에 3.0 배로 세워 오른쪽 위를 보게 둔다")
def story_door():
    a = Art(W, H, seed=781, wob=0.8)
    a.flat(a.shape(rect(-20, -20, W + 20, 930)), "#f7dcc3")
    a.flat(a.shape(*[rect(x, -20, x + 44, 930) for x in range(20, W, 104)]), "#f3d1b3")
    floor = a.shape(rect(-20, 930, W + 20, H + 20))
    a.flat(floor, "#deb98e")
    for y, d in ((930, 0), (1010, 160), (1100, 60), (1200, 240)):
        a.lines([(-20, y), (W + 20, y)], 4 if y > 930 else 6, "#b98d62" if y > 930 else INK)
        for x in range(d, W, 380):
            a.lines([(x, y), (x - 14, y + 100)], 4, "#c79f72", clip=floor)
    # 열린 문과 아침
    a.put(a.shape(rect(430, 120, 940, 936, 6)), CREAM, 7)
    out = a.put(a.shape(rect(476, 166, 894, 936)), "#cdeaf6", 6)
    a.flat(a.shape(ell(560, 270, 60, 26), ell(610, 250, 52, 34), ell(664, 274, 58, 24)), "#ffffff", clip=out)
    a.flat(a.shape(ell(520, 760, 120, 90), ell(700, 780, 150, 110), ell(880, 750, 110, 100)), "#a7d692", clip=out)
    a.flat(a.shape(rect(440, 810, 930, 950)), "#d9d2c0", clip=out)
    for x in range(484, 900, 46):
        a.put(a.shape([(x, 850), (x, 742), (x + 16, 722), (x + 32, 742), (x + 32, 850)]), "#fdfbf3", 4, clip=out)
    a.put(a.shape([(476, 166), (386, 96), (386, 1006), (476, 936)], r=3), "#c97f5a", 7)
    a.put(a.shape([(456, 214), (408, 180), (408, 470), (456, 480)], r=3), "#dc9a76", 5)
    a.put(a.shape([(456, 540), (408, 540), (408, 900), (456, 872)], r=3), "#dc9a76", 5)
    a.put(a.shape(ell(456, 596, 13, 16)), "#ffd23f", 5)
    a.flat(a.shape([(476, 936), (894, 936), (820, H + 30), (190, H + 30)]), "#fff1c4", 0.42, clip=floor)
    # 벽의 액자와 옷걸이
    a.put(a.shape(rect(96, 190, 300, 420, 8)), "#c98f5f", 6)
    f = a.put(a.shape(rect(118, 212, 278, 398, 2)), "#dff0ea", 4)
    a.flat(a.shape(ell(198, 420, 84, 70)), "#8cc98a", clip=f)
    a.lines([(198, 358), (198, 262)], 7, clip=f)
    a.put(a.shape([(200, 262), (244, 278), (200, 296)]), "#6fb9de", 4, clip=f)
    a.put(a.shape(rect(70, 540, 330, 562, 8)), "#c98f5f", 6)
    for x in (110, 200, 290):
        a.lines(curve([(x, 562), (x, 584), (x + 14, 588)]), 8)
    a.put(a.shape(curve([(188, 584), (214, 584), (252, 700), (238, 734), (164, 734), (150, 700)], closed=True)), "#f0c04e", 6)
    a.lines([(150, 700), (252, 700)], 5)
    p = Picture(a)
    p.put(living.slippers, 330, 1020, 1.9)
    p.put(lambda: long_bag(-7), 760, 1000, 1.05)
    b = Art(W, H, seed=782, wob=0.8)
    mat = b.put(b.shape([(470, 962), (900, 962), (936, 1054), (440, 1054)], r=6), "#7cc295", 6)
    b.lines([(484, 1040), (892, 1040)], 4, "#5a9f76", clip=mat)
    paw(b, 610, 1012, 26, "#5a9f76")
    b.put(b.shape(curve([(1040, 470), (930, 500), (868, 560), (880, 620), (960, 610), (1040, 580)], closed=True), r=4), SLEEVE, 7)
    b.put(b.shape(curve([(890, 540), (858, 562), (872, 634), (906, 624)], closed=True), r=4), CREAM, 6)
    fist = b.put(b.shape(curve([(868, 556), (820, 552), (788, 580), (790, 628), (826, 652), (876, 634)], closed=True), r=4), SKIN, 6)
    for y in (580, 603, 626):
        b.lines(curve([(790, y), (812, y - 5), (834, y + 1)]), 4.4, clip=fist)
    bounce(b, ((628, 780), (572, 806), (532, 862), (500, 944), (464, 1010), (428, 1012), (398, 1064)))
    bell(b, 340, 1112, 52, 7, -30)
    for y, x0, x1 in ((1092, 414, 446), (1120, 410, 452)):
        b.lines([(x0, y), (x1, y - 4)], 6)
    return p.over(b)


@sprite("SPR_Story_2", "Story", ppu=100, note="거실 뒤: 고양이 문을 나가는 공. 고양이는 왼쪽 아래(가로 27 %, 아래에서 8 %)에 3.2 배로 세워 문을 보게 둔다")
def story_flap():
    a = Art(W, H, seed=783, wob=0.8)
    a.flat(a.shape(rect(-20, -20, W + 20, H + 20)), "#c97f5a")
    for x in (W * 0.5 - 330, W * 0.5 + 330):  # 문의 세로 널
        a.lines([(x, -20), (x, 1040)], 6, "#9c5a3c")
    a.put(a.shape(rect(230, -40, 794, 300, 14)), "#dc9a76", 7)
    a.lines(rect(262, -40, 762, 268, 8), 5, "#b06d4c", closed=True)
    a.put(a.shape(rect(-30, 1030, W + 30, 1076)), CREAM, 7)
    floor = a.shape(rect(-30, 1080, W + 30, H + 30))
    a.flat(floor, "#deb98e")
    for x in range(-60, W + 60, 190):
        a.lines([(x + 70, 1080), (x, H + 20)], 5, "#c79f72", clip=floor)
    # 고양이 문
    a.put(a.shape(rect(316, 420, 852, 1044, 76)), CREAM, 8)
    a.lines(rect(340, 444, 828, 1044, 60), 4, "#d9c6a4", closed=True)
    hole = a.put(a.shape(rect(378, 482, 790, 1036, (48, 48, 6, 6))), "#cdeaf6", 7)
    a.flat(a.shape(ell(470, 590, 56, 24), ell(520, 572, 46, 32), ell(570, 594, 50, 22)), "#ffffff", clip=hole)
    a.flat(a.shape(ell(450, 790, 110, 80), ell(610, 800, 120, 90), ell(760, 780, 90, 90)), "#8cc67c", clip=hole)
    for x in range(384, 800, 42):
        a.put(a.shape([(x, 890), (x, 790), (x + 14, 772), (x + 28, 790), (x + 28, 890)]), "#fdfbf3", 4, clip=hole)
    a.flat(a.shape(rect(340, 868, 840, 1060)), "#b9d980", clip=hole)
    a.flat(a.shape(rect(340, 930, 840, 990)), "#c6e292", clip=hole)
    for x, y in ((430, 912), (730, 962), (700, 896)):
        a.flat(a.shape(*[ell(x + 11 * math.cos(1.2566 * k), y + 8 * math.sin(1.2566 * k), 7, 6) for k in range(5)]), "#f7ec9c", clip=hole)
        a.flat(a.shape(ell(x, y, 5)), "#d9ae3e", clip=hole)
    a.flat(a.shape([(378, 1036), (790, 1036), (700, H + 30), (120, H + 30)]), "#fff1c4", 0.5, clip=floor)
    # 바깥으로 밀려 올라간 날개
    flap = a.put(a.shape([(394, 500), (774, 500), (736, 690), (432, 690)], r=16), "#e7f4f7", 7)
    a.lines([(432, 672), (736, 672)], 10, "#8cc7dd", clip=a.grow(flap, -3))
    paw(a, 584, 590, 40, "#a9d2df")
    a.lines([(388, 498), (780, 498)], 12)
    for s, x in ((-1, 398), (1, 770)):
        a.lines(curve([(x + s * 44, 640), (x + s * 58, 690), (x + s * 44, 740)]), 7)
    bounce(a, ((270, 1210), (330, 1190), (392, 1166), (450, 1138), (506, 1096), (548, 1040)))
    bell(a, 592, 962, 50, 7, 20)
    for d in (0, 24):
        a.lines([(520 - d * 0.4, 976 + d), (488 - d * 0.4, 990 + d)], 6)
    p = Picture(a)
    p.put(art_living.toy_mouse, 880, 1200, 2.0)
    return p


@sprite("SPR_Story_3", "Story", ppu=100, note="마당 뒤: 울타리 틈 너머의 저녁 골목. 고양이는 왼쪽 아래(가로 24 %, 아래에서 6 %)에 3.0 배로, 뒷모습(RunBack)이나 옆모습으로 둔다")
def story_fence():
    a = Art(W, H, seed=784, wob=0.8)
    a.flat(a.shape(rect(-20, -20, W + 20, 700)), "#6f63a0")
    a.flat(a.shape(rect(-20, 250, W + 20, 700)), "#a47fae")
    a.flat(a.shape(rect(-20, 410, W + 20, 700)), "#dc9aa2")
    for x, y, s in ((120, 90, 7), (300, 170, 5), (640, 70, 6), (860, 150, 7), (480, 200, 4)):
        a.flat(a.shape([(x - s, y), (x, y - s * 1.4), (x + s, y), (x, y + s * 1.4)]), "#fff2c8")
    # 골목의 집들
    for x0, x1, top, wall, roof in ((-40, 330, 360, "#6c5a86", "#3b3658"), (720, 1070, 320, "#7a6796", "#3b3658"), (300, 740, 460, "#5b4d78", "#332f50")):
        a.put(a.shape(rect(x0, top, x1, 1010)), wall, 6)
        a.put(a.shape([(x0 - 30, top + 8), (x1 + 30, top + 8), (x1 - 34, top - 84), (x0 + 34, top - 84)], r=4), roof, 6)
    for x, y in ((90, 440), (220, 440), (400, 530), (580, 530), (800, 420), (930, 420)):
        a.put(a.shape(rect(x - 40, y - 34, x + 40, y + 44, 4)), "#ffdf8e", 6)
        a.lines([(x, y - 32), (x, y + 42)], 5)
    a.flat(a.shape(ell(218, 462, 20, 24), ell(218, 438, 15, 13), [(204, 434), (206, 414), (217, 426)], [(232, 434), (230, 414), (219, 426)]), "#5a4668", clip=a.shape(rect(180, 400, 260, 480)))
    # 울타리와 틈
    grass = a.shape(rect(-20, 960, W + 20, H + 20))
    lane = a.shape(rect(386, 600, 668, 1000))
    a.flat(lane, "#5b4d78")
    a.put(a.shape([(400, 1000), (654, 1000), (580, 700), (486, 700)]), "#4b4669", 5, clip=lane)
    for y, k in ((740, 0.18), (800, 0.36), (880, 0.6), (960, 0.9)):
        a.lines([(486 - 86 * k, y), (580 + 74 * k, y)], 4, "#3e3959")
    for x, y in ((436, 760),):
        a.put(a.shape(rect(x - 24, y - 26, x + 24, y + 30, 3)), "#ffdf8e", 5, clip=lane)
    a.lines([(534, 780), (534, 640)], 11)
    a.flat(a.shape(ell(534, 632, 62)), "#ffdf8e", 0.3)
    a.put(a.shape(ell(534, 634, 20)), "#fff1bf", 6)
    a.put(a.shape([(500, 622), (568, 622), (550, 594), (518, 594)], r=3), "#8b77a6", 6)
    a.flat(grass, "#7fae74")
    a.flat(a.shape(rect(-20, 1040, W + 20, 1130)), "#8dba7e", clip=grass)
    a.flat(a.shape([(400, 960), (654, 960), (760, H + 30), (280, H + 30)]), "#ffe2a6", 0.28, clip=grass)
    for i, x in enumerate(range(-30, W + 20, 104)):
        if 380 < x + 46 < 640:
            continue
        for y in (650, 850):
            a.put(a.shape(rect(x - 6, y, x + 110, y + 36)), "#c3b9cf", 5)
    for x in range(-30, W + 20, 104):
        if 380 < x + 46 < 640:
            continue
        a.put(a.shape([(x + 6, 990), (x + 6, 576), (x + 46, 520), (x + 86, 576), (x + 86, 990)], r=4), "#efe6ee", 7)
        a.flat(a.shape(rect(x + 66, 590, x + 82, 984)), "#d2c5d8")
    a.push(716, 1010, 76)  # 떨어져 나온 판자
    a.put(a.shape([(-36, 190), (-36, -160), (0, -210), (36, -160), (36, 190)], r=4), "#efe6ee", 7)
    for y in (-120, 110):
        a.flat(a.shape(ell(-14, y, 5), ell(14, y, 5)), INK)
    a.pop()
    bounce(a, ((330, 1250), (384, 1210), (428, 1164), (462, 1116), (486, 1070)))
    bell(a, 512, 1004, 44, 7, 24)
    p = Picture(a)
    p.put(backyard.watering_can, 890, 1226, 1.7, tint=(0.86, 0.82, 0.95))
    return p


def hill_scene(t, cups, sun):
    """언덕의 풀밭. 새벽(4)과 해돋이(5)가 같은 곳이다."""
    c = lawn.palette(t)
    a = Art(W, H, seed=785, wob=0.8)
    a.flat(a.shape(rect(-20, -20, W + 20, H + 20)), c["sky"])
    for k in (0.3, 0.62, 1.0):
        a.flat(a.shape(ell(W * 0.5, 640, 860 - 420 * k, 520 - 260 * k)), mix(c["sky"], c["glow"], k))
    if sun:
        for i in range(11):
            q = -math.pi + math.pi * (i + 0.5) / 11
            a.flat(a.shape([(512 + 190 * math.cos(q - 0.055), 560 + 190 * math.sin(q - 0.055)), (512 + 560 * math.cos(q - 0.085), 560 + 560 * math.sin(q - 0.085)),
                            (512 + 560 * math.cos(q + 0.085), 560 + 560 * math.sin(q + 0.085)), (512 + 190 * math.cos(q + 0.055), 560 + 190 * math.sin(q + 0.055))]), "#fff6cf", 0.5)
        a.put(a.shape(ell(512, 560, 150)), "#ffe27a", 7, "#d98a4c")
        for x, y, k in ((180, 210, 1.0), (810, 150, 1.2)):
            a.flat(a.shape(rect(x - 110 * k, y, x + 110 * k, y + 26, 13), rect(x - 60 * k, y - 24, x + 70 * k, y + 8, 14)), "#ffffff", 0.75)
    else:
        rng = np.random.default_rng(786)
        for _ in range(34):
            x, y, s = rng.uniform(40, W - 40), rng.uniform(40, 400), rng.uniform(3, 7)
            a.flat(a.shape([(x - s, y), (x, y - s * 1.4), (x + s, y), (x, y + s * 1.4)]), "#f1f4ff")
        a.put(a.shape(ell(820, 170, 58)) & ~a.shape(ell(850, 150, 54)), "#fff2c8", 5)
    far = curve([(-30, 640), (190, 560), (420, 650), (690, 570), (1060, 650)])
    a.put(a.shape(far + [(1060, H + 40), (-30, H + 40)]), mix(c["hill"], c["sky"], 0.35), 5, mix(c["hill"], c["shade"], 0.5))
    near = curve([(-30, 790), (240, 700), (560, 676), (830, 726), (1060, 800)])
    field = a.put(a.shape(near + [(1060, H + 40), (-30, H + 40)]), c["turf"], 7)
    a.flat(a.shape(*[[(x, 640), (x + 90, 640), (x * 1.9 - 330, H + 30), (x * 1.9 - 520, H + 30)] for x in range(-200, 1200, 180)]), c["turf_l"], 0.9, clip=a.grow(field, -3))
    for x, y, k in cups:
        a.put(a.shape(ell(x, y, 58 * k, 22 * k)), CREAM, 7 * k ** 0.5)
        a.put(a.shape(ell(x, y, 42 * k, 14 * k)), "#4a3a46", 5 * k ** 0.5)
    return a, c


# 이야기에서 따로 움직이는 것 (게임이 놓고 흔든다). 자리는 StoryBuilder 에 있다.
WAND_K = 1.334


@sprite("SPR_Story_Wand", "Story", pivot=(20 / 180, 14 / 250), ppu=100, note="이야기 4, 5: 구멍에 꽂힌 낚싯대. 피벗은 꽂힌 자리. 컵의 크기 k 에 0.87 k 배로 두고 이 자리에서 흔든다")
def story_wand():
    a = Art(180, 250, seed=788, wob=0.5)
    wand(a, 20, 236, WAND_K)
    return a


def tuft(color):
    a = Art(60, 60, wob=0)
    for d, h in ((-14, 24), (0, 38), (14, 24)):
        a.lines([(30 + d * 0.5, 52), (30 + d, 52 - h)], 6, color)
    return a


@sprite("SPR_Story_Tuft_Dusk", "Story", pivot=(0.5, 8 / 60), ppu=100, note="이야기 3 의 풀 포기. 피벗은 땅에 닿는 자리")
def tuft_dusk():
    return tuft("#5f8f60")


@sprite("SPR_Story_Tuft_Dawn", "Story", pivot=(0.5, 8 / 60), ppu=100, note="이야기 5 의 풀 포기. 피벗은 땅에 닿는 자리")
def tuft_dawn():
    return tuft("#a9b45c")


@sprite("SPR_Story_4", "Story", ppu=100, note="골목 뒤: 언덕 위의 풀밭, 구멍마다 꽂힌 깃털 (SPR_Story_Wand 를 따로 놓는다). 고양이는 왼쪽 아래(가로 24 %, 아래에서 6 %)에 3.0 배로 세운다")
def story_lawn():
    a, c = hill_scene(0.2, ((300, 746, 0.42), (520, 722, 0.36), (748, 752, 0.42), (150, 850, 0.62), (620, 862, 0.72), (900, 886, 0.72), (690, 1086, 1.15)), False)
    path = a.shape(curve([(250, H + 30), (330, 1150), (470, 1010), (430, 900), (470, 800), (520, 760)]) + curve([(536, 762), (506, 810), (486, 900), (560, 1016), (470, 1160), (470, H + 30)]))
    a.flat(path, mix(c["sand"], c["turf"], 0.25))
    bounce(a, ((330, 1236), (380, 1180), (428, 1128), (474, 1082)))
    bell(a, 520, 1044, 38, 6.4, 24)
    p = Picture(a)
    p.put(lawn.topiary, 74, 960, 1.7, tint=c["tint"])
    p.put(lawn.bush, 950, 1090, 1.7, tint=c["tint"])
    return p


@sprite("SPR_Story_5", "Story", ppu=100, note="엔딩의 바탕: 해돋이. 컵의 가운데는 (가로 63.5 %, 아래에서 23.4 %). SPR_Hand_Pick 은 컵 위에서 내려오고, SPR_Hand_Roll 은 오른쪽에서, SPR_Golf_Shoes 는 (가로 43 %, 아래에서 31 %) 에 0.7 배, 고양이는 왼쪽 아래(가로 24 %)에 3.0 배")
def story_sunrise():
    a, c = hill_scene(1.0, ((190, 790, 0.5), (420, 752, 0.4), (860, 800, 0.5)), True)
    a.put(a.shape(ell(650, 980, 92, 34)), CREAM, 8)
    inner = a.put(a.shape(ell(650, 980, 70, 23)), "#5a4a56", 6)
    a.flat(a.shape(ell(650, 990, 66, 20)), "#2f2630", clip=inner)
    p = Picture(a)
    p.put(lambda: long_bag(0), 912, 960, 0.6, deg=-9)
    p.put(lawn.tree, 76, 930, 1.7, tint=(1.0, 0.95, 0.84))
    return p


# ---------- 코스 카드 ----------

CW, CH = 900, 420


@sprite("SPR_Card_Living", "Book", ppu=100, note="코스 고르기: 거실. 이름은 아래쪽 띠나 카드 밖에 얹는다")
def card_living():
    a = Art(CW, CH, seed=791, wob=0.7)
    a.flat(a.shape(rect(-20, -20, CW + 20, 290)), living.PAPER)
    a.flat(a.shape(*[rect(x, -20, x + 26, 290) for x in range(10, CW, 64)]), living.PAPER_D)
    a.flat(a.shape(rect(-20, 290, CW + 20, CH + 20)), "#deb98e")
    a.put(a.shape(rect(-20, 276, CW + 20, 298)), CREAM, 5)
    for x in range(-40, CW, 130):
        a.lines([(x + 50, 300), (x, CH + 10)], 4, "#c79f72")
    a.put(a.shape(rect(330, 34, 570, 222, 8)), CREAM, 5.4)
    g = a.put(a.shape(rect(348, 52, 444, 204, 3), rect(456, 52, 552, 204, 3)), "#cfe9f1", 4)
    a.flat(a.shape(ell(392, 150, 40, 16), ell(414, 136, 28, 20), ell(506, 110, 36, 14)), "#ffffff", clip=g)
    for s in (-1, 1):
        a.put(a.shape(curve([(450 + s * 108, 26), (450 + s * 176, 26), (450 + s * 184, 236), (450 + s * 142, 242), (450 + s * 126, 130)], closed=True)), "#f3b98f", 5)
    a.lines([(250, 26), (650, 26)], 10)
    a.flat(a.shape([(348, 298), (552, 298), (470, CH + 20), (180, CH + 20)]), "#ffedb8", 0.6)
    p = Picture(a)
    p.put(living.sofa, 200, 340, 0.95).put(living.lamp, 700, 330, 1.05).put(art_living.cat_tower, 816, 344, 0.92).put(art_living.yarn_basket, 590, 372, 0.9)
    b = Art(CW, CH, wob=0)
    bell(b, 420, 372, 25, 5)
    return p.over(b)


@sprite("SPR_Card_Backyard", "Book", ppu=100, note="코스 고르기: 마당")
def card_backyard():
    a = Art(CW, CH, seed=792, wob=0.7)
    a.flat(a.shape(rect(-20, -20, CW + 20, 300)), backyard.SKY)
    a.flat(a.shape(ell(180, 80, 60, 22), ell(230, 62, 46, 30), ell(286, 82, 56, 20), ell(640, 60, 60, 20), ell(690, 46, 44, 26)), "#ffffff")
    a.put(a.shape(*[ell(x, 240, 78, 74) for x in range(0, CW + 60, 104)], rect(-20, 240, CW + 20, 320)), backyard.HEDGE_L, 4, backyard.HEDGE_D)
    a.put(a.shape(rect(-20, 196, CW + 20, 212), rect(-20, 256, CW + 20, 272)), backyard.FENCE_D, 4)
    for x in range(-14, CW, 50):
        a.put(a.shape([(x, 300), (x, 170), (x + 17, 150), (x + 34, 170), (x + 34, 300)]), backyard.FENCE, 4.6)
    a.flat(a.shape(rect(-20, 294, CW + 20, CH + 20)), backyard.LAWN)
    a.flat(a.shape(rect(-20, 340, CW + 20, 384)), backyard.LAWN_L)
    w = a.shape(curve([(560, 392), (620, 344), (760, 338), (860, 366), (850, 412), (700, 440), (580, 430)], closed=True))
    a.flat(a.grow(w, 6), "#8fbf72")
    a.flat(w, "#e9f8fb")
    a.flat(a.grow(w, -5), "#6cc0e4")
    for x, y in ((640, 380), (740, 366), (780, 396), (690, 408)):
        a.lines(curve([(x - 22, y), (x - 11, y - 6), (x, y), (x + 11, y - 6), (x + 22, y)]), 4, "#e9f8fb")
    p = Picture(a)
    p.put(backyard.laundry, 210, 350, 1.05).put(backyard.parasol, 470, 356, 0.95).put(backyard.tomato_pot, 818, 330, 0.9).put(backyard.flower_box, 630, 334, 0.8).put(backyard.watering_can, 380, 392, 0.8)
    b = Art(CW, CH, wob=0)
    bell(b, 520, 384, 25, 5)
    return p.over(b)


@sprite("SPR_Card_Alley", "Book", ppu=100, note="코스 고르기: 골목")
def card_alley():
    a = Art(CW, CH, seed=793, wob=0.7)
    a.flat(a.shape(rect(-20, -20, CW + 20, 310)), alley.WALL_D)
    a.flat(a.shape(*[rect(x + (27 if r % 2 else 0) + 1.4, r * 24 + 1.4, x + (27 if r % 2 else 0) + 52.6, r * 24 + 22.6, 3) for r in range(-1, 13) for x in range(-60, CW, 54)]), alley.WALL)
    a.flat(a.shape(rect(-20, 304, CW + 20, CH + 20)), alley.PAVE)
    a.flat(a.shape(*[rect(x + (40 if r % 2 else 0) + 1.6, 306 + r * 30, x + (40 if r % 2 else 0) + 78, 333 + r * 30, 4) for r in range(4) for x in range(-80, CW, 160)]), alley.PAVE_L)
    a.put(a.shape(rect(-20, 292, CW + 20, 308)), alley.CAP, 4.6)
    for x in (190, 440, 690):
        a.flat(a.shape([(x - 62, 310), (x + 62, 310), (x + 100, CH + 10), (x - 100, CH + 10)]), alley.LIT, 0.2)
        a.put(a.shape(rect(x - 72, 60, x + 72, 206, 5)), "#8b77a6", 5)
        g = a.put(a.shape(rect(x - 60, 72, x + 60, 194, 2)), alley.LIT, 4)
        if x == 440:
            a.flat(a.shape(ell(x + 22, 172, 27, 32), ell(x + 22, 138, 20, 18), [(x + 4, 134), (x + 6, 106), (x + 21, 124)], [(x + 40, 134), (x + 38, 106), (x + 23, 124)]), "#6b5170", clip=g)
        else:
            for s in (-1, 1):
                a.flat(a.shape(curve([(x + s * 66, 60), (x + s * 14, 60), (x + s * 38, 140), (x + s * 62, 200)], closed=True)), alley.LIT_D, clip=g)
        a.lines([(x, 72), (x, 194)], 5, "#8b77a6", clip=g)
        a.put(a.shape(rect(x - 82, 200, x + 82, 214, 3)), alley.CAP, 4)
    p = Picture(a)
    p.put(alley.vending, 818, 340, 1.05, tint=alley.DUSK).put(alley.lamp_post, 90, 352, 1.12, tint=(0.95, 0.92, 1.0)).put(alley.box_stack, 300, 362, 0.95, tint=alley.DUSK).put(alley.bicycle, 580, 370, 0.95, tint=alley.DUSK)
    b = Art(CW, CH, wob=0)
    b.flat(b.shape(ell(436, 376, 28)), "#ffffff")
    bell(b, 436, 376, 25, 5)
    return p.over(b)


@sprite("SPR_Card_Lawn", "Book", ppu=100, note="코스 고르기: 새벽의 골프장")
def card_lawn():
    c = lawn.palette(0.62)
    a = Art(CW, CH, seed=794, wob=0.7)
    a.flat(a.shape(rect(-20, -20, CW + 20, CH + 20)), "#7f93cf")
    for k, col in ((0, "#b3a4cf"), (0.5, "#f0b6a8"), (1, "#ffdba0")):
        a.flat(a.shape(ell(560, 270, 620 - 330 * k, 300 - 130 * k)), col)
    for x, y, s in ((60, 50, 5), (150, 110, 4), (250, 40, 5), (330, 90, 3.6)):
        a.flat(a.shape([(x - s, y), (x, y - s * 1.4), (x + s, y), (x, y + s * 1.4)]), "#f1f4ff")
    a.put(a.shape(ell(560, 236, 62)), "#ffe27a", 5, "#d98a4c")
    a.put(a.shape(curve([(-20, 262), (170, 206), (400, 262), (680, 214), (930, 258)]) + [(930, CH + 20), (-20, CH + 20)]), mix(c["hill"], "#b3a4cf", 0.3), 4, mix(c["hill"], c["shade"], 0.5))
    m = a.put(a.shape(curve([(-20, 322), (240, 272), (520, 262), (760, 280), (930, 320)]) + [(930, CH + 20), (-20, CH + 20)]), c["turf"], 5.4)
    a.flat(a.shape(*[[(x, 240), (x + 60, 240), (x * 1.5 - 160, CH + 20), (x * 1.5 - 250, CH + 20)] for x in range(-100, 1100, 120)]), c["turf_l"], clip=a.grow(m, -3))
    for x, y, k in ((300, 300, 0.34), (690, 300, 0.36), (520, 352, 0.62)):
        a.put(a.shape(ell(x, y, 58 * k, 20 * k)), CREAM, 7 * k ** 0.5)
        a.put(a.shape(ell(x, y, 42 * k, 12 * k)), "#4a3a46", 5 * k ** 0.5)
        wand(a, x, y + 3 * k, 1.16 * k)
    p = Picture(a)
    p.put(lawn.tree, 80, 350, 1.15).put(lawn.cart, 214, 392, 0.86).put(lawn.long_bag, 800, 392, 0.95).put(lawn.topiary, 862, 360, 0.9)
    b = Art(CW, CH, wob=0)
    bell(b, 420, 384, 25, 5)
    return p.over(b)
