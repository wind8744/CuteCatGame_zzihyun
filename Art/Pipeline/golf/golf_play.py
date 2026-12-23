"""놀이 그림: 공, 컵, 깃털 낚싯대, 미리보기, 덮치기 표시, 손가락 안내, 방석, 효과.

작은 그림이라 ppu 200 이다: 좌표는 1 u = 100 px 로 그리고 두 배로 낸다. 크기는 규칙의 수치와 같다 (공의 먹선 바깥 = 반지름 0.22 u, 컵 = 0.38 u).
뜻마다 색과 모양이 하나씩이다: 흰 점 = 공, 털색 발자국 = 고양이, 분홍 빗금 띠와 분홍 발바닥 = 덮치기.
"""
import math

import numpy as np

import golf_living
from golf_kit import CREAM, CREAM_D, FURS, INK, OL, PAD, PINK, PINK_D, PINK_L, SS, Art, blob, curve, ell, halo, paw, rect, sprite, star

WHITE = "#ffffff"
FEATHER, FEATHER_D, FEATHER_L = "#3f9fd0", "#2a7aa8", "#9fd6ee"

# ---------- 공 ----------

# 공의 표: 바탕, 띠, 틈. 새 공은 칸 하나를 더한다 (S6a 에서 열둘).
BALLS = {
    "Bell": dict(body="#ffd23f", band="#e9a21c", slit=INK),
}


def ball(spec, frame):
    """구르는 방울 한 장. 공 겉의 무늬를 45도씩 돌려 납작한 색으로 칠한다. 양 끝의 무늬가 같아 네 장이면 이어진다."""
    def make():
        a = Art(60, 60, wob=0)
        r, c = 22.0, 30.0
        yy, xx = np.mgrid[0:a.H, 0:a.W].astype(np.float64)
        x, y = (xx + 0.5) / SS - PAD - c, (yy + 0.5) / SS - PAD - c
        d2 = x * x + y * y
        a.flat(d2 <= (r + 3.0) ** 2, WHITE)  # 바깥의 흰 테: 어느 바닥과 털 위에서도 공이 떨어져 보인다
        a.flat(d2 <= r * r, INK)
        ri = r - 3.0
        inside = d2 <= ri * ri
        u, v = x / ri, -y / ri  # 오른쪽, 위
        w = np.sqrt(np.clip(1 - u * u - v * v, 0, 1))
        # 끝(틈이 있는 곳)의 방향: 위로 구르면 보이는 겉이 위로 간다
        t = math.radians(-38 + 45 * frame)
        pv, pw = math.sin(t), math.cos(t)
        along = v * pv + w * pw                       # 끝 쪽으로 얼마나
        side = np.where(along >= 0, 1.0, -1.0)
        across = (v * pw - w * pv) * side             # 끝에서 옆으로 벗어난 만큼 (구르는 쪽)
        a.flat(inside, spec["body"])
        a.flat(inside & (np.abs(along) < 0.25), INK)
        a.flat(inside & (np.abs(along) < 0.15), spec["band"])
        # 방울의 울림 구멍: 양 끝의 동그란 구멍과 구르는 쪽으로 난 틈
        near = np.abs(along) > 0.35
        a.flat(inside & near & (np.abs(u) < 0.085) & (np.abs(across) < 0.74), spec["slit"])
        a.flat(inside & near & (u * u + across * across < 0.24 ** 2), spec["slit"])
        return a
    return make


for _name, _spec in BALLS.items():
    for _i in range(4):
        sprite(f"SPR_Ball{_name}_Roll{_i}", "Play", ppu=200,
               note="위(+y)로 구를 때의 그림. 가는 쪽으로 돌려 쓰고 0.17 u 를 갈 때마다 한 장 넘긴다 (0-1-2-3-0)")(ball(_spec, _i))


