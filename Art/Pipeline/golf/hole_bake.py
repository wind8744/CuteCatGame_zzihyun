"""홀의 글 한 덩이 → 홀 그림 한 장 (100 px/u).

굽는 것: 바닥, 빛, 구역(물, 모래, 비탈, 은박지, 볕), 그림자, 벽, 벽 밖의 테와 가구.
티, 컵, 상자, 캣닢, 고양이와 그 방석·발자국은 따로 놓는 그림이라 굽지 않는다.
그림의 피벗은 홀의 원점 (0, 0) 이다: 스프라이트를 홀의 원점에 두면 벽이 충돌과 겹친다.
벽의 먹선 바깥이 곧 부딪치는 자리(벽의 가운데 선에서 WallHalfThickness)다. golf_check.py 가 잰다.
방 밖은 투명하고, 그 뒤에 코스의 바닥 무늬(SPR_<코스>_Backdrop)를 깐다.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

import hole_text
from courses import course_of
from golf_kit import INK, OL, PAD, SS, Art, rect, tinted

U = 100
HALF_WIDTH = 4.5       # 그림의 반 폭 (u). 가장 좁은 화면의 반 폭과 같다
TOP, BOTTOM = 1.25, 0.75  # 벽의 가운데 선 위아래로 남기는 곳 (u)
MOST_TALL = 1600
# 13 u 보다 긴 방은 벽의 앞면을 낮춘다: 390 × 844 에서 방의 가운데를 보므로 위쪽이 화면 위의 판(HUD)에 닿는다
LONG_ROOM, LONG_TOP, LONG_BOTTOM, LONG_FACE = 13.1, 0.9, 0.6, 50


class Frame:
    """홀의 자리(u, 위로) ↔ 그림의 자리(px, 아래로)."""

    def __init__(self, hole):
        x0, y0, x1, y1 = hole.bounds()
        self.long = y1 - y0 > LONG_ROOM
        self.top = y1 + (LONG_TOP if self.long else TOP)
        self.bottom = y0 - (LONG_BOTTOM if self.long else BOTTOM)
        self.w = int(round(2 * HALF_WIDTH * U))
        self.h = int(round((self.top - self.bottom) * U))
        if self.h > MOST_TALL:
            raise SystemExit(f"홀 {hole.number}: 그림이 {MOST_TALL} px 보다 높다 ({self.h})")

    def at(self, x, y):
        return (x + HALF_WIDTH) * U, (self.top - y) * U

    @property
    def pivot(self):
        return HALF_WIDTH * U / self.w, -self.bottom * U / self.h


def _smear(m, dx, dy):
    """면을 (dx, dy) px 까지 끌고 간 자취."""
    out = m.copy()
    n = max(abs(dx), abs(dy)) * SS // 2
    for i in range(1, n + 1):
        sx, sy = round(dx * SS * i / n), round(dy * SS * i / n)
        out[sy:, sx:] |= m[:m.shape[0] - sy, :m.shape[1] - sx]
    return out


def _raise(m, px):
    """면을 위로 px 만큼 끌어올린 자취."""
    out, step, left = m.copy(), 1, px * SS
    while left > 0:
        k = min(step, left)
        out[:-k] |= out[k:].copy()
        left -= k
        step *= 2
    return out


def _runs(row):
    """한 줄에서 이어진 곳들 (px)."""
    e = np.flatnonzero(np.diff(np.r_[False, row, False].astype(np.int8)))
    return [(s / SS - PAD, t / SS - PAD) for s, t in zip(e[::2], e[1::2])]


def _segment(f, w):
    (x0, y0), (x1, y1) = f.at(w.x1, w.y1), f.at(w.x2, w.y2)
    return x0, y0, float(np.hypot(x1 - x0, y1 - y0)), float(np.degrees(np.arctan2(y1 - y0, x1 - x0)))


def _zone(a, f, z):
    if z.circle:
        x, y, r = z.values
        cx, cy = f.at(x, y)
        t = np.linspace(0, 2 * np.pi, 96, endpoint=False)
        return a.shape([(cx + r * U * np.cos(k), cy + r * U * np.sin(k)) for k in t])
    x0, y0, x1, y1 = z.values
    (l, b), (r, t) = f.at(x0, y0), f.at(x1, y1)
    return a.shape(rect(l, t, r, b))


ORDER = ("slope", "sand", "water", "foil", "sun", "nip")  # 아래에서 위로
MERGED = ("water", "sand", "sun")  # 맞닿은 네모를 한 덩이로 그리는 것 (연못은 네모 여럿으로 적는다)


def _paint_zones(a, f, hole, c, ground, rng):
    zones = sorted(hole.zones, key=lambda z: ORDER.index(z.kind))
    done = set()
    for z in zones:
        if z.kind not in c["zones"]:
            raise SystemExit(f"홀 {hole.number}: {z.kind} 의 붓이 코스의 표에 없다")
        if z.kind in done:
            continue
        m = _zone(a, f, z) & ground
        if z.kind in MERGED:
            for other in zones:
                if other.kind == z.kind and other is not z:
                    m |= _zone(a, f, other) & ground
            done.add(z.kind)
        c["zones"][z.kind](a, m, z, rng)
    # 비탈의 표시는 그 위에 깔린 것(은박지, 볕) 위로도 보인다: 거기서도 공은 흐른다
    for z in zones:
        if z.kind == "slope":
            wet = np.zeros_like(ground)
            for other in zones:
                if other.kind == "water":
                    wet |= _zone(a, f, other)
            c["slope_marks"](a, _zone(a, f, z) & ground & ~wet, z)


def _segments_around(a, body, wide):
    """방을 두르는 테의 가운데 선: 이어진 점들 (px). 테에 무늬를 고르게 놓을 때 쓴다."""
    step = 2 * SS
    small = body[::step, ::step]
    grown = ndimage.distance_transform_edt(~small) * 2 <= wide / 2
    edge = grown & ~ndimage.binary_erosion(grown)
    ys, xs = np.nonzero(edge)
    left = {(int(y), int(x)) for y, x in zip(ys, xs)}
    path, at = [], min(left)
    while at is not None:
        left.discard(at)
        path.append((at[1] * 2 - PAD, at[0] * 2 - PAD))
        near = [(dy * dy + dx * dx, (at[0] + dy, at[1] + dx)) for dy in (-2, -1, 0, 1, 2) for dx in (-2, -1, 0, 1, 2) if (at[0] + dy, at[1] + dx) in left]
        at = min(near)[1] if near else None
    return path


def _furnish(image, keep_out, course, number):
    """벽 밖의 빈 곳에 가구를 놓는다. 벽의 테는 가려도 되고, 벽과 벽지와 바닥은 못 가린다."""
    rng = np.random.default_rng(9100 + number)
    taken = np.cumsum(np.cumsum(np.pad(keep_out, ((1, 0), (1, 0))).astype(np.int32), 0), 1)
    placed = []
    suite, inside = course.get("suite", ("", ()))
    for name, make, most in course["furniture"]:
        if name in inside and any(p[4] == suite for p in placed):
            continue  # 통째로 놓은 자리에 이미 있다
        art = make()
        art = art if isinstance(art, Image.Image) else art.render()
        if "tint" in course:
            art = tinted(art, course["tint"])
        box = art.getbbox()
        art = art.crop(box)
        w, h = art.size
        for _ in range(most):
            ys = np.arange(2, image.height - h - 1, 2)
            xs = np.arange(4, image.width - w - 3, 6)
            if len(ys) == 0 or len(xs) == 0:
                break
            gy, gx = np.meshgrid(ys, xs, indexing="ij")
            hit = taken[gy + h, gx + w] - taken[gy, gx + w] - taken[gy + h, gx] + taken[gy, gx]
            ok = np.argwhere(hit == 0)
            if len(ok) == 0:
                break
            j, i = ok[int(rng.integers(0, len(ok)))]
            x, y = int(xs[i]), int(ys[j])
            placed.append((y + h, x, y, art, name))
            m = 14  # 가구끼리의 틈
            block = np.zeros_like(keep_out)
            block[max(0, y - m):y + h + m, max(0, x - m):x + w + m] = True
            taken = taken + np.cumsum(np.cumsum(np.pad(block, ((1, 0), (1, 0))).astype(np.int32), 0), 1)
    for _, x, y, art, _ in sorted(placed, key=lambda p: p[:3]):
        image.alpha_composite(art, (x, y))
    return [p[4] for p in placed]


def paint(hole):
    """벽 안쪽과 테까지 그린 종이. (Art, Frame, 코스의 칸, 벽으로 둘러싸인 몸) 을 돌려준다. 가구는 bake 가 얹는다."""
    _, c = course_of(hole.number)
    f = Frame(hole)
    rng = np.random.default_rng(7000 + hole.number)
    half = hole_text.tuning()["WallHalfThickness"] * U
    a = Art(f.w, f.h, wob=0)

    def strip(w):
        return a.line([f.at(w.x1, w.y1), f.at(w.x2, w.y2)], 2 * half)

    empty = np.zeros((a.H, a.W), bool)
    high = empty.copy()
    for w in hole.walls:
        if w.high:
            high |= strip(w)
    lows = [(w, strip(w)) for w in hole.walls if not w.high]

    # 공이 갈 수 있는 곳만 바닥이다: 티, 컵, 상자에서 높은 벽에 막힐 때까지 번진다 (상자는 막힌 방을 잇는다)
    label, _ = ndimage.label(~high)
    ground = empty.copy()
    for spot in (hole.tee, hole.cup, *[b[:2] for b in hole.boxes], *[b[2:4] for b in hole.boxes]):
        tx, ty = f.at(*spot)
        ground |= label == label[int((ty + PAD) * SS), int((tx + PAD) * SS)]
    if ground[0, 0]:
        raise SystemExit(f"홀 {hole.number}: 방이 닫혀 있지 않다")
    outside = label == label[0, 0]
    blocks = ~ground & ~outside & ~high
    room = ~outside
    del label

    # 벽 밖: 테와 벽지
    tall = LONG_FACE if f.long else c["face_tall"]
    wall_face = (_raise(room, tall) & ~room) if c["face"] else empty
    body = room | wall_face
    rim = a.grow(body, c["rim"])
    a.flat(_smear(rim, 6, 10), INK, 0.16)
    a.flat(a.grow(rim, 1.4), INK)
    edge = a.flat(a.grow(rim, -OL + 1.4), c["rim_color"])
    if "rim_paint" in c:
        c["rim_paint"](a, edge & ~a.grow(body, 2.2), _segments_around(a, body, c["rim"]), rng)
    del edge
    a.flat(a.grow(body, 2.2), INK)
    windows = []
    if c["face"]:
        c["face"](a, wall_face, None)
        # 벽지가 이어진 곳을 위에서부터 찾는다 (층마다 높이가 다르다)
        lab, _ = ndimage.label(wall_face)
        for k, (sy, _) in enumerate(ndimage.find_objects(lab), 1):
            top = sy.start / SS - PAD
            part = lab[sy] == k
            mid = _runs(part[min(part.shape[0] - 1, int(tall * SS / 2))])
            windows += c["on_face"](a, mid, top, tall, rng)
        del lab

    # 바닥
    ys, xs = np.flatnonzero(ground.any(1)), np.flatnonzero(ground.any(0))
    box = (xs[0] / SS - PAD, ys[0] / SS - PAD, xs[-1] / SS - PAD, ys[-1] / SS - PAD)
    ground_all = ground | high
    c["floor"](a, ground_all, box, rng)
    c["light"](a, ground_all, windows, rng)
    _paint_zones(a, f, hole, c, ground_all, rng)
    if blocks.any():
        a.flat(blocks, c["block_color"])
        if "block_paint" in c:
            c["block_paint"](a, blocks, rng)

    # 그림자, 벽
    shade = _smear(high, *c["shadow_high"]) & ground
    for _, m in lows:
        shade |= _smear(m, *c["shadow_low"]) & ground
    a.flat(shade, c["shade"][0], c["shade"][1])
    for w, m in lows:
        c["low"](a, m, _segment(f, w), rng)
    c["high"](a, high, [_segment(f, w) for w in hole.walls if w.high])

    return a, f, c, body


def bake(hole):
    a, f, c, body = paint(hole)
    image = a.render()
    solid = body[PAD * SS:-PAD * SS:SS, PAD * SS:-PAD * SS:SS]
    keep_out = ndimage.binary_dilation(solid, iterations=5)
    placed = _furnish(image, keep_out, c, hole.number)
    return image, f, placed


if __name__ == "__main__":
    import sys
    for n in sys.argv[2:]:
        im, fr, items = bake(hole_text.load(int(n)))
        im.save(f"{sys.argv[1]}/hole{int(n):02d}.png")
        print(n, im.size, fr.pivot, items)
