"""영어 로고 시안. 확정된 한국어 로고 B(art_logo.py)와 한 집안이다: 같은 먹선·크림 테·그림자, 뚫는 쪽은 하늘, 막는 쪽은 주황 벽돌, 사이의 별과 진지한 얼굴.

  python art_logo_en.py          시안 셋과 지금 이름의 로고 → logo/Logo_En_<이름>.png (투명)

이름은 게임의 Scripts/Editor/GameName.cs 한 곳에 있다. LOGOS 에 없는 이름이면 두 줄로 나눠 같은 모양으로 그린다 (plain).
글자는 영어 화면과 같은 Fredoka One 이다 (SIL OFL 1.1).
"""
import os
import re

from PIL import ImageFont

from art_alley import CREAM, MORTAR, bricks
from art_kit import HERE, ROOT, Art, english_font_path, star
from art_logo import HERO, head, stack
from art_props import GOLD

NAME_SOURCE = os.path.join(ROOT, "Games", "CatMakja", "Assets", "_Project", "Scripts", "Editor", "GameName.cs")

SKY = "#7cc6ec"
SKY_L = "#a9dcf4"
ORANGE = "#ffb27a"


def word(a, text, x, y, size, degs, gap=0.0):
    """낱말 하나를 글자마다 조금씩 기울여 왼쪽 x 부터 놓는다. 글자 면의 목록과 오른쪽 끝을 준다."""
    f = ImageFont.truetype(english_font_path(), 1000)
    out = []
    for i, ch in enumerate(text):
        w = f.getlength(ch) * size / 1000
        a.push(x + w / 2, y + (i % 2 * 2 - 1) * size * 0.018, degs[i % len(degs)])
        out.append(a.text(ch, 0, 0, size, english_font_path()))
        a.pop()
        x += w + gap
    return out, x - gap


def burst(a, x, y, r):
    """두 편 사이의 별."""
    for k, color in ((1.0, GOLD), (0.6, CREAM)):
        m = a.shape([(x + px * k, y + py * k) for px, py in star(0, 0, r, r * 0.553, 10, jitter=0.14, seed=4)], r=2)
        if k == 1.0:
            a.put(m, color, 9)
        else:
            a.flat(m, color)


def wall(a, masks, box, seed=5):
    """막는 쪽의 글자: 벽돌을 쌓는다."""
    for m in masks:
        a.flat(m, MORTAR)
    both = masks[0]
    for m in masks[1:]:
        both = both | m
    bricks(a, *box, seed, bw=50, rh=26, clip=both)


def none_shall_paws():
    """「None Shall Paws」: 엄숙한 포고문이 하늘, 한 방의 말장난이 벽돌 벽."""
    a = Art(1200, 620, seed=421, wob=0.8)
    none, x = word(a, "NONE", 74, 120, 156, (-6, 3, -3, 4), 3)
    shall, _ = word(a, "SHALL", x + 46, 124, 156, (-3, 4, -4, 3, -2), 3)
    paws, x = word(a, "PAWS", 118, 380, 330, (-5, 3, -3, 6), -6)
    stack(a, none + shall + paws)
    burst(a, 84, 262, 84)
    for m in none:
        a.flat(m, SKY)
    for m in shall:
        a.flat(m, SKY_L)
    # 낱말 하나에 색 하나다: 반씩 나누면 "PA WS" 로 읽힌다. 얼굴은 S 의 밖에 걸친다 (글자를 덮지 않는다).
    wall(a, paws, (90, 200, 1100, 600))
    head(a, x + 44, 300, 56, HERO, brow=0.8, deg=10, ol=9)
    return a


def dash_cat_bash_cat():
    """「Dash Cat Bash Cat」: 뚫냥과 막냥을 그대로 옮긴 두 줄."""
    a = Art(1300, 600, seed=422, wob=0.8)
    dash, x = word(a, "DASH", 66, 156, 218, (-7, 2, -4, 3), 0)
    cat, _ = word(a, "CAT", x + 46, 148, 206, (-4, 3, -3), 0)
    bash, x = word(a, "BASH", 120, 404, 218, (4, -3, 3, -2), 0)
    cat2, x = word(a, "CAT", x + 46, 410, 206, (5, -2, 6), 0)
    stack(a, dash + cat + bash + cat2)
    burst(a, 78, 288, 80)
    for m in dash:
        a.flat(m, SKY)
    for m in cat:
        a.flat(m, SKY_L)
    wall(a, bash, (90, 270, 800, 560))
    for m in cat2:
        a.flat(m, ORANGE)
    head(a, x + 14, 284, 54, HERO, brow=0.8, deg=10, ol=9)
    return a


