"""뒷모습 달리기: 여섯 마리 × 왼발(L)·오른발(R) 12장과 정수리 자리 (RunBackCrown.json).

python run_back.py  →  이 폴더의 SPR_<고양이>_RunBack_<L|R>.png (256², 투명, 발 피벗, 아래 여백 4)
L 은 왼쪽 뒷발을 뒤로 뻗고 오른쪽 앞발을 내민 장면, R 은 그 반대다. 몸·꼬리·다리를 한 덩어리로 합쳐 바깥선을 한 번만
두르고 (겹친 선과 조각이 남지 않는다), 머리를 그 위에 얹는다. 무늬의 좌우는 장면이 바뀌어도 그대로다.
털 색은 서기 그림에서 잰 값이고, 머리 너비는 서기와 걷기 그림의 사이다. 같은 입력이면 같은 바이트.
"""
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
from art_kit import Art, curve, ell  # noqa: E402

INK = "#181314"
OL = 3.8
FLOOR = 248.6        # 발바닥 면의 아래 끝 (먹선까지 252)
PINK = "#fcc4c4"

# 모양 (게임 px). head = 머리 반너비·반높이, ear = 높이·너비·벌어짐, torso = 어깨·엉덩이 반너비와 머리 아래 길이,
# leg = 다리 굵기·발바닥 배율·뻗은 폭, tail = 굵기(뿌리, 끝)와 뻗는 폭·높이
HERO = dict(head=(56, 43), ear=(27, 1.0, 1.0), torso=(25, 32, 24), leg=(24, 1.14, 44), arm=(20, 66), tail=(7, 11.5, 68, 44))
SHAPES = {
    "Hero": HERO,
    "Nabi": dict(head=(64, 48), ear=(29, 1.08, 1.06), torso=(25, 30, 30), leg=(23, 1.16, 46), arm=(20, 74), tail=(7.5, 12, 100, 66)),
    "Mochi": dict(head=(65, 49), ear=(22, 1.0, 1.0), torso=(47, 60, 25), leg=(30, 1.22, 50), arm=(25, 76), tail=(13, 15, 96, 50)),
    "Kkami": dict(head=(50, 39), ear=(39, 1.06, 1.0), torso=(18, 23, 33), leg=(18, 1.02, 42), arm=(16, 60), tail=(5.5, 7, 82, 78)),
}
CATS = {
    "HeroCheeseTabby": dict(shape="Hero", fur="#fcdcb8", ear="#fbcda0", mark="#fc9a70", sock="#fcfcfc", pattern="tabby", line="#b9714f"),
    "HeroGreyTabby": dict(shape="Hero", fur="#b6b4bc", ear="#a2a0aa", mark="#74707c", sock="#fcfcfc", pattern="tabby", line="#55515d"),
    "HeroTuxedo": dict(shape="Hero", fur="#2c2830", ear="#3d3843", mark="#2c2830", sock="#fcfcfc", pattern="tuxedo", line="#77717f"),
    "Nabi": dict(shape="Nabi", fur="#fcfcf2", ear=None, mark="#fcaa6c", dark="#5c4f54", sock="#fcfcf2", pattern="calico", line=INK),
    "Mochi": dict(shape="Mochi", fur="#f9fcec", ear="#eeeedb", mark="#f9fcec", sock="#f9fcec", pattern="plain", line="#b9b5a4"),
    "Kkami": dict(shape="Kkami", fur="#201e27", ear="#39343f", mark="#201e27", sock="#201e27", pattern="black", line="#7d7688"),
}


def limb(g, pts, r0, r1, n=24):
    """굵기가 r0 에서 r1 로 바뀌는 팔다리·꼬리의 면."""
    p = curve(pts, n=n)
    m = None
    for i, (x, y) in enumerate(p):
        r = r0 + (r1 - r0) * i / (len(p) - 1)
        e = g.shape(ell(x, y, r, r, 32))
        m = e if m is None else m | e
    return m, p


