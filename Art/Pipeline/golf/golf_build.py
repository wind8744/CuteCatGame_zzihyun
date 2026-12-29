"""고양이 골프의 그림을 만든다.

  python golf_build.py                     전부
  python golf_build.py Holes,Play          묶음 몇 개만 (Holes, Course, Play, UI, Book, Story, Logo, Icon, App)
  python golf_build.py Holes --holes 2,7   홀 몇 개만
  python golf_build.py --out DIR           게임 폴더 대신 DIR 에 (짜임은 같다). 표는 DIR 옆의 GolfArt.next.json
  python golf_build.py --jobs 4            한꺼번에 굽는 수 (기본 3. 하나에 1–2 GB 를 쓴다)

나오는 곳: Games/CatGolf/Assets/_Project/Art/<묶음>/SPR_*.png. 로고와 앱 아이콘의 시안은 이 폴더의 logo/, icon/ 에 둔다.
App 은 앱 아이콘과 실행 화면이다 (golf_app.py). 게임 안에서 그리지 않으므로 표에는 없다.
numpy, scipy, pillow 가 있는 파이썬으로 돌린다 (Art/Pipeline/README.md). 결정적이다: 두 번 돌려도, 몇 장을 한꺼번에 구워도 같은 바이트.
홀의 배치를 고쳤으면 Holes,UI 를 다시 굽는다 (UI 에 규칙서의 작은 배치 그림이 있다). 오늘의 홀을 다시 만들었으면 UI 를 굽는다.

GolfArt.json 이 들여오기 표다. pivot 은 Unity 식 (0..1, 아래에서 위), border 는 왼·아래·오른·위 px, ppu 는 픽셀 단위,
tiled 는 되풀이하는 조각 (Wrap Mode = Repeat, 메시는 Full Rect), note 는 쓰는 법이다.
홀 그림의 pivot 은 홀의 원점이라 스프라이트를 (0, 0) 에 두면 된다 (0 보다 작을 수 있다).
"""
import argparse
import json
import os
from multiprocessing import get_context

from PIL import Image

import golf_hud  # noqa: F401
import golf_play  # noqa: F401
import golf_balls  # noqa: F401
import golf_device  # noqa: F401
import golf_book  # noqa: F401
import golf_story  # noqa: F401
import golf_app
import golf_icon
import golf_kit
import golf_logo
import hole_bake
import hole_text
from courses import COURSES
from golf_kit import HERE, SPRITES, draw

GROUPS = ("Holes", "Course", "Play", "UI", "Book", "Story", "Logo", "Icon", golf_app.GROUP)


def save(im, path):
    if max(im.size) > 2048:
        raise SystemExit(f"{path}: 2048 을 넘는다 {im.size}")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path, optimize=False, compress_level=9)


def hole_numbers():
    return [n for c in COURSES.values() for n in c["holes"]]


def hole_name(n):
    return f"SPR_Hole_{n:02d}"


def table():
    rows = []
    for n in hole_numbers():
        path = os.path.join(golf_kit.ART, "Holes", hole_name(n) + ".png")
        if os.path.exists(path):
            f = hole_bake.Frame(hole_text.load(n))
            rows.append({"name": hole_name(n), "group": "Holes", "size": list(Image.open(path).size),
                         "pivot": [round(v, 6) for v in f.pivot], "ppu": hole_bake.U})
    for name, s in SPRITES.items():
        path = os.path.join(golf_kit.ART, s["group"], name + ".png")
        if not os.path.exists(path):
            continue
        row = {"name": name, "group": s["group"], "size": list(Image.open(path).size), "pivot": [round(v, 6) for v in s["pivot"]], "ppu": s["ppu"]}
        if s["border"]:
            row["border"] = [v * s["ppu"] // 100 for v in s["border"]]
        if s["tiled"]:
            row["tiled"] = True
        if s["note"]:
            row["note"] = s["note"]
        rows.append(row)
    with open(golf_kit.TABLE, "w", encoding="utf-8") as f:
        f.write("{\n  \"sprites\": [\n" + ",\n".join("    " + json.dumps(r, ensure_ascii=False) for r in rows) + "\n  ]\n}\n")


def one(job):
    """그림 한 장을 만들어 적는다. kind 는 hole 이나 sprite."""
    kind, what, path = job
    im = hole_bake.bake(hole_text.load(what))[0] if kind == "hole" else draw(what)
    save(im, path)
    return f"{os.path.basename(path)[:-4]} {im.size}"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("groups", nargs="?", default="")
    ap.add_argument("--holes", default="")
    ap.add_argument("--jobs", type=int, default=3)
    o = ap.parse_args(golf_kit.use_output())
    want = [g for g in o.groups.split(",") if g] or list(GROUPS)
    for g in want:
        if g not in GROUPS:
            raise SystemExit(f"묶음은 {', '.join(GROUPS)} 이다: {g}")
    jobs = []
    if "Holes" in want:
        jobs += [("hole", n, os.path.join(golf_kit.ART, "Holes", hole_name(n) + ".png")) for n in [int(v) for v in o.holes.split(",") if v] or hole_numbers()]
    jobs += [("sprite", name, os.path.join(golf_kit.ART, s["group"], name + ".png")) for name, s in SPRITES.items() if s["group"] in want]
    # 이야기 그림은 한 장에 3 GB 까지 쓰므로 하나씩, 나머지는 여럿을 한꺼번에 굽는다. 일을 마친 일꾼은 새로 바꿔 메모리를 돌려준다
    big = [j for j in jobs if j[0] == "sprite" and SPRITES[j[1]]["group"] == "Story"]
    for part, many in (([j for j in jobs if j not in big], max(1, o.jobs)), (big, 1)):
        if part:
            with get_context("spawn").Pool(many, maxtasksperchild=8) as pool:
                for line in pool.imap(one, part):
                    print(line, flush=True)
    if "Logo" in want:
        for name, im in golf_logo.build():
            save(im, os.path.join(HERE, "logo", name + ".png"))
    if "Icon" in want:
        for name, im in golf_icon.build():
            save(im, os.path.join(HERE, "icon", name + ".png"))
    if golf_app.GROUP in want:
        for name, im in golf_app.build():
            save(im, os.path.join(golf_kit.ART, golf_app.GROUP, name + ".png"))
    os.makedirs(os.path.dirname(golf_kit.TABLE), exist_ok=True)
    table()


if __name__ == "__main__":
    main()
