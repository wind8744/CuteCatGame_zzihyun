"""만든 그림을 다시 읽어 잰다. 어긋나면 0 이 아닌 값으로 끝난다.

  python golf_check.py [--out DIR]     DIR 은 golf_build.py --out 과 같다

벽의 자리는 굽는 코드를 거치지 않고 잰다: 홀의 글에서 규칙의 셈(선분까지의 거리 = WallHalfThickness)으로 부딪치는 자리를 구하고,
PNG 에서 그 언저리의 먹선이 바닥과 만나는 자리와 견준다.
"""
import glob
import json
import os
import re
import sys
from multiprocessing import get_context

import numpy as np
from PIL import Image
from scipy import ndimage

import hole_text
import golf_app
import golf_book
import golf_kit
from golf_kit import CATS, CREAM, INK, PINK, rgb

MOST = 2.0      # 벽의 어긋남 (px)
FROM = 34       # 벽의 가운데 선에서 이만큼 떨어진 바닥에서 다가간다 (px)
NIGHT = tuple(range(19, 31))  # 밤 홀: 골목 전부와 골프장의 앞 셋. 여기서는 공, 컵, 분홍이 바닥과 바로 3:1 이어야 한다
LEAST = 3.0
MARK_WIDE, MARK_LONG = 11, 48  # 비탈 표시의 굵기와 길이의 끝 (px). 줄의 굵기는 6.5 이고 벽의 먹선은 이보다 훨씬 길다
MEGABYTES = 40  # 홀 그림을 모두 합쳐
bad = []


def fail(text):
    bad.append(text)
    print("  실패:", text)


def pixels(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float64)


def inkness(p):
    """0 (바닥) – 1 (먹선). 밝기로 잰다."""
    lum = p[..., :3] @ (0.299, 0.587, 0.114)
    return lum


def distance(hole, x, y, high_only=False):
    """벽의 가운데 선까지의 거리 (u)."""
    best = np.full(np.broadcast(x, y).shape, np.inf)
    for w in hole.walls:
        if high_only and not w.high:
            continue
        dx, dy = w.x2 - w.x1, w.y2 - w.y1
        n = dx * dx + dy * dy
        t = np.clip(((x - w.x1) * dx + (y - w.y1) * dy) / n, 0, 1) if n else 0
        best = np.minimum(best, np.hypot(x - w.x1 - t * dx, y - w.y1 - t * dy))
    return best


def slope_marks(hole, ux, uy, dark):
    """비탈의 표시는 먹색이어도 된다 (32, 33번). 짧고 가는 줄만 봐준다: 벽만큼 굵거나 긴 먹색은 비탈 위에서도 실패다."""
    on = np.zeros_like(dark)
    for z in hole.zones:
        if z.kind == "slope" and not z.circle:
            x0, y0, x1, y1 = z.values
            on |= (ux > x0) & (ux < x1) & (uy > y0) & (uy < y1)
    label, n = ndimage.label(dark & on)
    thick = np.unique(label[ndimage.binary_opening(label > 0, np.ones((MARK_WIDE, MARK_WIDE), bool))])
    long = [i + 1 for i, box in enumerate(ndimage.find_objects(label)) if max(s.stop - s.start for s in box) > MARK_LONG]
    return (label > 0) & ~np.isin(label, [*thick, *long])


