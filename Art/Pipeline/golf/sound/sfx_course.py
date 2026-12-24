"""홀에서 나는 나머지 효과음: 세 코스의 바닥과 벽, 장치, 나머지 공 열하나, 고양이 발소리.

거실의 소리 (sfx.py) 와 같은 표에 넣는다. 크기의 기준도 같다: 톡 −20, 팡 −15, 튕김 −20, 구르기 −27 (가장 큰 0.2 초).
발소리는 1초에 여러 번 나므로 가장 작고 (−34) 네 벌씩이다.
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

from dsp import band, mix, path, secs, shaped_noise, smooth_curve, unit
from kit import BALLS, cup_ring, floor_asphalt, floor_box, floor_grass, floor_sand, puff
from layers import bubble, bubbles, carton, rustle, slap, soil, splash, trim_tail, whoosh, wood
from sfx import loop_length, mid, soft, sound, thump


def one(name, group, target, count=1):
    """한 번 나는 소리. 끝의 빈 표본을 잘라 용량을 줄인다."""
    def add(fn):
        return sound(name, group, target, count)(lambda r, i: trim_tail(fn(r, i), -52, 0.012))
    return add


# ---------------------------------------------------------------- 바닥 넷, 공 열하나

for _name, _fn, _seconds, _target in (("Grass", floor_grass, 2.8, -28), ("Sand", floor_sand, 2.0, -27), ("Asphalt", floor_asphalt, 2.6, -27), ("Box", floor_box, 1.6, -26)):
    sound(f"Roll_{_name}", f"Roll_{_name}", _target, loop=True)(lambda r, i, fn=_fn, d=_seconds: fn(r, np.full(loop_length(d), 4.0), loop=True))

BALL_SPEED = 3.4  # 공의 고리를 만든 빠르기 (u/s)
SOFT_BALLS = ("Yarn", "Mouse", "Snowball", "Moon")
for _name, _fn in BALLS.items():
    sound(f"Ball_{_name}", f"Ball_{_name}", -29 if _name in SOFT_BALLS else -27, loop=True)(
        lambda r, i, fn=_fn, d=4.0 if _name == "Moon" else 2.4: fn(r, np.full(loop_length(d), BALL_SPEED), loop=True))


# ---------------------------------------------------------------- 튕김

@one("Fence_Bounce", "Fence_Bounce", -20, 3)
def _(r, i):
    """하얀 나무 울타리. 얇은 널이 통 하고 옆 널까지 떤다. 걸레받이보다 가볍고 길다."""
    p = (1.0, 1.09, 0.93)[i]
    return mix(0.4, (0, 0.6, thump(0.1, 360 * p, 200 * p, 0.01, 0.024, 1.6)), (0, 0.9, wood(r, 540 * p, 0.3, 0.05)), (0.028, 0.28, wood(r, 610 * p, 0.25, 0.04)),
               (0.06, 0.14, wood(r, 575 * p, 0.25, 0.035)))


@one("Stone_Bounce", "Stone_Bounce", -22, 3)
def _(r, i):
    """돌담. 울림이 거의 없는 딱딱한 탁."""
    p = (1.0, 1.07, 0.94)[i]
    return mix(0.2, (0, 0.9, thump(0.07, 620 * p, 330 * p, 0.007, 0.013, 1.5)), (0, 0.6, soft(wood(r, 1240 * p, 0.12, 0.011), 5000)), (0, 0.3, soft(slap(r, 1, 0.003, 700, 3600, 0.006), 4000)))


@one("Hedge_Bounce", "Hedge_Bounce", -21, 3)
def _(r, i):
    """산울타리. 잎이 공을 받아 부스럭 하고 밀어낸다. 단단한 첫머리가 없다."""
    p = (1.0, 1.08, 0.92)[i]
    return mix(0.42, (0, 0.6, mid(thump(0.14, 300 * p, 170 * p, 0.02, 0.03, 2.0), 560, 1.6)), (0, 0.75, soft(rustle(r, 0.24, 260, 900, 3600), 3800)),
               (0.13, 0.3, soft(rustle(r, 0.24, 90, 900, 3200), 3400)))


@one("Brick_Bounce", "Brick_Bounce", -21, 3)
def _(r, i):
    """낮은 벽돌 한 줄 (마당과 골목). 놓기만 한 벽돌이라 톡 맞고 달그락 제자리에 앉는다."""
    p = (1.0, 1.08, 0.94)[i]
    return mix(0.3, (0, 0.8, thump(0.08, 520 * p, 280 * p, 0.009, 0.018, 1.6)), (0, 0.55, soft(wood(r, 930 * p, 0.14, 0.016), 4500)), (0.07, 0.24, soft(wood(r, 1080 * p, 0.1, 0.012), 4000)),
               (0.115, 0.12, soft(wood(r, 1010 * p, 0.1, 0.012), 4000)))


@one("Log_Bounce", "Log_Bounce", -20, 3)
def _(r, i):
    """눕힌 통나무 (골프장). 굵고 낮게 통."""
    p = (1.0, 1.08, 0.93)[i]
    return mix(0.34, (0, 0.9, mid(thump(0.18, 320 * p, 185 * p, 0.014, 0.042, 2.4), 560, 2.2)), (0, 0.85, wood(r, 390 * p, 0.28, 0.05, 0.6)))


# ---------------------------------------------------------------- 물과 모래

@one("Water_In", "Water_In", -20, 2)
def _(r, i):
    """퐁당. 물에 빠지는 것은 공뿐이다. 작고 둥글게, 첨벙이 아니라 퐁."""
    p = (1.0, 0.9)[i]
    return mix(0.9, (0, 0.35, soft(splash(r, 0.6, 0.5), 3800)), (0.015, 1.0, bubble(390 * p, 0.24, 0.055, 1.5)), (0.13, 0.4, bubble(620 * p, 0.14, 0.03, 0.9)),
               (0.2, 0.3, unit(bubbles(r, 0.55, 22, 600, 1500, (0.012, 0.03), shape=lambda s: 1 - s / 0.55))))


@one("Water_Back", "Water_Back", -23)
def _(r, i):
    """젖은 공이 친 자리로 통, 통 두 번 튀어 돌아온다. 자리는 그림과 같다: 0.225 초와 0.45 초."""
    parts = []
    for at, g, f in ((0.0, 0.6, 400), (0.225, 1.0, 440), (0.45, 0.7, 480)):
        parts += [(at, g, bubble(f, 0.12, 0.024, 0.7)), (at, 0.4 * g, thump(0.06, f * 0.9, f * 0.5, 0.01, 0.014, 1.5)), (at + 0.012, 0.12 * g, puff(r, 0.05, 900, 3200))]
    return mix(0.62, *parts)


@one("Sand_In", "Sand_In", -22, 2)
def _(r, i):
    """모래에 폭 들어선다. 알갱이가 옆으로 밀려나 흘러내린다."""
    p = (1.0, 0.92)[i]
    return mix(0.45, (0, 0.8, mid(thump(0.14, 280 * p, 160 * p, 0.02, 0.028, 2.4), 560, 2.2)), (0, 0.65, soft(rustle(r, 0.4, 420, 1100, 4200), 4200)))


@one("Sand_Dig", "Sand_Dig", -24, 2)
def _(r, i):
    """앞발로 모래를 판다. 삭, 삭, 삭, 삭. 그림의 파는 시간 0.8 초 안에 끝난다."""
    gaps = ((0, 0.17, 0.33, 0.52), (0, 0.16, 0.35, 0.5))[i]
    parts = []
    for k, at in enumerate(gaps):
        n = secs(0.13)
        x = shaped_noise(n, r, band(path((0, 1300), (0.05, 2500), (0.13, 1500)), 0.6)) * smooth_curve(n, (0, 0), (0.035, 1), (0.13, 0))
        parts += [(at, (0.8, 1.0, 0.85, 0.6)[k], unit(x)), (at, 0.25, soil(r, 0.5, 2))]
    return soft(mix(0.75, *parts), 4000)


# ---------------------------------------------------------------- 상자, 캣닢, 볕

@one("Box_In", "Box_In", -20, 2)
def _(r, i):
    """공이 상자로. 골판지에 툭 들어가 안쪽 벽을 한 번 더 친다."""
    p = (1.0, 1.08)[i]
    return mix(0.4, (0, 0.9, carton(r, 0.2, 280 * p, 0.045)), (0, 0.4, mid(thump(0.14, 260 * p, 150 * p, 0.018, 0.035, 2.2), 520, 1.5)), (0.105, 0.42, carton(r, 0.16, 350 * p, 0.03)))


@one("Box_Out", "Box_Out", -20, 2)
def _(r, i):
    """다른 상자에서 퐁. 높이가 올라가 들어갈 때와 갈린다."""
    p = (1.0, 1.08)[i]
    return mix(0.34, (0, 0.55, carton(r, 0.16, 390 * p, 0.03)), (0.01, 0.8, bubble(340 * p, 0.2, 0.045, 1.6)))


@one("Box_Cat", "Box_Cat", -24, 2)
def _(r, i):
    """고양이가 상자에 들고 난다. 판지가 부스럭 들썩인다."""
    p = (1.0, 0.92)[i]
    return mix(0.5, (0, 0.45, soft(rustle(r, 0.34, 200, 500, 2600), 2800)), (0.05, 0.7, carton(r, 0.18, 250 * p, 0.04)), (0.2, 0.5, carton(r, 0.16, 310 * p, 0.035)), (0.29, 0.25, carton(r, 0.14, 280 * p, 0.03)))


@one("Catnip_Step", "Catnip_Step", -23, 2)
def _(r, i):
    """캣닢을 밟는다. 잎이 바사삭, 그 위로 기분이 화르르 올라간다 (음이 없는 바람)."""
    p = (1.0, 1.08)[i]
    return mix(0.55, (0, 0.85, soft(rustle(r, 0.3, 240, 1000, 4000), 4200)), (0.06, 0.45, whoosh(r, 0.42, ((0, 500 * p), (0.42, 2400 * p)), 0.45, 1.6)))


@one("Sun_Flop", "Sun_Flop", -24, 2)
def _(r, i):
    """볕에 풀썩. 몸이 눕고 털이 한 번 내려앉는다. 다음에 하품(목소리)이 온다."""
    p = (1.0, 0.93)[i]
    n = secs(0.34)
    air = shaped_noise(n, r, band(path((0, 1000 * p), (0.34, 450 * p)), 0.6)) * smooth_curve(n, (0, 0), (0.05, 1), (0.34, 0))
    return mix(0.5, (0, 0.8, soft(mid(thump(0.22, 260 * p, 145 * p, 0.03, 0.042, 2.8), 540, 3.2), 1500)), (0.03, 0.55, unit(air)), (0.13, 0.35, soft(mid(thump(0.14, 210 * p, 130 * p, 0.03, 0.03, 2.4), 480, 2.2), 1300)))


@one("Sun_Stretch", "Sun_Stretch", -27)
def _(r, i):
    """기지개. 털과 바닥이 스으윽 늘어났다가 발끝에서 토독."""
    n = secs(0.55)
    pull = shaped_noise(n, r, band(path((0, 600), (0.4, 1500), (0.55, 1100)), 0.5)) * smooth_curve(n, (0, 0), (0.3, 1), (0.55, 0))
    return mix(0.75, (0, 0.8, unit(pull)), (0.5, 0.3, soft(wood(r, 620, 0.08, 0.01), 2600)), (0.565, 0.22, soft(wood(r, 690, 0.08, 0.01), 2600)))


# ---------------------------------------------------------------- 나비와 까미

@one("Nabi_Bat", "Nabi_Bat", -19, 2)
def _(r, i):
    """나비의 손질. 탁, 하고 휙: 빠르고 가볍다. 팡보다 높고 짧다. 알림이 닿는 순간에 오므로 첫머리가 곧 닿는 소리다."""
    p = (1.0, 1.07)[i]
    return mix(0.3, (0, 0.95, mid(thump(0.14, 640 * p, 300 * p, 0.012, 0.028, 2.0), 900, 1.2)), (0, 0.45, soft(slap(r, 1, 0.004, 700, 4200, 0.01), 4500)),
               (0.015, 0.3, whoosh(r, 0.13, ((0, 1900 * p), (0.13, 900 * p)), 0.6, 1.4)))


@one("Kkami_Push", "Kkami_Push", -21, 2)
def _(r, i):
    """까미가 민다. 서두르지 않는다: 톡 대고 스으윽 끝까지 민다."""
    p = (1.0, 0.94)[i]
    n = secs(0.34)
    slide = shaped_noise(n, r, band(path((0, 700 * p), (0.12, 1100 * p), (0.34, 520 * p)), 0.55)) * smooth_curve(n, (0, 0), (0.08, 1), (0.34, 0))
    return mix(0.42, (0, 0.45, mid(thump(0.12, 330 * p, 200 * p, 0.015, 0.02, 1.8))), (0.015, 0.95, unit(slide)))


# ---------------------------------------------------------------- 컵: 공의 재질 셋 (방울공과 달은 거실의 Cup_In)

def _cup(knock, gaps, ring):
    """바닥을 한 번 치고 벽을 오간다. 어느 공이든 컵의 쇳소리는 남는다: 들어갔다는 신호이기 때문이다."""
    def make(r, i):
        p = (1.0, 1.04)[i]
        parts, at, gain = [(0, 0.55, cup_ring(r, 1.0, p, ring)), (0, 0.8, knock(r, p))], 0.0, 0.6
        for k, gap in enumerate(gaps):
            at += gap * (1.0, 1.08)[i]
            parts += [(at, 0.45 * gain, cup_ring(r, 1.0, p * (1.12 if k % 2 == 0 else 1.0), ring * 0.55)), (at, 0.75 * gain, knock(r, p * 1.06))]
            gain *= 0.68
        return mix(1.0, *parts)
    return make


one("Cup_Soft", "Cup", -19, 2)(_cup(lambda r, p: soft(mid(thump(0.14, 340 * p, 190 * p, 0.016, 0.03, 2.2)), 1800), (0.12,), 0.9))
one("Cup_Hard", "Cup", -17, 2)(_cup(lambda r, p: soft(wood(r, 820 * p, 0.12, 0.016), 5000), (0.12, 0.09, 0.066, 0.048, 0.036), 1.1))
one("Cup_Tin", "Cup", -18, 2)(_cup(lambda r, p: soft(unit(cup_ring(r, 1.0, 1.9 * p, 0.12)), 6000), (0.1, 0.075, 0.055, 0.042, 0.032, 0.025), 1.0))


# ---------------------------------------------------------------- 발소리. 발바닥 젤리라 바닥이 달라도 첫머리는 늘 말랑하다

PADS = (1.0, 1.09, 0.94, 1.04)  # 네 발


def pad(x, rise=0.011):
    """첫머리를 눕힌다. 1초에 일곱 번 나는 소리가 똑딱거리면 금세 거슬린다."""
    k = secs(rise)
    x[:k] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(k) / k)
    return x


@one("Step_Wood", "Step_Wood", -34, 4)
def _(r, i):
    p = PADS[i] * r.uniform(0.98, 1.02)
    tau, bend, brush = ((0.019, 0.014, 0.5), (0.015, 0.009, 0.75), (0.022, 0.02, 0.4), (0.016, 0.017, 0.9))[i]  # 앞발과 뒷발은 누르는 길이가 다르다
    return pad(soft(mix(0.09, (0, 1.0, mid(thump(0.08, 420 * p, 270 * p, bend, tau, 1.5), 640, 1.2)), (0.004, 0.4 * brush, unit(puff(r, 0.04, 500, 1900)))), 2000))


@one("Step_Grass", "Step_Grass", -35, 4)
def _(r, i):
    p = PADS[i]
    return pad(soft(mix(0.12, (0, 0.4, thump(0.07, 340 * p, 230 * p, 0.014, 0.018, 1.4)), (0, 1.0, unit(puff(r, 0.06 * p, 600, 2300))), (0.03, 0.4, unit(puff(r, 0.05, 900, 2600)))), 2600))


@one("Step_Sand", "Step_Sand", -35, 4)
def _(r, i):
    p = PADS[i]
    return pad(soft(mix(0.13, (0, 0.5, thump(0.08, 300 * p, 200 * p, 0.016, 0.02, 1.6)), (0, 0.9, unit(puff(r, 0.085 * p, 900, 3000)))), 2900))


@one("Step_Stone", "Step_Stone", -34, 4)
def _(r, i):
    p = PADS[i] * r.uniform(0.98, 1.02)
    return pad(soft(mix(0.08, (0, 1.0, thump(0.07, 560 * p, 380 * p, 0.012, 0.015, 1.4)), (0, 0.3, unit(puff(r, 0.025, 700, 2200)))), 2400))
