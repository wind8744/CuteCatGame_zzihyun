"""M10e S7 의 완성 곡을 만든다 (지금은 봄 곡 두 편곡과 봄 아침 징글). 게임 폴더에는 아무것도 넣지 않는다.

  python3 make_music.py --out <폴더>            # parts/Music/ 에 곡과 징글 (wav), listen/ 에 들어 볼 것 (m4a, 시간표 txt)
  python3 make_music.py --out <폴더> --no-m4a   # 재현 비교용 (m4a 는 인코더가 바이트를 정한다)

listen/ 에 내는 것
  BGM_Day_Spring_Full, BGM_Day_Spring_Light, SFX_Jingle_Morning_Spring   파일 그대로 (m4a 160k) 와 구간 시간표 txt
  Spring_Morning       게임의 아침 차례: 아침 징글, 1 초 뒤 곡이 1.5 초에 들어온다. 곡은 막대 비율대로 효과음보다 4 dB 작다
  Spring_WithRewards   곡 위에 보상 소리 (Q1 C 색) 를 얹는다. 중간 층은 곡을 −3 dB, 큰 층은 −8 dB 비켜 준다 (§3.5)
"""
import argparse
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import numpy as np  # noqa: E402

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import catalog  # noqa: E402
import sfx  # noqa: E402
import spring  # noqa: E402
from dsp import SR, read_wav, secs, write_wav  # noqa: E402
from reel import Reel, finish_reel  # noqa: E402

MUSIC = 10 ** (-4 / 20)  # 게임의 막대 비율: 효과음 0.58, 음악 0.37
BITRATE = 160000
DUCK = {"Mid": -3.0, "Big": -8.0}  # 곡을 눌러 주기 (§3.5), 되돌아오기 1 초
LISTEN = ("Full: 1:40 의 B' 에서 피리 두 줄과 셰이커가 가장 크게 올라오는 곳이 시끄럽지 않은가",
          "Full·Light: 1:10 의 C (새 선율) 와 1:30 의 쉼이 지루하지 않고 쉬어 가는 느낌인가. 쉼의 칼림바는 아침 징글의 선율이다",
          "Spring_WithRewards: 0:18 의 이어 거두기 여섯 음과 1:53 의 큰 징글이 곡과 부딪치지 않는가 (둘 다 G 화음 위다)")


def clock(t):
    return f"{int(t // 60)}:{t % 60:04.1f}"


def timeline(part):
    sections, _, _ = part.score()
    lines = [f"{part.name}  {clock(part.seconds(spring.TOTAL))} 에 마지막 마디가 끝나고 울림이 {spring.TAIL} 초", ""]
    light = part.name.endswith("_Light")
    for name, beat, bars, text in sections:
        text = spring.LIGHT_TEXT[name] if light else text
        lines.append(f"{clock(part.seconds(beat))}  {name:5s} {bars:2d}마디  {text}")
    return lines


def render(out):
    made = {}
    for p in catalog.songs():
        x, _ = p.make()
        path = out / "parts" / p.path
        path.parent.mkdir(parents=True, exist_ok=True)
        write_wav(path, x)
        made[p.name] = (p, path)
    return made


def m4a(src, dst):
    subprocess.run(["afconvert", "-f", "m4af", "-d", "aac", "-b", str(BITRATE), "-q", "127", str(src), str(dst)], check=True)


def morning_sequence(made, out, use_m4a):
    jingle = read_wav(made["SFX_Jingle_Morning_Spring"][1])
    song = read_wav(made["BGM_Day_Spring_Full"][1])
    reel = Reel(jingle.shape[1] / SR + song.shape[1] / SR + 4)
    reel.at = 0.5
    reel.note("아침 징글 (봄)")
    reel.put(reel.at, jingle)
    reel.at += jingle.shape[1] / SR + 1.0
    fade = np.ones(song.shape[1])
    k = secs(1.5)
    fade[:k] = np.linspace(0, 1, k)
    reel.note("징글이 끝나고 1 초 뒤 BGM_Day_Spring_Full 이 1.5 초에 들어온다 (곡의 시간은 이 줄에서 0:00)")
    start = reel.at
    for name, beat, _, text in spring.score()[0]:
        reel.at = start + spring.seconds(beat)
        reel.note(f"  {name}: {text}")
    reel.put(start, song * fade, MUSIC)
    reel.at = start + song.shape[1] / SR
    title = "게임의 아침 차례: 아침 징글 → 1 초 → 봄 곡 (Full). 곡은 효과음보다 4 dB 작다 (음악 막대 0.37 : 효과음 0.58)"
    return finish_reel(reel, out / "Spring_Morning", title, use_m4a, BITRATE)


