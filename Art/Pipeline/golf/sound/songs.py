"""나머지 곡: 마당, 골목, 골프장, 이야기 그림 넷, 엔딩, 크레딧. 전부 거실의 가락(music.py)을 이어받은 편곡이다.

하나의 가락이 게임을 따라간다.
  코스     아침의 거실 → 한낮의 마당 → 저녁의 골목 → 새벽의 골프장. 조는 모두 사장조라 도장과 소식의 음이 어디서나 맞는다
  이야기    그림 넷이 가락의 첫 여덟 마디를 두 마디씩 나눠 갖는다. 넷 다 끝을 닫지 않는다. 닫는 것은 엔딩이다
  엔딩     Low 만으로 언제까지나 기다린다 (가락이 없고, 서두르게 하는 북도 없다). 공을 치면 Top 의 가락이 피어난다
  크레딧    타이틀에 나는 거실의 곡과 빠르기, 조, 화음, 낮은 층이 같다. 어디서 넘어가도 같은 곡이 이어지는 것처럼 들린다
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

from dataclasses import dataclass
from typing import Callable

import instruments as ins
import kit
import music
from music import A_CHORDS, A_CHORDS_CLOSE, A_CLOSE, A_OPEN, B_CHORDS, B_TUNE, BGM_LUFS, BOSSA, comping, living_form, living_room, master_stems, progression, shifted, tune
from score import parse, voicing

music.CHORDS.setdefault("7sus4", (0, 5, 7, 10))

# 새 구절. 마당과 골목에만 나온다: 거실의 가락이 집 안을 맴돈다면 이것은 위로 열린다
C_TUNE = """G5q. E5e E5q D5q | F#5q. D5e D5h | D5q B4q D5q F#5q | E5h. rq |
C5q. D5e E5q G5q | F#5q. E5e D5q A4q | B4q D5e B4e~ B4h | A4h rh"""
C_CHORDS = "Cmaj7 | D7 | Bm7 | Em7 | Am7 | D7 | Gmaj7 | D7"
DUSK_CHORDS = "Em7 | Cmaj7 | Am7 | D7 | Bm7 | E7 | Am7 | D7"            # 저녁: 같은 가락을 마단조 쪽에서 시작한다
DAWN_CHORDS = "Gmaj7 | Cmaj7 | Am7 | D7sus4 | Bm7 | Em7 | Am7 | D7sus4"  # 엔딩: 조르지 않는 화음만
DAWN_CLOSE = "Gmaj7 | Cmaj7 | Am7 | D7sus4 | Bm7 Em7 | Am7 D7sus4 | G6 | Cmaj7"


def form_of(*parts):
    """((박, 가락, 화음), …) → (가락, 화음)."""
    melody, prog = [], []
    for at, t, c in parts:
        melody += shifted(tune(t), at)
        prog += shifted(progression(c), at)
    return melody, prog


