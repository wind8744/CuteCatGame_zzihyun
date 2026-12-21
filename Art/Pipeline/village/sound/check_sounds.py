"""마을 소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py --dir <make_sketches 의 --out>                  # 조각 검사
  python3 check_sounds.py --dir <폴더> --repeat --sheet <그림 폴더>         # 다시 만들어 바이트 비교, 스펙트로그램
  python3 check_sounds.py --set music --dir <make_music 의 --out> --repeat  # 완성 곡 (S7)

보는 것 (공통 checks.py): 꼭대기, 치우침, 끝 처리, 잘림, 작은 스피커
더한 것 (공통 rules.py): 층 순서, 부드러움, 음계, 라이선스 목록
마을만의 것: Q3 A 의 냥막자 종류가 냥막자 파일과 같은 바이트인가
곡 (--set music): 목표 크기 (곡 −20 LUFS 전체, 징글 −19 가장 큰 0.2 초) 에서 0.5 dB 안, 길이, 지글거림·거친 곳 (checks.roughness),
  긴 선율 음이 화음 음의 반음 위에 걸리지 않음 (rules.clashes), 구간마다의 크기 (쉼이 가장 작고 B' 가 가장 크다),
  보상 음이 반음 위가 되는 시간의 몫 (알림만)
"""
import argparse
import hashlib
import subprocess
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import catalog  # noqa: E402
import sfx  # noqa: E402
import numpy as np  # noqa: E402

from checks import CLICK, HISS, check, roughness, sheet  # noqa: E402
from dsp import k_power, secs  # noqa: E402
from rules import clashes, license_report, off_scale, read_licenses, reward_clash, soft_bad, softness, tier_report  # noqa: E402
from score import PENTATONIC  # noqa: E402

