"""마을 그림 원본(Art/Village/*.png) → 게임용 PNG (Painted/Village/). 설정은 spec.json 의 village.

  python make_village.py                       전부 만든다 (--out 기본: CatVillage 의 Art/Painted/Village)
  python make_village.py --sheets DIR          검수 시트도 DIR 에 만든다 (전체, 3×3 이음매, 계절 넷, 마을 합성)

만드는 것 (모두 결정적: 같은 원본이면 같은 바이트):
- 땅 타일 100² (풀 계절 넷, 길, 물, 밭 흙, 갈아 둔 흙, 물 준 흙, 출입구). 생성 그림에서 잘라 색 몇 개로 줄이고
  (단색 면), 반 칸 밀어 겹친 그림과 섞어 이음매를 없앤 뒤 100 px 로 줄인다. 계절은 색 번호만 바꿔 칠한다.
- 가장자리 조각 (길·물). 이웃 8칸 중 같은 땅인 칸으로 고르는 47장 묶음(blob). 투명한 가장자리로 아래 풀이 보인다.
- 밭의 테두리 조각 (계절 넷 × 여덟, M10g). 흙은 깎지 않고 그 계절 풀의 바탕색 띠와 둥근 모서리를 흙 위에 덧그린다 (soil_rim).
- 키 큰 소품 (나무·꽃 덤불 계절 넷, 집, 가게, 게시판, 가구 좌판, 축제 부스 둘, 출하 상자, 돌, 가로등, 벤치): 배경을 오리고 외곽선을 둘러
  정한 게임 크기(px)로 줄여 캔버스 아래 가운데(발 피벗)에 둔다.
- 들꽃 타일 (계절 넷, 100² 한 칸, 겨울은 빈 그림): 걸을 수 있는 땅 장식이라 키 큰 층이 아니라 표시 층에 깐다.
- 울타리 16장: 이웃 넷(N E S W) 연결로 고른다. 칸 경계에서 정확히 이어져야 해서 스크립트로 그린다.
- 잡초 타일 (계절 넷 × 변형 다섯, 100² 한 칸): 잠긴 밭을 덮는다. 그 계절 풀의 색 위에 덤불·방석 잎·땅 얼룩·잔가지·돌을
  변형마다 손으로 정한 자리에 놓는다 (풀 옆에서 이음매가 없고, 줄 맞춘 작물로 보이지 않는다).
- 넓히기 표지판 (빈 판, 밭의 새싹, 축사의 병아리): 스크립트로 그린다. 기둥에 기운 나무판과 더하기 딱지, 글자는 없다.
"""
import argparse
import json
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.normpath(os.path.join(HERE, "..", "Village"))
GAME_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Games", "CatVillage", "Assets", "_Project", "Art",
                                         "Painted", "Village"))
TILE = 100

# blob 가장자리 비트 (이웃이 같은 땅이면 1). 대각선은 양옆 직교 이웃이 둘 다 1 일 때만 센다.
N, NE, E, SE, S, SW, W, NW = 1, 2, 4, 8, 16, 32, 64, 128
DIRS = {N: (0, -1), NE: (1, -1), E: (1, 0), SE: (1, 1), S: (0, 1), SW: (-1, 1), W: (-1, 0), NW: (-1, -1)}


def load_spec():
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        return json.load(f)


# ---------- 땅 타일 ----------

def _kmeans(px, k, iters=12):
    """결정적 k-평균. 밝기 분위수로 시작한다."""
    lum = px @ np.array([0.299, 0.587, 0.114])
    order = np.argsort(lum, kind="stable")
    cent = np.stack([px[order[int((i + 0.5) / k * (len(px) - 1))]] for i in range(k)]).astype(float)
    for _ in range(iters):
        d = ((px[:, None, :] - cent[None]) ** 2).sum(-1)
        lab = d.argmin(1)
        for i in range(k):
            sel = px[lab == i]
            if len(sel):
                cent[i] = sel.mean(0)
    return lab, cent


def _mode_filter(onehot, size):
    """원핫 (k,H,W) 를 감싸는 경계로 평균 낸 뒤 가장 큰 것. 작은 얼룩을 지운다."""
    sm = np.stack([ndimage.uniform_filter(c, size, mode="wrap") for c in onehot])
    return sm.argmax(0)


def _onehot(lab, k):
    return np.stack([(lab == i).astype(np.float32) for i in range(k)])


def _poisson_torus(rng, n, min_dist, size, tries=60, margin=0.0):
    """감싸는 평면(torus) 위에 서로 min_dist 이상 떨어진 점 n 개 (다트 던지기). 결정적.
    margin 이 있으면 칸 가장자리에서 그만큼 안쪽에만 둔다 (무늬가 칸 경계를 넘지 않아 변형끼리 아무렇게나 붙여도 된다)."""
    pts = []
    for _ in range(n * tries):
        if len(pts) >= n:
            break
        p = rng.uniform(margin, size - margin, 2)
        ok = True
        for q in pts:
            d = np.abs(p - q)
            d = np.minimum(d, size - d)
            if d[0] * d[0] + d[1] * d[1] < min_dist * min_dist:
                ok = False
                break
        if ok:
            pts.append(p)
    return pts


def _blade(d, x0, y0, ang, length, w0, idx, ss, droop=0.55, tip=0.3):
    """잎 한 장: 밑동에서 곧게 올라와 ang 쪽으로 휘는 끝이 가는 면 (2차 곡선의 양옆으로 폭을 준 다각형). 끝점을 돌려준다."""
    p1 = (x0 + math.sin(ang * (1 - droop)) * length * 0.5, y0 - math.cos(ang * (1 - droop)) * length * 0.5)
    p2 = (x0 + math.sin(ang) * length, y0 - math.cos(ang) * length)
    left, right, n = [], [], 10
    for i in range(n + 1):
        t = i / n
        cx = (1 - t) ** 2 * x0 + 2 * t * (1 - t) * p1[0] + t * t * p2[0]
        cy = (1 - t) ** 2 * y0 + 2 * t * (1 - t) * p1[1] + t * t * p2[1]
        tx = 2 * (1 - t) * (p1[0] - x0) + 2 * t * (p2[0] - p1[0])
        ty = 2 * (1 - t) * (p1[1] - y0) + 2 * t * (p2[1] - p1[1])
        ln = math.hypot(tx, ty) or 1.0
        w = w0 * (1 - (1 - tip) * t) / 2
        left.append((cx - ty / ln * w, cy + tx / ln * w))
        right.append((cx + ty / ln * w, cy - tx / ln * w))
    d.polygon(left + right[::-1], fill=idx)
    r = w0 * tip / 2
    d.ellipse([p2[0] - r, p2[1] - r, p2[0] + r, p2[1] + r], fill=idx)
    d.ellipse([x0 - w0 / 2, y0 - w0 / 2, x0 + w0 / 2, y0 + w0 / 2], fill=idx)
    return p2


def _stamp_weed(d, m, x, y, s, rot, ss, jit):
    """잡초 덮개의 무늬 (M11 S8). 풀 포기(tuft)와 달리 크기·모양이 제각각이라 줄 맞춘 작물로 읽히지 않는다. 선 없이 색 면.
    jit 는 그 무늬 하나의 모양을 정하는 시드다 (같은 시드면 같은 그림)."""
    rng = np.random.default_rng(jit)
    idx, idx2, tip = m["color"], m.get("color2", m["color"]), m.get("tip")
    shape = m["shape"]
    if shape == "clump":  # 웃자란 풀 덤불: 밑동 하나에서 부채꼴로 퍼지는 길고 휜 잎. 가운데가 길고 바깥이 짧다. 앞쪽 잎 몇은 밝은 색
        n = m.get("blades", 6)
        h, w0 = s * ss, max(2.4, s * m.get("width", 0.15)) * ss
        spread = m.get("spread", 1.0)
        tips = []
        order = list(range(n))
        back = [i for i in order if i % 2 == 0]
        front = [i for i in order if i % 2 == 1]
        jitter = rng.uniform(-0.12, 0.12, n)
        lens = rng.uniform(0.82, 1.08, n)
        for group, col in ((back, idx), (front, idx2)):
            for i in group:
                u = i / (n - 1) - 0.5
                a = u * 2 * spread + jitter[i] + rot
                k = (1.0 - 0.55 * abs(u * 2) ** 1.5) * lens[i]
                tips.append(_blade(d, x + u * h * 0.34, y, a, h * k, w0, col, ss))
        d.ellipse([x - h * 0.2, y - h * 0.05, x + h * 0.2, y + h * 0.05], fill=idx)
        if tip is not None:  # 이삭·꽃·눈: 잎 끝 몇 곳의 둥근 점 (색은 계절이 정한다)
            r = m.get("tip_size", 2.4) * ss
            pick = rng.permutation(len(tips))[:m.get("tips", 2)]
            for i in pick:
                d.ellipse([tips[i][0] - r, tips[i][1] - r, tips[i][0] + r, tips[i][1] + r], fill=tip)
    elif shape == "rosette":  # 땅에 붙은 넓은 잎 (위에서 본 방석 모양). 세로로 눌러 비스듬히 본 것처럼
        k = m.get("leaves", 6)
        r, sq = s * ss / 2, m.get("squash", 0.62)
        for i in range(k):
            a = rot + 2 * math.pi * i / k + rng.uniform(-0.25, 0.25)
            ln = r * rng.uniform(0.6, 1.05)  # 길이가 제각각이라 별이나 꽃으로 읽히지 않는다
            hw = r * m.get("width", 0.26)
            pts = []
            for t in np.linspace(0, 1, 9):  # 물방울 꼴: 가운데 뾰족, 바깥이 둥글다
                w = hw * math.sin(math.pi * t ** 0.6)
                pts.append((t * ln, w))
            pts += [(px, -py) for px, py in pts[::-1]]
            poly = [(x + math.cos(a) * px - math.sin(a) * py, y + (math.sin(a) * px + math.cos(a) * py) * sq)
                    for px, py in pts]
            d.polygon(poly, fill=idx if i % 2 == 0 else idx2)
        if tip is not None:
            rr = m.get("tip_size", 2.6) * ss
            d.ellipse([x - rr, y - rr * sq, x + rr, y + rr * sq], fill=tip)
    elif shape == "patch":  # 고르지 않은 땅 얼룩: 겹친 타원 몇
        r = s * ss / 2
        for _ in range(m.get("lobes", 4)):
            ox, oy = rng.uniform(-0.45, 0.45) * r, rng.uniform(-0.3, 0.3) * r
            rx, ry = rng.uniform(0.45, 0.7) * r, rng.uniform(0.3, 0.45) * r
            d.ellipse([x + ox - rx, y + oy - ry, x + ox + rx, y + oy + ry], fill=idx)
    elif shape == "twig":  # 마른 잔가지: 한 번 갈라진 짧은 선
        w = max(2.0, m.get("width", 2.6)) * ss
        ln = s * ss

        def seg(x0, y0, a, l):
            x1, y1 = x0 + math.cos(a) * l, y0 - math.sin(a) * l
            d.line([(x0, y0), (x1, y1)], fill=idx, width=int(round(w)))
            for cx, cy in ((x0, y0), (x1, y1)):
                d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=idx)
            return x1, y1
        x0, y0 = x - math.cos(rot) * ln / 2, y + math.sin(rot) * ln / 2
        seg(x0, y0, rot, ln)
        fx, fy = x0 + math.cos(rot) * ln * 0.55, y0 - math.sin(rot) * ln * 0.55
        seg(fx, fy, rot + rng.choice([-1.0, 1.0]) * rng.uniform(0.6, 0.9), ln * 0.38)
    elif shape == "stone":  # 작은 돌: 납작한 타원과 아래쪽의 어두운 면
        rx, ry = s * ss / 2, s * ss / 2 * 0.7
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=idx2)
        d.ellipse([x - rx, y - ry, x + rx, y + ry * 0.45], fill=idx)
        d.ellipse([x - rx * 0.86, y - ry * 0.3, x + rx * 0.86, y + ry * 0.62], fill=idx)
        d.chord([x - rx, y - ry, x + rx, y + ry], 20, 160, fill=idx2)
    else:
        raise SystemExit(f"모르는 무늬: {shape}")


