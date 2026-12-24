"""마을의 환경음 열둘 (M10e §2.4). 모두 고리 (30–45 초) 이고 이음매가 없다: 잡음은 고리 거르개 (shaped_noise loop) 로,
사건 (새, 벌레, 물방울) 은 끝을 넘으면 처음으로 감아 놓고, 울림도 고리로 건다. 크기는 파일 전체 −28 LUFS.
바탕은 스테레오, 물은 모노다. 시계 소리는 없다 (§2.4).

  BGM_Amb_DaySpring    참새 짹짹, 박새 쓰-쮸, 먼 휘파람새, 개개비 같은 지저귐, 산들바람
  BGM_Amb_DaySummer    먼 매미 (낮게 부풀었다 가라앉는다), 멧비둘기, 드문 참새, 따뜻한 바람
  BGM_Amb_DayAutumn    바람이 불어올 때 낙엽이 사락거린다, 드문 새
  BGM_Amb_DayWinter    고요한 낮은 바람, 먼 박새 몇 번
  BGM_Amb_NightWarm    귀뚜라미 여럿, 먼 방울벌레 같은 떨림, 드문 개구리
  BGM_Amb_NightWinter  부드러운 낮은 바람
  BGM_Amb_Rain         빗소리, 처마 물방울
  BGM_Amb_Snow         먹먹한 바람 (눈이 소리를 먹는다)
  BGM_Amb_Home         방의 고요와 벽 너머의 먹먹한 바깥 (새, 바람)
  BGM_Amb_HomeRain     지붕의 빗소리, 홈통의 졸졸, 창가 물방울
  BGM_Amb_Festival     고양이들의 웅성거림 (공통 성대 catvoice 로 낸 짧은 수다 여럿), 가끔 가까운 야옹·브릅
  BGM_Amb_Water        졸졸 흐르는 물 (모노, 물가까지의 거리로 게임이 크기를 정한다)

새는 실제 새를 흉내 낸 높이 미끄럼 (사인과 작은 둘째 배음) 이다. 8.5 kHz 위는 깎는다 (작은 스피커와 Vorbis 의 지글거림).
"""
import _path  # noqa: F401  (공통 파이프라인 Art/Pipeline/sound)

import numpy as np

import catvoice
import voices
from dsp import SR, TAU, band, highpass, lowpass, master, rng_for, secs, shaped_noise, times

HOP = 512   # 고리 길이는 shaped_noise 의 틀 (512) 의 배수다
TARGET = -28
TOP = 8500  # 이 위를 깎는다


def length(seconds):
    return int(round(seconds * SR / HOP)) * HOP


def periodic(rng, dur, count, lo=0.0, hi=1.0):
    """dur 초를 한 바퀴로 도는 부드러운 무작위 곡선 (count 개의 점을 코사인으로 잇고 끝이 처음으로 이어진다). 시간 → 값."""
    pts = rng.uniform(lo, hi, count)

    def f(t):
        x = (np.asarray(t, dtype=float) % dur) * count / dur
        i = np.floor(x).astype(int)
        fr = x - i
        a, b = pts[i % count], pts[(i + 1) % count]
        return a + (b - a) * (0.5 - 0.5 * np.cos(np.pi * fr))
    return f


def cyc(f, dur):
    """고리 한 바퀴에 꼭 맞는 떨림수 (한 바퀴에 온 주기가 들어가 이음매에서 위상이 이어진다)."""
    return max(1, round(f * dur)) / dur


def wrap_add(x, i, y):
    """x 의 i 째 표본부터 y 를 더하고 끝을 넘는 것은 처음으로 감는다."""
    idx = (i + np.arange(len(y))) % len(x)
    np.add.at(x, idx, y)


def envelope(n, attack, release=None, power=1.0):
    """짧은 소리의 모양: attack 초 동안 오르고 나머지 동안 내려간다."""
    t = times(n)
    d = n / SR
    up = np.clip(t / max(attack, 1e-4), 0, 1)
    down = np.clip((d - t) / max(release or (d - attack), 1e-4), 0, 1)
    return (np.sin(0.5 * np.pi * np.minimum(up, down))) ** power


