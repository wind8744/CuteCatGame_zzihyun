"""시험: 코드로 그린 머리 대신 서기 그림의 머리를 잘라 옆 달리기 몸에 얹으면 어떤가 (Trial_HeadMix.png).

python trial_mix.py  →  행 = 치즈 태비·나비, 열 = 서기(원본) · 코드 머리 · 서기 머리를 얹은 것 (2배), 오른쪽은 같은 것의 실제 크기.
결론은 버림이다: 얼굴은 서기 그림 그대로지만 앞만 봐서 달리는 쪽이 읽히지 않고, 잘라 낸 가장자리에 꼬리·수염 조각이 남고,
머리 선(ComfyUI)과 몸 선(코드)의 굵기·색이 달라 이어 붙인 티가 난다. 표정(힘주기·슬픔)도 따로 그려 넣어야 한다.
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
import poses as P  # noqa: E402
from art_kit import Art, ROOT, curve, SS, PAD  # noqa: E402

NOW = {"HeroCheeseTabby": ("Hero/SPR_CatHero_CheeseTabby", (131, 154), 1.02), "Nabi": ("Nabi/SPR_CatNabi", (135.5, 160), 1.09)}


def stand(cat):
    return Image.open(os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art", NOW[cat][0] + "_Stand.png")).convert("RGBA")


def cut_head(cat):
    """서기 그림에서 머리만: 코드의 머리 테두리를 그 자리에 놓고 조금 키운 면으로 자른다."""
    c = P.CATS[cat]
    h, f = P.SHAPES[c["shape"]], P.FACE[c["shape"]]
    (cx, cy), k = NOW[cat][1], NOW[cat][2]
    hw, hh = f["head"][0] * k, f["head"][1] * k
    g = Art(256, 256, wob=0)
    g.push(cx, cy)
    m = g.shape(curve(P.skull_pts(hw, hh), True))
    t = P.Turn(hw, 0)
    for side in (-1, 1):
        pts, anchor = P.ear_pts(side, hw, hh, h["ear"], t)
        m |= g.shape(curve(pts) + [anchor])
    g.pop()
    m = g.grow(m, 5.0)
    p = PAD * SS
    m = m[p:-p, p:-p].reshape(256, SS, 256, SS).mean((1, 3))
    a = np.asarray(stand(cat)).astype(np.float32)
    a[..., 3] *= m
    return Image.fromarray(a.astype(np.uint8), "RGBA"), (cx, cy)


def mix(cat):
    s = P.SIDE[P.CATS[cat]["shape"]]
    g = Art(256, 256, seed=5, wob=0.35)
    P.side_body(g, cat, P.RUN_LEGS["A"], P.RUN_TAIL["A"], stretch=1.05)
    im = g.render()
    hd, (cx, cy) = cut_head(cat)
    hd = hd.rotate(-4, Image.BICUBIC, center=(cx, cy), translate=(s["head"][0] - cx, s["head"][1] - cy))
    im.alpha_composite(hd)
    return im


if __name__ == "__main__":
    z, k = 2, .7175
    w = Image.new("RGBA", (256 * z * 3 + 600, 256 * z * 2), "#aaa7b1")
    for j, cat in enumerate(NOW):
        code = Image.open(os.path.join(os.path.dirname(HERE), f"SPR_{cat}_RunSide_A.png")).convert("RGBA")
        for i, im in enumerate((stand(cat), code, mix(cat))):
            w.alpha_composite(im.resize((256 * z, 256 * z), Image.LANCZOS), (i * 256 * z, j * 256 * z))
            w.alpha_composite(im.resize((round(256 * k), round(256 * k)), Image.LANCZOS), (256 * z * 3 + i * 196, j * 256 * z + 160))
    w.convert("RGB").save(os.path.join(HERE, "Trial_HeadMix.png"))
