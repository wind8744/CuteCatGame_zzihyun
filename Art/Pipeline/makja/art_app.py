"""앱 아이콘과 실행 화면의 그림. 판에 나오지 않아 그림 목록(MakjaArt.json)에 넣지 않는다. art_build.py 가 함께 부르고, ProjectSetup.cs 가 플레이어 설정에 건다.

  SPR_App_Icon     확정된 아이콘 C (logo/). 1024², 투명 없음. iOS 가 모서리를 깎으니 네모 그대로 둔다.
  SPR_App_Launch   실행 화면의 가운데: 아이콘의 두 얼굴과 별. 실행 화면은 언어를 따라 바뀌지 않아 글자(이름 로고)를 넣지 않는다.
"""
import os

from PIL import Image

from art_alley import CREAM
from art_kit import ART, HERE, Art, star
from art_logo import HERO, KKAMI, head
from art_props import GOLD

GROUP = "App"


def launch_mark():
    """아이콘 C 와 같은 맞부딪침. 바탕이 없고 수염과 별 끝이 잘리지 않게 둘레를 남긴다."""
    a = Art(620, 600, seed=413, wob=0.8)
    s = star(0, 0, 250, 152, 13, jitter=0.1, seed=6)
    a.put(a.shape([(310 + x, 300 + y) for x, y in s], r=3), GOLD, 11)
    a.flat(a.shape([(310 + x * 0.78, 300 + y * 0.78) for x, y in s], r=3), CREAM)
    head(a, 182, 346, 112, HERO, look=(0.9, 0), brow=1.0, mouth="flat", deg=10, ol=7)
    head(a, 438, 346, 112, KKAMI, look=(-0.9, 0), brow=1.0, mouth="flat", deg=-10, ol=7)
    return a


def build():
    out = os.path.join(ART, GROUP)
    os.makedirs(out, exist_ok=True)
    icon = Image.open(os.path.join(HERE, "logo", "Icon_C_Clash.png")).convert("RGB")
    icon.save(os.path.join(out, "SPR_App_Icon.png"), optimize=False, compress_level=9)
    mark = launch_mark().render(2)
    mark.crop(mark.getchannel("A").getbbox()).save(os.path.join(out, "SPR_App_Launch.png"), optimize=False, compress_level=9)
