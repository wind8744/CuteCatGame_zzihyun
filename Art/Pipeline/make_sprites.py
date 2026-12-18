"""고양이 자세 원본(1024²)을 게임용 256² 스프라이트로 다듬는다. 고양이마다 배율 하나.

배율 = post.stand_height / (scale_fur 털의 stand 를 오려 자른 키). 그 고양이의 모든 털·자세에 같은 배율을 쓴다
(자세마다 맞춤 배율을 쓰면 걷기와 앉기의 크기가 달라진다). 캔버스에 넘치면 줄이고 경고한다.
자세의 `flip: true` 는 원본을 좌우로 뒤집는다 (walk 는 오른쪽 보기로 통일).
자세의 `scale_adjust` (털마다 fur_overrides 로도) 는 그 배율에 곱하는 보정이다. 자세마다 그림 속 머리와 몸의
비율이 달라 배율 하나로는 머리 크기가 어긋나는 장만 보정한다 (목표: 한 고양이 안에서 머리 너비 ±10%).

  python make_sprites.py Hero Mochi --raw ../Cats [--out DIR]   (--out 기본: 공통 패키지 com.catgames.cats 의 Runtime/Art)
출력 이름: <sprite.prefix>[_<털PascalCase>]_<자세PascalCase>.png"""
import argparse
import json
import os
import sys

import numpy as np
from scipy import ndimage

import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
# 고양이 자세 그림은 두 게임이 함께 쓰는 공통 패키지에 있다 (CatMakja M1 S2 에서 CatVillage 에서 옮김).
PACKAGE_OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Shared", "com.catgames.cats", "Runtime", "Art"))
DEFAULT_RAW = os.path.normpath(os.path.join(HERE, "..", "Cats"))


def pascal(s):
    return "".join(w.capitalize() for w in s.split("_"))


def load(path, p, flip, scale=None, recolor=None):
    """오리고(scale 이 있으면 외곽선을 두르고) 뒤집고 자른다. scale 은 원본 → 스프라이트 배율 (외곽선 굵기 계산용).
    recolor 가 있으면 털 색을 바꾼다 (주인공의 털 변형)."""
    rgb, alpha = pp.cutout(path, p)
    if p.get("drop_color"):  # 몸에 붙은 바닥 그림자·덜 지운 배경(모찌의 청록 그림자, 옅은 초록)을 색으로 지운다
        h, sat, val = _hsv(rgb)
        for dc in p["drop_color"]:
            m = (h >= dc["hue"][0]) & (h <= dc["hue"][1]) & (sat >= dc["min_sat"]) & (val >= dc["min_val"])
            m = ndimage.binary_dilation(m, iterations=2) & (alpha > 0) & (val >= dc["min_val"] * 0.8)
            lab, n = ndimage.label(m)  # 바깥(투명)에 닿은 덩어리만: 몸 안쪽의 같은 색은 남긴다
            touch = np.unique(lab[ndimage.binary_dilation(alpha <= 0.5, iterations=2) & m])
            alpha = np.where(np.isin(lab, touch[touch > 0]), 0.0, alpha)
        lab, n = ndimage.label(alpha > 0.5)
        if n > 1:  # 그림자를 지워 떨어져 나간 조각은 버린다
            sizes = np.bincount(lab.ravel())
            sizes[0] = 0
            alpha = np.where(np.isin(lab, np.nonzero(sizes >= sizes.max() * 0.1)[0]), alpha, 0.0)
    if recolor:
        rgb = recolor_fur(rgb, alpha, recolor)
    if p.get("dark_fur"):
        rgb = flatten_dark_fur(rgb, alpha, p["dark_fur"])
    if p.get("eye"):
        rgb = flat_eyes(rgb, alpha, p["eye"])
    if scale and p.get("cat_outline"):
        rgb, alpha = outline(rgb, alpha, p, scale)
    if flip:
        rgb, alpha = rgb[:, ::-1], alpha[:, ::-1]
    return pp.trim(np.ascontiguousarray(rgb), np.ascontiguousarray(alpha))


