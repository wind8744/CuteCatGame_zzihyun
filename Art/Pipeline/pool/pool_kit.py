"""로고, 아이콘, 손의 붓: 냥막자의 붓(../makja/art_kit.py)과 주인공의 얼굴(../makja/art_logo.py)을 그대로 가져다 쓴다 (홀인냥도 그렇게 한다).

좌표는 그림 px, y 는 아래로. numpy 와 scipy 가 있어야 한다. 결과는 결정적이다.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "makja"))

from art_kit import INK, PAD, SS, Art, curve, ell, mix, rect  # noqa: E402,F401
from art_logo import HERO, head  # noqa: E402,F401

FONTS = os.path.join(ROOT, "Shared", "com.catgames.ui", "Runtime", "Fonts")
JUA = os.path.join(FONTS, "FNT_Jua.ttf")
FREDOKA = os.path.join(FONTS, "FNT_FredokaOne.ttf")

# 당구대의 색 (pool_table.py 와 같다)
WOOD, WOOD_L, WOOD_D = "#b27a58", "#cc9670", "#8f5b40"
CLOTH, CLOTH_D, CLOTH_N = "#7fb09f", "#6c9e8d", "#5b8d7c"
LEATHER, HOLE, BOARD = "#59423f", "#120e10", "#333d39"
CHALK, FUR, MARK = "#f5f1e4", "#ffc98f", "#ff9f68"
JELLY = "#ff9fa8"


def game_names():
    """지금 게임의 이름 (한국어, 영어). 원천은 GameName.cs 한 곳이다."""
    path = os.path.join(ROOT, "Games", "CatPool", "Assets", "_Project", "Scripts", "Editor", "GameName.cs")
    with open(path, encoding="utf-8") as f:
        code = f.read()
    return tuple(re.search(r'const string ' + key + r' = "([^"]+)"', code).group(1) for key in ("Korean", "English"))


def paw(a, x, y, s, deg=0.0, ol=9.0, fur="#ffffff", reach=0.0):
    """테를 짚은 앞발 (위에서 본다). reach 는 뒤로 보이는 팔의 길이."""
    a.push(x, y, deg, s)
    parts = [ell(0, 0, 46, 38), ell(-27, 20, 19, 22), ell(0, 27, 20, 22), ell(27, 20, 19, 22)]
    if reach:
        parts.append(rect(-38, -reach, 38, 6, 20))
    m = a.put(a.shape(*parts, r=3), fur, ol)
    for k in (-13, 13):
        a.lines([(k, 22), (k, 41)], ol * 0.62, clip=a.grow(m, -ol * 0.3))
    a.pop()


def cue_ball(a, x, y, r, ol=9.0):
    a.put(a.shape(ell(x, y, r)), "#fffdf4", ol)


def star_ball(a, x, y, r, ol=9.0, color="#ff9d95", mark="#c9403f"):
    from art_kit import star
    m = a.put(a.shape(ell(x, y, r)), color, ol)
    a.flat(a.shape(star(x, y, r * 0.62, r * 0.28, 5), r=1.5), mark, clip=m)
