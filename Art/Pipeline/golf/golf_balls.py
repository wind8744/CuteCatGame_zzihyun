"""공 열둘. 방울은 golf_play.py 에 있고 여기에는 나머지 열하나와 공 모음에 쓰는 큰 그림이 있다.

한 번 구르는 데 네 장(45도씩)이라, 무늬는 반 바퀴 돌리면 자기와 같아야 이어진다. 그래서 무늬를 (축, |끝|) 의 함수로 적는다.
축은 가로(u, 오른쪽)이고, p 는 지금의 끝 쪽, q 는 그 옆이다. 먹선 바깥의 반지름은 규칙의 0.22 u 그대로고, 굴러가는 성질은 모두 같다.
"""
import math

import numpy as np

from golf_kit import INK, PAD, SS, Art, ell, rect, sprite, star

WHITE = "#ffffff"
NOTE = "위(+y)로 구를 때의 그림. 가는 쪽으로 돌려 쓰고 0.17 u 를 갈 때마다 한 장 넘긴다 (0-1-2-3-0)"


class Skin:
    """공의 겉: u, p, q 의 자리와 칠하는 법."""

    def __init__(self, a, c, r, turn):
        self.a, self.c, self.r = a, c, r
        yy, xx = np.mgrid[0:a.H, 0:a.W].astype(np.float64)
        self.x, self.y = (xx + 0.5) / SS - PAD - c, (yy + 0.5) / SS - PAD - c
        ri = r - 3.0 * r / 22
        self.d2 = self.x ** 2 + self.y ** 2
        self.inside = self.d2 <= ri * ri
        self.u, self.v = self.x / ri, -self.y / ri
        w = np.sqrt(np.clip(1 - self.u ** 2 - self.v ** 2, 0, 1))
        self.w = w
        t = math.radians(-38 + turn)
        self.turn = turn
        self.p = self.v * math.sin(t) + w * math.cos(t)
        self.q = self.v * math.cos(t) - w * math.sin(t)

    def base(self, color):
        self.a.flat(self.inside, color)

    def paint(self, m, color, alpha=1.0):
        self.a.flat(m & self.inside, color, alpha)

    def spots(self, seeds, size, color, alpha=1.0):
        """짝을 이룬 점들 (u, 각도). 반대쪽에 하나씩 더 있다."""
        m = np.zeros_like(self.inside)
        for i, (u, deg) in enumerate(seeds):
            k, t = math.sqrt(1 - u * u), math.radians(deg)
            dot = np.abs(self.p * math.cos(t) + self.q * math.sin(t)) * k + self.u * u
            m |= dot > math.cos(size[i % len(size)] if isinstance(size, tuple) else size)
        self.paint(m, color, alpha)
        return m


def yarn(s):
    s.base("#6fb1de")
    side = np.abs(s.q) > np.abs(s.p)
    s.paint(side & (np.cos(17 * s.p) > 0.62), "#2f6f9f")
    s.paint(~side & (np.cos(17 * s.u) > 0.62), "#2f6f9f")
    s.paint((np.abs(np.abs(s.q) - np.abs(s.p)) < 0.07), "#2f6f9f")
    s.paint(side & (np.abs(s.p) < 0.10), "#c5e4f7")
    s.paint(~side & (np.abs(s.u - 0.18) < 0.09), "#c5e4f7")


def pingpong(s):
    s.base("#fdfbf3")
    s.paint((np.abs(s.p) < 0.2) & (np.abs(s.p) > 0.08), "#4f9a84")
    s.paint(np.abs(s.q) < 0.045, "#b3afbd")
    s.spots(((-0.05, 0),), 0.42, "#4f9a84")
    s.spots(((-0.05, 0),), 0.24, "#fdfbf3")


def walnut(s):
    s.base("#c99a63")
    s.paint(np.cos(13 * s.u + 3.2 * np.sin(5 * s.p * s.q + 2 * np.abs(s.p))) > 0.60, "#8a5f36")
    s.paint(np.abs(s.q) < 0.15, "#e5c08c")
    s.paint(np.abs(s.q) < 0.055, "#6b4526")