def _hsv(rgb):
    x = rgb / 255.0
    mx, mn = x.max(axis=2), x.min(axis=2)
    d = mx - mn
    h = np.zeros_like(mx)
    nz = d > 1e-6
    r, g, b = x[..., 0], x[..., 1], x[..., 2]
    i = nz & (mx == r)
    h[i] = ((g - b)[i] / d[i]) % 6
    i = nz & (mx == g) & (mx != r)
    h[i] = (b - r)[i] / d[i] + 2
    i = nz & (mx == b) & (mx != r) & (mx != g)
    h[i] = (r - g)[i] / d[i] + 4
    return h / 6.0, np.where(mx > 0, d / np.maximum(mx, 1e-6), 0), mx


def flat_eyes(rgb, alpha, e):
    """눈을 납작하게 (S3d): 눈 색(색상 범위) 덩어리마다 모멘트로 타원을 맞춰 한 가지 눈 색으로 칠하고, 가운데에
    검은 눈동자 타원(`pupil` 배)을 그린다. 그라데이션·반짝이는 점이 사라지고 모든 자세의 뜬 눈이 '검은 원 + 색 테'
    한 구조가 된다. 감은 눈은 눈 색 덩어리가 없어 그대로다. 4배 큰 원본에 그려 줄일 때 가장자리가 부드럽다."""
    h, sat, val = _hsv(rgb)
    h0, h1 = e["hue"]
    m = (h >= h0) & (h <= h1) & (sat >= e["min_sat"]) & (val >= e["min_val"]) & (alpha > 0.5)
    # 반짝이는 점·눈동자가 눈 색을 둘로 가르면 한 눈이 두 덩어리가 된다 → 닫기 연산으로 잇는다
    m = ndimage.binary_closing(m, structure=_disc(e.get("close", 10)))
    lab, n = ndimage.label(m)
    outside = ndimage.binary_dilation(alpha <= 0.5, iterations=3)
    rgb = rgb.copy()
    yy, xx = np.mgrid[0:rgb.shape[0], 0:rgb.shape[1]]
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        comp = ndimage.binary_fill_holes(lab[sl] == i)
        area = comp.sum()
        if not (e["min_area"] <= area <= e["max_area"]) or (outside[sl] & (lab[sl] == i)).any():
            continue  # 크기가 안 맞거나 바깥에 닿은 덩어리(덜 지운 배경)는 눈이 아니다
        ys, xs = np.nonzero(comp)
        ys, xs = ys + sl[0].start, xs + sl[1].start
        cy, cx = ys.mean(), xs.mean()
        cov = np.cov(np.stack([xs - cx, ys - cy]))
        w, v = np.linalg.eigh(cov)
        ax = 2.0 * np.sqrt(np.maximum(w, 1e-6))  # 고른 타원의 반지름 = 2·sqrt(고윳값)
        if area / (np.pi * ax[0] * ax[1]) < e.get("min_fill", 0.75):
            continue  # 둥글지 않은 덩어리(무늬 조각)는 눈이 아니다
        dx, dy = xx - cx, yy - cy
        u0 = (dx * v[0, 0] + dy * v[1, 0]) / ax[0]
        u1 = (dx * v[0, 1] + dy * v[1, 1]) / ax[1]
        r2 = u0 * u0 + u1 * u1
        rgb[(r2 <= 1.0) & (alpha > 0.5)] = e["color"]
        pr = e["pupil"]
        rgb[r2 <= pr * pr] = e.get("pupil_color", (24, 20, 20))
    return rgb


def flatten_dark_fur(rgb, alpha, d):
    """검은 털의 톤을 자세마다 같게 (S3d, 까미). 생성된 검은 털이 자세마다 회청·보라·순검정으로 달랐다.
    어둡고(밝기 <= max_val) 채도가 낮거나 아주 어두운 픽셀을 한 색으로 칠하되, 그 무리의 밝기 75 백분위보다
    어두운 픽셀(선)은 비율만큼 더 어둡게 남긴다."""
    h, sat, val = _hsv(rgb)
    m = (alpha > 0.5) & (val <= d["max_val"]) & ((sat <= d["max_sat"]) | (val <= 0.15))
    if not m.any():
        return rgb
    ref = max(np.percentile(val[m], 75), 1e-6)
    out = rgb.copy()
    out[m] = np.array(d["color"], float)[None, :] * np.clip(val[m] / ref, 0, 1)[:, None]
    return out