def glide(dur, points, h2=0.06, h3=0.0, vib=0.0, vib_hz=30.0, attack=0.25, power=1.0):
    """높이가 points [(0–1 의 때, Hz)] 를 따라 미끄러지는 맑은 소리 (새의 울대). 크기는 attack 몫 동안 오르고 내려간다."""
    n = max(secs(dur), 16)
    t = times(n)
    f = np.exp(np.interp(t, [p[0] * dur for p in points], [np.log(p[1]) for p in points]))
    if vib:
        f = f * (1 + vib * np.sin(TAU * vib_hz * t))
    ph = TAU * np.cumsum(f) / SR
    x = np.sin(ph) + h2 * np.sin(2 * ph) + h3 * np.sin(3 * ph)
    return x * envelope(n, dur * attack, power=power)


class Bed:
    """고리 한 바퀴의 판. put 은 끝을 넘으면 처음으로 감는다."""

    def __init__(self, name, seconds, stereo=True):
        self.name, self.n, self.stereo = name, length(seconds), stereo
        self.dur = self.n / SR
        self.rng = rng_for(name)
        self.buf = np.zeros((2, self.n)) if stereo else np.zeros(self.n)

    def put(self, at, x, gain=1.0, pan=0.0):
        x = np.asarray(x)
        if self.stereo:
            if x.ndim == 1:
                a = (np.clip(pan, -1, 1) + 1) * np.pi / 4
                x = np.stack([np.cos(a) * x, np.sin(a) * x]) * np.sqrt(2)
        elif x.ndim == 2:
            x = x.mean(axis=0)
        x = x * gain
        i = secs(at) % self.n
        m = x.shape[-1]
        while m > 0:
            k = min(m, self.n - i)
            self.buf[..., i:i + k] += x[..., x.shape[-1] - m:x.shape[-1] - m + k]
            m -= k
            i = 0

    def times(self, rate, lo=0.0, hi=None):
        """한 바퀴 동안 평균 rate 번 (초당) 일어나는 때들."""
        hi = self.dur if hi is None else hi
        return np.sort(self.rng.uniform(lo, hi, self.rng.poisson(rate * (hi - lo))))

    def finish(self, wet=0.12, room=0.5, lp=TOP, hp=60):
        """고리 울림을 걸고, 밑바닥과 윗쪽을 깎고, −28 LUFS 로 맞춘다."""
        out = self.buf
        if wet:
            n = secs(room * 3)
            r = rng_for(self.name + "/room")
            chans = []
            for c in range(out.shape[0] if self.stereo else 1):
                src = out[c] if self.stereo else out
                ir = lowpass(highpass(r.standard_normal(n), 200), 4000) * np.exp(-times(n) / (room / 2.2))
                ir = np.concatenate([np.zeros(secs(0.015 + 0.004 * c)), ir])
                ir /= np.sqrt(np.sum(ir ** 2))
                spec = np.fft.rfft(src) * np.fft.rfft(np.concatenate([ir, np.zeros(self.n - len(ir))]))
                chans.append(src + wet * np.fft.irfft(spec, self.n))
            out = np.stack(chans) if self.stereo else chans[0]
        if self.stereo:
            out = np.stack([lowpass(highpass(c, hp, loop=True), lp, order=4, loop=True) for c in out])
        else:
            out = lowpass(highpass(out, hp, loop=True), lp, order=4, loop=True)
        return master(out, TARGET, loop=True, integrated=True, fast_peak=True)


# ---------------------------------------------------------------- 바람과 잎

