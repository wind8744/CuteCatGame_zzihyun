"""눈으로 볼 시트를 만든다. 게임에 넣는 파일이 아니다.

  python golf_sheets.py OUT_DIR [--out DIR] [이름,이름]

이름: holes (36홀 한 장), courses (코스 넷의 합성 화면), devices, book (공, 규칙서, 도장, 화면), story, icons, blind (색각 흉내), ipad (100 대 128 px/u).
합성 화면의 공의 길은 golf_review.py 의 간단한 셈이고, 컵에 가장 가까이 가는 쪽을 골라 보여 준다: 배치가 바뀌어도 그대로 돈다.
"""
import math
import os
import re
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import golf_kit
import golf_review
import hole_bake
import hole_text
from courses import COURSES, backdrop_of
from golf_kit import HERE, INK, JUA, rgb
from golf_review import ROWS, Screen, length, roll

PAPER = "#f7f3ea"


def load(name):
    return Image.open(os.path.join(golf_kit.ART, ROWS[name]["group"], name + ".png")).convert("RGBA")


def shrink(im, k):
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


def note(d, x, y, text, size=22, fill=INK):
    d.text((x, y), text, font=ImageFont.truetype(JUA, size), fill=fill)


def flow(names, width, k=1.0, bg=PAPER, gap=14, tag=True):
    """그림들을 줄지어 붙인다."""
    ims = [(n, shrink(load(n), k)) for n in names]
    rows, x, y, tall, spots = [], gap, gap, 0, []
    for n, im in ims:
        w = max(im.width, 70 if tag else 0)
        if x + w > width:
            x, y, tall = gap, y + tall + gap + (18 if tag else 0), 0
        spots.append((n, im, x, y))
        x, tall = x + w + gap, max(tall, im.height)
    out = Image.new("RGB", (width, y + tall + gap + (18 if tag else 0)), bg)
    d = ImageDraw.Draw(out)
    dark = sum(rgb(bg)) < 380
    for n, im, x, y in spots:
        out.paste(im, (x, y), im)
        if tag:
            note(d, x, y + im.height + 2, re.sub(r"^SPR_", "", n), 13, "#ffffff" if dark else "#6d6458")
    return out


def pile(ims, gap=10, bg=PAPER):
    out = Image.new("RGB", (max(i.width for i in ims), sum(i.height for i in ims) + gap * (len(ims) - 1)), bg)
    y = 0
    for i in ims:
        out.paste(i, (0, y))
        y += i.height + gap
    return out


def row(ims, gap=12, bg="#ffffff"):
    out = Image.new("RGB", (sum(i.width for i in ims) + gap * (len(ims) - 1), max(i.height for i in ims)), bg)
    x = 0
    for i in ims:
        out.paste(i, (x, 0))
        x += i.width + gap
    return out


# ---------- 합성 화면 ----------

def best_path(h):
    """컵에 가장 가까이 가는 첫 톡 (물에 들어가지 않는 것)."""
    wet = [z.values for z in h.zones if z.kind == "water" and not z.circle]
    best = None
    for deg in range(20, 161, 4):
        for reach in (7.5, 9.5):
            path, _ = roll(h, *h.tee, deg, reach)
            dry = next((i for i, (x, y) in enumerate(path) if any(a <= x <= c and b <= y <= d for a, b, c, d in wet)), len(path))
            path = path[:dry]
            near = min(range(len(path)), key=lambda i: math.dist(path[i], h.cup))
            path = path[:near + 1]
            score = math.dist(path[-1], h.cup) + (3 if length(path) < 4 else 0)
            if best is None or score < best[0]:
                best = (score, path, deg)
    return best[1], best[2]