@sprite("SPR_Ball_Shadow", "Play", ppu=200)
def ball_shadow():
    a = Art(56, 40, wob=0)
    a.flat(a.shape(ell(28, 20, 24, 15)), INK, 0.3)
    return a


@sprite("SPR_Cat_Shadow", "Play", ppu=100)
def cat_shadow():
    a = Art(124, 44, wob=0)
    a.flat(a.shape(ell(62, 22, 56, 16)), INK, 0.24)
    return a


# ---------- 컵과 티 ----------

@sprite("SPR_Cup_Hole", "Play", ppu=200)
def cup():
    """컵: 크림색 테와 짙은 속. 테의 바깥이 규칙의 반지름 0.38 u 다."""
    a = Art(92, 92, wob=0)
    a.flat(a.shape(ell(46, 46, 41.5)), WHITE)
    a.flat(a.shape(ell(46, 46, 38)), INK)
    a.flat(a.shape(ell(46, 46, 34.6)), CREAM)
    a.flat(a.shape(ell(46, 46, 29.4)), INK)
    hole = a.flat(a.shape(ell(46, 46, 27)), "#5a4a56")
    a.flat(a.shape(ell(46, 54, 27)), "#2f2630", clip=hole)
    return a


def feather(a, x, y, deg, size, color, dark):
    a.push(x, y, deg, size)
    m = a.put(a.shape(curve([(0, 0), (9, 10), (12, 26), (8, 42), (0, 54), (-8, 42), (-12, 26), (-9, 10)], closed=True)), color, 3.2 / size)
    a.lines([(0, -2), (0, 44)], 2.0 / size, dark, clip=m)
    for yy in (18, 30):
        a.lines([(0, yy), (8, yy + 7)], 1.8 / size, dark, clip=m)
        a.lines([(0, yy), (-8, yy + 7)], 1.8 / size, dark, clip=m)
    a.pop()


@sprite("SPR_Cup_Wand", "Play", pivot=(24 / 132, 10 / 176), ppu=200, note="피벗은 막대가 컵 바닥에 꽂힌 자리. 컵의 가운데에 두고 이 자리에서 흔든다")
def wand():
    """깃발 대신 꽂힌 깃털 낚싯대."""
    a = Art(132, 176, seed=701, wob=0.5)
    rod = curve([(24, 166), (25, 110), (30, 56), (42, 16)])
    a.lines(rod, 9.4)
    a.lines(rod, 3.6, CREAM)
    a.lines([(24, 164), (24.4, 146)], 5, "#e9a21c")
    cord = curve([(42, 16), (60, 8), (76, 16), (82, 32)])
    a.lines(cord, 3)
    feather(a, 80, 32, 34, 0.94, "#ffd23f", "#c98a12")
    feather(a, 86, 32, -36, 0.94, FEATHER_L, FEATHER_D)
    feather(a, 83, 32, -2, 1.12, FEATHER, FEATHER_D)
    a.put(a.shape(ell(83, 32, 8)), "#e9a21c", 3)
    return a


@sprite("SPR_Tee_Mat", "Play", ppu=200)
def tee():
    """티 자리: 바닥에 놓인 납작한 동그라미. 먹선이 없어 부딪칠 것으로 보이지 않는다."""
    a = Art(112, 112, wob=0)
    a.flat(a.shape(ell(56, 56, 48)), WHITE, 0.42)
    for i in range(12):
        a.flat(a.line(ell(56, 56, 40, 40, 6, i * 30 + 5, i * 30 + 21), 4.4), WHITE, 0.85)
    return a


# ---------- 미리보기 ----------

@sprite("SPR_Aim_Dot", "Play", ppu=200)
def dot():
    a = Art(28, 28, wob=0)
    a.flat(a.shape(ell(14, 14, 11)), INK, 0.8)
    a.flat(a.shape(ell(14, 14, 8.2)), WHITE)
    return a


