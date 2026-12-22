"""게임에 넣는 효과음과 징글을 만든다 (M10e S4, S5). 기본은 게임의 Audio/SFX 다. 곡과 환경음은 make_music.py 가 만든다 (들여오기는 S9).

  python3 make_sounds.py                      # Games/CatVillage/Assets/_Project/Audio/SFX 에 131개 (효과음 81, 생물과 걸음 40, 징글 10)
  python3 make_sounds.py --only Farm_         # 이름에 Farm_ 가 든 것만
  python3 make_sounds.py --out <폴더>          # 다른 폴더에
  python3 make_sounds.py --reel <폴더>         # 만든 뒤 효과음을 §2.5 표의 순서로 모은 릴 (S4_Effects.wav, .m4a, .txt) 을 낸다
"""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import _path  # noqa: F401,E402  (공통 파이프라인 Art/Pipeline/sound)
import catalog  # noqa: E402
import effects  # noqa: E402
from dsp import SR, read_wav, write_wav  # noqa: E402
from reel import Reel, finish_reel  # noqa: E402

SFX_DIR = Path(__file__).resolve().parents[4] / "Games/CatVillage/Assets/_Project/Audio/SFX"
CHAIN_GAP = 0.42  # 이어 하기의 간격 (1 초 안)
GAP, NEXT = 0.35, 0.8  # 변형 사이, 순간 사이의 쉼
TEXT = {
    "Farm_Till": "땅 갈기", "Farm_Plant": "씨 심기", "Farm_Water": "물 주기", "Farm_Harvest": "거두기 (이어 하면 여섯 칸 오른다)",
    "Forage_Pick": "채집 (이어 하면 오른다)", "Atelier_Load": "공방에 넣기", "Atelier_Collect": "공방에서 꺼내기", "Fish_Cast": "던지기",
    "Fish_Bite": "입질", "Fish_Catch": "잡기", "Fish_Escape": "놓침", "Fish_Reel": "입질 전에 거둠 (가장 작은 층)",
    "Heart_Pop": "하트 (동물 돌보기, 펫 먹이)", "Ranch_Egg": "달걀 줍기 (이어 하면 오른다)", "Ranch_Milk": "우유 (이어 하면 오른다)",
    "Pet_Pat": "펫 쓰다듬기", "Gift_Loved": "아주 좋아하는 선물", "Eat_Munch": "먹기", "Cook_Done": "요리 완성", "Craft_Done": "가구 완성",
    "Shop_Coin": "사고팔기, 가구 사기, 축제 표", "Decor_Place": "가구 놓기", "Decor_Take": "가구 거두기", "Ship_Drop": "출하",
    "Quest_Deliver": "의뢰 납품", "Work_Hire": "일꾼 고용", "Work_Crate": "일감 상자", "Almanac_New": "도감 새 칸 (다른 소리에 덧붙는다)",
    "Festival_Chime": "축제 전날", "UI_SoftNo": "받아들였지만 안 된 일", "UI_Tap": "단추", "UI_Open": "창 열기", "UI_Close": "창 닫기",
    "UI_Page": "탭 넘김", "UI_Select": "핫바 고르기 (가장 작은 층)", "Map_Travel": "지도에서 지역을 고름", "Door_Open": "집 문 열기",
    "Door_Close": "집 문 닫기",
    "Chicken_Cluck": "닭", "Cow_Moo": "소", "Sparrow_Happy": "참새 기쁨", "Sparrow_Beg": "참새 조름", "Sparrow_Sulk": "참새 삐침",
    "Sparrow_Huff": "참새 흥", "Squirrel_Happy": "다람쥐 기쁨", "Squirrel_Beg": "다람쥐 조름", "Squirrel_Sulk": "다람쥐 삐침",
    "Squirrel_Huff": "다람쥐 흥", "Otter_Happy": "수달 기쁨", "Otter_Beg": "수달 조름", "Otter_Sulk": "수달 삐침", "Otter_Huff": "수달 흥",
    "Step_Grass": "걸음, 풀", "Step_Dirt": "걸음, 흙", "Step_Wood": "걸음, 마루", "Step_Snow": "걸음, 눈", "Step_Path": "걸음, 모랫길",
}
JINGLES = {
    "SFX_Jingle_Morning_Spring": "아침 (봄)", "SFX_Jingle_Morning_Summer": "아침 (여름)", "SFX_Jingle_Morning_Autumn": "아침 (가을)",
    "SFX_Jingle_Morning_Winter": "아침 (겨울)", "SFX_Jingle_Sleep": "잠", "SFX_Jingle_Summary": "정산 (번 것이 있을 때)",
    "SFX_Jingle_Friend": "펫과 친구, 하트 단계", "SFX_Jingle_Big": "넓히기, 의뢰 완수, 도감 보상, 집 넓힘",
    "SFX_Jingle_Festival": "축제 1등", "SFX_Jingle_FestivalThanks": "축제의 다른 등수",
}


def reel(source, out):
    """순간마다 한 줄. 변형은 이어서, 이어 하기는 1 초 안의 간격으로 튼다. 크기는 파일 그대로라 층의 차이가 들린다."""
    out.mkdir(parents=True, exist_ok=True)
    r = Reel(180)
    r.at = 0.4
    for name, files in catalog.moments():
        r.note(f"SFX_{name}  {TEXT[name]}, {files[0][1]['tier']} 층" + (f", {len(files)}개" if len(files) > 1 else ""))
        for full, _ in files:
            x = read_wav(source / f"{full}.wav")
            r.put(r.at, x)
            r.at += CHAIN_GAP if name in effects.CHAINS else x.shape[-1] / SR + GAP
        r.at += NEXT - GAP
    r.note("== 징글 ==")
    for name, text in JINGLES.items():
        x = read_wav(source / f"{name}.wav")
        r.note(f"{name}  {text}")
        r.put(r.at, x)
        r.at += x.shape[-1] / SR + NEXT
    title = "M10e S4 효과음 전부 (설계 §2.5 표의 순서, 뒤에 징글). 크기는 파일 그대로라 층 (걸음 < UI < 작은 < 중간 < 큰) 의 차이가 들린다"
    x, tp, lufs = finish_reel(r, out / "S4_Effects", title)
    print(f"릴 {x.shape[1] / SR:.1f}초, 꼭대기 {tp:.1f} dBFS, {lufs:.1f} LUFS")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--only", default="")
    p.add_argument("--out", default="")
    p.add_argument("--reel", default="")
    a = p.parse_args()
    out = Path(a.out) if a.out else SFX_DIR
    out.mkdir(parents=True, exist_ok=True)
    count, total = 0, 0.0
    for part in catalog.effects():
        if a.only in part.name:
            x, _ = part.make()
            write_wav(out / f"{part.name}.wav", x)
            count += 1
            total += x.shape[-1] / SR
    print(f"{count}개, {total:.1f} 초")
    if a.reel:
        reel(out, Path(a.reel))


if __name__ == "__main__":
    main()
