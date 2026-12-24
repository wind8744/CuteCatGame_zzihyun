"""실제 화면처럼 합친 견본. 게임에 넣는 파일이 아니다.

  python golf_review.py OUT_DIR [--out DIR]     DIR 은 golf_build.py --out 과 같다. 시트는 golf_sheets.py

카메라는 폭 9 u, 높이 17.6 u 가운데 큰 쪽에 맞추고 방의 가운데를 본다 (게임의 HoleFraming 은 화면 글자 사이에 방을 놓아 자리가 조금 다르다). 그리는 차례는 표시, 고양이, 화살, 공이다.
미리보기의 선은 견본에서만 쓰는 간단한 셈(감속과 벽의 튕김)이고, 고양이의 길은 손으로 적었다. 규칙의 답이 아니다.
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

import golf_kit
import hole_text
from courses import backdrop_of
from golf_kit import CATS, FREDOKA, INK, JUA, rgb

ROWS = {}
TUNING = hole_text.tuning()
FUR = "CheeseTabby"


def read_table():
    with open(golf_kit.TABLE, encoding="utf-8") as f:
        ROWS.update((r["name"], r) for r in json.load(f)["sprites"])


def roll(hole, x, y, deg, reach, air=0.0):
    """공의 길 (60 Hz). air 초 동안은 낮은 것을 넘는다."""
    v = math.sqrt(2 * TUNING["RollDecel"] * reach)
    dx, dy, out, r = math.cos(math.radians(deg)), math.sin(math.radians(deg)), [(x, y)], TUNING["BallRadius"] + TUNING["WallHalfThickness"]
    k, turns = 0, []
    while v > 0.02 and len(out) < 900:
        for _ in range(4):
            nx, ny = x + dx * v / 240, y + dy * v / 240
            for w in hole.walls:
                if not w.high and k < air * 60:
                    continue
                lx, ly = w.x2 - w.x1, w.y2 - w.y1
                t = max(0, min(1, ((nx - w.x1) * lx + (ny - w.y1) * ly) / (lx * lx + ly * ly)))
                gx, gy = nx - w.x1 - t * lx, ny - w.y1 - t * ly
                d = math.hypot(gx, gy)
                into = dx * gx + dy * gy
                if d < r and into < 0:
                    gx, gy, into = gx / d, gy / d, into / d
                    vx, vy = v * (dx - (1 + TUNING["WallBounce"]) * into * gx), v * (dy - (1 + TUNING["WallBounce"]) * into * gy)
                    v = math.hypot(vx, vy)
                    dx, dy = vx / v, vy / v
                    turns.append(len(out))
                    nx, ny = x, y
            x, y = nx, ny
        v -= TUNING["RollDecel"] / 60
        out.append((x, y))
        k += 1
    return out, turns


def length(path):
    return sum(math.dist(a, b) for a, b in zip(path, path[1:]))


def spaced(path, gap):
    """길 위의 고른 자리와 그 방향."""
    out, left = [], gap
    for a, b in zip(path, path[1:]):
        d = math.dist(a, b)
        while d > 0 and left <= d:
            t = left / d
            a = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            out.append((a, math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))))
            d, left = math.dist(a, b), gap
        left -= d
    return out


class Screen:
    def __init__(self, w, h, hole):
        self.w, self.h, self.hole = w, h, hole
        units = max(9 * h / w, 17.6)
        self.u = h / units
        x0, y0, x1, y1 = hole.bounds()
        self.cx, self.cy = (x0 + x1) / 2, (y0 + y1) / 2
        self.pt = min(w / 390, h / 693)  # 화면 글자와 단추의 1 pt
        self.im = Image.new("RGBA", (w, h))
        self.tile(backdrop_of(hole.number))
        self.put(f"SPR_Hole_{hole.number:02d}", 0, 0)

    def px(self, x, y):
        return self.w / 2 + (x - self.cx) * self.u, self.h / 2 - (y - self.cy) * self.u

    def art(self, name):
        r = ROWS[name]
        return Image.open(os.path.join(golf_kit.ART, r["group"], name + ".png")).convert("RGBA"), r["pivot"], r["ppu"]

    def paste(self, im, pivot, px, py, scale, deg=0.0, alpha=1.0, flip=False):
        """피벗을 (px, py) 에 두고 scale 배로 놓는다. deg 는 반시계."""
        if flip:
            im, pivot = im.transpose(Image.FLIP_LEFT_RIGHT), (1 - pivot[0], pivot[1])
        pvx, pvy = pivot[0] * im.width, (1 - pivot[1]) * im.height
        size = (max(1, round(im.width * scale)), max(1, round(im.height * scale)))
        im = im.resize(size, Image.LANCZOS)
        pvx, pvy = pvx * scale, pvy * scale
        if abs(deg) > 0.01:
            w, h = im.size
            t = math.radians(deg)
            im = im.rotate(deg, Image.BICUBIC, expand=True)
            ox, oy = pvx - w / 2, pvy - h / 2
            pvx = im.width / 2 + ox * math.cos(t) + oy * math.sin(t)
            pvy = im.height / 2 - ox * math.sin(t) + oy * math.cos(t)
        if alpha < 1:
            im.putalpha(im.getchannel("A").point(lambda v: int(v * alpha)))
        layer = Image.new("RGBA", self.im.size)
        layer.paste(im, (round(px - pvx), round(py - pvy)))
        self.im = Image.alpha_composite(self.im, layer)

    def put(self, name, x, y, deg=0.0, k=1.0, alpha=1.0):
        im, pivot, ppu = self.art(name)
        self.paste(im, pivot, *self.px(x, y), self.u / ppu * k, deg, alpha)

    def cat(self, pose, x, y, who=f"Hero/SPR_CatHero_{FUR}", k=0.9, deg=0.0, flip=False, shadow=True):
        if shadow:
            self.put("SPR_Cat_Shadow", x, y + 0.02, k=k)
        im = Image.open(os.path.join(CATS, f"{who}_{pose}.png")).convert("RGBA")
        self.paste(im, (0.5, 4 / 256), *self.px(x, y), self.u / 100 * k, deg, flip=flip)

    def tile(self, name):
        im, _, ppu = self.art(name)
        n = round(im.width * self.u / ppu)
        im = im.resize((n, n), Image.LANCZOS)
        ox, oy = self.px(0, 0)
        for x in range(int(ox % n) - n, self.w, n):
            for y in range(int(oy % n) - n, self.h, n):
                self.im.paste(im, (x, y))

    def dim(self, alpha):
        self.im = Image.alpha_composite(self.im, Image.new("RGBA", self.im.size, (*rgb(INK), int(255 * alpha))))

    # ---------- 미리보기 ----------
    def feet(self, path):
        for i, ((x, y), deg) in enumerate(spaced(path, 0.42)):
            s = 0.15 if i % 2 else -0.15
            t = math.radians(deg + 90)
            self.put(f"SPR_PawPrint_{FUR}", x + s * math.cos(t), y + s * math.sin(t), deg - 90)

    def dots(self, path, gap=0.36):
        for (x, y), _ in spaced(path, gap):
            self.put("SPR_Aim_Dot", x, y)

    def paws(self, path):
        """덮칠 수 있는 구간: 흰 점 대신 발바닥. 처음 되는 곳은 크다."""
        self.put("SPR_Pounce_Paw", *path[0], k=0.88)
        for (x, y), _ in spaced(path, 0.46):
            self.put("SPR_Pounce_Paw", x, y, k=0.56)

    def trail(self, path):
        for (x, y), deg in spaced(path, 0.64):
            self.put("SPR_Trail_Chalk", x, y, deg)

    def stretch(self, name, x0, y0, x1, y1, scale):
        """화면 px 의 두 자리 사이에 띠를 늘인다."""
        im, _, _ = self.art(name)
        n = math.hypot(x1 - x0, y1 - y0) / scale
        im = im.resize((max(1, round(n)), im.height))
        self.paste(im, (0.5, 0.5), (x0 + x1) / 2, (y0 + y1) / 2, scale, -math.degrees(math.atan2(y1 - y0, x1 - x0)))

    def arrow(self, path, land):
        (x0, y0), (x1, y1) = path[0], path[-1]
        self.stretch("SPR_Arrow_Shaft", *self.px(x0, y0), *self.px(x1, y1), self.u / 200)
        self.put("SPR_Arrow_Head", x1, y1, math.degrees(math.atan2(y1 - y0, x1 - x0)))
        self.put("SPR_Arrow_Landing", *land)

    def pull(self, dx, dy, at, hand=True):
        """당기는 손가락 (pt)."""
        x0, y0 = at[0] * self.w, at[1] * self.h
        x1, y1 = x0 + dx * self.pt, y0 + dy * self.pt
        k = self.pt / 200 * 43
        self.stretch("SPR_Pull_Line", x0, y0, x1, y1, k)
        for name, x, y in (("SPR_Pull_Origin", x0, y0), ("SPR_Pull_Knob", x1, y1)) + ((("SPR_Guide_Hand", x1, y1),) if hand else ()):
            im, pivot, _ = self.art(name)
            self.paste(im, pivot, x, y, k)

    def ball(self, x, y, deg=90.0, frame=0, lift=0.0):
        self.put("SPR_Ball_Shadow", x + 0.03, y - 0.13)
        self.put(f"SPR_BallBell_Roll{frame}", x, y + lift, deg - 90, 1 + lift * 0.6)

    # ---------- HUD ----------
    def ui(self, name, x, y, k=1.0, anchor=None):
        im, pivot, _ = self.art(name)
        self.paste(im, anchor or pivot, x, y, self.pt / 3 * k)

    def plate(self, x0, x1, y, tall=34):
        im, _, _ = self.art("SPR_Hud_Plate")
        b = 38
        w, h = round((x1 - x0) * 3), round(tall * 3)
        out = Image.new("RGBA", (w, h))
        xs, ys = (0, b, im.width - b, im.width), (0, b, im.height - b, im.height)
        xd, yd = (0, b, w - b, w), (0, b, h - b, h)
        for i in range(3):
            for j in range(3):
                piece = im.crop((xs[i], ys[j], xs[i + 1], ys[j + 1])).resize((xd[i + 1] - xd[i], yd[j + 1] - yd[j]))
                out.paste(piece, (xd[i], yd[j]))
        self.paste(out, (0, 0.5), x0 * self.pt, y, self.pt / 3)

    def text(self, s, x, y, size, font=JUA, anchor="mm"):
        f = ImageFont.truetype(font, round(size * self.pt))
        ImageDraw.Draw(self.im).text((x * self.pt, y), s, font=f, fill=INK, anchor=anchor)

    def hud(self, name, strokes):
        pt, w = self.pt, self.w / self.pt
        y = (66 if self.h / self.w > 1.9 else 30) * pt
        self.plate(26, 176, y)
        self.ui("SPR_Hud_HoleBadge", 32 * pt, y, 1.1)
        self.text(str(self.hole.number), 32, y + 0.5 * pt, 19, FREDOKA)
        self.text(name, 113, y, 18)
        self.plate(184, 256, y)
        self.ui("SPR_Hud_Strokes", 209 * pt, y, 0.94)
        self.text(str(strokes), 239, y + 0.5 * pt, 21, FREDOKA)
        self.plate(262, 326, y)
        self.ui("SPR_Hud_Par", 283 * pt, y, 0.94)
        self.text(str(self.hole.par), 309, y + 0.5 * pt, 21, FREDOKA)
        self.ui("SPR_PauseButton_Normal", (w - 34) * pt, y, 0.94)
        self.ui("SPR_RestartButton_Normal", (w - 44) * pt, self.h - (62 if self.h / self.w > 1.9 else 34) * pt, 1.12)

    def stage(self):
        h = self.hole
        wheels = "_Wheels" if h.number >= 28 else ""
        for z in h.zones:
            if z.kind == "nip":
                self.put("SPR_Catnip_Patch", z.values[0], z.values[1], k=z.values[2] / 0.5)
        for spots, who in ((h.nabis, "Nabi"), (h.kkamis, "Kkami")):
            for x, y, r, deg, _ in spots:
                self.put(f"SPR_{who}_Ring", x, y, k=r / 0.5)
                t = math.radians(deg)
                for i in range(3):
                    d = r + 0.35 + i * 0.5
                    self.put(f"SPR_{who}_Print", x + d * math.cos(t), y + d * math.sin(t), deg - 90)
        for x0, y0, x1, y1, deg in h.boxes:
            self.put(f"SPR_Box_In{wheels}", x0, y0)
            self.put(f"SPR_Box_Out{wheels}", x1, y1)
            t = math.radians(deg)
            self.put("SPR_Box_Arrow", x1 + 0.62 * math.cos(t), y1 + 0.62 * math.sin(t), deg - 90)
        self.put("SPR_Tee_Mat", *h.tee)
        self.put("SPR_Cup_Hole", *h.cup)
        for x, y, _ in h.mochis:
            self.put("SPR_Mochi_Cushion", x, y)
            self.cat("Sleep", x - 0.16, y - 0.5, "Mochi/SPR_CatMochi", 0.72, flip=True, shadow=False)
        for spots, who in ((h.nabis, "Nabi"), (h.kkamis, "Kkami")):
            for x, y, r, deg, _ in spots:
                self.put(f"SPR_{who}_Cushion", x, y - 0.5)
                left = math.cos(math.radians(deg)) < -0.1 or (abs(math.cos(math.radians(deg))) <= 0.1 and x > 0)
                self.cat("Stand", x, y - 0.6, f"{who}/SPR_Cat{who}", 0.72, flip=left, shadow=False)

    def wand(self):
        self.put("SPR_Cup_Wand", *self.hole.cup)


# 고양이의 발은 규칙의 고양이 자리(공에서 0.55 u)보다 0.15 u 위에 둔다: 그래야 앞에 놓인 공이 입을 가리지 않는다.
def aim_hole2(s):
    h = s.hole
    path, turns = roll(h, *h.tee, 128, 9.4)
    end = next(i for i in range(len(path)) if length(path[:i + 1]) >= 6.2)
    path = path[:end]
    s.stage()
    k = next(i for i, p in enumerate(path) if i > turns[0] and p[1] > 4.2)
    s.feet([(-1.45, 1.35), (-2.1, 2.6), (-2.2, 3.7), path[k]])
    s.dots(path[:k])
    s.paws(path[k:])
    s.wand()
    s.cat("Stand", h.tee[0] + 0.34, h.tee[1] - 0.3)
    s.ball(*h.tee, 128)
    s.pull(62, 78, (0.44, 0.735))
    s.hud("한 번 더", 0)


def pounce_hole4(s):
    h = s.hole
    path, _ = roll(h, *h.tee, 86, 6.4)
    i = next(i for i, p in enumerate(path) if p[1] > 4.7)
    x, y = path[i]
    s.stage()
    s.trail(path[:i])
    s.dim(0.3)
    s.wand()
    s.put("SPR_Pounce_Reach", x - 0.55, y - 0.8)
    s.cat("ShoveSide", x - 0.86, y - 0.95, deg=14)
    to = (x + (h.cup[0] - x) * 0.8, y + (h.cup[1] - y) * 0.8)
    s.arrow([(x, y), to], (x + (h.cup[0] - x) * 0.56, y + (h.cup[1] - y) * 0.56))
    s.ball(x, y, 86, 2)
    a = math.atan2(h.cup[1] - y, h.cup[0] - x)
    s.pull(-70 * math.cos(a), 70 * math.sin(a), (0.6, 0.79), hand=False)
    s.hud("책 더미", 1)


def aim_hole6(s):
    h = s.hole
    path, turns = roll(h, *h.tee, 100, 8.4)
    s.stage()
    k = next(i for i, p in enumerate(path) if p[1] > 6.0)
    s.feet([(0.7, 0.9), (-0.6, 1.6), (-1.35, 2.6), (-1.35, 4.8), path[k]])
    s.dots(path[:k])
    s.paws(path[k:])
    s.wand()
    s.cat("Stand", h.tee[0] + 0.1, h.tee[1] - 0.4)
    s.ball(*h.tee, 100)
    s.hud("은박지", 0)
    s.pull(14, 80, (0.27, 0.8), hand=False)


def chase_hole7(s):
    h = s.hole
    s.stage()
    mx, my, _ = h.mochis[0]
    s.trail([h.tee, (mx - 0.5, my + 0.1)])
    s.wand()
    s.put("SPR_Fx_Dust1", 0.1, 1.0)
    s.put("SPR_Fx_Dust2", -0.4, 0.95)
    s.cat("RunSide_A", 1.15, 0.85)
    s.put("SPR_Pounce_Ring", mx - 0.42, my + 0.02)
    s.ball(mx - 0.42, my - 0.02, 0, 1)
    s.hud("모찌의 복도", 1)


SCENES = (("hole02_aim", 2, aim_hole2), ("hole04_pounce", 4, pounce_hole4), ("hole06_aim", 6, aim_hole6), ("hole07_mochi", 7, chase_hole7))
SIZES = (("390x844", 1170, 2532), ("640x1136", 640, 1136))


def main():
    out = golf_kit.use_output()[0]
    read_table()
    os.makedirs(out, exist_ok=True)
    for tag, w, h in SIZES:
        shots = []
        for name, number, scene in SCENES:
            s = Screen(w, h, hole_text.load(number))
            scene(s)
            im = s.im.convert("RGB")
            im.save(os.path.join(out, f"{name}_{tag}.png"))
            shots.append(im)
        k = 1 if w < 700 else 0.5
        shots = [i.resize((round(i.width * k), round(i.height * k)), Image.LANCZOS) for i in shots]
        sheet = Image.new("RGB", (sum(i.width for i in shots) + 12 * (len(shots) - 1), shots[0].height), "#ffffff")
        x = 0
        for i in shots:
            sheet.paste(i, (x, 0))
            x += i.width + 12
        sheet.save(os.path.join(out, f"sheet_{tag}.png"))


if __name__ == "__main__":
    main()
