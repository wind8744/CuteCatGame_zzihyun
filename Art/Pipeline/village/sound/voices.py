"""마을의 고양이 목소리 시안 (M10e Q3). 성대 모델은 공통 파이프라인 catvoice.py 하나다.

  A  냥막자의 목소리 그대로 (같은 이름이면 같은 바이트) + 마을에 맞는 새 종류 둘: 브릅, 하품 (추천)
  B  같은 성대로 모든 종류를 더 작고 부드럽게 다시 낸다 (마을 판): 짧게, 높이 굴곡을 줄이고, 목의 거칠기와 숨을 덜고, 배음을 눕힌다

릴에서는 둘 다 마을의 "작은" 층 크기 (−22) 로 맞춰 튼다. A 의 파일은 냥막자 그대로 (−18, 투정과 하품은 −20) 다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from catvoice import CATS, happy, meow, sad, trill, yawn
from dsp import lowpass, master, rng_for

ROSTER = (("Hero", "주인공"), ("Mochi", "모찌"), ("Nabi", "나비"), ("Kkami", "까미"))
# (종류, 함수, 몇째, 릴의 이름, A 의 파일 크기). 인사·브릅·기쁨·투정, 그리고 하품.
# A 의 크기는 냥막자 cats.py 의 KINDS 와 같다 (새 종류는 가까운 것을 따른다: 브릅은 야옹, 하품은 시무룩)
KINDS = (("Meow", meow, 0, "인사", -18), ("Trill", trill, 0, "브릅", -18), ("Happy", happy, 0, "기쁨", -18), ("Sad", sad, 0, "투정", -20),
         ("Yawn", yawn, 0, "하품", -20))
MAKJA_KINDS = ("Meow", "Happy", "Sad")  # 냥막자에 이미 있는 종류
VILLAGE_TARGET = -22


def village(cat):
    """마을 판 고양이 표: 길이 85 %, 높이 굴곡 60 %, 거칠기 40 %, 숨 60 %, 배음 기울기 +0.45. 고양이끼리의 높이와 입 크기 차이는 그대로다."""
    return dict(cat, slow=cat["slow"] * 0.85, soft=cat["soft"] + 0.45, rough=cat["rough"] * 0.4, breath=cat["breath"] * 0.6, range=0.6)


def file_name(cat, kind, i=0):
    return f"SFX_{cat}_{kind}_{i + 1:02d}" if kind != "Yawn" else f"SFX_{cat}_{kind}"


def make(style, cat, kind):
    """(소리, 목표 크기). 씨앗은 파일 이름이라 A 의 Meow·Happy·Sad 는 냥막자 파일과 바이트가 같다."""
    fn, i, target = next((f, j, t) for k, f, j, _, t in KINDS if k == kind)
    name = file_name(cat, kind, i)
    if style == "A":
        return master(fn(rng_for(name), i, CATS[cat]), target), target
    x = lowpass(fn(rng_for(name), i, village(CATS[cat])), 5500)
    return master(x, VILLAGE_TARGET), VILLAGE_TARGET
