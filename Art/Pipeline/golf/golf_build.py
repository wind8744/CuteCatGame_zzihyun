"""고양이 골프의 그림을 만든다.

  python golf_build.py                     전부
  python golf_build.py Holes,Play          묶음 몇 개만 (Holes, Course, Play, UI, Logo)
  python golf_build.py Holes --holes 2,7   홀 몇 개만

나오는 곳: Games/CatGolf/Assets/_Project/Art/<묶음>/SPR_*.png. 로고 시안은 고르기 전이라 이 폴더의 logo/ 에 둔다.
numpy, scipy, pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도 같은 바이트.

GolfArt.json 이 들여오기 표다. pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, ppu 는 픽셀 단위,
tiled 는 되풀이하는 조각 (Wrap Mode = Repeat, 메시는 Full Rect), note 는 쓰는 법이다.
홀 그림의 pivot 은 홀의 원점이라 스프라이트를 (0, 0) 에 두면 된다 (0 보다 작을 수 있다).
"""
import argparse
import json
import os

from PIL import Image

import golf_hud  # noqa: F401
import golf_logo
import golf_play  # noqa: F401
import hole_bake
import hole_text
from courses import COURSES
from golf_kit import ART, HERE, SPRITES, TABLE, draw

GROUPS = ("Holes", "Course", "Play", "UI", "Logo")


def save(im, path):
    if max(im.size) > 2048:
        raise SystemExit(f"{path}: 2048 을 넘는다 {im.size}")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path, optimize=False, compress_level=9)


def hole_numbers():
    return [n for c in COURSES.values() for n in c["holes"]]


def hole_name(n):
    return f"SPR_Hole_{n:02d}"


def table():
    rows = []
    for n in hole_numbers():
        path = os.path.join(ART, "Holes", hole_name(n) + ".png")
        if os.path.exists(path):
            f = hole_bake.Frame(hole_text.load(n))
            rows.append({"name": hole_name(n), "group": "Holes", "size": list(Image.open(path).size),
                         "pivot": [round(v, 6) for v in f.pivot], "ppu": hole_bake.U})
    for name, s in SPRITES.items():
        path = os.path.join(ART, s["group"], name + ".png")
        if not os.path.exists(path):
            continue
        row = {"name": name, "group": s["group"], "size": list(Image.open(path).size), "pivot": [round(v, 6) for v in s["pivot"]], "ppu": s["ppu"]}
        if s["border"]:
            row["border"] = [v * s["ppu"] // 100 for v in s["border"]]
        if s["tiled"]:
            row["tiled"] = True
        if s["note"]:
            row["note"] = s["note"]
        rows.append(row)
    with open(TABLE, "w", encoding="utf-8") as f:
        f.write("{\n  \"sprites\": [\n" + ",\n".join("    " + json.dumps(r, ensure_ascii=False) for r in rows) + "\n  ]\n}\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("groups", nargs="?", default="")
    ap.add_argument("--holes", default="")
    o = ap.parse_args()
    want = [g for g in o.groups.split(",") if g] or list(GROUPS)
    for g in want:
        if g not in GROUPS:
            raise SystemExit(f"묶음은 {', '.join(GROUPS)} 이다: {g}")
    if "Holes" in want:
        for n in [int(v) for v in o.holes.split(",") if v] or hole_numbers():
            im, _, _ = hole_bake.bake(hole_text.load(n))
            save(im, os.path.join(ART, "Holes", hole_name(n) + ".png"))
            print(hole_name(n), im.size, flush=True)
    for name, s in SPRITES.items():
        if s["group"] in want:
            save(draw(name), os.path.join(ART, s["group"], name + ".png"))
    if "Logo" in want:
        for name, im in golf_logo.build():
            save(im, os.path.join(HERE, "logo", name + ".png"))
    table()


if __name__ == "__main__":
    main()
