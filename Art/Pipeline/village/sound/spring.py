"""봄 아침 곡 `BGM_Day_Spring` (편곡 둘: _Full, _Light) 과 봄 아침 징글 (M10e S7, Q2 = B).

악보는 하나다. 편곡은 같은 악보를 누가 부르고 누가 받치는지만 다르다 (§2.2, §7-8).
  Full   칼림바, 줄 뜯기 우쿨렐레, FM 일렉트릭 피아노, 둥근 저음, 셰이커, 피리 같은 관
  Light  같은 선율을 칼림바·일렉트릭 피아노가 부르고, 우쿨렐레는 박에만, 셰이커와 두 번째 선율이 없다

C 장조, 96 BPM (한 마디 2.5 초). 고리가 아니라 한 번 흐르고 끝난다. 앞 16 마디 주제는 S1 시안 (`music.S_TUNE`) 이다.

  마디  1– 4  Intro   칼림바가 화음을 펼치고 저음과 우쿨렐레가 차례로 들어온다
        5–12  A       주제 앞 (칼림바)
       13–20  B       주제 뒤 (피리, 일렉트릭 피아노 화음)
       21–28  A'      주제 앞의 변주 (일렉트릭 피아노 + 높은 칼림바, 피리가 3도 아래)
       29–36  C       새 선율 (일렉트릭 피아노, 나란한 단조 쪽 화음, 셰이커 없음)
       37–40  쉼      아침 징글의 선율을 칼림바가 혼자 떠올린다
       41–48  B'      가장 큰 곳 (피리 두 줄, 높은 칼림바)
       49–56  A''     돌아옴. 마지막 두 마디가 느려지고 C 화음이 울리며 끝난다

반주의 음은 모두 C 장조 안이고, 보상 음 (C 장조 5음) 이 얹혀도 조가 같다. 검사는 `harmony_report` 가 한다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import instruments as ins
import music
from score import chords, parse, voicing

BEAT = music.BEAT_96
BAR = 4

INTRO_CH = "Cadd9 | Am | F | Gsus4 G"
A_CH = "C | Am | F | G | C | Am | Dm7 G | C"
B_CH = "F | G | Em7 | Am | Dm7 | G | C | C"
C_CH = "Am | Fmaj7 | C | G | Am | F | Dm7 | Gsus4 G"
REST_CH = "C | F | C | Gsus4 G"

C_TUNE = "E5h. D5e C5e | A4h. C5q | G5h E5q D5e C5e | D5w | E5h. G5q | A5h G5e F5e E5q | F5h E5q D5q | D5h. rq"
REST_TUNE = "G4e C5e E5q rh | A4e C5e F5q rh | G4e C5e E5e G5e A5q. G5e | D5h rh"  # 셋째 마디가 아침 징글의 선율 그대로

# (이름, 마디, 화음, 선율, 설명)
SECTIONS = (
    ("Intro", 4, INTRO_CH, None, "칼림바가 화음을 펼친다. 셋째 마디에 저음과 우쿨렐레"),
    ("A", 8, A_CH, "A", "주제 앞. 칼림바가 부르고 우쿨렐레·저음, 다섯째 마디부터 셰이커"),
    ("B", 8, B_CH, "B", "주제 뒤. 피리가 부르고 일렉트릭 피아노 화음, 높은 칼림바가 메아리"),
    ("A'", 8, A_CH, "A", "주제 앞의 변주. 일렉트릭 피아노 + 높은 칼림바, 피리가 3도 아래"),
    ("C", 8, C_CH, "C", "새 선율. 일렉트릭 피아노, 단조 쪽 화음, 셰이커·뜯기 없이 가라앉는다"),
    ("Rest", 4, REST_CH, "R", "쉼. 아침 징글의 선율을 칼림바가 혼자 떠올린다"),
    ("B'", 8, B_CH, "B", "가장 큰 곳. 피리 두 줄, 높은 칼림바, 셰이커"),
    ("A''", 8, A_CH, "A", "돌아옴. 칼림바가 다시 부르고, 마지막 두 마디가 느려져 C 화음으로 끝난다"),
)
# Light 의 구간 설명 (SECTIONS 의 설명은 Full 이다)
LIGHT_TEXT = {
    "Intro": "칼림바가 4분으로 화음을 펼친다. 셋째 마디에 저음과 우쿨렐레",
    "A": "주제 앞. 칼림바가 부르고 우쿨렐레는 첫·셋째 박만, 긴 저음",
    "B": "주제 뒤. 칼림바가 부르고 일렉트릭 피아노 화음",
    "A'": "주제 앞의 변주. 일렉트릭 피아노 + 높은 칼림바, 낮은 칼림바가 4분으로 펼친다",
    "C": "새 선율. 일렉트릭 피아노, 칼림바 4분 펼침, 긴 저음",
    "Rest": "쉼. 아침 징글의 선율을 칼림바가 혼자 떠올린다",
    "B'": "가장 큰 곳. 피리가 부르고 일렉트릭 피아노 화음 (셰이커 없음)",
    "A''": "돌아옴. 칼림바가 다시 부르고, 마지막 두 마디가 느려져 C 화음으로 끝난다",
}

# 구간마다의 크기 (dB). 안의 악기 무게를 두고 구간 전체를 올리고 내려 곡의 높낮이를 만든다:
# 처음은 작게, B' 가 가장 크게, C 는 가라앉고 쉼은 가장 작게. Light 는 높낮이가 더 평평하다
LEVEL = {"Full": {"Intro": 3.0, "A": 0.0, "B": 1.9, "A'": 3.0, "C": 2.1, "Rest": -1.8, "B'": 2.0, "A''": -0.1},
         "Light": {"Intro": 3.7, "A": 0.0, "B": 0.7, "A'": 3.3, "C": 2.4, "Rest": -1.9, "B'": 1.8, "A''": -0.6}}
TOTAL = sum(s[1] for s in SECTIONS) * BAR  # 224 박
RIT_FROM, RIT_LEN, RIT_SLOW = TOTAL - 6, 6.0, 0.36  # 마지막 여섯 박 동안 한 박이 1 → 1.36 배로 늘어난다
TAIL = 3.5


def _tunes():
    t = parse(music.S_TUNE)
    return {"A": [x for x in t if x[0] < 32], "B": [(b - 32, d, m) for b, d, m in t if b >= 32],
            "C": parse(C_TUNE), "R": parse(REST_TUNE)}


def score():
    """곡 전체를 박 위에: (구간들 [(이름, 시작 박, 마디, 설명)], 선율 [(박, 길이, 음)], 화음 [(박, 길이, 음들)])."""
    tunes = _tunes()
    sections, melody, prog, at = [], [], [], 0.0
    for name, bars, ch, tune, text in SECTIONS:
        sections.append((name, at, bars, text))
        prog += [(at + b, l, pcs) for b, l, pcs in chords(ch)]
        if tune:
            melody += [(at + b, d, m) for b, d, m in tunes[tune]]
        at += bars * BAR
    return sections, melody, prog


def slowed(beat):
    """끝의 느려짐을 넣은 박 (마지막 여섯 박 동안 한 박이 1 → 1 + RIT_SLOW 배로 늘어난다)."""
    x = min(max(beat - RIT_FROM, 0.0), RIT_LEN)
    return beat + RIT_SLOW * x * x / (2 * RIT_LEN) + RIT_SLOW * max(beat - RIT_FROM - RIT_LEN, 0.0)


def seconds(beat):
    """박 → 곡 안의 초."""
    return slowed(beat) * BEAT / 44100


class Spring(music.Song):
    """끝의 여섯 박이 조금씩 느려진다 (박을 초로 바꾸는 warp 를 늘인다)."""

    def __init__(self, name, arrangement):
        super().__init__(name, BEAT, TOTAL + RIT_SLOW * RIT_LEN / 2, loop=False, tail=TAIL)
        self.arrangement = arrangement
        self.level = 1.0

    def section(self, name):
        self.level = 10 ** (LEVEL[self.arrangement][name] / 20)

    def put(self, beat, x, gain=1.0, pan=0.0):
        super().put(beat, x, gain * self.level, pan)

    def warp(self, beat):
        return slowed(super().warp(beat))

    # ---- 반주의 벽돌 (music.Song 의 strum·bass·broken·pad·shake 에 더해)
    def roots(self, prog, at=0.0, gain=0.6, length=0.95):
        """마디마다 뿌리 하나를 길게 (조용한 구간)."""
        for s, l, pcs in prog:
            self.note(at + s, ins.soft_bass, voicing([pcs[0]], 36, 48)[0], l * length, gain, -0.05)

    def strums(self, prog, beats, at=0.0, gain=0.22, pan=0.35):
        """정한 박에만 내려 친다 (가벼운 우쿨렐레)."""
        self.strum(prog, at, gain, pan, pattern=tuple((b, 0.8 if b == 0 else 0.6, 1) for b in beats))


A_PAT = ((0, 1.0, 1), (1, 0.7, 1), (1.5, 0.5, -1), (2.5, 0.55, -1), (3, 0.8, 1), (3.5, 0.5, -1))
B_PAT = ((0, 1.0, 1), (1.5, 0.5, -1), (2, 0.8, 1), (3, 0.7, 1), (3.5, 0.5, -1))


def _bars(prog, at, first, count):
    """진행에서 first 마디부터 count 마디 (구간 안의 박으로)."""
    lo, hi = first * BAR, (first + count) * BAR
    return [(s - lo, l, p) for s, l, p in prog if lo <= s < hi], at + lo


def song(arrangement):
    """BGM_Day_Spring_<arrangement> 의 (소리, 낸 음들). arrangement 는 "Full" 또는 "Light"."""
    full = arrangement == "Full"
    s = Spring(f"BGM_Day_Spring_{arrangement}", arrangement)
    tunes = _tunes()
    at = {name: start for name, start, _, _ in score()[0]}
    ch = {name: chords(c) for name, _, c, _, _ in SECTIONS}

    # Intro: 칼림바가 처음 두 마디는 4분으로, 다음 두 마디는 8분으로 펼친다
    s.section("Intro")
    p, o = _bars(ch["Intro"], at["Intro"], 0, 2)
    s.broken(p, ins.kalimba, o, gain=0.34, low=55, high=76, step=1.0, pan=-0.25, ring=0.8)
    p, o = _bars(ch["Intro"], at["Intro"], 2, 2)
    s.broken(p, ins.kalimba, o, gain=0.3, low=55, high=76, step=0.5 if full else 1.0, pan=-0.25, ring=0.7)
    s.pad(ch["Intro"], at["Intro"], gain=0.16)
    s.roots(p, o, gain=0.55)
    s.strums(p, (0, 2), o, gain=0.2)

    # A: 칼림바가 부른다
    o = at["A"]
    s.section("A")
    s.line(tunes["A"], ins.kalimba, 1.1, -0.05, o, legato=1.0, ring=0.9, bright=1.3)
    if full:
        s.strum(ch["A"], o, 0.28, 0.35, pattern=A_PAT)
        s.bass(ch["A"], o, gain=0.7)
        s.shake(4, at=o + 16, gain=0.28)
    else:
        s.strums(ch["A"], (0, 2), o)
        s.roots(ch["A"], o, gain=0.6)

    # B: 피리 (Light 는 칼림바) 가 부르고 일렉트릭 피아노가 화음을 깐다
    o = at["B"]
    s.section("B")
    if full:
        s.line(tunes["B"], ins.flute, 0.8, -0.1, o, legato=0.92)
        s.line([x for x in tunes["B"] if x[1] >= 1], ins.kalimba, 0.3, 0.3, o, shift=12, ring=0.7)
        s.strum(ch["B"], o, 0.28, 0.35, pattern=B_PAT)
        s.bass(ch["B"], o, gain=0.7)
        s.shake(8, at=o, gain=0.34)
    else:
        s.line(tunes["B"], ins.kalimba, 1.0, -0.05, o, legato=1.0, ring=0.9, bright=1.2)
        s.strums(ch["B"], (0, 2), o)
        s.bass(ch["B"], o, gain=0.6)
    s.pad(ch["B"], o, gain=0.28 if full else 0.24)

    # A': 일렉트릭 피아노가 부르고 높은 칼림바가 겹친다. Full 은 피리가 3도 아래
    o = at["A'"]
    s.section("A'")
    s.line(tunes["A"], ins.epiano, 0.95, -0.1, o, legato=0.95, bright=0.9)
    s.line(tunes["A"], ins.kalimba, 0.34 if full else 0.3, 0.3, o, shift=12, legato=1.0, ring=0.6)
    if full:
        s.harmony(tunes["A"], ch["A"], ins.flute, 0.34, 0.25, o, legato=0.9)
        s.strum(ch["A"], o, 0.28, 0.35, pattern=B_PAT)
        s.bass(ch["A"], o, gain=0.72)
        s.shake(8, at=o, gain=0.32)
    else:
        s.broken(ch["A"], ins.kalimba, o, gain=0.2, low=55, high=72, step=1.0, pan=-0.3, ring=0.6)
        s.roots(ch["A"], o, gain=0.6)

    # C: 새 선율. 셰이커와 뜯기를 빼고 칼림바 펼침과 긴 저음만. Full 은 뒤 네 마디에 피리가 3도 아래로 돌아온다
    o = at["C"]
    s.section("C")
    s.line(tunes["C"], ins.epiano, 0.95, -0.05, o, legato=0.95, bright=0.8)
    s.broken(ch["C"], ins.kalimba, o, gain=0.24, low=52, high=72, step=0.5 if full else 1.0, pan=-0.3, ring=0.6)
    s.roots(ch["C"], o, gain=0.6)
    s.strums(ch["C"], (0,), o, gain=0.18)
    if full:
        late = [x for x in tunes["C"] if x[0] >= 16]
        s.harmony(late, ch["C"], ins.flute, 0.3, 0.25, o, legato=0.9)

    # 쉼: 칼림바 혼자 아침 징글의 선율. 화음은 일렉트릭 피아노가 아주 작게, 넷째 마디에 우쿨렐레가 B' 를 부른다
    o = at["Rest"]
    s.section("Rest")
    s.line(tunes["R"], ins.kalimba, 0.95, -0.05, o, legato=1.0, ring=1.0, bright=1.2)
    s.pad(ch["Rest"], o, gain=0.14)
    p, q = _bars(ch["Rest"], o, 0, 3)
    s.roots(p, q, gain=0.45)
    p, q = _bars(ch["Rest"], o, 3, 1)
    s.strums(p, (0, 2, 3) if full else (0, 2), q, gain=0.2)
    s.roots(p, q, gain=0.55)

    # B': 가장 큰 곳
    o = at["B'"]
    s.section("B'")
    s.line(tunes["B"], ins.flute, 0.85, -0.12, o, legato=0.92)
    s.pad(ch["B"], o, gain=0.26)
    if full:
        s.harmony(tunes["B"], ch["B"], ins.flute, 0.36, 0.2, o, legato=0.9)
        s.line(tunes["B"], ins.kalimba, 0.32, 0.3, o, shift=12, legato=1.0, ring=0.6)
        s.strum(ch["B"], o, 0.3, 0.35, pattern=A_PAT)
        s.bass(ch["B"], o, gain=0.74)
        s.shake(8, at=o, gain=0.38)
    else:
        s.strums(ch["B"], (0, 2), o)
        s.bass(ch["B"], o, gain=0.6)

    # A'': 칼림바가 다시 부르고 마지막 두 마디는 가라앉는다
    o = at["A''"]
    s.section("A''")
    s.line(tunes["A"], ins.kalimba, 1.1, -0.05, o, legato=1.0, ring=1.0, bright=1.3)
    p, q = _bars(ch["A"], o, 0, 6)
    if full:
        s.harmony([x for x in tunes["A"] if x[0] < 16], ch["A"], ins.flute, 0.28, 0.25, o, legato=0.9)
        s.strum(p, q, 0.27, 0.35, pattern=A_PAT)
        s.bass(p, q, gain=0.7)
        s.shake(4, at=o, gain=0.3)
    else:
        s.strums(p, (0, 2), q)
        s.roots(p, q, gain=0.6)
    p, q = _bars(ch["A"], o, 6, 1)
    s.strums(p, (0, 2), q, gain=0.2)
    s.roots(p, q, gain=0.55)
    _ending(s, o + 7 * BAR, full)

    s.presence()
    return s.finish(-20, wet=0.16, room=0.38), s.notes


def _ending(s, at, full):
    """끝 마디: 선율의 C 위에 천천히 뜯는 C add9, 낮은 C, 그리고 칼림바가 아침의 처음 세 음을 높이 한 번 더.
    저음과 일렉트릭 피아노는 일곱 박을 쥐어 저절로 사라지게 둔다 (짧게 쥐면 낮은 화음이 뚝 멎는다).
    우쿨렐레는 2.4 초를 넘게 쥐면 소리 끝이 잘리므로 (instruments.uke) 두 박 반만 쥐고 손으로 멈춘다."""
    for j, m in enumerate((48, 55, 60, 64, 67, 74)):  # C3 G3 C4 E4 G4 D5
        s.note(at + 0.06 * j, ins.uke, m, 2.5, 0.3, 0.3)
    s.note(at, ins.soft_bass, 36, 7.0, 0.7, -0.05)
    for j, m in enumerate((60, 64, 67)):
        s.note(at, ins.epiano, m, 7.0, 0.18, -0.25 + 0.15 * j, bright=0.6)
    for k, m in enumerate((67, 72, 76)):  # G4 C5 E5: 아침 징글의 첫 세 음
        s.note(at + 2 + 0.5 * k, ins.kalimba, m + 12, 2.0, 0.34, 0.25, ring=1.0)
    if full:
        s.note(at + 2, ins.flute, 79, 2.0, 0.22, -0.1)


# ---------------------------------------------------------------- 봄 아침 징글

def morning():
    """SFX_Jingle_Morning_Spring. 3 초 (120 BPM 한 마디 + 울림 1 초). 선율은 다른 계절과 같고 악기만 봄이다.

    S1 시안 B 에서 다듬은 것: 마지막 G 를 피리가 길게 받아 숨을 쉬고, 끝 화음 (C add9) 은 우쿨렐레를 천천히
    아래에서 위로 뜯는다. 높은 첼레스타는 줄였다 (봄 곡에 없는 악기라 곡과 결이 어긋났다)."""
    s = music.Song("SFX_Jingle_Morning_Spring", 22050, 4, loop=False, tail=1.0)
    n = parse(music.M_TUNE)
    s.line(n, ins.kalimba, 0.95, -0.05, legato=1.0, ring=0.9, bright=1.2)
    s.line(n, ins.celesta, 0.18, 0.25, shift=12, ring=0.5)
    s.note(3.5, ins.flute, 79, 1.3, 0.42, -0.15)
    for j, m in enumerate((48, 55, 60, 64, 67, 74)):  # C3 G3 C4 E4 G4 D5
        s.note(3 + 0.03 * j, ins.uke, m, 1.0, 0.36, 0.3)
    for j, m in enumerate((60, 64, 67)):
        s.note(3, ins.epiano, m, 1.0, 0.22, -0.3 + 0.2 * j, bright=0.6)
    s.note(3, ins.soft_bass, 48, 1.0, 0.7, -0.05)
    s.put(0, ins.soft_shaker(s.rng, 0.5), 0.22, 0.35)
    s.put(3, ins.soft_shaker(s.rng, 0.8), 0.3, 0.35)
    s.presence()
    return s.finish(-19, wet=0.18, room=0.4, integrated=False), s.notes
