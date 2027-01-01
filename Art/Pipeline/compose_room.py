"""방의 시안 합성 (M10i): 집 안을 게임과 같은 차례·빛·늘리기로 쌓아, 화면 크기마다 실제로 보일 픽셀을 낸다. 게임에 들어가는 그림을 만들지 않는다.

시안을 볼 때마다 세션 밖에서 새로 짜던 것을 한 곳에 둔다 (M10g, M10h, M10i). 엔진과 같게 하는 것 넷:
- 늘리기와 줄이기는 쌍선형이고 밉맵이 없다 (들여오기 값). 화면 px 의 가운데를 텍셀 좌표로 옮겨 이웃 넷을 섞는다. LANCZOS 로 늘리면 엔진보다 또렷하게 나온다
  (M10h 의 시안이 넓은 폰의 흐림을 놓친 까닭이다).
- 텍스처는 sRGB 로 읽어 선형에서 섞는다 (프로젝트가 Linear 색 공간이다). 투명한 텍셀의 색은 가장 가까운 보이는 텍셀의 색이다 (alphaIsTransparency).
- 집 안의 빛 (make_home.INDOOR_LIGHT) 을 선형에서 곱한다.
- 층의 차례: 마루와 벽면 → 벽의 윗면 띠·문턱 → 벽의 꾸밈 → 가구 (타일, 늘 고양이 아래) → 시설·침대·고양이 (발의 y 로 앞뒤).
세로로 보이는 칸은 어느 화면에서나 7.5 다 (카메라의 orthographicSize 3.75): 칸의 화면 px = 화면의 세로 / 7.5.

  python compose_room.py --out DIR                       # 지금 그림으로 처음 집을 화면 넷에 (DIR 은 저장소 밖)
  python compose_room.py --out DIR --outline 2.5         # 집 안의 서 있는 것 (가구, 시설, 침대) 을 다른 겉선으로 구워서
  python compose_room.py --out DIR --outline 2.5 --density 2   # 1 칸 = 200 px 로 구워서 (구운 것은 DIR/.bake 에 남는다)
  python compose_room.py --out DIR --verify CAPTURE.png  # 실제 캡처와 같은 자리를 견준다 (가구의 자리는 FurnitureCaptureTests 의 것)
  python compose_room.py --selftest                      # 이 도구가 굽는 그림이 게임 폴더의 PNG 와 같은지 (파일을 쓰지 않는다)

다른 겉선·밀도로 굽는 것은 파이프라인의 걸음을 그대로 쓴다: spec 의 village.outline_px 와 Painter 를 잠깐 바꿔 끼운다 (baked_as). 걸음은 하나다.
시안의 판 (무엇을 어디에 놓고 어떻게 나란히 붙일지) 은 마일스톤마다 다르므로 이 파일을 import 해서 저장소 밖에서 짠다: Stage, Room, bake_many, 재는 함수들.
"""
import argparse
import contextlib
import hashlib
import importlib
import math
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

import make_atelier as at
import make_furniture as mf
import make_home as mh
import make_village as mv

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
VILLAGE_ART = os.path.join(REPO, "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Village")
ICON_ART = os.path.join(REPO, "Games", "CatVillage", "Assets", "_Project", "Art", "Painted", "Icons")
HERO_ART = mh.HERO_ART

VIEW_CELLS = 7.5                 # 세로로 보이는 칸 (PlaceholderScenes.CameraOrthographicSize × 2)
SCREENS = {"se": (1334, 750), "wide": (2532, 1170), "max": (2796, 1290), "tablet": (2048, 1536)}
CELL = 100                       # 그림의 1 칸 (PPU)
BACKDROP = (31, 25, 23)          # 방 밖의 어둠 (캡처에서 읽은 값)
LIGHT = mh.INDOOR_LIGHT
CAT_SCALE = mh.CAT_SCALE
FOOT = at.MARGIN                 # 발 피벗의 그림에서 발바닥 줄 (캔버스 아래에서 px)
FURS = ("CheeseTabby", "GreyTabby", "Tuxedo")

