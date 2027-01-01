"""로고: 이름만 주면 다시 만들어진다. 게임에 드는 둘(SPR_Logo_Ko, SPR_Logo_En)은 GameName.cs 의 지금 이름으로 굽는다.

  python pool_logo.py            시안 셋 × 언어 둘을 logo/ 에 굽는다
  python pool_build.py           게임에 드는 로고(CHOSEN)까지 굽는다. 이름을 바꾼 뒤에도 이것을 돌린다

A 칠판: 매달린 칠판의 분필 글씨, 끝의 구멍에서 주인공이 내다본다.   B 당구대: 위에서 본 작은 당구대가 간판이고 모서리 구멍에 주인공이 있다.
C 글자만: 통통한 글자를 한 덩어리로 두르고 별공 하나를 곁들인다.
고양이를 가리키는 낱말(CAT_WORDS)은 털색이다. 길면 띄어쓴 데서 두 줄로 나눈다. 글꼴은 Jua 와 Fredoka One (둘 다 SIL OFL 1.1) 이다.
"""
import os
import sys

from PIL import ImageFont

from pool_kit import (BOARD, CHALK, CLOTH, CLOTH_N, FREDOKA, FUR, HERE, HERO, HOLE, INK, JUA, LEATHER, WOOD, WOOD_L, Art,
                      cue_ball, ell, game_names, head, paw, rect, star_ball)

CHOSEN = "A"

CAT_WORDS = ("고양이", "냥", "Cat", "cat", "Paw")

WIDTH, HEIGHT = 900, 276


def font_of(text):
    return JUA if any("가" <= c <= "힣" for c in text) else FREDOKA


def advance(font, text, size):
    f = ImageFont.truetype(font, 1000)
    return sum(f.getlength(c) for c in text) * size / 1000


def fitted(text, width, height):
    """(줄, 크기). 한 줄과 두 줄 가운데 글자가 더 크게 드는 쪽."""
    font = font_of(text)
    f = ImageFont.truetype(font, 1000)
    choices = [[text]] + ([text.split(" ", 1)] if " " in text else [])
    best = None
    for lines in choices:
        ink = f.getbbox("한" if font == JUA else "Cp", anchor="ls")
        tall = (ink[3] - ink[1]) / 1000
        size = min(width / max(advance(font, line, 1) for line in lines), height / (len(lines) * tall + (len(lines) - 1) * 0.10))
        if best is None or size > best[1] * 1.12:
            best = (lines, size)
    return best


def is_mixed(text):
    return font_of(text) == JUA and any(c.isascii() and c.isalpha() for c in text)


def evened(f, line, width, size):
    """한글과 로마자가 섞인 줄: 글꼴의 걸음으로는 cat 의 사이가 들쭉날쭉해서, 보이는 면 사이를 같게 둔다. (크기, [글자마다 면의 왼쪽])"""
    boxes = [f.getbbox(c, anchor="ls") for c in line]
    gap = 75
    total = sum(b[2] - b[0] for b in boxes) + gap * (len(boxes) - 1)
    size = min(size, width * 1000 / total)
    lefts, x = [], -total / 2
    for b in boxes:
        lefts.append(x * size / 1000)
        x += b[2] - b[0] + gap
    return size, lefts


def is_cat(line, i):
    return any(line.startswith(word, k) for word in CAT_WORDS for k in range(max(0, i - len(word) + 1), i + 1))


def letters(a, text, x0, y0, x1, y1):
    """글자들을 상자의 가운데에 놓는다. [(면, 고양이 낱말인가)] 를 준다."""
    font = font_of(text)
    lines, size = fitted(text, x1 - x0, y1 - y0)
    f = ImageFont.truetype(font, 1000)
    lefts = None
    if is_mixed(text) and len(lines) == 1:
        size, lefts = evened(f, text, x1 - x0, size)
    k = size / 1000
    top, bottom = f.getbbox("한" if font == JUA else "Cp", anchor="ls")[1::2]
    row = (bottom - top) * k
    step = row + size * 0.10
    y = (y0 + y1) / 2 - (row + step * (len(lines) - 1)) / 2 - top * k
    out = []
    n = 0
    for line in lines:
        x = (x0 + x1) / 2 - advance(font, line, size) / 2
        for i, c in enumerate(line):
            wide = f.getlength(c) * k
            if c != " ":
                box = f.getbbox(c, anchor="ls")
                if lefts:
                    x = (x0 + x1) / 2 + lefts[i] - box[0] * k
                tilt = (-3.0, 2.0, -1.5, 2.5)[n % 4]
                a.push(x + wide / 2, y + (0, -3, 2, -2)[n % 4] * size / 190, tilt)
                out.append((a.text(c, (box[0] + box[2]) / 2 * k - wide / 2, (box[1] + box[3]) / 2 * k, size, font), is_cat(line, i)))
                a.pop()
                n += 1
            x += wide
        y += step
    return out


