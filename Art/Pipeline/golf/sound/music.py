"""거실의 곡과 음악의 색 시안. 가락은 이 파일에서 새로 지었다. 악보 읽기와 곡의 바탕은 공통 파이프라인 score.py 에 있다.

곡은 표본 수가 같은 두 파일이다.
  BGM_LivingRoom_Low  둥근 저음, 낮은 화음, 발로 누르는 북. 덮치는 동안 이것만 남는다
  BGM_LivingRoom_Top  나머지 전부 (가락, 우쿨렐레, 나무 테, 셰이커)
둘을 더한 것이 온전한 곡이고, 리미터의 이득도 더한 것에서 한 번만 구해 둘에 똑같이 곱했다. 그래서 층을 내렸다 올려도 크기가 출렁이지 않는다.
필터 대신 층인 까닭은 README 에 있다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import re

import numpy as np

import instruments as ins
import kit
import score
from dsp import CEILING, SR, highpass, limit, loudness_integrated, lowpass, rng_for, secs, times, true_peak_fast
from score import parse, voicing

BGM_LUFS = -20.0
KEY = 7                         # 사장조
G_PENTATONIC = (0, 2, 4, 7, 9)  # KEY 에서 센 반음. 보상 음이 쓰는 음
CHORDS = {**score.CHORDS, "m6": (0, 3, 7, 9)}
BOSSA = 22500                   # 한 박의 표본 수 (117.6 BPM)

# 네 구절 × 여덟 마디. 구절 사이에 겹치는 음이 없게 마디 안에서 끝낸다. "~" 는 다음 음과 이어 부른다 (당김음)
A_HEAD = """rq B4e D5e~ D5q. B4e | A4e B4e~ B4h rq | rq C5e E5e~ E5q. D5e | C5e A4e~ A4h rq |"""
A_OPEN = A_HEAD + """rq A4e D5e~ D5q. F#5e | E5q. D5e B4h | C5e B4e A4q E5q. C5e | B4e A4e~ A4h rq"""
A_CLOSE = A_HEAD + """F#5q. D5e E5q D5q | C5q. E5e D5q A4q | B4e G4e~ G4h rq | rw"""
B_TUNE = """E5q. D5e E5q G5q | Eb5q. D5e C5h | D5q. B4e D5q F#5q | G#4q B4q D5h |
C5q. B4e C5q E5q | Eb5q. D5e Eb5q G5q | F#5q D5q E5e D5e B4q | C5q A4q rh"""
A_CHORDS = "Gmaj7 | Em7 | Am7 | D7 | Bm7 | E7 | Am7 | D7"
A_CHORDS_CLOSE = "Gmaj7 | Em7 | Am7 | D7 | Bm7 E7 | Am7 D7 | G6 | G6"
B_CHORDS = "Cmaj7 | Cm6 | Bm7 | E7 | Am7 | Cm6 | Bm7 E7 | Am7 D7"


def tune(text):
    """parse 와 같되 "~" 가 붙은 음을 다음의 같은 음과 잇는다."""
    marks = [tok.endswith("~") for bar in text.split("|") for tok in bar.split()]
    out, joining = [], False
    for (b, d, m), mark in zip(parse(text.replace("~", "")), marks):
        if joining:
            if m != out[-1][2]:
                raise ValueError(f"{b} 박: 이을 음이 다르다")
            out[-1] = (out[-1][0], out[-1][1] + d, m)
        else:
            out.append((b, d, m))
        joining = mark
    return out


def progression(text, bar=4.0):
    out, at = [], 0.0
    for part in text.split("|"):
        names = part.split()
        for c in names:
            root = re.match(r"[A-G][b#]?", c)[0]
            pcs = [(ins.midi(root + "4") + i) % 12 for i in CHORDS[c[len(root):]]]
            out.append((at, bar / len(names), pcs))
            at += bar / len(names)
    return out


def shifted(items, beats):
    return [(b + beats, *rest) for b, *rest in items]


def comping(prog, low, high, count=3):
    """화음마다 뿌리를 뺀 음 셋. 앞 화음에서 가장 적게 움직이는 자리를 고른다 (저음이 뿌리를 맡는다)."""
    out, before = [], None
    for b, l, pcs in prog:
        tones = [pcs[1], pcs[3], pcs[2]] if len(pcs) > 3 else list(pcs)
        tones = tones[:count]
        best = None
        for bottom in range(low, high):
            if bottom % 12 not in tones:
                continue
            notes = [bottom]
            for m in range(bottom + 1, bottom + 13):
                if m % 12 in tones and m % 12 not in [x % 12 for x in notes]:
                    notes.append(m)
            if notes[-1] >= high or len(notes) < len(tones):
                continue
            cost = abs(np.mean(notes) - (low + high) / 2) * 0.3 if before is None else sum(abs(x - y) for x, y in zip(notes, before))
            if best is None or cost < best[0]:
                best = (cost, notes)
        before = best[1]
        out.append((b, l, before))
    return out


