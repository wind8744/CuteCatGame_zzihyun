"""여름 아침 곡 `BGM_Day_Summer` (편곡 둘: _Full, _Light) 와 여름 아침 징글 (M10e S7, Q2 = B).

봄 곡 (spring.py) 과 같은 틀 (music.Form) 이고 결만 다르다: 나무 건반이 부르고 손 북이 통통 튄다.
  Full   마림바, 줄 뜯기 우쿨렐레 (엇박), 둥근 저음 (당김음), 손 북, 셰이커, 피리 같은 관, 높은 실로폰
  Light  마림바와 피리만 부르고, 우쿨렐레는 박에만, 손 북·셰이커·실로폰이 없다

F 장조, 100 BPM (한 마디 2.4 초). 한 번 흐르고 끝난다. 처음엔 G 장조로 지었으나 보상 음 (C 장조 5음) 의 C 가
G·Em·Bm 화음의 B 위에 반음으로 걸리는 시간이 54 % 라 F 장조로 옮겼다 (F 장조에는 보상 음이 반음 위가 되는 화음 음이 없다).

  마디  1– 4  Intro   마림바가 화음을 펼치고 셋째 마디에 손 북과 저음
        5–12  A       주제 (마림바, 엇박의 우쿨렐레)
       13–20  B       피리가 길게 부르고 마림바가 펼친다
       21–28  A'      주제에 피리가 3도 아래, 실로폰이 한 옥타브 위
       29–36  C       단조 쪽 화음, 낮은 마림바와 칼림바. 손 북은 첫 박만
       37–40  쉼      아침 징글의 선율 (F 장조로) 을 마림바가 혼자, 손 북이 아주 작게
       41–48  B'      가장 큰 곳 (피리 두 줄, 마림바 옥타브, 모든 타악)
       49–56  A''     돌아옴. 끝 두 마디가 느려져 F 화음으로
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
from score import parse

INTRO_CH = "F | Bbadd9 | F | Csus4 C"
A_CH = "F | Dm | Bb | C | F | Dm | Gm7 C | F"
B_CH = "Bb | C | Am7 | Dm | Gm7 | C | F | F"
C_CH = "Dm | Bb | F | C | Dm | Bb | Gm7 | C"
REST_CH = "F | Bbadd9 | F | Csus4 C"

TUNES = {
    "A": "A4e C5e F5q E5e F5e C5q | D5e F5e A5q G5e F5e D5q | Bb4e D5e F5q. D5e Bb4q | C5q. D5e E5e D5e C5q | "
         "A4e C5e F5q G5e A5e G5q | F5e D5e A4q. C5e D5q | Bb4e A4e G4q E4e G4e C5q | F4h. rq",
    "B": "D5q. C5e Bb4q F4q | E5q. D5e C5h | C5q. D5e E5q A4q | F5h. D5q | G5q. F5e D5q Bb4q | C5q. D5e E5q G5q | "
         "F5q. E5e C5q A4q | F5h rh",
    "C": "A4q. F4e D4q F4q | Bb4q. A4e F4h | C5q. A4e F4q A4q | G4h. rq | A4q. C5e D5q F5q | D5q. C5e Bb4q D5q | "
         "Bb4q. D5e G5q F5q | E5h. rq",
    "R": "C5e F5e A5q rh | D5e F5e D5q rh | C5e F5e A5e C6e D6q. C6e | G5h rh",  # 셋째 마디가 아침 징글의 선율 (F 장조로)
}

SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "마림바가 화음을 펼친다. 셋째 마디에 손 북과 저음"),
    ("A", 8, A_CH, "A", "주제. 마림바가 부르고 엇박의 우쿨렐레, 당김음 저음, 손 북과 셰이커"),
    ("B", 8, B_CH, "B", "피리가 길게 부르고 마림바가 펼친다. 높은 칼림바가 메아리"),
    ("A'", 8, A_CH, "A", "주제에 피리가 3도 아래, 실로폰이 한 옥타브 위"),
    ("C", 8, C_CH, "C", "단조 쪽 화음. 낮은 마림바와 칼림바, 손 북은 첫 박만, 셰이커 없음"),
    ("Rest", 4, REST_CH, "R", "쉼. 아침 징글의 선율을 마림바가 혼자, 손 북이 아주 작게"),
    ("B'", 8, B_CH, "B", "가장 큰 곳. 피리 두 줄, 마림바 옥타브, 모든 타악"),
    ("A''", 8, A_CH, "A", "돌아옴. 마지막 두 마디가 느려져 F 화음으로 끝난다"),
)
LIGHT_TEXT = {
    "Intro": "마림바가 4분으로 화음을 펼친다. 셋째 마디에 저음",
    "A": "주제. 마림바가 부르고 우쿨렐레는 첫·셋째 박만, 긴 저음",
    "B": "피리가 부르고 마림바가 4분으로 펼친다",
    "A'": "주제를 피리가 부르고 마림바가 펼친다",
    "C": "단조 쪽 화음. 낮은 마림바와 칼림바, 긴 저음",
    "Rest": "쉼. 아침 징글의 선율을 마림바가 혼자",
    "B'": "가장 큰 곳. 피리와 마림바 옥타브, 우쿨렐레",
    "A''": "돌아옴. 마지막 두 마디가 느려져 F 화음으로 끝난다",
}
LEVEL = {"Full": {"Intro": 3.0, "A": 0.0, "B": 1.5, "A'": 1.5, "C": 2.0, "Rest": 0.0, "B'": 1.5, "A''": 0.0},
         "Light": {"Intro": 3.5, "A": 0.0, "B": 0.8, "A'": 1.0, "C": 2.0, "Rest": 0.0, "B'": 1.5, "A''": -0.3}}
FORM = music.Form(100, SECTIONS, TUNES, LEVEL, texts={"Light": LIGHT_TEXT})
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds

ISLAND = ((0, 1.0, 1), (1.5, 0.55, -1), (2, 0.7, 1), (2.5, 0.5, -1), (3, 0.75, 1), (3.5, 0.5, -1))  # 엇박에 무게
DRUM = ((0, 1.0), (1.5, 0.55), (2, 0.8), (2.5, 0.4), (3.5, 0.6))
SLAP = ((1, 0.7), (3, 0.7))


def _drum(rng, vel):
    return ins.hand_drum(rng, 180, vel)


def _slap(rng, vel):
    return ins.hand_drum(rng, 260, vel, slap=True)


def bass(s, prog, at, gain=0.7):
    """당김음 저음: 첫 박 뿌리, 둘째 박 반에 5음, 넷째 박에 옥타브."""
    for st, l, pcs in prog:
        root = music.voicing([pcs[0]], 38, 50)[0]
        steps = ((0, root, 1.2), (1.5, root + 7, 0.8), (3, root + 12, 0.5), (3.5, root + 7, 0.4)) if l >= 4 else ((0, root, 1.2), (1.5, root + 7, 0.4))
        for b, m, d in steps:
            s.note(at + st + b, ins.soft_bass, m, d, gain, -0.05)


def percussion(s, bars, at, drum=1.0, slap=1.0, shaker=1.0):
    if drum:
        s.hits(bars, at, DRUM, _drum, 0.5 * drum, -0.2)
    if slap:
        s.hits(bars, at, SLAP, _slap, 0.4 * slap, 0.25)
    if shaker:
        s.shake(bars, at, gain=0.3 * shaker)


def song(arrangement):
    """BGM_Day_Summer_<arrangement> 의 (소리, 낸 음들)."""
    full = arrangement == "Full"
    s = music.Piece(f"BGM_Day_Summer_{arrangement}", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    s.section("Intro")
    o = at["Intro"]
    s.broken(ch["Intro"], ins.marimba, o, gain=0.34, low=55, high=76, step=0.5 if full else 1.0, pan=-0.25, mallet=0.7)
    p, q = s.bars(ch["Intro"], o, 2, 2)
    s.roots(p, q, gain=0.55, low=38)
    if full:
        s.hits(2, q, DRUM, _drum, 0.4, -0.2)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.marimba, 1.0, -0.05, o, legato=1.0, mallet=0.9)
    if full:
        s.strum(ch["A"], o, 0.26, 0.35, pattern=ISLAND)
        bass(s, ch["A"], o)
        percussion(s, 8, o, shaker=0.9)
    else:
        s.strums(ch["A"], (0, 2), o)
        s.roots(ch["A"], o, gain=0.6, low=38)

    o = at["B"]
    s.section("B")
    s.line(t["B"], ins.flute, 0.8, -0.1, o, legato=0.92)
    s.broken(ch["B"], ins.marimba, o, gain=0.24, low=55, high=74, step=0.5 if full else 1.0, pan=0.3, mallet=0.6)
    if full:
        s.line([x for x in t["B"] if x[1] >= 1], ins.kalimba, 0.28, 0.3, o, shift=12, ring=0.6)
        s.strum(ch["B"], o, 0.22, 0.35, pattern=ISLAND)
        bass(s, ch["B"], o, 0.66)
        percussion(s, 8, o, drum=0.8, slap=0.8, shaker=1.0)
    else:
        s.roots(ch["B"], o, gain=0.6, low=38)

    o = at["A'"]
    s.section("A'")
    if full:
        s.line(t["A"], ins.marimba, 0.95, -0.05, o, legato=1.0, mallet=0.9)
        s.harmony(t["A"], ch["A"], ins.flute, 0.34, 0.25, o, legato=0.9)
        s.line(t["A"], ins.xylophone, 0.22, 0.35, o, shift=12, mallet=0.6)
        s.strum(ch["A"], o, 0.26, 0.35, pattern=ISLAND)
        bass(s, ch["A"], o)
        percussion(s, 8, o)
    else:
        s.line(t["A"], ins.flute, 0.75, -0.1, o, legato=0.92)
        s.broken(ch["A"], ins.marimba, o, gain=0.24, low=55, high=74, step=1.0, pan=0.3, mallet=0.6)
        s.strums(ch["A"], (0, 2), o)
        s.roots(ch["A"], o, gain=0.6, low=38)

    o = at["C"]
    s.section("C")
    s.line(t["C"], ins.marimba, 0.95, -0.05, o, legato=1.0, mallet=0.6)
    s.line(t["C"], ins.kalimba, 0.3, 0.3, o, shift=12, ring=0.6)
    s.pad(ch["C"], o, gain=0.16)
    s.roots(ch["C"], o, gain=0.6, low=38)
    if full:
        s.hits(8, o, ((0, 0.8),), _drum, 0.4, -0.2)
        s.strums(ch["C"], (0, 2.5), o, gain=0.18)

    o = at["Rest"]
    s.section("Rest")
    s.line(t["R"], ins.marimba, 0.95, -0.05, o, legato=1.0, mallet=0.8)
    p, q = s.bars(ch["Rest"], o, 0, 3)
    s.roots(p, q, gain=0.45, low=38)
    if full:
        s.hits(4, o, ((0, 0.6), (2, 0.4)), _drum, 0.3, -0.2)
    p, q = s.bars(ch["Rest"], o, 3, 1)
    s.strums(p, (0, 2, 3) if full else (0, 2), q, gain=0.2)

    o = at["B'"]
    s.section("B'")
    s.line(t["B"], ins.flute, 0.85, -0.12, o, legato=0.92)
    s.line(t["B"], ins.marimba, 0.45, 0.25, o, legato=1.0, mallet=0.8)
    if full:
        s.harmony(t["B"], ch["B"], ins.flute, 0.34, 0.2, o, legato=0.9)
        s.line(t["B"], ins.xylophone, 0.2, 0.35, o, shift=12, mallet=0.6)
        s.strum(ch["B"], o, 0.26, 0.35, pattern=ISLAND)
        bass(s, ch["B"], o, 0.72)
        percussion(s, 8, o, drum=1.1, slap=1.0, shaker=1.1)
    else:
        s.strums(ch["B"], (0, 2), o)
        s.roots(ch["B"], o, gain=0.6, low=38)

    o = at["A''"]
    s.section("A''")
    s.line(t["A"], ins.marimba, 1.0, -0.05, o, legato=1.0, mallet=0.9)
    p, q = s.bars(ch["A"], o, 0, 6)
    if full:
        s.strum(p, q, 0.24, 0.35, pattern=ISLAND)
        bass(s, p, q)
        percussion(s, 6, q, drum=0.9, slap=0.8, shaker=0.8)
    else:
        s.strums(p, (0, 2), q)
        s.roots(p, q, gain=0.6, low=38)
    p, q = s.bars(ch["A"], o, 6, 1)
    s.strums(p, (0, 2), q, gain=0.2)
    s.roots(p, q, gain=0.55, low=38)
    _ending(s, o + 7 * 4, full)

    s.presence()
    return s.finish(-20, wet=0.15, room=0.35), s.notes


def _ending(s, at, full):
    """끝 마디: F 6·9 를 천천히 뜯고, 낮은 F 와 마림바가 아침의 처음 세 음 (F 장조로) 을 높이."""
    for j, m in enumerate((53, 60, 65, 69, 72, 74)):  # F3 C4 F4 A4 C5 D5
        s.note(at + 0.06 * j, ins.uke, m, 2.5, 0.28, 0.3)
    s.note(at, ins.soft_bass, 41, 7.0, 0.7, -0.05)
    for j, m in enumerate((57, 60, 65)):
        s.note(at, ins.epiano, m, 7.0, 0.16, -0.25 + 0.15 * j, bright=0.6)
    for k, m in enumerate((72, 77, 81)):  # C5 F5 A5
        s.note(at + 2 + 0.5 * k, ins.marimba, m, 1.0, 0.4, 0.25, mallet=0.6)
    if full:
        s.put(at + 1, ins.hand_drum(s.rng, 180, 0.7), 0.35, -0.2)


# ---------------------------------------------------------------- 여름 아침 징글

def morning():
    """SFX_Jingle_Morning_Summer. 선율은 계절 넷이 같고 (music.M_TUNE, C 장조 5음) 악기만 여름이다:
    마림바가 부르고 실로폰이 한 옥타브 위, 끝 화음은 우쿨렐레, 손 북 둘이 박을 짚는다."""
    s = music.Song("SFX_Jingle_Morning_Summer", 22050, 4, loop=False, tail=1.0)
    n = parse(music.M_TUNE)
    s.line(n, ins.marimba, 0.95, -0.05, legato=1.0, mallet=0.9)
    s.line(n, ins.xylophone, 0.2, 0.25, shift=12, mallet=0.6)
    for j, m in enumerate((48, 55, 60, 64, 67, 74)):  # C3 G3 C4 E4 G4 D5
        s.note(3 + 0.03 * j, ins.uke, m, 1.0, 0.34, 0.3)
    s.note(3, ins.soft_bass, 48, 1.0, 0.7, -0.05)
    s.note(3.5, ins.marimba, 79, 1.0, 0.4, 0.2, mallet=0.6)
    for b, v in ((0, 0.6), (2, 0.5), (3, 1.0)):
        s.put(b, ins.hand_drum(s.rng, 180, v), 0.4, -0.2)
    s.put(2.5, ins.hand_drum(s.rng, 260, 0.6, slap=True), 0.3, 0.25)
    s.presence()
    return s.finish(-19, wet=0.16, room=0.35, integrated=False), s.notes
