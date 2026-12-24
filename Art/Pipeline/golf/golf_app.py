"""앱 아이콘과 실행 화면의 그림. 게임 안에서 그리지 않으므로 표(GolfArt.json)에 넣지 않는다. ProjectSetup.cs 가 플레이어 설정에 건다.

  SPR_App_Icon     고른 아이콘 (CHOSEN). 1024², 알파 없음. 모서리는 iOS 가 깎으므로 네모 그대로 둔다.
  SPR_App_Launch   실행 화면의 가운데: 방울 너머로 내다보는 주인공. 바탕이 없다. 실행 화면은 언어를 따라 바뀌지 않아 글자를 넣지 않는다.

아이콘을 바꾸려면 CHOSEN 을 고치고 golf_build.py App 을 돌린 뒤 에디터 메뉴 CatGames > Setup > Apply Project Setup 을 돌린다.
"""
import golf_icon
from golf_kit import Art, ell

from art_logo import HERO, head
from golf_book import bell

CHOSEN = "Icon_B"
GROUP = "App"
NAMES = ("SPR_App_Icon", "SPR_App_Launch")


def launch_mark():
    """방울 너머로 내다보는 주인공. 두 앞발을 방울에 얹었다. (버린 것: 아이콘 B 의 앞발만 떼어 오기. 화면 가운데서는 팔이 잘려 보인다.)"""
    a = Art(620, 700, seed=811, wob=0.8)
    head(a, 310, 230, 150, HERO, look=(0, 0.9), ol=11)
    bell(a, 310, 480, 150, 12, -12)
    for side in (-1, 1):
        a.push(310 + side * 92, 366, side * -16)
        m = a.put(a.shape(ell(0, 0, 44, 38), ell(-24, 22, 20, 22), ell(0, 28, 20, 22), ell(24, 22, 20, 22), r=4), "#ffffff", 11)
        for x in (-12, 12):
            a.lines([(x, 24), (x, 44)], 7, clip=a.grow(m, -4))
        a.pop()
    return a


def build():
    (_, icon), = golf_icon.build([CHOSEN])
    yield NAMES[0], icon.convert("RGB")
    mark = launch_mark().render(scale=1)
    yield NAMES[1], mark.crop(mark.getchannel("A").getbbox())
