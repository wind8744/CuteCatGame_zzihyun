"""앱 아이콘: 구멍에서 올려다보는 얼굴 (M1 의 취향 결정). 1024², 투명 없음, 글자 없음. 모서리는 iOS 가 깎으니 네모 그대로 둔다.

  python pool_icon.py    시안 셋을 icon/ 에 굽는다. 게임에 드는 것은 CHOSEN 이고 pool_build.py 가 App 폴더에 넣는다

A 한가운데 구멍: 초록 천의 구멍 하나를 얼굴이 가득 채운다.   B 모서리 구멍: 당구대의 모서리에서 내다보고 큰 흰 공과 줄무늬 공이 다가온다 (고름: 작아도 고양이와 당구가 함께 읽힌다).
C 얼굴만 크게: 구멍의 테가 화면의 가장자리다.
"""
import os

from pool_kit import CLOTH, HERE, HERO, HOLE, LEATHER, WOOD, WOOD_L, Art, cue_ball, ell, head, paw, rect

CHOSEN = "B"
YELLOW = (0xFF, 0xC8, 0x3D)
CREAM = (0xFF, 0xFD, 0xF4)
SHINE = (0xFF, 0xF1, 0xC4)
SIZE = 1024


def ground(seed):
    a = Art(SIZE, SIZE, seed=seed, wob=0.0)
    a.flat(a.shape(rect(-30, -30, SIZE + 30, SIZE + 30)), CLOTH)
    return a


def ringed(a, x, y, r, ol):
    """가죽 테와 검은 구멍."""
    a.put(a.shape(ell(x, y, r * 1.17)), LEATHER, ol)
    a.flat(a.shape(ell(x, y, r)), HOLE)


def peek(a, x, y, r, s, look, deg=0.0, ol=20):
    """구멍 속의 얼굴. 귀는 구멍 밖으로 솟고 턱은 구멍의 앞 테에 가린다."""
    face = Art(SIZE, SIZE, wob=0.0)
    head(face, x, y, s, HERO, look=look, deg=deg, ol=ol)
    inside = (face.a > 0) & a.shape(ell(x, y + r * 0.02, r), rect(-40, -40, SIZE + 40, y))
    a.col[inside], a.a[inside] = face.col[inside], 1.0


def icon_a():
    a = ground(911)
    ringed(a, 512, 560, 392, 20)
    peek(a, 512, 500, 392, 300, (0.0, -0.95))
    for side in (-1, 1):
        paw(a, 512 + side * 232, 850, 2.25, side * -14, 21, reach=0)
    return a


def ball(a, x, y, r, color, ol):
    """줄무늬 공 하나: 흰 공과 함께 있으면 당구다."""
    a.put(a.shape(ell(x, y, r)), color, ol)
    band = a.shape(ell(x, y, r)) & a.shape(rect(x - r, y - r * 0.36, x + r, y + r * 0.36))
    a.flat(band, CREAM)
    a.flat(a.shape(ell(x - r * 0.34, y - r * 0.62, r * 0.2, r * 0.13)), SHINE)


def icon_b():
    a = ground(912)
    a.put(a.shape(rect(-80, -80, 132, SIZE + 80)), WOOD, 24)
    a.put(a.shape(rect(-80, SIZE - 132, SIZE + 80, SIZE + 80)), WOOD, 24)
    a.flat(a.shape(rect(-80, -80, 120, SIZE - 120), rect(-80, SIZE - 120, SIZE + 80, SIZE + 80)), WOOD)
    a.flat(a.shape(rect(70, -80, 102, SIZE - 102), rect(102, SIZE - 102, SIZE + 80, SIZE - 70)), WOOD_L)
    ringed(a, 420, 640, 330, 24)
    peek(a, 420, 585, 330, 268, (0.8, -0.8), 4, 24)
    for side in (-1, 1):
        paw(a, 420 + side * 196, 884, 2.0, side * -14, 24)
    ball(a, 530, 116, 96, YELLOW, 22)
    cue_ball(a, 860, 250, 146, 24)
    return a


def icon_c():
    a = Art(SIZE, SIZE, seed=913, wob=0.0)
    a.flat(a.shape(rect(-30, -30, SIZE + 30, SIZE + 30)), CLOTH)
    a.put(a.shape(ell(512, 540, 560)), LEATHER, 20)
    a.flat(a.shape(ell(512, 540, 476)), HOLE)
    peek(a, 512, 500, 476, 356, (0.0, -0.95), 0, 22)
    for side in (-1, 1):
        paw(a, 512 + side * 268, 900, 2.5, side * -14, 22)
    return a


ICONS = {"A": icon_a, "B": icon_b, "C": icon_c}


def bake(kind=None):
    return ICONS[kind or CHOSEN]().render(1).convert("RGB")


SPRITES = [{"name": "SPR_App_Icon", "group": "App", "pivot": [0.5, 0.5], "ppu": 100, "draw": bake}]


def main():
    folder = os.path.join(HERE, "icon")
    os.makedirs(folder, exist_ok=True)
    for kind in ICONS:
        bake(kind).save(os.path.join(folder, f"Icon_{kind}.png"), compress_level=9)


if __name__ == "__main__":
    main()