WEED_SHAPES = ("clump", "rosette", "patch", "twig", "stone")


def _stamp(d, shape, x, y, s, rot, idx, ss):
    """색 번호 idx 로 무늬 하나 (작업 해상도 ss 배). 선 없이 색 면."""
    def line(x0, y0, x1, y1, w):
        d.line([(x0, y0), (x1, y1)], fill=idx, width=max(1, int(round(w))))
        for (cx, cy) in ((x0, y0), (x1, y1)):
            d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=idx)
    if shape == "tuft":  # 풀 한 포기: 밑동이 벌어진 둥근 잎 셋 (화살표로 읽히지 않게)
        h, w = s * ss, max(2.0, s * ss * 0.26)
        for ang, k, bx in ((-0.7, 0.7, -0.32), (0.05, 1.0, 0.0), (0.7, 0.7, 0.32)):
            a = ang + rot
            x0 = x + bx * h
            line(x0, y, x0 + math.sin(a) * h * k, y - math.cos(a) * h * k, w)
    elif shape == "dot":
        r = s * ss / 2
        d.ellipse([x - r, y - r, x + r, y + r], fill=idx)
    elif shape == "pebble":
        rx, ry = s * ss / 2, s * ss / 2 * 0.68
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=idx)
    elif shape == "ripple":  # 잔물결: 위로 볼록한 작은 호 둘
        w = max(2.0, s * ss * 0.16)
        r = s * ss / 2
        for ox in (-r * 0.95, r * 0.95):
            d.arc([x + ox - r, y - r * 0.6, x + ox + r, y + r * 0.6], 200, 340, fill=idx, width=int(round(w)))
    else:
        raise SystemExit(f"모르는 무늬: {shape}")


def scatter_labels(t):
    """무늬를 감싸는 평면에 흩뿌린 색 번호 지도 (TILE*ss)². 경계를 넘는 무늬는 반대편에도 그려 이음매가 없다."""
    ss = t.get("ss", 4)
    n = TILE * ss
    rng = np.random.default_rng(t["seed"])
    im = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(im)
    placed = []  # 앞 무늬들이 놓인 자리 (clear 를 준 무늬가 이것들과 겹치지 않게 피한다)
    for m in t["motifs"]:
        # 무늬마다 margin 을 따로 줄 수 있다 (큰 덤불은 칸 경계를 넘지 않게 넓게, 작은 돌은 좁게)
        margin = m.get("margin", t.get("margin", 0.0))
        if "at" in m:  # 자리를 손으로 정한 무늬 (칸 안의 px)
            pts = [np.array(p, float) for p in m["at"]]
        else:
            pts = _poisson_torus(rng, m["count"], m["min_dist"], TILE, margin=margin)
        clear = m.get("clear")
        if clear:
            pts = [p for p in pts if all(math.hypot(p[0] - q[0], p[1] - q[1]) >= clear for q in placed)]
        for p in pts:
            s = rng.uniform(*m["size"])
            rot = rng.uniform(-m.get("rot", 0.0), m.get("rot", 0.0))
            weed = m["shape"] in WEED_SHAPES
            jit = int(rng.integers(1 << 30)) if weed else 0
            placed.append(p)
            for ox in (-TILE, 0, TILE):
                for oy in (-TILE, 0, TILE):
                    if weed:
                        _stamp_weed(d, m, (p[0] + ox) * ss, (p[1] + oy) * ss, s, rot, ss, jit)
                    else:
                        _stamp(d, m["shape"], (p[0] + ox) * ss, (p[1] + oy) * ss, s, rot, m["color"], ss)
    return np.asarray(im).astype(np.int64)


def variant_labels(t):
    """[(접미사, 색 번호 지도)]. scatter.variants 의 시드마다 하나 더 (A 가 기본, B, C ...)."""
    out = [("", texture_labels(t))]
    for i, seed in enumerate(t.get("scatter", {}).get("variants", [])):
        # 변형은 시드 하나(무늬는 같고 자리만 다르다)거나, scatter 의 값을 덮어쓰는 표다 (무늬 목록까지 바꾼 변형)
        over = seed if isinstance(seed, dict) else {"seed": seed}
        out.append(("_" + chr(ord("B") + i), scatter_labels(dict(t["scatter"], **over))))
    return out


