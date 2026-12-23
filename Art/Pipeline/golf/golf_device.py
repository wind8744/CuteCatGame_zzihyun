"""장치 가운데 움직이거나 상태가 바뀌는 것: 상자, 캣닢, 나비와 까미의 표시, 물과 모래의 효과, 숨과 손질.

가만히 있는 장치(물, 모래, 비탈, 은박지, 볕)는 홀 그림에 굽는다 (golf_zones.py). 이름은 게임의 GolfArtBuilder.FillGimmickArt 가 찾는 것이다.
크기는 규칙과 같다: 상자의 규칙 자리가 그림의 가운데, 캣닢과 고리는 반지름 0.5 u 로 그려 규칙의 크기로 키운다.
"""
import math

import numpy as np

from golf_kit import CREAM, INK, Art, blob, curve, ell, fish_body, halo, mix, paw, rect, sprite, strokes

WHITE = "#ffffff"
KRAFT, KRAFT_D, KRAFT_L, KRAFT_IN = "#dcaa72", "#b98350", "#efc997", "#6b4a3a"
NABI, NABI_L = "#2f8c80", "#c9efe4"
KKAMI, KKAMI_L = "#3b3560", "#ffe27a"
NIP, NIP_D, NIP_L = "#5fae62", "#3f8a4c", "#a9dc98"


# ---------- 상자 ----------

def box(kind, bump=False, wheels=False, front_only=False):
    """위가 열린 종이 상자를 앞에서 조금 내려다본 모습. 들어가는 쪽은 발바닥, 나오는 쪽은 물고기 딱지다."""
    def make():
        a = Art(132, 140, seed=731, wob=0.5)
        cx, top, mid, low = 66, 40, 66, 113
        lift = -5 if bump else 0
        if wheels:
            for x in (33, 99):
                a.put(a.shape(ell(x, 117, 10)), "#5b5670", 3.4)
                a.flat(a.shape(ell(x, 117, 4)), "#d9d4e4")
        if not front_only:
            back = [(26, top), (106, top), (112, mid), (20, mid)]
            flap = -9 if bump else 0
            a.put(a.shape([(27, top + 1), (105, top + 1), (99, top - 17 + flap), (33, top - 17 + flap)], r=2), KRAFT_D)
            m = a.put(a.shape(back), KRAFT_IN)
            a.flat(a.shape([(26, top), (106, top), (108, top + 9), (24, top + 9)]), "#4b322b", clip=a.grow(m, -1.9))
            for s in (-1, 1):  # 양옆의 날개
                a.put(a.shape([(cx + s * 40, top), (cx + s * 46, mid), (cx + s * (60 if not bump else 63), mid - 12 + lift * 2), (cx + s * (54 if not bump else 58), top - 6 + lift * 2)], r=2), KRAFT_L)
        body = a.put(a.shape(rect(20, mid, 112, low, 3)), KRAFT)
        a.flat(a.shape(rect(16, mid - 4, 116, mid + 6)), KRAFT_L, clip=a.grow(body, -1.9))
        a.flat(a.shape(rect(60, mid, 72, low + 4)), mix(KRAFT_L, CREAM, 0.4), clip=a.grow(body, -1.9))
        a.put(a.shape(rect(43, 77, 89, 106, 6)), CREAM if kind == "In" else "#bfe3ea", 3)
        if kind == "In":
            paw(a, 66, 93, 12, KRAFT_D)
        else:
            fish_body(a, 65, 91.5, 13, "#3f86a8", "#eef8fa", ol=2.4)
        return a
    return make


