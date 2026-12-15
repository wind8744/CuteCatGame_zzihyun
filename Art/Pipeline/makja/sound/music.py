"""냥막자의 음악. 선율은 전부 이 파일에서 새로 지었다.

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
CHORDS = {"": (0, 4, 7), "m": (0, 3, 7), "7": (0, 4, 7, 10)}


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


def voicing(pcs, low, high):
    """코드의 음을 [low, high) 안에 놓는다."""
    return sorted(m for m in range(low, high) if m % 12 in pcs)


class Song:
    def __init__(self, name, beat_samples, beats, loop=True, tail=0.0, sloppy=0.0):
        self.name, self.beat, self.loop = name, beat_samples, loop
        self.n = int(beat_samples * beats) + (0 if loop else secs(tail))
        self.buf = np.zeros((2, self.n))
        self.rng = rng_for(name)
        self.sloppy = sloppy  # 학예회판: 박자가 조금씩 어긋난다 (초)

    def put(self, beat, x, gain=1.0, pan=0.0):
        i = int(round(beat * self.beat))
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
                self.put(at + b, inst(m + shift, d * legato * self.beat / SR, self.rng, **kw), gain, pan)

    def harmony(self, notes, prog, inst, gain, pan=0.0, at=0.0, legato=0.86, **kw):
        """선율 아래 가장 가까운 코드 음을 함께 분다 (3도쯤 아래)."""
        for b, d, m in notes:
            if m is None:
                continue
            pcs = next(p for (s, l, p) in prog if s <= b < s + l)
            under = max(x for x in range(m - 12, m - 2) if x % 12 in pcs)
            self.put(at + b, inst(under, d * legato * self.beat / SR, self.rng, **kw), gain, pan)

    def oompah(self, prog, bass, pah, at=0.0, gain_bass=0.9, gain_pah=0.5, low=38, pan=0.25, pah_kw=None):
        """쿵짝. 1·3박에 뿌리와 5음, 2·4박에 코드."""
        for s, l, pcs in prog:
            for k in range(int(round(l))):
                beat = at + s + k
                if k % 2 == 0:
                    pc = pcs[0] if (k % 4 == 0 and l > 2) or l <= 2 else pcs[2]
                    self.put(beat, bass(voicing([pc], low, low + 12)[0], 0.62 * self.beat / SR, self.rng), gain_bass, -0.08)
                else:
                    for j, m in enumerate(voicing(pcs, 58, 71)[:3]):
                        self.put(beat, pah(m, 0.3 * self.beat / SR, self.rng, **(pah_kw or {})), gain_pah, pan + 0.1 * j)

    def arp(self, prog, gain, at=0.0, step=0.25, low=67, high=86, pan=-0.35, duty=0.125):
        for s, l, pcs in prog:
            v = voicing(pcs, low, high)
            for k in range(int(round(l / step))):
                m = v[[0, 2, 1, 3][k % 4] % len(v)]
                self.put(at + s + k * step, ins.pulse(m, step * 0.7 * self.beat / SR, self.rng, duty, 0.07), gain, pan)

    def march(self, bars, at=0.0, gain=1.0, roll_last=True, ghosts=True, crash=True):
        r = self.rng
        for b in range(bars):
            o = at + 4 * b
            for k in (0, 2):
                self.put(o + k, ins.kick(r), 0.75 * gain)
            if roll_last and b == bars - 1:
                for k in range(16):
                    self.put(o + k * 0.25, ins.snare(r, 0.25 + 0.75 * (k / 15) ** 1.5 + (0.15 if k % 4 == 0 else 0)), 0.6 * gain, 0.1)
            else:
                for k in (1, 3):
                    self.put(o + k, ins.snare(r), 0.7 * gain, 0.1)
                if ghosts:
                    for k, v in ((0.5, 0.22), (1.75, 0.3), (2.5, 0.25), (2.75, 0.35), (3.5, 0.45), (3.75, 0.35)):
                        self.put(o + k, ins.snare(r, v, 0.035), 0.6 * gain, 0.1)
            for k in range(8):
                self.put(o + k * 0.5, ins.shaker(r, 1.0 if k % 2 else 0.55), 0.6 * gain, -0.3)
        if crash:
            self.put(at, ins.cymbal(r), 0.55 * gain, 0.3)

    def finish(self, target, wet=0.13, room=0.28):
        """작은 강당의 울림을 얹고 크기를 맞춘다."""
        n = secs(room * 3.5)
        r = rng_for(self.name + "/room")
        out = self.buf.copy()
        for c in range(2):
            ir = lowpass(highpass(r.standard_normal(n), 250), 5200) * np.exp(-times(n) / (room / 2.2))
            ir = np.concatenate([np.zeros(secs(0.012 + 0.003 * c)), ir])
            ir /= np.sqrt(np.sum(ir ** 2))
            src = 0.7 * self.buf[c] + 0.3 * self.buf[1 - c]
            size = self.n if self.loop else self.n + len(ir)
            wetted = np.fft.irfft(np.fft.rfft(src, size) * np.fft.rfft(ir, size), size)[:self.n]
            out[c] += wet * wetted
        out = np.stack([highpass(c, 45, loop=self.loop) for c in out])
        if not self.loop:
            k = secs(0.25)
            out[:, -k:] *= np.linspace(1, 0, k) ** 1.5
        return master(out, target, loop=self.loop, integrated=True)


# ================================================================ 경기 (가) 골목 행진. Bb 장조, 144

A_TUNE = """Bb4e Bb4e D5q F5q. E5e | F5q D5e F5e Bb5h | G5e G5e Bb5q G5q. F5e | Eb5q C5e Eb5e F5h |
D5e D5e G5q Bb5q. A5e | G5q E5e G5e C6h | A5e Bb5e A5e G5e F5q Eb5q | D5q C5q rq F4s F4s F4s F4s"""
A_LAST = """D5e D5e G5q Bb5q. A5e | G5q E5e G5e C6h | A5e Bb5e A5e G5e F5q A5q | Bb5q F5q Bb4q rq"""
A_CHORDS = "Bb | Bb | Eb | F7 | Gm | C7 | F7 | Bb F7"
A_CHORDS_LAST = "Bb | Bb | Eb | F7 | Gm | C7 | F7 | Bb"
B_TUNE = """G5e re D5e G5e Bb5q A5q | F#5e re A5e re D5h | G5e re Bb5e re D6q. C6e | Bb5e G5e E5e G5e C5h |
Eb5e G5e Bb5q G5e Bb5e Eb6q | D6q. Bb5e F5h | E5e G5e Bb5e G5e C6q Bb5q | A5e re C6e re F5s F5s F5s F5s F5q"""
B_CHORDS = "Gm | D7 | Gm | C7 | Eb | Bb | C7 | F7"


def match_a():
    s = Song("BGM_Match_A", 18375, 96)
    a, last, b = parse(A_TUNE), parse("|".join(A_TUNE.split("|")[:4]) + "|" + A_LAST), parse(B_TUNE)
    ca, cl, cb = chords(A_CHORDS), chords(A_CHORDS_LAST), chords(B_CHORDS)
    # 첫 여덟 마디: 나팔 하나가 엄숙하게
    s.line(a, ins.horn, 0.95, -0.12)
    s.oompah(ca, ins.tuba, ins.pulse, 0, 0.85, 0.3, pah_kw={"duty": 0.5, "tau": 0.12})
    s.march(8, 0, 0.9)
    # 둘째: 나팔 둘과 글로켄슈필, 게임기 분산화음
    s.line(last, ins.horn, 0.85, -0.2, 32)
    s.harmony(last, cl, ins.horn, 0.5, 0.25, 32)
    s.line([x for x in last if x[1] >= 1], ins.glock, 0.5, 0.35, 32, shift=12)
    s.oompah(cl, ins.tuba, ins.pulse, 32, 0.85, 0.3, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(cl, 0.26, 32)
    s.march(8, 32)
    # 셋째: 게임기가 장난치고 나팔이 헛기침으로 답한다
    s.line(b, ins.pulse, 0.85, -0.1, 64, duty=0.25, vib=12)
    s.line(b, ins.triangle, 0.35, 0.1, 64, shift=-12)
    for bar, notes in ((1, "rh rq D5s D5s D5e"), (3, "rh rq C5s C5s C5e"), (5, "rh rq D5s D5s F5e"), (7, "rh A4e C5e F5q")):
        n = parse(notes)
        s.line(n, ins.horn, 0.7, 0.3, 64 + 4 * bar)
        s.line(n, ins.horn, 0.4, 0.3, 64 + 4 * bar, shift=-12)
    s.oompah(cb, ins.tuba, ins.pulse, 64, 0.85, 0.26, pah_kw={"duty": 0.5, "tau": 0.1})
    s.march(8, 64, 0.85, ghosts=False)
    for b_ in range(7):
        for k, f in ((0.5, 880), (1.5, 880), (2.5, 660), (3.5, 880)):
            s.put(64 + 4 * b_ + k, ins.woodblock(s.rng, f), 0.4, 0.4)
    return s.finish(-18)


# ================================================================ 경기 (나) 담 위의 눈싸움. D 단조, 144

M_A = """re A4e D5e re F5q E5e D5e | A4q. D5e C#5e D5e A4q | re Bb4e D5e re G5q F5e E5e | C#5q. E5e A5h |
re A5e F5e re D5q E5e F5e | D5q. F5e Bb5h | Bb5e G5e re G5e E5e E5e C#5q | D5q rq A4s A4s A4s A4s A4q"""
M_A_CH = "Dm | Dm | Gm | A7 | Dm | Bb | Gm A7 | Dm"
M_B = """F5q. E5e F5q A5q | G5h. E5q | D5q. C#5e D5q F5q | E5h. rq |
D5q. F5e Bb5q A5q | A5q G5e F5e C5h | G5e re Bb5e re G5q D5q | E5e re G5e re A5h"""
M_B_CH = "F | C | Dm | Am | Bb | F | Gm | A7"
M_RIFF = {"Dm": "D2q. D2e F2e re G2e G#2e", "Gm": "G2q. G2e Bb2e re A2e G2e", "A7": "A2q. A2e C#3e re E3e C#3e",
          "Bb": "Bb2q. Bb2e D3e re C3e Bb2e", "Gm A7": "G2q Bb2e G2e A2q C#3e A2e"}