def texture_labels(t):
    """생성 원본 → 이어 붙일 수 있는 색 번호 지도 (work², 0 = 가장 넓은 바탕색).
    t["scatter"] 가 있으면 생성 원본 없이 무늬를 흩뿌린다 (scatter_labels)."""
    if "scatter" in t:
        return scatter_labels(t["scatter"])
    im = Image.open(os.path.join(SRC, t["src"] + ".png")).convert("RGB")
    x, y, s = t.get("crop", [256, 256, 512])
    work = t.get("work", 400)
    im = im.crop((x, y, x + s, y + s)).resize((work, work), Image.LANCZOS)
    px = np.asarray(im).reshape(-1, 3).astype(float)
    k = len(t["palette"])
    lab, _ = _kmeans(px, k)
    lab = lab.reshape(work, work)
    # 넓이 순으로 번호를 다시 매긴다 (0 = 바탕)
    counts = np.bincount(lab.ravel(), minlength=k)
    rank = np.argsort(-counts, kind="stable")
    lab = np.argsort(rank)[lab]
    lab = _mode_filter(_onehot(lab, k), t.get("clean", 5))
    # 이음매: 반 칸 밀어 둔 그림과 섞는다. 경계에서는 민 그림(감싸 이어짐), 가운데는 원본.
    rolled = np.roll(lab, (work // 2, work // 2), axis=(0, 1))
    c = np.abs(np.arange(work) + 0.5 - work / 2) / (work / 2)  # 0 가운데 → 1 경계
    rng = np.random.default_rng(t.get("blend_seed", 7))
    noise = ndimage.gaussian_filter(rng.standard_normal((work, work)), work / 25, mode="wrap")
    noise /= max(np.abs(noise).max(), 1e-6)
    dist = np.maximum(c[None, :], c[:, None]) + 0.12 * noise  # 경계선이 곧은 네모로 보이지 않게 흔든다
    w = np.clip((0.8 - dist) / 0.3, 0.0, 1.0)
    mix = w[None] * _onehot(lab, k) + (1 - w[None]) * _onehot(rolled, k)
    lab = mix.argmax(0)
    lab = _mode_filter(_onehot(lab, k), t.get("clean", 5))
    for idx, extra in t.get("drop_small", {}).items():  # 그 색 번호의 아주 작은 조각은 바탕으로
        lab = _drop_small(lab, int(idx), extra)
    return lab


def _drop_small(lab, idx, min_area):
    m = lab == idx
    cl, n = ndimage.label(np.tile(m, (3, 3)))
    h, w = lab.shape
    center = cl[h:2 * h, w:2 * w]
    sizes = np.bincount(cl.ravel())
    small = (sizes < min_area)[center] & m
    out = lab.copy()
    out[small] = 0
    return out


def render_labels(lab, palette, size=TILE):
    """색 번호 지도 → size² RGB (감싸는 경계로 줄여 이음매가 없다)."""
    pal = np.array(palette, np.float32)
    rgb = pal[lab]
    h = lab.shape[0]
    big = np.tile(rgb, (3, 3, 1))
    chans = [pp._resize_f(big[..., i], (size * 3, size * 3)) for i in range(3)]
    out = np.stack(chans, -1)[size:2 * size, size:2 * size]
    return np.clip(np.rint(out), 0, 255).astype(np.uint8)


def opaque(rgb):
    return np.dstack([rgb, np.full(rgb.shape[:2], 255, np.uint8)])


def render_cutout(lab, palette, ground, size=TILE):
    """색 번호 지도 → size² RGBA. ground 의 색 번호(바탕, 바탕의 잔풀, 땅 얼룩)는 투명하고 나머지 무늬만 남는다 (M11 R1).
    색을 알파로 미리 곱해 줄이므로 무늬의 가장자리에 바탕색이 묻지 않는다. 감싸는 경계는 render_labels 와 같다."""
    pal = np.array(palette, np.float32)
    keep = (~np.isin(lab, list(ground))).astype(np.float32)
    big_a = np.tile(keep, (3, 3))
    big = np.tile(pal[lab] * keep[..., None], (3, 3, 1))
    cut = slice(size, 2 * size)
    a = pp._resize_f(big_a, (size * 3, size * 3))[cut, cut]
    pre = np.stack([pp._resize_f(big[..., i], (size * 3, size * 3)) for i in range(3)], -1)[cut, cut]
    a = np.clip(a, 0.0, 1.0)
    rgb = np.where(a[..., None] > 1e-4, pre / np.maximum(a[..., None], 1e-6), 0.0)
    out = np.dstack([np.clip(np.rint(rgb), 0, 255), np.rint(a * 255)]).astype(np.uint8)
    out[out[..., 3] == 0] = 0  # 보이지 않는 픽셀의 색은 0 (같은 입력이면 같은 바이트)
    return out


# ---------- 가장자리 (blob 47) ----------

def blob_masks():
    """같은 그림이 되는 8비트 마스크를 하나로 줄인 47개 (대각선은 양옆이 둘 다 같을 때만 센다)."""
    out = []
    for m in range(256):
        r = m
        for d, (a, b) in ((NE, (N, E)), (SE, (S, E)), (SW, (S, W)), (NW, (N, W))):
            if not (m & a and m & b):
                r &= ~d
        if r not in out:
            out.append(r)
    return sorted(out)


def _wobble(t, amp, waves, phase, flat):
    """한 변을 따라 흔들리는 양. 칸 끝에서 flat px 안쪽까지는 0 이라 옆 조각·둥근 모서리와 꺾임 없이 이어진다."""
    u = np.clip((t - flat) / (TILE - 2 * flat), 0, 1)
    return amp * np.sin(np.pi * waves * u + phase) * np.sin(np.pi * u) ** 2


def edge_alpha(mask, e, ss=4):
    """가장자리 조각의 알파 (TILE², 0..1). ss 배로 그려 줄인다 (부드러운 경계)."""
    n = TILE * ss
    c = (np.arange(n) + 0.5) / ss
    X, Y = np.meshgrid(c, c)
    d, r, amp, waves = e["inset"], e["corner_radius"], e["wobble"], e["waves"]
    inside = np.ones((n, n), bool)
    # 열린 변(이웃이 다른 땅): 안쪽으로 d (+흔들림) 들어간 곳이 경계
    sides = {N: (Y, X, 0.0), S: (TILE - Y, X, 1.0), W: (X, Y, 2.0), E: (TILE - X, Y, 3.0)}
    for bit, (depth, along, ph) in sides.items():
        if not mask & bit:
            inside &= depth >= d + _wobble(along, amp, waves, ph, d + r)
    # 바깥 모서리: 두 변이 다 열려 있으면 둥글게
    corners = {(N, W): (d + r, d + r, -1, -1), (N, E): (TILE - d - r, d + r, 1, -1),
               (S, W): (d + r, TILE - d - r, -1, 1), (S, E): (TILE - d - r, TILE - d - r, 1, 1)}
    for (a, b), (cx, cy, sx, sy) in corners.items():
        if not mask & a and not mask & b:
            zone = ((X - cx) * sx > 0) & ((Y - cy) * sy > 0)
            inside &= ~zone | ((X - cx) ** 2 + (Y - cy) ** 2 <= r * r)
    # 안쪽 모서리: 양옆은 같은데 대각선이 다르면 모서리를 반지름 d 로 파낸다 (옆 조각의 경계와 이어진다)
    inner = {NE: (N, E, TILE, 0), SE: (S, E, TILE, TILE), SW: (S, W, 0, TILE), NW: (N, W, 0, 0)}
    for diag, (a, b, cx, cy) in inner.items():
        if mask & a and mask & b and not mask & diag:
            inside &= (X - cx) ** 2 + (Y - cy) ** 2 >= d * d
    al = inside.astype(np.float32).reshape(TILE, ss, TILE, ss).mean((1, 3))
    return al


def edge_rim(mask, e, ss=4):
    """경계 안쪽 rim px 띠 (물의 밝은 테두리 등). 0..1"""
    a = edge_alpha(mask, e, ss)
    if not e.get("rim"):
        return np.zeros_like(a)
    # 경계에서 rim 만큼 안쪽까지. 칸 경계 너머는 같은 땅이므로 가장자리 반사 패딩 대신 1 로 둔다
    pad = int(e["rim"]) + 2
    big = np.pad(a, pad, mode="edge")
    inner = ndimage.grey_erosion(big, size=(2 * e["rim"] + 1, 2 * e["rim"] + 1))[pad:-pad, pad:-pad]
    return np.clip(a - inner, 0, 1)


def edge_piece(base_rgb, mask, e):
    a = edge_alpha(mask, e)
    rgb = base_rgb.astype(np.float32)
    if e.get("rim"):
        rim = edge_rim(mask, e)
        rgb = rgb * (1 - rim[..., None]) + np.array(e["rim_color"], np.float32) * rim[..., None]
    out = np.dstack([np.clip(np.rint(rgb), 0, 255), np.rint(a * 255)]).astype(np.uint8)
    out[out[..., 3] == 0, :3] = base_rgb[out[..., 3] == 0]  # 투명한 곳도 색을 남긴다 (Bilinear 번짐 방지)
    return out


def soil_rim_piece(grass_rgb, mask, e):
    """밭의 테두리 조각 (M10g): 그 칸이 흙으로 남는 자리 (edge_alpha) 의 여집합을 풀의 바탕색으로 칠한다. 흙·갈린 흙·젖은 흙의 위에 덧그려
    밭의 바깥 변이 안으로 들어가고 모서리가 둥글어진다. lip 이 있으면 풀과 흙 사이에 lip px 의 반투명한 짙은 금을 둔다 (아래의 흙이 무엇이든 한 톤 짙어진다).
    투명한 곳에도 풀색을 남긴다 (Bilinear 번짐 방지)."""
    soil = edge_alpha(mask, e)
    grass = 1.0 - soil
    rgb = np.empty((TILE, TILE, 3), np.float32)
    rgb[:] = grass_rgb
    alpha = grass
    lip = e.get("lip")
    if lip:
        pad = int(lip) + 2
        big = np.pad(soil, pad, mode="edge")          # 칸 경계 너머는 같은 밭이다 (금이 칸의 안쪽 변을 따라 돌지 않는다)
        inner = ndimage.grey_erosion(big, size=(2 * lip + 1, 2 * lip + 1))[pad:-pad, pad:-pad]
        band = np.clip(soil - inner, 0, 1) * e["lip_alpha"]
        alpha = grass + band * (1 - grass)
        mix = np.where(alpha > 1e-4, band * (1 - grass) / np.maximum(alpha, 1e-6), 0.0)[..., None]
        rgb = rgb * (1 - mix) + np.array(e["lip_color"], np.float32) * mix
    out = np.dstack([np.clip(np.rint(rgb), 0, 255), np.rint(alpha * 255)]).astype(np.uint8)
    out[out[..., 3] == 0, :3] = grass_rgb
    return out


# ---------- 소품 ----------

def place(rgb, alpha, canvas, target, margin=4):
    """잘라 둔 소품을 target ({"height"|"width": px}) 크기로 줄여 캔버스 아래 가운데에 둔다 (발 피벗)."""
    cw, ch = canvas
    h, w = alpha.shape
    s = target["height"] / h if "height" in target else target["width"] / w
    s = min(s, (cw - 2 * margin) / w, (ch - 2 * margin) / h)
    nw, nh = max(1, round(w * s)), max(1, round(h * s))
    pre = [pp._resize_f(rgb[..., i] * alpha, (nw, nh)) for i in range(3)]
    al = np.clip(pp._resize_f(alpha, (nw, nh)), 0.0, 1.0)
    y0 = ch - margin - nh
    x0 = (cw - nw) // 2 + target.get("dx", 0)
    out = np.zeros((ch, cw, 4), np.float32)
    safe = np.maximum(al, 1e-6)
    for i in range(3):
        out[y0:y0 + nh, x0:x0 + nw, i] = np.where(al > 1e-3, pre[i] / safe, 0.0)
    out[y0:y0 + nh, x0:x0 + nw, 3] = al * 255.0
    out[..., :3] = np.clip(out[..., :3], 0, 255)
    return np.rint(out).astype(np.uint8), s


def cut_prop(name, item, post, target=None, outline_px=None):
    """target·outline_px 가 있으면 외곽선 굵기를 게임 크기 기준 outline_px 로 맞춘다 (원본 크기와 줄이는 배율이 소품마다 달라서)."""
    if target is not None and outline_px:
        rgb, alpha = cut_prop(name, dict(item, outline_width=0), post)
        h, w = alpha.shape
        s = target["height"] / h if "height" in target else target["width"] / w
        item = dict(item, outline_width=max(1, int(round(outline_px / s))))
    p = dict(post)
    p.update(item.get("post", {}))
    if item.get("keep_enclosed"):
        p["enclosed_min_area"] = None
    src = os.path.join(SRC, name + ".png")
    if item.get("paint_bg") or item.get("stripes") or item.get("decorate") or item.get("grow"):
        import io
        im = Image.open(src).convert("RGB")
        a = np.asarray(im)
        bgc = tuple(int(c) for c in np.median(a[0], axis=0))
        d = ImageDraw.Draw(im)
        # 소품 밖에 그려진 바닥 등을 배경색(위 줄 중앙값)으로 먼저 지운다 (1024 기준 사각형)
        for r in item.get("paint_bg", []):
            d.rectangle(tuple(r), fill=bgc)
        st = item.get("stripes")
        if st:  # 사각형 안의 배경색 픽셀만 세로 줄무늬 천으로 칠한다 (닫힌 부스의 커튼. 앞의 기둥·선은 그대로)
            a = np.asarray(im).astype(int)
            x0, y0, x1, y1 = st["rect"]
            sub = a[y0:y1, x0:x1]
            near = np.abs(sub - np.array(bgc)).sum(-1) < p["color_distance"]
            xs = (np.arange(x1 - x0)[None, :] // st["width"]) % len(st["colors"])
            cols = np.array(st["colors"])[np.broadcast_to(xs, near.shape)]
            sub[near] = cols[near]
            # 천의 위·아래 끝에 굵은 선
            for yy in (0, y1 - y0 - st["line"]):
                band = near[yy:yy + st["line"]] if yy == 0 else near[-st["line"]:]
                sub[yy:yy + st["line"]][band] = p["outline_color"]
            a[y0:y1, x0:x1] = sub
            im = Image.fromarray(a.astype(np.uint8))
        if item.get("grow"):
            im = _grow(im, item["grow"])
        dec = item.get("decorate")
        if dec:
            im = _decorate(im, dec, p["outline_color"])
        buf = io.BytesIO()
        im.save(buf, format="PNG")
        buf.seek(0)
        src = buf
    if item.get("holes"):  # 구멍 메우기(keep_enclosed) 뒤에 이 점들(1024 기준)이 든 배경색 영역만 다시 뚫는다
        rgb, alpha = _cutout_with_holes(src, p, item.get("outline_width", 12), item["holes"])
    else:
        rgb, alpha = pp.cutout(src, p, item.get("outline_width", 12))
    return pp.trim(rgb, alpha)


def crop_top(rgb, alpha, frac, ow):
    """위에서 frac 만 남기고 아래(나무 줄기)를 자른 뒤, 자른 곳을 둥근 바닥선으로 닫는다 (덤불)."""
    h = alpha.shape[0]
    cut = int(round(h * frac))
    rgb, alpha = rgb[:cut].copy(), alpha[:cut].copy()
    m = alpha > 0.5
    yy, xx = np.ogrid[-ow:ow + 1, -ow:ow + 1]
    disc = (xx * xx + yy * yy) <= ow * ow
    inner = ndimage.binary_erosion(np.pad(m, ((0, ow + 1), (0, 0))), structure=disc)[:cut]
    edge = m & ~inner
    rgb[edge] = [24, 20, 20]
    return pp.trim(rgb, alpha)


def _grow(im, g):
    """그림을 위아래로 키운다 (원본 좌표). band [y0, y1] 의 가로줄들을 되풀이해 add 줄을 y1 자리에 끼워 넣는다
    (세로 줄무늬뿐인 벽을 높인다). windows 의 [x, y] 마다 원본과 같은 모양의 둥근 창(검은 테·흰 테·검은 유리·흰 십자)을
    그린다. 반지름 등은 window 에 둔다. 원본 창은 처마에 반쯤 가려 있어 베끼지 않고 그린다."""
    a = np.asarray(im)
    y0, y1 = g["band"]
    band = a[y0:y1]
    reps = -(-g["add"] // len(band))
    filler = np.concatenate([band] * reps)[:g["add"]]
    out = Image.fromarray(np.concatenate([a[:y1], filler, a[y1:]]))
    w = g.get("window", {})
    r, ring, rim, bar = w.get("r", 56), w.get("ring", 8), w.get("rim", 9), w.get("bar", 7)
    ss = 4
    for x, y in g.get("windows", []):
        n = 2 * r * ss
        c = n / 2
        inner = (r - ring - rim) * ss
        h = bar * ss / 2
        # 십자가 검은 유리 밖으로 나가지 않게 유리 원으로 자른다
        glass = Image.new("L", (n, n), 0)
        ImageDraw.Draw(glass).ellipse((c - inner, c - inner, c + inner, c + inner), fill=255)
        cross = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        dc = ImageDraw.Draw(cross)
        dc.rectangle((c - inner, c - h, c + inner, c + h), fill=(255, 255, 255, 255))
        dc.rectangle((c - h, c - inner, c + h, c + inner), fill=(255, 255, 255, 255))
        base = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        db = ImageDraw.Draw(base)
        for rad, col in ((r, (20, 20, 20, 255)), (r - ring, (255, 255, 255, 255)), (r - ring - rim, (20, 20, 20, 255))):
            db.ellipse((c - rad * ss, c - rad * ss, c + rad * ss, c + rad * ss), fill=col)
        base.paste(cross, (0, 0), Image.composite(cross.getchannel("A"), Image.new("L", (n, n), 0), glass))
        base = base.resize((2 * r, 2 * r), Image.LANCZOS)
        out = out.convert("RGBA")
        out.alpha_composite(base, (x - r, y - r))
        out = out.convert("RGB")
    return out


def _decorate(im, dec, line):
    """원본(1024)에 단순한 꾸밈을 그린다: recolor (사각형 안의 한 색을 다른 색으로), notes (기울어진 종이),
    pins (둥근 압정). 생성이 비워 둔 게시판을 채우는 데 쓴다. 선 굵기는 1024 기준 px."""
    a = np.asarray(im).astype(int)
    rc = dec.get("recolor")
    if rc:
        x0, y0, x1, y1 = rc["rect"]
        sub = a[y0:y1, x0:x1]
        near = np.abs(sub - np.array(rc["from"])).sum(-1) < rc["tol"]
        sub[near] = rc["to"]
    im = Image.fromarray(a.astype(np.uint8))
    lw = dec.get("line_width", 8)
    for cx, cy, w, h, ang, col in dec.get("notes", []):
        layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
        ImageDraw.Draw(layer).rectangle([cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2], fill=tuple(col) + (255,),
                                        outline=tuple(line) + (255,), width=lw)
        for i, yy in enumerate((-0.18, 0.02, 0.22)):  # 글자 대신 연한 줄 셋
            ImageDraw.Draw(layer).rounded_rectangle(
                [cx - w * 0.3, cy + yy * h - 5, cx + w * (0.3 if i < 2 else 0.1), cy + yy * h + 5], radius=5,
                fill=(200, 196, 190, 255))
        layer = layer.rotate(ang, center=(cx, cy), resample=Image.BICUBIC)
        im = Image.alpha_composite(im.convert("RGBA"), layer).convert("RGB")
    d = ImageDraw.Draw(im)
    for x, y, r, col in dec.get("pins", []):
        d.ellipse([x - r, y - r, x + r, y + r], fill=tuple(col), outline=tuple(line), width=max(2, lw // 2))
    return im


def _cutout_with_holes(src, p, outline_width, holes):
    a = pp._rgb(src)
    mask = pp.subject_mask(a, p["color_distance"], None)
    bg = np.median(pp._border(a), axis=0)
    near = np.abs(a - bg).sum(axis=2) < p["color_distance"]
    lab, _ = ndimage.label(near)
    for h in holes:  # 점 [x, y] 또는 사각형 [x0, y0, x1, y1] (그 안에 닿는 배경색 영역 전부)
        if len(h) == 2:
            ids = {lab[h[1], h[0]]}
        else:
            ids = set(np.unique(lab[h[1]:h[3], h[0]:h[2]]))
        for i in ids - {0}:
            mask &= lab != i
    if p["edge_shrink"]:
        mask = ndimage.binary_erosion(mask, iterations=p["edge_shrink"])
    rgb = a.astype(float)
    o = outline_width
    yy, xx = np.ogrid[-o:o + 1, -o:o + 1]
    grown = ndimage.binary_dilation(mask, structure=(xx * xx + yy * yy) <= o * o)
    rgb[grown & ~mask] = p["outline_color"]
    alpha = ndimage.gaussian_filter(grown.astype(float), p["alpha_blur"])
    return rgb, alpha


def _hsv(rgb):
    r, g, b = [rgb[..., i] / 255.0 for i in range(3)]
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rr = m & (mx == r)
    gg = m & (mx == g) & ~rr
    bb = m & ~rr & ~gg
    h[rr] = ((g - b)[rr] / d[rr]) % 6
    h[gg] = (b - r)[gg] / d[gg] + 2
    h[bb] = (r - g)[bb] / d[bb] + 4
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    return h * 60, s, mx


def season_tree(img, sea, foliage, seed=3):
    """봄 나무 RGBA → 그 계절. 잎(초록 색상) 픽셀의 밝기 순위를 계절의 색 띠(밝음→어두움)에 옮긴다.
    snow 가 있으면 잎 덩어리 윗부분을 흔들리는 경계로 눈 색으로 덮는다."""
    rgb = img[..., :3].astype(np.float32)
    a = img[..., 3]
    h, s, v = _hsv(rgb)
    leaf = (a > 0) & (h >= foliage["hue"][0]) & (h <= foliage["hue"][1]) & (s >= foliage["min_sat"]) \
        & (v >= foliage["min_val"])
    out = img.copy()
    ramp = np.array(sea["leaf"], np.float32)  # 밝음 → 어두움
    vals = v[leaf]
    lo, hi = np.percentile(vals, 5), np.percentile(vals, 95)
    t = np.clip((hi - vals) / max(hi - lo, 1e-6), 0, 1) * (len(ramp) - 1)
    i0 = np.floor(t).astype(int)
    i1 = np.minimum(i0 + 1, len(ramp) - 1)
    f = (t - i0)[:, None]
    # 계단처럼 단색으로 (그라데이션 없음): 가장 가까운 띠 색
    col = np.where(f < 0.5, ramp[i0], ramp[i1])
    out[..., :3][leaf] = np.rint(col).astype(np.uint8)
    if sea.get("snow"):  # 잎 덩어리 위쪽을 물결 경계 아래까지 눈으로 덮는다 (경계는 가로로 완만한 물결)
        sn = sea["snow"]
        ys, xs = np.nonzero(leaf)
        y0, y1 = ys.min(), ys.max()
        X = np.arange(img.shape[1])
        line = y0 + (y1 - y0) * sn["depth"] + (y1 - y0) * 0.06 * np.sin(X / img.shape[1] * 2 * np.pi * sn["waves"] + seed)
        Y = np.arange(img.shape[0])[:, None]
        hs, vs = _hsv(rgb)[1:]
        light = (hs < 0.25) & (vs > 0.75) & (a > 200)  # 잎 위의 흰 점도 눈 아래로
        cover = (leaf | light) & (Y <= line[None, :])
        out[..., :3][cover] = sn["color"]
    return out


# ---------- 울타리 ----------

def fence_piece(conn, f):
    """이웃 연결(N E S CW 비트) → RGBA. 캔버스 폭 100, 발(칸 가운데)은 아래 margin 줄."""
    CW, H, m = TILE, f["canvas_height"], f["margin"]
    ss = 4
    base = H - m                       # 칸 가운데의 y (발)
    post_w, post_h = f["post_width"], f["post_height"]
    rails = f["rails"]                 # [(땅에서 높이, 두께)]
    ow = f["outline"]
    # 넓게 그린 뒤(옆 칸까지 이어진 가로대) 가운데만 잘라 끝 막음선이 생기지 않게 한다
    PW = CW * 3
    fill = Image.new("L", (PW * ss, H * ss), 0)
    rail_l = Image.new("L", (PW * ss, H * ss), 0)
    dp, dr = ImageDraw.Draw(fill), ImageDraw.Draw(rail_l)
    cx = CW + CW / 2

    def rect(d, x0, y0, x1, y1, rad=0):
        d.rounded_rectangle([x0 * ss, y0 * ss, x1 * ss - 1, y1 * ss - 1], radius=rad * ss, fill=255)

    for hgt, th in rails:
        y = base - hgt
        if conn & W_BIT:
            rect(dr, cx - CW, y - th / 2, cx, y + th / 2)
        if conn & E_BIT:
            rect(dr, cx, y - th / 2, cx + CW, y + th / 2)
        if conn & W_BIT:  # 왼쪽 이웃의 가로대도 이어서 그린다 (잘라 낼 곳)
            rect(dr, cx - 2 * CW, y - th / 2, cx - CW, y + th / 2)
        if conn & E_BIT:
            rect(dr, cx + CW, y - th / 2, cx + 2 * CW, y + th / 2)
    if conn & N_BIT:  # 북쪽 기둥의 발(TILE 위)에서 이 기둥 머리까지 세로 판자 (기둥과 겹치지 않는다)
        rect(dr, cx - f["vrail_width"] / 2, base - TILE - 6, cx + f["vrail_width"] / 2, base - post_h + 4)
    rect(dp, cx - post_w / 2, base - post_h, cx + post_w / 2, base, rad=post_w / 2)
    post = np.asarray(fill, np.float32).reshape(H, ss, PW, ss).mean((1, 3)) / 255
    rail = np.asarray(rail_l, np.float32).reshape(H, ss, PW, ss).mean((1, 3)) / 255
    shape = np.maximum(post, rail)
    o = ow
    yy, xx = np.ogrid[-o:o + 1, -o:o + 1]
    disc = (xx * xx + yy * yy) <= o * o
    grown = ndimage.grey_dilation(shape, footprint=disc)
    rgb = np.zeros((H, PW, 3), np.float32)
    rgb[:] = f["outline_color"]
    rail_c, post_c = np.array(f["rail_color"], np.float32), np.array(f["post_color"], np.float32)
    # 기둥이 가로대 앞에 있다
    rgb = rgb * (1 - rail[..., None]) + rail_c * rail[..., None]
    pin = np.clip(post, 0, 1)
    # 기둥 안쪽도 외곽선으로 가로대와 갈라 둔다
    post_line = np.clip(ndimage.grey_dilation(post, footprint=disc) - post, 0, 1) * (rail > 0)
    rgb = rgb * (1 - post_line[..., None]) + np.array(f["outline_color"], np.float32) * post_line[..., None]
    rgb = rgb * (1 - pin[..., None]) + post_c * pin[..., None]
    # 기둥 머리 장식: 둥근 위
    out = np.dstack([rgb, grown * 255])[:, CW:2 * CW]
    return np.clip(np.rint(out), 0, 255).astype(np.uint8)


N_BIT, E_BIT, S_BIT, W_BIT = 1, 2, 4, 8


def _sign_icon(d, icon, cx, cy, u, c, line, lw):
    """판 위의 그림 하나 (글자 없이 무엇을 넓히는지). d 는 그리는 판, (cx, cy) 는 그림의 가운데, u 는 한 단위(작업 px),
    c 는 색 표, lw 는 안쪽 선 굵기 (작업 px). 겉선을 먼저 굵게 그리고 그 위에 색 면을 얹는다."""
    c = {k: tuple(v) for k, v in c.items()}
    def blob(boxes, fill):
        for x0, y0, x1, y1 in boxes:
            d.ellipse([x0 - lw, y0 - lw, x1 + lw, y1 + lw], fill=line)
        for x0, y0, x1, y1 in boxes:
            d.ellipse([x0, y0, x1, y1], fill=fill)

    def poly(pts, fill):
        d.polygon(pts, fill=fill)
        d.line(pts + [pts[0]], fill=line, width=int(round(lw)), joint="curve")

    def leaf(x0, y0, ang, ln, wd, fill):  # 물방울 꼴 잎: (x0, y0) 에서 ang 쪽으로
        pts = []
        for t in np.linspace(0, 1, 13):
            w = wd * math.sin(math.pi * t ** 0.9)
            pts.append((t * ln, w))
        pts += [(px, -py) for px, py in pts[::-1]]
        rot = [(x0 + math.cos(ang) * px - math.sin(ang) * py, y0 - math.sin(ang) * px - math.cos(ang) * py)
               for px, py in pts]
        d.polygon(rot, fill=fill)
        d.line(rot + [rot[0]], fill=line, width=int(round(lw)), joint="curve")

    if icon == "sprout":  # 밭: 흙 두둑에서 올라온 떡잎 둘
        by = cy + 10 * u
        d.line([(cx, by - 2 * u), (cx, cy - 1 * u)], fill=line, width=int(round(2.8 * u + 2 * lw)))
        d.line([(cx, by - 2 * u), (cx, cy - 1 * u)], fill=c["leaf"], width=int(round(2.8 * u)))
        leaf(cx, cy - 0.5 * u, math.radians(128), 14.5 * u, 4.4 * u, c["leaf"])
        leaf(cx, cy - 0.5 * u, math.radians(52), 14.5 * u, 4.4 * u, c["leaf_light"])
        d.chord([cx - 12 * u - lw, by - 5 * u - lw, cx + 12 * u + lw, by + 5 * u + lw], 180, 360, fill=line)
        d.rectangle([cx - 12 * u - lw, by - 1, cx + 12 * u + lw, by + lw], fill=line)
        d.chord([cx - 12 * u, by - 5 * u, cx + 12 * u, by + 5 * u], 180, 360, fill=c["soil"])
    elif icon == "chick":  # 축사: 병아리 한 마리 (몸, 머리, 부리, 눈, 날개)
        bx, by = cx + 2 * u, cy + 3.5 * u
        hx, hy = cx - 5.5 * u, cy - 4.5 * u
        poly([(hx - 6.5 * u, hy - 0.5 * u), (hx - 11.5 * u, hy + 1.5 * u), (hx - 6.5 * u, hy + 3.5 * u)], c["beak"])
        blob([(bx - 10.5 * u, by - 8 * u, bx + 10.5 * u, by + 8 * u), (hx - 7 * u, hy - 7 * u, hx + 7 * u, hy + 7 * u)],
             c["chick"])
        d.arc([bx - 3 * u, by - 4 * u, bx + 7 * u, by + 4 * u], 20, 170, fill=line, width=int(round(lw)))
        d.ellipse([hx - 3.6 * u, hy - 2.6 * u, hx - 0.8 * u, hy + 0.2 * u], fill=line)
        for fx in (bx - 3.5 * u, bx + 3.5 * u):
            d.line([(fx, by + 7.5 * u), (fx, by + 11 * u)], fill=line, width=int(round(lw)))
    elif icon == "cheese":  # 공방: 치즈 한 조각 (윗면 세모, 앞면 네모, 구멍 셋)
        ax, cxr, ty, by = cx - 13 * u, cx + 13 * u, cy - 2.5 * u, cy + 8.5 * u
        poly([(ax, ty), (cx + 7 * u, cy - 11 * u), (cxr, ty)], c["cheese_light"])
        poly([(ax, ty), (cxr, ty), (cxr, by), (ax, by)], c["cheese"])
        for hx, hy, hr in ((-6.5, 3.2, 2.7), (3.5, 5.0, 2.1), (8.5, 1.0, 1.7)):
            d.ellipse([cx + (hx - hr) * u, cy + (hy - hr) * u, cx + (hx + hr) * u, cy + (hy + hr) * u],
                      fill=c["cheese_hole"], outline=line, width=max(1, int(round(lw * 0.6))))
    elif icon != "none":
        raise SystemExit(f"모르는 표지판 그림: {icon}")


def _sign_canvas(g, CW, H, ss=4):
    """표지판과 딱지가 같이 쓰는 그리기 판: (canvas, paste, finish). paste 는 겉선으로 부풀려 깔고 속을 얹고, finish 는 줄여 RGBA 로 낸다."""
    ow = g["outline"]
    line = tuple(g["outline_color"])
    yy, xx = np.ogrid[-ow * ss:ow * ss + 1, -ow * ss:ow * ss + 1]
    disc = (xx * xx + yy * yy) <= (ow * ss) ** 2
    canvas = np.zeros((H * ss, CW * ss, 4), np.float32)

    def paste(mask, rgb_im, grow=True):
        """mask(L) 를 겉선으로 부풀려 깔고 그 위에 rgb_im(RGB, 같은 크기) 을 mask 만큼 얹는다. grow 가 False 면 부풀리지 않는다 (겉선 없이 얹는다)."""
        a = np.asarray(mask, np.float32) / 255
        grown = ndimage.grey_dilation(a, footprint=disc) if grow else a
        for alpha, col in ((grown, np.array(line, np.float32)), (a, np.asarray(rgb_im, np.float32))):
            al = alpha[..., None]
            canvas[..., :3] = canvas[..., :3] * (1 - al) + col * al
            canvas[..., 3:] = np.maximum(canvas[..., 3:], al)

    def finish():
        a = canvas[..., 3:]
        pre = (canvas[..., :3] * a).reshape(H, ss, CW, ss, 3).mean((1, 3))
        al = a.reshape(H, ss, CW, ss, 1).mean((1, 3))
        rgb = np.where(al > 1e-4, pre / np.maximum(al, 1e-6), np.array(line, np.float32))
        return np.clip(np.rint(np.dstack([rgb, al * 255])), 0, 255).astype(np.uint8)

    return paste, finish


def _badge_disc(bd, size, px, py, ss, color=None, mark_color=None):
    """더하기 딱지 하나의 (mask, 속 그림): (px, py) 가 가운데 (그리는 판의 px)."""
    r = bd["radius"]
    badge = Image.new("L", size, 0)
    ImageDraw.Draw(badge).ellipse([(px - r) * ss, (py - r) * ss, (px + r) * ss, (py + r) * ss], fill=255)
    brgb = Image.new("RGB", size, tuple(color or bd["color"]))
    db = ImageDraw.Draw(brgb)
    ms, mt = bd["mark_size"], bd["mark_width"]
    for x0, y0, x1, y1 in ((px - ms / 2, py - mt / 2, px + ms / 2, py + mt / 2),
                           (px - mt / 2, py - ms / 2, px + mt / 2, py + ms / 2)):
        db.rounded_rectangle([x0 * ss, y0 * ss, x1 * ss, y1 * ss], radius=mt / 2 * ss,
                             fill=tuple(mark_color or bd["mark_color"]))
    return badge, brgb


def badge_piece(g, piece):
    """딱지만 한 장 → RGBA (M11 R1). 표지판의 딱지와 같은 동그라미·겉선이고 색만 다르다 (살 수 있음: 초록, 모자람: 회색).
    게임이 판 위에 따로 얹어 살 수 있을 때만 튀게 한다. 발바닥 줄(캔버스 아래 margin)이 겉선의 맨 아래다."""
    bd, ss = g["badge"], 4
    CW, H = bd["canvas"]
    paste, finish = _sign_canvas(g, CW, H, ss)
    # 반 px 올린다: 동그라미의 아래 끝 줄이 발바닥 줄을 넘지 않고, 가운데가 판에 그릴 때처럼 반 px 자리에 와서 판 위에 px 가 맞게 얹힌다
    py = H - g["margin"] - g["outline"] - bd["radius"] - 0.5
    mask, rgb = _badge_disc(bd, (CW * ss, H * ss), CW / 2, py, ss, piece.get("color"), piece.get("mark_color"))
    paste(mask, rgb)
    return finish()


def sign_piece(g, icon="none", icon_unit=None, with_badge=True):
    """넓히기 표지판 → RGBA (M11 S8). 기둥 하나에 조금 기운 나무 판, 판에는 글자 대신 그림 하나(icon)와 모서리의 더하기 딱지.
    with_badge 가 False 면 딱지를 그리지 않는다 (게임이 badge_piece 의 딱지를 따로 얹는다, M11 R1).
    생성 그림(Art/Village 의 시안)의 문법을 코드로 따른다: 납작한 나무색, 굵은 겉선, 짧은 나뭇결 몇 줄, 모서리의 못.
    외곽선의 맨 아래가 발바닥 줄(캔버스 아래 margin)이다."""
    CW, H = g["canvas"]
    m, ow, ss = g["margin"], g["outline"], 4
    line = tuple(g["outline_color"])
    base = H - m - ow                  # 기둥의 맨 아래. 그 아래 ow 줄은 외곽선이다
    cx = CW / 2
    bw, bh = g["board"]
    by1 = base - g["board_lift"]       # 판의 아랫변
    by0 = by1 - bh
    bcy = (by0 + by1) / 2
    paste, finish = _sign_canvas(g, CW, H, ss)

    # 기둥
    pw = g["post_width"]
    post = Image.new("L", (CW * ss, H * ss), 0)
    ImageDraw.Draw(post).rounded_rectangle(
        [(cx - pw / 2) * ss, bcy * ss, (cx + pw / 2) * ss - 1, base * ss - 1], radius=2 * ss, fill=255)
    post_rgb = Image.new("RGB", post.size, tuple(g["post_color"]))
    dp = ImageDraw.Draw(post_rgb)
    for gx, gy0, gy1 in g.get("post_grain", []):  # 기둥의 세로 나뭇결
        dp.line([((cx + gx) * ss, (base - gy0) * ss), ((cx + gx) * ss, (base - gy1) * ss)], fill=tuple(g["grain_color"]),
                width=int(round(g["grain_width"] * ss)))
    paste(post, post_rgb)

    # 판: 따로 그려 조금 기울인다 (손으로 박은 팻말). 나뭇결과 못, 그림은 판과 함께 기운다
    board = Image.new("L", (CW * ss, H * ss), 0)
    box = [(cx - bw / 2) * ss, by0 * ss, (cx + bw / 2) * ss - 1, by1 * ss - 1]
    ImageDraw.Draw(board).rounded_rectangle(box, radius=g["board_radius"] * ss, fill=255)
    face = Image.new("RGB", board.size, tuple(g["board_color"]))
    df = ImageDraw.Draw(face)
    gw = int(round(g["grain_width"] * ss))
    seam = by0 + bh * g.get("seam", 0.5)
    df.line([(box[0], seam * ss), (box[2], seam * ss)], fill=tuple(g["seam_color"]), width=gw)  # 널 두 장의 이음
    for gx0, gx1, gy in g.get("grain", []):  # 짧은 나뭇결 (판 왼쪽 위에서 잰 px)
        df.line([((cx - bw / 2 + gx0) * ss, (by0 + gy) * ss), ((cx - bw / 2 + gx1) * ss, (by0 + gy) * ss)],
                fill=tuple(g["grain_color"]), width=gw)
    nr, ni = g["nail_radius"] * ss, g["nail_inset"] * ss
    for nx in (box[0] + ni, box[2] - ni):
        for ny in (box[1] + ni, box[3] - ni):
            df.ellipse([nx - nr, ny - nr, nx + nr, ny + nr], fill=tuple(g["nail_color"]), outline=line,
                       width=max(1, int(round(g["inner_line"] * ss * 0.8))))
    u = (icon_unit or g["icon_unit"]) * ss
    _sign_icon(df, icon, (cx + g["icon_dx"]) * ss, (bcy + g["icon_dy"]) * ss, u, g["icon_colors"], line,
               g["inner_line"] * ss)
    tilt, center = g.get("tilt", 0.0), (cx * ss, bcy * ss)
    board = board.rotate(tilt, resample=Image.BICUBIC, center=center)
    face = face.rotate(tilt, resample=Image.BICUBIC, center=center, fillcolor=tuple(g["board_color"]))
    paste(board, face)

    # 더하기 딱지: 판의 오른쪽 위 모서리에 걸친 동그라미 ("더 넓게"). 기울지 않는다
    bd = g.get("badge")
    if bd and with_badge:
        mask, rgb = _badge_disc(bd, board.size, cx + bw / 2 + bd["dx"], by0 + bd["dy"], ss)
        paste(mask, rgb)

    return finish()


def fence_name(conn):
    s = "".join(c for b, c in ((N_BIT, "N"), (E_BIT, "E"), (S_BIT, "S"), (W_BIT, "W")) if conn & b)
    return "SPR_Fence_" + (s or "Post")


# ---------- 출입구 ----------

def paw_overlay(rgb, pw):
    """길 타일 위에 발바닥 무늬 하나 (선 없이 색 면)."""
    ss = 4
    im = Image.new("L", (TILE * ss, TILE * ss), 0)
    d = ImageDraw.Draw(im)
    cx, cy, sc = TILE / 2, pw.get("center_y", TILE / 2), pw["scale"]

    def ell(x, y, rx, ry):
        d.ellipse([(cx + x * sc - rx * sc) * ss, (cy + y * sc - ry * sc) * ss,
                   (cx + x * sc + rx * sc) * ss, (cy + y * sc + ry * sc) * ss], fill=255)
    ell(0, 6, 13, 11)
    for x, y in ((-15, -9), (-5, -17), (5, -17), (15, -9)):
        ell(x, y, 5.5, 6.5)
    a = np.asarray(im, np.float32).reshape(TILE, ss, TILE, ss).mean((1, 3))[..., None] / 255
    if rgb is None:  # 투명 바탕에 발자국만 (길 가장자리 조각 위에 겹치는 층)
        out = np.zeros((TILE, TILE, 4), np.float32)
        out[..., :3] = pw["color"]
        out[..., 3:] = a * 255
        return np.clip(np.rint(out), 0, 255).astype(np.uint8)
    out = rgb.astype(np.float32) * (1 - a) + np.array(pw["color"], np.float32) * a
    return np.clip(np.rint(out), 0, 255).astype(np.uint8)


def furrows(rgb, fu):
    """갈아 둔 흙: 가로 고랑 (좌우로 이어지는 띠). 이음매 없게 TILE 주기."""
    ss = 4
    im = Image.new("L", (TILE * ss, TILE * ss), 0)
    d = ImageDraw.Draw(im)
    for y in fu["rows"]:
        d.rounded_rectangle([-10 * ss, (y - fu["height"] / 2) * ss, (TILE + 10) * ss, (y + fu["height"] / 2) * ss],
                            radius=fu["height"] / 2 * ss, fill=255)
    a = np.asarray(im, np.float32).reshape(TILE, ss, TILE, ss).mean((1, 3))[..., None] / 255
    out = rgb.astype(np.float32) * (1 - a) + np.array(fu["color"], np.float32) * a
    return np.clip(np.rint(out), 0, 255).astype(np.uint8)


# ---------- 전체 ----------

def build(out_dir, only_tiles=False):
    spec = load_spec()
    v, post = spec["village"], spec["post"]
    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(os.path.join(out_dir, "Edges"), exist_ok=True)
    made = {}

    def save(rel, arr):
        path = os.path.join(out_dir, rel + ".png")
        pp.save_png(arr, path)
        made[rel] = path

    tiles = v["tiles"]
    labels = {}
    for name, t in tiles.items():
        if name.startswith("_"):
            continue
        labels[name] = variant_labels(t)
    base_rgb = {}
    for name, t in tiles.items():
        if name.startswith("_"):
            continue
        if name == "grass":
            for sea, pal in t["seasons"].items():
                for suf, lab in labels[name]:
                    rgb = render_labels(lab, pal)
                    save("SPR_Tile_Grass" + sea + suf, opaque(rgb))
                    base_rgb.setdefault("Grass" + sea, rgb)
        elif "season_base" in t:  # 계절의 풀 위에 덧그리는 땅 (잡초): 그 계절 풀의 색 뒤에 제 색을 붙여 칠한다
            for sea, pal in tiles[t["season_base"]]["seasons"].items():
                for suf, lab in labels[name]:
                    save("SPR_Tile_" + t["name"] + "_" + sea + suf, opaque(render_labels(lab, pal + t["season_colors"][sea])))
                    if "lift" in t:  # 같은 무늬에서 바탕을 뺀 "풀만": 덮개가 걷힐 때 이것만 떠오른다 (바탕은 제자리에서 흙으로 바뀐다)
                        lf = t["lift"]
                        save("SPR_Tile_" + lf["name"] + "_" + sea + suf,
                             render_cutout(lab, pal + t["season_colors"][sea], lf["ground"]))
        else:
            for suf, lab in labels[name]:
                rgb = render_labels(lab, t["palette"])
                base_rgb.setdefault(t["name"], rgb)
                save("SPR_Tile_" + t["name"] + suf, opaque(rgb))
                for vname, var in t.get("variants", {}).items():
                    vr = render_labels(lab, var.get("palette", t["palette"]))
                    if "furrows" in var:
                        vr = furrows(vr, var["furrows"])
                    save("SPR_Tile_" + vname + suf, opaque(vr))
    pw = v["portal"]
    save("SPR_Tile_Portal", opaque(paw_overlay(base_rgb[pw["base"]], pw)))
    save("SPR_Tile_PortalPaw", paw_overlay(None, pw))

    for mat, e in v["edges"].items():
        if mat.startswith("_"):
            continue
        for m in blob_masks():
            save(f"Edges/SPR_Tile_{mat}Edge_{m:03d}", edge_piece(base_rgb[mat], m, e))

    rim = v["soil_rim"]   # 밭의 테두리: 계절마다 사각형 밭의 여덟 조각 (변 넷, 바깥 모서리 넷)
    for sea, pal in tiles["grass"]["seasons"].items():
        for m in rim["masks"]:
            save(f"Edges/SPR_Tile_{rim['name']}{sea}_{m:03d}", soil_rim_piece(np.array(pal[0], np.uint8), m, rim))

    props = v["props"]
    for name, pr in props.items():
        if name.startswith("_") or (only_tiles):
            continue
        item = v["items"][pr.get("src", name)]
        if "crop_top" in pr:  # 덤불: 원본 크기에서 자른 뒤 줄일 배율을 알 수 없어 외곽선은 원본 기준 그대로
            rgb, alpha = cut_prop(pr["src"], item, post, {"height": pr["size"]["height"] / pr["crop_top"]},
                                  v.get("outline_px"))
            ow = max(1, int(round(v.get("outline_px", 3.5) * alpha.shape[0] / (pr["size"]["height"] / pr["crop_top"]))))
            rgb, alpha = crop_top(rgb, alpha, pr["crop_top"], ow)
        else:
            rgb, alpha = cut_prop(pr.get("src", name), item, post, pr["size"], pr.get("outline_px", v.get("outline_px")))
        # margin: 그림 아래의 빈 줄. 서는 소품은 발바닥 줄(post.margin), 칸 한 장의 땅 장식(들꽃)은 칸 가운데에 오게 더 띄운다.
        arr, s = place(rgb, alpha, pr.get("canvas", [256, 256]), pr["size"], pr.get("margin", post["margin"]))
        if "seasons" in pr:
            for sea, sd in pr["seasons"].items():
                if sd and sd.get("hidden"):  # 그 계절에는 보이지 않는다 (빈 그림. 계절 바꾸기가 짝지을 타일은 있어야 한다)
                    im = np.zeros_like(arr)
                else:
                    im = season_tree(arr, sd, pr["foliage"]) if sd else arr
                save(f"{pr['name']}_{sea}", im)
        else:
            save(pr["name"], arr)

    f = v["fence"]
    for conn in range(16):
        save(fence_name(conn), fence_piece(conn, f))
    for sname, sg in v["sign"]["signs"].items():  # 판과 기둥은 같고 판 위의 그림만 다르다
        save(v["sign"]["name"] + sname, sign_piece(v["sign"], sg["icon"], sg.get("icon_unit"), sg.get("badge", True)))
    for bname, piece in v["sign"]["badge"].get("pieces", {}).items():  # 판 위에 따로 얹는 딱지 (살 수 있음·모자람)
        save(v["sign"]["badge"]["name"] + bname, badge_piece(v["sign"], piece))
    return made


# ---------- 검수 시트 ----------

FONT = None


def _font(size=14):
    return ImageFont.load_default(size=size)


def _label(im, text, xy, size=14):
    d = ImageDraw.Draw(im)
    x, y = xy
    d.rectangle([x, y, x + 8 * len(text) + 6, y + size + 4], fill=(255, 255, 255, 220))
    d.text((x + 3, y + 1), text, fill=(0, 0, 0, 255), font=_font(size))


def _open(p):
    return Image.open(p).convert("RGBA")


def sheet_all(made, out):
    keys = sorted(k for k in made if not k.startswith("Edges/"))
    cell = 220
    cols = 6
    rows = (len(keys) + cols - 1) // cols
    sh = Image.new("RGBA", (cols * cell, rows * (cell + 20)), (255, 255, 255, 255))
    for i, k in enumerate(keys):
        im = _open(made[k])
        bg = Image.new("RGBA", (cell, cell), (205, 225, 200, 255))
        im2 = im.copy()
        im2.thumbnail((cell - 8, cell - 8), Image.LANCZOS) if max(im.size) > cell - 8 else None
        if max(im.size) <= 110:
            im2 = im.resize((im.width * 2, im.height * 2), Image.NEAREST)
        bg.alpha_composite(im2, ((cell - im2.width) // 2, (cell - im2.height) // 2))
        x, y = (i % cols) * cell, (i // cols) * (cell + 20)
        sh.paste(bg, (x, y + 20))
        ImageDraw.Draw(sh).text((x + 3, y + 3), f"{k.replace('SPR_', '')} {im.width}x{im.height}",
                                fill=(0, 0, 0, 255), font=_font(12))
    sh.convert("RGB").save(out)


def sheet_seams(made, out):
    names = [k for k in made if k.startswith("SPR_Tile_") and "Edge" not in k and "_" not in k[9:]]
    scale = 2
    blk = TILE * 3 * scale
    cols = 4
    rows = (len(names) + cols - 1) // cols
    sh = Image.new("RGB", (cols * (blk + 10), rows * (blk + 30)), (255, 255, 255))
    for i, k in enumerate(sorted(names)):
        im = _open(made[k]).convert("RGB")
        big = Image.new("RGB", (TILE * 3, TILE * 3))
        for yy in range(3):
            for xx in range(3):
                big.paste(im, (xx * TILE, yy * TILE))
        big = big.resize((blk, blk), Image.NEAREST)
        x, y = (i % cols) * (blk + 10), (i // cols) * (blk + 30)
        sh.paste(big, (x, y + 24))
        ImageDraw.Draw(sh).text((x + 2, y + 4), k.replace("SPR_Tile_", "") + " 3x3 (x2)", fill=(0, 0, 0),
                                font=_font(14))
    sh.save(out)
    # 풀 변형을 섞어 6×6 으로 (변형끼리의 경계)
    for sea in ("Spring", "Winter"):
        gv = [_open(made[k]).convert("RGB") for k in sorted(made) if k.startswith("SPR_Tile_Grass" + sea)]
        mix = Image.new("RGB", (TILE * 6, TILE * 6))
        for yy in range(6):
            for xx in range(6):
                mix.paste(gv[grass_variant(xx, yy, len(gv))], (xx * TILE, yy * TILE))
        mix = mix.resize((TILE * 12, TILE * 12), Image.NEAREST)
        _label(mix, f"Grass{sea} variants A/B/C mixed 6x6 (x2)", (4, 4), 16)
        mix.save(out.replace(".png", f"_mix_{sea.lower()}.png"))


def village_grid(spec_rows):
    return [list(r) for r in spec_rows]


VILLAGE_ROWS = [
    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
    "TgggggggggTTTTTgggggggggTTTTTggggggggggT",
    "TgggggggggTTTTgggggggggggTTg*gggg*gggg*T",
    "Tgg*gHHHHgggTggggggggggggggTgggHHHHg*ggT",
    "TggggHqnHgFggggggwwwwwwg*gggFggHHvH*g*gT",
    "TgggFggpgggggggggwwwwwwgggg*gggggpggFggT",
    "Tggggggpgggggggg*wwwwwwggggggggggpggTggT",
    "TggggggpggggRgggggwwwwgggggRgggggpggg*gT",
    "Tggg*mgpggggggggTggggggggggggggggpgggggT",
    "TggggggpgggggggLggNggNggLggggggggpggRggT",
    "TggRgggpg*ggggggpppppppp*ggggggggpggg*gT",
    "Tpppppppppppppppppppppppppppppppppppppa1",
    "TggggggpggggggggppppppppggggggggRggggggT",
    "TgTggggpgggggggLggggggggLggggggggggggg*T",
    "TggggggpgFgggggggggggggggTgTTggggggFTggT",
    "TTTTgggpgggggggffffff*gggggTTTgggTgggg*T",
    "TTTTgggpgggggF*fssssfgFgggTTTTTgggTggggT",
    "TTTTgggpgggggggfssssfgggggTTTTTggggggFgT",
    "TTTTg**pggggggggggggggggggTTTTgggggTgggT",
    "TggTFggSggFgggg*gggggRgggggggggggggggggT",
    "TggggggggggggggggggggggggggggggggggggggT",
    "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
]
# 집(4×2) 덩어리의 왼쪽 위 칸 (x, 줄). 줄은 위에서 센다. VILLAGE_ROWS 의 H 와 맞아야 한다.
VILLAGE_HOUSES = [(5, 3), (31, 3)]
HOUSE_W, HOUSE_H = 4, 2
PATHLIKE = set("pSa1")
WALKABLE = set("gps*") | PATHLIKE
# 빈 풀밭을 채우는 소품 (S4h). 칸을 막고 키 큰 층에 서는 것과, 걸을 수 있고 고양이 아래에 깔리는 들꽃(*).
STANDING_PROPS = {"F": "SPR_FlowerBush_{season}", "R": "SPR_Rock", "L": "SPR_Lamp", "N": "SPR_Bench"}
GROUND_DECOR = "*"


def grass_variant(x, y, n):
    """칸마다 풀 변형 번호 (결정적 해시). S4b 빌더가 같은 식을 쓰면 합성과 같은 그림이 된다."""
    return ((x * 73856093) ^ (y * 19349663)) % 7 % n if n > 1 else 0


def compose_village(made, out, season="Spring", cats=(), festival=False, night=False):
    """지도(PlaceholderRegions.CreateVillageSpec 를 옮겨 적음)를 새 그림으로 실제 크기(100 px/칸)에 그린다.
    정렬: 땅 → 물 → 길 가장자리 → 키 큰 것(발 y 오름차순, 같은 순서 9 흉내)."""
    rows = VILLAGE_ROWS
    MH, MW = len(rows), len(rows[0])
    cv = Image.new("RGBA", (MW * TILE, MH * TILE + 120), (0, 0, 0, 255))
    for x in range(MW):  # 지도 위 한 줄 (위 가장자리 나무가 솟는 곳)
        cv.alpha_composite(_open(made["SPR_Tile_Grass" + season]), (x * TILE, 20))
    gv = [_open(made[k]) for k in sorted(made) if k.startswith("SPR_Tile_Grass" + season)]
    for y in range(MH):
        for x in range(MW):
            cv.alpha_composite(gv[grass_variant(x, y, len(gv))], (x * TILE, y * TILE + 120))

    def at(x, y):  # 지도 밖은 가장 가까운 안쪽 칸과 같다 (가장자리로 나가는 길이 둥글게 끝나지 않게)
        return rows[min(max(y, 0), MH - 1)][min(max(x, 0), MW - 1)]

    def mask_for(x, y, family):
        m = 0
        for bit, (dx, dy) in DIRS.items():
            if at(x + dx, y + dy) in family:
                m |= bit
        r = m
        for d, (a, b) in ((NE, (N, E)), (SE, (S, E)), (SW, (S, W)), (NW, (N, W))):
            if not (m & a and m & b):
                r &= ~d
        return r

    for y in range(MH):
        for x in range(MW):
            c = rows[y][x]
            px, py = x * TILE, y * TILE + 120
            if c == "s":
                cv.alpha_composite(_open(made["SPR_Tile_Soil"]), (px, py))
            elif c == "w":
                cv.alpha_composite(_open(made[f"Edges/SPR_Tile_WaterEdge_{mask_for(x, y, set('w')):03d}"]), (px, py))
            elif c in PATHLIKE:
                cv.alpha_composite(_open(made[f"Edges/SPR_Tile_PathEdge_{mask_for(x, y, PATHLIKE):03d}"]), (px, py))
                if c == "1":
                    cv.alpha_composite(_open(made["SPR_Tile_PortalPaw"]), (px, py))
            elif c == GROUND_DECOR:  # 게임의 표시 층(순서 2): 칸 한 장의 들꽃 타일
                cv.alpha_composite(_open(made[f"SPR_Tile_FlowerPatch_{season}"]), (px, py))
    # 키 큰 것: (발 y, x, 그림, 피벗 x, 피벗 y)
    tall = []
    tree = made[f"SPR_Tree_{season}"]
    for y in range(MH):
        for x in range(MW):
            c = rows[y][x]
            cx, cy = x * TILE + 50, y * TILE + 50 + 120
            if c == "T":  # 출입구 아래 두 칸과 걷는 칸 바로 아래의 나무는 덤불 (게임의 PaintedRegions 와 같은 뜻, S4c)
                low = "1" in (at(x, y - 1), at(x, y - 2)) or (y > 0 and at(x, y - 1) in WALKABLE)
                tall.append((cy, cx, made[f"SPR_Bush_{season}"] if low else tree))
            elif c == "f":
                conn = 0
                for b, (dx, dy) in ((N_BIT, (0, -1)), (E_BIT, (1, 0)), (S_BIT, (0, 1)), (W_BIT, (-1, 0))):
                    if at(x + dx, y + dy) == "f":
                        conn |= b
                tall.append((cy, cx, made[fence_name(conn)]))
            elif c in STANDING_PROPS:
                tall.append((cy, cx, made[STANDING_PROPS[c].format(season=season)]))
            elif c == "m":
                tall.append((cy, cx, made["SPR_ShopStall_Seeds"]))
            elif c == "q":
                tall.append((cy + 1, cx, made["SPR_QuestBoard_Default"]))
            elif c == "n":
                tall.append((cy + 1, cx, made["SPR_FurnitureStall_Default"]))
            elif c == "v":
                tall.append((cy + 1, cx, made["SPR_FestivalBooth_" + ("Open" if festival else "Closed")]))
    # 집: 4×2 덩어리의 아래 줄 가운데 = 발 (VILLAGE_HOUSES 의 덩어리마다).
    for x0, top in VILLAGE_HOUSES:
        assert all(rows[top + dy][x0 + dx] in "Hqnv" for dy in range(HOUSE_H) for dx in range(HOUSE_W)), (x0, top)
        bottom = top + HOUSE_H - 1
        tall.append((bottom * TILE + 50 + 120, x0 * TILE + HOUSE_W * TILE // 2, made["SPR_House_Pink"]))
    for (cx, cy, path) in cats:
        tall.append((cy, cx, path))
    tall.sort(key=lambda t: (t[0], t[1]))
    for fy, fx, path in tall:
        im = _open(path)
        cv.alpha_composite(im, (int(fx - im.width / 2), int(fy - (im.height - 4))))
    cv = cv.crop((0, 120 - 100, MW * TILE, MH * TILE + 120))
    if night:
        arr = np.asarray(cv).astype(np.float32)
        arr[..., :3] *= np.array([0.55, 0.6, 0.85])
        cv = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    return cv


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=GAME_OUT)
    ap.add_argument("--sheets", help="검수 시트를 둘 폴더")
    ap.add_argument("--only-tiles", action="store_true", help="땅·가장자리·울타리만 (소품 원본 없이 시험)")
    ap.add_argument("--cats", help="합성에 올릴 고양이 스프라이트 폴더 (Shared/com.catgames.cats/Runtime/Art)")
    a = ap.parse_args(argv)
    made = build(a.out, a.only_tiles)
    print(f"{len(made)} 장 → {a.out}")
    if a.sheets:
        os.makedirs(a.sheets, exist_ok=True)
        sheet_all(made, os.path.join(a.sheets, "all.png"))
        sheet_seams(made, os.path.join(a.sheets, "seams_3x3.png"))
        cats_dir = a.cats or os.path.join(os.path.dirname(GAME_OUT), "Cats")
        # (x, 줄) 은 VILLAGE_ROWS 의 칸 (줄은 위에서 센다): 큰길의 주인공, 집 앞의 모찌·까미, 광장의 나비, 아래쪽의 턱시도.
        spots = [((7, 12), ("Hero", "SPR_CatHero_CheeseTabby_Stand.png")),
                 ((8, 5), ("Mochi", "SPR_CatMochi_Stand.png")),
                 ((20, 10), ("Nabi", "SPR_CatNabi_Walk.png")),
                 ((34, 5), ("Kkami", "SPR_CatKkami_Stand.png")),
                 ((10, 18), ("Hero", "SPR_CatHero_Tuxedo_Walk.png"))]
        cats = [(x * TILE + 50, r * TILE + 50 + 120, os.path.join(cats_dir, *f)) for (x, r), f in spots]
        cats = [c for c in cats if os.path.exists(c[2])]
        comp = compose_village(made, None, "Spring", cats)
        comp.convert("RGB").save(os.path.join(a.sheets, "village_composite.png"))
        tiles = []
        for sea in ("Spring", "Summer", "Autumn", "Winter"):
            im = compose_village(made, None, sea, cats, festival=(sea == "Summer"))
            im = im.resize((im.width // 2, im.height // 2), Image.LANCZOS)
            _label(im, sea + (" (festival open)" if sea == "Summer" else ""), (6, 6), 16)
            tiles.append(im)
        w, h = tiles[0].size
        sh = Image.new("RGBA", (w * 2 + 10, h * 2 + 10), (255, 255, 255, 255))
        for i, im in enumerate(tiles):
            sh.alpha_composite(im, ((i % 2) * (w + 10), (i // 2) * (h + 10)))
        sh.convert("RGB").save(os.path.join(a.sheets, "seasons4.png"))
        night = compose_village(made, None, "Spring", cats, night=True)
        night.resize((night.width // 2, night.height // 2), Image.LANCZOS).convert("RGB").save(
            os.path.join(a.sheets, "village_night_approx.png"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