def tomato(s):
    s.base("#e5493f")
    lean = np.arctan2(s.q * np.sign(s.p), s.u)
    far = np.hypot(s.q, s.u)
    s.paint((np.abs(s.p) > 0.2) & (far < 0.22 + 0.42 * np.abs(np.cos(2.5 * lean)) ** 2.2), "#5fa84f")
    s.paint((np.abs(s.p) > 0.2) & (far < 0.12), "#2f6b34")
    s.paint(np.abs(s.p) < 0.06, "#b52f30")


def foil(s):
    s.base("#c5ccd6")
    rng = np.random.default_rng(741)
    best, pick = np.full(s.u.shape, -9.0), np.zeros(s.u.shape, int)
    for i in range(17):
        u, t = rng.uniform(-0.9, 0.9), rng.uniform(0, math.pi)
        dot = np.abs(s.p * math.cos(t) + s.q * math.sin(t)) * math.sqrt(1 - u * u) + s.u * u
        pick = np.where(dot > best, i, pick)
        best = np.maximum(best, dot)
    s.paint(pick % 3 == 0, "#f2f5f8")
    s.paint(pick % 3 == 1, "#8d98a8")


def mouse(s):
    s.base("#b7b3c4")
    s.paint(np.abs(s.q) < 0.09, "#8c879c")
    s.paint((np.abs(s.p) < 0.28) & (np.abs(np.abs(s.u) - 0.42) < 0.13), "#d8d5e2")
    front = np.abs(s.p) > 0.3
    far = s.q * np.sign(s.p)
    for k in (-1, 1):
        s.paint(front & ((s.u - k * 0.36) ** 2 + (far - 0.18) ** 2 < 0.15 ** 2), INK)
    s.paint(front & ((s.u / 0.2) ** 2 + ((far + 0.18) / 0.15) ** 2 < 1), "#8a4a4f")


def mouse_ears(s):
    a, c, r = s.a, s.c, s.r
    k = r / 22
    ears = a.shape(ell(c - 21.5 * k, c, 8.6 * k), ell(c + 21.5 * k, c, 8.6 * k))
    a.flat(a.grow(ears, 3.0 * k), WHITE)
    a.flat(ears, INK)
    a.flat(a.grow(ears, -2.8 * k), "#e8c4bd")


def cap(s):
    """병뚜껑: 납작하게 돈다. 네 장에 바람개비의 두 칸을 돈다."""
    ang = np.degrees(np.arctan2(s.v, s.u)) + s.turn / 2
    rr = np.hypot(s.u, s.v)
    s.base("#d9dee6")
    s.paint((rr > 0.80) & (np.cos(np.radians(ang * 16)) > 0.2), "#8d98a8")
    s.paint(rr < 0.76, "#3f8f86")
    s.paint((rr < 0.76) & (np.cos(np.radians(ang * 4)) > 0), "#f4ecd2")
    s.paint(rr < 0.2, "#3f8f86")


def acorn(s):
    s.base("#d39a5c")
    s.paint(np.cos(10 * np.arctan2(s.q, s.p)) > 0.72, "#ae7438")  # 45 도마다 되풀이되면 멈춰 보인다
    s.spots(((0.36, 12),), 0.24, "#f0c890")
    top = s.u < -0.12
    s.paint(top, "#7b5234")
    s.paint(top & (np.cos(15 * s.u) * np.cos(10 * np.arctan2(s.q, s.p)) > 0.25), "#a67a50")
    s.paint(np.abs(s.u + 0.12) < 0.06, INK)
    s.paint(s.u > 0.86, "#7b5234")


