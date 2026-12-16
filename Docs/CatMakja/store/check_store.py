"""스토어 문구가 App Store Connect 의 한도 안인지 세고, 게임 이름이 GameName.cs 와 같은지 본다. 하나라도 어긋나면 종료 코드 1.

  python3 check_store.py          세기만 한다
  python3 check_store.py --fix    이름이 바뀌었으면 문구와 처리방침 안의 옛 이름을 새 이름으로 바꾼 뒤 센다

한도의 출처 (2026-12 확인): developer.apple.com/help/app-store-connect 의 App information, Platform version information.
이름 2-30자, 부제 30자, 홍보 문구 170자, 설명 4000자, 새로운 기능 4000자, 키워드 100바이트 (한글은 한 글자가 3바이트), 심사 메모 4000바이트.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = os.path.join(HERE, "..", "..", "..", "Games", "CatMakja", "Assets", "_Project", "Scripts", "Editor", "GameName.cs")
LANGUAGES = {"ko": "Korean", "en": "English"}
LIMITS = {"이름": (2, 30, "자"), "부제": (1, 30, "자"), "홍보 문구": (1, 170, "자"), "설명": (10, 4000, "자"), "키워드": (1, 100, "바이트"), "새로운 기능": (4, 4000, "자")}
NOTES = ("review-notes.md", "심사 메모", (1, 4000, "바이트"))


def read(name):
    with open(os.path.join(HERE, name), encoding="utf-8") as f:
        return f.read()


def fields(text):
    """'## 칸' 아래의 첫 상자."""
    return {m[1].strip(): m[2] for m in re.finditer(r"^## ([^\n]+)\n(?:(?!^## )[\s\S])*?^```text\n([\s\S]*?)\n```$", text, re.M)}


def game_name(key):
    with open(NAMES, encoding="utf-8") as f:
        return re.search(r'const string %s = "([^"]+)"' % key, f.read()).group(1)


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


def main():
    if "--fix" in sys.argv[1:]:
        rename()
    problems = []
    for code, key in LANGUAGES.items():
        found = fields(read(f"metadata.{code}.md"))
        for field, limit in LIMITS.items():
            if field not in found:
                problems.append(f"{code} {field}: 칸이 없다")
                continue
            measure(code, field, found[field], limit, problems)
        check_keywords(code, found, problems)
        if found["이름"] != game_name(key):
            problems.append(f"{code} 이름: GameName.cs 는 {game_name(key)} 다. --fix 로 맞춘다")
        if game_name(key) not in read(f"privacy-policy.{code}.md"):
            problems.append(f"privacy-policy.{code}.md 에 이름 {game_name(key)} 이 없다")
    measure("en", NOTES[1], fields(read(NOTES[0]))[NOTES[1]], NOTES[2], problems)
    for problem in problems:
        print("어긋남: " + problem)
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