def check_hole(row, half):
    number = int(row["name"][-2:])
    hole = hole_text.load(number)
    image = pixels(os.path.join(golf_kit.ART, "Holes", row["name"] + ".png"))
    h, w = image.shape[:2]
    if [w, h] != row["size"]:
        fail(f"{row['name']}: 표의 크기와 다르다")
    ox, oy = row["pivot"][0] * w, h - row["pivot"][1] * h  # 홀의 원점 (px)
    ppu = row["ppu"]
    lum = inkness(image)
    ink = np.dot(rgb(INK), (0.299, 0.587, 0.114))

    ys, xs = np.mgrid[0:h, 0:w]
    ux, uy = (xs + 0.5 - ox) / ppu, (oy - ys - 0.5) / ppu
    far = distance(hole, ux, uy)
    # 공이 갈 수 있는 곳: 티, 컵, 상자에서 높은 벽에 막힐 때까지. 낮은 것은 뜬 공이 넘으므로 그 너머도 바닥이다. 벽으로 둘러싸인 덩이의 속은 바닥이 아니다
    label, _ = ndimage.label(distance(hole, ux, uy, True) > half)
    ground = np.zeros_like(far, bool)
    for x, y in (hole.tee, hole.cup, *[q[:2] for q in hole.boxes], *[q[2:4] for q in hole.boxes]):
        ground |= label == label[int(oy - y * ppu), int(ox + x * ppu)]
    ground &= far > half
    if ground[0].any() or ground[:, 0].any():
        fail(f"{row['name']}: 방이 닫혀 있지 않다")
    if not ground[int(oy - hole.tee[1] * ppu), int(ox + hole.tee[0] * ppu)]:
        fail(f"{row['name']}: 티가 바닥 위가 아니다")

    def value(px, py):
        return ndimage.map_coordinates(lum, [py - 0.5, px - 0.5], order=1, mode="nearest")

    def on_ground(px, py):
        i, j = int(py), int(px)
        return 0 <= i < h and 0 <= j < w and ground[i, j]

    errors = []
    step = np.arange(0, FROM, 0.1)
    for s in hole.walls:
        ax, ay, bx, by = ox + s.x1 * ppu, oy - s.y1 * ppu, ox + s.x2 * ppu, oy - s.y2 * ppu
        length = np.hypot(bx - ax, by - ay)
        ex, ey = (bx - ax) / length, (by - ay) / length
        rays = [(ax + ex * t, ay + ey * t, k * -ey, k * ex) for t in np.arange(0, length + 0.1, 5) for k in (-1, 1)]
        for cx, cy, sign in ((ax, ay, -1), (bx, by, 1)):  # 둥근 끝
            for g in np.radians(np.arange(-75, 76, 15)):
                c, q = np.cos(g), np.sin(g)
                rays.append((cx, cy, sign * (ex * c - ey * q), sign * (ey * c + ex * q)))
        for x, y, nx, ny in rays:
            sx, sy = x + nx * FROM, y + ny * FROM
            if not on_ground(sx, sy):
                continue
            px, py = sx - nx * step, sy - ny * step
            d = distance(hole, (px - ox) / ppu, (oy - py) / ppu) * ppu
            hit = np.flatnonzero(d <= half * ppu)
            if len(hit) == 0 or hit[0] == 0:
                continue
            seen = value(px, py)
            floor = seen[max(0, hit[0] - 40):max(1, hit[0] - 12)].min()
            # 둘레에서 가장 어두운 곳이 먹선이다. 거기서 바닥 쪽으로 되짚어 밝아지는 자리가 먹선의 바깥이다 (바닥의 어두운 무늬는 먹선만큼 어둡지 않다)
            k0 = max(0, hit[0] - 60)
            hx, hy = (px[hit[0]] - ox) / ppu, (oy - py[hit[0]]) / ppu
            at_low = distance(hole, hx, hy, True) > half + 0.005  # 만난 것이 낮은 것이면 테가 가는 갈색이라 덜 어둡다
            k = k0 + int(np.argmin(seen[k0:hit[0] + (25 if at_low else 60)]))
            if seen[k] > ink + (60 if at_low else 6):
                errors.append(99.0)
                continue
            light = np.flatnonzero(seen[:k] >= (floor + ink) / 2)
            errors.append(((light[-1] + 1 if len(light) else 0) - hit[0]) * 0.1)
    e = np.abs(errors)
    low = [w for w in hole.walls if not w.high]
    # 바닥에는 먹선이 없다: 벽에서 떨어진 곳에 먹색이 있으면 부딪칠 것으로 보인다
    dark = (np.linalg.norm(image[..., :3] - np.asarray(rgb(INK), float), axis=-1) < 30) & ground & (far * ppu > half * ppu + 3)
    stray = int((dark & ~slope_marks(hole, ux, uy, dark)).sum())
    holes = int((image[..., 3][ground] < 255).sum())
    print(f"  {row['name']} {w}x{h}  잰 자리 {len(e):4d}  평균 {e.mean():.2f}  95% {np.percentile(e, 95):.2f}  최대 {e.max():.2f} px"
          f"  낮은 벽 {len(low)}  바닥의 먹색 {stray}  바닥의 구멍 {holes}")
    if e.max() > MOST:
        fail(f"{row['name']}: 벽이 {e.max():.2f} px 어긋난다")
    if stray or holes:
        fail(f"{row['name']}: 바닥에 먹색 {stray}, 구멍 {holes}")
    # 바닥 (구역까지) 의 밝기: 가운데 값, 분홍에 가장 나쁜 쪽, 테가 가장 약해지는 자리
    v = image[..., :3][ground & (far * ppu > half * ppu + 3)][::7]
    v = v / 255
    lit = np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4) @ (0.2126, 0.7152, 0.0722)
    return number, bad[:], e.max(), np.median(image[..., :3][ground], axis=0), lit


