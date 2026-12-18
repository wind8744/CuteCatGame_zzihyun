"""뒷모습 달리기 시안: 고양이마다 왼발·오른발 두 장면을 코드로 그린다 (최종 에셋이 아니다).

python draw_back.py  →  이 폴더의 SPR_Back_<고양이>_Run_<L|R>.png (256², 발 피벗, 여백 4: 지금 자세 그림과 같은 규격)
색은 지금 걷기 그림에서 재고, 머리 너비(109 px)와 선 굵기(3.8 px, art_kit 과 같다)도 그 그림에 맞췄다.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.dirname(HERE)))
from art_kit import Art, curve, ell  # noqa: E402

INK = "#181314"
OL = 3.8
PINK = "#fcc6c6"
WHITE = "#fafdfa"

CATS = {
    "HeroCheeseTabby": dict(fur="#fdeed6", ear="#fdeed6", mark="#fdb682", line="#e79a6a", whisker=INK, tail="bands", size=1.0),
    "Nabi": dict(fur=WHITE, ear=WHITE, mark="#fdb072", dark="#7a6e70", line="#5d5254", whisker=INK, tail="calico", size=1.14),
}


def foot_up(g, c, x, y, deg):
    """뒤로 찬 발: 발바닥이 이쪽을 보고 발가락이 아래로 간다."""
    g.push(x, y, deg)
    g.put(g.shape(curve([(-13, -10), (0, -17), (13, -10), (15.5, 4), (9, 14), (0, 16), (-9, 14), (-15.5, 4)], True)), WHITE, OL, INK)
    g.flat(g.shape(curve([(-7.5, -3), (0, -9), (7.5, -3), (5, 2.5), (0, 1), (-5, 2.5)], True)), PINK)
    for bx, by in ((-9, 5.5), (-3.2, 9.3), (3.2, 9.3), (9, 5.5)):
        g.flat(g.shape(ell(bx, by, 2.5, 3.0)), PINK)
    g.pop()


def foot_down(g, c, x, y):
    """딛는 발: 뒤꿈치 쪽만 보인다."""
    g.put(g.shape(curve([(x - 12, y - 12), (x, y - 18), (x + 12, y - 12), (x + 13, y - 2), (x + 7, y + 3), (x - 7, y + 3), (x - 13, y - 2)], True)),
          WHITE, OL, INK)


def tail(g, c, up):
    """엉덩이에서 나와 옆으로 휘어 오르는 통통한 꼬리. 장면마다 조금 흔들린다."""
    dx = 5 if up else -2
    mid = curve([(130, 211), (146, 214), (168 + dx * .5, 208), (185 + dx, 192), (190 + dx * 1.5, 172)])
    n = len(mid)
    m = None
    for i, (x, y) in enumerate(mid):
        t = i / (n - 1)
        r = 5 + 9 * min(1, t * 1.7)
        e = g.shape(ell(x, y, r, r, 28))
        m = e if m is None else m | e
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    # 뿌리 끝의 동그란 선을 지워 엉덩이와 이어지게
    g.flat(g.shape(ell(126, 211, 5.5, 3.2)), c["fur"])

    def band(t0, t1, col):
        pts = [mid[min(n - 1, int(t * (n - 1)))] for t in (t0 + (t1 - t0) * k / 12 for k in range(13))]
        # 띠의 끝이 꼬리를 가로지르도록 넓은 다각형으로
        L, R = [], []
        for k, (x, y) in enumerate(pts):
            a = pts[max(k - 1, 0)]
            b = pts[min(k + 1, 12)]
            vx, vy = b[0] - a[0], b[1] - a[1]
            q = (vx * vx + vy * vy) ** .5 or 1
            L.append((x - vy / q * 19, y + vx / q * 19))
            R.append((x + vy / q * 19, y - vx / q * 19))
        g.flat(g.shape(L + R[::-1]), col, clip=inner)

    if c["tail"] == "bands":
        band(.30, .45, c["mark"])
        band(.60, .76, c["mark"])
        x, y = mid[-1]
        g.flat(g.shape(ell(x, y - 5, 18, 13)), c["mark"], clip=inner)
    else:
        band(.22, .42, c["dark"])
        band(.42, .99, c["mark"])
        x, y = mid[-1]
        g.flat(g.shape(ell(x, y - 5, 18, 14)), c["dark"], clip=inner)


def body(g, c, s):
    """몸통과 엉덩이. s = -1 이면 왼발을 찬 장면."""
    m = g.shape(curve([(106, 186), (128, 180), (150, 186), (160, 208), (159, 227), (146, 238), (128, 240), (110, 238), (97, 227), (96, 208)], True))
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    if c["tail"] == "bands":
        for side in (-1, 1):
            for y, w in ((209, 19), (220, 16)):
                g.flat(g.shape(curve([(128 + side * 36, y - 5), (128 + side * (36 - w), y - 1), (128 + side * (36 - w), y + 1.5), (128 + side * 36, y + 4)], True)), c["mark"], clip=inner)
    else:
        g.flat(g.shape(ell(150, 232, 19, 13)), c["mark"], clip=inner)
        g.flat(g.shape(ell(102, 212, 17, 12)), c["dark"], clip=inner)


def head(g, c, s):
    g.push(128 - s * 1.5, 158, s * 3.5)
    # 수염은 뺨 뒤에서 나온다
    for side in (-1, 1):
        for y, dy in ((12, -2), (20, 3)):
            g.lines(curve([(side * 48, y), (side * 58, y + dy * .4), (side * 67, y + dy)]), 1.8, c["whisker"])
    ears = {}
    for side in (-1, 1):
        pts = curve([(side * 49, -14), (side * 49, -36), (side * 42, -60), (side * 36, -62), (side * 22, -48), (side * 8, -34)]) + [(0, 0)]
        ears[side] = g.shape(pts, r=2.5)
    skull = g.shape(curve([(0, -40), (30, -35), (50, -14), (54, 8), (46, 28), (24, 41), (0, 44), (-24, 41), (-46, 28), (-54, 8), (-50, -14), (-30, -35)], True))
    m = skull | ears[-1] | ears[1]
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    if c["tail"] == "bands":
        # 정수리에서 내려오는 줄무늬 셋: 앞모습의 이마 무늬가 뒤로 이어진 것
        g.flat(g.shape(curve([(-9, -46), (9, -46), (9, -20), (3, 6), (0, 11), (-3, 6), (-9, -20)], True)), c["mark"], clip=inner)
        for side in (-1, 1):
            g.flat(g.shape(curve([(side * 17, -46), (side * 30, -38), (side * 28, -18), (side * 21, -3), (side * 18, -3), (side * 18, -20)], True)), c["mark"], clip=inner)
            for y in (4, 17):
                g.flat(g.shape(curve([(side * 60, y - 5), (side * 36, y), (side * 35, y + 2), (side * 60, y + 5)], True)), c["mark"], clip=inner)
    else:
        g.flat(g.shape(curve([(8, -70), (60, -70), (64, 2), (50, 9), (32, 3), (15, -12), (8, -32)], True)), c["mark"], clip=inner)
        g.flat(g.shape(curve([(-14, -70), (-60, -70), (-64, -6), (-50, 0), (-34, -6), (-19, -20), (-13, -36)], True)), c["dark"], clip=inner)
    # 귀 뿌리의 접힌 선
    for side in (-1, 1):
        g.lines(curve([(side * 46, -17), (side * 36, -24), (side * 20, -33)]), 1.8, c["line"], clip=inner)
    g.pop()


def draw(cat, step):
    """step 'L' = 왼발을 뒤로 찬 장면, 'R' = 오른발."""
    c = CATS[cat]
    s = -1 if step == "L" else 1
    g = Art(256, 256, seed=5, wob=0.5)
    k = c["size"]
    g.push(128 - 128 * k, 249 - 249 * k, 0, k)
    # 앞발: 찬 발의 반대쪽이 앞으로 뻗어 뺨 아래로 보인다
    g.put(g.shape(curve([(128 - s * 24, 192), (128 - s * 46, 186), (128 - s * 58, 192), (128 - s * 58, 203), (128 - s * 46, 208), (128 - s * 26, 212)], True)), WHITE, OL, INK)
    foot_down(g, c, 128 - s * 17, 242)
    # 찬 다리의 허벅지
    g.put(g.shape(ell(128 + s * 22, 222, 17, 17)), c["fur"], OL, INK)
    body(g, c, s)
    head(g, c, s)
    tail(g, c, step == "R")
    foot_up(g, c, 128 + s * 23, 234, -s * 16)
    g.pop()
    return g.render()


if __name__ == "__main__":
    for cat in CATS:
        for step in "LR":
            draw(cat, step).save(os.path.join(HERE, f"SPR_Back_{cat}_Run_{step}.png"))
    # 지금 그림(서기, 걷기)과 뒷모습 두 장면을 같은 배율로 붙인 검토용 한 장
    from PIL import Image
    src = os.path.join(HERE, "..", "..", "..", "..", "..", "Shared", "com.catgames.cats", "Runtime", "Art")
    sheet = Image.new("RGB", (2048, 944), "#aaa7b1")
    for row, (now, back) in enumerate((("Hero/SPR_CatHero_CheeseTabby", "HeroCheeseTabby"), ("Nabi/SPR_CatNabi", "Nabi"))):
        files = [os.path.join(src, f"{now}_{p}.png") for p in ("Stand", "Walk")] + [os.path.join(HERE, f"SPR_Back_{back}_Run_{p}.png") for p in "LR"]
        for col, f in enumerate(files):
            im = Image.open(f).convert("RGBA").resize((512, 512), Image.LANCZOS).crop((0, 40, 512, 512))
            sheet.paste(im, (col * 512, row * 472), im)
    sheet.save(os.path.join(HERE, "Sheet_SameCat.png"))
