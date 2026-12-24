"""바닥의 구역: 물, 모래, 비탈, 은박지, 볕. 붓은 하나이고 코스마다 색만 다르다.

약속: 구역의 둘레에는 먹선을 쓰지 않는다 (먹선이 있는 것만 부딪친다). 대신 구역마다 무늬와 가장자리가 달라 색을 못 봐도 갈린다.
  물 = 가로 물결과 밝은 물가, 모래 = 갈퀴 자국과 알갱이, 비탈 = 내려가는 쪽의 갈매기 줄, 은박지 = 구겨진 면과 톱니, 볕 = 창살 그림자가 나눈 여섯 칸과 얇고 밝은 둘레.
"""
import math

import numpy as np

from golf_kit import PAD, SS, blob, curve, mix, rect, strokes


def box_of(m):
    """면의 상자 (px)."""
    ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    if len(ys) == 0:
        return None
    return xs[0] / SS - PAD, ys[0] / SS - PAD, (xs[-1] + 1) / SS - PAD, (ys[-1] + 1) / SS - PAD


def soften(a, m, r=8):
    """모서리를 둥글리고, 맞닿은 네모 사이의 작은 턱을 메운다. 곧은 가장자리는 규칙의 자리 그대로다."""
    m = a.grow(a.grow(m, r), -r)
    return a.grow(a.grow(m, -r), r) & m


def nothing(a, m, zone, rng):
    """굽지 않는 구역 (캣닢은 따로 놓는 그림이다)."""


def water(body, deep, line, bank, shine):
    """물. bank 는 물가의 젖은 바닥, shine 은 물결의 밝은 줄."""
    def paint(a, m, zone, rng):
        b = box_of(m)
        if b is None:
            return
        x0, y0, x1, y1 = b
        m = soften(a, m)
        a.flat(m, bank)
        inner = a.grow(m, -5)
        a.flat(inner, line)
        inner = a.grow(m, -8.5)
        a.flat(inner, body)
        a.flat(a.grow(m, -22), deep)
        waves = []
        row = 0
        for y in np.arange(y0 + 21, y1 - 12, 27):
            x = x0 + 14 + (34 if row % 2 else 0) + rng.uniform(-6, 6)
            while x < x1 - 20:
                n = int(rng.integers(2, 4))
                w = 15.0
                p = [(x + w * k / 2, y + (-3.2 if k % 2 else 2.2)) for k in range(2 * n + 1)]
                waves.append(curve(p, n=6))
                x += n * w + rng.uniform(26, 58)
            row += 1
        if waves:
            a.flat(strokes(a, waves, 3.2), shine, clip=a.grow(m, -11))
    return paint


def sand(body, dark, light, lip):
    """모래: 갈퀴로 고른 줄과 알갱이. 둘레는 살짝 짙은 모래 한 줄이다."""
    def paint(a, m, zone, rng):
        b = box_of(m)
        if b is None:
            return
        x0, y0, x1, y1 = b
        a.flat(m, lip)
        inner = a.grow(m, -4.5)
        a.flat(inner, body)
        rake = []
        for i, y in enumerate(np.arange(y0 + 20, y1 - 8, 21)):
            p = [(x, y + 4.2 * math.sin(x / 34 + 0.35 * i)) for x in np.arange(x0 - 10, x1 + 20, 12)]
            rake.append(curve(p, n=3))
        if rake:
            a.flat(strokes(a, rake, 2.6), dark, 0.7, clip=a.grow(m, -12))
        area = (x1 - x0) * (y1 - y0)
        for color, k in ((dark, 1.0), (light, 1.0)):
            n = int(area / 2600 * k)
            spots = [blob(rng.uniform(x0, x1), rng.uniform(y0, y1), 2.7, 2.2, int(rng.integers(1, 9999)), n=6) for _ in range(n)]
            if spots:
                a.flat(a.shape(*spots), color, clip=a.grow(m, -7))
    return paint