REWARDS = (  # (곡의 박, 소리 이름들, 설명). 박은 일부러 G·Em 화음 (B 가 있어 C 가 반음 위가 된다) 위에 많이 둔다
    (28, [f"SFX_Farm_Harvest_{i:02d}" for i in range(1, 7)], "이어 거두기 여섯 칸 (C D E G A C), A 의 넷째 마디 G 화음 위"),
    (56, ["SFX_Fish_Catch_01"], "잡기 (중간 층, 곡 −3 dB), B 의 Em7 위"),
    (88, ["SFX_Quest_Deliver"], "납품 (중간 층), A' 의 F 화음 위"),
    (116, ["SFX_UI_Tap_01", "SFX_UI_Tap_02"], "단추 둘, C 의 Fmaj7 위"),
    (148, [f"SFX_Farm_Harvest_{i:02d}" for i in range(1, 4)], "이어 거두기 셋, 쉼 (조용한 곳)"),
    (180, ["SFX_Jingle_Big"], "큰 징글 (큰 층, 곡 −8 dB), B' 의 G 화음 위"),
    (196, ["SFX_UI_SoftNo_01"], "거절, A'' 의 Am 위"),
    (208, ["SFX_Farm_Water_01", "SFX_Farm_Water_02"], "물 주기 둘, A'' 의 C 위"),
)


def with_rewards(made, out, use_m4a):
    song = read_wav(made["BGM_Day_Spring_Full"][1])
    reel = Reel(song.shape[1] / SR + 2)
    start = 0.5
    gain = np.zeros(song.shape[1])  # 곡을 눌러 주는 dB
    for beat, names, text in REWARDS:
        at = start + spring.seconds(beat)
        reel.at = at
        reel.note(text)
        for k, name in enumerate(names):
            e = sfx.SFX[("C", name)]
            x, _ = sfx.render(e)
            t = at + k * (0.42 if "Harvest" in name else 0.45)
            reel.put(t, x)
            if e["tier"] in DUCK:
                a, b = secs(t - start), secs(t - start + x.shape[-1] / SR)
                d = np.zeros(song.shape[1])
                d[a:b] = DUCK[e["tier"]]
                r = min(secs(1.0), len(d) - b)
                d[b:b + r] = DUCK[e["tier"]] * np.linspace(1, 0, r)
                k_ = secs(0.08)
                d[a:a + k_] = DUCK[e["tier"]] * np.linspace(0, 1, k_)
                gain = np.minimum(gain, d)
    reel.put(start, song * 10 ** (gain / 20), MUSIC)
    reel.at = start + song.shape[1] / SR
    title = ("봄 곡 (Full) 위에 보상 소리 (효과음 C 색). 크기는 게임의 막대 비율, 중간 층은 곡을 −3 dB, 큰 층은 −8 dB 비켜 준다.\n"
             "곡은 C 장조, 보상 음은 C 장조 5음이라 조는 같다. G·Em 화음 위의 C 만 반음 위가 된다 (가장 거칠 수 있는 곳을 골라 얹었다)")
    return finish_reel(reel, out / "Spring_WithRewards", title, use_m4a, BITRATE)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", required=True)
    p.add_argument("--no-m4a", action="store_true")
    a = p.parse_args()
    out = Path(a.out)
    made = render(out)
    listen = out / "listen"
    listen.mkdir(parents=True, exist_ok=True)
    for name, (part, path) in made.items():
        if not a.no_m4a:
            m4a(path, listen / f"{name}.m4a")
        if part.score:
            (listen / f"{name}.txt").write_text("\n".join(timeline(part) + ["", "들어볼 곳"] + [f"- {t}" for t in LISTEN]) + "\n")
        print(f"{part.path}: {read_wav(path).shape[-1] / SR:.1f}초")
    for fn in (morning_sequence, with_rewards):
        x, tp, lufs = fn(made, listen, not a.no_m4a)
        print(f"{fn.__name__}: {x.shape[1] / SR:.1f}초  꼭대기 {tp:.1f} dBFS  {lufs:.1f} LUFS")


if __name__ == "__main__":
    main()
