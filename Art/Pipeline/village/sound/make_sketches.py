"""M10e 시안 릴 셋을 만든다. 게임 폴더에는 아무것도 넣지 않는다.

  python3 make_sketches.py --out <폴더>            # parts/ 에 조각, reels/ 에 릴 셋 (wav, m4a, 시간표 txt)
  python3 make_sketches.py --out <폴더> --no-m4a   # 재현 비교용 (m4a 는 인코더가 바이트를 정한다)

Q1_effects  같은 여덟 순간을 A·B·C 세 색으로, 이어서 네 순간을 A→B→C 로 나란히
Q2_music    아침 징글과 봄 주제 40 초를 A·B 두 결로 (곡은 게임의 막대 비율대로 효과음보다 4 dB 작게)
Q3_voices   고양이 넷 × (인사, 브릅, 기쁨, 투정) 을 A·B 로, 끝에 하품
구간 앞의 낮은 '봉' 은 안의 번호다 (한 번 A, 두 번 B, 세 번 C).
"""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import numpy as np  # noqa: E402

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import catalog  # noqa: E402
import voices  # noqa: E402
from dsp import SR, lowpass, master, modal, read_wav, secs, write_wav  # noqa: E402
from reel import Reel, finish_reel  # noqa: E402

MUSIC = 10 ** (-4 / 20)  # 게임의 막대 비율: 효과음 0.58, 음악 0.37
NAMES = {"A": "부드러운 실물", "B": "맑은 장난감", "C": "섞음 (추천)"}
MOMENTS = (("단추 (두 변형)", ("SFX_UI_Tap_01", "SFX_UI_Tap_02")), ("창 열기", ("SFX_UI_Open",)),
           ("이어 거두기 셋 (도, 레, 미)", ("SFX_Farm_Harvest_01", "SFX_Farm_Harvest_02", "SFX_Farm_Harvest_03")),
           ("물 주기", ("SFX_Farm_Water_01",)), ("잡기", ("SFX_Fish_Catch_01",)), ("납품", ("SFX_Quest_Deliver",)),
           ("거절", ("SFX_UI_SoftNo_01",)), ("넓히기 (큰 징글)", ("SFX_Jingle_Big",)))
SIDE = (2, 4, 6, 7)  # 나란히 다시 듣는 순간: 이어 거두기, 잡기, 거절, 넓히기
CHAIN_GAP = 0.42  # 이어 거두기의 간격 (1 초 안)


def marker(count):
    """구간 번호: 낮고 둥근 봉. 내용의 소리와 헷갈리지 않게 G3 사인에 가깝다."""
    n = secs(0.25)
    one = modal(n, [(196, 0.07, 1.0), (392, 0.03, 0.15)], attack=0.008)
    out = np.zeros(secs(0.22 * (count - 1)) + n)
    for k in range(count):
        out[secs(0.22 * k):secs(0.22 * k) + n] += one
    return master(lowpass(out, 1500), -30)


def render_parts(out):
    rows = []
    for p in catalog.parts():
        x, notes = p.make()
        path = out / "parts" / p.path
        path.parent.mkdir(parents=True, exist_ok=True)
        write_wav(path, x)
        rows.append(p.path)
    return rows


def q1(parts, out, m4a):
    reel = Reel(200)
    reel.at = 0.3

    def play(color, names, gap):
        end = reel.at
        for k, name in enumerate(names):
            if k:
                reel.at += CHAIN_GAP if "Harvest" in name else 0.45
            x = read_wav(parts / f"Q1_{color}" / f"{name}.wav")
            reel.put(reel.at, x)
            end = max(end, reel.at + x.shape[-1] / SR)
        reel.at = max(end, reel.at + 0.5) + gap

    for i, color in enumerate("ABC"):
        reel.note(f"[{color}] {NAMES[color]}  (봉 {i + 1}번)")
        reel.put(reel.at, marker(i + 1))
        reel.at += 0.22 * i + 0.9
        for text, names in MOMENTS:
            reel.note(f"  {color} {text}")
            play(color, names, 0.55)
        reel.at += 0.8
    reel.note("나란히: 같은 순간을 A → B → C")
    reel.at += 0.4
    for j in SIDE:
        text, names = MOMENTS[j]
        for color in "ABC":
            reel.note(f"  {text} {color}")
            play(color, names, 0.35)
        reel.at += 0.5
    title = ("Q1 효과음의 색. A 부드러운 실물 / B 맑은 장난감 / C 섞음 (추천: 손일은 실물, 보상과 UI 는 맑은 종)\n"
             "들어볼 곳: 이어 거두기 셋이 한 칸씩 오르는 맛, 거절이 부저가 아니라 '흠' 으로 들리는가, 넓히기 징글이 크거나 길지 않은가, 단추가 둔하지 않은가")
    return finish_reel(reel, out / "Q1_effects", title, m4a)