class Song(music.Song):
    # ------------------------------------------------ 느린 곡의 낮은 층

    def slow_bass(self, prog, gain=1.0, ring=1.9):
        """뿌리를 길게 누르고 셋째 박에 5음 (ring 박 동안). 당김음이 없어 앉아 있는 느낌이 난다."""
        for b, l, pcs in prog:
            root = voicing([pcs[0]], 38, 50)[0]
            fifth = root + (pcs[2] - pcs[0]) % 12
            fifth = fifth - 12 if fifth > 50 else fifth
            self.note(b, ins.soft_bass, root, min(l, 2) * 0.96, gain)
            if l >= 4:
                self.note(b + 2, ins.soft_bass, fifth, ring if b == prog[-1][0] else 1.9, gain * 0.75)

    def broken(self, prog, gain=1.0, pan=0.0, low=55, high=72, steps=(0, 1, 2, 1), every=0.5, inst=kit.felt_piano, held=1.6):
        """화음을 하나씩 풀어 친다. 세기를 조금씩 달리해 기계처럼 들리지 않게 한다."""
        for b, l, notes in comping(prog, low, high):
            for k in range(int(l / every)):
                accent = 1.0 if k % 4 == 0 else 0.68
                self.note(b + k * every, inst, notes[steps[k % len(steps)] % len(notes)], held, gain * accent * self.rng.uniform(0.86, 1.0), pan)

    # ------------------------------------------------ 위의 층

    def stroll(self, prog, gain=1.0, pan=0.3):
        """산책하는 우쿨렐레: 한 박에 한 번, 엇박에 위로 가볍게."""
        for b, l, notes in comping(prog, 59, 75):
            for k, vel, way in ((0, 1.0, 1), (1, 0.7, 1), (1.5, 0.45, -1), (2, 0.9, 1), (3, 0.7, 1), (3.5, 0.45, -1)):
                if k < l:
                    for j, m in enumerate(notes if way > 0 else notes[::-1]):
                        self.note(b + k + j * 0.018, ins.uke, m, 0.42, gain * vel, pan, bright=0.8)

    def comp(self, prog, inst, hits, gain=1.0, pan=0.25, low=57, high=73, length=1.4):
        for b, l, notes in comping(prog, low, high):
            for k, v in hits:
                if k < l:
                    for j, m in enumerate(notes):
                        self.note(b + k + 0.01 * j, inst, m, min(length, l - k), gain * v, pan)


# ================================================================ 마당. 126, 서른두 마디 (61 초)

YARD = 21000


def backyard_form():
    return form_of((0, A_OPEN, A_CHORDS), (32, C_TUNE, C_CHORDS), (64, B_TUNE, B_CHORDS), (96, A_CLOSE, A_CHORDS_CLOSE))


def backyard():
    """한낮. 휘파람, 마림바, 피리, 그리고 모두 함께. 우쿨렐레가 산책하고 손 북이 무릎을 친다."""
    low, top = Song("BGM_Backyard_Low", YARD, 128), Song("BGM_Backyard_Top", YARD, 128)
    _, prog = backyard_form()
    low.bossa_bass(prog, gain=0.7)
    low.low_pad(prog, gain=0.5)
    low.feet(32, gain=0.42)

    top.stroll(prog, gain=0.25)
    for b in range(32):
        for k in (1, 3):
            top.put(4 * b + k, ins.hand_drum(top.rng, 240, 0.5), 0.34, -0.3)
        for k in range(8):
            top.put(4 * b + k / 2, kit.sand(top.rng, 0.65 if k % 2 else 0.35), 0.5, 0.42)
    top.line(tune(A_OPEN), kit.whistle, 0.62, -0.08, legato=0.92, shift=12)
    top.line(tune(C_TUNE), ins.marimba, 0.8, -0.15, 32)
    top.line([x for x in tune(C_TUNE) if x[1] >= 1.5], ins.kalimba, 0.28, 0.25, 32, shift=12, ring=0.7)
    top.line(tune(B_TUNE), ins.flute, 0.62, -0.05, 64, 0.92)
    for b, l, notes in comping(shifted(progression(B_CHORDS), 64), 67, 82):  # 피리 뒤에서 마림바가 엇박으로 콩콩
        for k in (0.5, 1.5, 2.5, 3.5):
            if k < l:
                top.note(b + k, ins.marimba, notes[int(k) % 3], 0.4, 0.26, 0.3)
    close = tune(A_CLOSE)
    top.line(close, kit.whistle, 0.5, -0.12, 96, 0.92, shift=12)
    top.line(close, ins.marimba, 0.6, 0.12, 96)
    top.line(parse("G5e D5e B4e D5e E5q D5q"), ins.marimba, 0.42, 0.2, 124)  # 처음으로 돌아가는 징검다리
    return master_stems([low.room(0.07, 0.26), top.room(0.13, 0.3)], BGM_LUFS, True), {"Low": low.notes, "Top": top.notes}


# ================================================================ 골목. 98, 스물네 마디 (59 초)

DUSK = 27000


def alley_form():
    return form_of((0, A_OPEN, DUSK_CHORDS), (32, C_TUNE, C_CHORDS), (64, A_CLOSE, A_CHORDS_CLOSE))


