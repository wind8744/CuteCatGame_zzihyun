"""소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py                        # 게임 폴더와 공통 패키지의 목소리
  python3 check_sounds.py --dir <폴더> --sheet <폴더>   # 다른 폴더, 스펙트로그램 그림까지 (그림만 Pillow 가 필요하다)
  python3 check_sounds.py --repeat               # 다시 합성해 바이트가 같은지까지

보는 것
  꼭대기      4 배로 촘촘히 본 참 꼭대기가 −1 dBFS 아래
  묶음        변형끼리 크기 차이 3 dB 아래 (귀 무게를 준 가장 큰 0.2 초, 그리고 같은 구간의 무게 없는 RMS)
  끝 처리     고리가 아닌 것은 첫 표본이 0, 처음 2 ms 와 마지막 5 ms 가 조용히 이어진다
  이음매      고리를 이어 붙였을 때 끝→처음 한 걸음이 파일 안의 걸음 크기 상위 1 % 를 넘지 않고,
             이음매에서 새로 생긴 딱 소리(8 kHz 위 1 ms 의 힘)가 파일 안의 가장 큰 것을 넘지 않는다
  잘림        고리가 아닌 것은 마지막 10 ms 가 가장 큰 10 ms 보다 24 dB 넘게 작다 (울림이 뚝 끊기지 않는다. 다음 소리로 넘겨주는 HANDOFF 는 뺀다)
  예고        예고와 작동은 귀로 갈린다: 1/3 옥타브 힘의 겹침이 55 % 아래거나, 크기가 오르내리는 모양의 닮음이 0.5 아래다
  막판 층      맵 음악과 표본 수가 같고 모노다 (겹쳐 틀어도 어긋나지 않는다)
  작은 스피커  350 Hz 아래를 잘라도 크기가 6 dB 넘게 빠지지 않는다 (휴대폰에서 사라지는 소리 찾기)
"""
import argparse
import hashlib
import subprocess
import sys
import tempfile
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import cats  # noqa: F401,E402
from checks import check, likeness, overlap, sheet  # noqa: E402
from make_sounds import AUDIO, voice_path  # noqa: E402
from music import ALT, MUSIC  # noqa: E402
from sfx import SFX  # noqa: E402


# 끝에서 다음 소리로 넘겨주는 소리 (모으기의 끝은 저절로 나가는 돌진, 시동의 끝은 Vacuum_Loop). 끝까지 커야 이어진다
HANDOFF = ("SFX_Charge_Build", "SFX_Vacuum_Start")

# (예고, 작동). 장치의 예고를 듣고 몸을 빼려면 둘이 다른 소리여야 한다
PAIRS = (("Wind_Warn", "Wind_Blow"), ("Boot_Warn", "Boot_Step_01"), ("Boot_Warn", "Boot_Bump_01"), ("RobotVac_Warn", "Vacuum_Loop"), ("RobotVac_Warn", "Vacuum_Bump_01"),
         ("GiantYarn_Warn", "GiantYarn_Roll"), ("GiantYarn_Warn", "GiantYarn_Bump_01"), ("BoxPile_Tilt", "BoxPile_Collapse"), ("Charge_Build_01", "Charge_Ready"),
         ("Spring_Place", "Spring_Launch"), ("Cucumber_Place", "Cucumber_Scare"), ("Vacuum_Start", "Vacuum_Loop"))
