"""후처리: 배경 오리기 → (소품) 외곽선 → 여백 자르기 → 256² 캔버스에 발바닥 중앙 맞춤.

같은 입력이면 같은 바이트가 나온다 (PNG 에 시각·메타데이터를 넣지 않는다).
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))


def load_post_params(overrides=None):
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        p = dict(json.load(f)["post"])
    p.update({k: v for k, v in (overrides or {}).items() if v is not None})
    return p


def _rgb(path):
    return np.asarray(Image.open(path).convert("RGB")).astype(int)


def _border(a):
    return np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]])


def silhouette(path, color_distance=40, erode_iterations=5, min_component_ratio=None):
    """ControlNet 용 외곽선 그림. 배경을 가장자리에서 번지게 지우고 구멍을 메운 뒤 테두리만 남긴다.
    min_component_ratio 가 있으면 가장 큰 덩어리의 그 비율보다 작은 조각(초안의 바닥 그림자)을 뺀다."""
    a = _rgb(path)
    bg = np.median(_border(a), axis=0)
    near = np.abs(a - bg).sum(axis=2) < color_distance
    lab, _ = ndimage.label(near)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    m = ndimage.binary_fill_holes(~np.isin(lab, list(border)))
    if min_component_ratio:
        cl, n = ndimage.label(m)
        if n > 1:
            sizes = np.bincount(cl.ravel())
            sizes[0] = 0
            m = np.isin(cl, np.nonzero(sizes >= sizes.max() * min_component_ratio)[0])
    edge = m & ~ndimage.binary_erosion(m, iterations=erode_iterations)
    return Image.fromarray((edge * 255).astype(np.uint8)).convert("RGB")


def face_mask(size, ellipse, blur):
    """표정 인페인트용 마스크 (타원 + 가우시안 블러). RGB 로 돌려준다 (LoadImageMask red 채널).
    ellipse 는 (x0,y0,x1,y1) 하나 또는 그 목록이다."""
    im = Image.new("L", (size, size), 0)
    ellipses = [ellipse] if isinstance(ellipse[0], (int, float)) else ellipse
    for e in ellipses:
        ImageDraw.Draw(im).ellipse(tuple(e), fill=255)
    return im.filter(ImageFilter.GaussianBlur(blur)).convert("RGB")


def subject_mask(a, color_distance=40, enclosed_min_area=2500, enclosed_color_distance=None):
    """배경 색이 아닌 곳 = True.

    가장자리와 이어진 배경 색 영역은 지운다. enclosed_min_area 가 있으면 가장자리와 안 이어졌어도
    넓이가 그 이상인 배경 색 영역(꼬리와 몸 사이 틈)도 지운다. 작은 영역(눈의 흰 점)은 남는다.
    enclosed_color_distance 가 있으면 그 영역의 평균 색이 배경 색에서 이만큼 안쪽일 때만 지운다
    (배경과 비슷한 흰 털의 안쪽이 구멍으로 지워지는 것을 막는다).
    None 이면 옛 방식(구멍을 전부 메운다)이다."""
    bg = np.median(_border(a), axis=0)
    near = np.abs(a - bg).sum(axis=2) < color_distance
    lab, n = ndimage.label(near)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    if enclosed_min_area is None:
        return ndimage.binary_fill_holes(~np.isin(lab, list(border)))
    remove = np.zeros(n + 1, bool)
    remove[list(border)] = True
    big = np.bincount(lab.ravel(), minlength=n + 1) >= enclosed_min_area
    if enclosed_color_distance is not None and big[1:].any():
        idx = np.arange(1, n + 1)
        means = np.stack([ndimage.mean(a[..., c], lab, idx) for c in range(3)], axis=1)
        far = np.zeros(n + 1, bool)
        far[1:] = np.abs(means - bg).sum(axis=1) >= enclosed_color_distance
        big &= ~far
    remove |= big
    remove[0] = False
    return ~remove[lab]


def cutout(path, p, outline_width=0):
    """RGBA float 배열 (rgb 0..255, alpha 0..1) 과 같은 크기. 소품은 outline_width px 외곽선을 둘러 준다."""
    a = _rgb(path)
    mask = subject_mask(a, p["color_distance"], p["enclosed_min_area"], p.get("enclosed_color_distance"))
    if p["edge_shrink"]:
        mask = ndimage.binary_erosion(mask, iterations=p["edge_shrink"])
    ratio = p.get("min_component_ratio")
    if ratio:  # 가장 큰 덩어리의 ratio 보다 작은 조각(떠다니는 선, 바닥 그림자 조각)을 지운다
        lab, n = ndimage.label(mask)
        if n > 1:
            sizes = np.bincount(lab.ravel())
            sizes[0] = 0
            mask = np.isin(lab, np.nonzero(sizes >= sizes.max() * ratio)[0])
    rgb = a.astype(float)
    if outline_width:
        yy, xx = np.ogrid[-outline_width:outline_width + 1, -outline_width:outline_width + 1]
        disc = (xx * xx + yy * yy) <= outline_width * outline_width
        grown = ndimage.binary_dilation(mask, structure=disc)
        rgb[grown & ~mask] = p["outline_color"]
        mask = grown
    alpha = ndimage.gaussian_filter(mask.astype(float), p["alpha_blur"])
    return rgb, alpha


def trim(rgb, alpha, threshold=0.02):
    ys, xs = np.nonzero(alpha > threshold)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    return rgb[y0:y1, x0:x1], alpha[y0:y1, x0:x1]


def _resize_f(arr, size):
    return np.asarray(Image.fromarray(arr.astype(np.float32), "F").resize(size, Image.LANCZOS))


def to_canvas(rgb, alpha, p, scale=None):
    """미리 곱한 알파로 Lanczos 축소해 색 번짐을 막고, 캔버스 아래 중앙(발바닥)에 놓는다."""
    c, m = p["canvas"], p["margin"]
    h, w = alpha.shape
    fit = min((c - 2 * m) / w, (c - 2 * m) / h)
    s = fit if scale is None else min(scale, fit)
    nw, nh = max(1, round(w * s)), max(1, round(h * s))
    pre = [_resize_f(rgb[..., i] * alpha, (nw, nh)) for i in range(3)]
    al = np.clip(_resize_f(alpha, (nw, nh)), 0.0, 1.0)
    y0 = c - m - nh
    if p["pivot"] == "feet":
        rows = max(1, int(round(nh * p["feet_rows"])))
        weights = al[-rows:].sum(axis=0)
        cx = (weights * np.arange(nw)).sum() / max(weights.sum(), 1e-6)
        x0 = int(round(c / 2 - cx))
    else:
        x0 = (c - nw) // 2
    x0 = min(max(x0, m), c - m - nw)
    out = np.zeros((c, c, 4), np.float32)
    safe = np.maximum(al, 1e-6)
    for i in range(3):
        out[y0:y0 + nh, x0:x0 + nw, i] = np.where(al > 1e-3, pre[i] / safe, 0.0)
    out[y0:y0 + nh, x0:x0 + nw, 3] = al * 255.0
    out[..., :3] = np.clip(out[..., :3], 0, 255)
    return np.rint(out).astype(np.uint8)


def save_png(arr, path):
    """시각·텍스트 청크 없이 고정 압축으로 쓴다."""
    Image.fromarray(arr, "RGBA").save(path, format="PNG", optimize=False, compress_level=9)


def process(src, dst, p, outline_width=0, scale=None):
    rgb, alpha = cutout(src, p, outline_width)
    rgb, alpha = trim(rgb, alpha)
    save_png(to_canvas(rgb, alpha, p, scale), dst)


def main(argv=None):
    ap = argparse.ArgumentParser(description="배경을 오리고 256² 스프라이트로 만든다.")
    ap.add_argument("inputs", nargs="+", help="생성 원본 PNG")
    ap.add_argument("--out", required=True, help="출력 폴더")
    ap.add_argument("--outline", type=int, default=0, metavar="PX", help="1024 기준 외곽선 두께. 소품용 (0 이면 안 함)")
    ap.add_argument("--scale", type=float, help="원본 대비 배율 (캔버스에 넘치면 맞춤으로 줄인다). 없으면 맞춤")
    ap.add_argument("--legacy-holes", action="store_true", help="옛 방식(구멍 메우기). 비교용, 배경과 비슷한 칠이 많은 소품용")
    ap.add_argument("--prop", help="spec.json 의 소품 이름. 외곽선과 구멍 메우기 설정을 거기서 읽는다")
    ap.add_argument("--canvas", type=int)
    ap.add_argument("--pivot", choices=["feet", "center"])
    a = ap.parse_args(argv)
    p = load_post_params({"canvas": a.canvas, "pivot": a.pivot})
    outline = a.outline
    if a.prop:
        item = json.load(open(os.path.join(HERE, "spec.json"), encoding="utf-8"))["props"]["items"][a.prop]
        outline = outline or (item.get("outline_width", 12) if item.get("outline") else 0)
        a.legacy_holes = a.legacy_holes or item.get("keep_enclosed", False)
    if a.legacy_holes:
        p["enclosed_min_area"] = None
    os.makedirs(a.out, exist_ok=True)
    for src in a.inputs:
        dst = os.path.join(a.out, os.path.splitext(os.path.basename(src))[0] + ".png")
        process(src, dst, p, outline, a.scale)
        print(dst)


if __name__ == "__main__":
    sys.exit(main())
