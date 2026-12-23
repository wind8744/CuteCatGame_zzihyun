"""취향 시안 (M1 취향 결정 3, 4). 저장소에는 넣지 않는다.

  python3 make_sketches.py --out <폴더>    # 공소리 셋 (6 초), 음악색 셋 (20 초 안팎), 거실의 한 홀 (게임에 넣는 파일을 이어 붙인 것)

공소리는 셋 다 같은 두 톡이다: 가장 센 톡 (7.4 u/s) 이 3 초를 굴러 서고, 약한 톡 (4 u/s) 이 1.6 초를 굴러 선다. 바닥(마루)과 톡 소리는 같고 공만 다르다.
음악색은 셋 다 같은 가락과 화음이고 크기도 같다. 다른 것은 악기와 걸음뿐이다.
"""
import argparse
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import numpy as np  # noqa: E402

import music  # noqa: E402
from catalog import BGM_VOLUME, SFX_VOLUME  # noqa: E402
from check_sounds import grid_score, melody_report  # noqa: E402
from checks import CLICK, HISS, check, roughness, sheet  # noqa: E402
from dsp import SR, limit, master, read_wav, rng_for, secs, times, true_peak_fast, unit, write_wav  # noqa: E402
from kit import ROLL_DECEL, TOP_SPEED, ball_bell, ball_pingpong, ball_wood, floor_wood  # noqa: E402
from make_sounds import AUDIO  # noqa: E402

BALLS = (("공소리_1_방울", ball_bell, 0.5), ("공소리_2_탁구공", ball_pingpong, 0.62), ("공소리_3_나무구슬", ball_wood, 0.7))
BALL_LUFS = -20
BELL_CENTERS = (1.4, 3.4, 6.2)


def rolling(v0):
    """톡 하나의 빠르기 곡선. 허브 §6.1 의 감속 그대로."""
    return np.maximum(v0 - ROLL_DECEL * times(secs(v0 / ROLL_DECEL)), 0.0)


def ball_sketch(name, ball, gain, taps):
    r = rng_for(name)
    out = np.zeros(secs(6.0))

    def put(at, x):
        i = secs(at)
        m = min(len(x), len(out) - i)
        out[i:i + m] += x[:m]
    for at, v0, tap in ((0.25, TOP_SPEED, taps[0]), (3.85, 4.0, taps[1])):
        v = np.concatenate([rolling(v0), np.zeros(secs(0.4))])  # 선 뒤의 0.4 초는 울림이 남는 자리
        put(at, 0.9 * tap)
        put(at + 0.01, gain * unit(ball(r, v)) + 0.32 * unit(floor_wood(r, v)) * (v0 / TOP_SPEED))
    return master(out, BALL_LUFS)


def bell_mix(v):
    """방울 고리 셋의 크기. 이웃한 둘을 √ 로 섞는다 (게임이 하는 셈과 같다)."""
    w = np.zeros((3, len(v)))
    x = np.clip(np.interp(v, BELL_CENTERS, (0, 1, 2)), 0, 2)
    for k in range(3):
        w[k] = np.sqrt(np.clip(1 - np.abs(x - k), 0, 1))
    return w


def looped(x, n, speed=None):
    """고리를 n 표본 동안. speed 는 표본마다의 재생 빠르기."""
    at = np.cumsum(np.full(n, 1.0) if speed is None else speed) % len(x)
    i = at.astype(int)
    return x[i] + (x[(i + 1) % len(x)] - x[i]) * (at - i)


