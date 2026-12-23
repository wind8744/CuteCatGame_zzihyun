"""만든 그림을 다시 읽어 잰다. 어긋나면 0 이 아닌 값으로 끝난다.

  python golf_check.py

벽의 자리는 굽는 코드를 거치지 않고 잰다: 홀의 글에서 규칙의 셈(선분까지의 거리 = WallHalfThickness)으로 부딪치는 자리를 구하고,
PNG 에서 바닥 쪽으로부터 다가가 처음 만나는 먹선의 자리와 견준다.
"""
import glob
import json
import os
import re
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

import hole_text
from golf_kit import ART, CATS, INK, PINK, PINK_D, TABLE, rgb

MOST = 2.0      # 벽의 어긋남 (px)
FROM = 34       # 벽의 가운데 선에서 이만큼 떨어진 바닥에서 다가간다 (px)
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


def distance(hole, x, y):
    """벽의 가운데 선까지의 거리 (u)."""
    best = np.full(np.broadcast(x, y).shape, np.inf)
    for w in hole.walls:
        dx, dy = w.x2 - w.x1, w.y2 - w.y1
        n = dx * dx + dy * dy
        t = np.clip(((x - w.x1) * dx + (y - w.y1) * dy) / n, 0, 1) if n else 0
        best = np.minimum(best, np.hypot(x - w.x1 - t * dx, y - w.y1 - t * dy))
    return best


def check_hole(row, half):
    number = int(row["name"][-2:])
    hole = hole_text.load(number)
    image = pixels(os.path.join(ART, "Holes", row["name"] + ".png"))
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
    label, _ = ndimage.label(far > half)
    # 낮은 것도 구르는 공은 막는다. 넘어간 쪽도 바닥이므로 티와 컵, 그리고 그 사이의 모든 방을 모은다
    ground = np.zeros_like(far, bool)
    for k in range(1, label.max() + 1):
        part = label == k
        if not (part[0].any() or part[-1].any() or part[:, 0].any() or part[:, -1].any()):
            ground |= part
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
            dark = np.flatnonzero(seen < (floor + ink) / 2)
            errors.append(99.0 if len(dark) == 0 else (dark[0] - hit[0]) * 0.1)
    e = np.abs(errors)
    low = [w for w in hole.walls if not w.high]
    # 바닥에는 먹선이 없다: 벽에서 떨어진 곳에 먹색이 있으면 부딪칠 것으로 보인다
    stray = int(((lum < 80) & ground & (far * ppu > half * ppu + 3)).sum())
    holes = int((image[..., 3][ground] < 255).sum())
    print(f"  {row['name']} {w}x{h}  잰 자리 {len(e):4d}  평균 {e.mean():.2f}  95% {np.percentile(e, 95):.2f}  최대 {e.max():.2f} px"
          f"  낮은 벽 {len(low)}  바닥의 먹색 {stray}  바닥의 구멍 {holes}")
    if e.max() > MOST:
        fail(f"{row['name']}: 벽이 {e.max():.2f} px 어긋난다")
    if stray or holes:
        fail(f"{row['name']}: 바닥에 먹색 {stray}, 구멍 {holes}")
    return e.max(), np.median(image[..., :3][ground], axis=0)


def radius(name, rows, dark):
    """가운데를 지나는 먹선 바깥의 반지름 (u)."""
    r = rows[name]
    p = pixels(os.path.join(ART, r["group"], name + ".png"))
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
    p = pixels(os.path.join(ART, rows[name]["group"], name + ".png"))
    p = np.moveaxis(p, axis, 0)
    inner = np.abs(np.diff(p, axis=0)).mean((1, 2)).max()
    return float(np.abs(p[0] - p[-1]).mean()), float(inner)


def main():
    with open(TABLE, encoding="utf-8") as f:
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
    floor = None
    worst = 0
    for r in table:
        if r["group"] == "Holes":
            e, floor = check_hole(r, t["WallHalfThickness"])
            worst = max(worst, e)
    print(f"  가장 큰 어긋남 {worst:.2f} px")

    print("규칙과 같은 크기 (u)")
    for name, want in (("SPR_BallBell_Roll0", t["BallRadius"]), ("SPR_Cup_Hole", t["CupRadius"])):
        got = radius(name, rows, True)
        print(f"  {name} {got:.3f} (규칙 {want})")
        if abs(got - want) > 0.01:
            fail(f"{name}: 반지름이 {got:.3f} 이다")

    print("거실 바닥과의 명도 대비")
    for label, c in (("먹선 (공, 컵, 점의 테)", rgb(INK)), ("공의 바탕", rgb("#ffd23f")), ("흰 점", (255, 255, 255)), ("분홍 띠의 테", rgb(PINK_D)), ("분홍", rgb(PINK))):
        print(f"  {label} {contrast(c, floor):.1f} : 1")

    print("이음매 (이은 자리의 차이 / 안쪽의 가장 큰 차이)")
    for r in table:
        if r.get("tiled"):
            for axis in ((0, 1) if "Backdrop" in r["name"] else (1,)):
                s, inner = seam(r["name"], rows, axis)
                print(f"  {r['name']} {'세로' if axis == 0 else '가로'} {s:.1f} / {inner:.1f}")
                if s > inner * 1.5 + 1:
                    fail(f"{r['name']}: 이음매가 보인다")

    print("파일과 표")
    files = {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(ART, "*", "*.png"))}
    for name in sorted(set(files) ^ set(rows)):
        fail(f"{name}: 표와 폴더 가운데 한쪽에만 있다")
    for name, p in files.items():
        if not re.fullmatch(r"SPR_[A-Z][A-Za-z]*(_[A-Za-z0-9]+)+", name):
            fail(f"{name}: 이름이 규칙과 다르다")
        if max(Image.open(p).size) > 2048:
            fail(f"{name}: 2048 을 넘는다")
    total = sum(os.path.getsize(p) for p in files.values())
    print(f"  {len(files)} 장, {total / 1024:.0f} KB")

    print("고양이 자세 그림:", len(glob.glob(os.path.join(CATS, '*', '*.png'))), "장 (읽기만 한다)")
    if bad:
        print(f"실패 {len(bad)}")
        sys.exit(1)
    print("모두 통과")


if __name__ == "__main__":
    main()
