"""마을의 곡. 선율은 전부 이 파일에서 새로 지었다 (M10e Q2 시안).

봄 주제 16 마디 (96 BPM, 40 초) 와 아침 징글을 두 가지 결로 만든다.
  A  오르골·칼림바: 작고 반짝인다. 북이 없다
  B  따뜻한 소편성 (추천): 칼림바, 줄 뜯기 우쿨렐레, FM 일렉트릭 피아노, 둥근 저음, 셰이커, 피리 같은 관

조는 C 장조. 주제의 첫 여덟 마디는 장조 5음만 써서 아침 징글과 보상 음이 같은 음을 나눈다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
import score
from dsp import peak
from score import chords, parse, voicing

BEAT_96 = 44100 * 60 / 96

S_TUNE = """G4e C5e E5q D5e C5e D5q | E5e G5e A5q G5h | A5e G5e E5e D5e C5q A4q | D5q. E5e D5h |
G4e C5e E5q D5e C5e D5q | E5e G5e A5q C6h | D6q C6e A5e G5q E5e D5e | C5h. rq |
A5q. G5e A5q C6q | G5q. E5e D5h | E5e G5e A5e G5e E5q D5q | C5q. D5e E5h |
F5q. E5e D5q A5q | G5q. A5e G5e E5e D5q | E5e D5e C5q G5q E5q | C5h. rq"""
S_CHORDS = "C | Am | F | G | C | Am | Dm7 G | C | F | G | Em7 | Am | Dm7 | G | C | C"

M_TUNE = "G4e C5e E5e G5e A5q. G5e"  # 아침 징글: 주제의 첫 마디를 한 번에 올라간다


UKE_HOLD = 2.2  # instruments.uke 는 소리를 2.4 초에서 자른다. 그보다 길게 쥐면 끝이 울리는 채로 잘려 딱 소리가 난다


class Song(score.Song):
    """마을의 편성: 뜯는 화음, 걷지 않는 저음, 셰이커."""

    def note(self, beat, inst, m, length, gain=1.0, pan=0.0, **kw):
        if inst is ins.uke and self.held(beat, length) > UKE_HOLD:
            raise ValueError(f"우쿨렐레를 {self.held(beat, length):.2f} 초 쥔다 (≤ {UKE_HOLD})")
        super().note(beat, inst, m, length, gain, pan, **kw)

    def strum(self, prog, at=0.0, gain=1.0, pan=0.3, low=60, high=73, pattern=((0, 1.0, 1), (1, 0.7, 1), (1.5, 0.5, -1), (2.5, 0.55, -1), (3, 0.8, 1), (3.5, 0.5, -1))):
        """우쿨렐레. (박, 세기, 1 이면 내려 치기·-1 이면 올려 치기). 줄 사이 14 ms."""
        for s, l, pcs in prog:
            v = voicing(pcs, low, high)[-4:]
            for b, vel, way in pattern:
                if b >= l:
                    continue
                order = v if way > 0 else v[::-1]
                for j, m in enumerate(order):
                    self.notes.append(m)
                    x = ins.uke(m, 0.45 * self.beat / 44100, self.rng, vel=vel * (1 if way > 0 else 0.8))
                    self.put(at + s + b + j * 0.014 * 44100 / self.beat, x, gain, pan)

    def bass(self, prog, at=0.0, gain=1.0, low=36):
        """둥근 저음: 첫 박에 뿌리를 길게, 셋째 박에 5음, 넷째 박 반에 뿌리로 돌아온다."""
        for s, l, pcs in prog:
            root = voicing([pcs[0]], low, low + 12)[0]
            fifth = root + 7
            steps = ((0, root, 1.4), (2, fifth, 0.9), (3.5, root, 0.4)) if l >= 4 else ((0, root, 1.4),)
            for b, m, d in steps:
                self.note(at + s + b, ins.soft_bass, m, d, gain, -0.05)

    def broken(self, prog, inst, at=0.0, gain=1.0, low=55, high=76, step=0.5, pan=-0.3, **kw):
        """펼친 화음: 뿌리, 5음, 옥타브, 3음 … 을 8분으로."""
        for s, l, pcs in prog:
            v = voicing(pcs, low, high)
            for k in range(int(round(l / step))):
                m = v[(0, 2, 3, 1, 2, 3, 1, 2)[k % 8] % len(v)]
                self.note(at + s + k * step, inst, m, step, gain * (1.0 if k % 2 == 0 else 0.75), pan, **kw)

    def pad(self, prog, at=0.0, gain=1.0, low=52, high=68):
        for s, l, pcs in prog:
            for j, m in enumerate(voicing(pcs, low, high)[:4]):
                self.note(at + s, ins.epiano, m, l * 0.95, gain, -0.25 + 0.15 * j, bright=0.6)

    def presence(self, fc=2800, gain=0.4):
        """2–4 kHz 를 3 dB 쯤 살린다. 칼림바와 관은 배음이 적어 휴대폰에서 먹먹해지기 쉽다."""
        self.buf = np.stack([peak(c, fc, 0.7, gain) for c in self.buf])

    def shake(self, bars, at=0.0, gain=1.0):
        for b in range(bars):
            for k in range(8):
                self.put(at + 4 * b + k / 2, ins.soft_shaker(self.rng, 1.0 if k % 2 else 0.55), gain, 0.35)


def spring(kind):
    """봄 주제 40 초. kind 는 "A" 또는 "B". (소리, 낸 음들)."""
    s = Song(f"BGM_Day_Spring_{kind}", BEAT_96, 64, loop=False, tail=2.0)
    n, c = parse(S_TUNE), chords(S_CHORDS)
    first = [x for x in n if x[0] < 32]
    second = [x for x in n if x[0] >= 32]
    if kind == "A":
        s.line(first, ins.music_box, 0.75, 0.1, shift=12, legato=1.0)
        s.broken(c[:8], ins.kalimba, gain=0.3, low=55, high=74, pan=-0.3, ring=0.6)
        s.line(second, ins.kalimba, 0.85, 0.0, legato=1.0)
        for st, l, pcs in c[8:]:
            top = voicing(pcs, 79, 92)
            s.note(st, ins.music_box, top[-1], l, 0.35, 0.35)
            s.note(st + 2, ins.music_box, top[len(top) // 2], l / 2, 0.28, 0.35)
        for st, l, pcs in c:
            s.note(st, ins.kalimba, voicing([pcs[0]], 48, 60)[0], l, 0.38, -0.05, ring=1.0)
        s.note(64, ins.music_box, 84, 2.0, 0.6, 0.1)
        for j, m in enumerate((60, 64, 67, 72)):
            s.note(64 + 0.08 * j, ins.kalimba, m, 2.0, 0.4, -0.2 + 0.15 * j)
        return s.finish(-20, wet=0.2, room=0.45), s.notes
    # B: 첫 여덟 마디는 칼림바가 부르고 우쿨렐레와 저음이 받친다. 둘째 여덟 마디는 피리가 부르고 일렉트릭 피아노가 들어온다
    s.line(first, ins.kalimba, 1.1, -0.05, legato=1.0, ring=0.9, bright=1.3)
    s.strum(c[:8], gain=0.3, pan=0.35)
    s.bass(c[:8], gain=0.7)
    s.shake(6, at=8, gain=0.32)
    s.line(second, ins.flute, 0.8, -0.1, legato=0.92)
    s.line([x for x in second if x[1] >= 1], ins.kalimba, 0.32, 0.3, shift=12, ring=0.7)
    s.pad(c[8:], gain=0.3)
    s.strum(c[8:], gain=0.28, pan=0.35, pattern=((0, 1.0, 1), (1.5, 0.5, -1), (2, 0.8, 1), (3, 0.7, 1), (3.5, 0.5, -1)))
    s.bass(c[8:], gain=0.7)
    s.shake(8, at=32, gain=0.36)
    s.note(64, ins.soft_bass, 36, 2.0, 0.8, -0.05)
    for j, m in enumerate((60, 64, 67, 69, 74)):
        s.note(64 + 0.018 * j, ins.uke, m, 2.0, 0.4, 0.3)
    s.note(64, ins.kalimba, 72, 2.0, 0.7, -0.05)
    s.presence()
    return s.finish(-20, wet=0.16, room=0.38), s.notes


def morning(kind):
    """아침 징글 3 초 (120 BPM 한 마디 + 울림 1 초). 끝은 Cadd9 위의 G: 하루가 열리는 쪽으로 열어 둔다."""
    s = Song(f"SFX_Jingle_Morning_{kind}", 22050, 4, loop=False, tail=1.0)
    n = parse(M_TUNE)
    bloom = (48, 60, 64, 67, 74)  # C3 C4 E4 G4 D5
    if kind == "A":
        s.line(n, ins.music_box, 0.8, 0.1, shift=12, legato=1.0)
        s.line(n, ins.kalimba, 0.45, -0.2, legato=1.0)
        for j, m in enumerate(bloom[1:]):
            s.note(3 + 0.07 * j, ins.kalimba, m, 1.0, 0.4, -0.3 + 0.2 * j)
        s.note(3, ins.kalimba, 48, 1.0, 0.4, 0.0, ring=0.9)
    else:
        s.line(n, ins.kalimba, 0.9, -0.05, legato=1.0)
        s.line(n, ins.celesta, 0.35, 0.25, shift=12, ring=0.6)
        for j, m in enumerate(bloom[1:]):
            s.note(3 + 0.016 * j, ins.uke, m, 1.0, 0.4, 0.3)
        for j, m in enumerate(bloom[1:4]):
            s.note(3, ins.epiano, m, 1.0, 0.25, -0.3 + 0.2 * j, bright=0.6)
        s.note(3, ins.soft_bass, 48, 1.0, 0.7, -0.05)
        s.put(3, ins.soft_shaker(s.rng, 0.8), 0.3, 0.35)
    return s.finish(-19, wet=0.18, room=0.4, integrated=False), s.notes
