"""검토용: 여섯 마리를 서기 그림과 나란히 (Sheet_RunBack.png), 맵 바닥 위 실제 크기 (Sheet_Grounds.png), 달리는 2초 (RunBack_Six.mp4).

python sheet.py --tmp <임시 폴더>
"""
import argparse
import math
import os
import subprocess
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
from art_kit import ART, ROOT  # noqa: E402

K = 1.435     # 1170 너비 화면에서 그림 1 px
NOW = {"HeroCheeseTabby": "Hero/SPR_CatHero_CheeseTabby", "HeroGreyTabby": "Hero/SPR_CatHero_GreyTabby", "HeroTuxedo": "Hero/SPR_CatHero_Tuxedo",
       "Nabi": "Nabi/SPR_CatNabi", "Mochi": "Mochi/SPR_CatMochi", "Kkami": "Kkami/SPR_CatKkami"}
GROUNDS = ["Alley/SPR_AlleyGround_A", "Living/SPR_LivingGround_A", "Market/SPR_MarketGround_A", "Rooftop/SPR_RooftopGround_A"]


def now(cat, pose):
    return Image.open(os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art", f"{NOW[cat]}_{pose}.png")).convert("RGBA")


def back(cat, step):
    return Image.open(os.path.join(HERE, f"SPR_{cat}_RunBack_{step}.png")).convert("RGBA")


def big(im, k, ky=None):
    return im.resize((round(im.width * k), round(im.height * (ky or k))), Image.LANCZOS)


def floor(rel, w, h, off=0):
    t = big(Image.open(os.path.join(ART, rel + ".png")).convert("RGBA"), K)
    im = Image.new("RGBA", (w, h))
    for y in range(-t.height + off % t.height, h, t.height):
        for x in range(0, w, t.width):
            im.paste(t, (x, y))
    return im


def put(im, sp, x, feet, hop=0.0, sx=1.0, sy=1.0):
    sh = big(Image.open(os.path.join(ART, "Fx/SPR_Shadow_Cat.png")).convert("RGBA"), K)
    im.alpha_composite(sh, (round(x - sh.width / 2), round(feet - 12 - sh.height / 2)))
    s = big(sp, K * sx, K * sy)
    im.alpha_composite(s, (round(x - s.width / 2), round(feet - hop - 252 * K * sy)))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tmp", required=True)
    tmp = p.parse_args().tmp
    cats = list(NOW)
    W = Image.new("RGB", (6 * 400, 4 * 400), "#aaa7b1")
    for i, c in enumerate(cats):
        for j, im in enumerate((now(c, "Stand"), now(c, "Walk"), back(c, "L"), back(c, "R"))):
            im = im.resize((400, 400), Image.LANCZOS)
            W.paste(im, (i * 400, j * 400), im)
    W.save(os.path.join(HERE, "Sheet_RunBack.png"))

    W = Image.new("RGBA", (6 * 320, 4 * 330))
    for j, gr in enumerate(GROUNDS):
        f = floor(gr, W.width, 330)
        for i, c in enumerate(cats):
            put(f, back(c, "LR"[(i + j) % 2]), i * 320 + 160, 310)
        W.paste(f, (0, j * 330))
    W.convert("RGB").save(os.path.join(HERE, "Sheet_Grounds.png"))

    seq = os.path.join(tmp, "six")
    os.makedirs(seq, exist_ok=True)
    sp = {c: (back(c, "L"), back(c, "R")) for c in cats}
    for n in range(60):
        t = n / 30
        f = floor(GROUNDS[0], 1170, 960, round(n * 22))
        for i, c in enumerate(cats):
            ph = t * 6 + (i % 3) * .31 + (i // 3) * .17
            k = math.sin(math.pi * (ph % 1))
            put(f, sp[c][int(ph) % 2], 195 + (i % 3) * 390, 440 + (i // 3) * 460, .11 * 143.5 * k, 1 + .064 * (.5 - k), 1 - .064 * (.5 - k))
        f.convert("RGB").save(os.path.join(seq, f"s{n:03d}.png"))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", "30", "-i", os.path.join(seq, "s%03d.png"), "-pix_fmt", "yuv420p",
                    "-crf", "18", "-movflags", "+faststart", os.path.join(HERE, "RunBack_Six.mp4")], check=True)


if __name__ == "__main__":
    main()
