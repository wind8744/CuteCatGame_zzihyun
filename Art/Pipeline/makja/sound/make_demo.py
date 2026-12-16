"""2분 안에 들어 보는 파일 하나를 만든다. 게임에는 넣지 않는다.

  python3 make_demo.py --out <폴더>

demo.wav  음악(타이틀, 맵 넷과 막판의 층, 승패, 엔딩) → 예고와 작동 → 소품과 부딪침 → 고양이 넷 → 다시 보기·소식·연습·화면
demo.txt  무엇이 몇 초에 나오는지
실제 경기가 어떻게 들리는지는 게임의 시험 Record_RealTimeMatch_WritesWhatTheEngineMixed 가 녹음한다.
"""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import numpy as np  # noqa: E402

from dsp import SR, limit, loudness_integrated, read_wav, secs, true_peak, write_wav  # noqa: E402
from make_sounds import AUDIO  # noqa: E402

MUSIC = 10 ** (-4 / 20)  # 게임의 비율: 효과음 0.58, 음악 0.37
RUSH_PITCH = 1.0595
MAPS = (("Alley", "골목"), ("Rooftop", "옥상"), ("Market", "생선 시장"), ("Living", "거실"))
CATS = (("Hero", "주인공"), ("Mochi", "모찌"), ("Nabi", "나비"), ("Kkami", "까미"))

# (설명, [(앞 소리에서 몇 초 뒤, 소리)])
WARNINGS = (
    ("종이상자 더미: 기우뚱 → 와르르", ((0, "BoxPile_Tilt"), (0.8, "BoxPile_Collapse"))),
    ("옥상 바람: 예고 → 분다", ((0, "Wind_Warn"), (0.9, "Wind_Blow"))),
    ("장화: 예고 → 쿵쿵 → 치임", ((0, "Boot_Warn"), (0.8, "Boot_Step_01"), (0.42, "Boot_Step_02"), (0.3, "Boot_Bump_01"))),
    ("순찰 청소기: 예고 → 치임", ((0, "RobotVac_Warn"), (0.6, "Vacuum_Bump_01"))),
    ("거대 털실: 예고 → 구른다 → 치임", ((0, "GiantYarn_Warn"), (0.9, "GiantYarn_Roll"), (0.8, "GiantYarn_Bump_01"))),
)
BLOWS = (
    ("밀치기 → 가벼운 맞음 → 세게 → 모아 치기", ((0, "Shove_Dash_01"), (0.12, "Hit_Light_01"), (0.5, "Hit_Heavy_01"), (0.6, "Hit_Charge_01"))),
    ("볼링, 털 세우기, 털이 가라앉음, 튕겨 냄", ((0, "Bowl_01"), (0.6, "Grit_Burst"), (0.8, "Grit_Off"), (0.5, "Grit_Deflect_01"))),
    ("털실: 던짐, 맞음, 되받아침", ((0, "Yarn_Throw"), (0.4, "Yarn_Hit_01"), (0.4, "Yarn_Return_01"))),
    ("스프링: 놓음, 발사, 착지", ((0, "Spring_Place"), (0.5, "Spring_Launch"), (0.7, "Spring_Land"))),
    ("오이: 놓음, 화들짝. 소품이 사라짐, 청소기가 삼킴", ((0, "Cucumber_Place"), (0.4, "Cucumber_Scare"), (0.7, "Prop_Gone_01"), (0.4, "Prop_Sucked_01"))),
    ("풍선 날, 소품 다시 참", ((0, "Balloon_Fly_01"), (0.8, "Item_Refill"))),
)
SCREENS = (
    ("막판 10초의 신호, 기록을 넘음", ((0, "Rush_Start"), (0.9, "Match_Broken"))),
    ("느린 순간, 다시 보기: 되감기, 영사기, 한 방, 끝", ((0, "Slow_In"), (0.9, "Replay_In"), (0.5, "Replay_Loop"), (0.5, "Replay_Hit"), (0.9, "Replay_Out"))),
    ("결과의 북, 스티커, 발도장, 새 기록", ((0, "Race_Roll"), (1.0, "UI_Sticker_01"), (0.32, "News_Stamp"), (0.32, "News_Record"))),
    ("왕관", ((0, "News_Crown"),)),
    ("소품을 얻음", ((0, "Item_Get"),)),
    ("연습: 다음, 다시, 잘했다, 끝", ((0, "Practice_Next"), (0.5, "Practice_Retry"), (0.5, "Practice_Good_01"), (0.6, "Practice_Done"))),
    ("화면 넘김, 카드, 자막, 거절, 셋 둘 하나", ((0, "UI_Page_01"), (0.35, "UI_Card_01"), (0.35, "UI_Caption_01"), (0.3, "UI_Deny"), (0.45, "UI_Count"), (0.4, "UI_Count"), (0.4, "UI_Count"))),
)