def scene(number, w=1170, h=2532, hud=True, fur=None):
    hole = hole_text.load(number)
    s = Screen(w, h, hole)
    path, deg = best_path(hole)
    k = max(1, round(len(path) * 0.62))
    s.stage()
    side = 0.75 if hole.tee[0] <= 0 else -0.75
    a, b = hole.tee, path[k]
    s.feet([(a[0] + side * 0.6, a[1] - 0.2), (a[0] + (b[0] - a[0]) * 0.33 + side, a[1] + (b[1] - a[1]) * 0.33), (a[0] + (b[0] - a[0]) * 0.7 + side * 0.8, a[1] + (b[1] - a[1]) * 0.7), b])
    s.dots(path[:k])
    s.paws(path[k:])
    s.wand()
    s.cat("Stand", a[0] + (0.3 if side > 0 else -0.3), a[1] - 0.35)
    s.ball(*a, deg)
    if hud:
        s.hud(re.sub(r"(?<!^)([A-Z])", r" \1", hole.name)[:12], 0)
    return s.im.convert("RGB")


def pounce(number, w=1170, h=2532):
    """덮친 순간: 화면이 어두워지고 화살이 나온다."""
    hole = hole_text.load(number)
    s = Screen(w, h, hole)
    path, deg = best_path(hole)
    k = max(1, round(len(path) * 0.66))
    x, y = path[k]
    s.stage()
    s.trail(path[:k])
    s.dim(0.3)
    s.wand()
    s.put("SPR_Pounce_Reach", x - 0.5, y - 0.7)
    s.cat("ShoveSide", x - 0.86, y - 0.95, deg=14)
    s.arrow([(x, y), (x + (hole.cup[0] - x) * 0.85, y + (hole.cup[1] - y) * 0.85)], (x + (hole.cup[0] - x) * 0.5, y + (hole.cup[1] - y) * 0.5))
    s.ball(x, y, deg, 2)
    return s.im.convert("RGB")


# ---------- 시트 ----------

