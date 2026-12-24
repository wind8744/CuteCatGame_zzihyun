"""냥막자의 고양이 소리. 성대 모델과 고양이 표는 공통 파이프라인 catvoice.py 에 있고, 여기서는 종류와 크기를 SFX 표에 건다."""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from catvoice import CATS, effort, fling, happy, hiss, meow, purr, sad, startle
from dsp import rng_for
from sfx import SFX

KINDS = (("Meow", meow, 3, -18, False), ("Hiss", hiss, 1, -20, False), ("Purr", purr, 1, -24, True), ("Startle", startle, 3, -17, False),
         ("Fling", fling, 2, -17, False), ("Effort", effort, 3, -20, False), ("Happy", happy, 2, -18, False), ("Sad", sad, 2, -20, False))

for _name, _cat in CATS.items():
    for _kind, _fn, _count, _target, _loop in KINDS:
        for _i in range(_count):
            _full = f"SFX_{_name}_{_kind}" + (f"_{_i + 1:02d}" if _count > 1 else "")
            SFX[_full] = ((lambda fn=_fn, i=_i, cat=_cat, full=_full: fn(rng_for(full), i, cat)), f"Cat_{_kind}", _target, _loop)
