"""소리 합성의 바탕 (모든 게임이 쓴다). numpy 만 쓴다. 난수는 이름에서 씨앗을 얻어 같은 이름이면 같은 소리가 난다."""
import wave
import zlib

import numpy as np

SR = 44100
TAU = 2 * np.pi


def rng_for(name):
    return np.random.Generator(np.random.PCG64(zlib.crc32(name.encode("utf-8"))))


def secs(d):
    return int(round(d * SR))


def times(n):
    return np.arange(n) / SR


def curve(n, *points):
    """(초, 값) 점들을 잇는 곡선."""
    xs, ys = zip(*points)
    return np.interp(times(n), xs, ys)


def smooth_curve(n, *points):
    """이웃한 점 사이를 코사인으로 잇는다 (목소리의 높이처럼 꺾이면 안 되는 것)."""
    t = times(n)
    out = np.full(n, float(points[-1][1]))
    out[t < points[0][0]] = points[0][1]
    for (a, va), (b, vb) in zip(points, points[1:]):
        m = (t >= a) & (t < b)
        out[m] = va + (vb - va) * (0.5 - 0.5 * np.cos(np.pi * (t[m] - a) / (b - a)))
    return out


def decay(n, tau, attack=0.0008):
    t = times(n)
    return np.exp(-t / tau) * np.minimum(1.0, t / attack)


def phase(freq):
    return TAU * np.cumsum(freq) / SR


def drive(x, amount):
    return np.tanh(x * amount) / np.tanh(amount)


# ---------------------------------------------------------------- 거르개