def wind(bed, gain, lo, hi, width=1.0, gusts=6, floor=0.3, shape=1.6, offset=0.0):
    """바람: 대역 잡음의 가운데가 바람의 세기를 따라 오르내린다 (세게 불면 높아진다). 돌려주는 것: 세기 곡선 (시간 → 0–1)."""
    g = periodic(bed.rng, bed.dur, gusts, floor, 1.0)
    for c in range(2 if bed.stereo else 1):
        lag = 0.6 * c + offset

        def center(tc, lag=lag):
            return lo * (hi / lo) ** g(tc + lag)
        x = shaped_noise(bed.n, bed.rng, band(center, width), HOP, loop=True) * g(times(bed.n) + lag) ** shape
        if bed.stereo:
            bed.buf[c] += gain * x
        else:
            bed.buf += gain * x
    return g


def leaves(bed, gain, rate, strength, lo=1500, hi=5500):
    """낙엽과 마른 풀의 사락: 짧은 잡음 알갱이가 바람이 셀 때 몰린다."""
    for at in bed.times(rate):
        s = float(strength(at)) ** 3
        if bed.rng.uniform() > s:
            continue
        k = secs(bed.rng.uniform(0.003, 0.014))
        x = bed.rng.standard_normal(k) * np.hanning(k)
        bed.put(at, x, gain * bed.rng.uniform(0.2, 1.0), bed.rng.uniform(-0.8, 0.8))
    # 알갱이에 색을 입힌다: 사락은 1.5–5.5 kHz 에 있다
    bed.buf = np.stack([lowpass(highpass(c, lo, loop=True), hi, loop=True) for c in bed.buf]) if bed.stereo else bed.buf


# ---------------------------------------------------------------- 새

def sparrow(rng):
    """참새: 짧게 내려오는 짹 두세 번에서 다섯 번."""
    out, at = [], 0.0
    base = rng.uniform(0.9, 1.1)
    for _ in range(int(rng.integers(2, 6))):
        d = rng.uniform(0.04, 0.07)
        f0, f1 = 4800 * base * rng.uniform(0.95, 1.05), 3100 * base * rng.uniform(0.9, 1.1)
        out.append((at, glide(d, ((0, f0), (0.6, f1), (1, f1 * 1.08)), h2=0.1, attack=0.15)))
        at += d + rng.uniform(0.07, 0.16)
    return out


def tit(rng):
    """박새: 쓰-쮸 쓰-쮸 (높은 음과 낮은 음을 두세 번)."""
    out, at = [], 0.0
    base = rng.uniform(0.92, 1.08)
    for _ in range(int(rng.integers(2, 5))):
        out.append((at, glide(0.075, ((0, 5900 * base), (1, 5500 * base)), h2=0.03, attack=0.3)))
        out.append((at + 0.1, glide(0.09, ((0, 3900 * base), (1, 3500 * base)), h2=0.05, attack=0.2)))
        at += 0.26 + rng.uniform(-0.02, 0.03)
    return out


def warbler(rng):
    """지저귐: 빠르게 굴리는 음 여럿 (초당 열다섯쯤) 이 조금씩 오르고, 끝에 둘."""
    out, at = [], 0.0
    base = rng.uniform(0.9, 1.1)
    count = int(rng.integers(10, 20))
    for k in range(count):
        d = rng.uniform(0.03, 0.045)
        f = 3200 * base * (1 + 0.15 * k / count) * rng.uniform(0.96, 1.04)
        out.append((at, glide(d, ((0, f), (1, f * 1.3)), h2=0.08, attack=0.3)))
        at += 1 / rng.uniform(13, 17)
    for f in (4200, 3600):
        out.append((at + 0.05, glide(0.08, ((0, f * base), (1, f * base * 0.85)), h2=0.06)))
        at += 0.12
    return out


PHRASES = (  # 휘파람새 같은 맑은 소리의 한 구절: [(길이, (때, 높이 배수)...)]
    ((0.35, ((0, 1.0), (0.7, 1.0), (1, 1.04))), (0.18, ((0, 1.25), (1, 1.6)))),
    ((0.22, ((0, 1.2), (1, 1.0))), (0.22, ((0, 1.35), (1, 1.1))), (0.3, ((0, 1.5), (0.5, 1.55), (1, 1.3)))),
    ((0.4, ((0, 0.95), (1, 1.0))), (0.12, ((0, 1.3), (1, 1.5))), (0.12, ((0, 1.3), (1, 1.5))), (0.2, ((0, 1.6), (1, 1.2)))),
)