def _otsu(x):
    hist, edges = np.histogram(x, bins=64, range=(0.0, 1.0))
    c = (edges[:-1] + edges[1:]) / 2
    w0, m0 = np.cumsum(hist), np.cumsum(hist * c)
    tot, mt = w0[-1], m0[-1]
    w1 = tot - w0
    between = np.where((w0 > 0) & (w1 > 0), (mt * w0 / tot - m0) ** 2 / np.maximum(w0 * w1, 1), 0)
    return c[int(np.argmax(between))]


def recolor_fur(rgb, alpha, rc):
    """치즈 태비 그림의 털만 다른 털 색으로 (S3d). 털 = 주황·붉은 계열(색상 hue 범위, 초록 > 파랑, 채도·밝기 하한).
    흰 털(채도 낮음)·분홍(귀·코·볼·눈 테, 파랑 >= 초록)·검은 선은 그대로라 얼굴·몸·자세가 치즈 태비와 똑같다.
    털 픽셀을 채도로 두 무리로 나눠 (Otsu) 많은 쪽을 바탕(base), 적은 쪽을 줄무늬(stripe)로 칠한다. 두 무리의
    채도 차가 `split` 보다 작으면 모두 바탕이다. 선 쪽으로 어두워지는 가장자리는 밝기 비율을 지킨다."""
    h, sat, val = _hsv(rgb)
    h0, h1 = rc.get("hue", [0.03, 0.15])
    # 붉은 줄무늬·연어색 꼬리 (색상 0.96–0.03) 는 채도가 높을 때만 털로 본다 (옅은 볼 분홍은 남긴다)
    g_b = rgb[..., 1] - rgb[..., 2]
    red = ((h >= 0.96) | (h < h0)) & (sat >= rc.get("red_min_sat", 0.3)) & (g_b >= -8)
    fur = (alpha > 0.5) & ((((h >= h0) & (h <= h1)) & (g_b > 0)) | red) \
        & (sat >= rc.get("min_sat", 0.12)) & (val >= rc.get("min_val", 0.3))
    if not fur.any():
        return rgb
    # 줄무늬 가장자리의 옅은 붉은 점: 털에 붙어 있는 붉은 기 픽셀까지 몇 px 넓힌다 (귀 속 분홍은 채도가 낮아 안 든다)
    near = (alpha > 0.5) & (((h >= 0.93) | (h <= h1)) & (g_b >= -8)) & (sat >= rc.get("edge_min_sat", 0.26))
    fur = ndimage.binary_dilation(fur, iterations=rc.get("edge_grow", 3), mask=near | fur)
    # 부드러운 명암 경계에서 생기는 털/비털 얼룩: 작은 구멍은 메우고 작은 점은 지운다 (선·눈은 털이 아니라 남는다)
    sm = rc.get("smooth", 4)
    fur = ndimage.binary_opening(ndimage.binary_closing(fur, structure=_disc(sm)), structure=_disc(sm)) \
        & (val >= rc.get("min_val", 0.3) * 0.7)
    t = _otsu(sat[fur])
    hi = fur & (sat >= t)
    lo = fur & (sat < t)
    stripe = np.zeros_like(fur)
    if hi.any() and lo.any() and abs(sat[hi].mean() - sat[lo].mean()) >= rc.get("split", 0.12):
        stripe = lo if lo.sum() < hi.sum() else hi
    out = rgb.copy()
    for part, col in ((fur & ~stripe, rc["base"]), (stripe, rc["stripe"])):
        if part.any():
            ref = np.percentile(val[part], 75)
            k = np.clip(val[part] / max(ref, 1e-6), 0, 1)[:, None]
            out[part] = np.array(col, float)[None, :] * k
    return out


def _disc(r):
    r = max(1, int(round(r)))
    yy, xx = np.ogrid[-r:r + 1, -r:r + 1]
    return (xx * xx + yy * yy) <= r * r