def alley():
    """저녁. 클라리넷이 부르고 전자 피아노가 창문 불빛처럼 깜빡인다. 붓 북은 쓸기만 한다."""
    low, top = Song("BGM_Alley_Low", DUSK, 96), Song("BGM_Alley_Top", DUSK, 96)
    _, prog = alley_form()
    low.slow_bass(prog, gain=0.66)
    low.low_pad(prog, gain=0.52)
    for b in range(24):
        low.put(4 * b, kit.surdo(low.rng, 0.5), 0.32)
        low.put(4 * b + 2.5, kit.surdo(low.rng, 0.35), 0.32)

    top.comp(prog, ins.epiano, ((0.5, 0.8), (2, 0.6), (3.5, 0.45)), gain=0.26, pan=0.28)
    for b in range(24):
        for k in range(4):
            top.put(4 * b + k, kit.swish(top.rng, 0.58, 1.0 if k % 2 == 0 else 0.7), 0.7, -0.25)
        for k in (1, 3):
            top.put(4 * b + k, ins.brush(top.rng, 0.6, 0.16), 0.4, -0.25)
    a, c, close = tune(A_OPEN), tune(C_TUNE), tune(A_CLOSE)
    top.line(a, ins.clarinet, 0.66, -0.08, legato=0.94)
    top.line(c, ins.kalimba, 0.66, -0.12, 32, ring=0.9)
    top.line([x for x in c if x[1] >= 1.5], ins.music_box, 0.22, 0.3, 32, shift=12, ring=0.7)
    top.line(close, ins.clarinet, 0.6, -0.08, 64, 0.94)
    top.line([x for x in close if x[1] >= 1], ins.celesta, 0.26, 0.26, 64, shift=12, ring=0.7)
    top.line(parse("rh rq B5e A5e | G5q D5q E5h"), ins.kalimba, 0.32, 0.25, 88)
    return master_stems([low.room(0.1, 0.4), top.room(0.2, 0.45)], BGM_LUFS, True), {"Low": low.notes, "Top": top.notes}


# ================================================================ 새벽의 골프장. 93, 스물네 마디 (62 초)

LAWN = 28500


def lawn_form():
    return form_of((0, A_OPEN, A_CHORDS), (32, B_TUNE, B_CHORDS), (64, A_CLOSE, A_CHORDS_CLOSE))


def lawn():
    """푸른 새벽에서 해돋이로. 첼레스타 하나로 시작해 피리, 그리고 장난감 피아노와 우쿨렐레가 차례로 깨어난다. 북이 없다."""
    low, top = Song("BGM_Lawn_Low", LAWN, 96), Song("BGM_Lawn_Top", LAWN, 96)
    _, prog = lawn_form()
    low.slow_bass(prog, gain=0.66)
    low.low_pad(prog, gain=0.8)

    top.broken(prog[:8], 0.24, 0.2, steps=(0, 2, 1, 2), every=1.0, held=2.2)
    top.broken(prog[8:], 0.25, 0.2, steps=(0, 1, 2, 1))
    a, b, close = tune(A_OPEN), tune(B_TUNE), tune(A_CLOSE)
    top.line(a, ins.celesta, 0.72, -0.1, ring=0.9)
    top.line(b, ins.flute, 0.55, -0.08, 32, 0.95)
    for st, l, notes in comping(shifted(progression(B_CHORDS), 32), 74, 89):
        top.note(st + 1, ins.music_box, notes[-1], 1, 0.18, 0.35, ring=0.8)
    top.line(close, ins.toy_piano, 0.72, -0.12, 64)
    top.line(close, ins.flute, 0.36, 0.12, 64, 0.95)
    top.bossa_strum([x for x in prog if x[0] >= 64], gain=0.22)
    for k in range(8, 24):
        top.put(4 * k + 2, kit.swish(top.rng, 0.7, 0.8), 0.6, 0.3)
    return master_stems([low.room(0.14, 0.5), top.room(0.24, 0.55)], BGM_LUFS, True), {"Low": low.notes, "Top": top.notes}


