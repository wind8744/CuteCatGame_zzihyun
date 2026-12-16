"""냥막자 그림 붓: 4배로 그려 줄이고, 굵고 고른 먹선을 두르고, 손으로 그은 듯 아주 조금 흔든다.

좌표는 전부 게임 px (100 = 1 u, y 는 아래로). 결과는 결정적이다 (난수는 시드 고정, PNG 에 시각을 넣지 않는다).
명암·그라데이션은 쓰지 않는다. 면 하나에 색 하나 (Docs/art-style-guide.md).
"""
import glob
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
ART = os.path.join(ROOT, "Games", "CatMakja", "Assets", "_Project", "Art")

SS = 4          # 그리는 배율
PAD = 14        # 캔버스 밖 여유 (먹선과 이어 붙는 무늬가 잘리지 않게)
INK = "#221d25"  # 고양이 그림의 선과 같은 거의 검은색
OL = 3.8        # 바깥선 (256 px 고양이 그림의 선과 같은 굵기)
THIN = 2.2      # 안쪽 선


def rgb(c):
    if isinstance(c, str):
        c = c.lstrip("#")
        return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))
    return tuple(c[:3])


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def font_path():
    for pat in ("Shared/com.catgames.ui/Runtime/Fonts/*Jua*.ttf", "Games/CatVillage/Assets/_Project/Art/Fonts/*Jua*.ttf"):
        hit = sorted(glob.glob(os.path.join(ROOT, pat)))
        if hit:
            return hit[0]
    raise SystemExit("Jua 글꼴을 찾지 못했다")


def english_font_path():
    """영어 화면의 글꼴 (게임이 쓰는 것과 같은 파일)."""
    return os.path.join(ART, "Fonts", "FNT_FredokaOne.ttf")


# ---------- 점 목록 만들기 ----------

def ell(cx, cy, rx, ry=None, n=72, a0=0.0, a1=360.0):
    ry = rx if ry is None else ry
    full = abs(a1 - a0) >= 360
    k = n if full else n + 1
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(k)]


def rect(x0, y0, x1, y1, r=0.0):
    if isinstance(r, (int, float)):
        r = (r, r, r, r)  # 왼위, 오른위, 오른아래, 왼아래
    out = []
    for (cx, cy, rr, a) in ((x0, y0, r[0], 180), (x1, y0, r[1], 270), (x1, y1, r[2], 0), (x0, y1, r[3], 90)):
        if rr <= 0:
            out.append((cx, cy))
            continue
        ox = cx + rr if cx == x0 else cx - rr
        oy = cy + rr if cy == y0 else cy - rr
        out += ell(ox, oy, rr, rr, 10, a, a + 90)
    return out


def curve(pts, closed=False, n=14):
    """점을 지나는 부드러운 곡선 (Catmull-Rom)."""
    p = [np.array(q, float) for q in pts]
    m = len(p)
    out = []
    for i in range(m if closed else m - 1):
        a = p[(i - 1) % m] if closed or i > 0 else 2 * p[0] - p[1]
        b, c = p[i], p[(i + 1) % m]
        d = p[(i + 2) % m] if closed or i + 2 < m else 2 * p[-1] - p[-2]
        for j in range(n):
            t = j / n
            q = 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
            out.append(tuple(q))
    if not closed:
        out.append(tuple(p[-1]))
    return out


def blob(cx, cy, rx, ry, seed, rough=0.12, n=9):
    rng = np.random.default_rng(seed)
    k = 1 + rng.uniform(-rough, rough, n)
    return curve([(cx + rx * k[i] * math.cos(2 * math.pi * i / n), cy + ry * k[i] * math.sin(2 * math.pi * i / n))
                  for i in range(n)], closed=True)


def star(cx, cy, r0, r1, n, rot=-90.0, jitter=0.0, seed=0):
    rng = np.random.default_rng(seed)
    out = []
    for i in range(n * 2):
        r = (r0 if i % 2 == 0 else r1) * (1 + rng.uniform(-jitter, jitter))
        a = math.radians(rot + 180.0 * i / n)
        out.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return out