_WHERE = "가운데를 상자의 규칙 자리에 둔다. 돌리지 않는다. 몸은 0.92 u"
for _kind in ("In", "Out"):
    for _tail, _wheels in (("", False), ("_Wheels", True)):
        _more = " (바퀴: 골프장 코스)" if _wheels else ""
        sprite(f"SPR_Box_{_kind}{_tail}", "Play", ppu=200, note=f"{'들어가는' if _kind == 'In' else '나오는'} 상자{_more}. {_WHERE}")(box(_kind, wheels=_wheels))
        sprite(f"SPR_Box_{_kind}{_tail}_Bump", "Play", ppu=200, note=f"드나들 때 들썩이는 한 장{_more}. 피벗과 크기는 보통 것과 같다")(box(_kind, bump=True, wheels=_wheels))
        sprite(f"SPR_Box_{_kind}{_tail}_Front", "Play", ppu=200, note=f"상자의 앞면만{_more}. 같은 자리에서 고양이와 공보다 앞에 얹으면 안에 든 것처럼 보인다")(box(_kind, wheels=_wheels, front_only=True))


@sprite("SPR_Box_Arrow", "Play", ppu=200, note="위를 본다. 나오는 상자에서 나가는 쪽 0.62 u 앞에 돌려 둔다")
def box_arrow():
    """나오는 쪽: 상자와 같은 색의 두 겹 갈매기."""
    a = Art(64, 60, wob=0)
    lines = [[(16, 30 + d), (32, 14 + d), (48, 30 + d)] for d in (0, 17)]
    a.flat(strokes(a, lines, 15.5), WHITE)
    a.flat(strokes(a, lines, 12), INK)
    a.flat(strokes(a, lines, 6.4), KRAFT_L)
    return a


# ---------- 캣닢 ----------

def catnip(trampled):
    def make():
        a = Art(116, 116, seed=733, wob=0)
        c = 58
        edge = [(c + (50 + 2.4 * math.sin(9 * t)) * math.cos(t), c + (50 + 2.4 * math.sin(9 * t)) * math.sin(t)) for t in np.arange(0, 2 * math.pi, 0.05)]
        m = a.flat(a.shape(edge), NIP_D)
        a.flat(a.grow(m, -3.4), mix(NIP, "#ffffff", 0.12))
        rng = np.random.default_rng(734)
        spots = [(c, c, 0)] + [(c + 27 * math.cos(t), c + 27 * math.sin(t), math.degrees(t) + 90) for t in np.arange(0, 6.2, math.pi / 3)]
        for x, y, d in sorted(spots, key=lambda q: q[1]):
            k = 0.74 if trampled else 1.0
            a.push(x + rng.uniform(-2, 2), y + rng.uniform(-2, 2), d + (rng.uniform(-50, 50) if trampled else 0), k)
            for q in ((0, 90, 180, 270) if trampled else (0, 72, 144, 216, 288)):  # 톱니 잎
                a.push(0, 0, q)
                leaf = a.shape(curve([(0, -1), (5.4, -7), (4.6, -13), (0, -19), (-4.6, -13), (-5.4, -7)], closed=True, n=6))
                a.flat(a.grow(leaf, 1.6), NIP_D)
                a.flat(leaf, NIP if trampled else NIP_L)
                a.pop()
            a.pop()
        if not trampled:  # 연보라 꽃
            for x, y in ((40, 42), (77, 47), (56, 80)):
                a.flat(a.shape(ell(x, y, 5.4)), "#7d6bb0")
                a.flat(a.shape(ell(x, y, 3.6)), "#d9ccf4")
        return a
    return make


sprite("SPR_Catnip_Patch", "Play", ppu=200, note="반지름 0.5 u. 규칙의 반지름으로 키운다. 먹선이 없어 부딪칠 것이 아니다")(catnip(False))
sprite("SPR_Catnip_Trampled", "Play", ppu=200, note="밟힌 뒤. 크기는 SPR_Catnip_Patch 와 같다")(catnip(True))


@sprite("SPR_PawPrint_Nip", "Play", ppu=200, note="캣닢을 밟은 고양이의 달리는 자국. 위(+y)가 가는 쪽")
def nip_print():
    a = Art(44, 44, wob=0)
    m = paw(Art(44, 44, wob=0), 22, 24, 17, WHITE)
    a.flat(halo(a, m, 2.4), "#1f5a34")
    a.flat(m, "#7ed07c")
    return a