def across(g, p, t0, t1, w=30):
    """곡선 p 를 가로지르는 띠 (꼬리 무늬)."""
    n = len(p) - 1
    idx = np.linspace(t0 * n, t1 * n, 9)
    left, right = [], []
    for k in idx:
        i = int(min(k, n - 1))
        f = k - i
        x = p[i][0] + (p[i + 1][0] - p[i][0]) * f
        y = p[i][1] + (p[i + 1][1] - p[i][1]) * f
        a, b = p[max(i - 2, 0)], p[min(i + 3, n)]
        vx, vy = b[0] - a[0], b[1] - a[1]
        q = (vx * vx + vy * vy) ** .5 or 1
        left.append((x - vy / q * w, y + vx / q * w))
        right.append((x + vy / q * w, y - vx / q * w))
    return g.shape(left + right[::-1])


def sole(g, c, x, y, deg, k):
    """뒤로 뻗은 발: 발바닥이 이쪽을 본다 (발가락이 아래)."""
    g.push(x, y, deg, k)
    g.put(g.shape(curve([(-13, -9), (0, -15), (13, -9), (15.5, 4), (9.5, 13.5), (0, 15.5), (-9.5, 13.5), (-15.5, 4)], True)), c["sock"], OL, INK)
    g.flat(g.shape(curve([(-7.5, -3), (0, -8.5), (7.5, -3), (5.2, 2.6), (0, 1), (-5.2, 2.6)], True)), PINK)
    for bx, by in ((-9.2, 5), (-3.3, 9), (3.3, 9), (9.2, 5)):
        g.flat(g.shape(ell(bx, by, 2.7, 3.1)), PINK)
    g.pop()


