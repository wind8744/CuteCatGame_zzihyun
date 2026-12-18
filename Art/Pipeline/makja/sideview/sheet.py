"""검토용: 여섯 마리의 서기·뒷모습·새 자세 다섯을 한 장에 (Sheet_Poses.png), 옆 달리기 → 밀치기의 움직임 (Run_Six.mp4).

python sheet.py --tmp <임시 폴더>
Sheet_Poses.png: 행 = 고양이, 열 = 서기(원본)·뒷모습(원본)·옆 달리기 두 장·옆 밀치기·위 밀치기·슬픔. 위는 1.5배 (골목 바닥색),
아래는 실제 골목 바닥 위에 그림자와 함께 놓은 것 (기기 화면 1170 px 를 절반으로 볼 때의 크기, 고양이 약 100–180 px).
Run_Six.mp4: 1170 너비 기기 화면의 크기 그대로. 달리기는 두 장을 번갈고 통통 튀는 트윈만 넣었고, 밀치기는 한 장을 늘이지 않고 앞으로 내민다.
"""
import argparse
import math
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
from art_kit import ART, ROOT, font_path  # noqa: E402

K = 1.435     # 1170 너비 화면에서 그림 1 px
NOW = {"HeroCheeseTabby": "Hero/SPR_CatHero_CheeseTabby", "HeroTuxedo": "Hero/SPR_CatHero_Tuxedo", "HeroGreyTabby": "Hero/SPR_CatHero_GreyTabby",
       "Nabi": "Nabi/SPR_CatNabi", "Mochi": "Mochi/SPR_CatMochi", "Kkami": "Kkami/SPR_CatKkami"}
COLS = [("now", "Stand", "서기 (원본)"), ("now", "RunBack_L", "뒷모습 (원본)"), ("new", "RunSide_A", "옆 달리기 A"), ("new", "RunSide_B", "옆 달리기 B"),
        ("new", "ShoveSide", "옆 밀치기"), ("new", "ShoveBack", "위 밀치기"), ("new", "Sad", "슬픔")]
GROUND = "Alley/SPR_AlleyGround_A"
FLOOR = "#aaa7b1"   # 골목 바닥의 평균색


def now(cat, pose):
    return Image.open(os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art", f"{NOW[cat]}_{pose}.png")).convert("RGBA")


def new(cat, pose):
    return Image.open(os.path.join(HERE, f"SPR_{cat}_{pose}.png")).convert("RGBA")


def pic(cat, col):
    return (now if col[0] == "now" else new)(cat, col[1])


def big(im, k, ky=None):
    return im.resize((max(round(im.width * k), 1), max(round(im.height * (ky or k)), 1)), Image.LANCZOS)


def floor(w, h, k, off=0):
    t = big(Image.open(os.path.join(ART, GROUND + ".png")).convert("RGBA"), k)
    im = Image.new("RGBA", (w, h))
    for y in range(0, h, t.height):
        for x in range(-(off % t.width), w, t.width):
            im.paste(t, (x, y))
    return im


def put(im, sp, x, feet, k, hop=0.0, sx=1.0, sy=1.0):
    sh = big(Image.open(os.path.join(ART, "Fx/SPR_Shadow_Cat.png")).convert("RGBA"), k)
    im.alpha_composite(sh, (round(x - sh.width / 2), round(feet - 12 * k / K - sh.height / 2)))
    s = big(sp, k * sx, k * sy)
    im.alpha_composite(s, (round(x - s.width / 2), round(feet - hop - 252 * k * sy)))


def sheet():
    cats = list(NOW)
    c1, head = 384, 44
    k2 = K / 2
    c2w, c2h = 192, 208
    w = c1 * len(COLS)
    h1 = head + c1 * len(cats)
    im = Image.new("RGBA", (w, h1 + head + c2h * 3), FLOOR)
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(font_path(), 26)
    for j, col in enumerate(COLS):
        d.text((j * c1 + c1 / 2, head / 2), col[2], font=f, fill="#3a3540", anchor="mm")
        for i, c in enumerate(cats):
            p = big(pic(c, col), c1 / 256)
            im.alpha_composite(p, (j * c1, head + i * c1))
    d.text((12, h1 + head / 2), "실제 골목 바닥 위 (1170 px 화면을 절반으로 볼 때의 크기. 같은 순서, 한 줄에 두 마리)", font=f, fill="#3a3540", anchor="lm")
    g = floor(w, c2h * 3, k2)
    for i, c in enumerate(cats):
        for j, col in enumerate(COLS):
            put(g, pic(c, col), (i % 2) * (w // 2) + j * c2w + c2w / 2, (i // 2) * c2h + c2h - 14, k2)
    im.paste(g, (0, h1 + head))
    im.convert("RGB").save(os.path.join(HERE, "Sheet_Poses.png"))


def movie(tmp):
    """달리기 1.4초 → 밀치기 0.4초를 두 번. 여섯 마리가 조금씩 어긋나게."""
    cats = list(NOW)
    seq = os.path.join(tmp, "run_six")
    os.makedirs(seq, exist_ok=True)
    sp = {c: (new(c, "RunSide_A"), new(c, "RunSide_B"), new(c, "ShoveSide")) for c in cats}
    fps, loop = 30, 1.8
    for n in range(int(fps * loop * 2)):
        t = n / fps
        g = floor(1170, 960, K, round(n * 20))
        for i, c in enumerate(cats):
            x, feet = 195 + (i % 3) * 390, 440 + (i // 3) * 460
            u = (t + i * .13) % loop
            if u < 1.4:
                ph = u * 6
                k = math.sin(math.pi * (ph % 1))
                put(g, sp[c][int(ph) % 2], x, feet, K, .11 * 143.5 * k, 1 + .064 * (.5 - k), 1 - .064 * (.5 - k))
            else:
                v = (u - 1.4) / .4
                out = 1 - (1 - min(v / .3, 1)) ** 3 if v < .7 else (1 - v) / .3
                put(g, sp[c][2], x + 46 * out, feet, K, 10 * math.sin(math.pi * min(v / .7, 1)))
        g.convert("RGB").save(os.path.join(seq, f"s{n:03d}.png"))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", str(fps), "-i", os.path.join(seq, "s%03d.png"), "-pix_fmt", "yuv420p",
                    "-crf", "18", "-movflags", "+faststart", "-fflags", "+bitexact", "-flags:v", "+bitexact", os.path.join(HERE, "Run_Six.mp4")], check=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--tmp", required=True)
    p.add_argument("--no-movie", action="store_true")
    a = p.parse_args()
    sheet()
    if not a.no_movie:
        movie(a.tmp)