@sprite("SPR_Fx_Leaf", "Play", ppu=200, note="캣닢을 밟으면 흩날리는 잎")
def leaf():
    a = Art(36, 48, wob=0)
    m = a.put(a.shape(curve([(18, 5), (28, 16), (27, 29), (18, 38), (9, 29), (8, 16)], closed=True)), NIP_L, 3, "#1f5a34")
    a.lines([(18, 14), (18, 44)], 2.4, "#1f5a34")
    a.lines([(18, 26), (23, 21)], 1.8, "#1f5a34", clip=m)
    a.lines([(18, 30), (13, 25)], 1.8, "#1f5a34", clip=m)
    return a


# ---------- 나비와 까미 ----------

def push_print(color, rim):
    """보낼 쪽: 발바닥이 붙은 쐐기. 위를 본다."""
    def make():
        a = Art(56, 56, wob=0)
        m = a.shape([(28, 4), (50, 27), (40, 27), (40, 50), (16, 50), (16, 27), (6, 27)], r=3)
        a.flat(a.grow(m, 1.5), INK)
        a.flat(a.grow(m, -1.2), rim)
        a.flat(a.grow(m, -3.8), color)
        paw(a, 28, 34, 9.4, rim)
        return a
    return make


def push_ring(color, rim, dashes):
    """앞발이 닿는 둘레. 반지름 0.5 u."""
    def make():
        a = Art(120, 120, wob=0)
        step = 360 / dashes
        arcs = [ell(60, 60, 47.4, 47.4, 8, i * step + 4, (i + 1) * step - 4) for i in range(dashes)]
        a.flat(a.shape(ell(60, 60, 47)), color, 0.16)
        a.flat(strokes(a, arcs, 5.2), rim)
        a.flat(strokes(a, arcs, 2.9), color)
        return a
    return make


_PRINT = "위를 본다. 고리의 끝에서 0.35 u 부터 0.5 u 마다 보내는 쪽으로 돌려 놓는다"
_RING = "반지름 0.5 u. 규칙의 반지름으로 키운다"
for _name, _color, _rim, _dashes in (("Nabi", NABI, NABI_L, 12), ("Kkami", KKAMI, KKAMI_L, 8)):
    sprite(f"SPR_{_name}_Print", "Play", ppu=200, note=f"{'나비 (지나가는 공)' if _name == 'Nabi' else '까미 (멈춘 공)'}. {_PRINT}")(push_print(_color, _rim))
    sprite(f"SPR_{_name}_Ring", "Play", ppu=200, note=f"{'나비' if _name == 'Nabi' else '까미'}의 앞발이 닿는 둘레. {_RING}")(push_ring(_color, _rim, _dashes))
# 고양이를 가리지 않는 한 벌: 지금 게임의 빌더가 찾는 이름
sprite("SPR_Push_Print", "Play", ppu=200, note=f"나비와 까미가 함께 쓰는 것 (둘을 가르려면 SPR_Nabi_Print, SPR_Kkami_Print). {_PRINT}")(push_print("#356e8c", CREAM))
sprite("SPR_Push_Ring", "Play", ppu=200, note=f"나비와 까미가 함께 쓰는 것 (둘을 가르려면 SPR_Nabi_Ring, SPR_Kkami_Ring). {_RING}")(push_ring("#356e8c", CREAM, 10))


def seat(main, dark, pale, square):
    def make():
        a = Art(132, 92, seed=736 + square, wob=0.5)
        if square:
            m = a.put(a.shape(rect(10, 12, 122, 80, 22)), main)
            a.lines(rect(20, 21, 112, 71, 15), 3, dark, closed=True)
            for x, y in ((18, 18), (114, 18), (18, 74), (114, 74)):
                a.flat(a.shape(ell(x, y, 4)), pale, clip=m)
        else:
            a.put(a.shape(ell(66, 46, 58, 36)), main)
            for k in (0.8, 0.56):
                a.lines(ell(66, 46, 58 * k, 36 * k), 3, dark, closed=True)
        a.put(a.shape(ell(66, 46, 27, 15)), pale, 2.6, dark)
        return a
    return make


