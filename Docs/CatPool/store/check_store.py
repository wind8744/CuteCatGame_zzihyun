"""스토어 문구가 App Store Connect 의 한도 안인지, 이름이 GameName.cs 와 같은지, 숫자가 게임의 데이터와 같은지, 스크린샷이 애플이 받는 꼴인지 본다. 하나라도 어긋나면 종료 코드 1.

  python3 check_store.py          보기만 한다
  python3 check_store.py --fix    이름이 바뀌었으면 문구, 처리방침, 심사 메모 안의 옛 이름을 새 이름으로 바꾼 뒤 본다

한도의 출처 (2027-01-01 확인): developer.apple.com/help/app-store-connect 의 App information, Platform version information, Screenshot specifications.
이름 2-30자, 부제 30자, 홍보 문구 170자, 설명 4000자, 새로운 기능 4000자, 키워드 100바이트 (한글은 한 글자가 3바이트)에 낱말마다 세 글자부터, 심사 메모 4000바이트.
"""
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SCRIPTS = os.path.join(HERE, "..", "..", "..", "Games", "CatPool", "Assets", "_Project", "Scripts")
DATA = os.path.join("Editor", "Data")
LANGUAGES = {"ko": "Korean", "en": "English"}
LIMITS = {"이름": (2, 30, "자"), "부제": (1, 30, "자"), "홍보 문구": (1, 170, "자"), "설명": (10, 4000, "자"), "키워드": (1, 100, "바이트"), "새로운 기능": (4, 4000, "자")}
NOTES = ("review-notes.md", "심사 메모", (1, 4000, "바이트"))

# 설명의 첫 줄: 이 게임이 다른 점 (M1 §5)
FIRST_LINES = {"ko": "고양이는 구르는 공을 잡지 않습니다. 멈추면 떨어뜨립니다.", "en": "Cats don't catch a rolling ball. They wait for it to stop, then drop it."}

# 이미 있는 다른 앱의 이름이라 문구에 쓰지 않는다 (허브 §19)
OTHER_GAMES = ("구석냥", "포켓 캣", "포켓멍", "pawckets", "pawpocket", "pocket paws")

# 문구의 숫자를 읽는 자리. 설명에 하나는 있어야 하고, 어느 칸에 있든 게임에서 센 수와 같아야 한다.
NUMBERS = {
    "판": (r"(\d+)판", r"(\d+) games"),
    "둘이서의 시각": (r"(\d+)개의 시각", r"All (\d+) hours"),
    "한 수": (r"(?:한 수|문제) (\d+)개", r"(\d+) (?:one-shot )?puzzles"),
    "넘어가기": (r"(\d+)번 이어 지면", r"Lose (\d+) times"),
    "털": (r"털 (\d+)가지", r"(\d+) coats"),
    "초크": (r"초크 (\d+)가지", r"(\d+) chalks"),
    "천": (r"천 (\d+)가지", r"(\d+) cloths"),
    "구슬": (r"구슬 (\d+)개", r"(\d+) beads"),
}

SHOTS = ("1_paw", "2_seat", "3_blocked", "4_oneshot", "5_clock", "6_carom")

# 저장소에 두는 크기 (iPhone 의 큰 화면)
SHOT_SIZE = (1320, 2868)


def read(name):
    with open(os.path.join(HERE, name), encoding="utf-8") as f:
        return f.read()


def source(*parts):
    """주석을 뺀 게임의 코드나 데이터."""
    with open(os.path.join(SCRIPTS, *parts), encoding="utf-8") as f:
        return re.sub(r"^\s*(//|#).*$", "", f.read(), flags=re.M)


def fields(text):
    """'## 칸' 아래의 첫 상자."""
    return {m[1].strip(): m[2] for m in re.finditer(r"^## ([^\n]+)\n(?:(?!^## )[\s\S])*?^```text\n([\s\S]*?)\n```$", text, re.M)}


def game_name(key):
    return re.search(r'const string %s = "([^"]+)"' % key, source("Editor", "GameName.cs")).group(1)


def enum_count(name):
    """enum 하나만 있는 파일의 값의 수."""
    return len(re.findall(r"^\s*\w+ = \d+,\s*$", source("Runtime", "Progress", name + ".cs"), re.M))


def constant(name, *parts):
    return int(re.search(r"const int %s = (\d+);" % name, source(*parts)).group(1))


def counted():
    """게임에서 센 수."""
    hours = constant("Count", "Runtime", "Data", "NightHours.cs")
    return {
        "판": hours,
        "둘이서의 시각": hours,
        "한 수": len([name for name in os.listdir(os.path.join(SCRIPTS, DATA, "OneShots")) if name.endswith(".txt")]),
        "넘어가기": constant("LossesToSkip", "Runtime", "Progress", "NightBook.cs"),
        "털": enum_count("FurChoice"),
        "초크": enum_count("ChalkChoice"),
        "천": enum_count("ClothChoice"),

        # 놀이 둘, 상대마다 목표의 칸
        "구슬": 2 * constant("Rivals", "Runtime", "Progress", "Carom", "CaromCell.cs") * constant("Steps", "Runtime", "Bots", "Carom", "CaromRival.cs"),
    }