def match_b():
    s = Song("BGM_Match_B", 18375, 96)
    r = s.rng
    a, ca, b, cb = parse(M_A), chords(M_A_CH), parse(M_B), chords(M_B_CH)

    def riff(at, names, gain=0.85):
        for i, c in enumerate(names):
            n = parse(M_RIFF[c])
            s.line(n, ins.tuba, gain, -0.05, at + 4 * i, 0.7)
            s.line(n, ins.triangle, 0.4 * gain, 0.05, at + 4 * i, 0.7)

    def stalk(bars, at, gain=1.0):
        """발끝으로 걷는 북: 킥, 림, 나무토막."""
        for k in range(bars):
            o = at + 4 * k
            for p in (0, 1.5, 2.5):
                s.put(o + p, ins.kick(r), 0.7 * gain)
            for p in (1, 3):
                s.put(o + p, ins.snare(r, 0.9, 0.04), 0.65 * gain, 0.1)
            for p in range(8):
                s.put(o + p / 2, ins.shaker(r, 0.9 if p % 2 else 0.5), 0.6 * gain, -0.3)
            for p, f in ((0.5, 740), (2, 988), (3.5, 740)):
                s.put(o + p, ins.woodblock(r, f), 0.35 * gain, 0.4)

    names = [c.strip() for c in M_A_CH.split("|")]
    riff(0, names)
    stalk(8, 0)
    s.line(a, ins.pulse, 0.8, -0.1, 0, 0.7, duty=0.25, vib=10)
    s.line([x for x in a if x[1] >= 1], ins.glock, 0.35, 0.35, 0, shift=12)
    for i in (1, 3, 5):  # 나팔의 짧은 참견
        for m in voicing(ca[i][2], 60, 73)[:3]:
            s.put(4 * i + 3, ins.horn(m, 0.12, r), 0.35, 0.3)
            s.put(4 * i + 3.5, ins.horn(m, 0.2, r), 0.4, 0.3)
    # 가운데: 장조로 가슴을 편다
    s.line(b, ins.horn, 0.9, -0.15, 32)
    s.harmony(b, cb, ins.horn, 0.5, 0.25, 32)
    s.oompah(cb, ins.tuba, ins.pulse, 32, 0.85, 0.28, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(cb, 0.24, 32, 0.5)
    s.march(8, 32)
    # 끝: 튜바가 묻고 게임기가 답하다가 함께 올라간다
    ask = parse("D3q F3e D3e A2q rq | rw | G2q Bb2e G2e D3q rq | rw")
    tell = parse("rw | rq A5e re F5e E5e D5q | rw | rq Bb5e re G5e F5e E5q")
    s.line(ask, ins.tuba, 1.1, -0.1, 64)
    s.line(ask, ins.horn, 0.45, -0.1, 64, shift=12)
    s.line(tell, ins.pulse, 0.85, 0.2, 64, 0.7, duty=0.125)
    s.line(tell, ins.glock, 0.3, 0.35, 64, shift=12)
    for k in range(16):
        s.put(64 + k, ins.woodblock(r, 660 if k % 2 else 880), 0.5, 0.35 if k % 2 else -0.35)
        if k % 4 == 0:
            s.put(64 + k, ins.kick(r), 0.75)
        for p in (0, 0.5):
            s.put(64 + k + p, ins.shaker(r, 0.5 + p), 0.6, -0.3)
        s.put(64 + k + 0.5, ins.snare(r, 0.25 + 0.02 * k, 0.035), 0.6, 0.1)
    up = parse("D5q D5e F5e Bb5h | E5q E5e G5e C6h | C#6q A5q G5q E5q | A5s A5s A5e A5q rh")
    cu = chords("Bb | C | A7 | A7")
    s.line(up, ins.horn, 0.95, -0.15, 80)
    s.harmony(up, cu, ins.horn, 0.5, 0.25, 80)
    s.line(up, ins.pulse, 0.3, 0.0, 80, duty=0.25)
    s.oompah(cu, ins.tuba, ins.pulse, 80, 0.85, 0.28, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(cu, 0.24, 80)
    s.march(4, 80)
    return s.finish(-18)


# ================================================================ 막판

R_TUNE = """C5e C5e E5q G5q. F#5e | G5e E5e G5e C6q B5e A5q | A5e A5e C6q A5q. G5e | F5e D5e F5e G5q. B5q |
G5e G5e C6q E6q. D6e | C6e A5e C6e E6q D6e C6q | C6e A5e F#5e A5e D6q C6q | B5s B5s B5s B5s D6q B5e A5e G5q"""
R_CHORDS = "C | Am | F | G7 | C | Am | D7 | G7"


def rush():
    """골목 행진의 첫 구절을 C 로 올리고 168 로 몰아친다."""
    s = Song("BGM_Match_Rush", 15750, 32)
    r = s.rng
    n, c = parse(R_TUNE), chords(R_CHORDS)
    s.line(n, ins.horn, 0.85, -0.15)
    s.harmony(n, c, ins.horn, 0.45, 0.25)
    s.line(n, ins.pulse, 0.4, 0.05, duty=0.25)
    s.arp(c, 0.3, 0, 0.25, 72, 91)
    for st, l, pcs in c:  # 뛰는 저음: 8분마다 뿌리와 옥타브
        for k in range(8):
            m = voicing([pcs[0] if k < 6 else pcs[2]], 38, 50)[0] + (12 if k % 2 else 0)
            s.put(st + k / 2, ins.tuba(m, 0.11, r), 0.7, -0.05)
            s.put(st + k / 2, ins.triangle(m, 0.11, r), 0.35, 0.05)
    s.march(8, 0, 0.95)
    for b in range(8):
        for p in (0.5, 1.5, 2.5, 3.5):
            s.put(4 * b + p, ins.kick(r), 0.45)
        s.put(4 * b, ins.timpani(48 if b % 2 == 0 else 43, r), 0.55, 0.15)
    s.put(16, ins.cymbal(r), 0.5, 0.3)
    return s.finish(-17)


def last_layer():
    """경기 음악 위에 겹치는 북. 음높이가 없는 것만 써서 (가)(나) 어느 쪽, 어느 마디에 얹어도 맞는다."""
    s = Song("BGM_Match_LastLayer", 18375, 16)
    r = s.rng
    for k in range(64):
        b = k / 4
        accent = 1.0 if k % 4 == 0 else (0.55 if k % 2 == 0 else 0.3)
        swell = 0.6 + 0.4 * (k % 16) / 15
        s.put(b, ins.snare(r, accent * swell, 0.035), 0.5, 0.15)
    for k in range(32):
        s.put(k / 2, ins.woodblock(r, 1175 if k % 2 == 0 else 880), 0.75, -0.4 if k % 2 else 0.4)
    for k in range(16):
        s.put(k, ins.kick(r), 0.8)
        s.put(k + 0.5, ins.tambourine(r), 0.6, -0.25)
    s.put(0, ins.cymbal(r), 0.4, 0.3)
    return s.finish(-20, wet=0.08)


# ================================================================ 타이틀과 엔딩. F 장조

T_TUNE = """C5q. C5e F5h | A5q. G5e F5q D5q | D5q. D5e G5q F5q | E5h. C5q |
C5q. C5e A5h | G5q. A5e E5q C#5q | D5q F5q B4q D5q | C5h. rq |
D5e D5e F5q Bb5q. A5e | G5q E5q C5h | C5e C5e E5q A5q. G5e | F5q D5q A4h |
Bb4q D5q F5q Bb5q | B5q. A5e G5q F5q | E5q G5q Bb5q A5q | G5e re C5e re C5s C5s C5s C5s C5q"""
T_CHORDS = "F | Dm | Bb | C7 | F | A7 | Dm G7 | C7 | Bb | C | Am | Dm | Bb | G7 | C7 | C7"


def title():
    """동네 대회 방송 개시. 112.5 로 천천히 행차한다."""
    s = Song("BGM_Title", 23520, 64)
    r = s.rng
    n, c = parse(T_TUNE), chords(T_CHORDS)
    s.line(n, ins.horn, 0.95, -0.1, legato=0.9)
    s.harmony(n, c, ins.horn, 0.5, 0.25, legato=0.9)
    s.oompah(c, ins.tuba, ins.pulse, 0, 0.85, 0.26, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(c[9:], 0.2, 0, 0.5)  # 둘째 구절부터 (c 의 박은 처음부터 센 값이다)
    half = [x for x in n if x[0] >= 32 and x[1] >= 1]
    s.line(half, ins.glock, 0.45, 0.35, shift=12)
    # 선율이 쉬는 자리마다 게임기의 짧은 대답
    for bar, notes in ((0, "rh rq C6s A5s C6e"), (3, "rh rq E6s C6s E6e"), (7, "rh G5s A5s Bb5s C6s E6q"), (11, "rh rq F6s D6s A5e")):
        s.line(parse(notes), ins.pulse, 0.4, 0.35, 4 * bar, duty=0.125, tau=0.1)
    s.march(8, 0, 0.75, ghosts=False)
    s.march(8, 32, 0.85)
    for b in (0, 4, 8, 12):
        s.put(4 * b, ins.timpani(41, r), 0.6, 0.1)
    return s.finish(-18)


E_TUNE = """A4q C5q F5h | E5q. D5e C5h | D5q F5q A5h | G5q. F5e D5h |
C5q. C5e A5h | G5q. F5e D5q B4q | C5h. E5q | G5h rq C5q |
D5q. D5e Bb5h | A5q. G5e F5q C5q | D5q G5q E5q C5q | F5h. rq"""
E_CHORDS = "F | C | Dm | Bb | F | G7 | C7 | C7 | Bb | F | Gm C7 | F"


def ending():
    """엔딩. 타이틀의 걸음을 90 으로 늦추고 오르골과 나지막한 나팔이 부른다."""
    s = Song("BGM_Ending", 29400, 48)
    r = s.rng
    n, c = parse(E_TUNE), chords(E_CHORDS)
    s.line(n, ins.horn, 0.6, -0.1, legato=0.96, bright=0.45)
    s.line(n, ins.glock, 0.55, 0.25, shift=12, ring=0.8)
    for st, l, pcs in c:
        v = voicing(pcs, 60, 80)
        for k in range(int(l * 2)):
            s.put(st + k / 2, ins.glock(v[[0, 2, 1, 2, 3, 2, 1, 2][k % 8] % len(v)], 0.2, r, ring=0.35), 0.34, -0.35)
        for k in range(int(l / 2)):
            s.put(st + 2 * k, ins.tuba(voicing([pcs[0] if k == 0 else pcs[2]], 36, 48)[0], 0.9, r), 0.6, -0.05)
        for m in voicing(pcs, 55, 67)[:3]:
            s.put(st, ins.horn(m, l * 0.62, r, bright=0.35), 0.2, 0.3)
    for b in range(12):
        for p in (1, 3):
            s.put(4 * b + p, ins.snare(r, 0.45, 0.07), 0.35, 0.1)
        for p in range(8):
            s.put(4 * b + p / 2, ins.shaker(r, 0.8 if p % 2 else 0.4), 0.35, -0.3)
        s.put(4 * b, ins.kick(r), 0.4)
    return s.finish(-19, wet=0.2, room=0.45)


# ================================================================ 짧은 마무리

W_TUNE = "Bb4t Bb4t Bb4t D5e re F5e re Bb5q | G5e Eb5e A5e F5e Bb5h"


def _win(s, lead_, second, low):
    r = s.rng
    n, c = parse(W_TUNE), chords("Bb | Eb F")
    s.line(n, lead_, 0.95, -0.15)
    s.harmony([x for x in n if x[1] >= 0.5], [(0, 4, c[0][2]), (4, 1, c[1][2]), (5, 1, c[2][2]), (6, 2, c[0][2])], second, 0.55, 0.25)
    for b, m in ((0, 46), (1, 46), (2, 41), (3, 46), (4, 39), (5, 41), (6, 46)):
        s.put(b, low(m, 0.28 if b < 6 else 0.8, r), 0.9)
    for m in (58, 62, 65):
        s.put(6, second(m, 0.8, r), 0.4, 0.2)


def win():
    from sfx import squeak
    s = Song("BGM_Win", 18375, 8, loop=False, tail=0.9)
    r = s.rng
    _win(s, ins.horn, ins.horn, ins.tuba)
    for k in range(12):
        s.put(k / 12, ins.snare(r, 0.3 + 0.6 * k / 11, 0.035), 0.5, 0.1)
    for b in (1, 2, 3, 4, 5):
        s.put(b, ins.kick(r), 0.7)
        s.put(b + 0.5, ins.snare(r, 0.8), 0.55, 0.1)
    s.put(6, ins.kick(r), 0.9)
    s.put(6, ins.cymbal(r, 0.6), 0.8, 0.2)
    s.put(6, ins.timpani(46, r), 0.7)
    for k, m in enumerate((82, 86, 89, 94)):
        s.put(6.5 + k / 4, ins.glock(m, 0.2, r), 0.45, 0.35)
    s.put(7.75, squeak(r, 720, 1250, 0.13), 0.55, 0.0)  # 마지막에 삑. 엄숙함을 스스로 깨는 한 점
    return s.finish(-16, wet=0.16)


def lose():
    """진 쪽의 마무리. 놀리지 않는다: 한 번 고개를 떨구고 다시 든다."""
    s = Song("BGM_Lose", 25200, 8, loop=False, tail=0.6)
    r = s.rng
    n = parse("C5q. A4e Bb4q Db5q | C5q re A4e rh")
    c = [(0, 2, [5, 9, 0]), (2, 2, [10, 1, 5]), (4, 4, [5, 9, 0])]
    s.line(n, ins.horn, 0.8, -0.1, legato=0.95, bright=0.5)
    s.harmony(n, c, ins.horn, 0.4, 0.25, legato=0.95, bright=0.4)
    for b, m, d in ((0, 41, 0.9), (2, 46, 0.9), (4, 41, 0.9), (6, 41, 1.2)):
        s.put(b, ins.tuba(m, d, r), 0.75)
    for k, m in enumerate((77, 81, 84, 89)):
        s.put(5.5 + k / 4, ins.glock(m, 0.3, r, ring=0.7), 0.6, 0.2)
    for m in (57, 60, 65):
        s.put(6.25, ins.horn(m, 0.9, r, bright=0.5), 0.33, 0.1)
    s.put(0, ins.kick(r), 0.5)
    s.put(2, ins.kick(r), 0.5)
    s.put(6.25, ins.kick(r), 0.6)
    return s.finish(-18, wet=0.2)


# ================================================================ 둘째 안: 리코더와 멜로디언 학예회

def alt_match():
    """같은 선율(골목 행진)을 학예회 악기로. 18 마디 = 30 초. 박자도 음도 조금씩 어긋난다."""
    s = Song("ALT_Match_A", 18375, 72, sloppy=0.009)
    r = s.rng
    a, ca, b, cb = parse(A_TUNE), chords(A_CHORDS), parse(B_TUNE), chords(B_CHORDS)
    end = parse("D5q C5q F5q Eb5q | D5q F5q Bb5q rq")
    ce = chords("F7 | Bb")
    for who, pan in ((0, -0.3), (1, 0.05)):  # 리코더 둘이 같은 음을 분다
        s.line(a, ins.recorder, 0.62, pan, 0, 0.8)
        s.line(end, ins.recorder, 0.62, pan, 64, 0.8)
    s.line(b, ins.melodica, 1.4, -0.1, 32, 0.8)
    s.line([x for x in b if x[1] >= 1], ins.recorder, 0.4, 0.3, 32)
    s.harmony(a, ca, ins.melodica, 0.5, 0.3)
    s.harmony(end, ce, ins.melodica, 0.5, 0.3, 64)
    for prog, at in ((ca, 0), (cb, 32), (ce, 64)):
        s.oompah(prog, ins.melodica, ins.toy_piano, at, 1.1, 0.5, low=41)
    for bar in range(18):
        o = 4 * bar
        for k in (0, 2):
            s.put(o + k, ins.kick(r), 0.5)
        for k in (1, 3):
            s.put(o + k, ins.clap(r), 0.75, 0.15)
        for k in range(8):
            s.put(o + k / 2, ins.tambourine(r, 1.0 if k % 2 else 0.5), 0.5, -0.35)
        for k, f in ((2.5, 1450), (2.75, 1450), (3.5, 1250)):
            s.put(o + k, ins.woodblock(r, f), 0.4, 0.4)
        if bar % 4 == 0:
            s.put(o, ins.triangle_bell(r), 0.8, 0.3)
    return s.finish(-18, wet=0.2, room=0.4)


def alt_win():
    s = Song("ALT_Win", 18375, 8, loop=False, tail=0.9, sloppy=0.011)
    r = s.rng
    _win(s, ins.recorder, ins.melodica, ins.melodica)
    s.line(parse(W_TUNE), ins.recorder, 0.6, 0.3)
    for b in range(1, 6):
        s.put(b, ins.clap(r), 0.8)
        s.put(b + 0.5, ins.tambourine(r), 0.6, -0.3)
    for k in range(9):  # 객석의 박수
        s.put(6 + k * 0.19, ins.clap(r, r.uniform(0.5, 1)), 0.6, r.uniform(-0.6, 0.6))
    s.put(6, ins.triangle_bell(r), 1.2, 0.3)
    s.put(6, ins.tambourine(r), 0.9)
    return s.finish(-16, wet=0.22)


MUSIC = {"BGM_Title": (title, True), "BGM_Match_A": (match_a, True), "BGM_Match_B": (match_b, True),
         "BGM_Match_Rush": (rush, True), "BGM_Match_LastLayer": (last_layer, True), "BGM_Ending": (ending, True),
         "BGM_Win": (win, False), "BGM_Lose": (lose, False)}
ALT = {"ALT_Match_A": (alt_match, True), "ALT_Win": (alt_win, False)}