def _ratio(color, lit):
    c = luminance(rgb(color) if isinstance(color, str) else color)
    return (np.maximum(lit, c) + 0.05) / (np.minimum(lit, c) + 0.05)


def _check(args):
    bad.clear()
    found = check_hole(*args)
    sys.stdout.flush()  # 일꾼은 말없이 끝나므로 적은 말이 사라지지 않게
    return found


def radius(name, rows, dark):
    """가운데를 지나는 먹선 바깥의 반지름 (u)."""
    r = rows[name]
    p = pixels(os.path.join(golf_kit.ART, r["group"], name + ".png"))
    lum = inkness(p)
    solid = (lum < 90) & (p[..., 3] > 127) if dark else p[..., 3] > 127
    xs = np.flatnonzero(solid.any(0))
    return (xs[-1] - xs[0] + 1) / 2 / r["ppu"]


def luminance(c):
    v = np.asarray(c, float) / 255
    v = np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4)
    return float(v @ (0.2126, 0.7152, 0.0722))


def contrast(a, b):
    a, b = sorted((luminance(a), luminance(b)))
    return (b + 0.05) / (a + 0.05)


def seam(name, rows, axis):
    """이어 붙인 자리의 차이가 안쪽 이웃의 차이보다 크지 않은가."""
    p = pixels(os.path.join(golf_kit.ART, rows[name]["group"], name + ".png"))
    p = np.moveaxis(p, axis, 0)
    inner = np.abs(np.diff(p, axis=0)).mean((1, 2)).max()
    return float(np.abs(p[0] - p[-1]).mean()), float(inner)


