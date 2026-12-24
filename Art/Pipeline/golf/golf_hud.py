"""화면 위의 그림. 3 px = 1 pt (1170 × 2532 화면의 1 px).

누를 수 있는 것은 두께가 있는 둥근 단추뿐이다. 읽기만 하는 것에는 두께도 동그란 바탕도 없다.
"""
from golf_kit import INK, Art, curve, ell, rect, sprite  # makja 의 길도 여기서 열린다

from art_ui import CREAM, CREAM_D, round_button

FUR, MARK = "#ffe0bd", "#ff8f52"  # 치즈 고양이의 손목: 작게 보여도 줄이 갈리게 로고보다 차이를 키운다
ACCENT, ACCENT_D = "#a5d8a7", "#7db585"
DISC, DEEP = 64, 10


def button(icon, face=CREAM, edge=CREAM_D):
    def deco(pressed):
        def make():
            a = Art(150, 158, seed=721, wob=0.4)
            cy = round_button(a, 75, 72, DISC, edge if pressed else face, edge, pressed, DEEP)
            icon(a, 75, cy)
            return a
        return make
    return deco


def icon_restart(a, x, y):
    """처음으로 되돌아가는 화살."""
    a.lines(ell(x, y + 4, 25, 25, 40, -84, 190), 11)
    a.flat(a.shape([(x - 24, y - 21), (x + 5, y - 39), (x + 5, y - 3)], r=2), INK)


def icon_pause(a, x, y):
    for s in (-17, 17):
        a.flat(a.shape(rect(x + s - 8, y - 25, x + s + 8, y + 25, 6)), INK)


def icon_next(a, x, y):
    a.lines([(x - 24, y), (x + 12, y)], 13)
    a.flat(a.shape([(x + 2, y - 27), (x + 34, y), (x + 2, y + 27)], r=3), INK)


for _name, _icon, _colors in (("Restart", icon_restart, ()), ("Pause", icon_pause, ()), ("Next", icon_next, (ACCENT, ACCENT_D))):
    for _state in ("Normal", "Pressed"):
        sprite(f"SPR_{_name}Button_{_state}", "UI")(button(_icon, *_colors)(_state == "Pressed"))


# ---------- 읽기만 하는 것 ----------

@sprite("SPR_Hud_Plate", "UI", border=(38, 38, 38, 38))
def plate():
    """홀 이름과 숫자의 바탕: 두께 없는 크림색 띠."""
    a = Art(92, 84, wob=0)
    a.put(a.shape(rect(5, 5, 87, 79, 34)), CREAM, 4.6)
    return a


@sprite("SPR_Hud_HoleBadge", "UI")
def badge():
    """홀 번호의 바탕 (숫자는 화면이 얹는다)."""
    a = Art(108, 108, seed=724, wob=0.4)
    a.put(a.shape(ell(54, 54, 49)), "#8fb4a0", 5)
    a.put(a.shape(ell(54, 54, 40.5)), CREAM, 3.4)
    return a


@sprite("SPR_Hud_Strokes", "UI", note="지금까지 톡 친 수. 숫자의 왼쪽")
def strokes():
    """타수: 줄무늬 앞발이 공을 톡 친다."""
    a = Art(108, 90, seed=725, wob=0.4)
    a.push(34, 46, -10)
    wrist = a.put(a.shape(rect(-29, -16, 12, 18, 10)), FUR, 5)
    a.flat(a.shape(rect(-26, -30, -20.5, 30), rect(-16.5, -30, -11, 30)), MARK, clip=a.grow(wrist, -2.2))
    a.put(a.shape(ell(10, 1, 20, 23), ell(22, -14, 11, 10), ell(29, 1, 11, 10), ell(22, 16, 11, 10), r=1.5), "#ffffff", 5)
    for y in (-6.5, 8):
        a.lines([(17, y), (28, y)], 4)
    a.pop()
    a.put(a.shape(ell(86, 38, 17)), "#ffd23f", 5)
    for y, x0, x1 in ((68, 78, 100), (80, 68, 88)):
        a.lines([(x0, y), (x1, y - 3)], 5)
    return a


@sprite("SPR_Hud_Par", "UI", note="파. 숫자의 왼쪽")
def par():
    """파: 컵에 꽂힌 깃발."""
    a = Art(90, 90, seed=726, wob=0.4)
    a.put(a.shape(ell(38, 74, 28, 9)), "#5a4a56", 5)
    a.lines([(38, 74), (38, 12)], 7)
    a.put(a.shape(curve([(39, 12), (58, 16), (80, 12)]) + curve([(74, 27), (80, 44), (58, 47), (39, 42)]), r=1), "#3f9fd0", 5)
    return a