class Song(score.Song):
    def room(self, wet, room):
        """score.Song.finish 와 같은 울림을 얹되 크기는 맞추지 않는다. 층끼리 더한 뒤 한 번에 맞추기 위해서다."""
        n = secs(room * 3.5)
        r = rng_for(self.name + "/room")
        out = self.buf.copy()
        size = self.n if self.loop else 1 << int(np.ceil(np.log2(self.n + n + SR)))
        for c in range(2):
            ir = lowpass(highpass(r.standard_normal(n), 250), 5200) * np.exp(-times(n) / (room / 2.2))
            ir = np.concatenate([np.zeros(secs(0.012 + 0.003 * c)), ir])
            ir /= np.sqrt(np.sum(ir ** 2))
            src = 0.7 * self.buf[c] + 0.3 * self.buf[1 - c]
            out[c] += wet * np.fft.irfft(np.fft.rfft(src, size) * np.fft.rfft(ir, size), size)[:self.n]
        out = np.stack([highpass(c, 45, loop=self.loop) for c in out])
        if not self.loop:
            k = secs(0.6)
            out[:, -k:] *= np.linspace(1, 0, k) ** 1.5
        return out

    # ------------------------------------------------ 낮은 층

    def bossa_bass(self, prog, at=0.0, gain=1.0):
        """둥근 저음: 뿌리를 길게, 당김음으로 한 번 더, 셋째 박에 5음."""
        for b, l, pcs in prog:
            root = voicing([pcs[0]], 38, 50)[0]
            fifth = root + (pcs[2] - pcs[0]) % 12
            fifth = fifth - 12 if fifth > 50 else fifth
            steps = ((0, root, 1.35, 1.0), (1.5, root, 0.45, 0.6), (2, fifth, 1.35, 0.85), (3.5, fifth, 0.45, 0.55))
            for s, m, d, v in steps:
                if s < l:
                    self.note(at + b + s, ins.soft_bass, m, d, gain * v, 0.0)

    def low_pad(self, prog, at=0.0, gain=1.0):
        """낮은 화음을 길게. 덮치는 동안 화음이 어디로 가는지 이것이 들려준다."""
        for b, l, notes in comping(prog, 52, 67):
            for j, m in enumerate(notes):
                self.note(at + b, ins.warm_pad, m, l * 0.9, gain, -0.25 + 0.25 * j, attack=0.25, release=0.5, bright=1.6)

    def feet(self, bars, at=0.0, gain=1.0):
        for b in range(bars):
            for k, v in ((0, 0.55), (2, 1.0), (3.5, 0.35)):
                self.put(at + 4 * b + k, kit.surdo(self.rng, v), gain)

    # ------------------------------------------------ 위의 층

    def bossa_strum(self, prog, at=0.0, gain=1.0, pan=0.32):
        """줄 뜯는 화음. 두 마디짜리 엇박: 0, 1.5, 3 | 0.5, 2, 3. 줄을 훑지 않고 손가락으로 함께 집는다."""
        for b, l, notes in comping(prog, 59, 74):
            for s, v in ((0, 0.9), (1.5, 0.7), (3, 0.8)) if int((at + b) // 4) % 2 == 0 else ((0.5, 0.75), (2, 0.9), (3, 0.6)):
                here = s - (at + b) % 4
                if 0 <= here < l:
                    for j, m in enumerate(notes):
                        self.note(at + b + here + j * 0.008, ins.uke, m, 0.8, gain * v * self.rng.uniform(0.92, 1.0), pan, bright=0.8)

    def clave(self, bars, at=0.0, gain=1.0):
        for b in range(bars):
            for k in ((0, 1.5, 3) if b % 2 == 0 else (1, 2.5)):
                self.put(at + 4 * b + k, kit.rim(self.rng, self.rng.uniform(0.85, 1.0)), gain, -0.35)

    def sand(self, bars, at=0.0, gain=1.0):
        for b in range(bars):
            for k in range(8):
                self.put(at + 4 * b + k / 2, kit.sand(self.rng, (0.75, 0.4, 0.6, 0.55)[k % 4]), gain, 0.45)


def master_stems(stems, target, loop):
    """층들의 합을 목표 크기로 맞춘다. 이득 곡선 하나를 모든 층에 똑같이 곱하므로, 다시 더하면 맞춘 곡 그대로다."""
    count = len(stems)
    x = np.concatenate([sum(stems)] + stems)  # 합 두 줄, 그리고 층마다 두 줄. 어느 것도 천장을 넘지 않는다
    x = x / np.max(np.abs(x))
    gain = 1.0
    for _ in range(8):
        z = limit(x * gain, CEILING, loop=loop)
        diff = target - loudness_integrated(z[:2])
        if abs(diff) < 0.05:
            break
        gain *= 10 ** (np.clip(diff, -12, 6) / 20)
    top = max(true_peak_fast(z[2 * k:2 * k + 2]) for k in range(count + 1))
    if top > 10 ** (-1.2 / 20):  # 층을 따로 반올림한 뒤 더해도 −1 dBFS 아래이게 조금 더 비운다
        z = z * (10 ** (-1.2 / 20) / top)
    return [z[2 + 2 * k:4 + 2 * k] for k in range(count)]


# ================================================================ 거실. 사장조, 117.6, 서른두 마디 (65.3 초)

FORM = ((0, A_OPEN, A_CHORDS), (32, A_CLOSE, A_CHORDS_CLOSE), (64, B_TUNE, B_CHORDS), (96, A_OPEN, A_CHORDS))


def living_form():
    """곡 전체의 (가락, 화음). 검사가 읽는다."""
    melody, prog = [], []
    for at, t, c in FORM:
        melody += shifted(tune(t), at)
        prog += shifted(progression(c), at)
    return melody, prog


def living_room():
    """(낮은 층, 위의 층, {층: 낸 음}). 첫째 장난감 피아노, 둘째 멜로디언, 셋째 칼림바, 넷째 모두 함께."""
    low, top = Song("BGM_LivingRoom_Low", BOSSA, 128), Song("BGM_LivingRoom_Top", BOSSA, 128)
    _, prog = living_form()
    low.bossa_bass(prog, gain=0.7)
    low.low_pad(prog, gain=0.55)
    low.feet(32, gain=0.4)

    top.bossa_strum(prog, gain=0.34)
    top.clave(32, gain=0.5)
    top.sand(8, 0, 0.6)
    top.sand(8, 32, 0.8)
    top.sand(8, 96, 0.8)
    a, close, b = tune(A_OPEN), tune(A_CLOSE), tune(B_TUNE)
    top.line(a, ins.toy_piano, 0.95, -0.12)
    top.line(close, ins.melodica, 0.62, -0.1, 32, 0.88)
    top.line([x for x in close if x[1] >= 1.5], ins.celesta, 0.2, 0.25, 32, shift=12, ring=0.6)
    # 멜로디언이 쉬는 두 마디에 장난감 피아노가 짧게 대답한다
    top.line(parse("rh rq B5e A5e | G5q D5q E5e G5e re D5e"), ins.toy_piano, 0.5, 0.25, 56)
    top.line(b, ins.kalimba, 0.7, -0.1, 64, ring=0.9)
    for st, l, notes in comping(shifted(progression(B_CHORDS), 64), 74, 89):  # 오르골이 화음의 꼭대기를 띄엄띄엄
        top.note(st + 0.5, ins.music_box, notes[-1], 1, 0.22, 0.4, ring=0.7)
        if l >= 4:
            top.note(st + 2.5, ins.music_box, notes[1], 1, 0.18, 0.4, ring=0.7)
    for k in range(8):
        top.put(64 + 4 * k + 1, kit.swish(top.rng, 0.5), 0.8, 0.2)
        top.put(64 + 4 * k + 3, kit.swish(top.rng, 0.5), 0.8, 0.2)
    top.line(a, ins.toy_piano, 0.8, -0.15, 96)
    top.line(a, ins.flute, 0.4, 0.12, 96, 0.9)
    top.line([x for x in a if x[1] >= 1.5], ins.celesta, 0.2, 0.3, 96, shift=12, ring=0.6)
    notes = {"Low": low.notes, "Top": top.notes}
    return (*master_stems([low.room(0.08, 0.28), top.room(0.16, 0.34)], BGM_LUFS, True), notes)


# ================================================================ 음악의 색 시안 셋. 같은 가락(둘째 구절), 같은 화음, 다른 색

def _sketch(name, beat, swing=False, tail=0.8):
    return Song(name, beat, 32, loop=False, tail=tail, swing=swing), tune(A_CLOSE), progression(A_CHORDS_CLOSE)


def _finish(s, wet, room):
    return master_stems([s.room(wet, room)], BGM_LUFS, False)[0]


def sketch_bossa():
    """장난감 보사노바: 장난감 피아노와 멜로디언, 집어 뜯는 우쿨렐레, 나무 테. 게임에 넣은 곡과 같은 편성."""
    s, n, c = _sketch("BGM_Sketch_Bossa", BOSSA)
    s.bossa_bass(c, gain=0.8)
    s.low_pad(c, gain=0.45)
    s.feet(7, gain=0.4)
    s.bossa_strum(c[:-1], gain=0.34)
    s.clave(7, gain=0.5)
    s.sand(7, gain=0.75)
    s.line([x for x in n if x[0] < 16], ins.toy_piano, 0.95, -0.12)
    s.line([x for x in n if x[0] >= 16], ins.melodica, 0.62, -0.1, legato=0.88)
    s.line([x for x in n if x[0] >= 16 and x[1] >= 1], ins.toy_piano, 0.35, 0.2, shift=12)
    for j, m in enumerate((55, 62, 64, 71, 74)):
        s.note(28 + 0.05 * j, ins.uke, m, 2.0, 0.4, 0.2)
    s.note(29, ins.celesta, 86, 2, 0.3, 0.3)
    return _finish(s, 0.16, 0.34), s.notes


def sketch_nap():
    """낮잠 같은 피아노와 붓 드럼. 84, 8분을 절뚝이는 느린 재즈."""
    s, n, c = _sketch("BGM_Sketch_Nap", 31500, swing=True)
    s.line(n, kit.felt_piano, 1.25, -0.08, legato=1.05)
    for b, l, notes in comping(c[:-1], 50, 66):  # 왼손: 첫 박 조금 뒤에 화음
        for s_, v in ((0, 0.5), (2.5, 0.36)) if l >= 4 else ((0, 0.5),):
            for j, m in enumerate(notes):
                s.note(b + s_ + 0.012 * j, kit.felt_piano, m, min(l, 2.2), v, -0.25)
    for b, l, pcs in c[:-1]:
        root = voicing([pcs[0]], 38, 50)[0]
        fifth = root + 7 if root + 7 <= 50 else root - 5
        s.note(b, ins.soft_bass, root, 1.8, 0.72, 0.05)
        if l >= 4:
            s.note(b + 2, ins.soft_bass, fifth, 1.7, 0.6, 0.05)
    for b in range(7):
        for k in range(4):  # 붓은 박마다 둥글게 쓸고, 2·4 박에 살짝 두드린다
            s.put(4 * b + k, kit.swish(s.rng, 0.62, 1.0 if k % 2 == 0 else 0.7), 1.0, 0.25)
        for k in (1, 3):
            s.put(4 * b + k, ins.brush(s.rng, 0.8, 0.16), 0.55, 0.25)
            s.put(4 * b + k + 0.5, ins.brush(s.rng, 0.35, 0.1), 0.45, 0.25)
    for j, m in enumerate((43, 55, 59, 64, 69, 74)):
        s.note(28 + 0.09 * j, kit.felt_piano, m, 3.2, 0.55, -0.1)
    return _finish(s, 0.2, 0.45), s.notes


def sketch_whistle():
    """휘파람과 우쿨렐레. 112.5, 산책하는 걸음."""
    s, n, c = _sketch("BGM_Sketch_Whistle", 23520)
    s.line(n, kit.whistle, 0.72, -0.05, legato=0.92, shift=12)
    for b, l, pcs in c[:-1]:
        v = voicing(pcs, 60, 75)[-4:]
        for k, vel, way in ((0, 1.0, 1), (1, 0.7, 1), (1.5, 0.5, -1), (2, 0.9, 1), (3, 0.7, 1), (3.5, 0.5, -1)):
            if k < l:
                for j, m in enumerate(v if way > 0 else v[::-1]):
                    s.note(b + k + j * 0.024, ins.uke, m, 0.42, 0.34 * vel, 0.3)
        root = voicing([pcs[0]], 38, 50)[0]
        fifth = root + 7 if root + 7 <= 50 else root - 5
        s.note(b, ins.soft_bass, root, 0.9, 0.72)
        if l >= 4:
            s.note(b + 2, ins.soft_bass, fifth, 0.9, 0.6)
    for b in range(7):
        for k in (1, 3):  # 무릎을 치는 듯한 작은 소리
            s.put(4 * b + k, ins.hand_drum(s.rng, 230, 0.5), 0.4, -0.25)
        for k in range(8):
            s.put(4 * b + k / 2, kit.sand(s.rng, 0.7 if k % 2 else 0.4), 0.6, 0.4)
    for j, m in enumerate((55, 62, 67, 71, 76)):
        s.note(28 + 0.05 * j, ins.uke, m, 2.0, 0.42, 0.2)
    s.note(28, ins.soft_bass, 43, 2.0, 0.7)
    return _finish(s, 0.14, 0.3), s.notes


SKETCHES = {"음악색_1_장난감_보사노바": (sketch_bossa, BOSSA), "음악색_2_낮잠_피아노와_붓드럼": (sketch_nap, 31500),
            "음악색_3_휘파람과_우쿨렐레": (sketch_whistle, 23520)}
