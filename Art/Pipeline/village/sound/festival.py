"""축제 곡 `BGM_Festival` (M10e S7, Q2 = B). 축제가 열린 동안 마을에서 되풀이된다 (고리).

봄 곡 (spring.py) 과 같은 틀 (music.Form) 이고 빠르고 들떠 있다: 실로폰과 마림바가 부르고 손뼉·탬버린·손 북이 박을 친다.
고리라 Intro 와 끝이 없다. 끝을 넘는 울림은 처음으로 감기고, 마지막 마디가 G 라 처음의 C 로 자연스럽게 넘어간다.

C 장조, 116 BPM (한 마디 2.07 초), 40 마디 = 1:23. 편곡은 하나다.

  마디  1– 8  A    주제 (실로폰 + 마림바), 우쿨렐레, 튀는 저음, 2·4 박 손뼉, 8분 탬버린, 손 북
        9–16  B    피리가 높이 부르고 마림바가 펼친다
       17–24  A'   주제에 피리가 3도 아래, 칼림바가 위
       25–32  C    단조 쪽 화음. 마림바가 낮게 부르고 손뼉이 쉬고 탬버린은 4분만 (숨 고르기)
       33–40  B'   가장 큰 곳. 피리와 실로폰 옥타브, 3도 아래 관, 모든 타악. 마지막 마디가 G 로 처음에 넘겨준다

보상 음 (C 장조 5음) 은 C 장조 안이다. G·Em7 위의 C 만 반음 위가 된다 (검사가 몫을 적는다).
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music

A_CH = "C | F | G | C | Am | F | Dm7 G | C"
B_CH = "F | G | Em7 | Am | F | G | C | C"
C_CH = "Am | F | C | G | Am | F | Dm7 | G"
B2_CH = "F | G | Em7 | Am | Dm7 | G | C | G"

TUNES = {
    "A": "G4e C5e E5e C5e G4q E4q | F4e A4e C5e A4e F4q A4q | G4e B4e D5e B4e G4q D4q | C5q. D5e C5q rq | "
         "A4e C5e E5e C5e A4q E4q | F4e A4e C5e D5e C5q A4q | D5e C5e A4e F4e G4e B4e D5q | C5q G4q C4q rq",
    "B": "A4q. C5e A4q F4q | B4q. D5e B4q G4q | G4q. B4e E5q D5q | C5h. rq | A4q. C5e F5q E5q | D5q. B4e G4q A4q | "
         "G4q. E4e C4q E4q | G4h rh",
    "C": "E5q. C5e A4q C5q | A4q. C5e F5h | E5q. G5e C6q G5q | D5h. rq | C5q. E5e A5q C6q | A5q. G5e F5q C5q | "
         "D5q. F5e A5q D6q | B5h. rq",
}

SECTIONS = (
    ("A", 8, A_CH, "A", "주제. 실로폰과 마림바, 우쿨렐레, 튀는 저음, 2·4 박 손뼉, 8분 탬버린, 손 북"),
    ("B", 8, B_CH, "B", "피리가 높이 부르고 마림바가 펼친다"),
    ("A'", 8, A_CH, "A", "주제에 피리가 3도 아래, 칼림바가 위"),
    ("C", 8, C_CH, "C", "숨 고르기. 단조 쪽 화음, 마림바가 낮게, 손뼉이 쉬고 탬버린은 4분만"),
    ("B'", 8, B2_CH, "B", "가장 큰 곳. 피리와 실로폰 옥타브, 모든 타악. 마지막 마디가 G 로 처음에 넘겨준다"),
)
LEVEL = {"Full": {"A": 0.0, "B": 0.5, "A'": 0.8, "C": 0.5, "B'": 1.2}}
FORM = music.Form(116, SECTIONS, TUNES, LEVEL, loop=True, quiet="C", loud="B'")
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds

POLKA = ((0, 1.0, 1), (1, 0.6, 1), (1.5, 0.45, -1), (2, 0.85, 1), (3, 0.6, 1), (3.5, 0.45, -1))
CLAP = ((1, 0.9), (3, 1.0))
TAMB = tuple((k / 2, 0.9 if k % 2 == 0 else 0.55) for k in range(8))
DRUM = ((0, 1.0), (0.75, 0.4), (2, 0.8), (2.5, 0.5))


def _clap(rng, vel):
    return ins.clap(rng, vel)


def _tamb(rng, vel):
    return ins.soft_tambourine(rng, vel)


def _drum(rng, vel):
    return ins.hand_drum(rng, 170, vel)


def bounce(s, prog, at, gain=0.7):
    """튀는 저음: 첫 박 뿌리, 둘째 박 5음, 셋째 박 뿌리, 넷째 박 반에 옥타브."""
    for st, l, pcs in prog:
        root = music.voicing([pcs[0]], 36, 48)[0]
        steps = ((0, root, 0.8), (1, root + 7, 0.5), (2, root, 0.8), (3, root + 7, 0.4), (3.5, root + 12, 0.4)) if l >= 4 else \
            ((0, root, 0.8), (1, root + 7, 0.5))
        for b, m, d in steps:
            if b < l:
                s.note(at + st + b, ins.soft_bass, m, d, gain, -0.05)


def percussion(s, bars, at, clap=1.0, tamb=1.0, drum=1.0, tamb_pattern=TAMB):
    if clap:
        s.hits(bars, at, CLAP, _clap, 0.5 * clap, -0.3)
    if tamb:
        s.hits(bars, at, tamb_pattern, _tamb, 0.22 * tamb, 0.4)
    if drum:
        s.hits(bars, at, DRUM, _drum, 0.45 * drum, -0.15)


def song(arrangement="Full"):
    """BGM_Festival 의 (소리, 낸 음들). 고리."""
    s = music.Piece("BGM_Festival", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.xylophone, 0.75, -0.05, o, shift=12, mallet=0.8)
    s.line(t["A"], ins.marimba, 0.6, 0.15, o, legato=1.0, mallet=0.8)
    s.strum(ch["A"], o, 0.24, 0.35, pattern=POLKA)
    bounce(s, ch["A"], o)
    percussion(s, 8, o)

    o = at["B"]
    s.section("B")
    s.line(t["B"], ins.flute, 0.75, -0.1, o, shift=12, legato=0.9)
    s.broken(ch["B"], ins.marimba, o, gain=0.26, low=55, high=74, step=0.5, pan=0.3, mallet=0.7)
    s.strum(ch["B"], o, 0.2, 0.35, pattern=POLKA)
    bounce(s, ch["B"], o, 0.66)
    percussion(s, 8, o, clap=0.9, drum=0.8)

    o = at["A'"]
    s.section("A'")
    s.line(t["A"], ins.xylophone, 0.75, -0.05, o, shift=12, mallet=0.8)
    s.line(t["A"], ins.marimba, 0.5, 0.15, o, legato=1.0, mallet=0.8)
    s.harmony(t["A"], ch["A"], ins.flute, 0.3, 0.25, o, legato=0.85)
    s.line(t["A"], ins.kalimba, 0.2, 0.35, o, shift=24, ring=0.4, bright=0.6)
    s.strum(ch["A"], o, 0.24, 0.35, pattern=POLKA)
    bounce(s, ch["A"], o)
    percussion(s, 8, o)

    o = at["C"]
    s.section("C")
    s.line(t["C"], ins.marimba, 0.95, -0.05, o, legato=1.0, mallet=0.6)
    s.pad(ch["C"], o, gain=0.14)
    s.strums(ch["C"], (0, 2), o, gain=0.18)
    s.roots(ch["C"], o, gain=0.55)
    percussion(s, 8, o, clap=0, tamb=0.8, drum=0.5, tamb_pattern=((0, 0.8), (1, 0.6), (2, 0.8), (3, 0.6)))

    o = at["B'"]
    s.section("B'")
    s.line(t["B"], ins.flute, 0.8, -0.12, o, shift=12, legato=0.9)
    s.line(t["B"], ins.xylophone, 0.4, 0.25, o, shift=12, mallet=0.7)
    s.harmony(t["B"], ch["B'"], ins.flute, 0.3, 0.2, o, legato=0.85)
    s.strum(ch["B'"], o, 0.24, 0.35, pattern=POLKA)
    bounce(s, ch["B'"], o, 0.72)
    percussion(s, 8, o, clap=1.1, tamb=1.1, drum=1.1)

    s.presence(gain=0.3)
    return s.finish(-20, wet=0.14, room=0.35), s.notes