def draw(cat, step):
    c = CATS[cat]
    h = SHAPES[c["shape"]]
    s = -1 if step == "L" else 1          # 뒤로 뻗은 뒷발의 쪽
    g = Art(256, 256, seed=5, wob=0.35)
    hw, hh = h["head"]
    sh, ru, ln = h["torso"]
    lw, sk, lx = h["leg"]
    dark = c["pattern"] in ("tuxedo", "black")

    sy = FLOOR - 15.5 * sk                # 뻗은 발바닥의 가운데
    hip = sy - 35
    neck = hip - ln                       # 머리 아래 끝
    hx, hy = 128 - s * 3, neck - hh + 8   # 머리는 거의 제자리, 엉덩이가 뻗은 발 쪽으로 빠진다 (깃발이 덜 흔들린다)
    bx = 128 + s * 8
    ax, aw = h["arm"][1], h["arm"][0]
    tilt = -s * 4

    # 수염은 맨 뒤 (내민 앞발과 꼬리에 겹치지 않게)
    g.push(hx, hy, tilt)
    for side in (-1, 1):
        for y, dy in ((1, -4), (9, -1)):
            g.lines(curve([(side * (hw - 5), y), (side * (hw + 5), y + dy * .4), (side * (hw + (9 if side == s else 13)), y + dy)]), 1.7, INK)
    g.pop()

    # --- 몸 한 덩어리: 몸통 + 뻗은 다리 + 접어 든 다리 + 내민 앞발 + 꼬리
    torso = g.shape(curve([(128 - s * 3 - sh, neck - 8), (128 - s * 3 + sh, neck - 8), (bx + ru, hip - 2),
                           (bx + ru * .70, hip + 15), (bx, hip + 18), (bx - ru * .70, hip + 13), (bx - ru, hip - 4)], True))
    kick, _ = limb(g, [(bx + s * ru * .45, hip + 1), (128 + s * (lx * .86), hip + 17), (128 + s * lx, sy - 2)], lw * .74, lw * .52)
    px = bx - s * ru * .66
    tuck, _ = limb(g, [(px, hip), (px - s * 4, hip + 9), (px - s * 3, hip + 15)], lw * .62, lw * .5)
    arm, _ = limb(g, [(128 - s * sh * .6, neck + 4), (128 - s * (sh + ax) * .5, neck + 5), (128 - s * ax, neck - 4)], aw * .55, aw * .6)
    t0, t1, tx, ty = h["tail"]
    tail, tp = limb(g, [(bx, hip - 10), (bx + s * (ru + 4), hip - 5), (128 + s * (tx - 14), hip - 14),
                        (128 + s * (tx - 1), hip - 16 - ty * .34), (128 + s * (tx - 5), hip - 16 - ty * .70), (128 + s * (tx + 1), hip - 16 - ty)], t0, t1)
    m = torso | kick | tuck | arm | tail
    m = g._round(m, 2.6)                  # 만나는 구석을 둥글려 조각을 없앤다
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)

    # 무늬
    only_tail = inner & tail & ~torso
    if c["pattern"] == "tabby":
        for a, b in ((.24, .33), (.43, .52), (.62, .71)):
            g.flat(across(g, tp, a, b), c["mark"], clip=only_tail)
        for side in (-s,):  # 꼬리 쪽 옆구리에는 그리지 않는다 (꼬리 뿌리에서 조각으로 남는다)
            for dy, w in ((-14, 20), (-1, 19)):
                x = bx - s * (7 if dy < -10 else 2) + side * (ru + 2)
                g.flat(g.shape(curve([(x, hip + dy - 4), (x - side * w, hip + dy + .5), (x - side * w, hip + dy + 2), (x, hip + dy + 5)], True)),
                       c["mark"], clip=inner & torso & ~arm & (~tail | torso))
    elif c["pattern"] == "calico":
        g.flat(g.shape(ell(128 - 20, hip - 17, 16, 13)), c["dark"], clip=inner & torso)
        g.flat(g.shape(ell(bx + ru - 5, hip - 1, 19, 13)), c["mark"], clip=inner & (torso | tuck))
        g.flat(across(g, tp, .30, .46), c["dark"], clip=only_tail)
        g.flat(across(g, tp, .46, 1.0) | g.shape(ell(*tp[-1], t1 + 4)), c["mark"], clip=only_tail)
    if c["pattern"] in ("tabby", "tuxedo"):
        g.flat(across(g, tp, .80, 1.0) | g.shape(ell(tp[-1][0], tp[-1][1] - 3, t1 + 4)), c["sock"], clip=only_tail)
        g.flat(g.shape(ell(128 - s * (ax + 4), neck - 5, 15, 18)), c["sock"], clip=inner & arm)
        g.flat(g.shape(ell(px - s * 5, hip + 25, 22, 13)), c["sock"], clip=inner & tuck)
    body = inner

    # --- 뻗은 발바닥
    sole(g, c, 128 + s * lx, sy, -s * 16, sk)
    if c["pattern"] == "black":
        # 검은 털: 다리 위에 걸친 발바닥의 먹선만 밝은 선으로 바꾼다
        rim = g.shape(ell(128 + s * lx, sy, 15.5 * sk + 2.2, 15.2 * sk + 2.2)) & ~g.shape(ell(128 + s * lx, sy, 15.5 * sk - .2, 15.2 * sk - .2))
        g.flat(rim, c["line"], clip=body & kick & ~g.shape([(0, sy - 3), (256, sy - 3), (256, 256), (0, 256)]))

    # --- 머리
    g.push(hx, hy, tilt)
    eh, ew, es = h["ear"]
    ears = None
    for side in (-1, 1):
        o = hw * es
        pts = curve([(side * o * .90, -hh * .30), (side * o * .91, -hh * .80), (side * o * .80, -hh * .86 - eh), (side * o * .70, -hh * .90 - eh),
                     (side * o * (.70 - .33 * ew), -hh * .96 - eh * .42), (side * o * (.50 - .34 * ew), -hh * .86)]) + [(0, 0)]
        e = g.shape(pts, r=2.2)
        ears = e if ears is None else ears | e
    skull = g.shape(curve([(0, -hh), (hw * .55, -hh * .87), (hw * .92, -hh * .38), (hw, hh * .18), (hw * .85, hh * .64), (hw * .45, hh * .93),
                           (0, hh), (-hw * .45, hh * .93), (-hw * .85, hh * .64), (-hw, hh * .18), (-hw * .92, -hh * .38), (-hw * .55, -hh * .87)], True))
    m = skull | ears
    g.put(m, c["fur"], OL, INK)
    inner = g.grow(m, -OL * .4)
    if c["ear"]:
        # 귀 뒷면: 머리와 이어진 채 한 톤만 다르다 (선은 긋지 않는다)
        g.flat(ears & ~skull, c["ear"], clip=inner)
    if c["pattern"] == "tabby":
        g.flat(g.shape(curve([(-9, -hh - 6), (9, -hh - 6), (8.5, -hh * .45), (3, hh * .22), (0, hh * .34), (-3, hh * .22), (-8.5, -hh * .45)], True)), c["mark"], clip=inner & skull)
        for side in (-1, 1):
            g.flat(g.shape(curve([(side * 17, -hh - 4), (side * 29, -hh), (side * 28, -hh * .42), (side * 22, -hh * .02), (side * 19, -hh * .02), (side * 18, -hh * .5)], True)),
                   c["mark"], clip=inner & skull)
            for y in (6, 19):
                g.flat(g.shape(curve([(side * (hw + 5), y - 5), (side * (hw - 18), y), (side * (hw - 19), y + 2), (side * (hw + 5), y + 5)], True)), c["mark"], clip=inner)
    elif c["pattern"] == "calico":
        # 서기 그림은 화면 왼쪽이 주황, 오른쪽이 짙은 색이다. 뒤에서 보면 반대가 된다
        g.flat(g.shape(curve([(12, -hh * 2), (hw + 8, -hh * 2), (hw + 10, hh * .1), (hw * .74, hh * .26), (hw * .42, hh * .02), (hw * .22, -hh * .42), (10, -hh * .9)], True)),
               c["mark"], clip=inner)
        g.flat(g.shape(curve([(-15, -hh * 2), (-hw - 8, -hh * 2), (-hw - 10, -hh * .15), (-hw * .80, hh * .0), (-hw * .50, -hh * .12), (-hw * .32, -hh * .45), (-14, -hh * .9)], True)),
               c["dark"], clip=inner)
    if dark:
        # 털과 먹선이 같은 색이라 머리와 몸이 붙어 보인다: 몸 위를 지나는 턱선만 밝은 선으로 바꾼다
        g.flat(g.grow(m, 1.6) & ~g.grow(m, -.8), c["line"], clip=g.grow(body, -1.5))
    crown = g._tx([(0, -hh)])[0]
    g.pop()
    im = g.render()
    # 정수리: 그 세로줄에서 가장 위의 불투명한 픽셀 (깃발을 꽂을 자리)
    x = int(round(crown[0]))
    y = int(np.argmax(np.asarray(im)[:, x, 3] > 127))
    return im, dict(x=x, y=y)


if __name__ == "__main__":
    crowns = {}
    for cat in CATS:
        for step in "LR":
            im, crown = draw(cat, step)
            name = f"SPR_{cat}_RunBack_{step}"
            im.save(os.path.join(HERE, name + ".png"))
            x0, y0, x1, y1 = im.getbbox()
            print(name, "상자", (x0, y0, x1, y1), "정수리", crown)
            crowns[name] = crown
    with open(os.path.join(HERE, "RunBackCrown.json"), "w", encoding="utf-8") as f:
        json.dump(dict(_note="깃발을 꽂을 정수리. 256x256 그림의 왼쪽 위가 (0, 0), px. 피벗은 (128, 252)", crowns=crowns), f, ensure_ascii=False, indent=2)
        f.write("\n")
