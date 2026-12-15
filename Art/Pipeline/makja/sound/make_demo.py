"""들어 보는 파일을 만든다. 게임에는 넣지 않는다.

  python3 make_demo.py --alt <둘째 안을 만든 폴더> --out <폴더>

demo_recommended.wav  한 판을 줄인 장면 + 추천 음악 (장난감 브라스와 칩튠)
demo_alt.wav          같은 장면 + 둘째 안 음악 (리코더와 멜로디언 학예회). 효과음은 같다
demo_tour.wav         장면에 안 나온 것들: 고양이 넷, 소품, 맵 장치, 나머지 음악의 앞부분
"""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import numpy as np  # noqa: E402

from dsp import SR, limit, read_wav, secs, true_peak, write_wav  # noqa: E402
from make_sounds import AUDIO  # noqa: E402

GO = 1.7
BAR = 4 * 18375 / SR

# (초, 소리) — 땅! 부터 센다. 주인공이 달리고 나비와 모찌가 막는다
SCENE = [
    (-1.7, "UI_Start"), (-1.1, "Match_Ready"), (0, "Match_Go"),
    (0.9, "Nabi_Meow_02"), (1.6, "Shove_Dash_01"), (1.6, "Hero_Effort_01"), (1.95, "Shove_Whiff_01"),
    (3.0, "Shove_Dash_02"), (3.0, "Nabi_Effort_01"), (3.1, "Hit_Light_01"), (3.2, "Hero_Startle"), (3.55, "Wall_Bounce_01"), (3.75, "Grit_Step1"), (4.15, "Cat_GetUp_01"),
    (4.9, "Charge_Build_01"), (5.3, "Charge_Ready"), (5.8, "Shove_Dash_03"), (5.8, "Hero_Effort_02"), (5.92, "Hit_Charge_01"), (6.03, "Nabi_Fling"), (6.55, "Wall_Slam_01"), (7.0, "Sparrow_02"),
    (7.7, "Cucumber_Place"), (8.4, "Mochi_Meow_01"), (9.0, "Cucumber_Scare"), (9.05, "Hero_Startle"), (9.5, "Grit_Step2"),
    (10.2, "Shove_Dash_04"), (10.2, "Mochi_Effort_01"), (10.25, "Shove_Dash_01"), (10.36, "Clash_01"),
    (11.2, "Yarn_Throw"), (11.6, "Yarn_Bounce_01"), (11.9, "Yarn_Hit_01"), (12.0, "Mochi_Startle"),
    (12.7, "Shove_Dash_02"), (12.82, "Hit_Heavy_02"), (12.9, "Mochi_Fling"), (13.3, "BoxPile_Collapse"), (14.1, "Crowd_Confetti"),
    (14.9, "Shove_Dash_03"), (15.02, "Hit_Light_03"), (15.2, "Grit_Step3"), (15.6, "Grit_Burst"),
    (16.6, "Shove_Dash_01"), (16.6, "Nabi_Effort_02"), (16.72, "Grit_Deflect_01"), (16.8, "Nabi_Fling"), (17.4, "Wall_Slam_03"),
    *[(18.0 + 0.714 * k, f"Match_Tick_0{1 + k % 2}") for k in range(5)],
    (18.3, "Shove_Dash_04"), (18.42, "Hit_Heavy_04"), (18.95, "Wall_Slam_02"), (19.6, "Shove_Dash_02"), (19.9, "Shove_Whiff_02"), (20.4, "Mochi_Sad"),
    (9 * BAR + 5 * 4 * 15750 / SR, "Match_Finish"), (9 * BAR + 5 * 4 * 15750 / SR + 0.5, "Hero_Happy"),
]
MUSIC_LEVEL = 10 ** (-4 / 20)  # 게임에서 음악 줄을 효과음보다 이만큼 낮추기를 권한다


