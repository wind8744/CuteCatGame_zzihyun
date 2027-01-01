"""공: 파스텔 아홉 색에 저마다 작은 무늬 하나, 그리고 흰 공. 숫자는 쓰지 않는다. 지름이 1 이다.

무늬는 색각이 다른 사람에게 공을 가르는 두 번째 표시라 모양이 서로 멀다. 흰 공만 무늬가 없고 먹선 밖에 흰 테가 있다.
"""
import math

from pool_pen import INK, WHITE, Pen, circle, rgb, smooth

SIZE = 128
LINE = 0.05


def star(x, y, far, near, count=5):
    return [(x + (far if i % 2 == 0 else near) * math.sin(math.pi * i / count), y + (far if i % 2 == 0 else near) * math.cos(math.pi * i / count)) for i in range(count * 2)]


def dots(pen, tone, clip):
    for i in range(6):
        pen.flat(tone, circle(0.25 * math.sin(math.pi * i / 3), 0.25 * math.cos(math.pi * i / 3), 0.075), clip=clip)
    pen.flat(tone, circle(0, 0, 0.075), clip=clip)


def stripes(pen, tone, clip):
    for x in (-0.24, 0.0, 0.24):
        pen.flat(tone, ("line", [(x - 0.2, -0.5), (x + 0.2, 0.5)], 0.095), clip=clip)


def one_star(pen, tone, clip):
    pen.flat(tone, star(0, -0.01, 0.32, 0.145), clip=clip)


def bone(pen, tone, clip):
    pen.flat(tone, ("line", [(-0.2, 0), (0.24, 0)], 0.06), clip=clip)
    pen.flat(tone, [(-0.17, 0), (-0.33, 0.15), (-0.33, -0.15)], circle(0.24, 0, 0.115), clip=clip)
    for x, tall in ((-0.07, 0.13), (0.06, 0.17)):
        pen.flat(tone, ("line", [(x, -tall), (x, tall)], 0.055), clip=clip)


def waves(pen, tone, clip):
    for y in (-0.21, 0.0, 0.21):
        pen.flat(tone, ("line", smooth([(-0.5 + i * 0.125, y + (0.055 if i % 2 else -0.055)) for i in range(9)]), 0.07), clip=clip)


def checks(pen, tone, clip):
    for i in range(-2, 2):
        for k in range(-2, 2):
            if (i + k) % 2 == 0:
                pen.flat(tone, [(i * 0.23, k * 0.23), ((i + 1) * 0.23, k * 0.23), ((i + 1) * 0.23, (k + 1) * 0.23), (i * 0.23, (k + 1) * 0.23)], clip=clip)


def ring(pen, tone, clip):
    pen.flat(tone, ("line", circle(0, 0, 0.24), 0.10), clip=clip)


def moon(pen, tone, clip, base):
    pen.flat(tone, circle(-0.02, 0, 0.27), clip=clip)
    pen.flat(base, circle(0.11, 0.06, 0.225), clip=clip)


def heart(pen, tone, clip):
    pen.flat(tone, circle(-0.115, 0.085, 0.145), circle(0.115, 0.085, 0.145), [(-0.245, 0.03), (0.245, 0.03), (0, -0.29)], clip=clip)


# 이름, 바탕, 무늬의 색, 무늬. 순서가 곧 공의 번호다.
BALLS = [
    ("Dots", "ffe27d", "d99a1c", dots),
    ("Stripes", "a9daf7", "4f93c4", stripes),
    ("Star", "ff9d94", "c4433f", one_star),
    ("Bone", "cdb2f0", "7a55b0", bone),
    ("Waves", "ffcda3", "d17a3a", waves),
    ("Checks", "b5ebc4", "3f9a66", checks),
    ("Ring", "d0a98a", "7c5238", ring),
    ("Moon", "c3c7d2", "5b6072", moon),
    ("Heart", "ffc3dc", "d65b93", heart),
]


def ball(base, tone, pattern):
    pen = Pen(SIZE, SIZE, SIZE, -0.5, -0.5)
    base, tone = rgb(base), rgb(tone)
    body = circle(0, 0, 0.488 - LINE)
    pen.inked(base, LINE, body)
    clip = pen.mask(circle(0, 0, 0.42))
    if pattern is moon:
        pattern(pen, tone, clip, base)
    else:
        pattern(pen, tone, clip)
    return pen.done()


def cue():
    pen = Pen(SIZE, SIZE, SIZE, -0.5, -0.5, WHITE)
    pen.flat(WHITE, circle(0, 0, 0.49))
    pen.flat(INK, circle(0, 0, 0.445))
    pen.flat(WHITE, circle(0, 0, 0.40))
    return pen.done()


def entry(name, draw):
    return {"name": "SPR_Ball_" + name, "group": "Balls", "pivot": [0.5, 0.5], "ppu": SIZE, "draw": draw}


SPRITES = [entry("Cue", cue)] + [entry(name, lambda b=base, t=tone, p=pattern: ball(b, t, p)) for name, base, tone, pattern in BALLS]