def whistler(rng):
    """휘파람새 같은 맑은 구절: 긴 음 하나와 미끄러지는 음 몇."""
    base = rng.uniform(1900, 2500)
    out, at = [], 0.0
    for d, pts in PHRASES[int(rng.integers(len(PHRASES)))]:
        out.append((at, glide(d, tuple((p, base * r) for p, r in pts), h2=0.12, h3=0.03, vib=0.004, vib_hz=28, attack=0.2)))
        at += d + rng.uniform(0.04, 0.09)
    return out


def dove(rng):
    """멧비둘기: 낮고 숨 섞인 구-구 구-구 (넷, 둘째가 길고 높다)."""
    base = rng.uniform(470, 560)
    out, at = [], 0.0
    for d, r in ((0.22, 1.0), (0.42, 1.08), (0.2, 0.98), (0.3, 0.96)):
        x = glide(d, ((0, base * r * 0.97), (0.3, base * r), (1, base * r * 0.94)), h2=0.25, h3=0.08, attack=0.35, power=1.5)
        out.append((at, lowpass(x, 1800)))
        at += d + 0.1
    return out


def birds(bed, kind, rate, gain, near=(0.4, 1.0), lp=(2500, 8000), spread=0.9):
    """새 한 종을 rate (초당 구절 수) 로 흩는다. 가까울수록 크고 밝다."""
    for at in bed.times(rate):
        d = bed.rng.uniform(*near)
        pan = bed.rng.uniform(-spread, spread)
        cut = lp[0] * (lp[1] / lp[0]) ** d
        for t, x in kind(bed.rng):
            bed.put(at + t, lowpass(x, cut), gain * d ** 1.5, pan)


# ---------------------------------------------------------------- 벌레와 개구리

def crickets(bed, count, gain):
    """귀뚜라미: 4–5 kHz 의 떨림을 3–5 번 끊어 '귀뚤' 한 번, 0.4–0.9 초마다 되풀이. 마리마다 높이와 박이 다르다."""
    t = times(bed.n)
    for k in range(count):
        f = bed.rng.uniform(3900, 5000)
        period = bed.rng.uniform(0.4, 0.9)
        pulses = int(bed.rng.integers(3, 6))
        d = bed.rng.uniform(0.4, 1.0)
        pan = bed.rng.uniform(-0.9, 0.9)
        x = np.zeros(bed.n)
        chirp = np.zeros(secs(0.2))
        tt = times(len(chirp))
        for p in range(pulses):
            gate = np.clip(1 - np.abs((tt - 0.012 - p * 0.03) / 0.008), 0, 1) ** 2
            chirp += gate * np.sin(TAU * f * tt)
        at = bed.rng.uniform(0, period)
        while at < bed.dur - period * 0.5:  # 끝의 반 박은 비워 처음의 울음과 겹치지 않게 한다
            if bed.rng.uniform() > 0.06:  # 가끔 한 번 쉰다
                wrap_add(x, secs(at), chirp * bed.rng.uniform(0.8, 1.0))
            at += period * bed.rng.uniform(0.95, 1.05)
        swell = 0.75 + 0.25 * np.sin(TAU * (t / bed.dur) * int(bed.rng.integers(1, 4)) + bed.rng.uniform(0, TAU))
        bed.put(0, x * swell, gain * d ** 1.5, pan)


def tree_cricket(bed, gain, f=2700):
    """방울벌레 같은 먼 떨림: 2.7 kHz 가 초당 40 번 끊기며 길게 이어지고, 천천히 커졌다 작아진다."""
    t = times(bed.n)
    am = (0.5 + 0.5 * np.sin(TAU * cyc(40, bed.dur) * t)) ** 2
    swell = periodic(bed.rng, bed.dur, 5, 0.2, 1.0)(t)
    for c in range(2):
        x = np.sin(TAU * cyc(f * (1 + 0.004 * c), bed.dur) * t) * am * swell
        bed.put(0, x, gain, -0.5 if c == 0 else 0.5)


