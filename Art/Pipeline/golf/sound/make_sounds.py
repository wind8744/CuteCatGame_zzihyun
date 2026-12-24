"""고양이 골프의 소리를 전부 만들고, 들여오기에 필요한 값을 sounds.json 한 장에 적는다.

  python3 Art/Pipeline/golf/sound/make_sounds.py                # Games/CatGolf/Assets/_Project/Audio/{SFX,BGM} 에
  python3 Art/Pipeline/golf/sound/make_sounds.py --only Tap_    # 이름에 Tap_ 이 든 것만 (표는 고치지 않는다)
  python3 Art/Pipeline/golf/sound/make_sounds.py --out <폴더>    # 다른 폴더에 (표도 그 폴더에)
"""
import argparse
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
from catalog import BGM_IMPORT, sfx_import  # noqa: E402
from dsp import SR, loudness, loudness_integrated, master, read_wav, write_wav  # noqa: E402
from sfx import SFX  # noqa: E402
from songs import TRACKS  # noqa: E402
import sfx_course  # noqa: F401,E402  (소리 표 SFX 에 더한다)
import sfx_book  # noqa: F401,E402

HERE = Path(__file__).resolve().parent
AUDIO = HERE.parents[3] / "Games/CatGolf/Assets/_Project/Audio"
TABLE = "sounds.json"
BGM = {name: track for track in TRACKS for name in track.files}  # 파일 이름 → 곡


def table(out):
    """만든 파일을 다시 읽어 길이와 크기를 적는다."""
    rows = {}
    for name, (_, group, _, loop) in SFX.items():
        x = read_wav(out / "SFX" / f"{name}.wav")
        rows[name] = {"path": f"SFX/{name}.wav", "loop": loop, "samples": x.shape[-1], "seconds": round(x.shape[-1] / SR, 3),
                      "lufs": round(loudness(x), 1), **sfx_import(name, group, x.shape[-1] / SR)}
    for name, track in BGM.items():
        x = read_wav(out / "BGM" / f"{name}.wav")
        rows[name] = {"path": f"BGM/{name}.wav", "loop": track.loop, "samples": x.shape[-1], "seconds": round(x.shape[-1] / SR, 3),
                      "lufs": round(loudness_integrated(x), 1), **BGM_IMPORT[name]}
    return {"about": "고양이 골프의 소리 들여오기 표. make_sounds.py 가 쓴다 (손으로 고치지 않는다). 뜻은 README.md. 전부 이 저장소의 코드가 합성했다.",
            "sampleRate": SR, "normalize": False, "sounds": rows}


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--only", default="")
    p.add_argument("--out", default="")
    a = p.parse_args()
    out = Path(a.out) if a.out else AUDIO
    for d in ("SFX", "BGM"):
        (out / d).mkdir(parents=True, exist_ok=True)
    count = 0
    for name, (fn, _, target, loop) in SFX.items():
        if a.only in name:
            write_wav(out / "SFX" / f"{name}.wav", master(fn(), target, loop=loop))
            count += 1
    for track in TRACKS:
        if any(a.only in n for n in track.files):  # 한 곡의 층은 늘 함께 만든다 (이득 곡선이 하나다)
            for name, x in zip(track.files, track.build()[0]):
                write_wav(out / "BGM" / f"{name}.wav", x)
                count += 1
    if not a.only:
        path = (out if a.out else HERE) / TABLE
        path.write_text(json.dumps(table(out), ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"{count}개")


if __name__ == "__main__":
    main()