# 집의 지도 (PlaceholderRegions 의 Home 과 넓힌 집). 위가 북쪽이다. 실제 캡처와 견주는 --verify 가 어긋남을 잡는다.
FIRST = ("WWthjWkWW", "WBooooooW", "WbooooooW", "WoooooooW", "WoooooooW", "WoooaoooW", "WWWW1WWWW")
LARGE = ("WWthjWkWWWWWW", "WBooooooooooW", "WbooooooooooW", "WoooooooooooW", "WoooooooooooW", "WoooaoooooooW", "WWWW1WWWWWWWW")
WALL_DECOR = {5: "Window", 7: "Frame", 9: "Plant"}     # 벽의 꾸밈을 거는 열 (PaintedRegions.s_homeWallDecor)
STANDING = {"B": "SPR_HomeBed_Default", "t": "SPR_HomeStation_CraftTable", "h": "SPR_HomeStation_Bookshelf",
            "j": "SPR_HomeStation_WorkBoard", "k": "SPR_HomeStation_Stove"}
# FurnitureCaptureTests.s_room: 전부 놓은 방의 캡처에서 가구가 놓인 칸과 고양이가 선 칸
CAPTURE_ROOM = (("Chair", 2, 3), ("Table", 3, 3), ("Rug", 4, 3), ("PlantPot", 6, 2), ("CatnipPillow", 2, 1), ("FishTank", 6, 4),
                ("PumpkinLamp", 7, 1), ("PineTree", 7, 5), ("WelcomeRug", 5, 3))
CAPTURE_CAT = (4, 2)


# ---------- 색 ----------

def to_lin(c):
    c = np.asarray(c, np.float32) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(lin):
    lin = np.clip(lin, 0, 1)
    return np.where(lin <= 0.0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - 0.055) * 255


def luma(rgb):
    return np.asarray(rgb, np.float32)[..., :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)


# ---------- 텍스처와 화면 ----------

class Texture:
    """들여온 그림 한 장. data 는 (H, W, 4) 의 선형 RGB 와 알파 (곱하지 않은 것) 다. ppu 는 1 칸의 텍셀 수 (2배로 구운 것은 200)."""

    def __init__(self, rgba, ppu=CELL):
        rgba = np.asarray(rgba)
        a = rgba[..., 3].astype(np.float32) / 255
        rgb = rgba[..., :3]
        clear = a == 0
        if clear.any() and not clear.all():                                   # alphaIsTransparency: 투명한 곳에 이웃의 색을 번지게 한다
            iy, ix = ndimage.distance_transform_edt(clear, return_distances=False, return_indices=True)
            rgb = rgb[iy, ix]
        self.data = np.dstack([to_lin(rgb), a]).astype(np.float32)
        self.h, self.w = a.shape
        self.ppu = ppu

    def flipped(self):
        out = Texture.__new__(Texture)
        out.data, out.h, out.w, out.ppu = self.data[:, ::-1], self.h, self.w, self.ppu
        return out

    def tinted(self, color):
        """한 색의 실루엣 (UI 의 Image.color 가 검정일 때: 색은 곱해지고 알파는 그대로다)."""
        out = Texture.__new__(Texture)
        out.data = self.data * np.concatenate([to_lin(color), [1.0]]).astype(np.float32)
        out.h, out.w, out.ppu = self.h, self.w, self.ppu
        return out


def _axis(n, scale, pos, limit):
    """화면의 px 가운데 (i + 0.5) 가 [pos, pos + n × scale) 에 드는 i 들과, 그 자리의 텍셀 좌표 (아래 텍셀, 위 텍셀, 섞는 비)."""
    a, b = max(0, math.ceil(pos - 0.5)), min(limit, math.ceil(pos + n * scale - 0.5))
    u = np.clip((np.arange(a, b) + 0.5 - pos) / scale - 0.5, 0, n - 1)
    i0 = np.floor(u).astype(np.intp)
    return a, b, i0, np.minimum(i0 + 1, n - 1), (u - i0).astype(np.float32)


