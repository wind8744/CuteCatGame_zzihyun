"""악보와 곡. 게임마다의 곡(makja/sound/music.py, village/sound/music.py) 이 이것을 쓴다.

악보 한 마디는 "Bb4q D5e r.." 처럼 쓰고 "|" 로 나눈다.
길이: w 온, h 2분, q 4분, e 8분, s 16분, t 셋잇단, 뒤의 "." 은 점. 마디마다 박자 합을 검사한다.
고리 음악은 끝을 넘는 울림을 처음으로 되감아 그려서 이음매가 없다.
"""
import re

import numpy as np

import instruments as ins
from dsp import SR, highpass, lowpass, master, rng_for, secs, times

LENGTH = {"w": 4.0, "h": 2.0, "q": 1.0, "e": 0.5, "s": 0.25, "t": 1 / 3}
TOKEN = re.compile(r"^(r|[A-G][b#]?\d)([whqest])(\.?)$")
CHORDS = {"": (0, 4, 7), "m": (0, 3, 7), "7": (0, 4, 7, 10), "maj7": (0, 4, 7, 11), "m7": (0, 3, 7, 10), "6": (0, 4, 7, 9),
          "sus2": (0, 2, 7), "sus4": (0, 5, 7), "add9": (0, 4, 7, 2)}
MAJOR = (0, 2, 4, 5, 7, 9, 11)
PENTATONIC = (0, 2, 4, 7, 9)  # 장조 5음


def parse(score, bar=4.0):
    """악보 → [(박, 길이, 음 또는 None)]"""
    out, at = [], 0.0
    for i, text in enumerate(score.split("|")):
        here = 0.0
        for tok in text.split():
            m = TOKEN.match(tok)
            if not m:
                raise ValueError(f"읽을 수 없는 음: {tok}")
            d = LENGTH[m[2]] * (1.5 if m[3] else 1)
            out.append((at + here, d, None if m[1] == "r" else ins.midi(m[1])))
            here += d
        if abs(here - bar) > 1e-6:
            raise ValueError(f"{i + 1}째 마디가 {here} 박: {text}")
        at += bar
    return out


def chords(text, bar=4.0):
    """"Bb | Gm A7" → [(박, 길이, 뿌리음, 음들)]"""
    out, at = [], 0.0
    for b in text.split("|"):
        names = b.split()
        for c in names:
            root = re.match(r"[A-G][b#]?", c)[0]
            pcs = [(ins.midi(root + "4") + i) % 12 for i in CHORDS[c[len(root):]]]
            out.append((at, bar / len(names), pcs))
            at += bar / len(names)
    return out


def moved(prog, semitones):
    """코드 진행을 통째로 옮긴다."""
    return [(b, l, [(pc + semitones) % 12 for pc in pcs]) for b, l, pcs in prog]


def joined(*progs):
    """여덟 마디짜리 진행들을 한 줄로 잇는다 (막판 층이 곡 전체의 코드를 따라가는 데 쓴다)."""
    out, at = [], 0.0
    for prog in progs:
        out += [(at + b, l, pcs) for b, l, pcs in prog]
        at += max(b + l for b, l, _ in prog)
    return out


def voicing(pcs, low, high):
    """코드의 음을 [low, high) 안에 놓는다."""
    return sorted(m for m in range(low, high) if m % 12 in pcs)


