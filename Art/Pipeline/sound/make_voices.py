"""고양이 넷의 목소리 가운데 냥막자의 표에 없는 종류 (브릅, 하품) 를 공통 패키지에 만든다.

  python3 Art/Pipeline/sound/make_voices.py                # cats 패키지의 Runtime/Voices/<Cat>/ 에
  python3 Art/Pipeline/sound/make_voices.py --out <폴더>    # 다른 폴더의 <Cat>/ 에
  python3 Art/Pipeline/sound/make_voices.py --check        # 쓰지 않고, 패키지의 파일과 바이트가 같은지와 파일 검사

나머지 여덟 종류는 냥막자의 표 (makja/sound/cats.py) 가 만들어 같은 폴더에 쓴다.
크기는 가까운 종류를 따른다: 브릅은 야옹 (−18), 하품은 시무룩 (−20). 마을의 크기는 cue 의 음량으로 낮춘다.
"""
import argparse
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True

from catvoice import CATS, trill, yawn  # noqa: E402
from checks import check  # noqa: E402
from dsp import master, rng_for, write_wav  # noqa: E402

VOICES = Path(__file__).resolve().parents[3] / "Shared/com.catgames.cats/Runtime/Voices"
KINDS = (("Trill", trill, 2, -18), ("Yawn", yawn, 1, -20))  # (종류, 함수, 개수, 크기)


def make(root):
    """root/<Cat>/ 에 쓰고 [(root 아래의 자리, 종류)] 를 돌려준다. 씨앗은 파일 이름이다."""
    made = []
    for cat, table in CATS.items():
        (root / cat).mkdir(parents=True, exist_ok=True)
        for kind, fn, count, target in KINDS:
            for i in range(count):
                name = f"SFX_{cat}_{kind}" + (f"_{i + 1:02d}" if count > 1 else "")
                path = Path(cat) / f"{name}.wav"
                write_wav(root / path, master(fn(rng_for(name), i, table), target))
                made.append((path, kind))
    return made


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", default="")
    p.add_argument("--check", action="store_true")
    a = p.parse_args()
    if not a.check:
        print(f"{len(make(Path(a.out) if a.out else VOICES))}개")
        return 0
    fail = 0
    with tempfile.TemporaryDirectory() as t:
        made = make(Path(t))
        for path, kind in made:
            r, _ = check(Path(t) / path, (f"Cat_{kind}", False), False)
            f = VOICES / path
            bad = r["bad"] + ([] if f.exists() and f.read_bytes() == (Path(t) / path).read_bytes() else ["패키지 파일과 다름"])
            print(f"{path.stem:22s} {r['sec']:5.2f} {r['tp']:6.2f} {r['lufs']:6.1f}  {' '.join(bad)}")
            fail += bool(bad)
    print(f"{len(made)}개, " + ("통과" if not fail else f"어긋난 것 {fail}"))
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