def snowball(s):
    s.base("#eef7fd")
    s.spots(((-0.45, 20), (0.5, 75), (0.05, 130)), (0.42, 0.36, 0.3), "#b4d8ee")
    ang = np.arctan2(s.q * np.sign(s.p), s.u)
    far = np.hypot(s.q, s.u)
    s.paint((np.abs(s.p) > 0.4) & (far < 0.46) & (np.abs(np.sin(3 * ang)) * far < 0.115), "#5f9fc6")


def golf(s):
    s.base("#fbfbfb")
    # 한 장에 45 도씩 구르므로 무늬의 간격이 45 도면 멈춘 것처럼 보인다. 36 도로 두고, 파란 줄 하나가 돌아 나오게 한다
    s.spots([(u, d + o) for u, o in ((-0.66, 0), (-0.24, 18), (0.24, 0), (0.66, 18)) for d in range(0, 180, 36)], 0.145, "#a4acb8")
    s.paint((np.abs(s.p) > 0.4) & (np.abs(s.q) < 0.13) & (np.abs(s.u) < 0.5), "#3f86c4")


def moon(s):
    s.base("#fff0b0")
    s.spots(((-0.35, 15), (0.42, 60), (-0.1, 105), (0.62, 140), (-0.72, 80)), (0.36, 0.26, 0.22, 0.2, 0.2), "#d6b866")
    s.spots(((-0.31, 19), (0.45, 63)), (0.26, 0.17), "#e8d088")


SKINS = {"Yarn": yarn, "PingPong": pingpong, "Walnut": walnut, "Tomato": tomato, "Foil": foil, "Mouse": mouse, "BottleCap": cap, "Acorn": acorn,
         "Snowball": snowball, "Golf": golf, "Moon": moon}


def make_ball(skin, turn, size=60, r=22.0):
    def make():
        a = Art(size, size, wob=0)
        c = size / 2
        s = Skin(a, c, r, turn)
        k = r / 22
        a.flat(s.d2 <= (r + 3.0 * k) ** 2, WHITE)
        if skin is mouse:
            mouse_ears(s)
        a.flat(s.d2 <= r * r, INK)
        skin(s)
        return a
    return make


for _name, _skin in SKINS.items():
    for _i in range(4):
        sprite(f"SPR_Ball{_name}_Roll{_i}", "Play", ppu=200, note=NOTE)(make_ball(_skin, 45 * _i, 72 if _name == "Mouse" else 60))


def bell(s):
    from golf_play import BALLS
    b = BALLS["Bell"]
    s.base(b["body"])
    s.paint(np.abs(s.p) < 0.25, INK)
    s.paint(np.abs(s.p) < 0.15, b["band"])
    near, across = np.abs(s.p) > 0.35, s.q * np.where(s.p >= 0, 1.0, -1.0)
    s.paint(near & (np.abs(s.u) < 0.085) & (np.abs(across) < 0.74), b["slit"])
    s.paint(near & (s.u ** 2 + across ** 2 < 0.24 ** 2), b["slit"])


for _name, _skin in {"Bell": bell, **SKINS}.items():
    sprite(f"SPR_BallIcon_{_name}", "UI", note="공 모음의 큰 그림")(make_ball(_skin, 12, 156, 48.0 if _name == "Mouse" else 56.0))


@sprite("SPR_BallIcon_Locked", "UI", note="아직 없는 공")
def locked():
    a = Art(156, 156, wob=0)
    a.flat(a.shape(ell(78, 78, 56)), "#cbbf9f")
    for i in range(16):
        a.lines(ell(78, 78, 54, 54, 6, i * 22.5 + 3, i * 22.5 + 15), 5, "#8f8468")
    a.put(a.shape(rect(56, 72, 100, 106, 8)), "#efe2c4", 5, "#6d634c")
    a.lines([(65, 72)] + ell(78, 62, 13, 15, 20, 180, 360) + [(91, 72)], 6, "#6d634c")
    a.flat(a.shape(ell(78, 86, 5), rect(75.6, 86, 80.4, 97, 2)), "#6d634c")
    return a