def foot(c):
    def make():
        a = Art(44, 44, wob=0)
        m = paw(Art(44, 44, wob=0), 22, 24, 17, WHITE)
        a.flat(halo(a, m, 2.4), c["rim"])
        a.flat(m, c["foot"])
        return a
    return make


for _fur, _c in FURS.items():
    sprite(f"SPR_PawPrint_{_fur}", "Play", ppu=200, note="위(+y)가 가는 쪽. 고양이의 길")(foot(_c))


@sprite("SPR_Trail_Chalk", "Play", tiled=True, ppu=200)
def chalk():
    """지난번 길: 가로로 이어지는 분필 자국."""
    a = Art(64, 14, wrap="x", wob=0)
    rng = np.random.default_rng(702)
    for k in range(4):
        x = k * 16
        a.flat(a.shape(blob(x + 8, 7 + rng.uniform(-0.7, 0.7), 7.4, 3.6, 703 + k, 0.2)), CREAM, 0.62)
    return a


# ---------- 덮치기 (분홍) ----------

@sprite("SPR_Pounce_Band", "Play", tiled=True, ppu=200, note="가로로 되풀이 (0.56 u 마다). 굵기 0.56 u. 선으로 그리면 Texture Mode = Tile")
def band():
    """덮칠 수 있는 구간: 분홍 빗금 띠. 색을 몰라도 빗금으로 읽힌다."""
    a = Art(56, 56, wrap="x", wob=0)
    body = a.shape(rect(-20, 3, 76, 53))
    a.flat(body, PINK_L, 0.82)
    for x in range(-56, 112, 28):
        a.flat(a.shape([(x, 56), (x + 11, 56), (x + 67, 0), (x + 56, 0)]), PINK, 0.8, clip=a.shape(rect(-20, 5, 76, 51)))
    a.flat(a.shape(rect(-20, 1.5, 76, 6.5), rect(-20, 49.5, 76, 54.5)), PINK_D)
    return a


@sprite("SPR_Pounce_BandCap", "Play", pivot=(1.0, 0.5), ppu=200, note="띠의 왼쪽 끝. 오른쪽 끝은 180도 돌린다")
def band_cap():
    a = Art(28, 56, wob=0)
    out, inn = a.shape(ell(28, 28, 26.5)), a.shape(ell(28, 28, 21.5))
    a.flat(inn, PINK_L, 0.82)
    a.flat(a.shape([(9, 47), (20, 47), (67, 0), (56, 0)], [(-19, 47), (-8, 47), (39, 0), (28, 0)]), PINK, 0.8, clip=inn)
    a.flat(out & ~inn, PINK_D)
    return a


@sprite("SPR_Pounce_Paw", "Play", ppu=200, note="덮칠 수 있게 되는 첫 자리와, 덮쳐 치는 자리")
def pounce_paw():
    a = Art(72, 72, wob=0)
    m = paw(Art(72, 72, wob=0), 36, 40, 26, WHITE)
    a.flat(halo(a, m, 6.4), INK)
    a.flat(halo(a, m, 3.4), WHITE)
    a.flat(m, PINK)
    return a


@sprite("SPR_Pounce_Ring", "Play", ppu=200, note="덮칠 수 있는 동안 공 둘레. 1.0 과 1.14 배 사이로 숨 쉰다")
def pounce_ring():
    """공 둘레의 고리: 고양이 귀가 선 동그라미."""
    a = Art(128, 128, wob=0)
    ears = [[(64 + s * 12, 38), (64 + s * 29, 16), (64 + s * 36, 50)] for s in (-1, 1)]
    shape = a.shape(ell(64, 68, 38), *ears, r=2)
    hollow = a.shape(ell(64, 68, 32))
    line = shape & ~hollow
    a.flat(a.grow(line, 2.6), WHITE)
    a.flat(line, PINK)
    return a


