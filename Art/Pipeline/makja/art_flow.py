"""첫 실행, 대진표, 엔딩, 엔딩 뒤의 그림: 연습의 손가락, 잠긴 소품의 자물쇠, 이긴 판의 도장, 해 본 날의 발자국, 순한 맛의 우유병, 우승 상품의 리본, 걸어갈 자리, 왕관, 초시계, 되감기."""
from art_alley import CREAM, paw
from art_kit import Art, INK, curve, ell, rect, sprite
from art_props import CORAL, CORAL_D, CORAL_L, GOLD
from art_ui import GREY

SKIN, SKIN_D = "#ffe3cf", "#f0bfa6"
MILK, GLASS = "#ffffff", "#d8ecf2"


@sprite("SPR_Hand_Point", "UI", pivot=(76 / 190, 1 - 12 / 230))
def hand():
    """누르는 손가락. 피벗이 손가락 끝이다 (사람은 손발만 나온다, CLAUDE.md §6)."""
    a = Art(190, 230, seed=301, wob=0.5)
    sleeve = a.put(a.shape(rect(52, 184, 166, 224, 12)), CORAL)
    a.flat(a.shape(rect(40, 206, 180, 230)), CORAL_D, clip=a.grow(sleeve, -2))
    a.put(a.shape(
        rect(55, 12, 97, 140, 21),                                     # 검지
        rect(92, 78, 128, 150, 18), rect(122, 88, 156, 156, 17),       # 접은 손가락
        curve([(60, 120), (34, 98), (18, 108), (28, 138), (58, 172), (66, 196), (148, 196), (158, 160), (156, 118), (110, 100)], closed=True)), SKIN)
    a.lines([(97, 100), (97, 128)], 3.2, INK)
    a.lines([(126, 106), (126, 130)], 3.2, INK)
    a.flat(a.shape(rect(66, 20, 86, 40, 9)), "#fff5ee")
    a.lines(curve([(70, 178), (104, 186), (140, 178)]), 3, SKIN_D)
    return a


@sprite("SPR_Icon_Lock", "UI")
def lock():
    """아직 못 얻은 소품."""
    a = Art(96, 96, seed=302, wob=0.4)
    a.lines(curve([(30, 46), (30, 24), (48, 12), (66, 24), (66, 46)]), 17, INK)
    a.lines(curve([(30, 46), (30, 24), (48, 12), (66, 24), (66, 46)]), 8.5, GREY)
    body = a.put(a.shape(rect(16, 42, 80, 88, 12)), GOLD)
    a.flat(a.shape(rect(10, 76, 90, 96)), "#e2aa4c", clip=a.grow(body, -1.6))
    paw(a, 48, 62, 13, INK)
    return a


@sprite("SPR_Stamp_Won", "UI")
def stamp():
    """이긴 판에 찍는 발도장."""
    a = Art(120, 120, seed=303, wob=1.1)
    a.lines(ell(60, 60, 50), 7, CORAL_D, closed=True)
    a.lines(ell(60, 60, 40), 3, CORAL_D, closed=True)
    a.push(60, 60, -12)
    paw(a, 0, 4, 30, CORAL_D)
    a.pop()
    return a


@sprite("SPR_Icon_Gentle", "UI")
def gentle():
    """순한 맛으로 이긴 판: 우유병."""
    a = Art(72, 96, seed=304, wob=0.4)
    glass = a.put(a.shape(rect(24, 14, 48, 40, 5), curve([(24, 34), (10, 52), (10, 78), (20, 88), (52, 88), (62, 78), (62, 52), (48, 34)], closed=True)), GLASS)
    a.flat(a.shape(rect(0, 48, 72, 96)), MILK, clip=a.grow(glass, -2.4))
    a.put(a.shape(rect(20, 6, 52, 20, 5)), CORAL_L, 3)
    paw(a, 36, 66, 11, CORAL)
    return a