def hole(a, x, y, r, ol):
    a.put(a.shape(ell(x, y, r * 1.24)), LEATHER, ol)
    a.flat(a.shape(ell(x, y, r)), HOLE)


def board(text):
    """A. 매달린 칠판. 끈은 화면이 따로 단다."""
    a = Art(WIDTH, HEIGHT, seed=901, wob=0.6)
    a.put(a.shape(rect(12, 34, 888, 264, 34)), WOOD, 9)
    a.flat(a.shape(rect(20, 41, 880, 54, 8)), WOOD_L)
    a.put(a.shape(rect(38, 62, 862, 240, 20)), BOARD, 7)
    x, y = 764, 168
    hole(a, x, y, 78, 7)
    inside = a.shape(ell(x, y + 4, 74), rect(x - 130, 0, x + 130, y + 4))
    b = Art(WIDTH, HEIGHT, wob=0)
    head(b, x, y - 28, 78, HERO, look=(-0.7, 0.35), deg=-4, ol=8)
    face = (b.a > 0) & inside
    a.col[face], a.a[face] = b.col[face], 1.0
    a.lines(ell(x, y + 4, 74, 74, 60, 8, 172), 7)
    for side, deg in ((-1, 12), (1, -12)):
        paw(a, x + side * 50, y + 52, 0.55, deg, 9)
    cue_ball(a, 84, 204, 24, 6.5)
    for m, cat in letters(a, text, 128 if is_mixed(text) else 116, 76, 650, 226):
        a.flat(a.grow(m, 7), INK)
        a.flat(a.grow(m, 1.5), FUR if cat else CHALK)
    return a


def table(text):
    """B. 간판이 곧 당구대다."""
    a = Art(WIDTH, HEIGHT, seed=902, wob=0.6)
    a.put(a.shape(rect(12, 34, 888, 264, 44)), WOOD, 9)
    a.flat(a.shape(rect(22, 42, 878, 254, 36)), WOOD_L)
    a.flat(a.shape(rect(30, 50, 870, 248, 32)), WOOD)
    a.put(a.shape(rect(46, 66, 854, 232, 14)), CLOTH_N, 7)
    a.flat(a.shape(rect(62, 82, 838, 216, 4)), CLOTH)
    for x in (58, 450, 842):
        for y in (74, 224):
            if (x, y) != (842, 74):
                hole(a, x, y, 24, 6)
    x, y = 806, 110
    hole(a, x, y, 60, 7)
    head(a, x, y - 8, 66, HERO, look=(-0.8, 0.7), deg=6, ol=8)
    for side, deg in ((-1, 14), (1, -14)):
        paw(a, x + side * 42, y + 60, 0.46, deg, 9)
    cue_ball(a, 690, 192, 19, 6)
    for m, cat in letters(a, text, 100, 90, 660, 208):
        a.flat(a.grow(m, 8), INK)
        a.flat(a.grow(m, 1.5), FUR if cat else "#fffdf4")
    return a


def loose(text):
    """C. 글자만. 어떤 바탕에도 놓인다."""
    a = Art(WIDTH, HEIGHT, seed=903, wob=0.6)
    drawn = letters(a, text, 40, 62, 790, 246)
    whole = drawn[0][0]
    for m, _ in drawn[1:]:
        whole = whole | m
    star_ball(a, 836, 200, 40, 9)
    a.flat(a.grow(whole, 19), INK)
    a.flat(a.grow(whole, 13), CHALK)
    a.flat(a.grow(whole, 6), INK)
    for m, cat in drawn:
        a.flat(a.grow(m, 1), FUR if cat else CLOTH)
    return a


KINDS = {"A": board, "B": table, "C": loose}


def bake(text, kind=None):
    return KINDS[kind or CHOSEN](text).render(1)


def entries():
    """게임에 드는 로고 둘. text 는 구운 이름이라, GameName.cs 만 고치고 다시 굽지 않으면 시험이 깨진다."""
    for code, text in zip(("Ko", "En"), game_names()):
        yield {"name": "SPR_Logo_" + code, "group": "Logo", "pivot": [0.5, 0.5], "ppu": 300, "text": text, "draw": lambda t=text: bake(t)}


SPRITES = list(entries())


def main():
    folder = os.path.join(HERE, "logo")
    os.makedirs(folder, exist_ok=True)
    for code, text in zip(("Ko", "En"), game_names()):
        for kind in KINDS if len(sys.argv) < 2 else sys.argv[1:]:
            bake(text, kind).save(os.path.join(folder, f"Logo_Now_{code}_{kind}.png"), compress_level=9)


if __name__ == "__main__":
    main()