def outline(rgb, alpha, p, scale):
    """고른 검은 외곽선 (S3d). 생성 그림의 선 굵기·색이 자세마다 달라 (가는 회갈색 ~ 굵은 검정), 오린 마스크에서
    선을 새로 그린다: 몸 가장자리의 안쪽 `inner` + 바깥 `outer` 게임 px 띠를 outline_color 로 칠한다. 안쪽 띠가
    원래 선을 덮는다. 수염처럼 가는 것은 몸(열기 연산으로 가는 것을 뺀 마스크)에 들지 않아 원래대로 남는다."""
    o = p["cat_outline"]
    m = alpha > 0.5
    body = ndimage.binary_opening(m, structure=_disc(o["thin"] / scale))
    grown = ndimage.binary_dilation(body, structure=_disc(o["outer"] / scale))
    inner = body & ~ndimage.binary_erosion(body, structure=_disc(o["inner"] / scale))
    rgb = rgb.copy()
    rgb[(grown & ~body) | inner] = p["outline_color"]
    alpha = np.maximum(alpha, ndimage.gaussian_filter(grown.astype(float), p["alpha_blur"]))
    return rgb, alpha


def cat_scale(spec, name, raw):
    cat, p = spec["cats"][name], dict(spec["post"], min_component_ratio=spec["post"]["sprite_min_component_ratio"])
    src = os.path.join(raw, name, f"{cat['sprite']['scale_fur']}_stand.png")
    _, alpha = load(src, p, cat["poses"]["stand"].get("flip", False))
    # 외곽선이 바깥으로 outer 게임 px 씩 자라므로 그만큼 빼고 재야 완성된 키가 stand_height 다.
    grow = 2 * p["cat_outline"]["outer"] if p.get("cat_outline") else 0
    return (p["stand_height"] - grow) / alpha.shape[0]


def sprite_name(cat, fur, pose):
    sp = cat["sprite"]
    mid = "_" + pascal(fur) if sp.get("use_fur_name") else ""
    return f"{sp['prefix']}{mid}_{pascal(pose)}"


def run(spec, name, raw, out):
    cat, p = spec["cats"][name], dict(spec["post"], min_component_ratio=spec["post"]["sprite_min_component_ratio"])
    p["eye"] = cat["sprite"].get("eye")
    p["dark_fur"] = cat["sprite"].get("dark_fur")
    p["drop_color"] = cat["sprite"].get("drop_color")
    scale = cat_scale(spec, name, raw)
    os.makedirs(out, exist_ok=True)
    for fur in cat["furs"]:
        if fur == "white" and name == "Hero":
            continue
        rc = cat["furs"][fur].get("recolor")
        for pose, pd in cat["poses"].items():
            src = os.path.join(raw, name, f"{rc['from'] if rc else fur}_{pose}.png")
            if not os.path.exists(src):
                continue
            fo = pd.get("fur_overrides", {}).get(rc["from"] if rc else fur, {})
            flip = fo.get("flip", pd.get("flip", False))
            s = scale * fo.get("scale_adjust", pd.get("scale_adjust", 1.0))  # 머리 크기를 stand 에 맞추는 자세별 보정
            rgb, alpha = load(src, p, flip, s, rc)
            h, w = alpha.shape
            fit = min((p["canvas"] - 2 * p["margin"]) / w, (p["canvas"] - 2 * p["margin"]) / h)
            dst = os.path.join(out, sprite_name(cat, fur, pose) + ".png")
            pp.save_png(pp.to_canvas(rgb, alpha, p, s), dst)
            warn = f"  ** 캔버스에 넘쳐 줄임 (맞춤 {fit:.4f})" if fit < s else ""
            print(f"{os.path.basename(dst)}  scale={s:.4f}  px={round(w*min(s, fit))}x{round(h*min(s, fit))}{warn}")
    return scale


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cats", nargs="+")
    ap.add_argument("--raw", default=DEFAULT_RAW)
    ap.add_argument("--out", default=PACKAGE_OUT, help="출력 폴더 (고양이마다 <out>/<이름>/ 하위). 기본은 공통 패키지의 Runtime/Art")
    a = ap.parse_args(argv)
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        spec = json.load(f)
    for name in a.cats:
        run(spec, name, a.raw, os.path.join(a.out, name))


if __name__ == "__main__":
    sys.exit(main())