class Stage:
    """선형 빛의 화면. draw 가 그림을 GPU 처럼 쌍선형 (밉맵 없음) 으로 읽어 알파로 얹는다. 좌표는 화면 px 이고 (0, 0) 이 왼쪽 위다."""

    def __init__(self, width, height, backdrop=BACKDROP):
        self.w, self.h = int(width), int(height)
        self.lin = np.empty((self.h, self.w, 3), np.float32)
        self.lin[:] = to_lin(backdrop)

    def draw(self, tex, x, y, scale, light=LIGHT, alpha=1.0):
        """tex 의 왼쪽 위를 화면의 (x, y) (실수) 에, 텍셀 하나를 scale 화면 px 로. light 는 선형에서 곱하는 색 (None 이면 곱하지 않는다: UI)."""
        xa, xb, i0, i1, fx = _axis(tex.w, scale, x, self.w)
        ya, yb, j0, j1, fy = _axis(tex.h, scale, y, self.h)
        if xa >= xb or ya >= yb:
            return
        fx, fy = fx[None, :, None], fy[:, None, None]
        top, low = tex.data[j0], tex.data[j1]
        px = (top[:, i0] * (1 - fx) + top[:, i1] * fx) * (1 - fy) + (low[:, i0] * (1 - fx) + low[:, i1] * fx) * fy
        a = px[..., 3:] * alpha
        rgb = px[..., :3] if light is None else px[..., :3] * np.asarray(light, np.float32)
        self.lin[ya:yb, xa:xb] = self.lin[ya:yb, xa:xb] * (1 - a) + rgb * a

    def fill(self, box, color, alpha=1.0):
        x0, y0, x1, y1 = [int(round(v)) for v in box]
        self.lin[y0:y1, x0:x1] = self.lin[y0:y1, x0:x1] * (1 - alpha) + to_lin(color) * alpha

    def array(self):
        return np.clip(np.rint(to_srgb(self.lin)), 0, 255).astype(np.uint8)

    def image(self):
        return Image.fromarray(self.array(), "RGB")


def cell_px(screen):
    """그 화면에서 1 칸의 px."""
    return SCREENS[screen][1] / VIEW_CELLS if isinstance(screen, str) else screen / VIEW_CELLS


# ---------- 그림 읽기 ----------

_loaded = {}
OVERRIDE = []                    # 게임 폴더보다 먼저 찾는 폴더들 (--art: 옛 캡처와 견줄 때 그때의 그림을 둔다)


def art(name, folder=VILLAGE_ART):
    """게임 폴더의 그림 한 장 (Texture)."""
    key = (folder, name)
    if key not in _loaded:
        path = next((q for q in (os.path.join(d, name + ".png") for d in OVERRIDE) if os.path.exists(q)), os.path.join(folder, name + ".png"))
        _loaded[key] = Texture(np.asarray(Image.open(path).convert("RGBA")))
    return _loaded[key]


def cat(fur, pose="Stand", flip=False):
    tex = art(f"SPR_CatHero_{fur}_{pose}", HERO_ART)
    return tex.flipped() if flip else tex


def floor_variant(x, y):
    """마루 세 장 가운데 그 칸의 것 (PaintedRegions.VariantIndex: C# 의 % 는 0 쪽으로 버린다)."""
    i = int(math.fmod(int(math.fmod((x * 73856093) ^ (y * 19349663), 7)), 3))
    return i + 3 if i < 0 else i


# ---------- 방 ----------

