"""App Store 스크린샷: 캡처 시험이 찍은 실제 게임 화면에서 행동이 있는 곳을 크게 잘라 띠 문구를 얹는다. 게임 화면 안은 손대지 않는다.

캡처 시험은 그림마다 같은 이름의 .json 에 "꼭 보여야 하는 것"의 상자들을 남긴다 (화면의 0..1, 왼쪽 아래가 0: 고양이들, 오이). 카드와 스티커북은 상자 없이 화면을 통째로 보인다.
여기서는 그 상자들이 다 들어오는 가장 큰 배율(ZOOM 까지)로 자른다. 조작 단추와 위쪽 점수판의 줄이 반쯤 걸리지 않게 그 사이의 띠 안에서 먼저 자리를 찾는다.

쓰는 법 (저장소 루트에서. DIR 은 저장소 밖의 빈 폴더):
  CATMAKJA_STORE_DIR=DIR/raw CATGAME=CatMakja .claude/skills/run-tests/run.sh PlayMode "CatGames.CatMakja.Tests.PlayMode.StoreCaptureTests"
  python Art/Pipeline/makja/store_shots.py DIR/raw DIR/out
DIR/out/<언어>/<크기>/ 에 올릴 그림 다섯 장씩, DIR/out/review.png 에 두 언어를 나란히 붙인 검토용 한 장이 생긴다. 커밋하지 않는다.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

import art_kit as k

# 애플이 받는 크기 (2026-12). StoreCaptureTests 의 Sizes 와 같아야 한다.
SIZES = ["1320x2868", "1206x2622", "2064x2752"]
REVIEW_SIZES = ["1320x2868", "2064x2752"]

# 장면: (바탕색, 한국어 두 줄, 영어 두 줄). 줄마다 게임에 실제로 있는 것만 적는다. 첫 장이 전제를 말한다: 하나가 뚫고 둘이 막는다.
SHOTS = {
    "1_choke": ("#ffd25e", ("하나가 뚫고 둘이 막는다", "깃발 든 고양이 하나, 길목을 지키는 둘"), ("One Runs. Two Block.", "One cat with the flag. Two at the gate.")),
    "2_cucumber": ("#a9dcc0", ("턴이 바뀌면 막는다", "오이 앞에서는 누구나 공평하다"), ("Then You Defend", "All cats are equal before a cucumber")),
    "3_grit": ("#ffb59c", ("세 번은 안 당한다", "자꾸 막히면 근성이 터진다"), ("Grit Never Yields", "Stop a cat twice. Not three times.")),
    "4_lineup": ("#b6d8f2", ("소품은 딱 하나", "털실, 상자, 용수철, 오이, 청소기"), ("Pick One Item", "Yarn, box, spring, cucumber or vacuum")),
    "5_stickers": ("#d9c6f0", ("사고도 기록이다", "스티커 스물네 장 모으기"), ("Mishaps Count Too", "24 stickers to collect")),
}
ZOOM = 1.75           # 가장 크게 자를 때의 배율 (화면 폭 / 자른 폭)
FULL_WIDTH = 0.80     # 화면을 통째로 보일 때 게임 그림의 몫 (폭과 높이 모두)
SHOT_WIDTH = 0.90     # 잘라 보일 때 화면 폭에서 게임 그림이 차지하는 몫 (높이는 FULL_WIDTH 와 같아 띠의 높이가 장마다 같다)
BOTTOM = 0.028
TITLE = 0.40          # 띠 높이에서 큰 줄이 차지하는 몫
NOTE = 0.17
MAX_TEXT = 0.92
PAD = 0.06            # 상자들의 둘레에 두는 여유 (자른 크기에 견준 몫)
CLEAN = (0.25, 0.72)  # 화면의 이 높이 사이에는 조작 단추도 점수판도 자막의 띠도 없다 (아래에서 0..1)


def fitted(path, text, size, width):
    font = ImageFont.truetype(path, int(size))
    while font.getlength(text) > width:
        size *= 0.97
        font = ImageFont.truetype(path, int(size))
    return font


def clamp(value, low, high):
    return min(max(value, low), high)


def crop_box(size, boxes, aspect):
    """꼭 보여야 하는 상자들이 다 들어오는 가장 큰 배율의 자를 자리 (px, 왼쪽 위가 0). aspect 는 액자의 폭 / 높이다."""
    w, h = size
    x0, y0 = min(b[0] for b in boxes), min(b[1] for b in boxes)
    x1, y1 = max(b[2] for b in boxes), max(b[3] for b in boxes)

    # 자른 폭과 높이 (화면에 견준 몫): 상자들의 폭과 높이가 여유와 함께 다 들어와야 한다
    cw = clamp(max(x1 - x0, (y1 - y0) * h * aspect / w) / (1 - 2 * PAD), 1.0 / ZOOM, 1.0)
    ch = cw * w / aspect / h
    if ch > 1.0:
        cw, ch = cw / ch, 1.0
    cx = clamp((x0 + x1) / 2, cw / 2, 1 - cw / 2)

    # 조작 단추와 점수판이 반쯤 걸리지 않는 띠 안에서 자리를 찾되, 상자들이 잘리지 않는 쪽이 먼저다
    low, high = CLEAN
    cy = clamp((y0 + y1) / 2, low + ch / 2, high - ch / 2) if ch <= high - low else (low + high) / 2
    if ch * (1 - 2 * PAD) >= y1 - y0:
        cy = clamp(cy, y1 + PAD * ch - ch / 2, y0 - PAD * ch + ch / 2)
    cy = clamp(cy, ch / 2, 1 - ch / 2)
    left, top = round((cx - cw / 2) * w), round((1 - cy - ch / 2) * h)
    return left, top, left + round(cw * w), top + round(ch * h)


def compose(raw, boxes, color, lines, font_path):
    w, h = raw.size
    page = Image.new("RGB", (w, h), color)
    draw = ImageDraw.Draw(page)

    # 화풍의 먹선을 두른 둥근 액자. 상자가 없는 장면(카드, 스티커북)은 화면을 통째로 보인다.
    sw = round(w * (SHOT_WIDTH if boxes else FULL_WIDTH))
    sh = round(h * FULL_WIDTH)
    x, y = (w - sw) // 2, h - round(h * BOTTOM) - sh
    if boxes:
        raw = raw.crop(crop_box(raw.size, boxes, sw / sh))
    line, radius = round(w * 0.011), round(w * 0.055)
    draw.rounded_rectangle((x - line, y - line, x + sw + line, y + sh + line * 2), radius + line, fill=k.INK)
    mask = Image.new("L", (sw * 2, sh * 2), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, sw * 2 - 1, sh * 2 - 1), radius * 2, fill=255)
    page.paste(raw.resize((sw, sh), Image.LANCZOS), (x, y), mask.resize((sw, sh), Image.LANCZOS))

    band = y - line
    title = fitted(font_path, lines[0], band * TITLE, w * MAX_TEXT)
    note = fitted(font_path, lines[1], band * NOTE, w * MAX_TEXT)
    draw.text((w / 2, band * 0.40), lines[0], font=title, fill=k.INK, anchor="mm")
    draw.text((w / 2, band * 0.76), lines[1], font=note, fill=k.INK, anchor="mm")
    return page


def review(pages, path):
    """위가 한국어, 아래가 영어. 왼쪽이 iPhone, 오른쪽이 iPad."""
    height, gap = 900, 20
    rows = []
    for code in ("ko", "en"):
        row = [pages[(code, size, name)] for size in REVIEW_SIZES for name in SHOTS]
        rows.append([p.resize((round(p.width * height / p.height), height), Image.LANCZOS) for p in row])
    sheet = Image.new("RGB", (sum(p.width + gap for p in rows[0]) + gap, (height + gap) * 2 + gap), "#55525c")
    for r, row in enumerate(rows):
        x = gap
        for p in row:
            sheet.paste(p, (x, gap + r * (height + gap)))
            x += p.width + gap
    sheet.save(path)


def main(raw_dir, out_dir):
    pages = {}
    for code, font_path, index in (("ko", k.font_path(), 1), ("en", k.english_font_path(), 2)):
        for size in SIZES:
            folder = os.path.join(out_dir, code, size)
            os.makedirs(folder, exist_ok=True)
            for name, shot in SHOTS.items():
                stem = os.path.join(raw_dir, f"{code}_{size}_{name}")
                raw = Image.open(stem + ".png").convert("RGB")
                with open(stem + ".json", encoding="utf-8") as f:
                    boxes = json.load(f)["boxes"]
                page = compose(raw, boxes, shot[0], shot[index], font_path)
                assert f"{page.width}x{page.height}" == size and page.mode == "RGB", name
                page.save(os.path.join(folder, name + ".png"))
                pages[(code, size, name)] = page
    review(pages, os.path.join(out_dir, "review.png"))
    print(len(pages), "장:", out_dir)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