def put(buf, at, x, gain=1.0):
    i = secs(at)
    st = np.stack([x, x]) if x.ndim == 1 else x
    m = min(st.shape[1], buf.shape[1] - i)
    if m > 0:
        buf[:, i:i + m] += gain * st[:, :m]


def cut(x, n, fade=0.02):
    """고리를 이어 n 표본만큼 자르고 끝을 여민다."""
    reps = -(-n // x.shape[1])
    y = np.tile(x, reps)[:, :n].copy()
    k = secs(fade)
    y[:, -k:] *= np.linspace(1, 0, k)
    return y


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default=str(AUDIO))
    p.add_argument("--alt", required=True)
    p.add_argument("--out", required=True)
    a = p.parse_args()
    out, alt = Path(a.out), Path(a.alt)
    out.mkdir(parents=True, exist_ok=True)

    def sfx(name):
        return read_wav(Path(a.dir) / "SFX" / f"SFX_{name}.wav")

    def bgm(name):
        root = alt if name.startswith("ALT") else Path(a.dir)
        return read_wav(root / "BGM" / f"{name}.wav")

    def save(name, buf):
        x = limit(buf, 10 ** (-1.6 / 20))
        x *= min(1.0, 10 ** (-1.1 / 20) / true_peak(x))
        write_wav(out / name, x)
        print(f"{out / name}  {x.shape[1] / SR:.1f}초")

    finish = 9 * BAR + 5 * 4 * 15750 / SR
    for name, main_, rush, win in (("demo_recommended.wav", "BGM_Match_A", "BGM_Match_Rush", "BGM_Win"), ("demo_alt.wav", "ALT_Match_A", None, "ALT_Win")):
        buf = np.zeros((2, secs(GO + finish + 6.2)))
        if rush:
            put(buf, GO, cut(bgm(main_), secs(9 * BAR)), MUSIC_LEVEL)
            put(buf, GO + 9 * BAR, cut(bgm(rush), secs(finish - 9 * BAR)), MUSIC_LEVEL)
        else:
            put(buf, GO, cut(bgm(main_), secs(finish)), MUSIC_LEVEL)
        for at, s in SCENE:
            put(buf, GO + at, sfx(s))
        put(buf, GO + finish + 1.3, bgm(win), 10 ** (-2 / 20))
        save(name, buf)

    tour, at = [], 0.3
    for c in ("Hero", "Mochi", "Nabi", "Kkami"):
        for k in ("Meow_01", "Meow_02", "Meow_03", "Happy", "Sad", "Startle", "Hiss", "Purr"):
            x = sfx(f"{c}_{k}")
            tour.append((at, x, 1.0))
            at += len(x) / SR + 0.22
        at += 0.5
    for k in ("Box_PutOn", "Box_Block_01", "Box_Burst", "Spring_Place", "Spring_Launch", "Spring_Land", "Vacuum_Start", "Vacuum_Loop", "Vacuum_Bump_01", "Vacuum_Stop",
              "BoxPile_Tilt", "Wind_Warn", "Wind_Blow", "Boot_Warn", "Boot_Step_01", "Boot_Step_02", "RobotVac_Warn", "Cat_Fall", "Cat_Return", "Match_TimeUp", "Match_Win", "Match_Lose",
              "UI_Tap", "UI_Back", "UI_Deny", "UI_Sticker_01", "UI_Sticker_02"):
        x = sfx(k)
        tour.append((at, x, 1.0))
        at += len(x) / SR + 0.2
    at += 0.6
    for m, d in (("BGM_Title", 17.07), ("BGM_Match_B", 26.67), ("BGM_Ending", 16.0), ("BGM_Lose", 0)):
        x = bgm(m)
        x = cut(x, secs(d), 0.6) if d else x
        tour.append((at, x, 0.8))
        at += x.shape[1] / SR + 0.5
    buf = np.zeros((2, secs(at)))
    for t, x, g in tour:
        put(buf, t, x, g)
    save("demo_tour.wav", buf)


if __name__ == "__main__":
    main()