class Room:
    """방 하나를 Stage 에 쌓는다. origin 은 칸 (0, 0) 의 왼쪽 아래 모서리가 놓일 화면 px (실수), cell 은 1 칸의 화면 px.
    pictures 는 {그림 이름: Texture} 로, 있으면 게임 폴더의 그림 대신 쓴다 (다른 겉선으로 구운 시설과 침대)."""

    def __init__(self, stage, origin, cell, rows=FIRST, pictures=None, light=LIGHT):
        self.s, self.ox, self.oy, self.cell, self.rows, self.light = stage, origin[0], origin[1], cell, rows, light
        self.W, self.H = len(rows[0]), len(rows)
        self.pictures = pictures or {}
        self.things = []

    def picture(self, name):
        return self.pictures.get(name) or art(name)

    def sym(self, x, y):
        return self.rows[self.H - 1 - y][x]

    def px(self, cx, cy):
        """칸 좌표 (왼쪽 아래가 원점, 위가 +) → 화면 px."""
        return self.ox + cx * self.cell, self.oy - cy * self.cell

    def tile(self, tex, x, y):
        """칸 (x, y) 을 채우는 타일 (캔버스가 한 칸)."""
        px, py = self.px(x, y + 1)
        self.s.draw(tex, px, py, self.cell / tex.ppu, self.light)

    def base(self):
        """마루, 벽, 벽의 꾸밈을 그리고 시설과 침대를 줄 세운다 (PaintedRegions.DressIndoor 와 같은 차례)."""
        east, north = self.W - 1, self.H - 1
        edge = lambda piece: self.picture("SPR_Tile_HomeEdge_" + piece)
        later = []
        for y in range(self.H + 1):
            for x in range(self.W):
                side = x in (0, east)
                if y == self.H:
                    later.append((edge("NW" if x == 0 else "NE") if side else self.picture("SPR_Tile_HomeWallTop"), x, y))
                elif side:
                    later.append((edge(("SW" if x == 0 else "SE") if y == 0 else ("W" if x == 0 else "E")), x, y))
                elif y == 0:
                    later.append((self.picture("SPR_Tile_HomeEdge_Door") if self.sym(x, y) == "1" else edge("S"), x, y))
                elif y == north:
                    self.tile(self.picture("SPR_Tile_HomeWall" + ("_B" if x % 3 == 2 else "")), x, y)
                else:
                    self.tile(self.picture("SPR_Tile_HomeFloor" + ("", "_B", "_C")[floor_variant(x, y)]), x, y)
        for t in later:
            self.tile(*t)
        for x, name in WALL_DECOR.items():
            if x < east:
                self.tile(self.picture("SPR_Tile_HomeDecor_" + name), x, north)
        for y in range(self.H):
            for x in range(self.W):
                name = STANDING.get(self.sym(x, y))
                if name:
                    self.stand(self.picture(name), x + 0.5, y, order=0)

    def furniture(self, tex, x, y):
        """가구 층 (타일맵, 정렬 4): 바닥 위이고 서 있는 것들 아래다. base 뒤, flush 앞에 부른다."""
        self.tile(tex, x, y)

    def stand(self, tex, cx, feet_y, order=1, scale=1.0, foot=FOOT):
        """발 피벗의 그림을 줄 세운다: 캔버스 아래 foot 줄 (그림의 px) 이 발이고 (cx, feet_y) 칸 좌표에 선다. 발의 y 가 큰 것부터 그린다."""
        self.things.append((feet_y, order, tex, cx, scale, foot))

    def cat(self, fur, cx, cy, pose="Stand", flip=False):
        """주인공 (256² 그림을 CAT_SCALE 배로, 발이 (cx, cy))."""
        self.stand(cat(fur, pose, flip), cx, cy, scale=CAT_SCALE)

    def flush(self):
        for feet_y, order, tex, cx, scale, foot in sorted(self.things, key=lambda t: (-t[0], t[1])):
            k = scale * self.cell / tex.ppu
            px, py = self.px(cx, feet_y)
            self.s.draw(tex, px - tex.w * k / 2, py - (tex.h - foot * tex.ppu / CELL) * k, k, self.light)
        self.things = []


# ---------- 다른 겉선과 밀도로 굽기 ----------

class _CroppedDilation:
    """scipy.ndimage 와 같되 grey_dilation 은 도형의 둘레에서만 한다. 값은 같고 (빈 곳의 결과는 0 이다) 2배로 구울 때 몇 배 빠르다."""

    def __getattr__(self, name):
        return getattr(ndimage, name)

    @staticmethod
    def grey_dilation(a, footprint):
        ys, xs = np.nonzero(a.any(1))[0], np.nonzero(a.any(0))[0]
        if len(ys) == 0:
            return a.copy()
        r = max(footprint.shape) // 2 + 1
        y0, y1, x0, x1 = max(0, ys[0] - r), min(a.shape[0], ys[-1] + 1 + r), max(0, xs[0] - r), min(a.shape[1], xs[-1] + 1 + r)
        out = np.zeros_like(a)
        out[y0:y1, x0:x1] = ndimage.grey_dilation(a[y0:y1, x0:x1], footprint=footprint)
        return out


mv.ndimage = _CroppedDilation()


def _dense(base, density):
    class Dense(base):
        """게임 px 로 쓴 걸음을 density 배의 캔버스에 굽는다. 겉선은 놓은 뒤에 두르므로 (view) 선의 모양이 늘려서 뭉개지지 않는다."""

        def __init__(self, width, height, outline=None, view=None, source=None):
            ow = outline or mv.load_spec()["village"].get("outline_px", 3.5)
            zoom, dx, dy = view or (1.0, 0.0, 0.0)
            super().__init__(width * density, height * density, ow * density, view=(zoom * density, dx * density, dy * density),
                             source=source or (width, height))
            self.ow = ow
            self.base = height - at.MARGIN - ow - 1 / at.SS
    return Dense


