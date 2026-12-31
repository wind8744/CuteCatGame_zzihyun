"""App Store 스크린샷: 캡처 시험이 찍은 실제 게임 화면 위에 칠판 한 줄을 얹는다. 게임 화면 안은 손대지 않고 자르지도 않는다.

쓰는 법 (저장소 루트에서. DIR 은 저장소 밖의 빈 폴더. pillow, numpy, scipy 가 있는 파이썬: Art/Pipeline/README.md):
  CATPOOL_STORE_DIR=DIR/raw CATGAME=CatPool .claude/skills/run-tests/run.sh PlayMode "CatGames.CatPool.Tests.PlayMode.StoreCaptureTests"
  python Art/Pipeline/pool/store_shots.py DIR/raw DIR/out
DIR/out/<언어>/<크기>/ 에 올릴 그림 다섯 장씩, DIR/out/review.png 에 두 언어를 나란히 붙인 검토용 한 장이 생긴다.
KEPT 크기의 열 장은 Docs/CatPool/store/screenshots/<언어>/ 에도 놓는다 (Git LFS). 나머지 크기는 커밋하지 않는다.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

from pool_kit import BOARD, CHALK, FREDOKA, INK, JUA, ROOT, WOOD

# 애플이 받는 크기 (2027-01-01 확인). PhoneScreen.StoreSizes 와 같아야 한다
SIZES = ("1320x2868", "1206x2622", "2064x2752")
KEPT = "1320x2868"
REVIEW_SIZES = ("1320x2868", "2064x2752")
KEPT_FOLDER = os.path.join(ROOT, "Docs", "CatPool", "store", "screenshots")

# 장면: (한국어, 영어). 본 것만 한 줄로 적는다 (허브 §11). 첫 장이 이 게임이 다른 점을 말한다.
SHOTS = {
    "1_paw": ("멈추면, 고양이가 떨어뜨린다.", "Stop near a cat and it drops."),
    "2_seat": ("어디에 앉을지가 다음 계획이다.", "Where you sit is your next plan."),
    "3_blocked": ("까미가 제일 쉬운 구멍을 막았다.", "Kkami took the best hole."),
    "4_oneshot": ("공이 둘, 샷은 하나.", "Two balls, one shot."),
    "5_clock": ("한 판 이기면 한 시간이 간다.", "Win a game and an hour goes by."),
}
WALL = "#e8d9c3"
SHOT_HEIGHT = 0.835  # 게임 그림의 높이 (그림 전체에 견준 몫). 띠의 높이가 장마다 같다
BOTTOM = 0.022
BOARD_WIDTH = 0.90
BOARD_HEIGHT = 0.62  # 띠의 높이에서 칠판이 차지하는 몫
MAX_TEXT = 0.88      # 칠판의 폭에서 글이 차지할 수 있는 몫


def compose(raw, line, font_path, size):
    w, h = raw.size
    page = Image.new("RGB", (w, h), WALL)
    draw = ImageDraw.Draw(page)

    # 먹선을 두른 둥근 액자
    sh = round(h * SHOT_HEIGHT)
    sw = round(w * sh / h)
    x, y = (w - sw) // 2, h - round(h * BOTTOM) - sh
    edge, radius = round(w * 0.009), round(w * 0.05)
    draw.rounded_rectangle((x - edge, y - edge, x + sw + edge, y + sh + edge), radius + edge, fill=INK)
    mask = Image.new("L", (sw * 2, sh * 2), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, sw * 2 - 1, sh * 2 - 1), radius * 2, fill=255)
    page.paste(raw.resize((sw, sh), Image.LANCZOS), (x, y), mask.resize((sw, sh), Image.LANCZOS))

    # 나무 테를 두른 칠판과 분필 글씨 한 줄
    band = y - edge
    bw, bh = round(w * BOARD_WIDTH), round(band * BOARD_HEIGHT)
    bx, by = (w - bw) // 2, (band - bh) // 2
    frame, corner = round(w * 0.014), round(w * 0.022)
    draw.rounded_rectangle((bx - edge, by - edge, bx + bw + edge, by + bh + edge), corner + edge, fill=INK)
    draw.rounded_rectangle((bx, by, bx + bw, by + bh), corner, fill=WOOD)
    draw.rounded_rectangle((bx + frame, by + frame, bx + bw - frame, by + bh - frame), corner // 2, fill=BOARD)
    draw.text((w / 2, by + bh / 2), line, font=ImageFont.truetype(font_path, size), fill=CHALK, anchor="mm")
    return page


def text_size(lines, font_path, w, h):
    """다섯 장의 글씨가 같은 크기가 되게, 가장 긴 줄이 들어가는 크기."""
    band = h * (1 - SHOT_HEIGHT - BOTTOM)
    size = round(band * BOARD_HEIGHT * 0.42)
    longest = max(ImageFont.truetype(font_path, 1000).getlength(line) for line in lines) / 1000
    return min(size, int(w * BOARD_WIDTH * MAX_TEXT / longest))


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
    for code, font_path, index in (("ko", JUA, 0), ("en", FREDOKA, 1)):
        for size in SIZES:
            w, h = map(int, size.split("x"))
            letters = text_size([line[index] for line in SHOTS.values()], font_path, w, h)
            for name, line in SHOTS.items():
                raw = Image.open(os.path.join(raw_dir, f"{code}_{size}_{name}.png")).convert("RGB")
                if raw.size != (w, h):
                    raise SystemExit(f"{name}: 크기가 다르다 {raw.size}")
                page = pages[(code, size, name)] = compose(raw, line[index], font_path, letters)
                folders = [os.path.join(out_dir, code, size)] + ([os.path.join(KEPT_FOLDER, code)] if size == KEPT else [])
                for folder in folders:
                    os.makedirs(folder, exist_ok=True)
                    page.save(os.path.join(folder, name + ".png"), optimize=True)
    review(pages, os.path.join(out_dir, "review.png"))
    print(len(pages), "장:", out_dir)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
