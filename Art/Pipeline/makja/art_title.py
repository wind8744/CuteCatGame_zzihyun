"""타이틀의 로고 둘. 확정된 한국어 로고 B(logo/, art_logo.py 가 그린 것)의 빈 가장자리를 잘라 게임에 쓰는 크기로 줄인다. 영어는 GameName.cs 의 이름으로 바로 그린다."""
import os

from PIL import Image

from art_kit import HERE, sprite
from art_logo_en import current_name, draw

WIDTH = 1100  # 가장 큰 화면(iPad)에서 보이는 폭과 같다


class _Picture:
    """이미 있는 그림을 Art 처럼 내놓는다."""

    def __init__(self, load):
        self._load = load

    def render(self):
        im = self._load().convert("RGBA")
        im = im.crop(im.getchannel("A").getbbox())
        return im.resize((WIDTH, round(im.height * WIDTH / im.width)), Image.LANCZOS)


@sprite("SPR_Logo_Ko", "Logo")
def logo_ko():
    """「뚫냥막냥」 로고."""
    return _Picture(lambda: Image.open(os.path.join(HERE, "logo", "Logo_B_DdulNyangMakNyang.png")))


@sprite("SPR_Logo_En", "Logo")
def logo_en():
    """영어 이름의 로고."""
    return _Picture(lambda: draw(current_name()))