class Reel:
    def __init__(self, seconds):
        self.buf = np.zeros((2, secs(seconds)))
        self.at = 0.2
        self.lines = []

    def note(self, text):
        self.lines.append(f"{int(self.at // 60)}:{self.at % 60:04.1f}  {text}")

    def put(self, at, x, gain=1.0):
        st = np.stack([x, x]) if x.ndim == 1 else x
        i = secs(at)
        self.buf[:, i:i + st.shape[1]] += gain * st


def faded(x, head=0.02, tail=0.35):
    y = x.copy()
    k = secs(head)
    y[..., :k] *= np.linspace(0, 1, k)
    k = secs(tail)
    y[..., -k:] *= np.linspace(1, 0, k)
    return y


def faster(x, rate):
    n = int(x.shape[1] / rate)
    t = np.arange(n) * rate
    return np.stack([np.interp(t, np.arange(x.shape[1]), c) for c in x])


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default=str(AUDIO))
    p.add_argument("--out", required=True)
    a = p.parse_args()
    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)

    def sfx(name):
        return read_wav(Path(a.dir) / "SFX" / f"SFX_{name}.wav")

    def bgm(name):
        x = read_wav(Path(a.dir) / "BGM" / f"BGM_{name}.wav")
        return np.stack([x, x]) if x.ndim == 1 else x

    reel = Reel(150)

    def song(text, x):
        reel.note(text)
        reel.put(reel.at, x, MUSIC)
        reel.at += x.shape[1] / SR + 0.1

    song("타이틀", faded(bgm("Title")[:, :secs(5)]))
    for name, korean in MAPS:
        x, layer = bgm(f"Match_{name}"), bgm(f"Rush_{name}")
        song(f"{korean}의 곡", faded(x[:, :secs(5.3)], tail=0.03))
        song(f"{korean}: 막판 10초 (층이 겹치고 반음 올라간다)", faded(faster((x + layer)[:, secs(6.7):secs(10)], RUSH_PITCH), head=0.005))
    for name, korean in (("Win_01", "이김 1"), ("Win_02", "이김 2"), ("Lose_01", "짐 1"), ("Lose_02", "짐 2")):
        song(korean, faded(bgm(name)[:, :secs(3)]))
    song("엔딩과 크레딧", faded(bgm("Ending")[:, :secs(5)]))

    def scenes(rows, gap):
        for text, sounds in rows:
            reel.note(text)
            end = reel.at
            for wait, name in sounds:
                reel.at += wait
                x = sfx(name)
                if name in ("GiantYarn_Roll", "Replay_Loop", "Race_Roll"):
                    x = faded(np.tile(x, 2)[:secs(1.0)], tail=0.05)
                reel.put(reel.at, x)
                end = max(end, reel.at + len(x) / SR)
            # 나팔 하나짜리 줄은 끝까지 듣는다
            reel.at = max(reel.at + 0.35, min(end, reel.at + (2.4 if len(sounds) == 1 else 1.1))) + gap

    scenes(WARNINGS, 0.15)
    scenes(BLOWS, 0.1)
    for cat, korean in CATS:
        reel.note(f"{korean}: 야옹, 놀람, 날아감, 힘, 하악, 좋아함, 시무룩, 골골")
        for k in ("Meow_01", "Startle_01", "Fling_01", "Effort_01", "Hiss", "Happy_01", "Sad_01", "Purr"):
            x = sfx(f"{cat}_{k}")
            if k == "Purr":
                x = faded(np.tile(x, 2)[:secs(0.9)], tail=0.1)
            reel.put(reel.at, x)
            reel.at += len(x) / SR + 0.04
        reel.at += 0.15
    scenes(SCREENS, 0.1)

    x = limit(reel.buf[:, :secs(reel.at + 0.5)], 10 ** (-1.6 / 20))
    x *= min(1.0, 10 ** (-1.1 / 20) / true_peak(x))
    write_wav(out / "demo.wav", x)
    (out / "demo.txt").write_text("\n".join(reel.lines) + "\n")
    print("\n".join(reel.lines))
    print(f"{out / 'demo.wav'}  {x.shape[1] / SR:.1f}초  꼭대기 {20 * np.log10(true_peak(x)):.1f} dBFS  {loudness_integrated(x):.1f} LUFS")


if __name__ == "__main__":
    main()
