"""M10e S7 의 곡·징글·환경음을 만든다. 게임 폴더에는 아무것도 넣지 않는다 (들여오기는 S9).

  python3 make_music.py --out <폴더>              # parts/{Music,Jingle,Ambience}/ 에 wav, listen/ 에 들어 볼 것 (m4a, 시간표 txt)
  python3 make_music.py --out <폴더> --no-m4a     # 재현 비교용 (m4a 는 인코더가 바이트를 정한다)
  python3 make_music.py --out <폴더> --only Summer # 이름에 이 글이 든 것만 (곡을 고칠 때). listen/ 은 만들지 않는다
  --jobs N   한 번에 만드는 수 (기본 1). 소리마다 씨앗이 제 이름이라 몇으로 나눠도 같은 바이트다.
             곡 하나가 1–2 GB 를 쓰므로 Unity 가 함께 돌 때는 1 로 둔다

listen/ 에 내는 것
  <곡 이름>.m4a, .txt    곡 12 (m4a 160k) 와 구간 시간표
  S7_Overview           전체를 한 번에 훑는 릴: 곡마다 앞 35 초, 징글 전부, 환경음 각 10 초. 게임의 막대 비율대로 곡과 환경음은
                        효과음 (징글) 보다 4 dB 작다
  Spring_Morning        게임의 아침 차례: 아침 징글, 1 초 뒤 곡이 1.5 초에 들어온다
  Spring_WithRewards    봄 곡 위에 보상 소리 (Q1 C 색). 중간 층은 곡을 −3 dB, 큰 층은 −8 dB 비켜 준다 (§3.5)
"""
import argparse
import subprocess
import sys
from multiprocessing import Pool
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
LISTEN = {
    "BGM_Day_Spring": ("1:40 의 B' 에서 피리 두 줄과 셰이커가 가장 크게 올라오는 곳이 시끄럽지 않은가",
                       "1:10 의 C (새 선율) 와 1:30 의 쉼이 지루하지 않고 쉬어 가는 느낌인가. 쉼의 칼림바는 아침 징글의 선율이다"),
    "BGM_Day_Summer": ("손 북과 엇박 우쿨렐레가 들떠서 쉬는 마을에 너무 바쁘지 않은가 (Light 와 견주어)",),
    "BGM_Day_Autumn": ("절뚝이는 박 (8분 둘을 2:1) 과 7화음이 봄·여름과 다른 어른스러운 가을로 들리는가",
                       "클라리넷 같은 관 (B, B') 이 장난감처럼 들리지 않는가"),
    "BGM_Day_Winter": ("패드가 숨 쉬는 느린 곡이 졸리기보다 포근한가. 방울이 귀를 찌르지 않는가",),
    "BGM_Day_Rain": ("슬프지 않은가 (장조, 창가의 아침). 빗방울 칼림바가 곡의 음과 어울리는가",),
    "BGM_Evening": ("세 박 왈츠의 쿵 짝 짝이 노을과 어울리는가. 낮은 활 줄 (B) 이 첼로처럼 들리는가",),
    "BGM_Festival": ("되풀이된다. 손뼉·탬버린이 들뜨되 귀가 피곤하지 않은가. 되감기는 곳 (끝 → 0:00) 이 이어지는가",),
    "BGM_Title": ("1:20 마다 되풀이된다. 주제 선율을 오르골이 처음 들려주는 첫인상인가",),
}


def clock(t):
    return f"{int(t // 60)}:{t % 60:04.1f}"


def timeline(part):
    form = part.form
    sections, _, _ = form.score()
    end = form.seconds(form.total)
    head = (f"{part.name}  고리: {clock(end)} 뒤 처음으로 돌아간다" if form.loop
            else f"{part.name}  {clock(end)} 에 마지막 마디가 끝나고 울림이 {form.tail} 초")
    lines = [head, ""]
    for name, beat, bars, _ in sections:
        lines.append(f"{clock(form.seconds(beat))}  {name:5s} {bars:2d}마디  {form.text(part.arrangement, name)}")
    base = part.name.replace("_Full", "").replace("_Light", "")
    return lines + ["", "들어볼 곳"] + [f"- {t}" for t in LISTEN.get(base, ())]


def _make(index):
    """병렬 일꾼: index 째 소리를 만든다 (부분은 람다를 들고 있어 넘길 수 없다)."""
    part = (catalog.songs() + catalog.ambiences())[index]
    return part.make()[0]


def render(out, only="", jobs=1):
    parts = catalog.songs() + catalog.ambiences()
    pick = [i for i, p in enumerate(parts) if only in p.name]
    made = {}
    with Pool(jobs, maxtasksperchild=1) as pool:
        for i, x in zip(pick, pool.imap(_make, pick)):
            p = parts[i]
            path = out / "parts" / p.path
            path.parent.mkdir(parents=True, exist_ok=True)
            write_wav(path, x)
            made[p.name] = (p, path)
            print(f"{p.path}: {x.shape[-1] / SR:.1f}초", flush=True)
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
    return finish_reel(reel, out / "Spring_Morning", title, use_m4a, BITRATE, fast_peak=True)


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
    return finish_reel(reel, out / "Spring_WithRewards", title, use_m4a, BITRATE, fast_peak=True)


