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
                self.put(at + b, inst(m + shift, self.held(at + b, d) * legato, self.rng, **kw), gain, pan)

    def harmony(self, notes, prog, inst, gain, pan=0.0, at=0.0, legato=0.86, **kw):
        """선율 아래 가장 가까운 코드 음을 함께 분다 (3도쯤 아래)."""
        for b, d, m in notes:
            if m is None:
                continue
            pcs = next(p for (s, l, p) in prog if s <= b < s + l)
            under = max(x for x in range(m - 12, m - 2) if x % 12 in pcs)
            self.put(at + b, inst(under, self.held(at + b, d) * legato, self.rng, **kw), gain, pan)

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

    def walk(self, prog, inst, gain, at=0.0, low=38, pan=-0.05):
        """걷는 저음: 뿌리, 3음, 5음, 그리고 다음 뿌리로 반음 미끄러지는 음."""
        for i, (s, l, pcs) in enumerate(prog):
            root = voicing([pcs[0]], low, low + 12)[0]
            after = voicing([prog[(i + 1) % len(prog)][2][0]], low, low + 12)[0]
            steps = [root, root + (pcs[1] - pcs[0]) % 12, root + (pcs[2] - pcs[0]) % 12, after + (1 if after < root else -1)]
            if l <= 2:
                steps = [steps[0], steps[3]]
            for k, m in enumerate(steps):
                self.put(at + s + k, inst(m, 0.78 * self.beat / SR, self.rng), gain, pan)

    def shuffle(self, bars, at=0.0, gain=1.0):
        """장터의 북: 절뚝이는 셰이커와 탬버린, 나무토막 흥정."""
        r = self.rng
        for b in range(bars):
            o = at + 4 * b
            for k in (0, 2):
                self.put(o + k, ins.kick(r), 0.7 * gain)
            for k in (1, 3):
                self.put(o + k, ins.snare(r, 0.8, 0.045), 0.6 * gain, 0.1)
                self.put(o + k, ins.tambourine(r, 0.9), 0.45 * gain, -0.3)
            for k in (0, 1, 1.5, 2, 3, 3.5):
                self.put(o + k, ins.shaker(r, 1.0 if k % 1 else 0.7), 0.6 * gain, -0.35)
            for k, f in (((1.5, 880), (3.5, 660)) if b % 2 == 0 else ((0.5, 660), (1.5, 880), (2.5, 990))):
                self.put(o + k, ins.woodblock(r, f), 0.4 * gain, 0.4)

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


# 넷째 구절: 구경꾼이 숨을 죽인다. 튜바가 어슬렁거리고 오르골이 속삭이다가 북이 다시 부른다
A_HUSH = """G5h. F5e Eb5e | F5h D5h | E5q. G5e Bb5h | A5h rh | G5h. F5e Eb5e | F5q D5q Bb5h | C6q. A5e F5q Eb5q | F5q rq F4s F4s F4s F4s F4q"""
A_HUSH_CH = "Eb | Bb | C7 | F7 | Eb | Bb | F7 | F7"


def form_alley():
    return joined(chords(A_CHORDS), chords(A_CHORDS_LAST), chords(B_CHORDS), chords(A_HUSH_CH))


def match_alley():
    s = Song("BGM_Match_Alley", 18375, 128)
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
    h, ch = parse(A_HUSH), chords(A_HUSH_CH)
    s.line(h, ins.glock, 0.75, 0.3, 96, shift=12)
    s.line(h, ins.triangle, 0.6, -0.15, 96)
    s.line([x for x in h if x[0] >= 16], ins.horn, 0.6, -0.15, 96, bright=0.6)
    s.walk(ch, ins.tuba, 0.85, 96)
    s.arp([x for x in ch if x[0] >= 16], 0.2, 96, 0.5)
    for k in range(32):
        s.put(96 + k, ins.woodblock(s.rng, 880 if k % 2 == 0 else 660), 0.45, 0.35 if k % 2 else -0.35)
        s.put(96 + k + 0.5, ins.shaker(s.rng, 1.0), 0.55, -0.3)
        if k % 2 == 0:
            s.put(96 + k, ins.kick(s.rng), 0.6)
    for k in range(16):
        s.put(112 + k * 0.5 + 8, ins.snare(s.rng, 0.2 + 0.05 * k, 0.04), 0.55, 0.1)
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