sprite("SPR_Nabi_Cushion", "Play", ppu=100, note="나비의 발밑. 가운데를 고양이의 발(규칙 자리에서 0.6 u 아래, 0.1 u 위)에 둔다")(seat("#7fc4b4", "#4f9a8b", "#d8f1e8", 0))
sprite("SPR_Kkami_Cushion", "Play", ppu=100, note="까미의 발밑. 밝은 바탕이라 어두운 바닥에서도 까만 고양이의 윤곽이 산다. 자리는 나비와 같다")(seat("#f3d98c", "#c9a24a", "#fff3cc", 1))


@sprite("SPR_Cat_Glow", "Play", ppu=100, note="밤 코스에서 고양이 뒤에 까는 옅은 자리. 가운데를 몸의 가운데(발에서 0.55 u 위)에 두고 알파 0.5 안팎으로 쓴다")
def glow():
    a = Art(220, 200, wob=0)
    for k, al in ((1.0, 0.16), (0.84, 0.2), (0.68, 0.24)):
        a.flat(a.shape(ell(110, 100, 104 * k, 94 * k)), "#d9d0f2", al)
    return a


# ---------- 물, 모래, 볕 ----------

def ripple(i):
    def make():
        a = Art(100, 60, wob=0)
        r = (13, 25, 38)[i]
        arcs = [ell(50, 30, r, r * 0.56, 10, s + 12 * i, s + (78, 62, 46)[i] + 12 * i) for s in (0, 90, 180, 270)]
        a.flat(strokes(a, arcs, (5.4, 4.6, 3.6)[i]), "#eef8fb")
        if i == 0:
            a.flat(a.shape(ell(50, 30, 5, 3)), "#eef8fb")
        return a
    return make


for _i in range(3):
    sprite(f"SPR_Water_Ripple{_i}", "Play", ppu=200, note="물결 고리 세 장. 공이 빠진 자리에 0.12 s 씩, 쉬는 물에는 아무 데나 1 s 씩")(ripple(_i))


def burst(colors, ink, seed, i, round_):
    """튀는 것 세 장: 솟고, 퍼지고, 흩어진다."""
    def make():
        a = Art(112, 92, wob=0)
        rng = np.random.default_rng(seed)
        base, n = 74, 9
        spread, tall, size = ((20, 30, 8.4), (38, 50, 7), (49, 40, 4.6))[i]
        if i < 2:
            crown = [(56 - spread * 0.8, base)] + curve([(56 - spread * 0.8, base - 5), (56 - spread * 0.5, base - tall * 0.5), (56 - spread * 0.2, base - 8), (56, base - tall * 0.72), (56 + spread * 0.2, base - 8), (56 + spread * 0.5, base - tall * 0.5), (56 + spread * 0.8, base - 5)]) + [(56 + spread * 0.8, base)]
            a.put(a.shape(crown, ell(56, base, spread * 0.86, 8), r=1), colors[0], 3, ink)
            a.flat(a.shape(ell(56, base, spread * 0.6, 4)), colors[1])
        for k in range(n):
            t = math.pi * (k + 0.5) / n
            x, y = 56 - spread * math.cos(t) * rng.uniform(0.85, 1.05), base - tall * math.sin(t) * rng.uniform(0.9, 1.25)
            q = size * rng.uniform(0.6, 1.0)
            a.put(a.shape(ell(x, y, q) if round_ else blob(x, y, q * 0.9, q * 0.8, int(rng.integers(1, 999)), 0.25, n=6)), colors[k % 2], 2.6, ink)
        return a
    return make


for _i in range(3):
    sprite(f"SPR_Fx_Splash{_i}", "Play", pivot=(0.5, 18 / 92), ppu=200, note="퐁당 세 장, 0.07 s 씩. 피벗은 물에 닿은 자리")(burst(("#8fd0ea", "#eef8fb"), "#1f4a6b", 742, _i, True))
    sprite(f"SPR_Fx_Sand{_i}", "Play", pivot=(0.5, 18 / 92), ppu=200, note="모래가 튀는 세 장, 0.07 s 씩. 피벗은 모래에 닿은 자리")(burst(("#ecd49a", "#fff1cb"), "#6d5327", 743, _i, False))


