"""타이틀 곡 `BGM_Title` (M10e S7, Q2 = B). 타이틀 화면에서 되풀이된다 (고리).

마을의 주제 선율 (music.S_TUNE, 봄 곡의 A·B 와 아침 징글이 이 선율에서 나왔다) 을 오르골로 처음 들려준다.
봄 곡 (spring.py) 과 같은 틀 (music.Form) 이다. 고리라 끝이 없다: 마지막 마디의 C 에서 처음의 Fmaj7 로 넘어가고,
끝을 넘는 울림은 처음으로 감긴다.

C 장조, 84 BPM (한 마디 2.86 초), 28 마디 = 1:20. 편곡은 하나다.

  마디  1– 4  Intro   패드 위에 오르골이 화음을 천천히 펼친다
        5–12  A       주제 앞 (오르골), 긴 저음
       13–20  B       주제 뒤 (칼림바), 일렉트릭 피아노 화음, 피리가 긴 음을 받친다
       21–28  A'      주제 앞을 모두 함께: 칼림바와 오르골 옥타브, 피리 3도 아래, 우쿨렐레, 셰이커

보상 음 (C 장조 5음) 은 C 장조 안이다. 타이틀에서는 단추 소리만 얹힌다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
import winter

INTRO_CH = "Fmaj7 | C | Fmaj7 | Gsus4 G"
A_CH = "C | Am | F | G | C | Am | Dm7 G | C"
B_CH = "F | G | Em7 | Am | Dm7 | G | C | C"

_THEME = music.S_TUNE.split("|")
TUNES = {"A": "|".join(_THEME[:8]), "B": "|".join(_THEME[8:])}

SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "패드 위에 오르골이 화음을 천천히 펼친다"),
    ("A", 8, A_CH, "A", "주제 앞. 오르골이 부르고 긴 저음"),
    ("B", 8, B_CH, "B", "주제 뒤. 칼림바가 부르고 일렉트릭 피아노 화음, 피리가 긴 음을 받친다"),
    ("A'", 8, A_CH, "A", "주제 앞을 모두 함께. 칼림바와 오르골 옥타브, 피리 3도 아래, 우쿨렐레, 셰이커"),
)
LEVEL = {"Full": {"Intro": 3.0, "A": 0.0, "B": 0.5, "A'": 1.0}}
FORM = music.Form(84, SECTIONS, TUNES, LEVEL, loop=True, quiet="A", loud="A'")
TOTAL, TAIL = FORM.total, FORM.tail
score, seconds = FORM.score, FORM.seconds


def song(arrangement="Full"):
    """BGM_Title 의 (소리, 낸 음들). 고리."""
    s = music.Piece("BGM_Title", FORM, arrangement)
    t = FORM.tunes
    at = FORM.starts()
    ch = FORM.chords()

    o = at["Intro"]
    s.section("Intro")
    winter.pads(s, ch["Intro"], o, 0.35)
    s.broken(ch["Intro"], ins.music_box, o, gain=0.3, low=67, high=86, step=1.0, pan=0.2, ring=1.0)

    o = at["A"]
    s.section("A")
    s.line(t["A"], ins.music_box, 0.85, 0.05, o, shift=12, legato=1.0, ring=1.1)
    winter.pads(s, ch["A"], o, 0.3)
    s.roots(ch["A"], o, gain=0.5)

    o = at["B"]
    s.section("B")
    s.line(t["B"], ins.kalimba, 1.0, -0.05, o, legato=1.0, ring=1.0, bright=1.2)
    s.pad(ch["B"], o, gain=0.24)
    s.line([x for x in t["B"] if x[1] >= 1.5], ins.flute, 0.3, 0.25, o, shift=-12, legato=0.92)
    s.bass(ch["B"], o, gain=0.6)

    o = at["A'"]
    s.section("A'")
    s.line(t["A"], ins.kalimba, 1.0, -0.05, o, legato=1.0, ring=1.0, bright=1.3)
    s.line(t["A"], ins.music_box, 0.35, 0.3, o, shift=12, legato=1.0, ring=0.7)
    s.harmony(t["A"], ch["A"], ins.flute, 0.3, 0.2, o, legato=0.9)
    s.strum(ch["A"], o, 0.22, 0.35, pattern=((0, 1.0, 1), (1.5, 0.5, -1), (2, 0.8, 1), (3, 0.6, 1)))
    s.bass(ch["A"], o, gain=0.65)
    s.shake(8, at=o, gain=0.22)
    winter.pads(s, ch["A"], o, 0.22)

    s.presence()
    return s.finish(-20, wet=0.18, room=0.45), s.notes
