"""겨울 아침 곡 `BGM_Day_Winter` (편곡 둘: _Full, _Light) 와 겨울 아침 징글 (M10e S7, Q2 = B). 눈 오는 날에도 이 곡이다.

봄 곡 (spring.py) 과 같은 틀 (music.Form) 이고 결만 다르다: 느리고, 쇠 건반이 반짝이고, 패드가 숨 쉰다.
  Full   첼레스타, 글로켄, 오르골, 부드러운 패드, 둥근 저음, 작은 방울
  Light  첼레스타와 패드만 부르고 받친다. 방울과 글로켄이 없다

C 장조, 80 BPM (한 마디 3 초). 한 번 흐르고 끝난다. 북이 없다 (방울만 박을 짚는다).

  마디  1– 4  Intro   패드 위에 첼레스타가 화음을 천천히 펼친다
        5–12  A       주제 (첼레스타), 높은 글로켄이 긴 음만 따라간다
       13–20  B       오르골이 한 옥타브 위에서 부르고 저음이 들어온다
       21–28  C       따뜻한 화음 (Dm7 G Em7 Am), 첼레스타가 낮게. 방울 없음
       29–32  쉼      아침 징글의 선율을 오르골이 혼자
       33–40  B'      가장 큰 곳 (오르골과 첼레스타 옥타브, 방울, 패드가 넓게)
       41–44  A''     주제의 앞 네 마디로 돌아와 C 화음으로

보상 음 (C 장조 5음) 은 C 장조 안이다. G·Em7 위의 C 만 반음 위가 된다 (검사가 몫을 적는다).
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
import spring
from score import parse

INTRO_CH = "Fmaj7 | C | Fmaj7 | Gsus4 G"
A_CH = "C | Fmaj7 | Am | G | F | C | Dm7 | Gsus4 G"
B_CH = "Am | F | C | G | Am | F | Dm7 | G"
C_CH = "Dm7 | G | Em7 | Am | Dm7 | G | C | C"
END_CH = "C | Fmaj7 | Dm7 G | C"

TUNES = {
    "A": "E5q. G5e C6q B5e G5e | A5h. G5e E5e | C6q. B5e A5q E5q | D5h. rq | A5q. G5e F5q A5q | G5q. E5e C5h | "
         "D5q. E5e F5q A5q | G5h B4h",
    "B": "E5q. A5e C6q B5q | A5h. G5q | E5q. G5e E5q C5q | D5h. rq | C5q. E5e A5q C6q | C6q. A5e F5h | "
         "F5q. E5e D5q A4q | B4h. rq",
    "C": "A4q. C5e D5q F5q | D5h. B4q | G4q. B4e E5q D5q | C5h. rq | F5q. E5e D5q C5q | B4q. C5e D5q G5q | "
         "E5h. G5q | C5h. rq",
    "R": spring.REST_TUNE,
    "E": "E5q. G5e C6q B5e G5e | A5h. G5e E5e | F5q E5q D5q B4q | C5h. rq",
}

SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "패드 위에 첼레스타가 화음을 천천히 펼친다"),
    ("A", 8, A_CH, "A", "주제. 첼레스타가 부르고 높은 글로켄이 긴 음만 따라간다"),
    ("B", 8, B_CH, "B", "오르골이 한 옥타브 위에서 부르고 저음과 방울이 들어온다"),
    ("C", 8, C_CH, "C", "따뜻한 화음. 첼레스타가 낮게, 패드가 받친다. 방울 없음"),
    ("Rest", 4, spring.REST_CH, "R", "쉼. 아침 징글의 선율을 오르골이 혼자"),
    ("B'", 8, B_CH, "B", "가장 큰 곳. 오르골과 첼레스타 옥타브, 방울, 넓은 패드"),
    ("A''", 4, END_CH, "E", "주제의 앞 네 마디로 돌아와 느려지며 C 화음으로 끝난다"),
)
LIGHT_TEXT = {
    "Intro": "패드 위에 첼레스타가 화음을 천천히 펼친다",
    "A": "주제. 첼레스타가 부르고 패드가 받친다",
    "B": "첼레스타가 한 옥타브 위에서 부르고 긴 저음",
    "C": "따뜻한 화음. 첼레스타가 낮게, 패드가 받친다",
    "Rest": "쉼. 아침 징글의 선율을 첼레스타가 혼자",
    "B'": "가장 큰 곳. 첼레스타 옥타브와 넓은 패드",
    "A''": "주제의 앞 네 마디로 돌아와 느려지며 C 화음으로 끝난다",
}
LEVEL = {"Full": {"Intro": 1.5, "A": 0.0, "B": 1.0, "C": 1.0, "Rest": -1.5, "B'": 1.5, "A''": 0.0},
         "Light": {"Intro": 1.5, "A": 0.0, "B": 0.5, "C": 1.0, "Rest": -1.5, "B'": 1.5, "A''": 0.0}}
FORM = music.Form(80, SECTIONS, TUNES, LEVEL, texts={"Light": LIGHT_TEXT})
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds

BELLS = ((0, 0.8), (1, 0.45), (2, 0.65), (3, 0.45))


def _bells(rng, vel):
    return ins.sleigh(rng, vel)


def pads(s, prog, at, gain=0.5, low=48, high=67):
    """부드러운 패드: 화음 음 넷을 마디 내내 쥔다."""
    for st, l, pcs in prog:
        for j, m in enumerate(music.voicing(pcs, low, high)[:4]):
            s.note(at + st, ins.warm_pad, m, l * 0.98, gain, -0.35 + 0.23 * j)


def song(arrangement):
    """BGM_Day_Winter_<arrangement> 의 (소리, 낸 음들)."""
    full = arrangement == "Full"
    s = music.Piece(f"BGM_Day_Winter_{arrangement}", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    s.section("Intro")
    o = at["Intro"]
    pads(s, ch["Intro"], o, 0.45)
    s.broken(ch["Intro"], ins.celesta, o, gain=0.3, low=60, high=81, step=1.0, pan=0.25, ring=0.9)
    p, q = s.bars(ch["Intro"], o, 2, 2)
    s.roots(p, q, gain=0.45)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.celesta, 1.0, -0.05, o, legato=1.0, ring=1.1)
    pads(s, ch["A"], o, 0.4)
    s.roots(ch["A"], o, gain=0.5)
    if full:
        s.line([x for x in t["A"] if x[1] >= 1.5], ins.glock, 0.18, 0.3, o, shift=12, ring=0.6)

    o = at["B"]
    s.section("B")
    if full:
        s.line(t["B"], ins.music_box, 0.85, 0.1, o, shift=12, legato=1.0, ring=1.1)
        s.line([x for x in t["B"] if x[1] >= 1], ins.celesta, 0.35, -0.2, o, ring=0.8)
        s.bass(ch["B"], o, gain=0.55)
        s.hits(8, o, BELLS, _bells, 0.5, 0.35)
    else:
        s.line(t["B"], ins.celesta, 0.95, 0.05, o, shift=12, legato=1.0, ring=1.0)
        s.roots(ch["B"], o, gain=0.55)
    pads(s, ch["B"], o, 0.38)

    o = at["C"]
    s.section("C")
    s.line(t["C"], ins.celesta, 1.0, -0.05, o, legato=1.0, ring=1.0)
    pads(s, ch["C"], o, 0.45, low=45, high=65)
    s.roots(ch["C"], o, gain=0.55)
    if full:
        s.broken(ch["C"], ins.music_box, o, gain=0.14, low=72, high=88, step=1.0, pan=0.35, ring=0.6)

    o = at["Rest"]
    s.section("Rest")
    s.line(t["R"], ins.music_box if full else ins.celesta, 0.9, 0.0, o, shift=12, legato=1.0, ring=1.2)
    pads(s, ch["Rest"], o, 0.25)
    p, q = s.bars(ch["Rest"], o, 3, 1)
    s.roots(p, q, gain=0.5)
    if full:
        s.hits(1, q, ((2, 0.5), (3, 0.7)), _bells, 0.45, 0.35)

    o = at["B'"]
    s.section("B'")
    s.line(t["B"], ins.music_box if full else ins.celesta, 0.85, 0.1, o, shift=12, legato=1.0, ring=1.1)
    s.line(t["B"], ins.celesta, 0.55, -0.15, o, legato=1.0, ring=1.0)
    pads(s, ch["B"], o, 0.45, low=45, high=72)
    if full:
        s.harmony(t["B"], ch["B"], ins.glock, 0.14, 0.3, o, ring=0.5)
        s.bass(ch["B"], o, gain=0.6)
        s.hits(8, o, BELLS, _bells, 0.6, 0.35)
    else:
        s.roots(ch["B"], o, gain=0.6)

    o = at["A''"]
    s.section("A''")
    s.line(t["E"], ins.celesta, 1.0, -0.05, o, legato=1.0, ring=1.1)
    p, q = s.bars(ch["A''"], o, 0, 3)
    pads(s, p, q, 0.38)
    s.roots(p, q, gain=0.5)
    _ending(s, o + 3 * 4, full)

    s.presence(fc=3200, gain=0.25)
    return s.finish(-20, wet=0.22, room=0.55), s.notes


def _ending(s, at, full):
    """끝 마디: 패드가 C add9 를 길게, 낮은 C, 첼레스타가 아침의 처음 세 음을 높이. 방울 하나."""
    for j, m in enumerate((48, 55, 62, 64, 67)):  # C3 G3 D4 E4 G4
        s.note(at, ins.warm_pad, m, 6.0, 0.4, -0.35 + 0.17 * j, release=1.5)
    s.note(at, ins.soft_bass, 36, 7.0, 0.6, -0.05)
    for k, m in enumerate((79, 84, 88)):  # G5 C6 E6
        s.note(at + 1.5 + 0.5 * k, ins.celesta, m, 2.0, 0.35, 0.25, ring=1.3)
    if full:
        s.put(at + 3, ins.sleigh(s.rng, 0.6), 0.4, 0.35)


# ---------------------------------------------------------------- 겨울 아침 징글

def morning():
    """SFX_Jingle_Morning_Winter. 선율은 계절 넷이 같고 (music.M_TUNE) 악기만 겨울이다:
    첼레스타가 부르고 글로켄이 한 옥타브 위, 끝 화음은 패드와 오르골, 방울이 박을 짚는다."""
    s = music.Song("SFX_Jingle_Morning_Winter", 22050, 4, loop=False, tail=1.0)
    n = parse(music.M_TUNE)
    s.line(n, ins.celesta, 0.95, -0.05, legato=1.0, ring=1.0)
    s.line(n, ins.glock, 0.16, 0.25, shift=12, ring=0.45)
    for j, m in enumerate((48, 55, 64, 67, 74)):  # C3 G3 E4 G4 D5
        s.note(3, ins.warm_pad, m, 1.0, 0.45, -0.3 + 0.15 * j, attack=0.08, release=0.9)
    for j, m in enumerate((72, 76, 79)):
        s.note(3 + 0.05 * j, ins.music_box, m + 12, 1.0, 0.3, 0.3, ring=0.9)
    s.note(3, ins.soft_bass, 48, 1.0, 0.6, -0.05)
    for b, v in ((0, 0.5), (2, 0.6), (3, 0.9)):
        s.put(b, ins.sleigh(s.rng, v), 0.45, 0.35)
    s.presence(fc=3200, gain=0.25)
    return s.finish(-19, wet=0.22, room=0.5, integrated=False), s.notes