@contextlib.contextmanager
def baked_as(outline=None, density=1):
    """이 안에서 파이프라인이 그리는 그림은 겉선이 outline (칸 100 px 기준의 px. None 이면 spec 의 값), 1 칸이 100 × density px 다."""
    spec = mv.load_spec()
    if outline:
        spec["village"]["outline_px"] = outline
    old = mv.load_spec, at.Painter
    mv.load_spec = lambda: spec
    if density != 1:
        at.Painter = _dense(at.Painter, density)
    try:
        yield
    finally:
        mv.load_spec, at.Painter = old


def tile_of(steps, view=None, flat=False, shadows=None, density=1):
    """가구의 걸음을 타일로 굽는다 (make_furniture.tile 과 같은 그림자). baked_as 안에서 부르면 그 겉선과 밀도다 (density 에 같은 값을 준다)."""
    p = mf.paint(steps, view=view)
    arr = p.finish()
    if flat:
        return arr
    return mf.shadowed(arr, shadows or [mf.shadow_of(mf.placed(p.extent, view), p.ow)], p.line, density)


def _bake(job):
    """한 장을 굽는다. job = (종류, 이름, 겉선, 밀도). 종류: furniture (make_furniture 의 id 나 초안의 이름), station, bed, cover,
    또는 "모듈:함수" (시안의 판이 제 그림을 굽게 한다: 함수(이름, 밀도) 가 baked_as 안에서 불려 RGBA 를 돌려준다)."""
    kind, name, outline, density = job
    with baked_as(outline, density):
        if ":" in kind:
            module, fn = kind.split(":")
            return getattr(importlib.import_module(module), fn)(name, density)
        if kind == "furniture":
            return tile_of(mf.steps_of(name), mf.tile_view(name), name in mf.FLAT, mf.shadows_of(name), density)
        if kind == "station":
            return mh.STATIONS[name][0]()
        if kind == "bed":
            return mh.bed()
        if kind == "cover":
            return mh.bed_cover(mh.home_spec()["sleep"] == "tucked")
    raise ValueError(job)


def _source_print(jobs=()):
    """굽는 코드와 spec 의 지문. 바뀌면 1배로 구운 것을 다시 굽는다. "모듈:함수" 로 굽는 것이 있으면 그 모듈의 파일도 넣는다."""
    import importlib.util
    paths = [os.path.join(HERE, name) for name in ("compose_room.py", "make_furniture.py", "make_home.py", "make_atelier.py", "make_village.py", "spec.json")]
    for module in sorted({job[0].split(":")[0] for job in jobs if ":" in job[0]}):
        found = importlib.util.find_spec(module)
        if found and found.origin:
            paths.append(found.origin)
    h = hashlib.sha256()
    for path in paths:
        with open(path, "rb") as f:
            h.update(f.read())
    return h.hexdigest()[:16]


def _job_name(job):
    kind, name, outline, density = job
    return f"{kind}-{name}-o{outline or 0:g}-d{density}".replace(":", ".").replace("/", ".")


def _bake_cached(args):
    job, cache, stamp = args
    path = os.path.join(cache, f"{_job_name(job)}-{stamp}.npy")
    if os.path.exists(path):
        return job, np.load(path)
    arr = _bake(job)
    os.makedirs(cache, exist_ok=True)
    tmp = f"{path}.{os.getpid()}.tmp.npy"
    np.save(tmp, arr)
    os.replace(tmp, path)
    return job, arr


def bake_many(jobs, cache, workers=4):
    """여러 장을 나눠 굽는다 → {job: Texture}. 구운 것은 cache 폴더에 남긴다 (저장소 밖).
    1배의 것은 굽는 코드의 지문으로, 2배의 것은 같은 겉선으로 1배로 구운 그림의 지문으로 찾는다: 걸음을 고친 그림만 2배로 다시 굽는다."""
    import multiprocessing as mp
    jobs = list(dict.fromkeys(jobs))
    stamp = _source_print(jobs)
    ones = list(dict.fromkeys((k, n, o, 1) for k, n, o, _ in jobs))
    out = {}
    with mp.get_context("spawn").Pool(workers) as pool:
        for job, arr in pool.imap_unordered(_bake_cached, [(j, cache, stamp) for j in ones]):
            out[job] = arr
        dense = [j for j in jobs if j[3] != 1]
        args = [(j, cache, hashlib.sha256(out[(j[0], j[1], j[2], 1)].tobytes()).hexdigest()[:16]) for j in dense]
        for job, arr in pool.imap_unordered(_bake_cached, args):
            out[job] = arr
    return {job: Texture(out[job], CELL * job[3]) for job in jobs}