@sprite("SPR_Ribbon_Bow", "UI", pivot=(0.5, 0.5))
def bow():
    """우승 상품에 두른 리본의 매듭."""
    a = Art(200, 150, seed=305, wob=0.6)
    for s in (-1, 1):
        a.put(a.shape([(100, 70), (100 + s * 30, 138), (100 + s * 52, 122), (100 + s * 66, 134), (100 + s * 34, 72)], r=3), CORAL_D)
    for s in (-1, 1):
        loop = a.put(a.shape(curve([(100, 66), (100 + s * 44, 20), (100 + s * 88, 24), (100 + s * 90, 74), (100 + s * 50, 92)], closed=True)), CORAL)
        a.flat(a.shape(ell(100 + s * 62, 56, 15, 18)), CORAL_D, clip=loop)
    a.put(a.shape(rect(80, 46, 120, 88, 14)), CORAL_L)
    return a


@sprite("SPR_GoalMark_Idle", "Fx")
def goal():
    """연습에서 걸어갈 자리: 바닥의 발바닥 과녁."""
    a = Art(180, 150, seed=306, wob=0.8)
    a.lines(ell(90, 75, 78, 62), 13, INK, closed=True)
    a.lines(ell(90, 75, 78, 62), 7, GOLD, closed=True)
    paw(a, 90, 78, 32, CREAM, 0.85, put=4)
    return a


@sprite("SPR_Focus_Ring", "UI", border=(44, 44, 44, 44))
def focus():
    """키보드로 고른 단추를 두르는 테. 가운데는 비었다."""
    a = Art(108, 108, wob=0)
    edge = rect(10, 10, 98, 98, 30)
    a.lines(edge, 14, INK, closed=True)
    a.lines(edge, 7, GOLD, closed=True)
    return a


@sprite("SPR_Icon_Crown", "UI")
def crown():
    """매운맛 리그를 다 이긴 고양이의 왕관. 가운데 구슬은 고추다."""
    a = Art(150, 110, seed=307, wob=0.5)
    band = a.put(a.shape([(22, 92), (10, 30), (44, 54), (75, 12), (106, 54), (140, 30), (128, 92)], r=4), GOLD)
    a.flat(a.shape(rect(0, 76, 150, 110)), "#e2aa4c", clip=a.grow(band, -1.6))
    for x, y, r in ((10, 28, 8), (75, 12, 9), (140, 28, 8)):
        a.put(a.shape(ell(x if 10 < x < 140 else (14 if x == 10 else 136), y, r)), CREAM, 3)
    a.put(a.shape(curve([(66, 50), (84, 50), (82, 66), (70, 76), (72, 62)], closed=True)), CORAL_D, 3)
    a.lines([(76, 50), (80, 43)], 3.4, "#5f9a56")
    return a


@sprite("SPR_Stamp_Tried", "UI")
def tried():
    """해 봤지만 아직 못 이긴 날: 테 없는 발자국."""
    a = Art(120, 120, seed=308, wob=0.9)
    a.push(60, 60, 14)
    paw(a, 0, 4, 34, "#c9b5aa")
    a.pop()
    return a


@sprite("SPR_Icon_Clock", "UI")
def clock():
    """코스 기록: 초시계."""
    a = Art(100, 110, seed=309, wob=0.4)
    a.put(a.shape(rect(42, 6, 58, 24, 4)), GREY, 3)
    a.put(a.shape(rect(34, 4, 66, 14, 5)), CORAL, 3)
    a.put(a.shape(ell(50, 62, 40)), CORAL_L)
    a.put(a.shape(ell(50, 62, 29)), CREAM, 3)
    a.lines([(50, 62), (50, 42)], 5, INK)
    a.lines([(50, 62), (64, 68)], 5, INK)
    return a


@sprite("SPR_Icon_Replay", "UI")
def replay():
    """다시 보기: 되감기의 세모 둘. 어두운 띠 위에 선다."""
    a = Art(110, 80, seed=310, wob=0.4)
    for x in (8, 52):
        a.put(a.shape([(x, 40), (x + 46, 10), (x + 46, 70)], r=5), GOLD, 3)
    return a
