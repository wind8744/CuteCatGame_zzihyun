"""곡 둘. 콘트라베이스가 이끈다.

BGM_Night    라단조의 느린 밤 (♩ = 66, 32 마디). 베이스가 혼자 걷다 멈추고, 전기 피아노가 뒤에서 숨만 쉬고, 창밖에 먼 비가 깔린다.
             쉼표가 많다: 정적에서 어디를 끊어도 빈 데가 들리지 않게. 끝 마디의 화음이 첫 마디로 풀린다.
BGM_Morning  같은 가락이 바장조로 밝아진 아침 (♩ = 84, 24 마디). 엔딩과 크레딧에 난다. 비는 없다.
둘 다 끝을 넘는 울림을 처음으로 되감아 이음매가 없다 (Song 의 loop).
"""
import _path  # noqa: F401
import numpy as np

import instruments as ins
from bass import upright
from catalog import BGM_LUFS
from dsp import SR, band, lowpass, rng_for, shaped_noise, times, unit
from score import Song, chords, joined, parse, voicing

HOP = 128

NIGHT_A = "Dm7 | Dm7 | Gm7 | Gm7 | Bbmaj7 | A7 | Dm7 | Dm7"
NIGHT_B = "F | C6 | Gm7 | Dm7 | Bbmaj7 | F | Gm7 | A7"
NIGHT = joined(chords(NIGHT_A), chords(NIGHT_A), chords(NIGHT_B), chords(NIGHT_A))

# 베이스: 뿌리를 놓고, 쉬고, 다음 마디로 한 걸음 걷는다
NIGHT_WALK = (
    "D2q. A2e D3q rq | rh A2q C3q | G2q. D3e F3q rq | rh D3q B2q | Bb2q. F2e A2q rq | A2q rq C#3q E3q | D3q. A2e F2q rq | D2h rh",
    "D2q. F2e A2q rq | rh D3q C3q | Bb2q. A2e G2q rq | rh F2q G2q | Bb2q. D3e F3q rq | E3q rq C#3q A2q | D2q. A2e D3q rq | rh C3q E2q",
    "F2h A2q C3q | C3q. G2e E2q rq | G2h Bb2q D3q | D3q. A2e F2q rq | Bb2h D3q F3q | F3q. C3e A2q rq | G2h Bb2q G2q | A2q rq E2q A2q",
    "D2q. A2e D3q rq | rh A2q C3q | G2q. D3e F3q rq | rh D3q B2q | Bb2q. F2e A2q rq | A2q rq C#3q E3q | D3h rh | rw",
)

# 피아노가 혼잣말하는 가락. 넷 가운데 셋째와 넷째에만 있다
NIGHT_TUNE_B = "rq A4q C5h | rw | rq Bb4q D5h | C5q A4h. | rq D5q F5h | E5q C5h. | rq D5q Bb4h | A4w"
NIGHT_TUNE_A = "rw | rh A4q D5q | D5h. rq | rh F5q D5q | C5h. rq | rw | rq F4q A4h | D4w"

MORNING_A = "F | Dm7 | Bbmaj7 | C6 | F | Dm7 | Gm7 | C7"
MORNING_B = "Bbmaj7 | C6 | Am7 | Dm7 | Gm7 | C7 | F | F"
MORNING = joined(chords(MORNING_A), chords(MORNING_B), chords(MORNING_A))
MORNING_WALK = (
    "F2q. C3e F3q C3q | D3q. A2e F2q A2q | Bb2q. F2e D3q Bb2q | C3q. G2e E2q G2q | F2q. A2e C3q A2q | D3q. C3e A2q F2q | G2q. Bb2e D3q Bb2q | C3q G2q E2q C3q",
    "Bb2q. D3e F3q D3q | C3q. E3e G2q E3q | A2q. C3e E3q C3q | D3q. A2e F2q A2q | G2q. Bb2e D3q G2q | C3q. G2e Bb2q E2q | F2q. C3e F3q C3q | F2h rh",
    "F2q. C3e F3q C3q | D3q. A2e F2q A2q | Bb2q. F2e D3q Bb2q | C3q. G2e E2q G2q | F2q. A2e C3q A2q | D3q. C3e A2q F2q | G2q. Bb2e D3q Bb2q | C3q G2q E2q C3q",
)
MORNING_TUNE = (
    "rq A4q C5h | A4q F4q A4h | rq D5q F5h | E5q D5q C5h | rq C5q F5h | E5q D5q A4h | Bb4q D5q F5q D5q | C5h. rq",
    "D5q. F5e D5h | E5q. G5e E5h | C5q. E5e C5h | A4q D5q F5h | D5q. Bb4e G4h | Bb4q C5q E5h | F5w | rw",
    "rq A4q C5h | A4q F4q A4h | rq D5q F5h | E5q D5q C5h | rq C5q F5h | E5q D5q A4h | Bb4q D5q E5q G5q | E5h. rq",
)


