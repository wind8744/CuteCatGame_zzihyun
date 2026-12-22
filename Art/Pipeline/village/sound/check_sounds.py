"""마을 소리를 숫자와 그림으로 검사한다. 어긋나면 종료 코드 1.

  python3 check_sounds.py --dir <make_sketches 의 --out>                  # 조각 검사
  python3 check_sounds.py --dir <폴더> --repeat --sheet <그림 폴더>         # 다시 만들어 바이트 비교, 스펙트로그램
  python3 check_sounds.py --set effects --repeat                          # 게임에 넣은 효과음과 징글 (S4). --dir 을 주면 그 폴더
  python3 check_sounds.py --set music --dir <make_music 의 --out> --repeat  # 완성 곡 (S7)

보는 것 (공통 checks.py): 꼭대기, 치우침, 끝 처리, 잘림, 작은 스피커
더한 것 (공통 rules.py): 층 순서, 부드러움, 음계, 라이선스 목록
마을만의 것: Q3 A 의 냥막자 종류가 냥막자 파일과 같은 바이트인가
효과음 (--set effects): 위의 것 모두 (냥막자 비교만 빼고) + 징글의 길이, 폴더에 목록 밖의 파일이 없는지
곡 (--set music): 곡 12, 징글 10, 환경음 12.
  목표 크기 (곡 −20·환경음 −28 LUFS 전체, 징글은 층의 크기를 가장 큰 0.2 초로) 에서 0.5 dB 안, 길이, 지글거림·거친 곳 (checks.roughness),
  음계 (곡은 그 곡의 조, 징글은 C 장조 5음), 고리의 이음매 (타이틀·축제·환경음),
  긴 선율 음이 화음 음의 반음 위에 걸리지 않음 (rules.clashes), 구간마다의 크기 (곡마다 정한 가장 작은·큰 구간),
  보상 음이 반음 위가 되는 시간의 몫 (알림만), 환경음의 튀는 소리 (꼭대기 − 전체 ≤ 20 dB) 와 갑자기 뜀 (0.4 초에 10 dB 까지), 3 초 크기의 고름 (알림)
"""
import argparse
import hashlib
import subprocess
import sys
import tempfile
from multiprocessing import Pool
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import catalog  # noqa: E402
import sfx  # noqa: E402
import numpy as np  # noqa: E402

from checks import CLICK, HISS, check, roughness, sheet  # noqa: E402
from dsp import k_power, secs  # noqa: E402
from make_sounds import SFX_DIR  # noqa: E402
from rules import clashes, license_report, off_scale, read_licenses, reward_clash, soft_bad, softness, tier_report  # noqa: E402
from score import PENTATONIC  # noqa: E402

HERE = Path(__file__).resolve().parent
VOICES = HERE.parents[3] / "Shared/com.catgames.cats/Runtime/Voices"  # 냥막자와 함께 쓰는 목소리
LICENSES = HERE / "licenses.tsv"


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default="")
    p.add_argument("--sheet", default="")
    p.add_argument("--repeat", action="store_true")
    p.add_argument("--set", choices=("sketches", "effects", "music"), default="sketches")
    p.add_argument("--jobs", type=int, default=1)
    a = p.parse_args()
    if a.set == "effects":
        return check_effects(Path(a.dir) if a.dir else SFX_DIR, a.repeat, a.sheet)
    if not a.dir:
        p.error("--dir 을 준다")
    if a.set == "music":
        return check_music(Path(a.dir), a.repeat, a.sheet, a.jobs)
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
        if part.makja and digest(f) != digest(VOICES / part.makja.split("_")[1] / f"{part.makja}.wav"):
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


