"""타이틀의 로고. 확정된 로고 B(logo/, art_logo.py 가 그린 것)의 빈 가장자리를 잘라 게임에 쓰는 크기로 줄인다."""
import os

from PIL import Image

from art_kit import HERE, sprite

WIDTH = 1100  # 가장 큰 화면(iPad)에서 보이는 폭과 같다


class _Picture:
    """그려 둔 그림 파일을 Art 처럼 내놓는다."""

    def __init__(self, file):
        self._file = file

    def render(self):
        im = Image.open(os.path.join(HERE, "logo", self._file)).convert("RGBA")
        im = im.crop(im.getchannel("A").getbbox())
        return im.resize((WIDTH, round(im.height * WIDTH / im.width)), Image.LANCZOS)


@sprite("SPR_Logo_Ko", "Logo")
def logo_ko():
    """「뚫냥막냥」 로고."""
    return _Picture("Logo_B_DdulNyangMakNyang.png")
