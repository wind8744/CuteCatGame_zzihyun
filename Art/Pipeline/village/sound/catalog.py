"""시안의 조각 목록. make_sketches.py 가 만들고 check_sounds.py 가 검사하는 것이 이 목록 하나에서 나온다.

조각은 parts/<묶음>/<이름>.wav 다. 묶음은 Q1_A·Q1_B·Q1_C (효과음 색), Q2_A·Q2_B (곡의 결), Q3_A·Q3_B (울음).
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from dataclasses import dataclass, field
from typing import Callable

import music
import sfx
import voices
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
    notes: list = field(default_factory=list)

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
