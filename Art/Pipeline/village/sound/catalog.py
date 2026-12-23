"""소리 목록. 만들기 (make_sketches.py, make_sounds.py, make_music.py) 와 검사 (check_sounds.py) 가 이 목록에서 나온다.

게임에 넣는 효과음, 생물과 걸음, 징글 (S4, S5) 은 effects() 이고 게임의 Audio/SFX/<이름>.wav 다. 나머지 조각은 parts/<묶음>/<이름>.wav 다.
  parts()       S1 시안: Q1_A·Q1_B·Q1_C (효과음 색), Q2_A·Q2_B (곡의 결), Q3_A·Q3_B (울음)
  songs()       S7 완성 곡 12 (Music) 과 징글 10 (Jingle)
  ambiences()   S7 환경음 12 (Ambience)
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from dataclasses import dataclass, field
from typing import Callable

import ambience
import autumn
import creatures
import effects as fx
import evening
import festival
import jingles
import music
import rain
import sfx
import spring
import summer
import title
import voices
import winter
from score import MAJOR, PENTATONIC


@dataclass
class Part:
    group: str
    name: str
    make: Callable  # () → (소리, 낸 음들)
    tier: str = ""          # 크기 층 (sfx.TIERS). 비면 층 검사에서 뺀다
    target: float = 0.0
    music: bool = False     # 곡: 크기를 전체로 잰다
    soft: bool = False      # 부드러움 검사를 받는다
    scale: tuple = ()       # 음계 검사: 이 음들 (C 에서 센 반음) 안이어야 한다
    makja: str = ""         # 냥막자의 같은 파일 이름 (바이트가 같아야 한다)
    score: Callable = None  # 곡: () → (구간들, 선율, 화음). 화음 검사와 구간 크기를 본다
    seconds: Callable = None  # 곡: 박 → 초
    length: tuple = ()      # 곡: 길이의 아래·위 (초)
    notes: list = field(default_factory=list)
    form: object = None     # 곡: music.Form (구간, 박 → 초, 높낮이). 봄 곡은 SpringForm
    arrangement: str = "Full"
    tonic: int = 0          # 곡의 조 (C 에서 센 반음). 음계 검사의 MAJOR 가 이 음에서 센다
    loop: bool = False      # 고리 (이음매 검사)
    ambience: bool = False  # 환경음 (지글거림 상한이 다르다)

    @property
    def path(self):
        return f"{self.group}/{self.name}.wav"


def parts():
    out = []
    for (color, name), e in sorted(sfx.SFX.items()):
        out.append(Part(f"Q1_{color}", name, (lambda e=e: sfx.render(e)), e["tier"], e["target"], soft=e["soft"], scale=PENTATONIC))
    for kind in "AB":
        out.append(Part(f"Q2_{kind}", "BGM_Day_Spring", (lambda k=kind: music.spring(k)), target=-20, music=True, scale=MAJOR))
        out.append(Part(f"Q2_{kind}", "SFX_Jingle_Morning", (lambda k=kind: music.morning(k)), "Day", sfx.TIERS["Day"], scale=PENTATONIC))
    for style in "AB":
        for cat, _ in voices.ROSTER:
            for kind, _, i, _, makja_target in voices.KINDS:
                name = voices.file_name(cat, kind, i)
                tier = "Small" if style == "B" else ""
                target = voices.VILLAGE_TARGET if style == "B" else makja_target
                same = name if style == "A" and kind in voices.MAKJA_KINDS else ""
                out.append(Part(f"Q3_{style}", name, (lambda s=style, c=cat, k=kind: (voices.make(s, c, k)[0], [])), tier, target, makja=same))
    return out


class SpringForm:
    """봄 곡은 music.Form 보다 먼저 지어 제 함수를 쓴다. 검사와 시간표가 같은 이름으로 읽게 감싼다."""
    bar, loop, quiet, loud = 4, False, "Rest", "B'"
    total, tail = spring.TOTAL, spring.TAIL

    @staticmethod
    def score():
        return spring.score()

    @staticmethod
    def seconds(beat):
        return spring.seconds(beat)

    @staticmethod
    def text(arrangement, name):
        return spring.LIGHT_TEXT[name] if arrangement == "Light" else next(x[4] for x in spring.SECTIONS if x[0] == name)


DAY = (120, 150)
SONGS = (  # (모듈, 파일 이름, 편곡들, 조, 길이)
    (spring, "BGM_Day_Spring", ("Full", "Light"), 0, DAY),
    (summer, "BGM_Day_Summer", ("Full", "Light"), 5, DAY),
    (autumn, "BGM_Day_Autumn", ("Full", "Light"), 5, DAY),
    (winter, "BGM_Day_Winter", ("Full", "Light"), 0, DAY),
    (rain, "BGM_Day_Rain", ("",), 5, (110, 130)),
    (evening, "BGM_Evening", ("",), 5, (100, 115)),
    (festival, "BGM_Festival", ("",), 0, (78, 86)),
    (title, "BGM_Title", ("",), 0, (78, 82)),
)
JINGLES = (  # (이름, 만드는 것, 층, 길이)
    ("SFX_Jingle_Morning_Spring", spring.morning, "Day", (2, 3.05)),
    ("SFX_Jingle_Morning_Summer", summer.morning, "Day", (2, 3.05)),
    ("SFX_Jingle_Morning_Autumn", autumn.morning, "Day", (2, 3.05)),
    ("SFX_Jingle_Morning_Winter", winter.morning, "Day", (2, 3.05)),
    ("SFX_Jingle_Sleep", jingles.sleep, "Day", (3, 4)),
    ("SFX_Jingle_Summary", jingles.summary, "Day", (1.8, 2.2)),
    ("SFX_Jingle_Friend", jingles.friend, "Big", (1.8, 2.3)),
    ("SFX_Jingle_Big", lambda: sfx.render(sfx.SFX[("C", "SFX_Jingle_Big")]), "Big", (2.3, 2.7)),
    ("SFX_Jingle_Festival", jingles.festival, "Big", (2.8, 3.2)),
    ("SFX_Jingle_FestivalThanks", jingles.festival_thanks, "Mid", (2.3, 2.7)),
)


def songs():
    out = []
    for mod, base, arrangements, tonic, length in SONGS:
        form = SpringForm() if mod is spring else mod.FORM
        for a in arrangements:
            name = f"{base}_{a}" if a else base
            out.append(Part("Music", name, (lambda m=mod, a=a or "Full": m.song(a)), target=-20, music=True, scale=MAJOR,
                            score=form.score, seconds=form.seconds, length=length, form=form, arrangement=a or "Full",
                            tonic=tonic, loop=form.loop))
    for name, fn, tier, length in JINGLES:
        out.append(Part("Jingle", name, fn, tier, sfx.TIERS[tier], scale=PENTATONIC, length=length))
    return out


def moments():
    """효과음 (§2.5 표의 순서) 다음에 생물과 걸음 (§2.6). [(순간, [(파일 이름, 표의 칸)])]"""
    return fx.table() + fx.table(creatures.ORDER, creatures.CREATURES)


def effects():
    """게임의 Audio/SFX 에 넣는 전부: 효과음 81, 생물과 걸음 40, 징글 10. 시안과 릴의 같은 소리보다 sfx.GAME_GAIN 만큼 크다."""
    def game(make):
        x, notes = make()
        return sfx.louder(x), notes

    out = [Part("SFX", name, (lambda e=e: game(lambda: sfx.render(e))), e["tier"], sfx.GAME_TIERS[e["tier"]], soft=e["soft"], scale=PENTATONIC)
           for _, files in moments() for name, e in files]
    return out + [Part("SFX", name, (lambda fn=fn: game(fn)), tier, sfx.GAME_TIERS[tier], scale=PENTATONIC, length=length)
                  for name, fn, tier, length in JINGLES]


def ambiences():
    return [Part("Ambience", name, (lambda fn=fn: (fn(), [])), target=ambience.TARGET, music=True, length=(30, 45), loop=True,
                 ambience=True) for name, fn in ambience.AMBIENCES]