WARNINGS = ("Wind_Warn", "Boot_Warn", "RobotVac_Warn", "GiantYarn_Warn")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default=str(AUDIO))
    p.add_argument("--sheet", default="")
    p.add_argument("--repeat", action="store_true")
    a = p.parse_args()
    root = Path(a.dir)
    files = sorted(root.glob("*/*.wav"))
    if root == AUDIO:  # 목소리는 패키지에 있다. 거기에는 마을이 더한 종류도 있어 이 표의 것만 읽는다
        files += [f for f in map(voice_path, SFX) if f and f.exists()]
    known = {**{k: (v[1], v[3]) for k, v in SFX.items()}, **{k: ("BGM", v[1]) for k, v in {**MUSIC, **ALT}.items()}}
    items, groups, fail = [], defaultdict(list), 0
    print(f"{'이름':30s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'RMS':>6s} {'작은':>5s} {'첫머리ms':>6s} {'밝기Hz':>6s} 고리(이음매 걸음/딱)")
    for f in files:
        if f.stem not in known:
            print(f"{f.stem}: 목록에 없는 파일")
            fail += 1
            continue
        music = known[f.stem][0] == "BGM"
        r, x = check(f, known[f.stem], music, HANDOFF)
        items.append((r, x))
        if not music:
            groups[known[f.stem][0]].append(r)
        print(f"{r['name']:30s} {r['sec']:6.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r['rms']:6.1f} {r.get('phone', 0):5.1f} {r['attack']:6.1f} {r['bright']:6.0f} "
              + (f"{r['seam']:.2f}/{r['edge']:+.1f}dB " if r["loop"] else f"끝 {r['cut']:.0f}dB ") + " ".join(r["bad"]))
        fail += bool(r["bad"])
    print("\n묶음 안의 크기 차이 (dB, 귀 무게 / 무게 없는 RMS)")
    for g, rs in groups.items():
        if len(rs) > 1:
            s = [max(q[k] for q in rs) - min(q[k] for q in rs) for k in ("lufs", "rms")]
            ok = s[0] < 3
            fail += not ok
            print(f"  {g:16s} {len(rs):2d}개  {s[0]:.1f} / {s[1]:.1f} {'' if ok else '넘음'}")
    sounds = {r["name"]: x for r, x in items}
    print("\n예고와 작동 (음색의 겹침 / 크기 모양의 닮음)")
    pairs = [p for p in PAIRS if all(f"SFX_{n}" in sounds for n in p)] + [(a, b) for i, a in enumerate(WARNINGS) for b in WARNINGS[i + 1:] if all(f"SFX_{n}" in sounds for n in (a, b))]
    for warn, act in pairs:
        o, k = overlap(sounds[f"SFX_{warn}"], sounds[f"SFX_{act}"]), likeness(sounds[f"SFX_{warn}"], sounds[f"SFX_{act}"])
        ok = o < 0.55 or k < 0.5
        fail += not ok
        print(f"  {warn:18s} {act:18s} {o:.2f} / {k:+.2f} {'' if ok else '닮음'}")
    for name, x in sounds.items():
        if name.startswith("BGM_Rush_"):
            main_ = sounds.get(name.replace("Rush", "Match"))
            if x.ndim != 1 or main_ is None or main_.shape[-1] != x.shape[-1]:
                print(f"{name}: 맵 음악과 길이가 다르거나 모노가 아니다")
                fail += 1
    missing = [k for k in list(SFX) + list(MUSIC) if k not in {f.stem for f in files}]
    if not (root / "BGM/ALT_Win.wav").exists() and missing:
        print("없는 파일:", missing)
        fail += 1
    sec = sum(r["sec"] for r, _ in items)
    print(f"\n{len(items)}개, {sec:.1f}초, WAV {sum(r['kb'] for r, _ in items) / 1024:.1f} MB")
    if a.repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(Path(__file__).with_name("make_sounds.py")), "--out", t], check=True)
            diff = [f.name for f in files if hashlib.sha256(f.read_bytes()).digest() != hashlib.sha256((Path(t) / ("BGM" if f.stem in MUSIC else "SFX") / f.name).read_bytes()).digest()]
        print("다시 합성: " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if a.sheet:
        out = Path(a.sheet)
        out.mkdir(parents=True, exist_ok=True)
        hit = ("Hit", "Wall", "Shove", "Charge", "Clash", "Grit")
        pick = lambda fn: [i for i in items if fn(i[0]["name"])]  # noqa: E731
        is_cat = lambda n: n.split("_")[1] in cats.CATS  # noqa: E731
        sheet(pick(lambda n: n.startswith("SFX_") and n.split("_")[1] in hit), out / "sheet_hits.png", px_per_sec=200)
        sheet(pick(lambda n: n.startswith("SFX_") and n.split("_")[1] not in hit and not is_cat(n)), out / "sheet_rest.png", px_per_sec=160)
        sheet(pick(lambda n: n.startswith("SFX_") and is_cat(n)), out / "sheet_cats.png", cols=11, px_per_sec=170)
        sheet(pick(lambda n: not n.startswith("SFX_")), out / "sheet_music.png", cols=2, w=900, h=240)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
