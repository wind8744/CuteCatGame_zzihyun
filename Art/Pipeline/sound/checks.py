"""소리를 숫자와 그림으로 검사하는 함수들. 게임마다의 check_sounds.py 가 이것을 불러 표를 찍는다.

check     꼭대기, 치우침, 끝 처리, 이음매(고리), 잘림, 작은 스피커, 첫머리, 밝기
overlap   두 소리의 1/3 옥타브 힘의 겹침 (예고와 작동이 귀로 갈리는지)
likeness  처음 0.6 초의 크기 모양의 닮음
roughness 지글거림 (8 kHz 위 힘의 몫) 과 거친 곳 (2 ms 안에서 12 kHz 위가 차지하는 가장 큰 몫. 끊긴 파형의 딱은 0.3 넘게 나온다)
sheet     파형과 스펙트로그램을 한 장에 (Pillow 가 필요하다)
그 밖의 검사(층 순서, 부드러움, 음계, 라이선스 목록) 는 rules.py 에 있다.
"""
import numpy as np

from dsp import SR, highpass, loudness, loudness_integrated, read_wav, secs, true_peak, true_peak_fast

LONG = 1 << 20  # 이보다 긴 파일 (24 초 넘게) 은 꼭대기를 토막으로 잰다 (값은 0.01 dB 안에서 같고 기억이 작다)

def overlap(a, b):
    """1/3 옥타브마다의 힘이 겹치는 몫 (1 이면 같은 음색)."""
    out = []
    for x in (a, b):
        p = np.abs(np.fft.rfft(x)) ** 2
        f = np.fft.rfftfreq(len(x), 1 / SR)
        v = np.array([p[(f >= 100 * 2 ** (k / 3)) & (f < 100 * 2 ** ((k + 1) / 3))].sum() for k in range(21)])
        out.append(v / v.sum())
    return float(np.minimum(*out).sum())


def likeness(a, b):
    """처음 0.6 초 동안 크기가 오르내리는 모양의 닮음 (상관)."""
    out = []
    for x in (a, b):
        y = np.zeros(secs(0.6))
        y[:min(len(x), len(y))] = x[:len(y)]
        v = np.sqrt(np.add.reduceat(y ** 2, np.arange(0, len(y), secs(0.02))))
        out.append((v - v.mean()) / (v.std() + 1e-12))
    return float((out[0] * out[1]).mean())


HISS = 0.002   # 곡의 8 kHz 위 힘의 몫 상한 (S1 시안 B 가 0.0003)
CLICK = 0.1    # 2 ms 안의 12 kHz 위 몫 상한 (S1 시안 B 가 0.08, 한 표본 계단은 0.3 넘게)


def roughness(x, win=0.002):
    """(8 kHz 위 힘의 몫, 2 ms 창마다 12 kHz 위가 차지하는 몫의 가장 큰 값). 거의 조용한 창 (−60 dB 아래) 은 뺀다."""
    mono = x if x.ndim == 1 else x.mean(axis=0)
    spec = np.abs(np.fft.rfft(mono)) ** 2
    f = np.fft.rfftfreq(len(mono), 1 / SR)
    hiss = float(spec[f > 8000].sum() / (spec.sum() + 1e-12))
    h = highpass(mono, 12000, order=4)
    w = secs(win)
    n = len(mono) // w
    e = (mono[:n * w].reshape(n, w) ** 2).sum(axis=1)
    eh = (h[:n * w].reshape(n, w) ** 2).sum(axis=1)
    loud = e > w * 1e-6
    return hiss, float((eh[loud] / e[loud]).max()) if loud.any() else 0.0


def db(v):
    return 20 * np.log10(max(float(v), 1e-9))


def loudest_rms(x):
    """귀 무게 없는, 가장 큰 0.2 초의 RMS (파일이 더 짧으면 파일 전체)."""
    w = min(secs(0.2), len(x))
    c = np.concatenate([[0.0], np.cumsum(x ** 2)])
    return 10 * np.log10(np.max(c[w:] - c[:-w]) / secs(0.2) + 1e-12)


