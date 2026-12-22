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


# ================================================================ 완성 곡의 틀 (S7). 봄 곡 spring.py 의 틀을 다른 곡이 함께 쓴다

class Form:
    """구간이 있는 완성 곡의 틀.

    sections: (이름, 마디, 화음, 선율 이름 또는 None, 설명). tunes: 선율 이름 → 악보 글. levels: 편곡 → 구간 → dB.
    끝나는 곡은 마지막 rit[0] 박 동안 한 박이 1 → 1 + rit[1] 배로 늘어나고 tail 초 울린다 (spring.slowed 와 같은 셈).
    고리 곡 (loop) 은 느려지지 않고, 끝을 넘는 울림이 처음으로 감긴다. quiet·loud 는 검사가 보는 높낮이 (가장 작은·큰 구간)."""

    def __init__(self, bpm, sections, tunes, levels, bar=4, loop=False, rit=(6.0, 0.36), tail=3.5, quiet="Rest", loud="B'",
                 texts=None):
        self.bpm, self.beat, self.bar, self.loop = bpm, 44100 * 60 / bpm, bar, loop
        self.sections, self.levels, self.quiet, self.loud = sections, levels, quiet, loud
        self.tunes = {k: parse(v, bar) for k, v in tunes.items()}
        self.total = sum(s[1] for s in sections) * bar
        self.rit_len, self.rit_slow = (0.0, 0.0) if loop else rit
        self.tail = 0.0 if loop else tail
        self.texts = texts or {}  # 편곡 → 구간 → 설명 (없으면 sections 의 설명)

    def slowed(self, beat):
        if not self.rit_len:
            return beat
        start = self.total - self.rit_len
        x = min(max(beat - start, 0.0), self.rit_len)
        return beat + self.rit_slow * x * x / (2 * self.rit_len) + self.rit_slow * max(beat - start - self.rit_len, 0.0)

    def seconds(self, beat):
        """박 → 곡 안의 초."""
        return self.slowed(beat) * self.beat / 44100

    def starts(self):
        out, at = {}, 0.0
        for name, bars, _, _, _ in self.sections:
            out[name] = at
            at += bars * self.bar
        return out

    def chords(self):
        return {name: chords(ch, self.bar) for name, _, ch, _, _ in self.sections}

    def score(self):
        """곡 전체를 박 위에: (구간들 [(이름, 시작 박, 마디, 설명)], 선율 [(박, 길이, 음)], 화음 [(박, 길이, 음들)])."""
        sections, melody, prog, at = [], [], [], 0.0
        for name, bars, ch, tune, text in self.sections:
            sections.append((name, at, bars, text))
            prog += [(at + b, l, pcs) for b, l, pcs in chords(ch, self.bar)]
            if tune:
                melody += [(at + b, d, m) for b, d, m in self.tunes[tune]]
            at += bars * self.bar
        return sections, melody, prog

    def text(self, arrangement, name):
        return self.texts.get(arrangement, {}).get(name) or next(s[4] for s in self.sections if s[0] == name)


class Piece(Song):
    """Form 위의 곡 하나 (편곡 하나). 구간마다 크기를 올리고 내리고, 끝의 박이 느려진다."""

    def __init__(self, name, form, arrangement, swing=False):
        super().__init__(name, form.beat, form.total + form.rit_slow * form.rit_len / 2, loop=form.loop, tail=form.tail, swing=swing)
        self.form, self.arrangement, self.level = form, arrangement, 1.0

    def section(self, name):
        self.level = 10 ** (self.form.levels[self.arrangement][name] / 20)

    def finish(self, target, wet=0.13, room=0.28, integrated=True, fast=True):
        """긴 곡이라 기억을 줄이는 길로 마무리한다 (score.Song.finish 의 fast). 봄 곡 (spring.Spring) 은 예전 그대로다."""
        return super().finish(target, wet, room, integrated, fast)

    def put(self, beat, x, gain=1.0, pan=0.0):
        super().put(beat, x, gain * self.level, pan)

    def warp(self, beat):
        return self.form.slowed(super().warp(beat))

    def bars(self, prog, at, first, count):
        """진행에서 first 마디부터 count 마디 (구간 안의 박으로)."""
        lo, hi = first * self.form.bar, (first + count) * self.form.bar
        return [(s - lo, l, p) for s, l, p in prog if lo <= s < hi], at + lo

    def roots(self, prog, at=0.0, gain=0.6, length=0.95, low=36):
        """마디마다 뿌리 하나를 길게 (조용한 구간)."""
        for s, l, pcs in prog:
            self.note(at + s, ins.soft_bass, voicing([pcs[0]], low, low + 12)[0], l * length, gain, -0.05)

    def strums(self, prog, beats, at=0.0, gain=0.22, pan=0.35, low=60, high=73):
        """정한 박에만 내려 친다 (가벼운 우쿨렐레)."""
        self.strum(prog, at, gain, pan, low, high, pattern=tuple((b, 0.8 if b == 0 else 0.6, 1) for b in beats))

    def hits(self, bars, at, pattern, fn, gain=1.0, pan=0.0):
        """타악: 마디마다 pattern [(박, 세기)] 에 fn(rng, 세기) 를 놓는다."""
        for b in range(bars):
            for beat, vel in pattern:
                self.put(at + self.form.bar * b + beat, fn(self.rng, vel), gain, pan)

    def waltz(self, prog, at=0.0, gain=1.0, low=53, high=68, bass=0.7):
        """세 박 반주: 첫 박에 저음 뿌리, 둘째·셋째 박에 짧은 일렉트릭 피아노 화음."""
        for s, l, pcs in prog:
            self.note(at + s, ins.soft_bass, voicing([pcs[0]], 36, 48)[0], min(l, 3) * 0.9, bass, -0.05)
            v = voicing(pcs, low, high)[:3]
            for b in (1, 2):
                if b < l:
                    for j, m in enumerate(v):
                        self.note(at + s + b, ins.epiano, m, 0.6, gain * (0.9 if b == 1 else 0.75), -0.2 + 0.2 * j, bright=0.5)

    def drops(self, prog, at, count, inst, gain, low, high, pan=0.3, **kw):
        """빗방울처럼 드문드문 떨어지는 높은 음 (그 자리의 화음 음 가운데 하나). 박은 난수지만 씨앗이 곡 이름이라 늘 같다."""
        span = max(s + l for s, l, _ in prog)
        for b in sorted(self.rng.uniform(0, span, count)):
            b = round(b * 2) / 2
            pcs = next(p for s, l, p in prog if s <= b < s + l)
            v = voicing(pcs, low, high)
            self.note(at + b, inst, v[int(self.rng.integers(len(v)))], 1.0, gain * self.rng.uniform(0.6, 1.0),
                      pan * self.rng.uniform(-1, 1), **kw)