@sprite("SPR_Pounce_Reach", "Play", ppu=100, note="닿는 거리 2.3 u 의 테두리")
def reach():
    a = Art(480, 480, wob=0)
    for i in range(36):
        seg = ell(240, 240, 230, 230, 6, i * 10, i * 10 + 6)
        a.flat(a.line(seg, 9), WHITE, 0.75)
        a.flat(a.line(seg, 5.4), PINK)
    return a


@sprite("SPR_Arrow_Shaft", "Play", pivot=(0.0, 0.5), border=(8, 0, 8, 0), ppu=200, note="가로로 늘인다. 왼쪽 끝을 공의 가운데에 둔다 (공이 앞이라 공에서 나오는 것으로 보인다)")
def shaft():
    a = Art(40, 24, wob=0)
    a.flat(a.shape(rect(-20, 1.5, 60, 22.5)), INK)
    a.flat(a.shape(rect(-20, 5, 60, 19)), WHITE)
    return a


@sprite("SPR_Arrow_Head", "Play", pivot=(10 / 60, 0.5), ppu=200, note="오른쪽을 본다. 피벗을 화살대의 오른쪽 끝에 둔다")
def arrow_head():
    a = Art(60, 60, wob=0)
    a.put(a.shape([(10, 6), (54, 30), (10, 54)], r=4), WHITE, 5.6)
    a.flat(a.shape(rect(-4, 23, 16, 37)), WHITE)  # 화살대와 잇는 곳의 먹선을 지운다
    return a


@sprite("SPR_Arrow_Landing", "Play", ppu=200)
def landing():
    """뜬 공이 내려앉을 점."""
    a = Art(72, 72, wob=0)
    a.lines(ell(36, 36, 25), 12.6, INK, closed=True)
    a.lines(ell(36, 36, 25), 6.2, WHITE, closed=True)
    a.put(a.shape(ell(36, 36, 9)), WHITE, 5)
    return a


# ---------- 손가락 ----------

@sprite("SPR_Guide_Hand", "Play", pivot=(47 / 140, 1 - 14 / 176), ppu=200, note="피벗은 손가락 끝. 당기기를 가르칠 때 SPR_Pull_Origin 에서 당기는 쪽으로 끌고 간다")
def hand():
    """집사의 손: 화면을 누른 검지."""
    a = Art(140, 176, seed=704, wob=0.5)
    skin, dark = "#ffe6cf", "#e9b892"
    cuff = a.shape(curve([(46, 132), (112, 126), (118, 164), (48, 168)], closed=True), r=4)
    a.put(cuff, "#8fb4a0", OL)
    parts = [rect(35, 8, 59, 92, 12), rect(54, 56, 78, 104, 12), rect(73, 60, 96, 106, 11.5), rect(91, 67, 112, 110, 10.5),
             curve([(36, 76), (58, 70), (110, 82), (112, 110), (102, 140), (56, 142), (42, 122)], closed=True),
             curve([(44, 104), (22, 82), (12, 86), (14, 98), (30, 122), (48, 134)], closed=True)]
    m = a.put(a.shape(*parts, r=1.5), skin, OL)
    inner = a.grow(m, -1)
    for x, y0, y1 in ((57, 66, 88), (76, 68, 88), (93, 74, 91)):
        a.lines([(x, y0), (x + 0.6, y1)], 2.8, clip=inner)
    a.lines(curve([(42, 17), (47, 14), (52, 17)]), 2.4, dark, clip=inner)
    return a


@sprite("SPR_Pull_Origin", "Play", ppu=200, note="손가락이 처음 닿은 자리")
def pull_origin():
    a = Art(84, 84, wob=0)
    a.lines(ell(42, 42, 32), 10, INK, closed=True, alpha=0.55)
    a.lines(ell(42, 42, 32), 5, WHITE, closed=True)
    return a


@sprite("SPR_Pull_Knob", "Play", ppu=200, note="지금 손가락의 자리")
def pull_knob():
    a = Art(84, 84, wob=0)
    a.flat(a.shape(ell(42, 42, 34)), INK, 0.55)
    a.flat(a.shape(ell(42, 42, 30.5)), WHITE, 0.92)
    return a