def frog(rng):
    """개구리: 낮고 거친 개굴 두세 번 (60 Hz 로 떨리는 500–900 Hz 의 울림)."""
    out, at = [], 0.0
    f = rng.uniform(450, 650)
    for _ in range(int(rng.integers(2, 4))):
        d = rng.uniform(0.12, 0.2)
        n = secs(d)
        t = times(n)
        buzz = (0.5 + 0.5 * np.sign(np.sin(TAU * 62 * t))) * np.exp(-((t % (1 / 62)) / 0.004))
        x = lowpass(highpass(buzz, 250), 1400) * envelope(n, d * 0.2)
        x = x + 0.3 * np.sin(TAU * f * t) * envelope(n, d * 0.2)
        out.append((at, x))
        at += d + rng.uniform(0.08, 0.14)
    return out


def cicada(bed, gain, lo=4200, hi=5600):
    """먼 매미: 높은 대역 잡음이 초당 150 번 떨리고, 몇 초에 걸쳐 부풀었다 가라앉는다."""
    t = times(bed.n)
    swell = periodic(bed.rng, bed.dur, 6, 0.0, 1.0)(t) ** 2
    for c in range(2):
        x = shaped_noise(bed.n, bed.rng, band((lo * hi) ** 0.5, 0.35), HOP, loop=True)
        am = 0.6 + 0.4 * np.sin(TAU * cyc(150, bed.dur) * t + c)
        bed.buf[c] += gain * x * am * swell * (0.8 if c else 1.0)


# ---------------------------------------------------------------- 물

def bubble(f, dur, tau, rise=0.5):
    n = max(secs(dur), 8)
    t = times(n)
    return np.sin(TAU * np.cumsum(f * (1 + rise * t / dur)) / SR) * np.exp(-t / tau) * np.minimum(1, t / 0.0006)


def brook(bed, gain, rate=140, lo=500, hi=2600, flow=0.35):
    """졸졸: 작은 거품 여럿 (민나르트 공명, 오르는 높이) 이 몰렸다 흩어지고, 낮은 물살이 깔린다."""
    burst = periodic(bed.rng, bed.dur, 30, 0.2, 1.0)
    for at in bed.times(rate):
        if bed.rng.uniform() > float(burst(at)) ** 1.5:
            continue
        f = float(np.exp(bed.rng.uniform(np.log(lo), np.log(hi))))
        tau = bed.rng.uniform(0.006, 0.025)
        x = bubble(f, tau * 5, tau, bed.rng.uniform(0.2, 0.9)) * (1200 / f) ** 0.3
        bed.put(at, x, gain * bed.rng.uniform(0.25, 1.0), bed.rng.uniform(-0.5, 0.5))
    g = periodic(bed.rng, bed.dur, 12, 0.6, 1.0)
    for c in range(2 if bed.stereo else 1):
        x = shaped_noise(bed.n, bed.rng, band(lambda tc: 500 + 400 * g(tc), 1.3), HOP, loop=True) * g(times(bed.n))
        if bed.stereo:
            bed.buf[c] += gain * flow * x
        else:
            bed.buf += gain * flow * x


