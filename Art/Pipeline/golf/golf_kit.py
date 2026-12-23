"""고양이 골프 그림의 바탕: 냥막자의 붓(../makja/art_kit.py)을 그대로 가져다 쓰고, 이 게임의 경로와 그림 목록만 따로 둔다.

좌표는 그림 px (100 = 1 u, y 는 아래로). 결과는 결정적이다.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "makja"))

from art_kit import INK, OL, PAD, SS, THIN, Art, blob, curve, ell, mix, rect, rgb, star  # noqa: E402,F401
from art_alley import CREAM, fish_body, paw  # noqa: E402,F401

GAME = os.path.join(ROOT, "Games", "CatGolf", "Assets", "_Project")
ART = os.path.join(GAME, "Art")
HOLES = os.path.join(GAME, "Scripts", "Editor", "Data", "Holes")
TUNING = os.path.join(GAME, "Scripts", "Editor", "Data", "ShotTuning.txt")
CATS = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art")
FONTS = os.path.join(ROOT, "Shared", "com.catgames.ui", "Runtime", "Fonts")
JUA = os.path.join(FONTS, "FNT_Jua.ttf")
FREDOKA = os.path.join(FONTS, "FNT_FredokaOne.ttf")
TABLE = os.path.join(HERE, "GolfArt.json")

CREAM_D = "#e9d8bc"

# 분홍은 "덮치기" 하나만 뜻한다. 다른 그림에 이 색을 쓰지 않는다.
PINK, PINK_D, PINK_L = "#ff5c93", "#bf1d59", "#ffd0e0"

# 주인공의 털 (자세 그림에서 읽은 색): 바탕, 무늬, 발자국에 쓰는 짙은 색
FURS = {
    "CheeseTabby": dict(fur="#ffd9ae", mark="#ff9f68", foot="#f08a3c", rim="#7a3d14"),
    "GreyTabby": dict(fur="#b9bac2", mark="#7d7d8a", foot="#7f8796", rim="#33363f"),
    "Tuxedo": dict(fur="#2b2a33", mark="#454452", foot="#45424f", rim="#fff6e3"),
}

SPRITES = {}  # 이름 → 만드는 함수와 들여오기 값


def sprite(name, group, pivot=(0.5, 0.5), border=None, tiled=False, ppu=100, note=None):
    """그림 한 장을 등록한다. ppu 200 이면 같은 좌표로 그려 두 배로 낸다 (작은 놀이 그림).
    pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px (나온 그림의 px)."""
    def deco(fn):
        if name in SPRITES:
            raise SystemExit(f"이름이 겹친다: {name}")
        SPRITES[name] = dict(fn=fn, group=group, pivot=pivot, border=border, tiled=tiled, ppu=ppu, note=note)
        return fn
    return deco


def halo(a, m, px):
    """면을 px 만큼 키우고 사이에 남는 바늘구멍을 메운다 (발바닥 둘레의 테)."""
    return a.grow(a.grow(m, px + 2.5), -2.5)


def draw(name):
    s = SPRITES[name]
    return s["fn"]().render(scale=s["ppu"] // 100)