# ---------- 재기 ----------

def _runs(mask):
    """True 가 이어진 길이들 (가로와 세로)."""
    out = []
    for m in (mask, mask.T):
        d = np.diff(np.concatenate([np.zeros((m.shape[0], 1), np.int8), m.astype(np.int8), np.zeros((m.shape[0], 1), np.int8)], 1), axis=1)
        for row in d:
            out.extend(np.nonzero(row == -1)[0] - np.nonzero(row == 1)[0])
    return np.array(out)


def line_width(rgb, dark=110, longest=14, fine=4):
    """화면에 그려진 그림 (RGB 배열) 의 겉선 두께 (px): 어두운 곳 (밝기 < dark: 선과 면의 가운데쯤이라 번진 선의 반값 폭이 된다) 이 이어진 길이들의 가운데 값.
    px 사이를 fine 으로 나눠 (선형) 재므로 1/fine px 까지 나온다. longest 보다 긴 것 (선을 따라간 것, 검은 눈) 은 뺀다."""
    y = luma(rgb)
    runs = []
    for m in (y, y.T):
        n = m.shape[1]
        xs = np.arange((n - 1) * fine + 1) / fine
        up = np.stack([np.interp(xs, np.arange(n), row) for row in m])
        edges = np.diff(np.pad((up < dark).astype(np.int8), ((0, 0), (1, 1))), axis=1)
        r = (np.nonzero(edges == -1)[1] - np.nonzero(edges == 1)[1]) / fine      # 줄마다 시작과 끝이 같은 차례로 나온다
        runs.append(r[(r <= longest) & (r >= 0.5)])
    runs = np.concatenate(runs)
    return float(np.median(runs)) if len(runs) else 0.0


def edge_width(rgb, low=0.1, high=0.9, span=8):
    """가장자리가 번지는 폭 (px): 밝은 면에서 겉선으로 넘어가는 밝기의 10 % 지점과 90 % 지점 사이의 거리. 가로줄과 세로줄의 모든 넘어감의 가운데 값.
    넘어감은 밝기가 한쪽으로만 내려가는 구간이고, 양 끝의 차가 겉선과 면의 차에 가까운 것만 센다."""
    y = luma(rgb)
    widths = []
    for m in (y, y.T):
        for row in m:
            d = np.diff(row)
            i = 0
            n = len(d)
            while i < n:
                if d[i] < -1.0:
                    j = i
                    while j < n and d[j] < -1.0:
                        j += 1
                    hi, lo = row[i], row[j]
                    if hi - lo > 90 and lo < 90 and j - i <= span:
                        seg = row[i:j + 1]
                        t = (hi - seg) / (hi - lo)
                        pos = np.interp([low, high], t, np.arange(len(seg)))
                        widths.append(pos[1] - pos[0])
                    i = j
                else:
                    i += 1
    return float(np.median(widths)) if widths else 0.0


def on_floor(tex, cell, scale=1.0, pad=0.25, phase=(0.0, 0.0), floor=None):
    """그림 한 장을 마루색 바탕에 그 화면의 크기로 그린 RGB 배열 (재는 데 쓴다). phase 는 화면 px 의 어긋남 (0–1)."""
    floor = floor or mh.home_spec()["interiors"][mh.home_spec()["interior"]]["floor"]
    k = scale * cell / tex.ppu
    m = int(round(pad * cell))
    s = Stage(int(math.ceil(tex.w * k)) + 2 * m + 1, int(math.ceil(tex.h * k)) + 2 * m + 1, floor)
    s.lin[:] = to_lin(floor) * np.asarray(LIGHT, np.float32)
    s.draw(tex, m + phase[0], m + phase[1], k)
    return s.array()


# ---------- 명령줄 ----------

