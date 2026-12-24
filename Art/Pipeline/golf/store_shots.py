"""App Store 스크린샷: 캡처 시험이 찍은 실제 게임 화면에 띠 문구를 얹는다. 게임 화면 안은 손대지 않는다.

폰의 화면은 위에서부터 KEEP 만큼 잘라 보인다: 방과 당기는 손가락은 다 들어오고, 아래의 빈 자리만 빠진다. 규칙서, 방이 긴 마지막 장, iPad 는 화면을 통째로 보인다.

쓰는 법 (저장소 루트에서. DIR 은 저장소 밖의 빈 폴더. numpy, scipy, pillow 가 있는 파이썬: Art/Pipeline/README.md):
  CATGOLF_STORE_DIR=DIR/raw CATGAME=CatGolf .claude/skills/run-tests/run.sh PlayMode "CatGames.CatGolf.Tests.PlayMode.StoreCaptureTests"
  python Art/Pipeline/golf/store_shots.py DIR/raw DIR/out
DIR/out/<언어>/<크기>/ 에 올릴 그림 다섯 장씩, DIR/out/review.png 에 두 언어를 나란히 붙인 검토용 한 장이 생긴다. 커밋하지 않는다.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

from golf_kit import FREDOKA, INK, JUA

# 애플이 받는 크기 (2026-12-24 확인). PhoneScreen.StoreSizes 와 같아야 한다. 값은 화면을 위에서부터 보이는 몫이다.
KEEP = {"1320x2868": 0.86, "1206x2622": 0.86, "2064x2752": 1.0}
WHOLE = ("4_rulebook", "5_lawn")  # 아래까지 볼 것이 있어 폰에서도 통째로 보인다
REVIEW_SIZES = ("1320x2868", "2064x2752")

# 장면: (바탕색, 한국어 두 줄, 영어 두 줄). 첫 장이 이 게임이 다른 점을 말하고, 2·3·5 의 말은 그 홀의 조문(Rulebook.txt)이다.
SHOTS = {
    "1_pounce": ("#ffd25e", ("고양이는 선수입니다", "톡 치고, 쫓아가서, 한 번 덮친다"), ("The Cat Is the Golfer", "Tap it. Chase it. Pounce once.")),
    "2_water": ("#a5d8ee", ("물은 보기만 한다", "공은 예외로 한다"), ("Water Is for Looking At", "The ball may disagree")),
    "3_sun": ("#cdbcf2", ("볕이 들면 경기를 쉰다", "공에게는 알리지 않았다"), ("Play Stops in Sunbeams", "The ball has not been informed")),
    "4_rulebook": ("#ffc0a6", ("고양이의 규칙서", "홀마다 한 조씩, 서른여섯 조"), ("Rules, by Cats", "36 of them, one for every hole")),
    "5_lawn": ("#c4e2a4", ("네 마리가 모이면", "규칙서는 참고만 한다"), ("When Four Cats Gather", "the rulebook is advisory")),
}
SHOT_HEIGHT = 0.775   # 게임 그림의 높이 (그림 전체에 견준 몫). 띠의 높이가 장마다 같다
BOTTOM = 0.028
TITLE = 0.36          # 띠의 높이에서 큰 줄이 차지하는 몫
NOTE = 0.18
MAX_TEXT = 0.90


def fitted(path, text, size, width):
    font = ImageFont.truetype(path, int(size))
    while font.getlength(text) > width:
        size *= 0.97
        font = ImageFont.truetype(path, int(size))
    return font


def compose(raw, keep, color, lines, font_path):
    w, h = raw.size
    page = Image.new("RGB", (w, h), color)
    draw = ImageDraw.Draw(page)

    # 화풍의 먹선을 두른 둥근 액자
    raw = raw.crop((0, 0, w, round(h * keep)))
    sh = round(h * SHOT_HEIGHT)
    sw = round(raw.width * sh / raw.height)
    x, y = (w - sw) // 2, h - round(h * BOTTOM) - sh
    line, radius = round(w * 0.011), round(w * 0.055)
    draw.rounded_rectangle((x - line, y - line, x + sw + line, y + sh + line * 2), radius + line, fill=INK)
    mask = Image.new("L", (sw * 2, sh * 2), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, sw * 2 - 1, sh * 2 - 1), radius * 2, fill=255)
    page.paste(raw.resize((sw, sh), Image.LANCZOS), (x, y), mask.resize((sw, sh), Image.LANCZOS))

    band = y - line
    title = fitted(font_path, lines[0], band * TITLE, w * MAX_TEXT)
    note = fitted(font_path, lines[1], band * NOTE, w * MAX_TEXT)
    draw.text((w / 2, band * 0.41), lines[0], font=title, fill=INK, anchor="mm")
    draw.text((w / 2, band * 0.75), lines[1], font=note, fill=INK, anchor="mm")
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
    for code, font_path, index in (("ko", JUA, 1), ("en", FREDOKA, 2)):
        for size, keep in KEEP.items():
            folder = os.path.join(out_dir, code, size)
            os.makedirs(folder, exist_ok=True)
            for name, shot in SHOTS.items():
                raw = Image.open(os.path.join(raw_dir, f"{code}_{size}_{name}.png")).convert("RGB")
                page = compose(raw, 1.0 if name in WHOLE else keep, shot[0], shot[index], font_path)
                if f"{page.width}x{page.height}" != size:
                    raise SystemExit(f"{name}: 크기가 다르다 {page.size}")
                page.save(os.path.join(folder, name + ".png"))
                pages[(code, size, name)] = page
    review(pages, os.path.join(out_dir, "review.png"))
    print(len(pages), "장:", out_dir)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
