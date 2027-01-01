"""엔딩의 사장님 손 (허브 §10.2): 불의 줄을 당기는 주먹, 난간에 얹은 편 손, 초크를 쥐고 쓰는 손. 손등에서 본 오른손이고 얼굴도 몸도 없다.

  python pool_hand.py OUT.png    시안 셋을 견주는 시트

세 그림은 크기와 손목의 자리(아래 한가운데)가 같다. 피벗이 쥔 것의 자리라, 화면은 피벗을 글씨 끝이나 줄에 맞추고 소매를 아래 한가운데에 단다.
손가락은 엄지까지 다섯이고 하나하나 따로 먹선을 두른다. 단위는 pt 이고 3 px 이 1 pt 다.
"""
import sys

from PIL import Image, ImageChops

from pool_pen import INK, Pen, circle, mix, rgb, rounded

PT = 3
WIDTH, HEIGHT = 84, 104
LINE = 1.8
MID = WIDTH / 2

# 손가락의 굵기, 살색, 소매의 색. A 보통, B 통통한 손, C 마른 손
KINDS = {"A": (12.5, "f3c9a3", "c9604a"), "B": (15.0, "f6d0ae", "5b7fa6"), "C": (10.0, "e8b98f", "8a7a5c")}
CHOSEN = "A"


class Hand:
    def __init__(self, kind):
        self.wide, skin, wool = KINDS[kind]
        self.skin, self.wool = rgb(skin), rgb(wool)
        self.shade = mix(self.skin, rgb("b5694a"), 0.45)
        self.pen = Pen(WIDTH * PT, HEIGHT * PT, PT, under=INK)

    def base(self, *shapes):
        """손의 바탕: 손목까지 한 덩어리로 먹선을 두른다. 손가락 사이가 벌어지면 그 틈이 먹선이 된다."""
        self.pen.inked(self.skin, LINE, rounded(MID - 12.5, 4, MID + 12.5, 40, 4), *shapes)

    def over(self, points, wide=1.0, root=0.0):
        """바탕 위로 겹친 손가락. root 는 뿌리에서 먹선을 그리지 않는 반지름이라, 거기서 손등과 이어진다."""
        w = self.wide * wide
        clip = ImageChops.invert(self.pen.mask(circle(*points[0], root))) if root else None
        self.pen.flat(INK, ("line", list(points), w + LINE * 2), clip=clip)
        self.pen.flat(self.skin, ("line", list(points), w))

    def nail(self, x, y, wide=1.0):
        self.pen.flat(mix(self.skin, rgb("ffffff"), 0.5), circle(x, y, self.wide * wide * 0.27))

    def crease(self, *points):
        self.pen.flat(INK, ("line", list(points), LINE))

    def knuckle(self, x, y, half=2.6):
        self.pen.flat(self.shade, ("line", [(x - half, y), (x, y + 1.2), (x + half, y)], 1.3))

    def cuff(self):
        """소매 끝의 고무뜨기."""
        self.pen.inked(self.wool, LINE, rounded(MID - 19, -8, MID + 19, 14, 5))
        self.pen.flat(mix(self.wool, INK, 0.35), *[("line", [(MID + d, 3), (MID + d, 10)], 1.3) for d in (-12, -6, 0, 6, 12)])

    def done(self):
        self.cuff()
        return self.pen.done()


def rest(kind=None):
    """편 손. 손가락 넷이 위로 부챗살이고 엄지가 왼쪽이다."""
    h = Hand(kind or CHOSEN)
    w = h.wide
    roots = ((29, 48), (38, 50), (47.5, 49.5), (55.5, 45))
    tips = ((19.5, 81), (34.5, 92), (50.5, 89), (65.5, 75))
    thumb = [(33, 31), (17, 41), (9.8, 54)]
    h.base(rounded(23, 22, 61.5, 54, 14), ("line", thumb, w * 1.06), *[("line", [r, t], w) for r, t in zip(roots, tips)])
    for x, y, tx, ty in ((32.4, 58, 31.2, 64), (42.7, 60, 42.7, 66), (52.4, 57, 53.6, 62.5)):
        h.crease((x, y), (tx, ty))
    for (x, y), (tx, ty) in zip(roots, tips):
        h.nail(tx + (tx - x) * 0.03, ty + 1)
    h.nail(9.4, 55, 1.06)
    for x, y in ((28.4, 50), (37.6, 53.4), (47.8, 52.6), (56.6, 47.4)):
        h.knuckle(x, y)
    return h.done()


