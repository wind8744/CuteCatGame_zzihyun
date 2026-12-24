"""홀 밖의 효과음: 규칙서의 책장, 새 소식 셋, 오늘의 홀, 집사의 손, 이야기 그림 넷, 코스의 마무리.

높이가 있는 것은 sfx.py 와 같은 사장조 5음이다. 도장(칼림바의 시·레)과 헷갈리지 않게 소식 셋은 악기를 달리한다:
새 공은 첼레스타, 새 부칙은 마림바, 오늘의 홀은 오르골.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import instruments as ins
from dsp import SR, TAU, band, lowpass, mix, path, secs, shaped_noise, smooth_curve, times, unit
from kit import ball_bell, bell_ring, cup_ring, floor_asphalt, floor_grass, floor_wood, puff
from layers import bubble, carton, flutter, pop, rustle, whoosh, wood
from sfx import NOTES, mid, soft, thump, tuned
from sfx_course import one


# ---------------------------------------------------------------- 책장

@one("Page_Turn", "Page_Turn", -29, 4)
def _(r, i):
    """책장 한 장. 스윽 들려 사락 넘어가고 폭 앉는다. 종이의 날카로운 윗소리는 깎는다."""
    d, top, land = ((0.2, 2300, 0.17), (0.23, 2050, 0.2), (0.18, 2500, 0.155), (0.215, 2200, 0.185))[i]
    n = secs(d)
    lift = shaped_noise(n, r, band(path((0, 1000), (d * 0.6, top), (d, 1300)), 0.6)) * smooth_curve(n, (0, 0), (d * 0.35, 0.55), (d * 0.68, 1), (d, 0))
    return soft(mix(0.32, (0, 0.8, unit(lift)), (d * 0.3, 0.22, flutter(r, d * 0.6, 60, 34, 700, 2800)), (land, 0.34, unit(puff(r, 0.075, 300, 1500))),
                    (land, 0.16, thump(0.08, 300, 200, 0.012, 0.018, 1.6))), 3400)


# ---------------------------------------------------------------- 새 소식

BALL, RULE, DAILY = tuned("News_Ball", 74, 79, 83), tuned("News_Rule", 67, 74), tuned("News_Daily", 81, 86, 83, 86)


@one("News_Ball", "News_Ball", -20)
def _(r, i):
    """새 공을 얻었다. 뽁 튀어나와 통통 튀는 사이로 첼레스타 셋 (레 솔 시)."""
    hop = [(at, g, bubble(f, 0.1, 0.022, 0.9)) for at, g, f in ((0.02, 0.5, 430), (0.2, 0.3, 500), (0.33, 0.18, 550))]
    return mix(1.25, (0, 0.35, pop(r, 380, 820, 0.07, 0.02)), *hop, *[(0.05 + 0.12 * k, 0.85, ins.celesta(m, 0.4, r, ring=0.5)) for k, m in enumerate(BALL)],
               (0.41, 0.25, ins.kalimba(BALL[-1] - 12, 0.4, r, ring=0.35)))


@one("News_Rule", "News_Rule", -21)
def _(r, i):
    """새 부칙. 엄숙하게: 종이를 펴고 작은 나무망치를 똑, 똑. 마림바가 솔, 레로 거든다."""
    return mix(1.35, (0, 0.28, soft(rustle(r, 0.16, 210, 800, 3000), 3200)), *[(0.1 + 0.17 * k, 0.5, soft(wood(r, (560, 610)[k], 0.12, 0.018), 3000)) for k in range(2)],
               *[(0.1 + 0.17 * k, 0.9, ins.marimba(m, 0.4, r, 0.5)) for k, m in enumerate(RULE)])


@one("News_Daily", "News_Daily", -21)
def _(r, i):
    """오늘의 홀이 열렸다. 달력을 한 장 뜯고 오르골이 네 음 (라 레 시 레). 내일도 한다는 뜻으로 끝을 닫지 않는다."""
    n = secs(0.16)
    tear = shaped_noise(n, r, band(path((0, 1500), (0.16, 2700)), 0.5)) * smooth_curve(n, (0, 0), (0.11, 1), (0.16, 0))
    return mix(1.35, (0, 0.24, soft(unit(tear), 3600)), *[(0.12 + 0.13 * k, (0.8, 0.9, 0.7, 0.85)[k], ins.music_box(m, 0.4, r, ring=0.55)) for k, m in enumerate(DAILY)])


PAW = tuned("Daily_Paw", 74)


@one("Daily_Paw", "Daily_Paw", -22, 2)
def _(r, i):
    """달력에 찍히는 발자국. 고무도장이 아니라 앞발이다: 큰 젤리가 폭, 발가락이 도독 닿고 종이가 살짝 붙었다 떨어진다. 음 하나는 오르골 (레)."""
    p = (1.0, 0.95)[i]
    toes = [(at, g, soft(thump(0.06, f * p, f * 0.7 * p, 0.01, 0.012, 1.5), 2200)) for at, g, f in ((0.045, 0.4, 560), (0.07, 0.3, 610))]
    return mix(0.6, (0, 0.6, soft(mid(thump(0.12, 380 * p, 250 * p, 0.018, 0.024, 1.9), 700, 1.8), 2000)), (0, 0.35, unit(puff(r, 0.06, 500, 2200))), *toes,
               (0.15, 0.16, soft(rustle(r, 0.06, 160, 800, 2600), 2800)), (0.05, 0.7, ins.music_box(PAW[0], 0.25, r, ring=0.3)))


NOTES["SFX_Daily_Paw_01"] = NOTES["SFX_Daily_Paw_02"] = NOTES.pop("SFX_Daily_Paw")


# ---------------------------------------------------------------- 집사의 손

@one("Hand_Pick", "Hand_Pick", -23)
def _(r, i):
    """손이 컵에서 공을 집는다. 손끝이 쇠에 톡 닿고, 공이 컵 벽을 긁으며 올라온다."""
    n = secs(0.3)
    scrape = shaped_noise(n, r, band(path((0, 900), (0.3, 1700)), 0.45)) * smooth_curve(n, (0, 0), (0.12, 1), (0.3, 0))
    return mix(0.85, (0, 0.35, soft(thump(0.07, 320, 210, 0.01, 0.014, 1.6), 1800)), (0.01, 0.22, soft(cup_ring(r, 1.0, 0.94, 0.3), 3500)), (0.12, 0.28, soft(unit(scrape), 2600)),
               (0.35, 0.42, soft(cup_ring(r, 1.0, 1.0, 0.55), 4200)), (0.37, 0.3, bubble(430, 0.12, 0.028, 0.8)))


@one("Hand_Roll", "Hand_Roll", -25, 2)
def _(r, i):
    """손이 공을 굴려 준다. 손바닥이 스윽 밀고 놓는다. 구르는 소리는 공의 고리가 잇는다."""
    p = (1.0, 0.93)[i]
    n = secs(0.26)
    push = shaped_noise(n, r, band(path((0, 420 * p), (0.2, 1000 * p), (0.26, 800 * p)), 0.55)) * smooth_curve(n, (0, 0), (0.15, 1), (0.26, 0))
    return mix(0.34, (0, 0.8, unit(push)), (0.13, 0.5, soft(mid(thump(0.12, 300 * p, 190 * p, 0.016, 0.022, 1.8)), 1700)))


@one("Hand_Catch", "Hand_Catch", -23, 3)
def _(r, i):
    """손바닥이 공을 받는다. 착. 고양이의 잡기(폭, 폭)와 달리 한 번이고, 살갗이라 넓고 밝다. 손가락이 뒤따라 감싼다."""
    p = (1.0, 1.07, 0.94)[i]
    return soft(mix(0.24, (0, 0.55, mid(thump(0.12, 430 * p, 290 * p, 0.012, 0.02, 1.8), 800, 1.6)), (0, 0.95, unit(puff(r, 0.06, 700, 2800))), (0.035, 0.5, unit(puff(r, 0.13, 500, 1900)))), 3000)


# ---------------------------------------------------------------- 이야기 그림 넷. 그림마다 6초 안에 넘어가므로 3초를 넘지 않고, 뒤에 곡(BGM_Story_*)이 깔린다

def rolling(r, dur, start, end, floor, fade_in=0.02, away=True):
    """방울 공이 바닥을 굴러간다. away 면 멀어지며 작아지고 어두워진다."""
    n = secs(dur)
    speed = np.linspace(start, end, n)
    x = 0.8 * unit(ball_bell(r, speed)) + 0.45 * unit(floor(r, speed))
    e = smooth_curve(n, (0, 0), (fade_in, 1), (dur * 0.55, 0.6 if away else 0.85), (dur, 0))
    far = lowpass(x, 2200)
    w = np.linspace(0, 1, n) if away else np.zeros(n)
    return unit((x * (1 - w) + far * w) * e)


def bird(r, notes, vel=1.0):
    """작은 새. (초, 시작 Hz, 끝 Hz, 길이) 마다 짧은 미끄럼 하나."""
    out = np.zeros(secs(max(a + d for a, _, _, d in notes) + 0.02))
    for at, f0, f1, d in notes:
        n = secs(d)
        t = times(n)
        f = np.exp(np.interp(t, (0, d), np.log((f0, f1)))) * (1 + 0.012 * np.sin(TAU * 34 * t))
        out[secs(at):secs(at) + n] += np.sin(TAU * np.cumsum(f) / SR) * np.sin(np.pi * t / d) ** 1.5
    return vel * out


def cricket(r, dur, f=3650):
    """풀벌레. 찌르르 세 번씩, 멀리서."""
    out = np.zeros(secs(dur))
    at = 0.05
    while at < dur - 0.2:
        for k in range(4):
            n = secs(0.022)
            i = secs(at + 0.034 * k)
            out[i:i + n] += np.sin(TAU * f * times(n)) * np.hanning(n) * (0.7, 1, 0.9, 0.6)[k]
        at += r.uniform(0.38, 0.5)
    return out


@one("Story_Start", "Story", -24)
def _(r, i):
    """처음, 현관. 문이 달칵, 가방 속의 채들이 달그락, 공이 떨어져 톡 톡 토독, 짤랑짤랑 굴러온다."""
    clubs = [(0.42 + at, g, soft(wood(r, f, 0.12, 0.018), 4200)) for at, g, f in ((0, 0.4, 720), (0.09, 0.28, 860), (0.17, 0.33, 660))]
    drops = []
    for at, g in ((0.95, 1.0), (1.2, 0.6), (1.36, 0.36), (1.45, 0.2)):
        drops += [(at, 0.6 * g, mid(thump(0.1, 400, 220, 0.012, 0.022, 1.8))), (at, 0.45 * g, bell_ring(r, 1.0))]
    latch = [(0.0, 0.4, soft(wood(r, 980, 0.08, 0.01), 3800)), (0.075, 0.55, soft(wood(r, 520, 0.14, 0.024), 3200))]
    return mix(3.0, *latch, (0.36, 0.2, soft(rustle(r, 0.3, 130, 500, 2200), 2400)), *clubs, *drops, (1.5, 0.55, rolling(r, 1.4, 3.6, 1.2, floor_wood, 0.08, False)))


@one("Story_AfterLiving", "Story", -24)
def _(r, i):
    """거실 뒤, 고양이 문. 공이 문을 밀고 나가 덜컹, 덜컹, 덜컥 흔들리다 멎는다. 짤랑거림은 풀밭으로 멀어지고 새가 운다."""
    flap = []
    for k, (at, g) in enumerate(((0.0, 1.0), (0.34, 0.55), (0.63, 0.34), (0.87, 0.2), (1.06, 0.1))):
        flap += [(at, 0.5 * g, carton(r, 0.16, (330, 370)[k % 2], 0.03)), (at, 0.3 * g, soft(wood(r, (740, 810)[k % 2], 0.1, 0.014), 3600)), (at + 0.02, 0.1 * g, whoosh(r, 0.24, ((0, 700), (0.24, 420)), 0.6))]
    return mix(3.0, *flap, (0.06, 0.6, rolling(r, 1.9, 5.0, 2.0, floor_grass, 0.05)),
               (1.75, 0.13, bird(r, ((0, 2700, 3300, 0.09), (0.14, 3200, 2700, 0.1), (0.42, 2800, 3400, 0.08), (0.54, 3300, 2800, 0.12)))))


@one("Story_AfterBackyard", "Story", -25)
def _(r, i):
    """마당 뒤, 저녁 골목. 널 하나가 털썩 눕고, 공은 틈으로 나가 아스팔트를 굴러간다. 풀벌레."""
    return mix(3.0, (0, 0.6, wood(r, 380, 0.3, 0.05)), (0, 0.4, mid(thump(0.16, 260, 150, 0.018, 0.035, 2.2))), (0.15, 0.3, wood(r, 430, 0.24, 0.035)), (0.25, 0.14, wood(r, 410, 0.2, 0.03)),
               (0.3, 0.6, rolling(r, 2.1, 4.2, 1.8, floor_asphalt, 0.1)), (0.5, 0.1, cricket(r, 2.4)))


@one("Story_AfterAlley", "Story", -26)
def _(r, i):
    """골목 뒤, 새벽 골프장 앞. 언덕을 넘는 바람에 깃털들이 사르르 떨고, 공이 풀밭으로 굴러들다 느려져 선다."""
    n = secs(2.9)
    wind = shaped_noise(n, r, band(path((0, 420), (1.2, 900), (2.0, 640), (2.9, 420)), 0.6)) * smooth_curve(n, (0, 0), (1.1, 1), (1.9, 0.6), (2.9, 0))
    feathers = [(at, g, soft(flutter(r, 0.5, 26, 14, 900, 3000), 3000)) for at, g in ((0.7, 0.2), (1.15, 0.26), (1.7, 0.14))]
    return mix(3.0, (0, 0.5, unit(wind)), *feathers, (0.15, 0.55, rolling(r, 2.0, 2.6, 0.7, floor_grass, 0.2, False)))


# ---------------------------------------------------------------- 코스의 마무리

COURSE = ((0.0, 74, 0.7), (0.17, 76, 0.7), (0.34, 79, 0.85), (0.68, 76, 0.65), (0.85, 74, 0.7), (1.02, 81, 0.8), (1.36, 79, 0.95))
COURSE_END = (55, 62, 67, 71, 74, 79)
tuned("Jingle_Course", *[m for _, m, _ in COURSE], *COURSE_END)


@one("Jingle_Course", "Jingle_Course", -18)
def _(r, i):
    """한 코스를 마쳤다. 한 번에 넣은 마무리(장난감 피아노)보다 느긋하고 넓다: 멜로디언이 부르고 우쿨렐레가 화음을 연다."""
    parts = [(at, 0.8 * g, ins.melodica(m, 0.9 if m == 79 and at > 1 else 0.15 if at < 0.3 else 0.27, r)) for at, m, g in COURSE]
    parts += [(at, 0.4 * g, ins.toy_piano(m, 0.3, r)) for at, m, g in COURSE]
    parts += [(1.36 + 0.028 * k, 0.5, ins.uke(m, 1.2, r)) for k, m in enumerate(COURSE_END)]
    parts += [(0.0, 0.55, ins.soft_bass(43, 0.6, r)), (0.68, 0.5, ins.soft_bass(50, 0.6, r)), (1.36, 0.7, ins.soft_bass(43, 1.0, r)), (1.7, 0.3, ins.celesta(91, 0.4, r, ring=0.6))]
    return mix(2.7, *parts)