def build_room(screen, origin=None, rows=FIRST, outline=None, density=1, cache=None, placed=CAPTURE_ROOM, cats=None, workers=4):
    """화면 하나의 방 (Stage). origin 을 주지 않으면 방을 화면 가운데에 둔다. placed 는 [(가구 id, 칸 x, 칸 y)], cats 는 [(털, x, y)]."""
    w, h = SCREENS[screen]
    cell = cell_px(screen)
    pictures, tiles = {}, {}
    if outline or density != 1:
        jobs = [("furniture", n, outline, density) for n, _, _ in placed] + [("station", n, outline, density) for n in mh.STATIONS] \
            + [("bed", "SPR_HomeBed_Default", outline, density)]
        baked = bake_many(jobs, cache, workers)
        for (kind, name, _, _), tex in baked.items():
            (tiles if kind == "furniture" else pictures)[name] = tex
    stage = Stage(w, h)
    if origin is None:
        origin = (round((w - len(rows[0]) * cell) / 2), round(h - (h - (len(rows) + 0.5) * cell) / 2))
    room = Room(stage, origin, cell, rows, pictures)
    room.base()
    for name, x, y in placed:
        room.furniture(tiles.get(name) or art(mf.TILE_PREFIX + name), x, y)
    for fur, x, y in cats or [(FURS[0], CAPTURE_CAT[0] + 0.5, CAPTURE_CAT[1] + 0.5)]:
        room.cat(fur, x, y)
    room.flush()
    return stage, room


def fit_origin(capture, screen, window, guess=None):
    """캡처와 가장 잘 맞는 origin (실수 px) 을 찾는다. window 는 견줄 칸의 범위 (x0, y0, x1, y1: 칸 좌표). 돌려주는 것: (origin, 평균 차)."""
    cap = np.asarray(capture.convert("RGB"), np.float32)
    w, h = SCREENS[screen]
    cell = cell_px(screen)

    def loss(origin):
        stage, room = build_room(screen, origin)
        x0, y1 = room.px(window[0], window[1])
        x1, y0 = room.px(window[2], window[3])
        box = (slice(max(0, int(y0)), min(h, int(y1))), slice(max(0, int(x0)), min(w, int(x1))))
        return float(np.abs(stage.array()[box].astype(np.float32) - cap[box]).mean())

    if guess is None:                                                         # 마루의 왼쪽 아래 모서리 (칸 (1, 1)) 를 캡처에서 찾는다
        floor = np.array(mh.screen(mh.home_spec()["interiors"][mh.home_spec()["interior"]]["floor"]))
        is_floor = np.abs(cap - floor).sum(2) < 24
        xs, ys = np.nonzero(is_floor.sum(0) > h * 0.3)[0], np.nonzero(is_floor.sum(1) > w * 0.2)[0]
        guess = (xs[0] - cell, ys[-1] + 1 + cell)
    best = (loss(guess), guess)
    step = 2.0
    while step >= 0.05:
        moved = False
        for dx, dy in ((step, 0), (-step, 0), (0, step), (0, -step)):
            o = (best[1][0] + dx, best[1][1] + dy)
            v = loss(o)
            if v < best[0] - 1e-4:
                best, moved = (v, o), True
        if not moved:
            step /= 2
    return best[1], best[0]


# 전부 놓은 방의 캡처에서 HUD 와 조이스틱이 어느 화면에서도 덮지 않는 칸들 (x0, y0, x1, y1)
VERIFY_CELLS = {"소나무": (7, 5, 8, 6), "어항": (6, 4, 7, 5), "화분": (6, 2, 7, 3), "화덕의 아래": (6, 6, 7, 6.6), "빈 마루": (3, 4, 5, 5)}
VERIFY_FIT = (6, 2, 8, 6)


def verify(capture_path, screen, out_dir):
    """실제 캡처와 합성을 같은 자리에서 견준다: 맞춘 origin, 칸마다의 차 (평균, 가장 다른 채널의 99 %), 나란히 놓은 그림 (왼쪽 캡처, 오른쪽 합성. 아래는 3배)."""
    capture = Image.open(capture_path).convert("RGB")
    if capture.size != SCREENS[screen]:
        raise ValueError(f"캡처 {capture.size} 가 화면 {screen} {SCREENS[screen]} 과 다르다")
    origin, _ = fit_origin(capture, screen, VERIFY_FIT)
    stage, room = build_room(screen, origin)
    cap, mine = np.asarray(capture, np.float32), stage.array().astype(np.float32)

    def box(x0, y0, x1, y1):
        (ax, by), (bx, ay) = room.px(x0, y0), room.px(x1, y1)
        return int(ax), int(ay), int(bx), int(by)
    report = {}
    for label, cells in VERIFY_CELLS.items():
        x0, y0, x1, y1 = box(*cells)
        diff = np.abs(cap[y0:y1, x0:x1] - mine[y0:y1, x0:x1])
        report[label] = (float(diff.mean()), float(np.percentile(diff.max(2), 99)))
    wide, near = box(5.7, 3.7, 8.0, 6.7), box(6.0, 4.0, 7.0, 5.0)
    a, b = capture.crop(wide), stage.image().crop(wide)
    za, zb = [im.crop(near).resize(((near[2] - near[0]) * 3, (near[3] - near[1]) * 3), Image.NEAREST) for im in (capture, stage.image())]
    sheet = Image.new("RGB", (max(a.width, za.width) * 2 + 30, a.height + za.height + 30), (255, 250, 240))
    for im, at_xy in ((a, (10, 10)), (b, (a.width + 20, 10)), (za, (10, a.height + 20)), (zb, (za.width + 20, a.height + 20))):
        sheet.paste(im, at_xy)
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, f"verify-{screen}.png")
    sheet.save(path)
    return origin, report, path