# ================================================================ 이야기 그림 넷. 94.5, 두 마디와 여운 (한 번)

STORY = 28000
STORY_TAIL = 2.0
STORY_PARTS = {  # 이름 (StoryPage 와 같다) → (가락의 마디, 화음)
    "Start": (0, "Gmaj7 | Em7"), "AfterLiving": (2, "Am7 | D7"), "AfterBackyard": (4, "Bm7 | E7"), "AfterAlley": (6, "Am7 | D7sus4"),
}


def story_form(page):
    bar, chords = STORY_PARTS[page]
    return form_of((0, "|".join(A_OPEN.split("|")[bar:bar + 2]), chords))


def story(page):
    """그림 한 장에 두 마디. 악기는 그 그림의 때를 따른다: 아침의 장난감 피아노, 한낮의 마림바, 저녁의 클라리넷, 새벽의 첼레스타."""
    s = Song(f"BGM_Story_{page}", STORY, 8, loop=False, tail=STORY_TAIL)
    melody, prog = story_form(page)
    b, l, pcs = prog[-1]
    s.slow_bass(prog, gain=0.62, ring=3.6)
    s.low_pad(prog[:-1] + [(b, l + 2, pcs)], gain=0.4)
    if page == "Start":
        s.line(melody, ins.toy_piano, 0.95, -0.1)
        s.comp(prog, ins.uke, ((0.5, 0.8), (2, 1.0), (3, 0.6)), gain=0.32)
    elif page == "AfterLiving":
        s.line(melody, ins.marimba, 0.85, -0.1)
        s.line(melody, ins.flute, 0.3, 0.12, legato=0.92)
        s.stroll(prog, gain=0.24)
    elif page == "AfterBackyard":
        s.line(melody, ins.clarinet, 0.7, -0.08, legato=0.94)
        s.comp(prog, ins.epiano, ((0.5, 0.8), (2, 0.7)), gain=0.28)
        for k in range(8):
            s.put(k, kit.swish(s.rng, 0.58, 0.8), 0.6, 0.25)
    else:
        s.line(melody, ins.celesta, 0.8, -0.1, ring=0.9)
        s.broken(prog, 0.26, 0.2)
    top = comping(prog, 74, 89)[-1][2]
    for k, m in enumerate((top[0], top[-1])):  # 끝을 닫지 않는 물음표 둘
        s.note(7 + 0.5 * k, ins.music_box, m, 1, 0.36, 0.25, ring=0.9)
    return master_stems([s.room(0.2, 0.45)], BGM_LUFS, False), {"All": s.notes}


# ================================================================ 엔딩. 88, 열여섯 마디 (43.5 초)

SUNRISE = 30000


def ending_form():
    return form_of((0, A_OPEN, DAWN_CHORDS), (32, A_CLOSE, DAWN_CLOSE))


def ending():
    """해돋이. Low 는 천을 댄 피아노가 화음을 풀고 오르골이 네 마디에 한 번 두 음을 놓는다. 혼자서도 온전하고 어디서도 끝나려 하지 않는다.
    Top 은 피리와 멜로디언의 가락, 낮은 활 줄, 우쿨렐레. 플레이어가 공을 치는 순간 피어난다."""
    low, top = Song("BGM_Ending_Low", SUNRISE, 64), Song("BGM_Ending_Top", SUNRISE, 64)
    melody, prog = ending_form()
    low.slow_bass(prog, gain=0.6)
    low.low_pad(prog, gain=0.75)
    low.broken(prog, 0.42, 0.1, steps=(0, 1, 2, 1, 2, 1, 2, 1))
    for b, l, notes in comping(prog, 76, 91):
        if b % 16 == 4:
            low.note(b + 2.5, ins.music_box, notes[0], 1, 0.2, 0.25, ring=1.0)
            low.note(b + 3, ins.music_box, notes[-1], 1, 0.24, 0.25, ring=1.0)

    top.line(melody, ins.flute, 0.66, -0.1, legato=0.95)
    top.line(melody, ins.melodica, 0.26, 0.14, legato=0.92)
    top.line([x for x in melody if x[1] >= 1.5], ins.celesta, 0.26, 0.28, shift=12, ring=0.9)
    top.bossa_strum(prog, gain=0.3)
    for b, l, notes in comping(prog, 52, 65):
        top.note(b, ins.bowed, notes[0], l * 0.95, 0.4, -0.28)
    for k in range(16):
        top.put(4 * k + 2, kit.swish(top.rng, 0.7, 0.9), 0.7, 0.3)
    return master_stems([low.room(0.18, 0.55), top.room(0.22, 0.55)], BGM_LUFS, True), {"Low": low.notes, "Top": top.notes}