def write(kind=None):
    """초크를 쥔 손. 엄지와 검지가 초크를 집고 나머지 셋은 말아 쥔다. 초크는 화면이 손 밑에 놓는다."""
    h = Hand(kind or CHOSEN)
    w = h.wide
    index = [(32, 44), (29.5, 65), (22.5, 80)]
    thumb = [(33, 33), (17, 47), (14, 67)]
    h.base(
        rounded(23, 22, 62.5, 54, 14), ("line", index, w), ("line", thumb, w * 1.06),
        ("line", [(41, 48), (41.5, 71)], w), ("line", [(49, 48), (51, 65)], w), ("line", [(56.2, 44), (59.6, 57)], w * 0.95))
    h.crease((46.4, 57), (46.7, 70.5))
    h.crease((55, 54), (55.8, 63.5))
    for x, y in ((41, 53.6), (49.6, 52), (57, 47)):
        h.knuckle(x, y, 2.2)
    h.over(index, root=w * 0.95)
    h.knuckle(31.4, 51, 2.2)
    h.over(thumb, 1.06, root=w * 0.95)
    h.nail(21.9, 81.4)
    h.nail(14, 68.4, 1.06)
    return h.done()


def pull(kind=None):
    """줄을 쥔 주먹. 손가락 넷이 줄을 감고 엄지가 그 위를 누른다."""
    h = Hand(kind or CHOSEN)
    w = h.wide
    rows = ((34, 26), (44.4, 22.5), (54.8, 22.5), (65.2, 25))
    thumb = [(54, 37), (53, 51), (35, 60)]
    h.base(rounded(27, 22, 63, 74, 15), *[("line", [(left, y), (43, y + 1)], w * 0.86) for y, left in rows])
    for (y, left), (above, other) in zip(rows, rows[1:]):
        h.crease((min(left, other) - 1, (y + above) / 2), (44, (y + above) / 2 + 1))
    h.over(thumb, 1.06, root=w)
    h.nail(34, 60.4, 1.06)
    return h.done()


def sleeve(kind=None):
    """소매. 위가 손목이고 아래로 화면 밖까지 늘인다."""
    h = Hand(kind or CHOSEN)
    pen = Pen(48 * PT, 48 * PT, PT, under=INK)
    pen.flat(INK, [(1, -2), (47, -2), (47, 38), (43, 46), (5, 46), (1, 38)])
    pen.flat(h.wool, [(1 + LINE, -2), (47 - LINE, -2), (47 - LINE, 37.6), (42, 46 - LINE), (6, 46 - LINE), (1 + LINE, 37.6)])
    return pen.done()


def hand(name, draw, pivot, border=None):
    entry = {"name": "SPR_Hand_" + name, "group": "Hand", "pivot": pivot, "ppu": 100 * PT, "draw": draw}
    if border:
        entry["border"] = [side * PT for side in border]
    return entry


SPRITES = [
    hand("Pull", pull, [0.5, round(74 / HEIGHT, 4)]),
    hand("Rest", rest, [0.5, round(50 / HEIGHT, 4)]),
    hand("Write", write, [round(15 / WIDTH, 4), round(84 / HEIGHT, 4)]),
    hand("Sleeve", sleeve, [0.5, 1.0], border=(8, 4, 8, 14)),
]


def main():
    sheet = Image.new("RGB", (1040, 1000), (127, 176, 159))
    for row, kind in enumerate(KINDS):
        for column, draw in enumerate((pull, rest, write)):
            im = draw(kind)
            sheet.paste(im, (20 + column * 280, 10 + row * 330), im)
        im = sleeve(kind)
        sheet.paste(im, (870, 90 + row * 330), im)
    sheet.save(sys.argv[1])


if __name__ == "__main__":
    main()