def main():
    with open(golf_kit.TABLE, encoding="utf-8") as f:
        table = json.load(f)["sprites"]
    rows = {r["name"]: r for r in table}
    t = hole_text.tuning()

    print("홀의 글:", end=" ")
    count = 0
    for path in sorted(glob.glob(os.path.join(hole_text.HOLES, "*.txt"))):
        with open(path, encoding="utf-8") as f:
            text = f.read()
        hole_text.parse(text), hole_text.parse(text, without_gimmick=True)
        count += 1
    print(count, "개를 읽었다")

    print("벽의 자리")
    worst, shown = 0, []
    with get_context("spawn").Pool(4, golf_kit.use_output, (sys.argv[1:],)) as pool:
        for number, wrong, e, floor, lit in pool.imap(_check, [(r, t["WallHalfThickness"]) for r in table if r["group"] == "Holes"]):
            bad.extend(wrong)
            worst = max(worst, e)
            shown.append((number, floor, lit))
    print(f"  {len(shown)} 장, 가장 큰 어긋남 {worst:.2f} px")

    print("규칙과 같은 크기 (u)")
    for name, want in (("SPR_BallBell_Roll0", t["BallRadius"]), ("SPR_Cup_Hole", t["CupRadius"])):
        got = radius(name, rows, True)
        print(f"  {name} {got:.3f} (규칙 {want})")
        if abs(got - want) > 0.01:
            fail(f"{name}: 반지름이 {got:.3f} 이다")

    print("바닥과의 명도 대비: 바닥의 가운데 값과 바로 견준 것, 그리고 테(먹선이나 흰 줄 가운데 나은 쪽)의 가장 나쁜 자리 (구역 위까지)")
    for number, floor, lit in shown:
        near = {k: contrast(c, floor) for k, c in (("공", rgb("#ffd23f")), ("컵", rgb(CREAM)), ("분홍", rgb(PINK)), ("먹선", rgb(INK)), ("흰 점", (255, 255, 255)))}
        rim = np.maximum(_ratio(INK, lit), _ratio((255, 255, 255), lit)).min()
        share = (_ratio(PINK, lit) >= LEAST).mean()
        print(f"  홀 {number:02d}{' 밤' if number in NIGHT else '   '} " + "  ".join(f"{k} {v:.1f}" for k, v in near.items()) + f"  | 테의 최소 {rim:.1f}  분홍이 바로 3:1 인 바닥 {share:.0%}")
        if rim < LEAST:
            fail(f"홀 {number}: 테의 대비가 {rim:.2f} 이다")
        if number in NIGHT and min(near["공"], near["컵"], near["분홍"]) < LEAST:
            fail(f"홀 {number}: 밤 홀인데 공, 컵, 분홍 가운데 3:1 이 안 되는 것이 있다")

    print("이음매 (이은 자리의 차이 / 안쪽의 가장 큰 차이)")
    for r in table:
        if r.get("tiled"):
            for axis in ((0, 1) if "Backdrop" in r["name"] else (1,)):
                s, inner = seam(r["name"], rows, axis)
                print(f"  {r['name']} {'세로' if axis == 0 else '가로'} {s:.1f} / {inner:.1f}")
                if s > inner * 1.5 + 1:
                    fail(f"{r['name']}: 이음매가 보인다")

    print("오늘의 홀의 작은 그림: 공과 컵이 그날의 자리에 있나")
    days = hole_text.load_daily()
    for i, h in enumerate(days):
        name = f"SPR_DailyMini_{i + 1:02d}"
        im = Image.open(os.path.join(golf_kit.ART, "UI", name + ".png")).convert("RGB")
        k = golf_book.mini_scale(h)
        for what, spot, want in (("공", h.tee, golf_book.GOLD), ("컵", h.cup, INK)):
            got = im.getpixel(tuple(int(v) for v in golf_book.mini_spot(h, k, *spot)))
            if max(abs(a - b) for a, b in zip(got, rgb(want))) > 40:
                fail(f"{name}: {what} 이 그날의 자리에 없다 (UI 를 다시 굽는다)")
    print(f"  {len(days)} 장을 보았다")

    print("파일과 표")
    files = {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(golf_kit.ART, "*", "*.png"))
             if os.path.basename(p)[:-4] not in golf_app.NAMES}
    for name in sorted(set(files) ^ set(rows)):
        fail(f"{name}: 표와 폴더 가운데 한쪽에만 있다")
    for name, p in files.items():
        if not re.fullmatch(r"SPR_[A-Z][A-Za-z]*(_[A-Za-z0-9]+)+", name):
            fail(f"{name}: 이름이 규칙과 다르다")
        if max(Image.open(p).size) > 2048:
            fail(f"{name}: 2048 을 넘는다")
    total = sum(os.path.getsize(p) for p in files.values())
    print(f"  {len(files)} 장, {total / 1024:.0f} KB")
    holes = sum(os.path.getsize(files[r["name"]]) for r in table if r["group"] == "Holes" and r["name"] in files) / 1048576
    print(f"  홀 그림 {len(shown)} 장 합쳐 {holes:.1f} MB (한도 {MEGABYTES})")
    if holes > MEGABYTES:
        fail(f"홀 그림이 {holes:.1f} MB 다")

    print("고양이 자세 그림:", len(glob.glob(os.path.join(CATS, '*', '*.png'))), "장 (읽기만 한다)")
    if bad:
        print(f"실패 {len(bad)}")
        sys.exit(1)
    print("모두 통과")


if __name__ == "__main__":
    golf_kit.use_output()
    main()
