"""들어 보는 릴. 소리를 시간 위에 놓고 무엇이 몇 초에 나오는지 적는다. 게임마다의 make_demo 와 시안 릴이 쓴다."""
import subprocess
from pathlib import Path

import numpy as np

from dsp import limit, loudness_integrated, secs, true_peak, true_peak_fast, write_wav


class Reel:
    def __init__(self, seconds):
        self.buf = np.zeros((2, secs(seconds)))
        self.at = 0.2
        self.lines = []

    def note(self, text):
        self.lines.append(f"{int(self.at // 60)}:{self.at % 60:04.1f}  {text}")

    def put(self, at, x, gain=1.0):
        st = np.stack([x, x]) if x.ndim == 1 else x
        i = secs(at)
        self.buf[:, i:i + st.shape[1]] += gain * st


def faded(x, head=0.02, tail=0.35):
    y = x.copy()
    k = secs(head)
    y[..., :k] *= np.linspace(0, 1, k)
    k = secs(tail)
    y[..., -k:] *= np.linspace(1, 0, k)
    return y


def faster(x, rate):
    n = int(x.shape[1] / rate)
    t = np.arange(n) * rate
    return np.stack([np.interp(t, np.arange(x.shape[1]), c) for c in x])


def finish_reel(reel, path_, title="", m4a=True, bitrate=256000, fast_peak=False):
    """천장 아래로 눌러 WAV 로 쓰고, 시간표 txt 를 붙이고, 폰에서 들을 m4a(AAC, 기본 256k) 를 만든다 (macOS afconvert).
    m4a 는 인코더가 바이트를 정하므로 재현 비교는 WAV 로 한다."""
    path_ = Path(path_)
    x = limit(reel.buf[:, :secs(reel.at + 0.5)], 10 ** (-1.6 / 20))
    peak = true_peak_fast if fast_peak else true_peak  # 긴 릴은 fast (기억). 기본값은 예전 그대로라 바이트가 같다
    x *= min(1.0, 10 ** (-1.1 / 20) / peak(x))
    write_wav(path_.with_suffix(".wav"), x)
    head = [title, ""] if title else []
    path_.with_suffix(".txt").write_text("\n".join(head + reel.lines) + "\n")
    if m4a:
        subprocess.run(["afconvert", "-f", "m4af", "-d", "aac", "-b", str(bitrate), "-q", "127",
                        str(path_.with_suffix(".wav")), str(path_.with_suffix(".m4a"))], check=True)
    return x, 20 * np.log10(peak(x)), loudness_integrated(x)
