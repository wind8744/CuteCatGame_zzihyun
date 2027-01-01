"""앞발과 꼬리: 털마다 뻗은 앞다리 (Leg), 뿌리가 열린 앞다리 (Reach), 흰 공을 미는 앞다리 (Push), 젤리가 보이는 발바닥 (Palm), 몸 뒤에서 올라오는 꼬리 (Tail).

앞다리는 오른쪽으로 뻗고 발끝이 오른쪽 끝이다. 가운데의 팔만 늘어나니 무늬는 늘지 않는 발목에만 있다.
열린 뿌리에는 먹선이 없다: 고개 밑에서 나오거나, 몸의 털에 이어지거나, 같은 앞다리의 위에 이어 놓는다.
Push 는 위에서 본 발등이다. 공통 자세 그림의 뻗은 앞다리와 굵기와 선이 같다. 짙은 털의 색은 그 그림에서 재었다.
"""
from pool_pen import INK, Pen, circle, mix, rgb, smooth

JELLY = rgb("ff9fa8")

# 이름: 털, 무늬, 발(양말), 꼬리 끝
FURS = {
    "Cheese": ("ffd9ae", "ff9f68", "ffffff", "ffffff"),
    "Grey": ("b9bac2", "7d7d8a", "ffffff", "ffffff"),
    "Tuxedo": ("2c2830", "2c2830", "ffffff", "ffffff"),
    "Mochi": ("fbfcf0", "fbfcf0", "fbfcf0", "fbfcf0"),
    "Nabi": ("fffef6", "ffab69", "fffef6", "ffab69"),
    "Kkami": ("201e27", "201e27", "201e27", "201e27"),
}


def pads(pen, x, y, size, turn):
    """발바닥의 젤리: 큰 것 하나와 발가락 넷. turn 이 참이면 발가락이 오른쪽이다."""
    def at(u, v):
        return (x + v * size, y - u * size) if turn else (x + u * size, y + v * size)

    def oval(u, v, ru, rv):
        cx, cy = at(u, v)
        return circle(cx, cy, (rv if turn else ru) * size, (ru if turn else rv) * size)

    pen.flat(JELLY, oval(-0.13, -0.17, 0.15, 0.13), oval(0.13, -0.17, 0.15, 0.13), oval(0, -0.08, 0.17, 0.15))
    pen.flat(JELLY, oval(-0.33, 0.08, 0.085, 0.11), oval(-0.125, 0.25, 0.09, 0.12), oval(0.125, 0.25, 0.09, 0.12), oval(0.33, 0.08, 0.085, 0.11))


# 당구대에서 앞다리의 1 은 0.26 이다: 먹선이 고양이 그림의 것 (0.0045) 과 같은 굵기가 된다
LINE = 0.0175


def opened(pen):
    """왼쪽 끝을 터서 뿌리에 먹선이 없게 한다."""
    return pen.mask([(0.02, -0.5), (1, -0.5), (1, 0.5), (0.02, 0.5)])


def leg(name, is_open=False):
    fur, mark, sock, _ = (rgb(c) for c in FURS[name])
    size, line = 256, LINE
    pen = Pen(size, size, size, 0.0, -0.5)
    arm = [("line", [(-0.1 if is_open else 0.13, 0), (0.80, 0)], 0.17)]
    foot = [circle(0.835, 0, 0.125, 0.15)] + [circle(x, y, 0.052, 0.046) for x, y in ((0.88, 0.112), (0.927, 0.04), (0.927, -0.04), (0.88, -0.112))]
    pen.inked(fur, line, *arm, *foot, clip=opened(pen) if is_open else None)
    inside = pen.mask(*arm, *foot)
    if mark != fur:
        pen.flat(mark, ("line", [(0.685, -0.2), (0.685, 0.2)], 0.035), clip=inside)
    pen.flat(sock, *foot)
    pads(pen, 0.85, 0.0, 0.27, True)
    return pen.done()


def push(name):
    """흰 공 뒤로 뻗은 앞다리. 발의 한가운데는 오른쪽 끝에서 0.1 이다."""
    fur, _, sock, _ = (rgb(c) for c in FURS[name])
    size = 256
    pen = Pen(size, size, size, 0.0, -0.5)
    arm = ("line", [(-0.1, 0), (0.88, 0)], 0.108)
    foot = circle(0.895, 0, 0.083, 0.080)
    pen.inked(fur, LINE, arm, foot, clip=opened(pen))
    pen.flat(sock, foot, ("line", [(0.80, 0), (0.88, 0)], 0.108))
    toe = INK if sum(sock[:3]) > 380 else mix(sock, (255, 255, 255, 255), 0.35)
    for y in (-0.027, 0.027):
        pen.flat(toe, ("line", [(0.935, y), (0.985, y * 1.15)], 0.011), clip=pen.mask(foot))
    return pen.done()


def palm(name):
    fur, _, sock, _ = (rgb(c) for c in FURS[name])
    pen = Pen(128, 128, 128, -0.5, -0.5)
    pen.inked(sock if sock != fur else fur, 0.055, circle(0, 0, 0.43))
    if sock != fur:
        pen.flat(fur, circle(0, -0.30, 0.43, 0.20), clip=pen.mask(circle(0, 0, 0.43)))
    pads(pen, 0, 0.0, 0.78, False)
    return pen.done()


def tail(name):
    """뿌리가 위의 한가운데(피벗)고, 아래로 뻗어 끝이 왼쪽으로 말린다. 화면이 위아래를 뒤집어 세운다."""
    fur, mark, _, tip = (rgb(c) for c in FURS[name])
    ppu = 1000
    pen = Pen(72, 128, ppu, -0.040, -0.116)
    line = smooth([(0.0, 0.0), (0.006, -0.035), (0.004, -0.068), (-0.010, -0.090), (-0.022, -0.088)])
    pen.inked(fur, 0.0045, ("line", line, 0.021))
    inside = pen.mask(("line", line, 0.021))
    count = len(line)
    pen.flat(tip, ("line", line[count * 3 // 4:], 0.03), clip=inside)
    if mark != fur:
        for share in (0.30, 0.50):
            k = round(count * share)
            pen.flat(rgb("6a5a5e") if name == "Nabi" else mark, ("line", line[k:k + 3], 0.03), clip=inside)
    return pen.done()


def entries():
    for name in FURS:
        yield {"name": "SPR_Paw_Leg" + name, "group": "Paws", "pivot": [0.5, 0.5], "ppu": 256, "border": [44, 0, 96, 0], "draw": lambda n=name: leg(n)}
        yield {"name": "SPR_Paw_Reach" + name, "group": "Paws", "pivot": [0.5, 0.5], "ppu": 256, "border": [4, 0, 96, 0], "draw": lambda n=name: leg(n, True)}
        yield {"name": "SPR_Paw_Push" + name, "group": "Paws", "pivot": [0.5, 0.5], "ppu": 256, "border": [44, 0, 64, 0], "draw": lambda n=name: push(n)}
        yield {"name": "SPR_Paw_Palm" + name, "group": "Paws", "pivot": [0.5, 0.5], "ppu": 128, "draw": lambda n=name: palm(n)}
        yield {"name": "SPR_Paw_Tail" + name, "group": "Paws", "pivot": [0.040 / 0.072, 0.116 / 0.128], "ppu": 1000, "draw": lambda n=name: tail(n)}


SPRITES = list(entries())
