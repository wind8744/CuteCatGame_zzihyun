"""저녁 곡 `BGM_Evening` (M10e S7, Q2 = B). 노을이 시작하는 17:00 에 들어와 20:30 쯤 끝난다.

봄 곡 (spring.py) 과 같은 틀 (music.Form) 이고 세 박이다: 느린 왈츠, 따뜻한 낮은 음.
클라리넷 같은 관이 부르고, 낮은 활 줄 (첼로 같은 소리) 이 대답하고, 저음과 일렉트릭 피아노가 쿵 짝 짝 한다.

F 장조, 3/4, 76 BPM (한 마디 2.37 초). 한 번 흐르고 끝난다. 편곡은 하나다.

  마디  1– 4  Intro   쿵 짝 짝 반주만, 셋째 마디에 칼림바가 높이 하나씩
        5–12  A       주제 (클라리넷)
       13–20  A2      주제의 대답 (클라리넷), 낮은 활 줄이 긴 음을 받친다
       21–28  B       낮은 활 줄이 부르고 클라리넷이 3도 위에서 쉬어 가며 대답
       29–32  쉼      아침 징글의 선율 (F 장조로) 을 칼림바가 혼자, 패드
       33–40  A'      가장 큰 곳. 클라리넷과 피리 옥타브, 활 줄이 3도 아래
       41–44  Outro   가라앉아 느려지며 F 화음으로

보상 음 (C 장조 5음) 은 F 장조 안이고, F 장조의 화음에는 보상 음이 반음 위가 되는 음이 없다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
import winter

INTRO_CH = "F | Bb | F | C"
A_CH = "F | Am | Bb | C | Dm | Bb | Gm7 | C"
A2_CH = "F | Am | Bb | C | Dm | Bb | Gm7 C | F"
B_CH = "Bb | C | Am | Dm | Gm7 | C | F | F"
REST_CH = "F | Bb | F | C"
OUTRO_CH = "Bb | C | F | F"

TUNES = {
    "A": "C5h A4q | E5h C5q | D5h. | C5h rq | A4h D5q | F5h D5q | D5q. C5e Bb4q | G4h.",
    "A2": "C5h F5q | E5q. G5e A5q | F5h D5q | E5h. | F5h A5q | G5q. F5e D5q | Bb4q. C5e E5q | F4h.",
    "B": "D5h F5q | E5h G5q | A5h. | F5h D5q | G5h F5q | E5h C5q | A4h C5q | F5h.",
    "R": "C5e F5e A5q rq | D5e F5e Bb5q rq | C5e F5e A5e C6e D6q | C6h.",
    "O": "D5h C5q | E5h G5q | A5h. | F5h.",
}

SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "쿵 짝 짝 반주만. 셋째 마디에 칼림바가 높이 하나씩"),
    ("A", 8, A_CH, "A", "주제. 클라리넷이 부른다"),
    ("A2", 8, A2_CH, "A2", "주제의 대답. 낮은 활 줄이 긴 음을 받친다"),
    ("B", 8, B_CH, "B", "낮은 활 줄이 부르고 칼림바가 펼친다"),
    ("Rest", 4, REST_CH, "R", "쉼. 아침 징글의 선율을 칼림바가 혼자"),
    ("A'", 8, A2_CH, "A2", "가장 큰 곳. 클라리넷과 피리 옥타브, 활 줄이 3도 아래"),
    ("Outro", 4, OUTRO_CH, "O", "가라앉아 느려지며 F 화음으로 끝난다"),
)
LEVEL = {"Full": {"Intro": 2.0, "A": 0.0, "A2": 0.5, "B": 0.8, "Rest": -2.0, "A'": 1.5, "Outro": 0.0}}
FORM = music.Form(76, SECTIONS, TUNES, LEVEL, bar=3, loud="A'", rit=(4.5, 0.4))
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds


def song(arrangement="Full"):
    """BGM_Evening 의 (소리, 낸 음들)."""
    s = music.Piece("BGM_Evening", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    s.section("Intro")
    o = at["Intro"]
    s.waltz(ch["Intro"], o, gain=0.24)
    for k, (st, _, pcs) in enumerate(s.bars(ch["Intro"], 0, 2, 2)[0]):
        s.note(o + 6 + st, ins.kalimba, music.voicing(pcs, 72, 86)[-1], 2.0, 0.3, 0.3, ring=1.0)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.clarinet, 0.9, -0.1, o, legato=0.95)
    s.waltz(ch["A"], o, gain=0.22)

    o = at["A2"]
    s.section("A2")
    s.line(t["A2"], ins.clarinet, 0.9, -0.1, o, legato=0.95)
    s.line([x for x in t["A2"] if x[1] >= 2], ins.bowed, 0.35, 0.2, o, shift=-12, legato=0.95)
    s.waltz(ch["A2"], o, gain=0.22)

    o = at["B"]
    s.section("B")
    s.line(t["B"], ins.bowed, 0.8, 0.1, o, shift=-12, legato=0.95)
    s.broken(ch["B"], ins.kalimba, o, gain=0.16, low=65, high=81, step=1.0, pan=-0.3, ring=0.7)
    s.waltz(ch["B"], o, gain=0.2)

    o = at["Rest"]
    s.section("Rest")
    s.line(t["R"], ins.kalimba, 0.9, -0.05, o, legato=1.0, ring=1.0)
    winter.pads(s, ch["Rest"], o, 0.22, low=45, high=62)
    p, q = s.bars(ch["Rest"], o, 3, 1)
    s.roots(p, q, gain=0.45)

    o = at["A'"]
    s.section("A'")
    s.line(t["A2"], ins.clarinet, 0.9, -0.1, o, legato=0.95)
    s.line(t["A2"], ins.flute, 0.35, 0.25, o, shift=12, legato=0.92)
    s.harmony(t["A2"], ch["A2"], ins.bowed, 0.4, 0.2, o, legato=0.95)
    s.waltz(ch["A2"], o, gain=0.24)

    o = at["Outro"]
    s.section("Outro")
    s.line(t["O"], ins.clarinet, 0.85, -0.1, o, legato=0.95)
    p, q = s.bars(ch["Outro"], o, 0, 3)
    s.waltz(p, q, gain=0.2)
    _ending(s, o + 3 * 3)

    s.presence(gain=0.25)
    return s.finish(-20, wet=0.2, room=0.5), s.notes


def _ending(s, at):
    """끝 마디: 낮은 F 와 활 줄의 F·C, 일렉트릭 피아노가 A C F 를 쥐고, 칼림바가 높이 A 하나."""
    s.note(at, ins.soft_bass, 41, 6.0, 0.65, -0.05)
    for j, m in enumerate((41, 48)):
        s.note(at, ins.bowed, m + 12, 5.0, 0.3, 0.1 + 0.1 * j)
    for j, m in enumerate((57, 60, 65)):
        s.note(at + 0.05 * j, ins.epiano, m, 6.0, 0.18, -0.25 + 0.15 * j, bright=0.5)
    s.note(at + 1.5, ins.kalimba, 81, 2.0, 0.3, 0.3, ring=1.2)