def _freq_filter(x, response, loop=False):
    n = len(x)
    size = n if loop else 1 << int(np.ceil(np.log2(n + SR // 4)))
    f = np.fft.rfftfreq(size, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, size) * response(f), size)[:n]


def _butter(order):
    k = np.arange(order)
    return np.exp(1j * np.pi * (2 * k + order + 1) / (2 * order))


def lowpass(x, fc, order=2, loop=False):
    """아날로그 버터워스의 복소 응답을 곱한다. 앞울림이 없어 타격음의 첫머리가 흐려지지 않는다."""
    def h(f):
        s = 1j * f / fc
        out = np.ones_like(s)
        for p in _butter(order):
            out = out * (-p) / (s - p)
        return out
    return _freq_filter(x, h, loop)


def highpass(x, fc, order=2, loop=False):
    def h(f):
        s = 1j * np.maximum(f, 1e-6) / fc
        out = np.ones_like(s)
        for p in _butter(order):
            out = out * s / (s - p)
        return out
    return _freq_filter(x, h, loop)


def peak(x, fc, q, gain, loop=False):
    """한 자리를 도드라지게 한다 (gain 은 더하는 배수)."""
    def h(f):
        s = 1j * f / fc
        return 1 + gain * (s / q) / (s * s + s / q + 1)
    return _freq_filter(x, h, loop)


def shaped_noise(n, rng, mask, win=512, loop=False):
    """시간마다 다른 거르개를 지난 잡음. mask(t, f) 는 [틀, 주파수] 크기를 준다."""
    hop = win // 4
    w = np.sqrt(np.hanning(win + 1)[:-1])
    f = np.fft.rfftfreq(win, 1 / SR)
    if loop:
        assert n % hop == 0, "고리 길이는 hop 의 배수"
        starts = np.arange(0, n, hop)
        src = rng.standard_normal(n)
        idx = (starts[:, None] + np.arange(win)[None, :]) % n
    else:
        starts = np.arange(-win, n + win, hop)
        src = rng.standard_normal(n + 4 * win)
        idx = starts[:, None] + np.arange(win)[None, :] + win
    tc = np.clip(starts + win / 2, 0, n) / SR
    frames = np.fft.irfft(np.fft.rfft(src[idx] * w, axis=1) * mask(tc, f), win, axis=1) * w
    out = np.zeros(n if loop else n + 4 * win)
    np.add.at(out, idx.ravel(), frames.ravel())
    return (out if loop else out[win:win + n]) * 0.5


def band(center, width):
    """옥타브 폭의 종 모양 대역. center, width 는 수나 시간 함수."""
    def mask(t, f):
        c = center(t) if callable(center) else np.full_like(t, center)
        w = width(t) if callable(width) else np.full_like(t, width)
        x = np.log2(np.maximum(f, 20)[None, :] / c[:, None]) / w[:, None]
        return np.exp(-0.5 * x * x) * np.sqrt(4000.0 / (c * w))[:, None]
    return mask


def path(*points):
    xs, ys = zip(*points)
    return lambda t: np.exp(np.interp(t, xs, np.log(ys)))


# ---------------------------------------------------------------- 소리 벽돌

def harmonics(freq, amps, top=10000.0):
    """배음 더하기. amps(k, f) 는 k 째 배음의 크기(수나 배열). 꺾임 소리(에일리어싱)가 없다."""
    ph = phase(freq)
    out = np.zeros(len(freq))
    k = 1
    while k * freq.min() < top and k <= 80:
        fk = k * freq
        fade = np.clip((top - fk) / (0.15 * top), 0, 1)
        out += amps(k, fk) * fade * np.sin(k * ph)
        k += 1
    return out


def modal(n, modes, rng=None, attack=0.0006):
    """두드린 물건. modes = (주파수, 사라지는 시간, 크기)."""
    t = times(n)
    out = np.zeros(n)
    for f, tau, a in modes:
        p = rng.uniform(0, TAU) if rng is not None else 0.0
        out += a * np.exp(-t / tau) * np.sin(TAU * f * t + p)
    return out * np.minimum(1, t / attack)


def mix(dur, *parts):
    """(시작 초, 크기, 소리) 를 한 줄에 놓는다."""
    out = np.zeros(secs(dur))
    for at, gain, x in parts:
        i = secs(at)
        if i >= len(out):
            continue
        m = min(len(x), len(out) - i)
        out[i:i + m] += gain * x[:m]
    return out


def unit(x):
    m = np.max(np.abs(x))
    return x / m if m > 0 else x


# ---------------------------------------------------------------- 크기와 마무리

def _k_weight(f):
    """ITU-R BS.1770 의 귀 무게 (두 단)."""
    z = np.exp(-1j * TAU * f / 48000.0)  # 계수가 48 kHz 기준. 44.1 kHz 에서도 1 dB 안쪽으로 맞는다
    a = (1.53512485958697 - 2.69169618940638 * z + 1.19839281085285 * z * z) / (
        1 - 1.69065929318241 * z + 0.73248077421585 * z * z)
    b = (1 - 2 * z + z * z) / (1 - 1.99004745483398 * z + 0.99007225036621 * z * z)
    return a * b


def k_power(x):
    """귀 무게를 준 순간 힘 (채널 합)."""
    ch = x[None, :] if x.ndim == 1 else x
    return sum(_freq_filter(c, _k_weight) ** 2 for c in ch)


def loudness(x, window=0.2):
    """가장 큰 0.2초의 크기 (LUFS 눈금). 짧은 효과음은 귀가 이 길이쯤을 모아 듣는다."""
    p = k_power(x)
    w = secs(window)
    c = np.concatenate([[0.0], np.cumsum(np.concatenate([p, np.zeros(w)]))])
    return -0.691 + 10 * np.log10(np.max(c[w:] - c[:-w]) / w + 1e-12)


def loudness_integrated(x):
    """음악의 전체 크기 (BS.1770, 0.4초 토막과 두 문턱)."""
    p = k_power(x)
    w, h = secs(0.4), secs(0.1)
    c = np.concatenate([[0.0], np.cumsum(p)])
    st = np.arange(0, max(1, len(p) - w), h)
    b = (c[np.minimum(st + w, len(p))] - c[st]) / w
    b = b[b > 10 ** ((-70 + 0.691) / 10)]
    b = b[b > b.mean() * 0.1]
    return -0.691 + 10 * np.log10(b.mean())


def true_peak(x, over=4):
    ch = x[None, :] if x.ndim == 1 else x
    m = 0.0
    for c in ch:
        n = len(c)
        spec = np.fft.rfft(c)
        if n % 2 == 0:
            spec[-1] *= 0.5
        m = max(m, np.max(np.abs(np.fft.irfft(spec, n * over))) * over, np.max(np.abs(c)))
    return m


def true_peak_fast(x, over=4, block=1 << 16, margin=2048):
    """true_peak 의 값을 토막으로 잰다 (긴 곡용). 토막마다 2 의 거듭제곱 길이로 늘려 재므로 기억이 작다.
    true_peak 는 전체를 한 번에 n×4 길이로 늘리는데, 길이가 큰 소수를 품으면 numpy 가 그 몇 배의 작업 기억을 쓴다
    (2 분 곡에서 5 GB 넘게). 값은 0.01 dB 안에서 같다. 이 값으로 소리를 고치는 곳 (master, finish_reel) 은 바이트가
    달라질 수 있으므로 fast 를 고른 새 소리에만 쓴다."""
    ch = x[None, :] if x.ndim == 1 else x
    m = float(np.max(np.abs(ch)))
    size = block + 2 * margin
    for c in ch:
        n = len(c)
        for a in range(0, n, block):
            seg = np.zeros(size)
            lo, hi = max(0, a - margin), min(n, a + block + margin)
            seg[lo - (a - margin):hi - (a - margin)] = c[lo:hi]
            spec = np.fft.rfft(seg)
            spec[-1] *= 0.5
            up = np.fft.irfft(spec, size * over) * over
            m = max(m, float(np.max(np.abs(up[margin * over:(margin + min(block, n - a)) * over]))))
    return m


def limit(x, ceiling, look=0.003, loop=False):
    """앞을 내다보는 리미터. 창 안의 최댓값으로 정한 이득을 같은 창으로 고르면 천장을 넘지 않는다."""
    ch = x[None, :] if x.ndim == 1 else x
    w = secs(look) | 1
    env = np.max(np.abs(ch), axis=0)
    pad = (w - 1)
    env = np.pad(env, pad, mode="wrap" if loop else "constant")
    top = np.lib.stride_tricks.sliding_window_view(env, w).max(axis=1)
    gain = np.minimum(1.0, ceiling / np.maximum(top, 1e-9))
    c = np.concatenate([[0.0], np.cumsum(gain)])
    gain = (c[w:] - c[:-w]) / w
    return x * gain


HEAD, TAIL = 0.002, 0.008


def fades(x, head=HEAD, tail=TAIL):
    a, b = secs(head), min(secs(tail), x.shape[-1] // 2)
    y = x.copy()
    y[..., :a] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    y[..., -b:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, b + 1) / b)
    return y


def lead(x):
    """앞에 2 ms 를 덧대고 그 안에서만 올라오게 한다. 타격음의 첫머리를 5 ms 페이드로 깎으면 찰싹이 죽는다."""
    return np.concatenate([np.zeros(x.shape[:-1] + (secs(HEAD),)), x], axis=-1)




CEILING = 10 ** (-1.6 / 20)


def master(x, target, loop=False, integrated=False, fast_peak=False):
    """목표 크기로 맞추고 천장 아래로 누른다. 누르면 크기가 조금 빠지므로 몇 번 되풀이한다.
    fast_peak 는 마지막 꼭대기를 true_peak_fast 로 잰다 (긴 곡의 기억을 줄인다. 기본값은 예전 그대로라 바이트가 같다)."""
    measure = loudness_integrated if integrated else loudness
    if x.ndim == 1:
        x = highpass(x, 45, loop=loop)  # 들리지 않는 밑바닥과 치우침을 걷어 낸다 (음악은 Song.finish 가 한다)
    y = x / (np.max(np.abs(x)) + 1e-12)
    if not loop:
        y = lead(y)
    gain = 1.0
    for _ in range(6):
        z = limit(y * gain, CEILING, loop=loop)
        if not loop:
            z = fades(z)
        diff = target - measure(z)
        if abs(diff) < 0.05:
            break
        gain *= 10 ** (np.clip(diff, -12, 6) / 20)
    tp = true_peak_fast(z) if fast_peak else true_peak(z)
    if tp > 10 ** (-1.05 / 20):
        z = z * (10 ** (-1.05 / 20) / tp)
    return z


def write_wav(path_, x):
    data = np.round(np.clip(x, -1, 1) * 32767).astype("<i2")
    if data.ndim == 2:
        data = data.T
    with wave.open(str(path_), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else 2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def read_wav(path_):
    with wave.open(str(path_), "rb") as w:
        ch = w.getnchannels()
        d = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32767
    return d if ch == 1 else d.reshape(-1, ch).T