def rain(bed, gain, density=500, wash=1.0, lp=7000, drops=1.0):
    """비: 넓은 빗줄기 소리 (대역 잡음) 와 작은 빗방울 수백 (짧은 톡과 작은 거품)."""
    for c in range(2):
        x = shaped_noise(bed.n, bed.rng, band(2200, 2.2), HOP, loop=True)
        low = shaped_noise(bed.n, bed.rng, band(350, 1.2), HOP, loop=True)
        bed.buf[c] += gain * wash * (x + 0.6 * low)
    tick = Bed(bed.name + "/drops", bed.dur)
    tick.rng = bed.rng
    for at in bed.times(density):
        k = max(secs(bed.rng.uniform(0.0006, 0.0025)), 4)
        tick.put(at, bed.rng.standard_normal(k) * np.hanning(k), gain * drops * bed.rng.uniform(0.05, 0.4), bed.rng.uniform(-1, 1))
    for at in bed.times(density * 0.06):
        f = float(np.exp(bed.rng.uniform(np.log(1500), np.log(4500))))
        tau = bed.rng.uniform(0.003, 0.008)
        tick.put(at, bubble(f, tau * 5, tau, 0.8), gain * drops * bed.rng.uniform(0.05, 0.25), bed.rng.uniform(-1, 1))
    bed.buf += np.stack([lowpass(c, lp, loop=True) for c in tick.buf])


def drips(bed, gain, sources=3, every=(0.5, 1.6), pitch=(650, 1300), lp=6000):
    """처마나 창틀의 물방울: 자리마다 제 박과 높이로 똑, 똑 (거품 퐁 + 작은 튐)."""
    for k in range(sources):
        f0 = bed.rng.uniform(*pitch)
        pan = bed.rng.uniform(-0.8, 0.8)
        near = bed.rng.uniform(0.5, 1.0)
        at = bed.rng.uniform(0, every[1])
        while at < bed.dur:
            f = f0 * bed.rng.uniform(0.93, 1.07)
            x = bubble(f, 0.12, bed.rng.uniform(0.02, 0.04), bed.rng.uniform(0.6, 1.2))
            k2 = secs(0.01)
            x[:k2] += 0.3 * bed.rng.standard_normal(k2) * np.hanning(k2)
            bed.put(at, lowpass(x, lp), gain * near * bed.rng.uniform(0.6, 1.0), pan)
            at += bed.rng.uniform(*every)


def room_tone(bed, gain):
    """방의 고요: 아주 낮은 웅 (250 Hz 아래) 과 더 작은 공기."""
    for c in range(2):
        x = shaped_noise(bed.n, bed.rng, band(120, 1.5), HOP, loop=True)
        air = shaped_noise(bed.n, bed.rng, band(900, 1.5), HOP, loop=True)
        bed.buf[c] += gain * (x + 0.15 * air)


# ---------------------------------------------------------------- 고양이들의 웅성거림

MOUTHS = ("m", "a", "e", "o", "u", "i", "a", "e")


def chatter(rng, cat):
    """고양이 한 마리의 짧은 수다 (냥, 므앙, 냐아 …): 입 모양을 두세 번 바꾸며 높이가 조금 오르내린다."""
    d = rng.uniform(0.18, 0.55)
    parts = int(rng.integers(2, 4))
    mouth = [(0, "m")] + [((k + 1) / (parts + 1) * d, MOUTHS[int(rng.integers(len(MOUTHS)))]) for k in range(parts)] + [(d, "m")]
    p0 = rng.uniform(0.85, 1.1)
    pitch = ((0, p0), (d * 0.4, p0 * rng.uniform(1.0, 1.2)), (d, p0 * rng.uniform(0.8, 1.0)))
    loud = ((0, 0), (d * 0.2, 0.8), (d * 0.6, 1.0), (d, 0))
    return catvoice.voice(rng, d, pitch, mouth, loud, cat, breath=0.8)


def murmur(bed, gain, rate=6.0):
    """멀리서 고양이 여럿이 수다를 떤다. 마리마다 높이와 입 크기가 다르고 (마을 판처럼 부드럽게), 멀수록 작고 먹먹하다."""
    for at in bed.times(rate):
        cat = dict(f=bed.rng.uniform(300, 760), size=bed.rng.uniform(1.1, 1.6), slow=1.0, breath=0.05,
                   rough=0.004, soft=bed.rng.uniform(1.4, 1.8), range=0.5)
        far = bed.rng.uniform(0.0, 1.0)
        x = lowpass(chatter(bed.rng, cat), 3200 - 1800 * far)
        bed.put(at, x, gain * (1 - 0.7 * far), bed.rng.uniform(-0.9, 0.9))


