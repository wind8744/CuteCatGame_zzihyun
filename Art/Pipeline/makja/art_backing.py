"""내 고양이의 받침: 주인공 자세 그림의 둘레를 흰 스티커 테두리로 넓힌 그림. 몸 바로 밑에 깔아 바닥과 털의 밝기가 비슷해도 묻히지 않게 한다.

자세 그림(256 px, 발 자리 (128, 252))과 같은 자리에 놓이도록 사방에 PAD 만큼 넓힌 캔버스다. 주인공의 털 셋은 같은 선 그림이라 받침은 하나다
(다르면 멈춘다). 자세 그림이 바뀌면 다시 돌린다: python art_build.py Fx --only HeroBacking
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

from art_kit import ROOT, rgb, sprite

HERO = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art", "Hero")
FURS = ("CheeseTabby", "GreyTabby", "Tuxedo")
POSES = ("Stand", "Happy", "Sleep", "RunBack_L", "RunBack_R", "RunSide_A", "RunSide_B", "ShoveSide", "ShoveBack", "Tearful")
SIZE = 256       # 자세 그림의 한 변
FEET = 4         # 자세 그림의 발 자리 (아래에서, px)
PAD = 12         # 넓힌 여유
EDGE = 7.0       # 테두리의 굵기 (px). 고양이 그림의 먹선(3.8)의 두 배쯤
UP = 4           # 그리는 배율
HALF = 2         # 내는 크기는 절반
WHITE = "#fffdf6"
SAME = 0.02      # 털끼리 둘레가 다른 픽셀의 몫이 이보다 크면 받침을 따로 그려야 한다


class Backing:
    def __init__(self, pose):
        self.pose = pose

    def body(self, fur):
        im = Image.open(os.path.join(HERO, f"SPR_CatHero_{fur}_{self.pose}.png")).convert("RGBA")
        if im.size != (SIZE, SIZE):
            raise SystemExit(f"{fur} {self.pose}: 크기가 다르다 {im.size}")
        return np.asarray(im)[..., 3] > 127

    def render(self):
        bodies = [self.body(f) for f in FURS]
        for fur, b in zip(FURS[1:], bodies[1:]):
            differ = float(np.mean(b != bodies[0])) / max(float(np.mean(bodies[0])), 1e-6)
            if differ > SAME:
                raise SystemExit(f"{self.pose}: {fur} 의 둘레가 {FURS[0]} 와 다르다 ({differ:.3f})")
        body = np.logical_or.reduce(bodies)
        n = SIZE + 2 * PAD
        big = np.zeros((n * UP, n * UP), bool)
        big[PAD * UP:(PAD + SIZE) * UP, PAD * UP:(PAD + SIZE) * UP] = np.kron(body, np.ones((UP, UP), bool))
        # 둘레를 둥글게 넓히고 몸 안의 틈(다리 사이)은 메운다
        grown = ndimage.binary_fill_holes(ndimage.distance_transform_edt(~big) <= EDGE * UP)
        # 절반 크기로 낸다 (50 px = 1 u): 흰 면뿐이라 넉넉하고, 경기 아틀라스가 한 단계 커지지 않는다
        n //= HALF
        a = grown.reshape(n, UP * HALF, n, UP * HALF).mean((1, 3))
        out = np.zeros((n, n, 4), np.uint8)
        out[..., :3] = rgb(WHITE)
        out[..., 3] = np.clip(np.rint(a * 255), 0, 255).astype(np.uint8)
        return Image.fromarray(out, "RGBA")


def register(pose):
    n = SIZE + 2 * PAD
    sprite(f"SPR_HeroBacking_{pose}", "Fx", pivot=(0.5, (FEET + PAD) / n), ppu=100 // HALF)(lambda: Backing(pose))


for _pose in POSES:
    register(_pose)


# ---------- 스티커의 흰 테두리 ----------
# 스티커북의 그림(큰 그림과 귀퉁이의 작은 그림)마다 같은 둘레를 흰 종이로 넓힌 그림을 만든다. 얻은 스티커만 이 종이 위에 붙는다.
# 어떤 그림이 스티커인지는 게임의 StickerPageBuilder.cs 한 곳에 있다. 거기를 고치면 다시 돌린다: python art_build.py UI --only StickerEdge
# 그림마다 크기가 달라도 스티커북에서는 같은 칸에 맞춰지므로 굵기는 그림의 긴 변에 견준다. 절반 크기(50 px = 1 u)로 낸다: 흰 면뿐이라 넉넉하다.

STICKERS = os.path.join(ROOT, "Games", "CatMakja", "Assets", "_Project", "Scripts", "Editor", "StickerPageBuilder.cs")
CATS = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art")
ART = os.path.join(ROOT, "Games", "CatMakja", "Assets", "_Project", "Art")
HERO_FUR = "CheeseTabby"   # 게임의 MakjaViewBuilder.DefaultLook
CAT_POSE = {"Stand": "Stand", "Walk": "RunSide_A", "Happy": "Happy", "Sad": "Tearful", "Sleep": "Sleep"}  # CatLookAsset.GetPicture
EDGE_RATIO = 0.055  # 테두리의 굵기 / 보이는 그림의 긴 변


def sticker_sources():
    """스티커가 쓰는 그림 파일들 (겹치지 않게, 적힌 순서)."""
    import re
    with open(STICKERS, encoding="utf-8") as f:
        rows = re.findall(r'\(StickerId\.\w+, "([^"]+)", (?:"([^"]+)"|null)\)', f.read())
    if not rows:
        raise SystemExit("스티커의 그림 표를 찾지 못했다: " + STICKERS)
    out = []
    for row in rows:
        for ref in row:
            if not ref:
                continue
            if ref.startswith("@"):
                cat, pose = ref[1:].split("/")
                stem = f"SPR_CatHero_{HERO_FUR}" if cat == "Hero" else f"SPR_Cat{cat}"
                path = os.path.join(CATS, cat, f"{stem}_{CAT_POSE[pose]}.png")
            else:
                path = os.path.join(ART, *ref.split("/")) + ".png"
            if path not in out:
                out.append(path)
    return out


def edge_name(path):
    """그 그림의 테두리 이름 (게임의 StickerPageBuilder.EdgeName 과 같은 규칙)."""
    return "SPR_StickerEdge_" + os.path.splitext(os.path.basename(path))[0][len("SPR_"):].replace("_", "")


class StickerEdge:
    def __init__(self, path):
        self.path = path
        self.im = Image.open(path).convert("RGBA")
        body = np.asarray(self.im)[..., 3] > 127
        ys, xs = np.flatnonzero(body.any(1)), np.flatnonzero(body.any(0))
        self.edge = EDGE_RATIO * max(ys[-1] - ys[0] + 1, xs[-1] - xs[0] + 1)
        pad = int(np.ceil(self.edge)) + 3
        w, h = self.im.size
        # 절반으로 줄여도 그림의 가운데가 픽셀 사이에 걸리지 않게 짝수로 맞춘다
        self.size = ((w + 2 * pad + w % 2) // HALF, (h + 2 * pad + h % 2) // HALF)
        self.pad = pad
        self.body = body

    def pivot(self):
        """원래 그림의 가운데가 이 그림의 어디인가 (Unity 식)."""
        w, h = self.im.size
        return ((self.pad + w / 2) / HALF / self.size[0], 1 - (self.pad + h / 2) / HALF / self.size[1])

    def render(self):
        w, h = self.im.size
        k = UP // HALF
        small = np.zeros((self.size[1] * HALF, self.size[0] * HALF), bool)
        small[self.pad:self.pad + h, self.pad:self.pad + w] = self.body
        big = np.kron(small, np.ones((k, k), bool))
        grown = ndimage.binary_fill_holes(ndimage.distance_transform_edt(~big) <= self.edge * k)
        a = grown.reshape(self.size[1], UP, self.size[0], UP).mean((1, 3))
        out = np.zeros((self.size[1], self.size[0], 4), np.uint8)
        out[..., :3] = rgb(WHITE)
        out[..., 3] = np.clip(np.rint(a * 255), 0, 255).astype(np.uint8)
        return Image.fromarray(out, "RGBA")


def register_edge(path):
    e = StickerEdge(path)
    sprite(edge_name(path), "UI", pivot=e.pivot(), ppu=100 // HALF)(lambda: StickerEdge(path))


for _path in sticker_sources():
    register_edge(_path)
