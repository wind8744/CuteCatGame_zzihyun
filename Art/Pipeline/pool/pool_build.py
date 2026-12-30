"""고양이 당구의 그림을 만든다. 지금은 임시 단추 하나뿐이다.

  python pool_build.py

나오는 곳: Games/CatPool/Assets/_Project/Art/<묶음>/SPR_*.png 와 이 폴더의 PoolArt.json (들여오기 표).
pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도 같은 바이트.

표의 pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, ppu 는 픽셀 단위,
tiled 는 되풀이하는 조각이다 (아틀라스에 넣지 않는다). 화면 그림은 3 px 이 1 pt 다.
"""
import json
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "../../../Games/CatPool/Assets/_Project/Art")
SMOOTH = 4
INK = (0x26, 0x20, 0x24, 255)
PAPER = (0xFF, 0xF8, 0xE6, 255)


def button():
    size, radius, line = 144, 54, 8
    im = Image.new("RGBA", (size * SMOOTH, size * SMOOTH), INK[:3] + (0,))
    box = (0, 0, size * SMOOTH - 1, size * SMOOTH - 1)
    ImageDraw.Draw(im).rounded_rectangle(box, radius * SMOOTH, PAPER, INK, line * SMOOTH)
    return im.resize((size, size), Image.LANCZOS)


SPRITES = [
    {"name": "SPR_Button_Plain", "group": "UI", "pivot": [0.5, 0.5], "ppu": 100, "border": [60, 60, 60, 60], "draw": button},
]


def main():
    rows = []
    for sprite in SPRITES:
        row = dict(sprite)
        im = row.pop("draw")()
        row["size"] = list(im.size)
        folder = os.path.join(ART, row["group"])
        os.makedirs(folder, exist_ok=True)
        im.save(os.path.join(folder, row["name"] + ".png"), optimize=False, compress_level=9)
        rows.append(row)
    with open(os.path.join(HERE, "PoolArt.json"), "w", encoding="utf-8") as f:
        f.write('{\n  "sprites": [\n    ' + ",\n    ".join(json.dumps(r, ensure_ascii=False) for r in rows) + "\n  ]\n}\n")


if __name__ == "__main__":
    main()
