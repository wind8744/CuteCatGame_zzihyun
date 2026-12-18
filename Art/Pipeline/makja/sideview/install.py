"""poses.py 가 그린 30장을 공통 패키지(Shared/com.catgames.cats/Runtime/Art/<고양이>/)에 규격 이름으로 옮긴다.

python install.py   →  SPR_Cat<고양이>_<RunSide_A|RunSide_B|ShoveSide|ShoveBack|Tearful>.png (주인공은 SPR_CatHero_<털>_…)
패키지에는 이미 표준 자세의 _Sad 가 있어 새 슬픔은 _Tearful 로 들어간다. 정수리의 표는 CatPoseSetBuilder 에 있고 PoseCrown.json 과 같아야 한다
(다르면 이 스크립트가 알린다). 옮긴 뒤 Unity 에서 CatGames/Cats/Rebuild Pose Sets 를 돌린다.
"""
import json
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
ART = os.path.join(ROOT, "Shared", "com.catgames.cats", "Runtime", "Art")
BUILDER = os.path.join(ROOT, "Shared", "com.catgames.cats", "Editor", "CatPoseSetBuilder.cs")
POSES = {"RunSide_A": "RunSide_A", "RunSide_B": "RunSide_B", "ShoveSide": "ShoveSide", "ShoveBack": "ShoveBack", "Sad": "Tearful"}
CATS = {"HeroCheeseTabby": ("Hero", "Hero_CheeseTabby"), "HeroGreyTabby": ("Hero", "Hero_GreyTabby"), "HeroTuxedo": ("Hero", "Hero_Tuxedo"),
        "Mochi": ("Mochi", "Mochi"), "Nabi": ("Nabi", "Nabi"), "Kkami": ("Kkami", "Kkami")}
TABLES = {"HeroCheeseTabby": "Hero", "Mochi": "Mochi", "Nabi": "Nabi", "Kkami": "Kkami"}


def builder_table(kind):
    """CatPoseSetBuilder 의 <kind>ActionCrownPixels 에 적힌 (x, y) 다섯."""
    with open(BUILDER, encoding="utf-8") as f:
        text = f.read()
    body = re.search(kind + r"ActionCrownPixels\(\)\s*\{(.*?)\}\s*;", text, re.S).group(1)
    return [(int(float(x)), int(float(y))) for x, y in re.findall(r"new Vector2\(([\d.]+)f, ([\d.]+)f\)", body)]


def main():
    with open(os.path.join(HERE, "PoseCrown.json"), encoding="utf-8") as f:
        crowns = json.load(f)["crowns"]
    wrong = []
    for cat, kind in TABLES.items():
        want = [(crowns[f"SPR_{cat}_{pose}"]["x"], crowns[f"SPR_{cat}_{pose}"]["y"]) for pose in POSES]
        if builder_table(kind) != want:
            wrong.append(f"{kind}: 빌더 {builder_table(kind)} / 그림 {want}")
    for cat, (folder, name) in CATS.items():
        for pose, suffix in POSES.items():
            shutil.copyfile(os.path.join(HERE, f"SPR_{cat}_{pose}.png"), os.path.join(ART, folder, f"SPR_Cat{name}_{suffix}.png"))
    print("옮겼다:", len(CATS) * len(POSES), "장 →", ART)
    if wrong:
        print("정수리의 표가 그림과 다르다 (CatPoseSetBuilder 를 고친다):", *wrong, sep="\n  ")
        sys.exit(1)


if __name__ == "__main__":
    main()
