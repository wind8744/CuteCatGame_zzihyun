"""App Store 스크린샷: 캡처 시험이 찍은 실제 게임 화면에 띠 문구를 얹는다. 게임 화면 안은 손대지 않는다.

쓰는 법 (저장소 루트에서. DIR 은 저장소 밖의 빈 폴더):
  CATMAKJA_STORE_DIR=DIR/raw CATGAME=CatMakja .claude/skills/run-tests/run.sh PlayMode "CatGames.CatMakja.Tests.PlayMode.StoreCaptureTests"
  python Art/Pipeline/makja/store_shots.py DIR/raw DIR/out
DIR/out/<언어>/<크기>/ 에 올릴 그림 다섯 장씩, DIR/out/review.png 에 두 언어를 나란히 붙인 검토용 한 장이 생긴다. 커밋하지 않는다.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

import art_kit as k

# 애플이 받는 크기 (2026-12). StoreCaptureTests 의 Sizes 와 같아야 한다.
SIZES = ["1320x2868", "1206x2622", "2064x2752"]
REVIEW_SIZES = ["1320x2868", "2064x2752"]

# 장면: (바탕색, 한국어 두 줄, 영어 두 줄). 줄마다 게임에 실제로 있는 것만 적는다.
SHOTS = {
    "1_shove": ("#ffd25e", ("뚫느냐, 막느냐", "혼자 달리고 둘이 막는 고양이 대회"), ("Bust Through. Or Block.", "One cat runs. Two cats block.")),
    "2_cucumber": ("#a9dcc0", ("턴이 바뀌면 막는다", "오이 앞에서는 누구나 공평하다"), ("Then You Defend", "All cats are equal before a cucumber")),
    "3_grit": ("#ffb59c", ("세 번은 안 당한다", "자꾸 막히면 근성이 터진다"), ("Grit Never Yields", "Stop a cat twice. Not three times.")),
    "4_lineup": ("#b6d8f2", ("소품은 딱 하나", "털실, 상자, 용수철, 오이, 청소기"), ("Pick One Item", "Yarn, box, spring, cucumber or vacuum")),
    "5_stickers": ("#d9c6f0", ("사고도 기록이다", "스티커 스물네 장 모으기"), ("Mishaps Count Too", "24 stickers to collect")),
}
SHOT_WIDTH = 0.80     # 화면 폭에서 게임 그림이 차지하는 몫
BOTTOM = 0.028
TITLE = 0.40          # 띠 높이에서 큰 줄이 차지하는 몫
NOTE = 0.17
MAX_TEXT = 0.92


def fitted(path, text, size, width):
    font = ImageFont.truetype(path, int(size))
    while font.getlength(text) > width:
        size *= 0.97
        font = ImageFont.truetype(path, int(size))
    return font


def compose(raw, color, lines, font_path):
    w, h = raw.size
    page = Image.new("RGB", (w, h), color)
    draw = ImageDraw.Draw(page)

    # 화풍의 먹선을 두른 둥근 액자
    sw = round(w * SHOT_WIDTH)
    sh = round(h * SHOT_WIDTH)
    x, y = (w - sw) // 2, h - round(h * BOTTOM) - sh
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
                raw = Image.open(os.path.join(raw_dir, f"{code}_{size}_{name}.png")).convert("RGB")
                page = compose(raw, shot[0], shot[index], font_path)
                assert f"{page.width}x{page.height}" == size and page.mode == "RGB", name
                page.save(os.path.join(folder, name + ".png"))
                pages[(code, size, name)] = page
    review(pages, os.path.join(out_dir, "review.png"))
    print(len(pages), "장:", out_dir)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