def nearby_cats(bed, gain, rate=0.25):
    """가끔 조금 가까운 고양이의 야옹·브릅·기쁨 (마을 판 성대)."""
    kinds = (catvoice.meow, catvoice.trill, catvoice.happy)
    names = tuple(c for c, _ in voices.ROSTER)
    for at in bed.times(rate):
        cat = voices.village(catvoice.CATS[names[int(bed.rng.integers(len(names)))]])
        fn = kinds[int(bed.rng.integers(len(kinds)))]
        x = lowpass(fn(bed.rng, int(bed.rng.integers(2)), cat), 4500)
        bed.put(at, x / (np.max(np.abs(x)) + 1e-9), gain * bed.rng.uniform(0.5, 1.0), bed.rng.uniform(-0.8, 0.8))


# ================================================================ 열둘

SECONDS = 40


def day_spring():
    """바닥 (바람) 과 가까운 새의 차이를 좁혀 둔다. 곡이 없는 한낮에는 이것만 들리므로 새가 갑자기 튀면 도드라진다 (S9)."""
    b = Bed("BGM_Amb_DaySpring", SECONDS)
    wind(b, 0.12, 300, 900, 1.2, gusts=5, floor=0.6)
    birds(b, sparrow, 2.0, 0.3, near=(0.1, 0.35), lp=(2200, 4000))  # 먼 새들이 빈틈을 메운다
    birds(b, tit, 0.4, 0.25, near=(0.1, 0.4), lp=(2200, 4500))
    birds(b, sparrow, 0.45, 0.3)
    birds(b, tit, 0.15, 0.24, near=(0.3, 0.8))
    birds(b, whistler, 0.12, 0.27, near=(0.2, 0.6), lp=(2000, 6000))
    birds(b, warbler, 0.08, 0.21, near=(0.3, 0.7))
    return b.finish(wet=0.15, room=0.6)


def day_summer():
    """봄과 같은 까닭으로 바닥 (바람과 먼 매미) 을 올리고 멧비둘기와 가까운 새를 줄였다 (S9)."""
    b = Bed("BGM_Amb_DaySummer", SECONDS)
    wind(b, 0.065, 250, 700, 1.2, gusts=4, floor=0.45)
    cicada(b, 0.08)
    birds(b, dove, 0.08, 0.31, near=(0.3, 0.6), lp=(1200, 1800))
    birds(b, sparrow, 0.5, 0.25, near=(0.1, 0.35), lp=(2200, 4000))
    birds(b, sparrow, 0.15, 0.26, near=(0.3, 0.8))
    birds(b, whistler, 0.04, 0.2, near=(0.2, 0.5), lp=(2000, 5000))
    return b.finish(wet=0.15, room=0.6)


def day_autumn():
    b = Bed("BGM_Amb_DayAutumn", SECONDS)
    leaf = Bed("BGM_Amb_DayAutumn/leaves", SECONDS)
    g = wind(b, 0.1, 280, 1100, 1.1, gusts=7, floor=0.42, shape=2.0)
    leaves(leaf, 0.5, 260, g)
    b.buf += leaf.buf
    birds(b, sparrow, 0.08, 0.35, near=(0.2, 0.6))
    birds(b, tit, 0.04, 0.25, near=(0.2, 0.5))
    return b.finish(wet=0.15, room=0.6)


def day_winter():
    b = Bed("BGM_Amb_DayWinter", SECONDS)
    wind(b, 0.1, 200, 600, 1.0, gusts=4, floor=0.5, shape=1.4)
    birds(b, tit, 0.06, 0.2, near=(0.15, 0.45), lp=(2000, 5000))
    return b.finish(wet=0.2, room=0.8, lp=6000)


def night_warm():
    b = Bed("BGM_Amb_NightWarm", SECONDS)
    crickets(b, 9, 0.08)
    tree_cricket(b, 0.012)
    birds(b, frog, 0.05, 0.35, near=(0.3, 0.7), lp=(900, 1600))
    wind(b, 0.01, 200, 500, 1.2, gusts=3, floor=0.4)
    return b.finish(wet=0.2, room=0.8)