def holes(out):
    k = 0.42
    cells = []
    for number in [n for c in COURSES.values() for n in c["holes"]]:
        im, bg = load(f"SPR_Hole_{number:02d}"), load(backdrop_of(number)).convert("RGB")
        cell = Image.new("RGB", (900, 1620))
        for x in range(0, 900, 400):
            for y in range(0, 1620, 400):
                cell.paste(bg, (x, y))
        cell.paste(im, (0, (1620 - im.height) // 2), im)
        cell = shrink(cell, k)
        note(ImageDraw.Draw(cell), 8, 4, str(number), 26, "#ffffff" if 19 <= number <= 32 else INK)
        cells.append(cell)
    pile([row(cells[i:i + 9], 6) for i in range(0, 36, 9)], 6, "#ffffff").save(os.path.join(out, "sheet_36holes.png"))


def _courses():
    """코스마다 장치가 가장 많은 홀 (짧은 홀 가운데)."""
    picks = []
    for c in COURSES.values():
        def rich(n):
            h = hole_text.load(n)
            return len({z.kind for z in h.zones}) + len(h.boxes) + len(h.nabis) + len(h.kkamis) + len(h.mochis) + 0.01 * n
        picks.append(max(c["holes"], key=rich))
    return picks


def courses(out):
    picks = _courses()
    row([shrink(scene(n), 0.5) for n in picks], 14).save(os.path.join(out, "sheet_courses_390x844.png"))
    row([shrink(pounce(n), 0.5) for n in picks], 14).save(os.path.join(out, "sheet_courses_pounce.png"))
    for name, c in COURSES.items():
        ns = list(c["holes"])
        row([shrink(scene(n), 1 / 3) for n in ns], 8).save(os.path.join(out, f"sheet_{name.lower()}_screens.png"))


FLOORS = ("#deb98e", "#bfde88", "#4b4669", "#36525f", "#dbe39c")
DEVICE = r"SPR_(Box|Catnip|PawPrint_Nip|Nabi|Kkami|Push|Mochi_Cushion|Cat_Glow|Water|Fx_)"


def devices(out):
    names = [n for n in ROWS if re.match(DEVICE, n)]
    pile([flow(names, 2000, 0.72, bg) for bg in FLOORS[:4]], 0).save(os.path.join(out, "sheet_devices.png"))


def book(out):
    pick = lambda p: [n for n in ROWS if re.match(p, n)]
    balls = pick(r"SPR_Ball[A-Z][A-Za-z]*_Roll")
    pile([flow(balls, 1900, 0.62, bg, 8, False) for bg in FLOORS] + [flow(pick(r"SPR_BallIcon"), 1900, 0.8)]).save(os.path.join(out, "sheet_balls.png"))
    pile([flow(["SPR_Book_Cover"] + pick(r"SPR_Book_(?!Cover)") + pick(r"SPR_Stamp"), 1900, 0.62), flow(pick(r"SPR_Mini"), 1900, 0.62), flow(pick(r"SPR_(Result|Wide|\w+Button|Toggle|Slider|Daily|Hud)"), 1900, 0.8)]).save(os.path.join(out, "sheet_book_ui.png"))


def story(out):
    pick = lambda p: [n for n in ROWS if re.match(p, n)]
    end = load("SPR_Story_5")
    # 엔딩을 note 의 자리대로 합쳐 본다: 공을 집는 장면
    def lay(im, name, x, y, k=1.0, path=None, pivot=None):
        art = Image.open(path).convert("RGBA") if path else load(name)
        pv = pivot or ROWS[name]["pivot"]
        art2 = shrink(art, k)
        layer = Image.new("RGBA", im.size)
        layer.paste(art2, (round(x - pv[0] * art2.width), round(y - (1 - pv[1]) * art2.height)))
        return Image.alpha_composite(im, layer)
    cat = os.path.join(golf_kit.CATS, "Hero", "SPR_CatHero_CheeseTabby_Stand.png")
    w, h = end.size
    one = lay(end, "SPR_Golf_Shoes", w * 0.43, h * 0.69, 0.7)
    one = lay(one, "", w * 0.24, h * 0.94, 1.5, cat, (0.5, 4 / 256))
    a = lay(lay(one, "SPR_BallBell_Roll0", w * 0.635, h * 0.70, 0.8), "SPR_Hand_Pick", w * 0.635, h * 0.70)
    b = lay(lay(one, "SPR_BallBell_Roll1", w * 0.47, h * 0.86, 0.8), "SPR_Hand_Roll", w * 0.55, h * 0.88)
    top = []
    for i in range(1, 5):
        spot = {1: (0.24, 0.91), 2: (0.27, 0.92), 3: (0.24, 0.94), 4: (0.24, 0.94)}[i]
        top.append(shrink(lay(load(f"SPR_Story_{i}"), "", w * spot[0], h * spot[1], 1.5, cat, (0.5, 4 / 256)), 0.5))
    flat = lambda im: Image.alpha_composite(Image.new("RGBA", im.size, PAPER), im).convert("RGB")
    pile([row([flat(i) for i in top], 12, PAPER), row([flat(shrink(i, 0.5)) for i in (end, a, b)], 12, PAPER),
          flow(pick(r"SPR_(Hand_(Pick|Roll)|Golf)"), 2084, 0.7), flow(pick(r"SPR_Card"), 2084, 0.55)]).save(os.path.join(out, "sheet_story.png"))


def round_mask(n):
    m = Image.new("L", (n * 4, n * 4), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, n * 4 - 1, n * 4 - 1], n * 4 * 0.225, fill=255)
    return m.resize((n, n), Image.LANCZOS)


def icons(out):
    sheet = Image.new("RGB", (3 * 660 + 30, 860), PAPER)
    d = ImageDraw.Draw(sheet)
    for i, k in enumerate("ABC"):
        im = Image.open(os.path.join(HERE, "icon", f"Icon_{k}.png"))
        for n, x, y in ((620, 30, 30), (180, 30, 670), (120, 230, 670), (60, 370, 670), (40, 450, 670)):
            sheet.paste(im.resize((n, n), Image.LANCZOS), (30 + i * 660 + x - 30, y), round_mask(n))
        note(d, 30 + i * 660 + 560, 780, k, 44)
    sheet.save(os.path.join(out, "sheet_icons.png"))


# Machado, Oliveira, Fernandes (2009) 의 세기 1.0 행렬 (선형 RGB)
BLIND = {
    "빨강 (protan)": ((0.152286, 1.052583, -0.204868), (0.114503, 0.786281, 0.099216), (-0.003882, -0.048116, 1.051998)),
    "초록 (deutan)": ((0.367322, 0.860646, -0.227968), (0.280085, 0.672501, 0.047413), (-0.011820, 0.042940, 0.968881)),
    "파랑 (tritan)": ((1.255528, -0.076749, -0.178779), (-0.078411, 0.930809, 0.147602), (0.004733, 0.691367, 0.303900)),
}


def simulate(im, matrix):
    v = np.asarray(im.convert("RGB")).astype(np.float64) / 255
    v = np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4) @ np.asarray(matrix).T
    v = np.clip(v, 0, 1)
    v = np.where(v <= 0.0031308, v * 12.92, 1.055 * v ** (1 / 2.4) - 0.055)
    return Image.fromarray(np.rint(v * 255).astype(np.uint8))