def check(path, info, music, handoff=()):
    """info 의 끝은 고리인가. handoff 는 끝에서 다음 소리로 넘겨주어 잘림 검사를 빼는 이름의 앞머리."""
    x = read_wav(path)
    mono = x if x.ndim == 1 else x.mean(axis=0)
    loop = info[-1]
    r = {"name": path.stem, "sec": x.shape[-1] / SR, "kb": path.stat().st_size / 1024, "tp": db(true_peak_fast(x) if x.shape[-1] > LONG else true_peak(x)),
         "loop": loop}
    r["lufs"] = loudness_integrated(x) if music else loudness(x)
    r["rms"] = loudest_rms(mono)
    bad = []
    if r["tp"] > -1.0:
        bad.append("꼭대기")
    if abs(mono.mean()) > 0.003:
        bad.append("치우침")
    if loop:
        step = np.abs(np.diff(x))
        seam = np.max(np.abs(np.atleast_1d(x.T[0] - x.T[-1])))
        r["seam"] = seam / max(np.percentile(step, 99), 1e-9)
        hiss = np.convolve(highpass(np.concatenate([mono, mono]), 8000) ** 2, np.ones(44) / 44, "same")
        at = len(mono)
        r["edge"] = 10 * np.log10(hiss[at - 60:at + 10].max() / np.percentile(hiss[secs(0.1):at - 500], 99.9) + 1e-9)
        if r["seam"] > 1 or r["edge"] > 0:
            bad.append("이음매")
    else:
        tail = np.max(np.abs(x[..., -3:]))
        if np.max(np.abs(x[..., 0])) > 1e-4 or tail > 2e-3:
            bad.append("끝 처리")
        w = secs(0.01)
        power = np.convolve(mono ** 2, np.ones(w) / w, "valid")
        r["cut"] = 10 * np.log10(power[-1] / power.max() + 1e-12)
        if r["cut"] > -24 and not path.stem.startswith(tuple(handoff)):
            bad.append("잘림")
    if not music:
        r["phone"] = loudness(highpass(mono, 350)) - r["lufs"]
        if r["phone"] < -6:
            bad.append("작은 스피커")
    env = np.sqrt(np.convolve(mono ** 2, np.ones(64) / 64, "same"))
    r["attack"] = np.argmax(env > 0.5 * env.max()) / SR * 1000
    spec = np.abs(np.fft.rfft(mono)) ** 2
    f = np.fft.rfftfreq(len(mono), 1 / SR)
    r["bright"] = float((spec * f).sum() / spec.sum())
    r["bad"] = bad
    return r, x


def spectrogram(x, w, h, lo=80, hi=14000):
    mono = x if x.ndim == 1 else x.mean(axis=0)
    win = 1024
    starts = np.linspace(0, max(len(mono) - 1, 1), w).astype(int)
    pad = np.concatenate([np.zeros(win // 2), mono, np.zeros(win)])
    s = np.abs(np.fft.rfft(pad[starts[:, None] + np.arange(win)] * np.hanning(win), axis=1))
    f = np.geomspace(hi, lo, h) / SR * win
    i = np.clip(f.astype(int), 0, win // 2 - 1)
    v = s[:, i] * (1 - (f - i)) + s[:, i + 1] * (f - i)
    d = 20 * np.log10(v.T / (win / 4) + 1e-7)
    u = np.clip((d + 75) / 65, 0, 1)
    return (np.stack([np.clip(u * 2.2 - 0.6, 0, 1), np.clip(u * 1.8 - 0.75, 0, 1) ** 1.2, np.clip(0.12 + u * 1.3 - np.clip(u * 2 - 1, 0, 1) * 0.8, 0, 1)], -1) * 255).astype(np.uint8)


def sheet(items, path, cols=8, w=200, h=150, px_per_sec=None):
    """파형과 스펙트로그램을 한 장에. 세로는 80 Hz–14 kHz 로그."""
    from PIL import Image, ImageDraw
    rows = -(-len(items) // cols)
    im = Image.new("RGB", (cols * (w + 8), rows * (h + 60)), (18, 18, 24))
    d = ImageDraw.Draw(im)
    for k, (r, x) in enumerate(items):
        ox, oy = (k % cols) * (w + 8) + 4, (k // cols) * (h + 60) + 2
        d.text((ox, oy), f"{r['name'].replace('SFX_', '')} {r['sec']:.2f}s", fill=(255, 255, 255))
        ww = w if not px_per_sec else min(w, max(8, int(r["sec"] * px_per_sec)))
        im.paste(Image.fromarray(spectrogram(x, ww, h)), (ox, oy + 13))
        m = x if x.ndim == 1 else x.mean(axis=0)
        edges = np.linspace(0, len(m), ww + 1).astype(int)
        for c in range(ww):
            seg = m[edges[c]:max(edges[c + 1], edges[c] + 1)]
            d.line((ox + c, oy + h + 33 - seg.max() * 18, ox + c, oy + h + 33 - seg.min() * 18), fill=(130, 220, 170))
    im.save(path)