def rename():
    for code, key in LANGUAGES.items():
        old, new = fields(read(f"metadata.{code}.md"))["이름"], game_name(key)
        for name in (f"metadata.{code}.md", f"privacy-policy.{code}.md", NOTES[0]):
            text = read(name)
            if old != new and old in text:
                with open(os.path.join(HERE, name), "w", encoding="utf-8") as f:
                    f.write(text.replace(old, new))
                print(f"{name}: {old} → {new}")


def measure(where, field, text, limit, problems):
    low, high, unit = limit
    size = len(text.encode("utf-8")) if unit == "바이트" else len(text)
    print(f"{where:3} {field:8} {size:5} / {high}{unit}")
    if not low <= size <= high:
        problems.append(f"{where} {field}: {size}{unit} (한도 {low}-{high})")


def check_keywords(where, found, problems):
    words = found["키워드"].split(",")
    taken = re.findall(r"\w+", (found["이름"] + " " + found["부제"]).lower())
    for word in words:
        if word != word.strip() or len(word) <= 2:
            problems.append(f"{where} 키워드: '{word}' 는 두 글자 이하이거나 빈칸이 붙었다")
        if word.lower() in taken:
            problems.append(f"{where} 키워드: '{word}' 는 이름이나 부제에 이미 있다")
    if len(set(words)) != len(words):
        problems.append(f"{where} 키워드: 같은 낱말이 두 번 있다")


def check_numbers(where, index, found, counts, problems):
    for what, patterns in NUMBERS.items():
        said = {field: [int(n) for n in re.findall(patterns[index], text, re.I)] for field, text in found.items()}
        if not said["설명"]:
            problems.append(f"{where} 설명: {what}의 수({counts[what]})를 말하는 곳을 찾지 못했다")
        for field, numbers in said.items():
            for number in numbers:
                if number != counts[what]:
                    problems.append(f"{where} {field}: {what} {number} 라고 적었는데 게임에는 {counts[what]} 이다")


def check_shots(problems):
    """여섯 장씩, 정한 크기, 알파 없음 (PNG 머리의 색 갈래 2)."""
    for code in LANGUAGES:
        for shot in SHOTS:
            path = os.path.join(HERE, "screenshots", code, shot + ".png")
            if not os.path.exists(path):
                problems.append(f"스크린샷이 없다: {code}/{shot}.png")
                continue
            with open(path, "rb") as f:
                head = f.read(26)
            if head[:8] != b"\x89PNG\r\n\x1a\n":
                problems.append(f"{code}/{shot}.png: PNG 가 아니다 (LFS 파일을 받지 않았으면 git lfs pull)")
                continue
            size, kind = struct.unpack(">II", head[16:24]), head[25]
            if size != SHOT_SIZE or kind != 2:
                problems.append(f"{code}/{shot}.png: {size[0]}x{size[1]}, 색 갈래 {kind} (알파 없는 {SHOT_SIZE[0]}x{SHOT_SIZE[1]} 이어야 한다)")


def main():
    if "--fix" in sys.argv[1:]:
        rename()
    problems = []
    counts = counted()
    print("게임에서 센 수: " + ", ".join(f"{what} {count}" for what, count in counts.items()))
    boxes = {}
    for index, (code, key) in enumerate(LANGUAGES.items()):
        found = boxes[code] = fields(read(f"metadata.{code}.md"))
        missing = [field for field in LIMITS if field not in found]
        if missing:
            problems.append(f"{code}: 칸이 없다: {', '.join(missing)}")
            continue
        for field, limit in LIMITS.items():
            measure(code, field, found[field], limit, problems)
        check_keywords(code, found, problems)
        check_numbers(code, index, found, counts, problems)
        if found["설명"].split("\n")[0] != FIRST_LINES[code]:
            problems.append(f"{code} 설명: 첫 줄이 '{FIRST_LINES[code]}' 가 아니다")
        if found["이름"] != game_name(key):
            problems.append(f"{code} 이름: GameName.cs 는 {game_name(key)} 다. --fix 로 맞춘다")
        if game_name(key) not in read(f"privacy-policy.{code}.md"):
            problems.append(f"privacy-policy.{code}.md 에 이름 {game_name(key)} 이 없다")

    notes = fields(read(NOTES[0]))[NOTES[1]]
    measure("en", NOTES[1], notes, NOTES[2], problems)
    for key in LANGUAGES.values():
        if game_name(key) not in notes:
            problems.append(f"{NOTES[0]} 에 이름 {game_name(key)} 이 없다")
    for where, text in [(code + " " + field, text) for code, found in boxes.items() for field, text in found.items()] + [("심사 메모", notes)]:
        for other in OTHER_GAMES:
            if other in text.lower():
                problems.append(f"{where}: 다른 앱의 이름 '{other}' 이 있다")
    check_shots(problems)
    for problem in problems:
        print("어긋남: " + problem)
    if not problems:
        print("모두 맞다")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