@sprite("SPR_Pull_Line", "Play", border=(8, 0, 8, 0), ppu=200, note="두 자리를 잇는 띠. 가로로 늘인다")
def pull_line():
    a = Art(40, 16, wob=0)
    a.flat(a.shape(rect(-20, 1, 60, 15)), INK, 0.5)
    a.flat(a.shape(rect(-20, 4, 60, 12)), WHITE, 0.92)
    return a


# ---------- 모찌의 방석 ----------

@sprite("SPR_Mochi_Cushion", "Play", ppu=100, note="모찌의 규칙 자리에 가운데를 둔다. 반지름 0.6 u: 모찌가 벽에서 0.6 u 떨어진 구석에 꼭 맞고, 규칙의 0.75 u 는 누운 모찌의 몸이 채운다")
def cushion():
    a = Art(140, 140, seed=705, wob=0.5)
    main, dark, pale = "#b9a6d3", "#9683b4", "#d8cce8"
    c, n = 70, 12
    edge = [(c + (59 - 3 * (i % 2)) * math.cos(math.pi * i / n), c + (59 - 3 * (i % 2)) * math.sin(math.pi * i / n)) for i in range(2 * n)]
    m = a.put(a.shape(curve(edge, closed=True, n=6)), main)
    for i in range(n):  # 가장자리의 주름
        t = 2 * math.pi * i / n + math.pi / n
        a.lines([(c + 45 * math.cos(t), c + 45 * math.sin(t)), (c + 53 * math.cos(t), c + 53 * math.sin(t))], 2.6, dark, clip=m)
    a.put(a.shape(ell(c, c, 41)), pale, 2.6, dark)
    return a


# ---------- 효과 ----------

def dust(seed, balls):
    def make():
        a = Art(84, 72, seed=seed, wob=0.4)
        a.put(a.shape(*[ell(x, y, r) for x, y, r in balls]), CREAM, 3.4)
        x, y, r = balls[0]
        a.lines(ell(x, y, r * 0.5, r * 0.5, 14, 30, 200), 2.4, CREAM_D)
        return a
    return make


sprite("SPR_Fx_Dust0", "Play", ppu=200)(dust(711, ((36, 40, 20), (56, 44, 14), (20, 48, 11))))
sprite("SPR_Fx_Dust1", "Play", ppu=200)(dust(712, ((44, 34, 16), (62, 44, 11), (26, 46, 12))))
sprite("SPR_Fx_Dust2", "Play", ppu=200)(dust(713, ((42, 36, 9), (60, 42, 6), (24, 44, 7))))


@sprite("SPR_Fx_Sparkle", "Play", ppu=200)
def sparkle():
    a = Art(64, 64, wob=0)
    p = [(32 + r * math.cos(t), 32 + r * math.sin(t)) for i in range(8) for r, t in ((26 if i % 2 == 0 else 9, math.pi * i / 4),)]
    a.put(a.shape(p, r=1.2), "#ffe27a", 4)
    return a


@sprite("SPR_Fx_Ring", "Play", ppu=200, note="홀인의 고리. 0.4 배에서 1.6 배로 키우며 옅어진다")
def ring():
    a = Art(160, 160, wob=0)
    a.lines(ell(80, 80, 68), 13, INK, closed=True, alpha=0.8)
    a.lines(ell(80, 80, 68), 7.4, "#ffe27a", closed=True)
    return a


@sprite("SPR_Fx_Feather", "Play", ppu=200)
def fx_feather():
    a = Art(44, 72, wob=0)
    feather(a, 22, 9, 0, 1.0, FEATHER, FEATHER_D)
    return a


@sprite("SPR_Living_Backdrop", "Course", tiled=True, ppu=100, note="방 밖을 채우는 무늬. 사방으로 되풀이 (4 u 마다)")
def backdrop():
    return golf_living.backdrop()