def check_effects(root, repeat, sheet_dir):
    """게임의 Audio/SFX. 순간마다의 변형이 서로 다른 바이트인지, 폴더에 목록 밖의 파일이 없는지도 본다."""
    fail, items, seen = 0, [], {}
    parts = catalog.effects()
    print(f"{'이름':32s} {'초':>5s} {'꼭대기':>6s} {'크기':>6s} {'작은':>5s} {'4k위':>5s} {'기울기':>5s}  어긋남")
    for part in parts:
        f = root / f"{part.name}.wav"
        if not f.exists():
            print(f"{part.name}: 파일 없음")
            fail += 1
            continue
        r, x = check(f, (part.group, False), False)
        hf, slope = softness(x)
        bad = list(r["bad"]) + (soft_bad(hf, slope) if part.soft else [])
        notes = part.make()[1]
        wrong = off_scale(notes, part.scale)
        if wrong:
            bad.append("음계 밖 " + " ".join(wrong))
        if part.length and not part.length[0] <= r["sec"] <= part.length[1]:
            bad.append(f"길이 {r['sec']:.1f} (범위 {part.length})")
        if part.tier not in sfx.ORDER and abs(r["lufs"] - part.target) > 0.5:
            bad.append(f"크기 {r['lufs']:.1f} (목표 {part.target})")
        same = seen.setdefault(digest(f), part.name)
        if same != part.name:
            bad.append("같은 바이트 " + same)
        mark = ("*" if part.soft else " ") + ("♪" if notes else " ")
        print(f"{part.name:32s} {r['sec']:5.2f} {r['tp']:6.2f} {r['lufs']:6.1f} {r['phone']:5.1f} {hf:5.2f} {slope:5.2f} {mark} {' '.join(bad)}")
        fail += bool(bad)
        r["name"] = part.name.replace("SFX_", "")
        items.append((part, r, x))
    print("\n층 순서 (가장 큰 0.2 초)")
    lines, n = tier_report([(q.name, q.tier, r["lufs"]) for q, r, _ in items if q.tier in sfx.ORDER], sfx.GAME_TIERS, sfx.ORDER)
    print("\n".join(lines))
    fail += n
    print("\n라이선스 목록")
    lines, n = license_report([root / f"{q.name}.wav" for q in parts], read_licenses(LICENSES))
    print("\n".join(lines))
    fail += n
    extra = sorted({f.stem for f in root.glob("*.wav")} - {q.name for q in parts})
    if extra:
        print("목록에 없는 파일: " + " ".join(extra))
        fail += len(extra)
    size = sum(r["kb"] for _, r, _ in items) / 1024
    print(f"\n{len(items)}개, {sum(r['sec'] for _, r, _ in items):.1f}초, WAV {size:.1f} MB  (* 부드러움 검사, ♪ 음계 검사)")
    if repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_sounds.py"), "--out", t], check=True, capture_output=True)
            diff = [q.name for q, _, _ in items if digest(root / f"{q.name}.wav") != digest(Path(t) / f"{q.name}.wav")]
        print(f"다시 만들기: {len(items)}개 " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if sheet_dir:
        out = Path(sheet_dir)
        out.mkdir(parents=True, exist_ok=True)
        sheet([(r, x) for q, r, x in items if "Jingle" not in q.name], out / "sheet_effects.png", cols=12, px_per_sec=170)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


def section_loudness(x, part):
    """[(구간, 전체 크기 LUFS)]. 구간 안의 짧은 토막을 다 모아 잰다 (문턱 없이)."""
    c = np.concatenate([[0.0], np.cumsum(k_power(x))])
    sections, _, _ = part.form.score()
    out = []
    for name, beat, bars, _ in sections:
        i, j = secs(part.form.seconds(beat)), secs(part.form.seconds(beat + part.form.bar * bars))
        out.append((name, -0.691 + 10 * np.log10((c[j] - c[i]) / (j - i) + 1e-12)))
    return out


AMB_HISS = 0.04   # 환경음의 8 kHz 위 몫 상한. 비와 낙엽은 원래 높은 쪽에 힘이 있다 (8.5 kHz 위는 깎았다)
AMB_OVER = 20.0   # 환경음의 꼭대기가 전체 크기보다 이만큼 넘게 튀지 않는다 (새 한 마리가 바탕을 찢지 않게)
AMB_JUMP = 10.0   # 고리 어디서도 0.4 초 크기가 다음 0.4 초에 이보다 크게 뛰지 않는다. 곡 없이 이것만 들릴 때 새가 도드라지지 않게 (S9)
UNDER_SONG = ("BGM_Amb_Festival",)  # 늘 축제 곡과 함께 나는 소리 (MusicPlan). 갑자기 뜀은 알리기만 한다
EDGE = ("Intro", "Outro")  # 높낮이 검사에서 빼는 구간 (처음과 끝은 원래 작다)


def short_term(x, win=3.0, hop=0.5):
    """3 초 토막의 크기들 (환경음이 고른지)."""
    c = np.concatenate([[0.0], np.cumsum(k_power(x))])
    w, h = secs(win), secs(hop)
    st = np.arange(0, len(c) - 1 - w, h)
    return -0.691 + 10 * np.log10((c[st + w] - c[st]) / w + 1e-12)


def largest_jump(x, win=0.4, hop=0.05):
    """이웃한 0.4 초 사이에 크기가 가장 크게 오른 양 (dB). 고리의 이음매도 지난다."""
    p = k_power(x)
    w, h = secs(win), secs(hop)
    c = np.concatenate([[0.0], np.cumsum(np.concatenate([p, p[:2 * w]]))])
    st = np.arange(0, len(p), h)
    first, second = c[st + w] - c[st], c[st + 2 * w] - c[st + w]
    return float(np.max(10 * np.log10((second + 1e-9) / (first + 1e-9))))


def _notes(index):
    return (catalog.songs() + catalog.ambiences())[index].make()[1]


def check_music(root, repeat, sheet_dir, jobs=1):
    parts = catalog.songs() + catalog.ambiences()
    pick = [i for i, q in enumerate(parts) if q.scale]
    with Pool(jobs, maxtasksperchild=1) as pool:  # 낸 음은 소리를 다시 만들어야 알 수 있다
        scored = {parts[i].name: n for i, n in zip(pick, pool.map(_notes, pick))}
    fail, items = 0, []
    print(f"{'이름':40s} {'초':>6s} {'꼭대기':>6s} {'크기':>6s} {'8k위':>7s} {'거친':>5s}  어긋남")
    for part in parts:
        f = root / "parts" / part.path
        if not f.exists():
            print(f"{part.path}: 파일 없음")
            fail += 1
            continue
        r, x = check(f, (part.group, part.loop), part.music)
        hiss, click = roughness(x)
        bad = list(r["bad"])
        if abs(r["lufs"] - part.target) > 0.5:
            bad.append(f"크기 {r['lufs']:.1f} (목표 {part.target})")
        if part.length and not part.length[0] <= r["sec"] <= part.length[1]:
            bad.append(f"길이 {r['sec']:.1f} (범위 {part.length})")
        limit = AMB_HISS if part.ambience else HISS
        if hiss > limit:
            bad.append(f"지글 {hiss:.4f}>{limit}")
        if click > CLICK:
            bad.append(f"거친 곳 {click:.3f}>{CLICK}")
        notes = scored.get(part.name, [])
        wrong = off_scale(notes, part.scale, part.tonic) if part.scale else []
        if wrong:
            bad.append("음계 밖 " + " ".join(wrong))
        if part.ambience and r["tp"] - r["lufs"] > AMB_OVER:
            bad.append(f"튀는 소리 {r['tp'] - r['lufs']:.1f} dB")
        jump = largest_jump(x) if part.ambience else 0.0
        if jump > AMB_JUMP and not any(name in str(part.path) for name in UNDER_SONG):
            bad.append(f"갑자기 뜀 {jump:.1f} dB")
        print(f"{part.path:40s} {r['sec']:6.1f} {r['tp']:6.2f} {r['lufs']:6.1f} {hiss:7.5f} {click:5.3f}  {' '.join(bad)}")
        fail += bool(bad)
        extra = []
        if part.loop:
            extra.append(f"  고리 이음매 {r['seam']:.2f} (≤1), 이음매의 높은 쪽 {r['edge']:.1f} dB (≤0)")
        if part.ambience:
            st = short_term(x)
            extra.append(f"  3 초 크기: 가장 작은 {st.min():.1f}, 10 % {np.percentile(st, 10):.1f}, 90 % {np.percentile(st, 90):.1f}, "
                         f"가장 큰 {st.max():.1f} LUFS. 0.4 초에 가장 크게 뛰는 곳 {jump:.1f} dB (≤{AMB_JUMP:.0f})")
        if part.form:
            sections, melody, prog = part.form.score()
            hit = clashes(melody, prog)
            extra.append("  긴 음의 반음 위 걸림: " + (", ".join(f"{b:.0f}박 {m}/{c}" for b, m, c in hit) if hit else "없음"))
            fail += bool(hit)
            loud = section_loudness(x, part)
            extra.append("  구간 크기: " + "  ".join(f"{n} {v:.1f}" for n, v in loud))
            body = {n: v for n, v in loud if n not in EDGE}
            if min(body, key=body.get) != part.form.quiet or max(body, key=body.get) != part.form.loud:
                extra.append(f"  ! 높낮이: {part.form.quiet} 가 가장 작고 {part.form.loud} 가 가장 커야 한다")
                fail += 1
            share = reward_clash(prog, PENTATONIC)
            extra.append("  보상 음이 화음 음의 반음 위가 되는 몫 (알림): " + ", ".join(f"{k} {v:.0%}" for k, v in share.items()))
        if extra:
            print("\n".join(extra))
        r["name"] = part.name
        items.append((part, r, x))
    tiers = [(q.name, q.tier, r["lufs"]) for q, r, _ in items if q.tier in sfx.ORDER]
    if tiers:
        print("\n징글의 층 (가장 큰 0.2 초)")
        lines, n = tier_report(tiers, sfx.TIERS, sfx.ORDER)
        print("\n".join(lines))
        fail += n
    print("\n라이선스 목록")
    lines, n = license_report([root / "parts" / q.path for q in parts], read_licenses(LICENSES))
    print("\n".join(lines))
    fail += n
    if repeat:
        with tempfile.TemporaryDirectory() as t:
            subprocess.run([sys.executable, str(HERE / "make_music.py"), "--out", t, "--no-m4a", "--jobs", str(jobs)], check=True,
                           capture_output=True)
            files = sorted((root / "parts").rglob("*.wav")) + sorted((root / "listen").glob("*.wav"))
            diff = [str(f.relative_to(root)) for f in files if digest(f) != digest(Path(t) / f.relative_to(root))]
        print(f"다시 만들기: {len(files)}개 " + ("모두 같은 바이트" if not diff else f"다름 {diff}"))
        fail += bool(diff)
    if sheet_dir:
        out = Path(sheet_dir)
        out.mkdir(parents=True, exist_ok=True)
        sheet([(r, x) for q, r, x in items if q.group == "Music"], out / "sheet_music.png", cols=1, w=1600, h=200)
        sheet([(r, x) for q, r, x in items if q.group == "Jingle"], out / "sheet_jingle.png", cols=2, w=600, h=200)
        sheet([(r, x[..., :secs(12)]) for q, r, x in items if q.group == "Ambience"], out / "sheet_ambience.png", cols=2, w=800, h=200)
    print("통과" if not fail else f"어긋난 것 {fail}")
    return 1 if fail else 0


if __name__ == "__main__":
    sys.exit(main())