class Art:
    """그림 한 장. 면(mask)을 만들고 put(먹선 있는 면)·flat(선 없는 면)으로 쌓는다."""

    def __init__(self, w, h, seed=1, wob=0.9, wrap=""):
        self.w, self.h, self.seed, self.wob, self.wrap = w, h, seed, wob, wrap
        self.W, self.H = (w + 2 * PAD) * SS, (h + 2 * PAD) * SS
        self.col = np.zeros((self.H, self.W, 3), np.float32)
        self.a = np.zeros((self.H, self.W), np.float32)
        self.m = np.eye(3)
        self._stack = []

    # 좌표 변환 (기울인 상자 따위를 통째로)
    def push(self, x=0.0, y=0.0, deg=0.0, sx=1.0, sy=None):
        sy = sx if sy is None else sy
        c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
        self._stack.append(self.m)
        self.m = self.m @ np.array([[c * sx, -s * sy, x], [s * sx, c * sy, y], [0, 0, 1]])
        return self

    def pop(self):
        self.m = self._stack.pop()

    def _tx(self, pts):
        p = np.c_[np.asarray(pts, float), np.ones(len(pts))] @ self.m.T
        return p[:, :2]

    def _offsets(self):
        xs = (-self.w, 0, self.w) if "x" in self.wrap else (0,)
        ys = (-self.h, 0, self.h) if "y" in self.wrap else (0,)
        return [(x, y) for x in xs for y in ys]

    # ---------- 면 ----------
    def shape(self, *polys, r=0.0):
        """다각형들의 합집합. r 을 주면 뾰족한 곳을 그 반지름으로 둥글린다."""
        im = Image.new("L", (self.W, self.H), 0)
        d = ImageDraw.Draw(im)
        for pts in polys:
            p = self._tx(pts)
            for ox, oy in self._offsets():
                q = [((x + ox + PAD) * SS, (y + oy + PAD) * SS) for x, y in p]
                d.polygon(q, fill=255)
        m = np.asarray(im) > 0
        return self._round(m, r) if r > 0 else m

    def line(self, pts, w, closed=False):
        """굵기 w 의 둥근 끝 선."""
        im = Image.new("L", (self.W, self.H), 0)
        d = ImageDraw.Draw(im)
        p = self._tx(pts)
        if closed:
            p = np.vstack([p, p[:1]])
        rr = w * SS / 2
        for ox, oy in self._offsets():
            q = [((x + ox + PAD) * SS, (y + oy + PAD) * SS) for x, y in p]
            for (x0, y0), (x1, y1) in zip(q, q[1:]):
                dx, dy = x1 - x0, y1 - y0
                n = math.hypot(dx, dy) or 1.0
                nx, ny = -dy / n * rr, dx / n * rr
                d.polygon([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)], fill=255)
            for x, y in q:
                d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=255)
        return np.asarray(im) > 0

    def text(self, s, cx, cy, size, font=None):
        """글자 면 (가운데 맞춤). 숫자와 로고에만 쓴다. font 를 안 주면 Jua 다."""
        f = ImageFont.truetype(font or font_path(), int(size * SS))
        im = Image.new("L", (self.W, self.H), 0)
        x0, y0, x1, y1 = f.getbbox(s)
        tmp = Image.new("L", (x1 - x0 + 8, y1 - y0 + 8), 0)
        ImageDraw.Draw(tmp).text((4 - x0, 4 - y0), s, font=f, fill=255)
        deg = -math.degrees(math.atan2(self.m[1, 0], self.m[0, 0]))
        if abs(deg) > 0.01:
            tmp = tmp.rotate(deg, Image.BICUBIC, expand=True)
        c = self._tx([(cx, cy)])[0]
        im.paste(tmp, (int(round((c[0] + PAD) * SS - tmp.width / 2)), int(round((c[1] + PAD) * SS - tmp.height / 2))), tmp)
        return np.asarray(im) > 127

    @staticmethod
    def _box(m, pad):
        ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
        if len(ys) == 0:
            return None
        return (max(ys[0] - pad, 0), min(ys[-1] + pad + 1, m.shape[0]), max(xs[0] - pad, 0), min(xs[-1] + pad + 1, m.shape[1]))

    def grow(self, m, px):
        """면을 px 만큼 키운다 (음수면 줄인다)."""
        k = int(math.ceil(abs(px) * SS)) + 2
        b = self._box(m, k)
        if b is None or px == 0:
            return m
        y0, y1, x0, x1 = b
        c = m[y0:y1, x0:x1]
        out = np.zeros_like(m)
        if px > 0:
            out[y0:y1, x0:x1] = ndimage.distance_transform_edt(~c) <= px * SS
        else:
            out[y0:y1, x0:x1] = ndimage.distance_transform_edt(np.pad(c, 1, mode="edge"))[1:-1, 1:-1] > -px * SS
        return out

    def _round(self, m, r):
        return self.grow(self.grow(self.grow(self.grow(m, -r), r), r * 0.6), -r * 0.6)

    # ---------- 쌓기 ----------
    def flat(self, m, color, alpha=1.0, clip=None):
        if clip is not None:
            m = m & clip
        b = self._box(m, 0)
        if b is None:
            return m
        y0, y1, x0, x1 = b
        mm = m[y0:y1, x0:x1]
        c = np.array(rgb(color), np.float32)
        col, a = self.col[y0:y1, x0:x1], self.a[y0:y1, x0:x1]
        if alpha >= 1:
            col[mm] = c
            a[mm] = 1.0
        else:
            a0 = a[mm]
            an = alpha + a0 * (1 - alpha)
            col[mm] = (c * alpha + col[mm] * (a0 * (1 - alpha))[:, None]) / an[:, None]
            a[mm] = an
        return m

    def put(self, m, color, ol=OL, ink=INK, clip=None):
        """먹선을 두른 면. 선은 면의 경계에 반쯤 걸친다."""
        if clip is not None:
            m = m & clip
        if ol > 0:
            self.flat(self.grow(m, ol * 0.6), ink)
            self.flat(self.grow(m, -ol * 0.4), color)
        else:
            self.flat(m, color)
        return m

    def erase(self, m):
        self.a[m] = 0.0

    def lines(self, pts, w=THIN, ink=INK, clip=None, closed=False, alpha=1.0):
        self.flat(self.line(pts, w, closed), ink, alpha, clip)

    # ---------- 마무리 ----------
    def render(self, scale=1):
        """scale=2 면 같은 그림을 두 배 크기로 낸다 (로고·앱 아이콘)."""
        prem = np.dstack([self.col * self.a[..., None], self.a * 255.0])
        if self.wob > 0:
            rng = np.random.default_rng(self.seed * 7919 + 13)
            sig = 13 * SS
            mode = "wrap" if self.wrap == "xy" else "nearest"
            dx, dy = (ndimage.gaussian_filter(rng.standard_normal((self.H, self.W)).astype(np.float32), sig, mode=mode)
                      for _ in range(2))
            k = self.wob * SS / max(float(np.std(dx)), 1e-6) * 0.6
            yy, xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32)
            # 이어 붙는 쪽의 가장자리에서는 흔들지 않는다
            t = np.ones((self.H, self.W), np.float32)
            for ax, g, n in (("x", xx, self.w), ("y", yy, self.h)):
                if ax in self.wrap:
                    e = np.minimum(g / SS - PAD, n + PAD - g / SS)
                    t *= np.clip(e / 14.0, 0, 1)
            prem = np.dstack([ndimage.map_coordinates(prem[..., i], [yy + dy * k * t, xx + dx * k * t], order=1, mode="nearest")
                              for i in range(4)])
        p = PAD * SS
        prem = prem[p:self.H - p, p:self.W - p]
        k = SS // scale
        prem = prem.reshape(self.h * scale, k, self.w * scale, k, 4).mean((1, 3))
        a = prem[..., 3:4]
        col = np.where(a > 0, prem[..., :3] / np.maximum(a / 255.0, 1e-6), 0)
        return Image.fromarray(np.clip(np.rint(np.dstack([col, a])), 0, 255).astype(np.uint8), "RGBA")


# ---------- 그림 모음 ----------

SPRITES = {}  # 이름 → (만드는 함수, 묶음, 들여오기 값)


def sprite(name, group, pivot=(0.5, 0.5), border=None, tiled=False, ppu=100):
    """그림 한 장을 등록한다. pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px."""
    def deco(fn):
        if name in SPRITES:
            raise SystemExit(f"이름이 겹친다: {name}")
        SPRITES[name] = dict(fn=fn, group=group, pivot=pivot, border=border, tiled=tiled, ppu=ppu)
        return fn
    return deco