def selftest():
    """이 도구의 굽는 길 (baked_as, 둘레만 부풀리기) 이 게임 폴더의 그림과 같은 바이트를 내는지 본다."""
    bad = []
    jobs = [("furniture", n, None, 1) for n in mf.IDS] + [("station", n, None, 1) for n in mh.STATIONS] + [("bed", "SPR_HomeBed_Default", None, 1)]
    for job in jobs:
        name = mf.TILE_PREFIX + job[1] if job[0] == "furniture" else job[1]
        want = np.asarray(Image.open(os.path.join(VILLAGE_ART, name + ".png")).convert("RGBA"))
        got = _bake(job)
        seen = want[..., 3] > 0
        if got.shape != want.shape or not np.array_equal(got[..., 3], want[..., 3]) or not np.array_equal(got[seen], want[seen]):
            bad.append(name)
    return len(jobs), bad


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", help="그림을 둘 폴더 (저장소 밖)")
    ap.add_argument("--screen", action="append", choices=sorted(SCREENS), help="화면 (여러 번 줄 수 있다). 없으면 넷 다")
    ap.add_argument("--outline", type=float, help="집 안의 서 있는 것의 겉선 (칸 100 px 기준의 px). 없으면 게임 폴더의 그림")
    ap.add_argument("--density", type=int, default=1, help="굽는 밀도 (2 면 1 칸 = 200 px)")
    ap.add_argument("--verify", help="같은 화면의 실제 캡처 (FurnitureCaptureTests 의 room). --screen 하나와 함께 준다")
    ap.add_argument("--selftest", action="store_true", help="굽는 길이 게임 폴더의 그림과 같은지 본다")
    ap.add_argument("--art", action="append", default=[], help="게임 폴더보다 먼저 찾을 그림 폴더 (캡처를 찍던 때의 그림과 견줄 때)")
    ap.add_argument("--workers", type=int, default=4)
    a = ap.parse_args(argv)
    OVERRIDE.extend(a.art)
    if a.selftest:
        count, bad = selftest()
        print(f"{count} 장 가운데 다른 것 {len(bad)}: {bad}")
        return 1 if bad else 0
    if not a.out:
        ap.error("--out 을 준다")
    out = os.path.abspath(a.out)
    if os.path.commonpath([out, REPO]) == REPO:
        ap.error("시안은 저장소 밖에 쓴다")
    os.makedirs(out, exist_ok=True)
    screens = a.screen or list(SCREENS)
    if a.verify:
        if len(screens) != 1:
            ap.error("--verify 는 --screen 하나와 함께 준다")
        origin, report, path = verify(a.verify, screens[0], out)
        print(f"{screens[0]}: origin ({origin[0]:.2f}, {origin[1]:.2f}) px, 칸 {cell_px(screens[0]):g} px")
        for label, (mean, p99) in report.items():
            print(f"  {label}: 평균 차 {mean:.2f}, 가장 다른 채널의 99 % {p99:.0f} (0–255)")
        print(path)
        return 0
    for screen in screens:
        stage, _ = build_room(screen, outline=a.outline, density=a.density, cache=os.path.join(out, ".bake"), workers=a.workers)
        path = os.path.join(out, f"room-{screen}" + (f"-o{a.outline:g}" if a.outline else "") + (f"-d{a.density}" if a.density != 1 else "") + ".png")
        stage.image().save(path)
        print(path)
    return 0


if __name__ == "__main__":
    sys.exit(main())
