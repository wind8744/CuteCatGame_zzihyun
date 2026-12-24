"""하루와 보상의 징글 (M10e §2.3). 아침 징글 넷은 계절 곡 파일에 (spring·summer·autumn·winter.morning), 큰 징글은 sfx.py 에 있고
여기에는 나머지 다섯이 있다. 모두 C 장조 5음 (C D E G A) 만 낸다. 효과음 막대에 묶이고 크기 층은 sfx.TIERS 를 따른다.

  SFX_Jingle_Sleep           하루 징글 −19  3.9 초  주제의 첫 마디를 거꾸로 느리게 내려오는 자장가. 오르골과 패드
  SFX_Jingle_Summary         하루 징글 −19  2.0 초  동전이 한 닢씩 쌓이며 오른다 (첼레스타 + 짧은 동전 소리)
  SFX_Jingle_Friend          큰 −17         2.1 초  따뜻하게 올라가 높은 C 에 앉는다 (칼림바, 우쿨렐레, 오르골)
  SFX_Jingle_Festival        큰 −17         3.0 초  축제 1등. 실로폰 나팔 같은 오름과 손뼉·탬버린 박수
  SFX_Jingle_FestivalThanks  중간 −19       2.5 초  축제의 다른 등수. 내려와 C 6 화음에 포근히 앉는다 (슬프지 않게)
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
import music
from dsp import lowpass, modal, secs
from score import parse

BLOOM = (48, 55, 60, 64, 67, 69, 74)  # C3 G3 C4 E4 G4 A4 D5: C 6·9, 5음 밖이 없다


def _bpm(bpm):
    return 44100 * 60 / bpm


def sleep():
    """SFX_Jingle_Sleep. 주제의 첫 마디 (G C E D C D) 를 거꾸로 내려온다. 90 BPM 한 마디 + 울림 1.2 초.
    오르골이 부르고 패드가 C add9 를 깔고, 끝은 낮은 C 위의 C 로 닫힌다 (하품 목소리는 게임이 따로 낸다)."""
    s = music.Song("SFX_Jingle_Sleep", _bpm(90), 4, loop=False, tail=1.25)
    n = parse("E5q D5e C5e A4q. G4e")
    s.line(n, ins.music_box, 0.9, 0.05, shift=12, legato=1.0, ring=1.1)
    s.line(n, ins.kalimba, 0.3, -0.2, legato=1.0, ring=0.8, bright=0.5)
    for j, m in enumerate((48, 55, 62, 64)):  # C3 G3 D4 E4
        s.note(0, ins.warm_pad, m, 4.0, 0.32, -0.3 + 0.2 * j, attack=0.5, release=1.2)
    s.note(4, ins.music_box, 84, 1.0, 0.6, 0.05, ring=1.3)
    s.note(4, ins.kalimba, 60, 1.0, 0.5, -0.1, ring=1.2, bright=0.4)
    s.note(4, ins.soft_bass, 36, 1.5, 0.45, -0.05)
    return s.finish(-19, wet=0.24, room=0.6, integrated=False), s.notes


def _coin(rng, vel=1.0):
    """동전 한 닢이 쌓이는 짧은 짤랑. 음높이가 들리지 않게 15 ms 안에 사라지는 쇠 떨림 셋."""
    n = secs(0.06)
    f = rng.uniform(3000, 4200)
    x = modal(n, [(f, 0.012, 1.0), (f * 1.41, 0.009, 0.6), (f * 2.07, 0.006, 0.35)], rng, attack=0.0008)
    return vel * 0.3 * lowpass(x, 7000)


def summary():
    """SFX_Jingle_Summary. 동전이 한 닢씩 쌓이며 C D E G A C D E 로 오르고 (첼레스타 + 짧은 짤랑), 높은 G 와 C 6 화음에 앉는다.
    150 BPM 의 16분, 2.0 초."""
    s = music.Song("SFX_Jingle_Summary", _bpm(150), 3, loop=False, tail=0.8)
    up = parse("C5s D5s E5s G5s A5s C6s D6s E6s rh", bar=4)[:8]
    for k, (b, d, m) in enumerate(up):
        s.note(b, ins.celesta, m, 0.3, 0.5 + 0.04 * k, -0.2 + 0.05 * k, ring=0.35)
        s.put(b, _coin(s.rng, 0.6 + 0.05 * k), 1.0, 0.25)
    s.note(2.0, ins.celesta, 91, 1.0, 0.6, 0.1, ring=0.8)
    s.note(2.0, ins.kalimba, 84, 1.0, 0.5, -0.1, ring=0.8, bright=0.6)
    for j, m in enumerate((60, 64, 67, 69)):
        s.note(2.0 + 0.02 * j, ins.uke, m, 0.8, 0.26, 0.3)
    s.note(2.0, ins.soft_bass, 48, 0.8, 0.5, -0.05)
    for k in range(3):
        s.put(2.0 + 0.12 * k, _coin(s.rng, 0.7 - 0.15 * k), 1.0, 0.3 - 0.2 * k)
    return s.finish(-19, wet=0.14, room=0.35, integrated=False), s.notes


def friend():
    """SFX_Jingle_Friend. 펫과 친구가 됨, 이웃의 하트 단계 오름. E G A G 로 한 번 고개를 갸웃하고 높은 C 에 앉는다.
    132 BPM 세 박 + 울림, 2.1 초. 칼림바가 부르고 오르골이 한 옥타브 위, 끝 화음은 우쿨렐레와 낮은 C."""
    s = music.Song("SFX_Jingle_Friend", _bpm(132), 3, loop=False, tail=0.75)
    n = parse("E5e G5e A5e G5e C6h", bar=4)
    s.line(n, ins.kalimba, 0.95, -0.05, legato=1.0, ring=0.9, bright=1.1)
    s.line(n, ins.music_box, 0.3, 0.25, shift=12, legato=1.0, ring=0.6)
    for j, m in enumerate(BLOOM[2:]):
        s.note(2 + 0.025 * j, ins.uke, m, 1.0, 0.3, 0.3)
    s.note(2, ins.soft_bass, 48, 1.0, 0.6, -0.05)
    s.note(2.5, ins.celesta, 88, 1.0, 0.25, 0.3, ring=0.6)
    return s.finish(-17, wet=0.16, room=0.38, integrated=False), s.notes


def festival():
    """SFX_Jingle_Festival. 축제 1등. G C E G 로 뛰어올라 C E 를 두 번 외치고 C 6·9 화음 위에서 손뼉과 탬버린이 박수를 친다.
    140 BPM 네 박 + 울림, 3.0 초. 실로폰과 마림바가 축제 곡과 같은 짝이다."""
    s = music.Song("SFX_Jingle_Festival", _bpm(140), 4, loop=False, tail=1.3)
    n = parse("G4e C5e E5e G5e C6q E6q")
    s.line(n, ins.xylophone, 0.8, -0.1, mallet=0.8)
    s.line(n, ins.marimba, 0.55, 0.15, shift=-12, legato=1.0, mallet=0.7)
    for b in (0, 1, 2, 3):
        s.put(b, ins.clap(s.rng, 0.8 if b % 2 else 0.6), 0.35, -0.3)
        s.put(b + 0.5, ins.soft_tambourine(s.rng, 0.5), 0.16, 0.4)
    for j, m in enumerate(BLOOM[1:]):
        s.note(4 + 0.02 * j, ins.uke, m, 1.0, 0.3, 0.3)
    s.note(4, ins.soft_bass, 36, 1.5, 0.65, -0.05)
    s.note(4, ins.celesta, 84, 1.0, 0.5, -0.1, ring=0.9)
    for j, m in enumerate((88, 91, 96)):
        s.note(4.3 + 0.18 * j, ins.glock, m, 0.4, 0.16, 0.35, ring=0.4)
    rng = s.rng
    for k in range(16):  # 1 초쯤의 박수가 잦아든다
        b = 4 + rng.uniform(0, 2.2)
        s.put(b, ins.clap(rng, rng.uniform(0.3, 0.7) * float(np.exp(-(b - 4) / 1.4))), 0.32, rng.uniform(-0.6, 0.6))
    s.put(4, ins.soft_tambourine(rng, 0.9), 0.2, 0.4)
    return s.finish(-17, wet=0.14, room=0.35, integrated=False), s.notes


def festival_thanks():
    """SFX_Jingle_FestivalThanks. 축제의 다른 등수. A G E D 로 천천히 내려와 C 6 화음에 포근히 앉는다 (내려오지만 장조의 C 에 닿아 슬프지 않다).
    112 BPM 네 박 + 울림, 2.5 초. 칼림바와 일렉트릭 피아노, 끝에 우쿨렐레."""
    s = music.Song("SFX_Jingle_FestivalThanks", _bpm(112), 4, loop=False, tail=0.35)
    n = parse("A5e G5e E5e D5e E5q C5q")
    s.line(n, ins.kalimba, 0.95, -0.05, legato=1.0, ring=0.9)
    for j, m in enumerate((57, 60, 64)):  # A3 C4 E4 (F 는 5음 밖이라 F 화음 대신 A 단조 쪽)
        s.note(0, ins.epiano, m, 2.0, 0.2, -0.25 + 0.2 * j, bright=0.5)
    for j, m in enumerate((55, 60, 64, 69)):  # G3 C4 E4 A4: C 6
        s.note(3, ins.epiano, m, 1.4, 0.2, -0.25 + 0.15 * j, bright=0.5)
        s.note(3 + 0.03 * j, ins.uke, m + 12, 1.0, 0.22, 0.3)
    s.note(3, ins.soft_bass, 48, 1.4, 0.55, -0.05)
    return s.finish(-19, wet=0.18, room=0.42, integrated=False), s.notes