def one_hole(audio):
    """게임에 넣는 파일만으로 엮은 한 홀: 당기고, 톡, 벽, 느려지는 동안 가르릉, 팡, 컵, 도장, 마무리."""
    s = {f.stem: read_wav(f) for f in sorted(audio.glob("*/*.wav"))}
    total = secs(15.0)
    fx = np.zeros(total)

    def put(name, at, gain=1.0):
        x, i = s["SFX_" + name], secs(at)
        fx[i:i + len(x)] += gain * x[:total - i]
    lines = []

    def say(at, text):
        lines.append(f"{at:5.2f}  {text}")
    say(0.0, "곡 (두 층)")
    for k in range(9):
        put(f"Aim_Tick_0{k % 2 + 1}", 1.2 + 0.09 * k)
    say(1.2, "당김 눈금")
    v = np.zeros(total)
    tap, wall, slow, hit = 2.4, 3.3, 4.0, 6.0
    put("Tap_Hard_01", tap)
    say(tap, "센 톡, 방울 공이 마루를 구른다")
    speed = TOP_SPEED
    for i in range(secs(tap), secs(hit)):  # 느린 시간에는 공도 0.2 배로 간다
        rate = 0.2 if i >= secs(slow) else 1.0
        speed = max(speed - ROLL_DECEL * rate / SR, 0)
        if i == secs(wall):
            speed *= 0.8
        v[i] = speed * (0.45 if rate < 1 else 1.0)  # 느린 동안 들리는 빠르기. 뚝 떨어지지 않게 0.2 보다 덜 줄인다
    put("Wall_Bounce_01", wall, 0.8)
    say(wall, "벽")
    put("Pounce_Ready", slow - 0.05)
    say(slow, "귀 쫑긋. 느려지고, 음악은 낮은 층만 남고 가르릉이 깔린다")
    put("Pounce_Leap_01", hit)
    say(hit, "뛰기, 0.2 초 뒤 팡")
    put("Pounce_Hit_01", hit + 0.2)
    flight = secs(hit + 0.55)
    speed = 5.2
    cup = hit + 1.55
    for i in range(flight, secs(cup)):
        speed = max(speed - ROLL_DECEL / SR, 0)
        v[i] = speed
    put("Cup_In_01", cup)
    say(cup, "컵에 땡그랑")
    put("Stamp_Best", cup + 0.9)
    say(cup + 0.9, "도장 (고양이의 한 수)")
    put("Jingle_Ace", cup + 1.15)
    say(cup + 1.15, "한 번에 넣은 마무리")
    put("Shot_Rewind", 12.6)
    say(12.6, "다시 하기의 되감기")
    k = secs(0.05)
    v = np.convolve(np.pad(v, k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), "valid")
    loud = np.clip(v / TOP_SPEED, 0, 1) ** 0.7
    fx += looped(s["SFX_Roll_Wood"], total, np.clip(v / 4.0, 0.6, 1.3)) * loud
    for w, name in zip(bell_mix(v), ("Slow", "Mid", "Fast")):
        fx += looped(s[f"SFX_Bell_{name}"], total) * w * loud
    t = times(total)
    fx += looped(s["SFX_Pounce_Purr"], total) * np.interp(t, (slow, slow + 0.15, slow + 0.5, slow + 0.7, hit, hit + 0.12), (0, 1, 1, 1.4, 1.4, 0))
    layer = np.interp(t, (slow, slow + 0.12, hit + 0.2, hit + 0.6), (1, 0, 0, 1))
    dip = np.interp(t, (cup + 1.1, cup + 1.15, cup + 2.75, cup + 3.55), (1, 0.35, 0.35, 1))
    low, top = (s[f"BGM_LivingRoom_{n}"][:, :total] for n in ("Low", "Top"))
    bed = (low + top * layer) * dip * np.interp(t, (0, 0.4, 14.0, 15.0), (0, 1, 1, 0))
    return limit(SFX_VOLUME * fx + BGM_VOLUME * bed, 10 ** (-1.6 / 20)), lines


def save(out, name, x):
    """들을 m4a 를 만든다. WAV 는 검사에 쓰고 지운다 (디스크)."""
    wav = out / f"{name}.wav"
    write_wav(wav, x)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(wav), "-c:a", "aac", "-b:a", "192k", "-map_metadata", "-1", str(out / f"{name}.m4a")], check=True)
    return wav


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", required=True)
    p.add_argument("--audio", default=str(AUDIO))
    a = p.parse_args()
    out, audio = Path(a.out), Path(a.audio)
    out.mkdir(parents=True, exist_ok=True)
    fail, balls, songs = 0, [], []
    taps = [read_wav(audio / "SFX" / f"SFX_Tap_{n}_01.wav") for n in ("Hard", "Mid")]
    for name, ball, gain in BALLS:
        wav = save(out, name, ball_sketch(name, ball, gain, taps))
        r, x = check(wav, (name, False), False)
        print(f"{name}: {r['sec']:.1f}초, 꼭대기 {r['tp']:.2f}, 크기 {r['lufs']:.1f} {' '.join(r['bad'])}")
        balls.append(({**r, "name": ball.__name__}, x))  # 그림의 글꼴에 한글이 없다
        fail += bool(r["bad"])
        wav.unlink()
    for name, (fn, beat) in music.SKETCHES.items():
        x, _ = fn()
        wav = save(out, name, x)
        r, x = check(wav, (name, False), True)
        hiss, click = roughness(x)
        lift, scale = grid_score(x[:, :beat * 28].mean(axis=0), beat)
        bad = r["bad"] + (["지글거림"] if hiss > HISS else []) + (["거친 곳"] if click > CLICK else [])
        print(f"{name}: {r['sec']:.1f}초, {60 * SR / beat:.0f} BPM, 꼭대기 {r['tp']:.2f}, 크기 {r['lufs']:.1f}, 박 {lift:.1f}배/{scale:.3f}, 8 kHz 위 {hiss:.4f}, 거친 곳 {click:.2f} {' '.join(bad)}")
        songs.append(({**r, "name": fn.__name__}, x))
        fail += bool(bad)
        wav.unlink()
    line, n = melody_report(music.tune(music.A_CLOSE), music.progression(music.A_CHORDS_CLOSE), "세 시안의 가락")
    print(line)
    x, lines = one_hole(audio)
    save(out, "거실_한홀_이어듣기", x).unlink()
    (out / "거실_한홀_이어듣기.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"거실_한홀_이어듣기: {x.shape[-1] / SR:.1f}초, 꼭대기 {20 * np.log10(true_peak_fast(x)):.2f}")
    sheet(balls, out / "그림_공소리.png", cols=1, w=1200, h=240)
    sheet(songs, out / "그림_음악색.png", cols=1, w=1400, h=260)
    sheet([({"name": "one hole", "sec": x.shape[-1] / SR}, x)], out / "그림_한홀.png", cols=1, w=1500, h=300)
    print("통과" if not fail + n else "어긋난 것 있음")
    return 1 if fail + n else 0


if __name__ == "__main__":
    sys.exit(main())
