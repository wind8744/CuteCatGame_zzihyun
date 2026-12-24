"""가을 아침 곡 `BGM_Day_Autumn` (편곡 둘: _Full, _Light) 와 가을 아침 징글 (M10e S7, Q2 = B).

봄 곡 (spring.py) 과 같은 틀 (music.Form) 이고 결만 다르다: 느긋하게 절뚝이는 박 (8분 둘을 2:1) 위에서
일렉트릭 피아노와 클라리넷 같은 관이 번갈아 부르고, 솔 북이 사아 하고 쓸린다.
  Full   일렉트릭 피아노, 클라리넷, 둥근 저음, 솔 북, 2·4 박의 짧은 우쿨렐레, 칼림바
  Light  일렉트릭 피아노가 혼자 부르고 클라리넷은 B' 에만, 솔 북과 우쿨렐레가 없다

F 장조, 88 BPM (한 마디 2.73 초). 한 번 흐르고 끝난다. 7화음 (maj7, m7, 7) 이 많아 봄·여름보다 어른스럽다.

  마디  1– 4  Intro   일렉트릭 피아노 화음, 셋째 마디에 저음과 솔 북
        5–12  A       주제 (일렉트릭 피아노)
       13–20  B       클라리넷이 낮게 부른다
       21–28  A'      주제를 클라리넷이, 일렉트릭 피아노가 3도 아래
       29–36  C       단조 쪽 화음. 일렉트릭 피아노 혼자, 칼림바가 펼친다. 솔 북 없음
       37–40  쉼      아침 징글의 선율 (F 장조로) 을 일렉트릭 피아노가 혼자
       41–48  B'      가장 큰 곳 (클라리넷과 일렉트릭 피아노 옥타브, 3도 아래 관)
       49–50  Outro   가라앉아 F 6·9 화음으로

보상 음 (C 장조 5음) 은 F 장조 안이고, F 장조의 화음에는 보상 음이 반음 위가 되는 음이 없다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
from score import parse

INTRO_CH = "Fmaj7 | Dm7 | Gm7 | C7"
A_CH = "Fmaj7 | Dm7 | Gm7 | C7 | Am7 | Dm7 | Gm7 C7 | F"
B_CH = "Bbmaj7 | C | Am7 | Dm7 | Gm7 | Bb | Gm7 C7 | F"
C_CH = "Dm | Bb | F | C | Dm | Bb | Gm7 | C"
REST_CH = "F | Bb | F | Csus4 C"
OUTRO_CH = "Bbmaj7 | F"

TUNES = {
    "A": "A4e C5e E5q. D5e C5q | D5e F5e A5q. G5e F5q | G5q. F5e D5q Bb4q | E5e D5e C5h rq | "
         "A4e C5e E5q. G5e A5q | F5q. E5e D5q A4q | Bb4q D5q E5q G5q | F5h. rq",
    "B": "D5q. C5e A4q F4q | E5q. D5e C5h | C5q. D5e E5q G5q | F5h. D5q | Bb4q. C5e D5q F5q | D5q. C5e Bb4h | "
         "A4q G4q E4q G4q | F4h. rq",
    "C": "A4q. D5e F5q E5q | D5h F5q D5q | C5q. A4e C5q F5q | E5h. rq | F5q. E5e D5q A5q | G5q. F5e D5h | "
         "Bb4q. A4e G4q D5q | C5h. rq",
    "R": "C5e F5e A5q rh | D5e F5e Bb5q rh | C5e F5e A5e C6e D6q. C6e | G5h rh",  # 셋째 마디가 아침 징글의 선율 (F 장조로)
    "O": "D5q. C5e A4h | F5h. rq",
}

SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "일렉트릭 피아노 화음. 셋째 마디에 저음과 솔 북"),
    ("A", 8, A_CH, "A", "주제. 일렉트릭 피아노가 부르고 저음, 솔 북, 2·4 박의 짧은 우쿨렐레"),
    ("B", 8, B_CH, "B", "클라리넷이 낮게 부르고 일렉트릭 피아노가 화음을 깐다"),
    ("A'", 8, A_CH, "A", "주제를 클라리넷이, 일렉트릭 피아노가 3도 아래"),
    ("C", 8, C_CH, "C", "단조 쪽 화음. 일렉트릭 피아노 혼자, 칼림바가 펼친다. 솔 북 없음"),
    ("Rest", 4, REST_CH, "R", "쉼. 아침 징글의 선율을 일렉트릭 피아노가 혼자"),
    ("B'", 8, B_CH, "B", "가장 큰 곳. 클라리넷과 높은 일렉트릭 피아노, 3도 아래 관, 솔 북"),
    ("Outro", 2, OUTRO_CH, "O", "가라앉아 F 6·9 화음으로 끝난다"),
)
LIGHT_TEXT = {
    "Intro": "일렉트릭 피아노 화음. 셋째 마디에 저음",
    "A": "주제. 일렉트릭 피아노가 부르고 긴 저음",
    "B": "일렉트릭 피아노가 낮게 부르고 칼림바가 펼친다",
    "A'": "주제를 일렉트릭 피아노가 한 옥타브 위에서",
    "C": "단조 쪽 화음. 일렉트릭 피아노 혼자, 칼림바가 펼친다",
    "Rest": "쉼. 아침 징글의 선율을 일렉트릭 피아노가 혼자",
    "B'": "가장 큰 곳. 클라리넷이 부르고 일렉트릭 피아노 화음",
    "Outro": "가라앉아 F 6·9 화음으로 끝난다",
}
LEVEL = {"Full": {"Intro": 3.0, "A": 0.0, "B": 1.0, "A'": 1.0, "C": 1.5, "Rest": 0.0, "B'": 1.5, "Outro": 0.0},
         "Light": {"Intro": 3.0, "A": 0.0, "B": 0.5, "A'": 0.5, "C": 1.5, "Rest": 0.0, "B'": 1.5, "Outro": 0.0}}
FORM = music.Form(88, SECTIONS, TUNES, LEVEL, texts={"Light": LIGHT_TEXT}, loud="B'", quiet="Rest")
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds

BRUSH = ((0, 0.35), (1, 0.8), (2, 0.4), (2.5, 0.3), (3, 0.8), (3.5, 0.3))
CHANK = ((1, 0.6, 1), (3, 0.6, 1))  # 2·4 박에 짧게


def _brush(rng, vel):
    return ins.brush(rng, vel)


def comp(s, prog, at, gain=0.2, low=53, high=69):
    """일렉트릭 피아노 반주: 마디 첫 박에 화음, 셋째 박 앞 8분에 한 번 더 (절뚝이는 박이라 늦게 들린다)."""
    for st, l, pcs in prog:
        v = music.voicing(pcs, low, high)[:4]
        for b, g, d in ((0, 1.0, 1.4), (1.5, 0.7, 0.4), (2.5, 0.8, 1.2)):
            if b < l:
                for j, m in enumerate(v):
                    s.note(at + st + b, ins.epiano, m, d, gain * g, -0.25 + 0.15 * j, bright=0.55)


def song(arrangement):
    """BGM_Day_Autumn_<arrangement> 의 (소리, 낸 음들)."""
    full = arrangement == "Full"
    s = music.Piece(f"BGM_Day_Autumn_{arrangement}", FORM, arrangement, swing=True)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    s.section("Intro")
    o = at["Intro"]
    comp(s, ch["Intro"], o, 0.24)
    p, q = s.bars(ch["Intro"], o, 2, 2)
    s.bass(p, q, gain=0.6)
    if full:
        s.hits(2, q, BRUSH, _brush, 0.5, 0.2)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.epiano, 1.0, -0.05, o, legato=0.95, bright=0.9)
    if full:
        comp(s, ch["A"], o, 0.16)
        s.bass(ch["A"], o, gain=0.7)
        s.hits(8, o, BRUSH, _brush, 0.55, 0.2)
        s.strum(ch["A"], o, 0.14, 0.35, low=57, high=70, pattern=CHANK)
    else:
        comp(s, ch["A"], o, 0.14)
        s.roots(ch["A"], o, gain=0.6)

    o = at["B"]
    s.section("B")
    if full:
        s.line(t["B"], ins.clarinet, 0.85, -0.1, o, legato=0.92)
        comp(s, ch["B"], o, 0.17)
        s.bass(ch["B"], o, gain=0.7)
        s.hits(8, o, BRUSH, _brush, 0.55, 0.2)
    else:
        s.line(t["B"], ins.epiano, 0.95, -0.05, o, legato=0.95, bright=0.8)
        s.broken(ch["B"], ins.kalimba, o, gain=0.18, low=60, high=77, step=1.0, pan=0.3, ring=0.6)
        s.roots(ch["B"], o, gain=0.6)

    o = at["A'"]
    s.section("A'")
    if full:
        s.line(t["A"], ins.clarinet, 0.85, -0.1, o, legato=0.92)
        s.harmony(t["A"], ch["A"], ins.epiano, 0.45, 0.25, o, legato=0.9, bright=0.7)
        s.bass(ch["A"], o, gain=0.7)
        s.hits(8, o, BRUSH, _brush, 0.55, 0.2)
        s.strum(ch["A"], o, 0.14, 0.35, low=57, high=70, pattern=CHANK)
    else:
        s.line(t["A"], ins.epiano, 0.95, -0.05, o, legato=0.95, shift=12, bright=0.8)
        comp(s, ch["A"], o, 0.14)
        s.roots(ch["A"], o, gain=0.6)

    o = at["C"]
    s.section("C")
    s.line(t["C"], ins.epiano, 1.0, -0.05, o, legato=0.95, bright=0.8)
    s.broken(ch["C"], ins.kalimba, o, gain=0.2, low=55, high=74, step=0.5 if full else 1.0, pan=0.3, ring=0.6)
    s.roots(ch["C"], o, gain=0.6)

    o = at["Rest"]
    s.section("Rest")
    s.line(t["R"], ins.epiano, 1.0, -0.05, o, legato=1.0, bright=1.0)
    s.pad(ch["Rest"], o, gain=0.1, low=48, high=62)
    p, q = s.bars(ch["Rest"], o, 0, 3)
    s.roots(p, q, gain=0.45)
    p, q = s.bars(ch["Rest"], o, 3, 1)
    s.roots(p, q, gain=0.55)
    if full:
        s.hits(1, q, ((1, 0.5), (2, 0.6), (3, 0.8)), _brush, 0.5, 0.2)

    o = at["B'"]
    s.section("B'")
    s.line(t["B"], ins.clarinet, 0.9, -0.12, o, legato=0.92)
    if full:
        s.line(t["B"], ins.epiano, 0.4, 0.25, o, shift=12, legato=0.95, bright=0.8)
        s.harmony(t["B"], ch["B"], ins.flute, 0.3, 0.2, o, legato=0.9)
        comp(s, ch["B"], o, 0.17)
        s.bass(ch["B"], o, gain=0.74)
        s.hits(8, o, BRUSH, _brush, 0.6, 0.2)
        s.strum(ch["B"], o, 0.14, 0.35, low=57, high=70, pattern=CHANK)
    else:
        comp(s, ch["B"], o, 0.16)
        s.bass(ch["B"], o, gain=0.6)

    o = at["Outro"]
    s.section("Outro")
    s.line(t["O"], ins.epiano, 0.9, -0.05, o, legato=1.0, bright=0.8)
    p, q = s.bars(ch["Outro"], o, 0, 1)
    comp(s, p, q, 0.14)
    s.roots(p, q, gain=0.55)
    _ending(s, o + 4, full)

    s.presence(gain=0.3)
    return s.finish(-20, wet=0.17, room=0.42), s.notes


def _ending(s, at, full):
    """끝 마디: 뿌리 없는 F 6·9 (A C D G) 를 일렉트릭 피아노가 일곱 박 쥐고, 칼림바가 높이 F A C."""
    s.note(at, ins.soft_bass, 41, 7.0, 0.7, -0.05)
    for j, m in enumerate((57, 62, 67, 72)):  # A3 D4 G4 C5
        s.note(at + 0.05 * j, ins.epiano, m, 7.0, 0.2, -0.25 + 0.15 * j, bright=0.6)
    for k, m in enumerate((77, 81, 84)):  # F5 A5 C6
        s.note(at + 2 + 0.5 * k, ins.kalimba, m, 2.0, 0.3, 0.25, ring=1.0)
    if full:
        s.note(at + 1, ins.clarinet, 69, 3.0, 0.3, -0.1)


# ---------------------------------------------------------------- 가을 아침 징글

def morning():
    """SFX_Jingle_Morning_Autumn. 선율은 계절 넷이 같고 (music.M_TUNE) 악기만 가을이다:
    일렉트릭 피아노가 부르고 클라리넷이 마지막 G 를 길게 받는다. 끝 화음은 C 6·9, 솔 북이 한 번 쓸린다."""
    s = music.Song("SFX_Jingle_Morning_Autumn", 22050, 4, loop=False, tail=1.0)
    n = parse(music.M_TUNE)
    s.line(n, ins.epiano, 0.95, -0.05, legato=1.0, bright=1.0)
    s.line(n, ins.kalimba, 0.2, 0.25, shift=12, ring=0.5)
    s.note(3.5, ins.clarinet, 67, 1.4, 0.45, -0.15)
    for j, m in enumerate((52, 57, 62, 67)):  # E3 A3 D4 G4
        s.note(3 + 0.03 * j, ins.epiano, m, 1.0, 0.24, -0.3 + 0.2 * j, bright=0.6)
    s.note(3, ins.soft_bass, 48, 1.0, 0.7, -0.05)
    s.put(2.9, ins.brush(s.rng, 0.8, 0.5), 0.5, 0.25)
    s.presence(gain=0.3)
    return s.finish(-19, wet=0.18, room=0.42, integrated=False), s.notes
