"""비 오는 날 아침 곡 `BGM_Day_Rain` (M10e S7, Q2 = B). 봄·여름·가을의 비 오는 날에 계절 곡 대신 흐른다.

봄 곡 (spring.py) 과 같은 틀 (music.Form). 느린 장조이고 슬프지 않게: 창가에서 비를 보는 아침.
일렉트릭 피아노가 부르고 패드가 받치고, 높은 칼림바가 빗방울처럼 드문드문 떨어진다. 북이 없다.

F 장조, 72 BPM (한 마디 3.33 초). 한 번 흐르고 끝난다. 편곡은 하나다.

  마디  1– 2  Intro   패드와 빗방울 칼림바
        3–10  A       주제 (일렉트릭 피아노), 긴 저음
       11–18  B       일렉트릭 피아노가 조금 높이, 저음이 걷는다
       19–22  쉼      아침 징글의 선율 (F 장조로) 을 칼림바가 혼자
       23–30  A'      가장 큰 곳. 주제에 첼레스타가 한 옥타브 위, 피리가 3도 아래
       31–34  Outro   가라앉아 F 화음으로

보상 음 (C 장조 5음) 은 F 장조 안이고, F 장조의 화음에는 보상 음이 반음 위가 되는 음이 없다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
import autumn
import winter

INTRO_CH = "F | Bb"
A_CH = "F | C | Dm7 | Bb | F | C | Bb | C"
B_CH = "Bb | C | Am7 | Dm7 | Bb | C | F | F"
OUTRO_CH = "Bb | C | Bb | F"

TUNES = {
    "A": "A4q. C5e F5q E5q | D5q. E5e G5h | F5q. E5e D5q A4q | D5h. rq | A4q. C5e F5q A5q | G5q. E5e C5h | "
         "D5q. C5e Bb4q D5q | G4h. rq",
    "B": "F5q. D5e Bb4q D5q | E5h. G5q | A5q. G5e E5q C5q | D5h. rq | D5q. F5e A5q G5q | G5q. E5e C5q E5q | "
         "F5h. E5e C5e | F5h. rq",
    "R": autumn.TUNES["R"],
    "O": "D5q. C5e Bb4h | C5q. D5e E5h | F5q. D5e Bb4q D5q | C5h. rq",
}

SECTIONS = (
    ("Intro", 2, INTRO_CH, None, "패드와 빗방울 칼림바"),
    ("A", 8, A_CH, "A", "주제. 일렉트릭 피아노가 부르고 패드와 긴 저음, 빗방울 칼림바"),
    ("B", 8, B_CH, "B", "일렉트릭 피아노가 조금 높이, 저음이 걷는다"),
    ("Rest", 4, autumn.REST_CH, "R", "쉼. 아침 징글의 선율을 칼림바가 혼자"),
    ("A'", 8, A_CH, "A", "가장 큰 곳. 주제에 첼레스타가 한 옥타브 위, 피리가 3도 아래"),
    ("Outro", 4, OUTRO_CH, "O", "가라앉아 느려지며 F 화음으로 끝난다"),
)
LEVEL = {"Full": {"Intro": 1.5, "A": 0.0, "B": 0.8, "Rest": -1.0, "A'": 1.5, "Outro": 0.0}}
FORM = music.Form(72, SECTIONS, TUNES, LEVEL, loud="A'")
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds


def song(arrangement="Full"):
    """BGM_Day_Rain 의 (소리, 낸 음들)."""
    s = music.Piece("BGM_Day_Rain", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()
    drops = dict(inst=ins.kalimba, gain=0.16, low=74, high=91, pan=0.5, ring=0.7, bright=0.7)

    s.section("Intro")
    o = at["Intro"]
    winter.pads(s, ch["Intro"], o, 0.4, low=45, high=65)
    s.drops(ch["Intro"], o, 4, **drops)
    s.roots(ch["Intro"], o, gain=0.4)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.epiano, 1.0, -0.05, o, legato=0.95, bright=0.7)
    winter.pads(s, ch["A"], o, 0.34, low=45, high=62)
    s.roots(ch["A"], o, gain=0.55)
    s.drops(ch["A"], o, 10, **drops)

    o = at["B"]
    s.section("B")
    s.line(t["B"], ins.epiano, 1.0, -0.05, o, legato=0.95, bright=0.75)
    winter.pads(s, ch["B"], o, 0.34, low=45, high=62)
    s.bass(ch["B"], o, gain=0.55)
    s.drops(ch["B"], o, 12, **drops)

    o = at["Rest"]
    s.section("Rest")
    s.line(t["R"], ins.kalimba, 0.9, -0.05, o, legato=1.0, ring=1.0, bright=0.9)
    winter.pads(s, ch["Rest"], o, 0.22, low=45, high=62)
    p, q = s.bars(ch["Rest"], o, 3, 1)
    s.roots(p, q, gain=0.45)

    o = at["A'"]
    s.section("A'")
    s.line(t["A"], ins.epiano, 1.0, -0.05, o, legato=0.95, bright=0.8)
    s.line(t["A"], ins.celesta, 0.3, 0.3, o, shift=12, legato=1.0, ring=0.8)
    s.harmony(t["A"], ch["A"], ins.flute, 0.26, 0.25, o, legato=0.9)
    winter.pads(s, ch["A"], o, 0.38, low=45, high=67)
    s.bass(ch["A"], o, gain=0.6)
    s.drops(ch["A"], o, 10, **drops)

    o = at["Outro"]
    s.section("Outro")
    s.line(t["O"], ins.epiano, 0.95, -0.05, o, legato=0.95, bright=0.7)
    p, q = s.bars(ch["Outro"], o, 0, 3)
    winter.pads(s, p, q, 0.3, low=45, high=62)
    s.roots(p, q, gain=0.5)
    s.drops(p, q, 4, **drops)
    _ending(s, o + 3 * 4)

    s.presence(gain=0.25)
    return s.finish(-20, wet=0.2, room=0.5), s.notes


def _ending(s, at):
    """끝 마디: 패드가 F add9 를 길게, 낮은 F, 칼림바 빗방울 셋이 F 장조의 처음 세 음 (C F A) 을 높이."""
    for j, m in enumerate((41, 48, 55, 57, 60)):  # F2 C3 G3 A3 C4
        s.note(at, ins.warm_pad, m + 12, 6.0, 0.38, -0.35 + 0.17 * j, release=1.5)
    s.note(at, ins.soft_bass, 41, 7.0, 0.6, -0.05)
    for k, m in enumerate((84, 89, 93)):  # C6 F6 A6
        s.note(at + 1.5 + 0.75 * k, ins.kalimba, m, 2.0, 0.22, 0.3, ring=0.9, bright=0.7)
