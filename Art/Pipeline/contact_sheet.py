"""PNG 여러 장을 이름표를 붙여 한 장에 모은다 (검토용)."""
import argparse
import os
import sys

from PIL import Image, ImageDraw, ImageFont


def _bg(size, kind, tile=16):
    if kind != "checker":
        c = tuple(int(kind.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4))
        return Image.new("RGBA", size, c + (255,))
    im = Image.new("RGBA", size, (255, 255, 255, 255))
    d = ImageDraw.Draw(im)
    for y in range(0, size[1], tile):
        for x in range(0, size[0], tile):
            if (x // tile + y // tile) % 2:
                d.rectangle((x, y, x + tile - 1, y + tile - 1), fill=(204, 204, 204, 255))
    return im


def make_sheet(paths, out, cols=4, cell=256, bg="checker", labels=None):
    font = ImageFont.load_default(size=13)
    label_h = 20
    rows = (len(paths) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * (cell + label_h)), (255, 255, 255, 255))
    d = ImageDraw.Draw(sheet)
    for i, path in enumerate(paths):
        im = Image.open(path).convert("RGBA")
        im.thumbnail((cell, cell), Image.LANCZOS)
        x, y = (i % cols) * cell, (i // cols) * (cell + label_h)
        tile = _bg((cell, cell), bg)
        tile.alpha_composite(im, ((cell - im.width) // 2, (cell - im.height) // 2))
        sheet.paste(tile, (x, y + label_h))
        text = labels[i] if labels else os.path.splitext(os.path.basename(path))[0]
        d.text((x + 4, y + 3), text, fill=(0, 0, 0, 255), font=font)
    sheet.convert("RGB").save(out)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("out")
    ap.add_argument("inputs", nargs="+")
    ap.add_argument("--cols", type=int, default=4)
    ap.add_argument("--cell", type=int, default=256)
    ap.add_argument("--bg", default="checker", help="checker 또는 #rrggbb")
    ap.add_argument("--labels", nargs="*", help="이름표 (없으면 파일 이름)")
    a = ap.parse_args(argv)
    make_sheet(a.inputs, a.out, a.cols, a.cell, a.bg, a.labels)
    print(a.out)


if __name__ == "__main__":
    sys.exit(main())
