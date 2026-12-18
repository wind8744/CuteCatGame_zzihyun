"""실제 경기 화면의 주인공만 뒷모습으로 바꿔 지금 옆모습과 나란히 놓는다 (비교 그림 한 장 + 움직이는 비교).

python compare.py --frames <영상에서 뽑은 1170 너비 30 fps PNG 폴더> --still <1170×2532 캡처> --tmp <임시 폴더>
왼쪽은 손대지 않은 실제 화면이다. 오른쪽은 다른 장면들에서 모은 빈 바닥으로 주인공을 지우고,
게임의 그림(고리·그림자·깃발·근성 칸·화살)과 뒷모습 그림을 CatView 의 자리 값대로 다시 얹었다.
"""
import argparse
import glob
import json
import math
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(HERE))
from art_kit import ART, font_path  # noqa: E402

U = 143.5            # 화면 px / 유닛 (고리의 너비를 실제 화면과 맞췄다)
K = U / 100
FPS = 30
HOPS, HOP, SQUASH = 6.0, 0.11, 0.08   # SO_CatMotion_Standard 의 Run
FIRST, LAST = 15, 74                  # 혼자 위로 달리는 2초
TOP, BOTTOM = 490, 1850               # HUD 와 스틱 사이


with open(os.path.join(HERE, "RunBackCrown.json"), encoding="utf-8") as _f:
    CROWN = json.load(_f)["crowns"]


def load(path):
    return np.asarray(Image.open(path).convert("RGB")).astype(np.float32)


def ring(a):
    m = np.abs(a - [98, 180, 230]).sum(2) < 45
    m[:1330] = m[1780:] = False
    m[:, :125] = False
    lab, n = ndimage.label(ndimage.binary_dilation(m, iterations=9))
    i = 1 + int(np.argmax(ndimage.sum(m, lab, range(1, n + 1))))
    ys, xs = np.nonzero(m & (lab == i))
    return (xs.min() + xs.max()) / 2, float(ys.max()) - 62


def shift(a, b):
    """b 가 a 보다 아래로 몇 px 밀렸나 (오른쪽 담을 따라 잰다)."""
    s, t = a[600:1700, 1040:1165].mean(2), b[600:1700, 1040:1165].mean(2)
    err = [np.abs(s[:1100 - d] - t[d:]).mean() for d in range(0, 60)]
    return int(np.argmin(err))


def hero_box(cx, cy):
    return int(max(cx - 190, 112)), int(cy - 400), int(cx + 190), int(cy + 82)


def plate(frames, offs, rings):
    """장면마다 주인공·HUD 를 뺀 바닥을 모은 세로로 긴 빈 길. 행 = 화면 y - 밀린 값 + 가장 큰 값."""
    mx = max(offs)
    H, W = frames[0].shape[0] + mx, 1170
    acc, cnt = np.zeros((H, W, 3), np.float32), np.zeros((H, W, 1), np.float32)
    for a, o, (cx, cy) in zip(frames, offs, rings):
        ok = np.zeros(a.shape[:2] + (1,), np.float32)
        ok[TOP:BOTTOM] = 1
        x0, y0, x1, y1 = hero_box(cx, cy)
        ok[y0 - 8:y1 + 8, x0 - 8:x1 + 8] = 0
        y = mx - o
        # 먼저 온 장면을 쓴다 (평균은 1 px 어긋남으로 흐려진다)
        new = ok * (cnt[y:y + a.shape[0]] == 0)
        acc[y:y + a.shape[0]] += a * new
        cnt[y:y + a.shape[0]] += new
    return acc, cnt[..., 0] > 0, mx


def sprite(rel):
    return Image.open(rel if os.path.isabs(rel) else os.path.join(ART, rel)).convert("RGBA")


def paste(im, sp, x, y, px, py, sx=1.0, sy=1.0, deg=0.0, flip=False):
    """피벗 (px, py: 왼쪽 위 기준 그림 px) 이 화면 (x, y) 에 오게 얹는다."""
    if flip:
        sp, px = sp.transpose(Image.FLIP_LEFT_RIGHT), sp.width - px
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    r = int(max(sp.size) * K * 1.5) + 4
    ox, oy = int(x) - r, int(y) - r
    fx, fy = x - ox, y - oy
    # 화면 → 그림의 역변환
    a, b = c / (K * sx), s / (K * sx)
    d, e = -s / (K * sy), c / (K * sy)
    pre = Image.fromarray(np.asarray(sp))
    layer = pre.transform((2 * r, 2 * r), Image.AFFINE, (a, b, px - a * fx - b * fy, d, e, py - d * fx - e * fy), Image.BICUBIC)
    im.alpha_composite(layer, (max(ox, 0), max(oy, 0)), (max(-ox, 0), max(-oy, 0)))