# ================================================================ 크레딧. 거실의 곡과 같은 117.6, 스물네 마디 (49 초)

def credits_form():
    return form_of((0, A_OPEN, A_CHORDS), (32, A_CLOSE, A_CHORDS_CLOSE), (64, B_TUNE, B_CHORDS))


def credits():
    """규칙서의 마지막 장들. 공을 치고 받는 사이에 난다: 거실의 곡에 온 동네의 악기가 하나씩 들른다 (휘파람, 클라리넷, 마림바와 첼레스타)."""
    s = Song("BGM_Credits", BOSSA, 96)
    _, prog = credits_form()
    s.bossa_bass(prog, gain=0.66)
    s.low_pad(prog, gain=0.5)
    s.feet(24, gain=0.36)
    s.bossa_strum(prog, gain=0.33)
    s.clave(24, gain=0.42)
    s.sand(24, gain=0.65)
    a, close, b = tune(A_OPEN), tune(A_CLOSE), tune(B_TUNE)
    s.line(a, kit.whistle, 0.42, 0.1, legato=0.92, shift=12)
    s.line(a, ins.toy_piano, 0.72, -0.14)
    s.line(close, ins.clarinet, 0.52, -0.1, 32, 0.92)
    s.harmony(close, shifted(progression(A_CHORDS_CLOSE), 0), ins.melodica, 0.26, 0.2, 32, 0.9)
    s.line(parse("rh rq B5e A5e | G5q D5q E5e G5e re D5e"), ins.toy_piano, 0.42, 0.25, 56)
    s.line(b, ins.marimba, 0.66, -0.12, 64)
    s.line([x for x in b if x[1] >= 1.5], ins.celesta, 0.3, 0.26, 64, shift=12, ring=0.7)
    return master_stems([s.room(0.16, 0.36)], BGM_LUFS, True), {"All": s.notes}


# ================================================================ 목록

@dataclass(frozen=True)
class Track:
    """곡 하나. 파일이 둘이면 첫째가 낮은 층, 둘째가 위의 층이다."""
    title: str
    files: tuple
    build: Callable   # () → (파일마다의 소리, 낸 음)
    form: Callable    # () → (가락, 화음)
    beat: int         # 한 박의 표본 수
    beats: int
    loop: bool = True


def _living():
    low, top, notes = living_room()
    return [low, top], notes


TRACKS = (
    Track("거실", ("BGM_LivingRoom_Low", "BGM_LivingRoom_Top"), _living, living_form, BOSSA, 128),
    Track("마당", ("BGM_Backyard_Low", "BGM_Backyard_Top"), backyard, backyard_form, YARD, 128),
    Track("골목", ("BGM_Alley_Low", "BGM_Alley_Top"), alley, alley_form, DUSK, 96),
    Track("골프장", ("BGM_Lawn_Low", "BGM_Lawn_Top"), lawn, lawn_form, LAWN, 96),
    *[Track(f"이야기 {page}", (f"BGM_Story_{page}",), lambda page=page: story(page), lambda page=page: story_form(page), STORY, 8, False) for page in STORY_PARTS],
    Track("엔딩", ("BGM_Ending_Low", "BGM_Ending_Top"), ending, ending_form, SUNRISE, 64),
    Track("크레딧", ("BGM_Credits",), credits, credits_form, BOSSA, 96),
)
