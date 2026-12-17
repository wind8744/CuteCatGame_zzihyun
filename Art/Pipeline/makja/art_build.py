"""냥막자 맵·소품·UI 그림을 만든다.

  python art_build.py                 전부 → Games/CatMakja/Assets/_Project/Art/<묶음>/SPR_*.png + MakjaArt.json
  python art_build.py Alley,Props     묶음 몇 개만
  python art_build.py --sheets DIR    묶음마다 검수 시트도 만든다

numpy, scipy, pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도 같은 바이트.
MakjaArt.json 이 들여오기 표다: pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, tiled 는 되풀이해 늘이는 조각
(SpriteRenderer 의 Draw Mode = Tiled, 메시는 Full Rect). 길목 벽의 피벗은 벽 두께의 앞면 (길목 y - 0.4 u) 이다.
담 밖 풍경(*Side_*)은 왼쪽 기준이고 오른쪽 변이 x = -3.5 u 다. 오른쪽은 좌우로 뒤집는다.
내 고양이의 받침(SPR_HeroBacking_*)은 art_backing.py 가 공통 패키지의 주인공 자세 그림에서 만든다.
검수 합성은 art_review.py, 로고와 앱 아이콘 시안은 art_logo.py, 영어 로고는 art_logo_en.py, 앱 아이콘과 실행 화면은 art_app.py (묶음 App).
"""
import argparse
import importlib
import json
import os

from PIL import Image

import art_app
from art_kit import ART, HERE, SPRITES, rgb

MODULES = ("art_alley", "art_props", "art_ui", "art_rooftop", "art_market", "art_living", "art_title", "art_flow", "art_backing")
BACK = {"Alley": "#aaa7b1", "Common": "#aaa7b1", "Rooftop": "#a3b8a8", "Market": "#a9b5ba", "Living": "#b7a798", "Props": "#aaa7b1", "Fx": "#8f95a3", "UI": "#8f95a3", "Logo": "#fff0da"}


def load():
    for m in MODULES:
        if os.path.exists(os.path.join(HERE, m + ".py")):
            importlib.import_module(m)


def sheet(group, images, out):
    """한 묶음을 실제 크기로 늘어놓은 검수 시트."""
    W, x, y, row, rows = 1500, 10, 10, 0, []
    for name, im in images:
        if x + im.width > W - 10:
            x, y, row = 10, y + row + 10, 0
        rows.append((im, x, y))
        x, row = x + im.width + 10, max(row, im.height)
    s = Image.new("RGB", (W, y + row + 10), rgb(BACK[group]))
    for im, px, py in rows:
        s.paste(im, (px, py), im)
    s.save(os.path.join(out, f"sheet_{group}.png"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("groups", nargs="?", default="")
    ap.add_argument("--only", default="")
    ap.add_argument("--sheets")
    o = ap.parse_args()
    load()
    want = [g for g in o.groups.split(",") if g]
    if not o.only and (not want or art_app.GROUP in want):
        art_app.build()
    by = {}
    for name, s in SPRITES.items():
        path = os.path.join(ART, s["group"], name + ".png")
        if (want and s["group"] not in want) or (o.only and o.only not in name):
            if os.path.exists(path):
                by.setdefault(s["group"], []).append((name, Image.open(path).convert("RGBA")))
            continue
        os.makedirs(os.path.dirname(path), exist_ok=True)
        im = s["fn"]().render()
        if max(im.size) > 2048:
            raise SystemExit(f"{name}: 2048 을 넘는다 {im.size}")
        im.save(path, optimize=False, compress_level=9)
        by.setdefault(s["group"], []).append((name, im))
    if o.sheets:
        for g, images in by.items():
            if not want or g in want:
                sheet(g, images, o.sheets)
    table = []
    for name, s in SPRITES.items():
        path = os.path.join(ART, s["group"], name + ".png")
        if not os.path.exists(path):
            continue
        w, h = Image.open(path).size
        row = {"name": name, "group": s["group"], "size": [w, h], "pivot": [round(v, 5) for v in s["pivot"]], "ppu": s["ppu"]}
        if s["border"]:
            row["border"] = list(s["border"])  # 왼, 아래, 오른, 위
        if s["tiled"]:
            row["tiled"] = True
        table.append(row)
    with open(os.path.join(ART, "MakjaArt.json"), "w", encoding="utf-8") as f:
        f.write("{\n  \"sprites\": [\n" + ",\n".join("    " + json.dumps(r, ensure_ascii=False) for r in table) + "\n  ]\n}\n")
    for g, images in by.items():
        print(g, len(images), f"{sum(i.width * i.height for _, i in images) / 2048 ** 2:.2f} x 2048^2")


if __name__ == "__main__":
    main()
