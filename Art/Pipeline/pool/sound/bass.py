"""콘트라베이스 하나. 밤의 곡과 짧은 가락이 쓴다."""
import _path  # noqa: F401
import numpy as np

import instruments as ins
from dsp import TAU, decay, lowpass, peak, secs, times


def upright(m, dur, rng, vel=1.0):
    """손끝으로 뜯은 굵은 줄. 높은 배음일수록 빨리 죽고, 뜯긴 직후에 높이가 아주 조금 떨어지며 웅 하고 피어난다.
    휴대폰의 스피커는 200 Hz 아래를 거의 못 내므로 둘째에서 여섯째 배음이 높이를 들려주게 둔다."""
    f0 = ins.hz(m) * 2 ** (rng.uniform(-4, 4) / 1200)
    n = secs(dur + 0.22)
    t = times(n)
    ring = float(np.clip(1.9 * (65.0 / f0) ** 0.35, 0.8, 2.4))
    bend = 1 + 0.006 * np.exp(-t / 0.05)
    turn = TAU * np.cumsum(f0 * bend) / 44100
    out = np.zeros(n)
    k = 1
    while k * f0 < 2600 and k <= 18:
        a = abs(np.sin(np.pi * k * 0.23)) / k ** 1.05 * (0.75 if k == 1 else 1.0)
        bloom = 1 - 0.35 * np.exp(-t / 0.06) if k <= 3 else 1.0
        out += a * bloom * np.exp(-t / (ring / (1 + 0.42 * (k - 1)))) * np.sin(k * np.sqrt(1 + 0.0002 * k * k) * turn + rng.uniform(0, 0.6))
        k += 1
    out = peak(peak(out, 210, 1.4, 0.7), 620, 1.6, 0.45)
    j = secs(0.05)
    finger = lowpass(rng.standard_normal(j), 1400) * decay(j, 0.007, 0.002)
    out[:j] += 0.10 * finger
    stop = np.clip(1 - (t - dur) / 0.2, 0, 1) ** 2
    return 0.5 * vel * out * np.minimum(1, t / 0.004) * stop