def block_that_cat():
    """「Block That Cat!」: 관중석의 구호. 벽돌로 쌓은 BLOCK 을 하늘색 CAT 이 뚫고 나간다."""
    a = Art(1080, 620, seed=423, wob=0.8)
    block, _ = word(a, "BLOCK", 70, 146, 226, (-4, 3, -3, 4, -3), 0)
    that, _ = word(a, "THAT", 60, 350, 118, (-5, 3, -3, 4), 2)
    cat, x = word(a, "CAT!", 360, 412, 250, (-5, 3, -3, 8), 0)
    stack(a, block + that + cat)
    burst(a, 226, 494, 84)
    wall(a, block, (50, 10, 960, 300))
    for m in that:
        a.flat(m, ORANGE)
    for m in cat:
        a.flat(m, SKY)
    head(a, 890, 268, 58, HERO, brow=0.8, deg=10, ol=9)
    return a


def plain(name):
    """시안이 없는 이름: 낱말을 두 줄로 나눠 윗줄은 하늘, 아랫줄은 벽돌과 주황으로 그린다."""
    words = name.upper().split()
    if len(words) < 2:
        words = [name.upper()[: len(name) // 2], name.upper()[len(name) // 2:]]
    cut = max(1, len(words) // 2)
    f = ImageFont.truetype(english_font_path(), 1000)
    rows, size_of, y, width = (" ".join(words[:cut]), " ".join(words[cut:])), [], 0, 960
    for row in rows:
        size_of.append(min(300, width * 1000 / f.getlength(row)))
    a = Art(1200, int(sum(size_of) * 0.95) + 160, seed=424, wob=0.8)
    lines = []
    for row, size in zip(rows, size_of):
        y += size * 0.47 + 40
        x, masks = 120 + (width - f.getlength(row) * size / 1000) / 2, []
        for text in row.split():
            m, x = word(a, text, x, y, size, (-5, 3, -3, 5))
            masks.append(m)
            x += size * 0.24
        lines.append(masks)
        y += size * 0.47
    stack(a, [m for line in lines for masks in line for m in masks])
    middle = size_of[0] * 0.94 + 46
    burst(a, 90, middle, 78)
    for i, masks in enumerate(lines[0]):
        for m in masks:
            a.flat(m, SKY if i % 2 == 0 else SKY_L)
    if len(lines[1]) > 1:
        wall(a, [m for masks in lines[1][:-1] for m in masks], (60, int(middle), 1140, a.h))
        for m in lines[1][-1]:
            a.flat(m, ORANGE)
    else:
        wall(a, lines[1][0], (60, int(middle), 1140, a.h))
    head(a, 1110, middle, 54, HERO, brow=0.8, deg=10, ol=9)
    return a


LOGOS = {"None Shall Paws": none_shall_paws, "Dash Cat Bash Cat": dash_cat_bash_cat, "Block That Cat!": block_that_cat}


def current_name():
    """게임의 영어 이름 (GameName.cs 의 English)."""
    with open(NAME_SOURCE, encoding="utf-8") as f:
        found = re.search(r'const string English = "([^"]+)"', f.read())
    if not found:
        raise SystemExit("영어 이름을 찾지 못했다: " + NAME_SOURCE)
    return found.group(1)


def file_of(name):
    """그 이름의 로고 파일 이름. 글자와 숫자만 남긴다."""
    return "Logo_En_" + "".join(c for c in name if c.isalnum()) + ".png"


def draw(name):
    """그 이름의 로고 (두 배 크기, 투명, 빈 가장자리를 자른 것)."""
    im = (LOGOS[name]() if name in LOGOS else plain(name)).render(2)
    return im.crop(im.getchannel("A").getbbox())


def main():
    for name in dict.fromkeys([*LOGOS, current_name()]):
        draw(name).save(os.path.join(HERE, "logo", file_of(name)))


if __name__ == "__main__":
    main()