@sprite("SPR_Fx_Drop", "Play", ppu=200, note="물방울 하나")
def drop():
    a = Art(32, 40, wob=0)
    a.put(a.shape(curve([(16, 5), (25, 20), (23, 30), (16, 34), (9, 30), (7, 20)], closed=True)), "#8fd0ea", 3, "#1f4a6b")
    a.flat(a.shape(ell(13, 23, 2.6, 4.4)), "#eef8fb")
    return a


@sprite("SPR_Fx_Grain", "Play", ppu=200, note="모래 알갱이 하나")
def grain():
    a = Art(26, 24, wob=0)
    a.put(a.shape(blob(13, 12, 7.4, 6.2, 744, 0.2, n=7)), "#ecd49a", 2.8, "#6d5327")
    return a


@sprite("SPR_Fx_Mote", "Play", ppu=200, note="볕에 떠다니는 먼지. 위로 천천히, 알파 0.3 – 0.9")
def mote():
    a = Art(28, 28, wob=0)
    a.flat(a.shape(curve([(14, 3), (16.4, 11.6), (25, 14), (16.4, 16.4), (14, 25), (11.6, 16.4), (3, 14), (11.6, 11.6)], closed=True, n=4)), "#b98a24")
    a.flat(a.shape(ell(14, 14, 4.4)), "#fffbe0")
    return a


# ---------- 숨, 손질, 잔상 ----------

def breath(i):
    def make():
        a = Art(64, 64, wob=0)
        r = (9, 15, 21)[i]
        a.put(a.shape(ell(32, 32, r)), "#e4f1fa", 3, "#47668a", )
        a.flat(a.shape(ell(32 - r * 0.36, 32 - r * 0.36, r * 0.24, r * 0.2)), WHITE)
        return a
    return make


for _i in range(3):
    sprite(f"SPR_Fx_Breath{_i}", "Play", ppu=200, note="자는 고양이의 숨 세 장. 코에서 부풀었다 줄어든다 (0-1-2-1, 0.5 s 씩)")(breath(_i))


@sprite("SPR_Fx_Groom", "Play", ppu=200, note="털 손질: 앞발 위에서 좌우로 흔들며 옅어진다")
def groom():
    a = Art(64, 56, wob=0)
    lines = [curve([(12 + 13 * k, 44 - 4 * k), (18 + 13 * k, 28 - 4 * k), (28 + 13 * k, 18 - 3 * k)]) for k in range(3)]
    a.flat(strokes(a, lines, 8), INK)
    a.flat(strokes(a, lines, 3.8), WHITE)
    return a


@sprite("SPR_Fx_Impact", "Play", ppu=200, note="덮쳐 치는 순간 공 둘레의 별. 0.06 s")
def impact():
    a = Art(150, 150, wob=0)
    pts = [(75 + r * math.cos(t), 75 + r * math.sin(t)) for i in range(24) for r, t in ((((68, 58)[i // 2 % 2]) if i % 2 == 0 else 40, math.pi * i / 12),)]
    hollow = a.shape(ell(75, 75, 31))
    star_ = a.shape(pts, r=1)
    a.flat(a.grow(star_, 2.4) & ~a.grow(hollow, -2.4), INK)
    a.flat(star_ & ~hollow, WHITE)
    return a


for _name, _size in (("SPR_Fx_BallGhost", 60),):
    def _ghost():
        a = Art(60, 60, wob=0)
        a.flat(a.shape(ell(30, 30, 22)), WHITE, 0.55)
        a.lines(ell(30, 30, 20.5), 3, WHITE, closed=True)
        return a
    sprite(_name, "Play", ppu=200, note="공의 잔상. 공의 종류와 상관없이 쓴다")(_ghost)
