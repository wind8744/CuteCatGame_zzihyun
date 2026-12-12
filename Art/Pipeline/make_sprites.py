"""고양이 자세 원본(1024²)을 게임용 256² 스프라이트로 다듬는다. 고양이마다 배율 하나.

배율 = post.stand_height / (scale_fur 털의 stand 를 오려 자른 키). 그 고양이의 모든 털·자세에 같은 배율을 쓴다
(자세마다 맞춤 배율을 쓰면 걷기와 앉기의 크기가 달라진다). 캔버스에 넘치면 줄이고 경고한다.
자세의 `flip: true` 는 원본을 좌우로 뒤집는다 (walk 는 오른쪽 보기로 통일).
자세의 `scale_adjust` (털마다 fur_overrides 로도) 는 그 배율에 곱하는 보정이다. 자세마다 그림 속 머리와 몸의
비율이 달라 배율 하나로는 머리 크기가 어긋나는 장만 보정한다 (목표: 한 고양이 안에서 머리 너비 ±10%).

  python make_sprites.py Hero Mochi --raw ../Cats --out DIR
출력 이름: <sprite.prefix>[_<털PascalCase>]_<자세PascalCase>.png"""
import argparse
import json
import os
import sys

import numpy as np

import postprocess as pp

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_RAW = os.path.normpath(os.path.join(HERE, "..", "Cats"))


def pascal(s):
    return "".join(w.capitalize() for w in s.split("_"))


def load(path, p, flip):
    rgb, alpha = pp.cutout(path, p)
    if flip:
        rgb, alpha = rgb[:, ::-1], alpha[:, ::-1]
    return pp.trim(np.ascontiguousarray(rgb), np.ascontiguousarray(alpha))


def cat_scale(spec, name, raw):
    cat, p = spec["cats"][name], dict(spec["post"], min_component_ratio=spec["post"]["sprite_min_component_ratio"])
    src = os.path.join(raw, name, f"{cat['sprite']['scale_fur']}_stand.png")
    _, alpha = load(src, p, cat["poses"]["stand"].get("flip", False))
    return p["stand_height"] / alpha.shape[0]


def sprite_name(cat, fur, pose):
    sp = cat["sprite"]
    mid = "_" + pascal(fur) if sp.get("use_fur_name") else ""
    return f"{sp['prefix']}{mid}_{pascal(pose)}"


def run(spec, name, raw, out):
    cat, p = spec["cats"][name], dict(spec["post"], min_component_ratio=spec["post"]["sprite_min_component_ratio"])
    scale = cat_scale(spec, name, raw)
    os.makedirs(out, exist_ok=True)
    for fur in cat["furs"]:
        if fur == "white" and name == "Hero":
            continue
        for pose, pd in cat["poses"].items():
            src = os.path.join(raw, name, f"{fur}_{pose}.png")
            if not os.path.exists(src):
                continue
            fo = pd.get("fur_overrides", {}).get(fur, {})
            flip = fo.get("flip", pd.get("flip", False))
            s = scale * fo.get("scale_adjust", pd.get("scale_adjust", 1.0))  # 머리 크기를 stand 에 맞추는 자세별 보정
            rgb, alpha = load(src, p, flip)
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
    ap.add_argument("--out", required=True, help="출력 폴더 (고양이마다 <out>/<이름>/ 하위)")
    a = ap.parse_args(argv)
    with open(os.path.join(HERE, "spec.json"), encoding="utf-8") as f:
        spec = json.load(f)
    for name in a.cats:
        run(spec, name, a.raw, os.path.join(a.out, name))


if __name__ == "__main__":
    sys.exit(main())