class Song:
    def __init__(self, name, beat_samples, beats, loop=True, tail=0.0, sloppy=0.0, swing=False):
        self.name, self.beat, self.loop = name, beat_samples, loop
        self.n = int(beat_samples * beats) + (0 if loop else secs(tail))
        self.buf = np.zeros((2, self.n))
        self.rng = rng_for(name)
        self.swing = swing  # 8분 둘을 2:1 로 절뚝인다
        self.sloppy = sloppy  # 학예회판: 박자가 조금씩 어긋난다 (초)
        self.notes = []  # line·harmony 와 note 로 낸 음 (음계 검사가 읽는다)

    def warp(self, beat):
        """절뚝이는 박자: 박의 앞 절반이 3분의 2를 차지한다."""
        if not self.swing:
            return beat
        whole = np.floor(beat + 1e-9)
        f = max(0.0, beat - whole)
        return whole + (f * 4 / 3 if f <= 0.5 else 2 / 3 + (f - 0.5) * 2 / 3)

    def held(self, beat, length):
        """그 자리의 음이 실제로 차지하는 초."""
        return (self.warp(beat + length) - self.warp(beat)) * self.beat / SR

    def put(self, beat, x, gain=1.0, pan=0.0):
        i = int(round(self.warp(beat) * self.beat))
        if self.sloppy:
            i = max(0, i + int(self.rng.normal(0, self.sloppy) * SR)) if not self.loop else i + int(self.rng.normal(0, self.sloppy) * SR)
        a = (pan + 1) * np.pi / 4
        st = np.stack([np.cos(a) * x, np.sin(a) * x]) * gain * np.sqrt(2)
        if self.loop:
            idx = (i + np.arange(len(x))) % self.n
            np.add.at(self.buf[0], idx, st[0])
            np.add.at(self.buf[1], idx, st[1])
        elif i < self.n:
            m = min(len(x), self.n - i)
            self.buf[:, i:i + m] += st[:, :m]

    def line(self, notes, inst, gain=1.0, pan=0.0, at=0.0, legato=0.86, shift=0, **kw):
        for b, d, m in notes:
            if m is not None:
                self.notes.append(m + shift)
                self.put(at + b, inst(m + shift, self.held(at + b, d) * legato, self.rng, **kw), gain, pan)

    def harmony(self, notes, prog, inst, gain, pan=0.0, at=0.0, legato=0.86, **kw):
        """선율 아래 가장 가까운 코드 음을 함께 분다 (3도쯤 아래)."""
        for b, d, m in notes:
            if m is None:
                continue
            pcs = next(p for (s, l, p) in prog if s <= b < s + l)
            under = max(x for x in range(m - 12, m - 2) if x % 12 in pcs)
            self.notes.append(under)
            self.put(at + b, inst(under, self.held(at + b, d) * legato, self.rng, **kw), gain, pan)

    def note(self, beat, inst, m, length, gain=1.0, pan=0.0, **kw):
        """음 하나를 박 위에 놓고 적어 둔다. length 는 박."""
        self.notes.append(m)
        self.put(beat, inst(m, self.held(beat, length), self.rng, **kw), gain, pan)

    def finish(self, target, wet=0.13, room=0.28, integrated=True, fast=False):
        """작은 강당의 울림을 얹고 크기를 맞춘다. integrated 가 거짓이면 효과음처럼 가장 큰 0.2 초로 잰다 (징글).
        fast 는 긴 곡의 기억을 줄인다: 울림의 FFT 길이를 2 의 거듭제곱으로 늘리고 (끝나는 곡만), 꼭대기를 토막으로 잰다
        (dsp.master 의 fast_peak). 같은 소리지만 마지막 자리가 달라질 수 있어 기본값은 예전 그대로다. 섞은 판 (buf) 은 다 쓰고 버린다."""
        n = secs(room * 3.5)
        r = rng_for(self.name + "/room")
        out = self.buf.copy()
        for c in range(2):
            ir = lowpass(highpass(r.standard_normal(n), 250), 5200) * np.exp(-times(n) / (room / 2.2))
            ir = np.concatenate([np.zeros(secs(0.012 + 0.003 * c)), ir])
            ir /= np.sqrt(np.sum(ir ** 2))
            src = 0.7 * self.buf[c] + 0.3 * self.buf[1 - c]
            size = self.n if self.loop else self.n + len(ir)
            if fast and not self.loop:
                size = 1 << int(np.ceil(np.log2(size)))
            wetted = np.fft.irfft(np.fft.rfft(src, size) * np.fft.rfft(ir, size), size)[:self.n]
            out[c] += wet * wetted
        out = np.stack([highpass(c, 45, loop=self.loop) for c in out])
        if not self.loop:
            k = secs(0.25)
            out[:, -k:] *= np.linspace(1, 0, k) ** 1.5
        self.buf = None
        return master(out, target, loop=self.loop, integrated=integrated, fast_peak=fast)