def song_of(name, bpm, bars):
    """박 하나의 길이를 HOP 의 배수로 놓는다: 깔리는 잡음도 고리가 된다."""
    beat = round(60 * SR / bpm / HOP) * HOP
    return Song(name, beat, bars * 4)


def comp(song, prog, gain, low, high, every=1, delay=0.0, length=0.8, bright=0.5, skip=()):
    """화음을 뒤에서 여리게 놓는다."""
    for k, (at, span, pcs) in enumerate(prog):
        if k % every or k in skip:
            continue
        for j, m in enumerate(voicing(pcs, low, high)[:4]):
            song.note(at + delay, ins.epiano, m, span * length, gain * (0.9 ** j), pan=0.18 - 0.1 * j, bright=bright)


def far_rain(song, gain):
    """창밖의 먼 비. 음악과 함께 커지고 함께 사라진다."""
    for side in range(2):
        rng = rng_for(f"{song.name}/rain{side}")
        x = shaped_noise(song.n, rng, band(1250, 1.4), loop=True)
        swell = 1 + 0.15 * np.sin(2 * np.pi * 3 * times(song.n) * SR / song.n + side)
        song.buf[side] += gain * lowpass(x / np.sqrt(np.mean(x ** 2)), 5000, loop=True) * swell


def night():
    song = song_of("BGM_Night", 66, 32)
    for k, bars in enumerate(NIGHT_WALK):
        song.line(parse(bars), upright, 1.0, 0.0, at=32 * k, legato=0.96)
    comp(song, NIGHT, 0.15, 57, 72, every=2, delay=1.0, length=0.6)
    song.line(parse(NIGHT_TUNE_B), ins.epiano, 0.36, -0.2, at=64, legato=1.0, bright=0.55)
    song.line(parse(NIGHT_TUNE_A), ins.epiano, 0.32, -0.2, at=96, legato=1.0, bright=0.5)
    for bar in range(32):
        for beat in (1, 3):
            song.put(bar * 4 + beat, ins.soft_shaker(song.rng, 0.3), 0.22, 0.25)
    far_rain(song, 0.034)
    return song


def morning():
    song = song_of("BGM_Morning", 84, 24)
    for k in range(3):
        song.line(parse(MORNING_WALK[k]), upright, 0.85, 0.0, at=32 * k, legato=0.92)
        song.line(parse(MORNING_TUNE[k]), ins.kalimba, 0.42, -0.2, at=32 * k, legato=1.0, ring=0.8, bright=0.7)
    comp(song, MORNING, 0.17, 57, 72, delay=0.5, length=0.8, bright=0.6)
    for at, _, pcs in MORNING:
        high = voicing(pcs, 60, 77)
        for i, step in enumerate((1.5, 2.5, 3.5)):
            song.note(at + step, ins.uke, high[i % len(high)], 0.5, 0.2, pan=0.35)
    return song


# 이름 → (짓는 함수, 화음, 조의 으뜸음, 쓰는 때)
SONGS = {
    "BGM_Night": (night, NIGHT, "타이틀, 벽시계, 판. 겨누는 동안 작게, 구르면 가라앉고, 정적에는 0"),
    "BGM_Morning": (morning, MORNING, "엔딩의 불이 켜질 때부터 크레딧까지"),
}


def build(name):
    return SONGS[name][0]().finish(BGM_LUFS, wet=0.16, room=0.34, fast=True)
