"""홀의 글을 읽는다. 문법은 C# 의 Runtime/Sim/HoleText.cs 와 같다 (한쪽을 고치면 다른 쪽도 고친다).

길이는 u, y 는 위로. 한 줄에 하나, `/` 는 줄바꿈, `#` 뒤는 주석. `!` 는 이 홀의 장치, `?` 는 장치를 뺀 시험에서만 들어오는 줄이다.
"""
import glob
import os
from dataclasses import dataclass, field

from golf_kit import HOLES, TUNING

ZONES = ("water", "sand", "foil", "sun", "nip", "slope")


@dataclass
class Wall:
    x1: float
    y1: float
    x2: float
    y2: float
    high: bool


@dataclass
class Zone:
    kind: str
    circle: bool
    values: tuple  # 네모: x1 y1 x2 y2, 동그라미: x y r
    pull: tuple = (0.0, 0.0)


@dataclass
class Hole:
    number: int = 0
    name: str = ""
    size: tuple = None
    par: int = 0
    tee: tuple = None
    cup: tuple = None
    walls: list = field(default_factory=list)
    zones: list = field(default_factory=list)
    mochis: list = field(default_factory=list)
    nabis: list = field(default_factory=list)
    kkamis: list = field(default_factory=list)
    boxes: list = field(default_factory=list)

    def bounds(self):
        """벽이 둘러싼 네모 (HoleFraming.BoundsOf 와 같다)."""
        xs = [v for w in self.walls for v in (w.x1, w.x2)]
        ys = [v for w in self.walls for v in (w.y1, w.y2)]
        return min(xs), min(ys), max(xs), max(ys)


def parse(text, without_gimmick=False):
    h = Hole()
    for raw in text.split("\n"):
        for part in raw.split("#")[0].split("/"):
            w = part.split()
            if not w:
                continue
            if w[0] in "!?":
                if without_gimmick == (w[0] == "!"):
                    continue
                w = w[1:]
            _read(h, w, part.strip())
    if not h.size or min(h.size) <= 0:
        raise ValueError("홀의 글: size 가 없다")
    if h.tee is None or h.cup is None:
        raise ValueError("홀의 글: tee 나 cup 이 없다")
    return h


def _numbers(w, count, line):
    if len(w) != count:
        raise ValueError(f"홀의 글: 값의 수가 {count} 이 아니다 ({line})")
    return tuple(float(v) for v in w)


def _high(w, line):
    if w[1] not in ("high", "low"):
        raise ValueError(f"홀의 글: high 나 low 여야 한다 ({line})")
    return w[1] == "high"


def _read(h, w, line):
    k = w[0]
    if k in ("size", "tee", "cup"):
        setattr(h, k, _numbers(w[1:], 2, line))
    elif k == "par":
        h.par = int(_numbers(w[1:], 1, line)[0])
    elif k == "wall":
        high, closed = _high(w, line), w[-1] == "close"
        v = [float(x) for x in w[2:len(w) - closed]]
        if len(v) < 4 or len(v) % 2:
            raise ValueError(f"홀의 글: 점은 둘 이상이고 x y 가 짝이어야 한다 ({line})")
        p = list(zip(v[::2], v[1::2]))
        for i in range(len(p) if closed else len(p) - 1):
            h.walls.append(Wall(*p[i], *p[(i + 1) % len(p)], high))
    elif k == "box":
        high = _high(w, line)
        x1, y1, x2, y2 = _numbers(w[2:], 4, line)
        for q in ((x1, y1, x2, y1), (x2, y1, x2, y2), (x2, y2, x1, y2), (x1, y2, x1, y1)):
            h.walls.append(Wall(*q, high))
    elif k in ZONES:
        if w[1] not in ("rect", "circle"):
            raise ValueError(f"홀의 글: rect 나 circle 이어야 한다 ({line})")
        circle = w[1] == "circle"
        n = 3 if circle else 4
        v = _numbers(w[2:], n + (2 if k == "slope" else 0), line)
        if not circle and (v[0] >= v[2] or v[1] >= v[3]):
            raise ValueError(f"홀의 글: 네모는 왼쪽 아래, 오른쪽 위의 차례다 ({line})")
        h.zones.append(Zone(k, circle, v[:n], v[n:] or (0.0, 0.0)))
    elif k == "mochi":
        h.mochis.append(_numbers(w[1:], 3, line))
    elif k in ("nabi", "kkami"):
        getattr(h, k + "s").append(_numbers(w[1:], 5, line))
    elif k == "tele":
        h.boxes.append(_numbers(w[1:], 5, line))
    else:
        raise ValueError(f"홀의 글: 모르는 말 ({line})")


def path_of(number):
    hit = glob.glob(os.path.join(HOLES, f"{number:02d}_*.txt"))
    if len(hit) != 1:
        raise SystemExit(f"홀 {number} 의 글을 찾지 못했다")
    return hit[0]


def load(number):
    path = path_of(number)
    with open(path, encoding="utf-8") as f:
        h = parse(f.read())
    h.number, h.name = number, os.path.basename(path)[3:-4]
    return h


def load_daily():
    """오늘의 홀의 목록 (DailyHoles.txt) 을 도는 차례대로. 방은 바탕 홀의 것이고 티와 컵만 그날의 것이다. 뒤집기 앞의 좌표다 (뒤집기는 게임이 한다)."""
    out = []
    with open(os.path.join(os.path.dirname(HOLES), "DailyHoles.txt"), encoding="utf-8") as f:
        for raw in f:
            w = raw.split("#")[0].split()
            if not w:
                continue
            if len(w) != 10 or w[1] not in ("flip", "same") or (w[2], w[5], w[8]) != ("tee", "cup", "par"):
                raise ValueError(f"오늘의 홀의 글: 모르는 줄 ({raw.strip()})")
            h = load(int(w[0]))
            h.tee, h.cup, h.par = (float(w[3]), float(w[4])), (float(w[6]), float(w[7])), int(w[9])
            out.append(h)
    return out


def tuning():
    """ShotTuning.txt 의 수치 (이름 → 값)."""
    out = {}
    with open(TUNING, encoding="utf-8") as f:
        for raw in f:
            w = raw.split("#")[0].replace("=", " ").split()
            if len(w) >= 2:
                out[w[0]] = float(w[1])
    return out