def sun(body, rim, alpha=0.72):
    """볕: 창으로 든 빛. 창살의 그림자가 빛을 여섯 칸으로 나누고, 둘레는 얇고 밝은 한 줄이다."""
    def paint(a, m, zone, rng):
        b = box_of(m)
        if b is None:
            return
        x0, y0, x1, y1 = b
        w, h = x1 - x0, y1 - y0
        across, down = (2, 3) if h >= w else (3, 2)
        bar = min(w / across, h / down) * 0.15
        lean = 0.05  # 해가 비스듬하니 창살도 조금 기운다
        bars = []
        for i in range(1, across):
            x = x0 + w * i / across
            k = min(h * lean, bar)
            bars.append([(x + k - bar / 2, y0 - 4), (x + k + bar / 2, y0 - 4), (x - k + bar / 2, y1 + 4), (x - k - bar / 2, y1 + 4)])
        for i in range(1, down):
            y = y0 + h * i / down
            bars.append(rect(x0 - 4, y - bar / 2, x1 + 4, y + bar / 2))
        lit = m & ~a.shape(*bars)
        line = m & ~a.grow(m, -4)
        a.flat(lit & ~line, body, alpha)
        a.flat(line, rim, 0.95)
    return paint


def slope(high, low):
    """비탈의 바탕: 높은 쪽은 밝고 낮은 쪽은 짙은 납작한 단 넷. 표시(갈매기 줄)는 slope_marks 가 따로 그린다."""
    def paint(a, m, zone, rng):
        b = box_of(m)
        if b is None:
            return
        x0, y0, x1, y1 = b
        px, py = zone.pull[0], -zone.pull[1]
        n = math.hypot(px, py) or 1.0
        px, py = px / n, py / n
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        half = abs(px) * (x1 - x0) / 2 + abs(py) * (y1 - y0) / 2
        steps = 5
        a.push(cx, cy, math.degrees(math.atan2(py, px)))
        for i in range(steps):
            u0, u1 = -half + 2 * half * i / steps, half + 60
            wave = [(u0 + 7 * math.sin(v / 38 + i), v) for v in np.arange(-900, 901, 12)] if i else [(-half - 60, -900), (-half - 60, 900)]
            a.flat(a.shape(wave + [(u1, 900), (u1, -900)]), mix(high, low, i / (steps - 1)), clip=m)
        a.pop()
    return paint


def slope_marks(color, alpha=0.85):
    """내려가는 쪽을 가리키는 갈매기 줄. 가파를수록 촘촘하고 겹이 는다."""
    def paint(a, m, zone):
        b = box_of(m)
        if b is None:
            return
        x0, y0, x1, y1 = b
        px, py = zone.pull[0], -zone.pull[1]
        n = math.hypot(px, py) or 1.0
        steep = n >= 3.0
        px, py = px / n, py / n
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        hu = abs(px) * (x1 - x0) / 2 + abs(py) * (y1 - y0) / 2
        hv = abs(py) * (x1 - x0) / 2 + abs(px) * (y1 - y0) / 2
        gu, gv = (74 if steep else 96), 92
        nu, nv = max(1, round(2 * hu / gu)), max(1, round(2 * hv / gv))
        a.push(cx, cy, math.degrees(math.atan2(py, px)))
        lines = []
        for i in range(nu):
            for j in range(nv):
                u = -hu + 2 * hu * (i + 0.5) / nu
                v = -hv + 2 * hv * (j + (0.5 if nv == 1 else 0.27 if i % 2 else 0.73)) / nv
                for d in ((-9, 9) if steep else (0,)):
                    lines.append([(u + d - 9, v - 18), (u + d + 7, v), (u + d - 9, v + 18)])
        lines = strokes(a, lines, 6.5)
        a.pop()
        a.flat(lines, color, alpha, clip=a.grow(m, -6))
        # 비탈의 둘레: 짧은 점선
        ring = m & ~a.grow(m, -3.4)
        dash = a.shape(*[rect(x, y0 - 5, x + 12, y1 + 5) for x in np.arange(x0 + 4, x1, 24)]) if x1 > x0 else m
        dash_v = a.shape(*[rect(x0 - 5, y, x1 + 5, y + 12) for y in np.arange(y0 + 4, y1, 24)])
        side = a.shape(rect(x0 - 5, y0 + 4, x0 + 5, y1 - 4), rect(x1 - 5, y0 + 4, x1 + 5, y1 - 4))
        a.flat(ring & ((dash & ~side) | (dash_v & side)), color, alpha)
    return paint
