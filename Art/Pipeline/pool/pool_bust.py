"""윗몸: 구멍 속에 앉은 고양이 (보통 얼굴과 기뻐하는 얼굴), 칠판의 얼굴, 자리를 고를 때 구멍마다 앉아 보는 작은 고양이.

공통 고양이의 그림 (Shared 의 SPR_Cat*_Stand, *_Happy) 에서 자른다. 어디까지가 윗몸인지는 PoolLooksBuilder.cs 의 표를 읽는다: 원본은 그 한 곳이다.
앉은 고양이의 앞 테는 잘린 줄의 가운데만 가리고, 칠판과 빈 구멍에는 그 테도 없다. 그래서 아래를 둥글리고 새로 잘린 데를 먹선으로 닫는다.
"""
import os
import re

import numpy as np
from PIL import Image
from scipy import ndimage

from pool_kit import ROOT
from pool_pen import INK, SMOOTH

ART = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art")
BUILDER = os.path.join(ROOT, "Games", "CatPool", "Assets", "_Project", "Scripts", "Editor", "PoolLooksBuilder.cs")

# 아래를 둥글리는 타원들: 가운데의 높이와 바닥의 높이 (잘린 줄에서 위로), 가로의 반 (보이는 폭의 반에 대한 몫).
# 가슴은 모두 같다. 모찌의 그림은 턱이 몸에 묻혀 있어, 볼을 둥글게 마무리하는 타원이 하나 더 있다: 없으면 볼이 테의 바깥에서 일자로 끊긴다.
CHEST = (26.0, -14.0, 0.72)
CATS = {
    "Cheese": ("Hero/SPR_CatHero_CheeseTabby_", "HeroCalm", "HeroGlad", [CHEST]),
    "Tuxedo": ("Hero/SPR_CatHero_Tuxedo_", "HeroCalm", "HeroGlad", [CHEST]),
    "Grey": ("Hero/SPR_CatHero_GreyTabby_", "HeroCalm", "HeroGlad", [CHEST]),
    "Mochi": ("Mochi/SPR_CatMochi_", "Mochi", "Mochi", [(58.0, 18.0, 1.0), (26.0, -20.0, 0.58)]),
    "Nabi": ("Nabi/SPR_CatNabi_", "Nabi", "Nabi", [CHEST]),
    "Kkami": ("Kkami/SPR_CatKkami_", "Kkami", "Kkami", [CHEST]),
}

# 먹선의 굵기 (공통 그림의 픽셀). 그 그림의 겉선과 같다.
LINE = 4.5


def heads():
    """PoolLooksBuilder.cs 의 윗몸의 표: 한가운데, 잘린 줄, 폭의 반, 귀 끝, 외곽의 점들 (왼아래에서, y 는 위로)."""
    with open(BUILDER, encoding="utf-8") as f:
        code = f.read()
    found = {}
    for name, body in re.findall(r"Head (\w+) = new Head\(([^()]+)\);", code):
        numbers = [float(x.strip().rstrip("f")) for x in body.split(",")]
        found[name] = (*numbers[:4], list(zip(numbers[4::2], numbers[5::2])))
    return found


HEADS = heads()


def inside(points, xs, ys):
    """점들을 이은 외곽의 안인가."""
    found = np.zeros(xs.shape, bool)
    for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
        if ay == by:
            continue
        found ^= ((ay > ys) != (by > ys)) & (xs < (bx - ax) * (ys - ay) / (by - ay) + ax)
    return found


def load(name, is_glad):
    picture, calm, glad, _ = CATS[name]
    return Image.open(os.path.join(ART, picture + ("Happy" if is_glad else "Stand") + ".png")).convert("RGBA"), HEADS[glad if is_glad else calm]


def corners(name, is_glad):
    """그림에서 잘라 쓰는 네모 (왼쪽, 아래, 오른쪽, 위)."""
    im, (middle, cut, half, _, points) = load(name, is_glad)
    alpha = np.asarray(im)[::-1, :, 3] > 0
    ys, xs = np.nonzero(alpha & inside(points, *np.meshgrid(np.arange(im.width) + 0.5, np.arange(im.height) + 0.5)))
    return max(0, int(xs.min()) - 4), max(0, int(ys.min()) - 4), min(im.width, int(xs.max()) + 5), min(im.height, int(ys.max()) + 5)


def bust(name, is_glad):
    im, (middle, cut, half, _, points) = load(name, is_glad)
    large = im.resize((im.width * SMOOTH, im.height * SMOOTH), Image.BICUBIC)
    data = np.asarray(large)[::-1].astype(float)
    xs, ys = np.meshgrid((np.arange(large.width) + 0.5) / SMOOTH, (np.arange(large.height) + 0.5) / SMOOTH)
    solid = data[..., 3] > 127
    above = CATS[name][3]
    chest = ys >= cut + above[0][0]
    for middle_at, low, share in above:
        chest |= ((xs - middle) / (half * share)) ** 2 + ((ys - cut - middle_at) / (middle_at - low)) ** 2 <= 1
    kept = inside(points, xs, ys) & chest
    away = ndimage.distance_transform_edt(~(solid & ~kept)) / SMOOTH
    edge = kept & solid & (away <= LINE)
    data[edge] = (*INK[:3], 255)
    data[~kept, 3] = 0

    # 투명한 곳에 다른 색이 남으면 줄일 때 가장자리에 번진다
    data[data[..., 3] == 0, :3] = INK[:3]
    cover = data[..., 3:] / 255
    mean = lambda a: a.reshape(im.height, SMOOTH, im.width, SMOOTH, -1).mean((1, 3))
    alpha = mean(cover)
    color = np.where(alpha > 0, mean(data[..., :3] * cover) / np.maximum(alpha, 1e-6), np.array(INK[:3], float))
    small = np.concatenate([color, alpha * 255], -1).round().clip(0, 255).astype(np.uint8)[::-1]
    left, bottom, right, top = corners(name, is_glad)
    return Image.fromarray(small, "RGBA").crop((left, im.height - top, right, im.height - bottom))


def entry(name, is_glad):
    """피벗은 잘린 줄의 한가운데고 한 픽셀이 1 이다: 표의 수로 자리와 크기를 정할 수 있다."""
    _, (middle, cut, *_) = load(name, is_glad)
    left, bottom, right, top = corners(name, is_glad)
    return {"name": "SPR_Bust_" + name + ("Glad" if is_glad else ""), "group": "Busts", "pivot": [(middle - left) / (right - left), (cut - bottom) / (top - bottom)], "ppu": 1, "draw": lambda: bust(name, is_glad)}


SPRITES = [entry(name, is_glad) for name in CATS for is_glad in (False, True)]
