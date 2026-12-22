"""냥막자의 소리를 전부 만든다. 고양이 목소리는 공통 패키지 (cats 의 Runtime/Voices/<Cat>/) 에 쓴다. --out 을 주면 목소리도 <폴더>/SFX 에 쓴다.

  python3 Art/Pipeline/makja/sound/make_sounds.py                     # 게임 폴더에 추천안 전부
  python3 Art/Pipeline/makja/sound/make_sounds.py --only Hit_         # 이름에 Hit_ 가 든 것만
  python3 Art/Pipeline/makja/sound/make_sounds.py --alt --out <폴더>   # 둘째 안 (리코더와 멜로디언 학예회)
"""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import cats  # noqa: E402  (고양이 소리를 SFX 표에 더한다)
from dsp import SR, master, write_wav  # noqa: E402
from music import ALT, MUSIC  # noqa: E402
from sfx import SFX  # noqa: E402

AUDIO = Path(__file__).resolve().parents[4] / "Games/CatMakja/Assets/_Project/Audio"
VOICES = Path(__file__).resolve().parents[4] / "Shared/com.catgames.cats/Runtime/Voices"


def voice_path(name):
    """고양이 목소리가 패키지에서 사는 자리. 목소리가 아니면 None."""
    cat = name.split("_")[1]
    return VOICES / cat / f"{name}.wav" if cat in cats.CATS else None


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--only", default="")
    p.add_argument("--out", default="")
    p.add_argument("--alt", action="store_true")
    a = p.parse_args()
    out = Path(a.out) if a.out else AUDIO
    if a.alt and not a.out:
        p.error("둘째 안은 게임 폴더에 넣지 않는다. --out 을 준다.")
    for d in ("SFX", "BGM"):
        (out / d).mkdir(parents=True, exist_ok=True)
    total = 0.0
    if not a.alt:
        for name, (fn, _, target, loop) in SFX.items():
            if a.only in name:
                x = master(fn(), target, loop=loop)
                write_wav((None if a.out else voice_path(name)) or out / "SFX" / f"{name}.wav", x)
                total += len(x) / SR
    for name, (fn, _) in (ALT if a.alt else MUSIC).items():
        if a.only in name:
            x = fn()
            write_wav(out / "BGM" / f"{name}.wav", x)
            total += x.shape[-1] / SR
    print(f"{total:.1f} 초")


if __name__ == "__main__":
    main()
