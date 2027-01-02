"""귀로 확인할 것을 모은다: 효과음을 차례로 이은 릴 하나와 이름표 txt, 곡 둘의 m4a (macOS afconvert). 저장소에 넣지 않는다.

  python3 make_listen.py --out <폴더>    # 게임 폴더의 WAV 를 읽는다. 먼저 make_sounds.py 를 돌린다
"""
import argparse
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402
import numpy as np  # noqa: E402

from catalog import CUES  # noqa: E402
from dsp import SR, read_wav, write_wav  # noqa: E402
from make_sounds import AUDIO  # noqa: E402
from reel import Reel, faded, finish_reel  # noqa: E402

GAP, BETWEEN, RAIN = 0.35, 0.7, 5.0

TITLES = {
    "Ball_Soft": "공끼리, 살살", "Ball_Mid": "공끼리, 보통", "Ball_Hard": "공끼리, 세게", "Paw_Strike": "앞발로 치기", "Cushion": "쿠션",
    "Belly": "고양이 배에 폭", "Rattle": "구멍에 달그락", "Roll_Down": "굴러 내려가기", "Tap": "툭 (이 게임의 심장)", "Brush": "허공을 젓는 앞발",
    "Hop_Off": "구멍을 떠나기", "Hop_On": "솟아 앉기", "Step": "뛰는 발", "Aim_Tick": "겨눔이 한가운데를 지날 때", "Chalk_Rub": "세기 한 칸, 초크",
    "Catch": "내 앞발이 점수를 먹음", "Clock_Tick": "정적의 벽시계", "Clock_Wind": "태엽", "Chalk_Mark": "점수가 칸에", "Chalk_Line": "칠판에 한 줄",
    "Chalk_Write": "사장님의 글씨", "Key": "열쇠", "Lamp_Cord": "전등 줄", "UI_Tap": "단추", "UI_Back": "돌아가기",
    "Jingle_Won": "이김", "Jingle_Lost": "짐", "Jingle_Solved": "한 수를 풂", "Rain": "창밖의 비 (5초만)",
    "Count_One": "쿠션 하나", "Count_Two": "쿠션 둘", "Count_Three": "쿠션 셋", "Bell": "득점의 종", "Paw_Drag": "앞발이 공을 끌기", "Tip_Centre": "당점이 한가운데에",
}


def takes_of(cue):
    """그 소리의 벌들. 하나뿐이면 파일 이름에 번호가 없다."""
    folder = AUDIO / "SFX"
    one = folder / f"SFX_{cue}.wav"
    return [one] if one.exists() else sorted(folder.glob(f"SFX_{cue}_[0-9][0-9].wav"))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", required=True)
    out = Path(p.parse_args().out)
    out.mkdir(parents=True, exist_ok=True)

    reel = Reel(180)
    for number, cue in enumerate(CUES, 1):
        takes = takes_of(cue)
        reel.note(f"{number}. {TITLES[cue]} ({cue}, {len(takes)}벌)")
        for path in takes:
            x = read_wav(path)
            if cue == "Rain":
                x = faded(x[..., :int(RAIN * SR)], 0.3)
            reel.put(reel.at, x)
            reel.at += x.shape[-1] / SR + GAP
        reel.at += BETWEEN
    _, peak, lufs = finish_reel(reel, out / "1_sounds", "고양이 당구의 효과음. 서로의 크기는 게임 안의 것과 같다 (공은 게임에서 빠르기에 따라 더 작아진다).")
    print(f"릴 {reel.at:.1f} 초, 꼭대기 {peak:.1f} dBTP, {lufs:.1f} LUFS")

    for name, title in (("BGM_Night", "3_song_night"), ("BGM_Morning", "4_song_ending")):
        # 두 번 이어 붙인다: 이음매를 귀로 확인하게
        x = read_wav(AUDIO / "BGM" / f"{name}.wav")
        wav = out / f"{title}.wav"
        write_wav(wav, np.concatenate([x, x], axis=-1))
        subprocess.run(["afconvert", "-f", "m4af", "-d", "aac", "-b", "192000", str(wav), str(wav.with_suffix(".m4a"))], check=True)
        wav.unlink()
        print(f"{title}: 이음매는 {x.shape[-1] / SR:.1f} 초")


if __name__ == "__main__":
    main()