def q2(parts, out, m4a):
    reel = Reel(200)
    reel.at = 0.3
    names = {"A": "오르골·칼림바", "B": "따뜻한 소편성 (추천)"}
    for i, kind in enumerate("AB"):
        reel.note(f"[{kind}] {names[kind]}  (봉 {i + 1}번)")
        reel.put(reel.at, marker(i + 1))
        reel.at += 0.22 * i + 0.9
        reel.note(f"  {kind} 아침 징글")
        x = read_wav(parts / f"Q2_{kind}" / "SFX_Jingle_Morning.wav")
        reel.put(reel.at, x)
        reel.at += x.shape[-1] / SR + 0.8
        reel.note(f"  {kind} 봄 주제 (앞 여덟 마디, 뒤 여덟 마디는 {'칼림바가 선율' if kind == 'A' else '피리가 선율, 일렉트릭 피아노가 들어옴'})")
        x = read_wav(parts / f"Q2_{kind}" / "BGM_Day_Spring.wav")
        reel.put(reel.at, x, MUSIC)
        reel.at += x.shape[-1] / SR + 1.2
    reel.note("아침 징글을 A → B 로 다시")
    for kind in "AB":
        x = read_wav(parts / f"Q2_{kind}" / "SFX_Jingle_Morning.wav")
        reel.put(reel.at, x)
        reel.at += x.shape[-1] / SR + 0.5
    title = ("Q2 곡의 결. A 오르골·칼림바 / B 따뜻한 소편성 (추천: 칼림바, 우쿨렐레, 일렉트릭 피아노, 둥근 저음, 셰이커, 피리)\n"
             "들어볼 곳: A 를 2분 넘게 들어도 괜찮을지, B 의 우쿨렐레와 저음이 선율을 덮지 않는지, 아침 징글을 매일 들어도 괜찮을지")
    return finish_reel(reel, out / "Q2_music", title, m4a)


def q3(parts, out, m4a):
    reel = Reel(200)
    reel.at = 0.3
    def level(style, kind):
        """A 는 냥막자 크기의 파일을 마을의 작은 층 (−22) 으로 낮춰 튼다. 게임에서는 cue 의 음량이 할 일이다."""
        return 1.0 if style == "B" else 10 ** ((voices.VILLAGE_TARGET - next(k[4] for k in voices.KINDS if k[0] == kind)) / 20)

    kinds = [k for k in voices.KINDS if k[0] != "Yawn"]
    for cat, korean in voices.ROSTER:
        for i, style in enumerate("AB"):
            reel.note(f"{korean} {style}: " + ", ".join(k[3] for k in kinds) + f"  (봉 {i + 1}번)")
            reel.put(reel.at, marker(i + 1))
            reel.at += 0.22 * i + 0.7
            for kind, _, j, _, _ in kinds:
                x = read_wav(parts / f"Q3_{style}" / f"{voices.file_name(cat, kind, j)}.wav")
                reel.put(reel.at, x, level(style, kind))
                reel.at += x.shape[-1] / SR + 0.38
            reel.at += 0.5
        reel.at += 0.4
    reel.note("하품: 고양이마다 A → B")
    for cat, korean in voices.ROSTER:
        for style in "AB":
            reel.note(f"  {korean} {style}")
            x = read_wav(parts / f"Q3_{style}" / f"{voices.file_name(cat, 'Yawn')}.wav")
            reel.put(reel.at, x, level(style, "Yawn"))
            reel.at += x.shape[-1] / SR + 0.45
        reel.at += 0.3
    title = ("Q3 고양이 울음. A 냥막자의 목소리 그대로 + 새 브릅·하품 (추천) / B 같은 성대로 더 작고 부드럽게 (마을 판). 둘 다 같은 크기로 튼다\n"
             "들어볼 곳: B 가 A 와 귀로 갈리는가 (차이가 작으면 A 로 충분하다), 새 브릅이 귀여운가, 하품 끝의 작은 냠")
    return finish_reel(reel, out / "Q3_voices", title, m4a)


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", required=True)
    p.add_argument("--no-m4a", action="store_true")
    a = p.parse_args()
    out = Path(a.out)
    rows = render_parts(out)
    reels = out / "reels"
    reels.mkdir(parents=True, exist_ok=True)
    total = 0.0
    for fn in (q1, q2, q3):
        x, tp, lufs = fn(out / "parts", reels, not a.no_m4a)
        total += x.shape[1] / SR
        print(f"{fn.__name__}: {x.shape[1] / SR:.1f}초  꼭대기 {tp:.1f} dBFS  {lufs:.1f} LUFS")
    print(f"조각 {len(rows)}개, 릴 합계 {total:.0f}초 ({total / 60:.1f}분)")


if __name__ == "__main__":
    main()