def blind(out):
    base = row([shrink(scene(n, hud=False), 0.36) for n in _courses()], 8)
    rows = [("그대로", base)] + [(k, simulate(base, m)) for k, m in BLIND.items()]
    for k, im in rows:
        note(ImageDraw.Draw(im), 10, 8, k, 30, "#ffffff")
    pile([row([rows[0][1], rows[1][1]], 20), row([rows[2][1], rows[3][1]], 20)], 20, "#ffffff").save(os.path.join(out, "sheet_colorblind.png"))


def ipad(out):
    """13인치 iPad (2752 px 높이 = 17.6 u, 156 px/u) 에서 같은 자리를 100 과 128 px/u 로."""
    show, side = 156.4, 900
    rows = []
    for number in _courses():
        hole = hole_text.load(number)
        a, f, _, _ = hole_bake.paint(hole)
        big = a.render(scale=4)
        cx, cy = f.at(*hole.cup)
        parts = []
        for ppu in (100, 128):
            im = big.resize((round(f.w * ppu / 100), round(f.h * ppu / 100)), Image.LANCZOS if ppu != 100 else Image.BOX)
            im = im.resize((round(f.w * show / 100), round(f.h * show / 100)), Image.BILINEAR)
            x = min(max(0, round(cx * show / 100 - side / 2)), im.width - side)
            y = min(max(0, round(cy * show / 100 - side * 0.45)), im.height - 620)
            crop = Image.new("RGBA", (side, 620), "#888888")
            crop.alpha_composite(im.crop((x, y, x + side, y + 620)))
            for name in ("SPR_Cup_Hole",):
                art = shrink(load(name), show / 200)
                crop.alpha_composite(art, (round(cx * show / 100 - x - art.width / 2), round(cy * show / 100 - y - art.height / 2)))
            crop = crop.convert("RGB")
            note(ImageDraw.Draw(crop), 14, 590, f"{number}  {ppu} px/u", 24, "#ffffff")
            parts.append(crop)
        rows.append(row(parts, 8))
    pile(rows, 8, "#ffffff").save(os.path.join(out, "sheet_ipad_100_vs_128.png"))
    row([shrink(scene(n, 2064, 2752, hud=False), 0.45) for n in _courses()[1:3]], 10).save(os.path.join(out, "sheet_ipad_screens.png"))


SHEETS = dict(holes=holes, courses=courses, devices=devices, book=book, story=story, icons=icons, blind=blind, ipad=ipad)


def main():
    rest = golf_kit.use_output()
    out = rest[0]
    os.makedirs(out, exist_ok=True)
    golf_review.read_table()
    for name in (rest[1].split(",") if len(rest) > 1 else SHEETS):
        SHEETS[name](out)
        print(name, flush=True)


if __name__ == "__main__":
    main()