def night_winter():
    b = Bed("BGM_Amb_NightWinter", SECONDS)
    wind(b, 0.1, 160, 480, 1.0, gusts=4, floor=0.5, shape=1.6)
    return b.finish(wet=0.15, room=0.8, lp=4000)


def rain_out():
    b = Bed("BGM_Amb_Rain", SECONDS)
    rain(b, 0.08, density=700)
    drips(b, 0.25, sources=3, every=(0.45, 1.4))
    return b.finish(wet=0.12, room=0.5, lp=7500)


def snow():
    b = Bed("BGM_Amb_Snow", SECONDS)
    wind(b, 0.1, 140, 420, 0.9, gusts=3, floor=0.5, shape=1.5)
    birds(b, tit, 0.025, 0.12, near=(0.1, 0.3), lp=(1500, 2500))
    return b.finish(wet=0.25, room=1.0, lp=2500)


def home():
    b = Bed("BGM_Amb_Home", SECONDS)
    room_tone(b, 0.005)
    air = Bed("BGM_Amb_Home/wind", SECONDS)
    wind(air, 0.06, 250, 700, 1.1, gusts=4, floor=0.5)
    b.buf += np.stack([lowpass(c, 900, loop=True) for c in air.buf])
    out = Bed("BGM_Amb_Home/birds", SECONDS)  # 창 너머의 새: 높은 쪽이 먹먹하다
    birds(out, sparrow, 0.6, 0.35, near=(0.2, 0.6))
    birds(out, tit, 0.15, 0.3, near=(0.2, 0.6))
    birds(out, whistler, 0.06, 0.35, near=(0.2, 0.5))
    b.buf += np.stack([lowpass(c, 2600, order=4, loop=True) for c in out.buf]) * 0.35
    return b.finish(wet=0.1, room=0.35, lp=4000)


def home_rain():
    b = Bed("BGM_Amb_HomeRain", SECONDS)
    roof = Bed("BGM_Amb_HomeRain/roof", SECONDS)
    rain(roof, 0.08, density=900, drops=1.6)
    b.buf += np.stack([lowpass(c, 1300, loop=True) for c in roof.buf])
    gutter = Bed("BGM_Amb_HomeRain/gutter", SECONDS)
    brook(gutter, 0.12, rate=60, lo=600, hi=1800, flow=0.2)
    b.buf += np.stack([lowpass(c, 2200, loop=True) for c in gutter.buf]) * 0.6
    drips(b, 0.08, sources=2, every=(0.7, 2.2), pitch=(800, 1400), lp=3500)
    room_tone(b, 0.01)
    return b.finish(wet=0.1, room=0.4, lp=5000)


def festival():
    b = Bed("BGM_Amb_Festival", SECONDS)
    murmur(b, 0.35, rate=7.0)
    nearby_cats(b, 0.25, rate=0.3)
    wind(b, 0.02, 250, 700, 1.2, gusts=3, floor=0.4)
    return b.finish(wet=0.25, room=0.7, lp=6000)


def water():
    b = Bed("BGM_Amb_Water", 32, stereo=False)
    brook(b, 0.3, rate=220, lo=450, hi=2400, flow=0.3)
    return b.finish(wet=0.08, room=0.3, lp=6500)


AMBIENCES = (("BGM_Amb_DaySpring", day_spring), ("BGM_Amb_DaySummer", day_summer), ("BGM_Amb_DayAutumn", day_autumn),
             ("BGM_Amb_DayWinter", day_winter), ("BGM_Amb_NightWarm", night_warm), ("BGM_Amb_NightWinter", night_winter),
             ("BGM_Amb_Rain", rain_out), ("BGM_Amb_Snow", snow), ("BGM_Amb_Home", home), ("BGM_Amb_HomeRain", home_rain),
             ("BGM_Amb_Festival", festival), ("BGM_Amb_Water", water))