U_CH = "Bb | C | A7 | A7"


def form_rooftop():
    # 넷째 구절의 앞 네 마디는 코드 없이 묻고 답한다: 으뜸화음으로 본다
    return joined(chords(M_A_CH), chords(M_B_CH), chords(M_A_CH), chords("Dm | Dm | Gm | Gm"), chords(U_CH))


def match_rooftop():
    s = Song("BGM_Match_Rooftop", 18375, 128)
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
    # 셋째: 담 밑을 기어간다. 같은 선율을 낮은 게임기와 오르골이 나눠 속삭인다
    riff(64, names, 0.7)
    s.line([x for x in a if x[0] % 8 < 4], ins.triangle, 0.75, -0.2, 64, 0.6)
    s.line([x for x in a if x[0] % 8 >= 4], ins.glock, 0.7, 0.3, 64, shift=12)
    s.line([x for x in a if x[0] >= 16], ins.horn, 0.5, 0.1, 64, 0.6, shift=-12, bright=0.5)
    for k in range(32):
        s.put(64 + k, ins.woodblock(r, 740 if k % 4 else 988), 0.4, 0.4)
        s.put(64 + k + 0.5, ins.shaker(r, 0.8), 0.6, -0.3)
        if k % 4 == 0:
            s.put(64 + k, ins.kick(r), 0.7)
        if k % 4 == 3:
            s.put(64 + k, ins.snare(r, 0.5, 0.04), 0.55, 0.1)
    # 끝: 튜바가 묻고 게임기가 답하다가 함께 올라간다
    ask = parse("D3q F3e D3e A2q rq | rw | G2q Bb2e G2e D3q rq | rw")
    tell = parse("rw | rq A5e re F5e E5e D5q | rw | rq Bb5e re G5e F5e E5q")
    s.line(ask, ins.tuba, 1.1, -0.1, 96)
    s.line(ask, ins.horn, 0.45, -0.1, 96, shift=12)
    s.line(tell, ins.pulse, 0.85, 0.2, 96, 0.7, duty=0.125)
    s.line(tell, ins.glock, 0.3, 0.35, 96, shift=12)
    for k in range(16):
        s.put(96 + k, ins.woodblock(r, 660 if k % 2 else 880), 0.5, 0.35 if k % 2 else -0.35)
        if k % 4 == 0:
            s.put(96 + k, ins.kick(r), 0.75)
        for p in (0, 0.5):
            s.put(96 + k + p, ins.shaker(r, 0.5 + p), 0.6, -0.3)
        s.put(96 + k + 0.5, ins.snare(r, 0.25 + 0.02 * k, 0.035), 0.6, 0.1)
    up = parse("D5q D5e F5e Bb5h | E5q E5e G5e C6h | C#6q A5q G5q E5q | A5s A5s A5e A5q rh")
    cu = chords(U_CH)
    s.line(up, ins.horn, 0.95, -0.15, 112)
    s.harmony(up, cu, ins.horn, 0.5, 0.25, 112)
    s.line(up, ins.pulse, 0.3, 0.0, 112, duty=0.25)
    s.oompah(cu, ins.tuba, ins.pulse, 112, 0.85, 0.28, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(cu, 0.24, 112)
    s.march(4, 112)
    return s.finish(-18)


# ================================================================ 경기 (다) 생선 시장. 골목의 주제를 F 로 내려 절뚝이는 장터 걸음으로, 131

K_CALL = """C5e C5e A4q F4q A4q | rw | Bb4e Bb4e D5q G4q Bb4q | rw | F5e F5e C5q A4q C5q | rw | Bb4q D5q C5q E5q | F5q C5q F4q rq"""
K_REPLY = """rw | rq F#5e A5e C6e A5e F#5q | rw | rq G5e Bb5e C6e Bb5e G5q | rw | rq A5e C6e D6e C6e A5q | rw | rh A5e C6e F5q"""
K_CH = "F | D7 | Gm | C7 | F | D7 | Gm C7 | F"
K_SHOUT = """D5q rq D5e re F5q | rh Bb5e A5e G5q | C5q rq C5e re F5q | rh A5e G5e F5q |
B4q rq B4e re D5q | rh G5e F5e D5q | E5q E5q G5q G5q | Bb5e Bb5e Bb5e Bb5e C6q rq"""
K_SHOUT_CH = "Bb | Bb | F | F | G7 | G7 | C7 | C7"


def form_market():
    return joined(moved(chords(A_CHORDS), 7), chords(K_CH), chords(K_SHOUT_CH), moved(chords(A_CHORDS_LAST), 7))


def match_market():
    s = Song("BGM_Match_Market", 20160, 128, swing=True)
    r = s.rng
    a, last = parse(A_TUNE), parse("|".join(A_TUNE.split("|")[:4]) + "|" + A_LAST)
    ca, cl = moved(chords(A_CHORDS), 7), moved(chords(A_CHORDS_LAST), 7)
    # 첫째: 장터 아저씨가 콧노래로 부르는 골목 행진
    s.line(a, ins.horn, 0.85, -0.15, shift=-5, bright=0.6)
    s.walk(ca, ins.tuba, 0.85)
    for b, l, pcs in ca:  # 뒷박의 짧은 화음
        for k in range(int(l)):
            for m in voicing(pcs, 60, 72)[:3]:
                s.put(b + k + 0.5, ins.pulse(m, 0.09, r, 0.5, 0.08), 0.22, 0.3)
    s.shuffle(8)
    s.put(0, ins.cymbal(r), 0.45, 0.3)
    # 둘째: 나팔이 값을 부르고 게임기가 깎는다
    call, reply, ck = parse(K_CALL), parse(K_REPLY), chords(K_CH)
    s.line(call, ins.horn, 0.9, -0.3, 32)
    s.line(reply, ins.pulse, 0.75, 0.35, 32, duty=0.125, vib=10)
    s.line(reply, ins.glock, 0.35, 0.35, 32, shift=12)
    s.walk(ck, ins.tuba, 0.85, 32)
    s.shuffle(8, 32)
    # 셋째: 다 같이 멈췄다 외친다
    shout, cs = parse(K_SHOUT), chords(K_SHOUT_CH)
    s.line(shout, ins.horn, 0.8, -0.2, 64, 0.7)
    s.harmony(shout, cs, ins.horn, 0.5, 0.2, 64, 0.7)
    s.line(shout, ins.pulse, 0.3, 0.05, 64, 0.7, duty=0.25)
    for bar in range(8):
        o = 64 + 4 * bar
        root = voicing([cs[bar][2][0]], 38, 50)[0]
        for k in (0, 2):
            s.put(o + k, ins.tuba(root, 0.16, r), 0.95, -0.05)
            s.put(o + k, ins.kick(r), 0.75)
        for k in (2.5, 3, 3.5):
            s.put(o + k, ins.clap(r, 0.8), 0.45, 0.25)
        for k in (0, 1, 1.5, 2, 3, 3.5):
            s.put(o + k, ins.tambourine(r, 0.9 if k % 1 else 0.6), 0.45, -0.3)
    for k in range(8):
        s.put(92 + k / 2, ins.snare(r, 0.35 + 0.08 * k, 0.04), 0.6, 0.1)
    # 넷째: 시장 사람이 모두 따라 부른다
    s.line(last, ins.horn, 0.8, -0.2, 96, shift=-5)
    s.harmony([(b, d, None if m is None else m - 5) for b, d, m in last], cl, ins.horn, 0.45, 0.25, 96)
    s.line([x for x in last if x[1] >= 1], ins.glock, 0.5, 0.35, 96, shift=7)
    s.arp(cl, 0.2, 96, 0.5)
    s.walk(cl, ins.tuba, 0.85, 96)
    s.shuffle(8, 96, 1.05)
    s.put(96, ins.cymbal(r), 0.5, 0.3)
    return s.finish(-18)


# ================================================================ 경기 (라) 거실. 대회의 결승. Eb 장조, 126

L_MINOR = """G4q C5q Eb5q. D5e | C5q. B4e C5h | Ab4q C5q F5q. Eb5e | D5h. rq | G5q. F5e Eb5q C5q | Ab5q. G5e F5h | Eb5q D5q C5q Ab4q | Bb4e Bb4e Bb4q Bb4s Bb4s Bb4s Bb4s Bb4q"""
L_MINOR_CH = "Cm | Cm | Fm | G7 | Cm | Fm | Fm | Bb7"


def stretched(notes, times_):
    return [(b * times_, d * times_, m) for b, d, m in notes]


def form_living():
    half = [(b * 2, l * 2, p) for b, l, p in chords(A_CHORDS)[:3]] + [(24.0, 8.0, chords("F7")[0][2])]
    return joined(moved(chords(A_CHORDS), 5), moved(half, 5), chords(L_MINOR_CH), moved(chords(A_CHORDS_LAST), 5))


def match_living():
    s = Song("BGM_Match_Living", 21000, 128)
    r = s.rng
    a, last = parse(A_TUNE), parse("|".join(A_TUNE.split("|")[:4]) + "|" + A_LAST)
    form = form_living()

    def clock(bars, at, gain=1.0):
        for k in range(bars * 4):
            s.put(at + k, ins.woodblock(r, 988 if k % 2 == 0 else 740), 0.55 * gain, -0.3 if k % 2 else 0.3)

    # 첫째: 아무도 없는 거실. 벽시계와 오르골이 골목의 노래를 기억한다
    ca = moved(chords(A_CHORDS), 5)
    s.line(a, ins.glock, 0.8, 0.2, shift=5)
    s.line(a, ins.triangle, 0.45, -0.2, 0, 0.7, shift=-7)
    for b, l, pcs in ca:
        s.put(b, ins.tuba(voicing([pcs[0]], 38, 50)[0], 0.85 * l / 2 * s.beat / SR, r), 0.7, -0.05)
        if l > 2:
            s.put(b + 2, ins.tuba(voicing([pcs[2]], 38, 50)[0], 0.7 * s.beat / SR, r), 0.55, -0.05)
    clock(8, 0)
    for k in range(64):
        s.put(k / 2, ins.shaker(r, 0.8 if k % 2 else 0.4), 0.45, -0.35)
    for b in range(4, 8):
        s.put(4 * b, ins.kick(r), 0.6)
        s.put(4 * b + 2, ins.kick(r), 0.5)
    # 둘째: 같은 노래를 두 배로 늘려 나팔 셋이 엄숙하게 입장한다
    slow = [(b, d, None if m is None else m - 7) for b, d, m in stretched(parse("|".join(A_TUNE.split("|")[:4])), 2)]
    cs = [(b - 32, l, p) for b, l, p in form if 32 <= b < 64]
    s.line(slow, ins.horn, 0.9, -0.15, 32, 0.92)
    s.harmony(slow, cs, ins.horn, 0.5, 0.25, 32, 0.92)
    s.line(slow, ins.horn, 0.3, 0.0, 32, 0.92, shift=-12, bright=0.6)
    s.arp(cs, 0.24, 32, 0.25, 70, 89)
    for k in range(32):
        pcs = next(p for b, l, p in cs if b <= k < b + l)
        s.put(32 + k, ins.tuba(voicing([pcs[0] if k % 2 == 0 else pcs[2]], 38, 50)[0], 0.5 * s.beat / SR, r), 0.75, -0.05)
    for b in range(8):
        s.put(32 + 4 * b, ins.timpani(voicing([cs[min(b // 2, 3)][2][0]], 39, 51)[0], r), 0.6, 0.1)
        s.put(32 + 4 * b + 3.5, ins.timpani(voicing([cs[min(b // 2, 3)][2][2]], 39, 51)[0], r, 0.7), 0.45, 0.1)
    s.march(8, 32, 0.8)
    # 셋째: 그늘. 현관문 쪽을 자꾸 돌아본다
    mn, cm = parse(L_MINOR), chords(L_MINOR_CH)
    s.line(mn, ins.pulse, 0.75, -0.15, 64, 0.8, duty=0.25, vib=12)
    s.line(mn, ins.horn, 0.45, 0.2, 64, 0.8, shift=-12, bright=0.6)
    for b, l, pcs in cm:
        root = voicing([pcs[0]], 38, 50)[0]
        for k in (0, 1.5, 2, 3):
            s.put(64 + b + k, ins.tuba(root + (7 if k == 3 else 0), 0.16, r), 0.8, -0.05)
            s.put(64 + b + k, ins.triangle(root, 0.16, r), 0.3, 0.05)
        s.put(64 + b, ins.timpani(root, r), 0.55, 0.15)
    clock(8, 64, 0.9)
    for b in range(8):
        for k in (0, 1.5):
            s.put(64 + 4 * b + k, ins.kick(r), 0.65)
        s.put(64 + 4 * b + 2, ins.snare(r, 0.8), 0.6, 0.1)
    for k in range(16):
        s.put(92 + k / 4, ins.snare(r, 0.25 + 0.75 * (k / 15) ** 1.5, 0.04), 0.6, 0.1)
    # 넷째: 모두 함께. 이 대회에서 가장 큰 소리
    cl = moved(chords(A_CHORDS_LAST), 5)
    low = [(b, d, None if m is None else m - 7) for b, d, m in last]
    s.line(low, ins.horn, 0.8, -0.2, 96)
    s.harmony(low, cl, ins.horn, 0.5, 0.25, 96)
    s.line(last, ins.pulse, 0.4, 0.05, 96, shift=5, duty=0.25)
    s.line([x for x in last if x[1] >= 1], ins.glock, 0.5, 0.35, 96, shift=5)
    s.oompah(cl, ins.tuba, ins.pulse, 96, 0.9, 0.28, pah_kw={"duty": 0.5, "tau": 0.12})
    s.arp(cl, 0.22, 96, 0.25, 70, 89)
    s.march(8, 96)
    for b in range(8):
        s.put(96 + 4 * b, ins.timpani(voicing([cl[min(b, len(cl) - 1)][2][0]], 39, 51)[0], r), 0.6, 0.1)
    s.put(112, ins.cymbal(r), 0.45, 0.3)
    return s.finish(-18)


# ================================================================ 막판에 겹치는 층. 맵 음악과 길이와 코드가 같고 모노다

def rush_layer(name, beat, form, beats=128, swing=False):
    """막판 10 초에 게임이 맵 음악 위로 올린다 (전체의 높이와 빠르기도 반음 올린다). 어느 마디에서 올라와도 맞게 곡 전체를 따라 그린다.
    뛰는 저음과 좁은 작은북, 높은 게임기 분산화음. 선율은 없다: 경기의 소리와 다투지 않게."""
    s = Song(name, beat, beats, swing=swing)
    r = s.rng
    grid = 0.5 if swing else 0.25
    for b, l, pcs in form:
        top = voicing(pcs, 79, 96)
        for k in range(int(round(l / grid))):
            s.put(b + k * grid, ins.pulse(top[(0, 2, 1, 2)[k % 4] % len(top)], 0.07, r, 0.125, 0.06), 0.5 if k % 4 == 0 else 0.36)
        root = voicing([pcs[0]], 38, 50)[0]
        for k in range(int(round(l * 2))):
            s.put(b + k / 2, ins.tuba(root + (12 if k % 2 else 0), 0.1, r), 0.55)
    for k in range(int(beats / grid)):
        b = k * grid
        accent = 1.0 if b % 1 == 0 else (0.55 if b % 0.5 == 0 else 0.3)
        s.put(b, ins.snare(r, accent * (0.6 + 0.4 * (b % 4) / 4), 0.035), 0.55)
    for k in range(beats * 2):
        s.put(k / 2, ins.woodblock(r, 1175 if k % 2 == 0 else 880), 0.6)
    for k in range(beats):
        s.put(k, ins.kick(r), 0.75)
        s.put(k + 0.5, ins.tambourine(r), 0.5)
    return s.finish(-21, wet=0.06)[0]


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
W_TUNE_2 = "F5e re D5t Eb5t F5t Bb5q F5q | G5e Bb5e A5e C6e Bb5h"


def _win(s, lead_, second, low, tune=W_TUNE):
    r = s.rng
    n, c = parse(tune), chords("Bb | Eb F")
    s.line(n, lead_, 0.95, -0.15)
    s.harmony([x for x in n if x[1] >= 0.5], [(0, 4, c[0][2]), (4, 1, c[1][2]), (5, 1, c[2][2]), (6, 2, c[0][2])], second, 0.55, 0.25)
    for b, m in ((0, 46), (1, 46), (2, 41), (3, 46), (4, 39), (5, 41), (6, 46)):
        s.put(b, low(m, 0.28 if b < 6 else 0.8, r), 0.9)
    for m in (58, 62, 65):
        s.put(6, second(m, 0.8, r), 0.4, 0.2)


def win(i=1):
    from sfx import squeak
    s = Song(f"BGM_Win_{i:02d}", 18375, 8, loop=False, tail=0.9)
    r = s.rng
    _win(s, ins.horn, ins.horn, ins.tuba, (W_TUNE, W_TUNE_2)[i - 1])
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


def lose(i=1):
    """진 쪽의 마무리. 놀리지 않는다: 한 번 고개를 떨구고 다시 든다."""
    s = Song(f"BGM_Lose_{i:02d}", 25200, 8, loop=False, tail=0.6)
    r = s.rng
    n = parse(("C5q. A4e Bb4q Db5q | C5q re A4e rh", "A4q C5q Db5q. Bb4e | A4q re C5e rh")[i - 1])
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


MUSIC = {"BGM_Title": (title, True), "BGM_Ending": (ending, True),
         "BGM_Match_Alley": (match_alley, True), "BGM_Match_Rooftop": (match_rooftop, True),
         "BGM_Match_Market": (match_market, True), "BGM_Match_Living": (match_living, True),
         "BGM_Rush_Alley": (lambda: rush_layer("BGM_Rush_Alley", 18375, form_alley()), True),
         "BGM_Rush_Rooftop": (lambda: rush_layer("BGM_Rush_Rooftop", 18375, form_rooftop()), True),
         "BGM_Rush_Market": (lambda: rush_layer("BGM_Rush_Market", 20160, form_market(), swing=True), True),
         "BGM_Rush_Living": (lambda: rush_layer("BGM_Rush_Living", 21000, form_living()), True),
         "BGM_Win_01": (lambda: win(1), False), "BGM_Win_02": (lambda: win(2), False),
         "BGM_Lose_01": (lambda: lose(1), False), "BGM_Lose_02": (lambda: lose(2), False)}
ALT = {"ALT_Match_A": (alt_match, True), "ALT_Win": (alt_win, False)}