HERE = Path(__file__).resolve().parent
MAKJA_SFX = HERE.parents[3] / "Games/CatMakja/Assets/_Project/Audio/SFX"
LICENSES = HERE / "licenses.tsv"


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", required=True)
    p.add_argument("--sheet", default="")
    p.add_argument("--repeat", action="store_true")
    p.add_argument("--set", choices=("sketches", "music"), default="sketches")
    a = p.parse_args()
    if a.set == "music":
        return check_music(Path(a.dir), a.repeat, a.sheet)
    root = Path(a.dir)
    parts = catalog.parts()
    fail = 0
    items, tiers = [], {}
    print(f"{'묶음/이름':42s} {'초':>5s} {'꼭대기':>6s} {'크기':>6s} {'작은':>5s} {'4k위':>5s} {'기울기':>5s}  어긋남")
    for part in parts:
        f = root / "parts" / part.path
        if not f.exists():
            print(f"{part.path}: 파일 없음")
            fail += 1
            continue
        r, x = check(f, (part.group, False), part.music)
        hf, slope = softness(x)
        bad = list(r["bad"])
        if part.soft:
            bad += soft_bad(hf, slope)
        x_notes = part.make()[1] if part.scale else []
        if part.scale:
            wrong = off_scale(x_notes, part.scale)
            if wrong:
                bad.append("음계 밖 " + " ".join(wrong))
        if part.makja and digest(f) != digest(MAKJA_SFX / f"{part.makja}.wav"):
            bad.append("냥막자 파일과 다름")
        if part.tier in sfx.ORDER:
            tiers.setdefault(part.group, []).append((part.name, part.tier, r["lufs"]))
        mark = ("*" if part.soft else " ") + ("♪" if x_notes else " ")
        print(f"{part.path:42s} {r['sec']:5.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r.get('phone', 0):5.1f} {hf:5.2f} {slope:5.2f} {mark} {' '.join(bad)}")
        fail += bool(bad)
        r["name"] = f"{part.group}/{part.name.replace('SFX_', '')}"
        items.append((part, r, x))
    print("\n층 순서 (가장 큰 0.2 초, 묶음마다)")
    for group, rows in tiers.items():
        lines, n = tier_report(rows, sfx.TIERS, sfx.ORDER)
        print(f" {group}")
        print("\n".join(lines))
        fail += n
    print("\n라이선스 목록 (" + str(LICENSES.relative_to(HERE.parents[2])) + ")")
    lines, n = license_report([root / "parts" / q.path for q in parts], read_licenses(LICENSES))
    print("\n".join(lines))
    fail += n
    print(f"\n{len(items)}개, {sum(r['sec'] for _, r, _ in items):.1f}초  (* 부드러움 검사, ♪ 음계 검사)")
    if a.repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_sketches.py"), "--out", t, "--no-m4a"], check=True, capture_output=True)
            files = sorted((root / "parts").rglob("*.wav")) + sorted((root / "reels").glob("*.wav"))
            diff = [str(f.relative_to(root)) for f in files if digest(f) != digest(Path(t) / f.relative_to(root))]
        print(f"다시 만들기: {len(files)}개 " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if a.sheet:
        out = Path(a.sheet)
        out.mkdir(parents=True, exist_ok=True)
        pick = lambda fn: [(r, x) for q, r, x in items if fn(q)]  # noqa: E731
        sheet(pick(lambda q: q.group.startswith("Q1")), out / "sheet_q1.png", cols=9, px_per_sec=150)
        sheet(pick(lambda q: q.group.startswith("Q2") and not q.music), out / "sheet_q2_jingles.png", cols=2, w=500, h=200)
        sheet(pick(lambda q: q.music), out / "sheet_q2_music.png", cols=1, w=1400, h=260)
        sheet(pick(lambda q: q.group.startswith("Q3")), out / "sheet_q3.png", cols=10, px_per_sec=170)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


def section_loudness(x, part):
    """[(구간, 전체 크기 LUFS)]. 구간 안의 짧은 토막을 다 모아 잰다 (문턱 없이)."""
    c = np.concatenate([[0.0], np.cumsum(k_power(x))])
    sections, _, _ = part.score()
    out = []
    for name, beat, bars, _ in sections:
        i, j = secs(part.seconds(beat)), secs(part.seconds(beat + 4 * bars))
        out.append((name, -0.691 + 10 * np.log10((c[j] - c[i]) / (j - i) + 1e-12)))
    return out


def check_music(root, repeat, sheet_dir):
    parts = catalog.songs()
    fail, items = 0, []
    print(f"{'이름':34s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'8k위':>7s} {'거친':>5s}  어긋남")
    for part in parts:
        f = root / "parts" / part.path
        if not f.exists():
            print(f"{part.path}: 파일 없음")
            fail += 1
            continue
        r, x = check(f, (part.group, False), part.music)
        hiss, click = roughness(x)
        bad = list(r["bad"])
        if abs(r["lufs"] - part.target) > 0.5:
            bad.append(f"크기 {r['lufs']:.1f} (목표 {part.target})")
        if part.length and not part.length[0] <= r["sec"] <= part.length[1]:
            bad.append(f"길이 {r['sec']:.1f} (범위 {part.length})")
        if hiss > HISS:
            bad.append(f"지글 {hiss:.4f}>{HISS}")
        if click > CLICK:
            bad.append(f"거친 곳 {click:.3f}>{CLICK}")
        notes = part.make()[1]
        wrong = off_scale(notes, part.scale)
        if wrong:
            bad.append("음계 밖 " + " ".join(wrong))
        print(f"{part.path:34s} {r['sec']:6.1f} {r['tp']:6.2f} {r['lufs']:6.1f} {hiss:7.5f} {click:5.3f}  {' '.join(bad)}")
        fail += bool(bad)
        extra = []
        if part.score:
            sections, melody, prog = part.score()
            hit = clashes(melody, prog)
            extra.append("  긴 음의 반음 위 걸림: " + (", ".join(f"{b:.0f}박 {m}/{c}" for b, m, c in hit) if hit else "없음"))
            fail += bool(hit)
            loud = section_loudness(x, part)
            extra.append("  구간 크기: " + "  ".join(f"{n} {v:.1f}" for n, v in loud))
            body = {n: v for n, v in loud if n != "Intro"}
            if min(body, key=body.get) != "Rest" or max(body, key=body.get) != "B'":
                extra.append("  ! 높낮이: 쉼이 가장 작고 B' 가 가장 커야 한다")
                fail += 1
            share = reward_clash(prog, PENTATONIC)
            extra.append("  보상 음이 화음 음의 반음 위가 되는 몫 (알림): " + ", ".join(f"{k} {v:.0%}" for k, v in share.items()))
        if extra:
            print("\n".join(extra))
        r["name"] = part.name
        items.append((part, r, x))
    print("\n라이선스 목록")
    lines, n = license_report([root / "parts" / q.path for q in parts], read_licenses(LICENSES))
    print("\n".join(lines))
    fail += n
    if repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_music.py"), "--out", t, "--no-m4a"], check=True, capture_output=True)
            files = sorted((root / "parts").rglob("*.wav")) + sorted((root / "listen").glob("*.wav"))
            diff = [str(f.relative_to(root)) for f in files if digest(f) != digest(Path(t) / f.relative_to(root))]
        print(f"다시 만들기: {len(files)}개 " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if sheet_dir:
        out = Path(sheet_dir)
        out.mkdir(parents=True, exist_ok=True)
        sheet([(r, x) for q, r, x in items if q.music], out / "sheet_music.png", cols=1, w=1600, h=280)
        sheet([(r, x) for q, r, x in items if not q.music], out / "sheet_jingle.png", cols=1, w=600, h=220)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