OVERVIEW_SONGS = ("BGM_Title", "BGM_Day_Spring_Full", "BGM_Day_Summer_Full", "BGM_Day_Autumn_Full", "BGM_Day_Winter_Full",
                  "BGM_Day_Rain", "BGM_Evening", "BGM_Festival")
SONG_CUT, AMB_CUT, GAP = 35.0, 10.0, 1.2
KEYS = {0: "C", 5: "F", 7: "G"}


def _stereo(x):
    return x if x.ndim == 2 else np.stack([x, x])


def _cut(x, seconds, head=0.0, tail=1.5):
    y = _stereo(x)[:, :secs(seconds)].copy()
    if head:
        k = secs(head)
        y[:, :k] *= np.linspace(0, 1, k)
    k = secs(tail)
    y[:, -k:] *= np.linspace(1, 0, k) ** 1.5
    return y


def overview(made, out, use_m4a):
    """전체를 한 번에: 곡마다 앞 35 초 (Full), 징글 전부, 환경음 각 10 초."""
    jingle_names = [n for n, *_ in catalog.JINGLES]
    amb_names = [n for n, _ in catalog.ambience.AMBIENCES]
    total = len(OVERVIEW_SONGS) * (SONG_CUT + GAP) + sum(read_wav(made[n][1]).shape[-1] / SR + GAP for n in jingle_names) \
        + len(amb_names) * (AMB_CUT + GAP) + 6
    reel = Reel(total)
    reel.at = 0.5
    reel.note("== 곡 (앞 35 초, Full 편곡. 곡은 효과음보다 4 dB 작게) ==")
    for name in OVERVIEW_SONGS:
        part, path = made[name]
        f = part.form
        firsts = " · ".join(f"{s[0]} {clock(f.seconds(s[1]))}" for s in f.score()[0] if f.seconds(s[1]) < SONG_CUT)
        reel.note(f"{name}  ({KEYS[part.tonic]} 장조, {getattr(f, 'bpm', 96)} BPM{', 고리' if f.loop else ''}). 구간: {firsts}")
        reel.put(reel.at, _cut(read_wav(path), SONG_CUT), MUSIC)
        reel.at += SONG_CUT + GAP
    reel.note("== 징글 (효과음 막대, 층의 크기 그대로) ==")
    for name in jingle_names:
        part, path = made[name]
        x = _stereo(read_wav(path))
        reel.note(f"{name}  ({part.tier} 층 {part.target}, {x.shape[-1] / SR:.1f} 초)")
        reel.put(reel.at, x)
        reel.at += x.shape[-1] / SR + GAP
    reel.note("== 환경음 (각 10 초, 파일 −28 LUFS 를 음악 막대 비율로) ==")
    for name in amb_names:
        reel.note(name + ("  (모노, 물가까지의 거리로 크기가 바뀐다)" if name.endswith("Water") else ""))
        reel.put(reel.at, _cut(read_wav(made[name][1]), AMB_CUT, head=0.8, tail=1.2), MUSIC)
        reel.at += AMB_CUT + GAP
    title = ("M10e S7 전체 훑기: 곡 8 (앞 35 초), 징글 10, 환경음 12 (각 10 초). 크기는 게임의 막대 비율 (곡·환경음은 효과음보다 4 dB 작다).\n"
             "곡의 Light 편곡과 곡의 끝까지는 listen/ 의 곡 파일로 듣는다")
    return finish_reel(reel, out / "S7_Overview", title, use_m4a, BITRATE, fast_peak=True)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", required=True)
    p.add_argument("--no-m4a", action="store_true")
    p.add_argument("--only", default="")
    p.add_argument("--jobs", type=int, default=1)
    a = p.parse_args()
    out = Path(a.out)
    made = render(out, a.only, a.jobs)
    if a.only:
        return
    listen = out / "listen"
    listen.mkdir(parents=True, exist_ok=True)
    for name, (part, path) in made.items():
        if part.group != "Music":
            continue
        if not a.no_m4a:
            m4a(path, listen / f"{name}.m4a")
        (listen / f"{name}.txt").write_text("\n".join(timeline(part)) + "\n")
    for fn in (morning_sequence, with_rewards, overview):
        x, tp, lufs = fn(made, listen, not a.no_m4a)
        print(f"{fn.__name__}: {x.shape[1] / SR:.1f}초  꼭대기 {tp:.1f} dBFS  {lufs:.1f} LUFS")


if __name__ == "__main__":
    main()