def swap(a, ground, cx, cy, t, left, cats):
    """주인공을 지우고 뒷모습으로 다시 그린다. t = 달린 시간(초), left = 깃발이 오른쪽으로 날리는가."""
    out = a.copy()
    x0, y0, x1, y1 = hero_box(cx, cy)
    out[y0:y1, x0:x1] = ground[y0:y1, x0:x1]
    im = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).convert("RGBA")
    phase = t * HOPS
    k = math.sin(math.pi * (phase % 1.0))
    hop = HOP * k * U
    sx, sy = 1 + SQUASH * (0.5 - k) * .8, 1 - SQUASH * (0.5 - k) * .8
    sh = sprite("Fx/SPR_Shadow_Cat.png")
    rg = sprite("Fx/SPR_TeamRing_Ally.png")
    paste(im, rg, cx, cy, rg.width / 2, rg.height / 2)
    paste(im, sh, cx, cy, sh.width / 2, sh.height / 2)
    feet = cy + 10 - hop
    cat = cats[int(phase) % 2]
    paste(im, cat, cx, feet, 128, 252, sx, sy)
    spot = CROWN["SPR_HeroCheeseTabby_RunBack_" + "LR"[int(phase) % 2]]
    crown = feet - (252 - spot["y"]) * K * sy
    fx = cx + (spot["x"] - 128) * K * sx
    fl = sprite("Props/SPR_FishFlag_%s.png" % "AB"[int(t / .14) % 2])
    paste(im, fl, fx, crown + 0.10 * U, 0.14683 * fl.width, (1 - 0.02564) * fl.height, flip=not left)
    b = 1 if left else -1
    pip = sprite("Fx/SPR_Grit_Empty.png")
    for i in range(3):
        paste(im, pip, cx + b * .95 * U, crown + (.12 + .38 * i) * U, pip.width / 2, pip.height / 2)
    ar = sprite("Fx/SPR_PlayerArrow_Idle.png")
    bob = abs(math.sin(t * 6)) * .08
    paste(im, ar, cx - b * .45 * U, crown - (.3 + bob) * U, ar.width / 2, ar.height, 1.3, 1.3)
    return np.asarray(im.convert("RGB"))


def pair(l, r, width):
    """두 화면을 나란히, 위에 이름표."""
    gap, bar = 40, 130
    W, H = l.shape[1] * 2 + gap, l.shape[0] + bar
    im = Image.new("RGB", (W, H), "#fff6e6")
    im.paste(Image.fromarray(l.astype(np.uint8)), (0, bar))
    im.paste(Image.fromarray(r.astype(np.uint8)), (l.shape[1] + gap, bar))
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(font_path(), 76)
    for s, x in (("지금: 옆모습", l.shape[1] / 2), ("새 그림: 뒷모습", l.shape[1] * 1.5 + gap)):
        d.text((x, bar / 2), s, font=f, fill="#221d25", anchor="mm")
    if width != W:
        im = im.resize((width, int(round(H * width / W / 2)) * 2), Image.LANCZOS)
    return im


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--frames", required=True)
    p.add_argument("--still", required=True)
    p.add_argument("--tmp", required=True)
    o = p.parse_args()
    cats = [sprite(os.path.join(HERE, f"SPR_HeroCheeseTabby_RunBack_{s}.png")) for s in "LR"]
    files = sorted(glob.glob(os.path.join(o.frames, "f*.png")))[FIRST - 1:LAST]
    fr = [load(f) for f in files]
    offs = [0]
    for a, b in zip(fr, fr[1:]):
        offs.append(offs[-1] + shift(a, b))
    rings = [ring(a) for a in fr]
    pl, ok, mx = plate(fr, offs, rings)
    print("밀린 값", offs[-1], "고리", [(round(x), round(y)) for x, y in rings[::8]])

    seq = os.path.join(o.tmp, "pair")
    os.makedirs(seq, exist_ok=True)
    h = fr[0].shape[0]
    xs = ndimage.gaussian_filter1d([r[0] for r in rings], 1)
    ys = ndimage.gaussian_filter1d([r[1] for r in rings], 1)
    for i, a in enumerate(fr):
        y = mx - offs[i]
        g, gk = pl[y:y + h], ok[y:y + h]
        x0, y0, x1, y1 = hero_box(xs[i], ys[i])
        miss = 1 - gk[y0:y1, x0:x1].mean()
        if miss > 0:
            print("빈 바닥이 모자란다", i, round(float(miss), 3))
        r = swap(a, np.where(gk[..., None], g, a), xs[i], ys[i], i / FPS, facing_left(a, xs[i], ys[i]), cats)
        pair(a, r, 1080).save(os.path.join(seq, "p%03d.png" % i))
    out = os.path.join(HERE, "Compare_Run.mp4")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-stream_loop", "2", "-framerate", str(FPS), "-i", os.path.join(seq, "p%03d.png"),
                    "-pix_fmt", "yuv420p", "-crf", "18", "-movflags", "+faststart", out], check=True)

    # 캡처 한 장: 영상에서 모은 바닥을 캡처의 자리에 맞춘다
    a = load(o.still)
    ref = a[500:1200, 130:1160]
    best = min(range(0, pl.shape[0] - 1200), key=lambda y: np.abs(pl[y + 500:y + 1200:7, 130:1160:7] - ref[::7, ::7]).mean())
    print("캡처 맞춤", best, float(np.abs(pl[best + 500:best + 1200, 130:1160] - ref).mean()))
    g = pl[best:best + a.shape[0]]
    gk = ok[best:best + a.shape[0]]
    cx, cy = ring(a)
    # 영상 압축으로 바닥색이 조금 달라진 만큼 되돌린다 (빈 바닥 한 조각의 중앙값)
    g = g + np.median(a[1450:1800, 600:1000] - g[1450:1800, 600:1000], axis=(0, 1))
    r = swap(a, np.where(gk[..., None], g, a), cx, cy, 0.09, facing_left(a, cx, cy), cats)
    pair(a, r, 2380).save(os.path.join(HERE, "Compare_Still.png"))
    Image.fromarray(r).save(os.path.join(o.tmp, "still_back.png"))


def facing_left(a, cx, cy):
    """깃발의 노랑이 주인공의 오른쪽에 있으면 왼쪽을 보는 중이다."""
    b = a[int(cy - 400):int(cy - 190), int(max(cx - 190, 0)):int(cx + 190)]
    ys, xs = np.nonzero(np.abs(b - [255, 209, 84]).sum(2) < 50)
    return len(xs) > 0 and xs.mean() > 190


if __name__ == "__main__":
    main()
