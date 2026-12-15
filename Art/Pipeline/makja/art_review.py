"""검수용 합성: 1170×2532 (19.5:9) 와 2048×2732 (iPad) 화면처럼 맵·고양이·HUD 를 얹어 본다. 게임에는 들어가지 않는다.

  python art_review.py OUT_DIR [Alley,Rooftop,Market,Living]
고양이 그림은 저장소에 있는 것을 읽기만 한다 (CatVillage 의 Painted/Cats, 옮겨지면 com.catgames.cats).
"""
import glob
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

from art_kit import ART, INK, ROOT, font_path, rgb


def cat(name):
    for pat in ("Shared/com.catgames.cats/Runtime/Art/**/", "Games/CatVillage/Assets/_Project/Art/Painted/Cats/**/"):
        hit = sorted(glob.glob(os.path.join(ROOT, pat, f"SPR_Cat{name}.png"), recursive=True))
        if hit:
            return Image.open(hit[0]).convert("RGBA")
    raise SystemExit(f"고양이 그림이 없다: {name}")


class View:
    def __init__(self, w, h, bottom, span=None):
        self.w, self.h = w, h
        self.span = span or max(8 * h / w, 15)
        self.k = h / self.span           # 화면 px / u
        self.y0 = bottom
        self.im = Image.new("RGB", (w, h), (60, 56, 66))
        self.info = {r["name"]: r for r in json.load(open(os.path.join(ART, "MakjaArt.json"), encoding="utf-8"))["sprites"]}
        self.cache = {}
        self.queue = []

    def load(self, name):
        if name not in self.cache:
            self.cache[name] = Image.open(os.path.join(ART, self.info[name]["group"], name + ".png")).convert("RGBA")
        return self.cache[name]

    def sx(self, x):
        return self.w / 2 + x * self.k

    def sy(self, y):
        return self.h - (y - self.y0) * self.k

    def _paste(self, im, px, py):
        self.im.paste(im, (int(round(px)), int(round(py))), im)

    def spr(self, name, x, y, s=1.0, flip=False, rot=0, im=None, pivot=None, sq=1.0):
        """월드 좌표에 그림 하나 (피벗이 그 자리)."""
        src = im or self.load(name)
        px, py = pivot or self.info[name]["pivot"]
        k = self.k / 100 * s
        w, h = src.width * k, src.height * k * sq
        o = src.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS)
        if flip:
            o, px = o.transpose(Image.FLIP_LEFT_RIGHT), 1 - px
        if rot:
            o = o.rotate(rot, Image.BICUBIC, expand=True)
            self._paste(o, self.sx(x) - o.width / 2, self.sy(y) - o.height / 2)
        else:
            self._paste(o, self.sx(x) - w * px, self.sy(y) - h * (1 - py))

    def wide(self, name, x0, x1, y, pivot_y=None):
        """가로로 되풀이해 늘인 조각 (SpriteRenderer 의 Tiled 처럼). x0..x1 을 채운다."""
        src, r = self.load(name), self.info[name]
        l, _, rr, _ = r.get("border", [0, 0, 0, 0])
        n = max(int(round((x1 - x0) * 100)), l + rr)
        out = Image.new("RGBA", (n, src.height))
        mid = src.crop((l, 0, src.width - rr, src.height))
        x = l
        while x < n - rr:
            out.paste(mid.crop((0, 0, min(mid.width, n - rr - x), mid.height)), (x, 0))
            x += mid.width
        out.paste(src.crop((0, 0, l, src.height)), (0, 0))
        if rr:
            out.paste(src.crop((src.width - rr, 0, src.width, src.height)), (n - rr, 0))
        self.spr(name, (x0 + x1) / 2, y, im=out, pivot=(0.5, r["pivot"][1] if pivot_y is None else pivot_y))

    def fill(self, name, x0, x1, y0, y1):
        """바닥을 되풀이해 채운다."""
        src = self.load(name)
        w, h = src.width / 100, src.height / 100
        n = Image.new("RGBA", (round((x1 - x0) * 100), round((y1 - y0) * 100)))
        for x in range(0, n.width, src.width):
            for y in range(n.height - src.height, -src.height, -src.height):
                n.paste(src, (x, y))
        self.spr(name, x0, y0, im=n, pivot=(0, 0))

    def sides(self, names, y0=-12, y1=96):
        y, i = y0, 0
        while y < y1:
            if y + 6 > self.y0 and y < self.y0 + self.span:
                self.spr(names[i % len(names)], -3.5, y, pivot=(1, 0))
                self.spr(names[(i + 1) % len(names)], 3.5, y, pivot=(0, 0), im=self.load(names[(i + 1) % len(names)]).transpose(Image.FLIP_LEFT_RIGHT))
            y, i = y + 6, i + 1

    # 깊이 순서로 그리는 것 (y 가 작을수록 앞)
    def at(self, y, fn):
        self.queue.append((y, len(self.queue), fn))

    def flush(self):
        for _, _, fn in sorted(self.queue, key=lambda q: (-q[0], q[1])):
            fn()
        self.queue = []

    def add(self, name, x, y, **kw):
        self.at(y, lambda: self.spr(name, x, y, **kw))

    def cat(self, name, x, y, team, flip=False, flag=False, me=False, grit=None, extra=None, rot=0, s=1.0):
        im = cat(name)

        def draw():
            fy = y - 0.36  # 발은 충돌 원의 가운데보다 아래
            self.spr("SPR_Shadow_Cat", x, fy)
            if grit == 3:
                self.spr("SPR_Grit_Aura", x, fy + 0.8)
            self.spr("SPR_TeamRing_" + team, x, fy)
            if rot:
                self.spr(None, x, y + 0.2, im=im, pivot=(0.5, 0.35), rot=rot, s=s)
            else:
                self.spr(None, x, fy - 0.04, im=im, pivot=(0.5, 4 / 256), flip=flip, s=s)
            if extra:
                self.spr(extra, x, fy - 0.05)
            top = fy - 0.04 + (252 - im.getbbox()[1]) / 100 * s
            if flag:
                self.spr("SPR_FishFlag_A", x + 0.02, top - 0.3)
            if grit is not None:
                for i in range(3):
                    self.spr("SPR_Grit_Full" if i < grit else "SPR_Grit_Empty", x - 0.95 + 0.0, fy + 0.62 + i * 0.4)
            if me:
                self.spr("SPR_PlayerArrow_Idle", x - (0.4 if flag else 0), top + 0.08)
        self.at(y, draw)

    def text(self, s, x, y, size, color=INK, anchor="mm", stroke=0, stroke_fill=None):
        ImageDraw.Draw(self.im).text((x, y), s, font=ImageFont.truetype(font_path(), int(size)), fill=rgb(color), anchor=anchor,
                                     stroke_width=stroke, stroke_fill=stroke_fill)


def nine(v, name, x, y, w, h):
    """9조각으로 늘인 UI 그림 (화면 px)."""
    src, (l, b, r, t) = v.load(name), v.info[name]["border"]
    out = Image.new("RGBA", (w, h))
    xs, ys = [(0, l, 0, l), (l, src.width - r, l, w - r), (src.width - r, src.width, w - r, w)], \
             [(0, t, 0, t), (t, src.height - b, t, h - b), (src.height - b, src.height, h - b, h)]
    for a0, a1, b0, b1 in xs:
        for c0, c1, d0, d1 in ys:
            if b1 > b0 and d1 > d0 and a1 > a0 and c1 > c0:
                out.paste(src.crop((a0, c0, a1, c1)).resize((b1 - b0, d1 - d0), Image.BILINEAR), (b0, d0))
    v._paste(out, x, y)


def hud(v, run=True, icon="SPR_Icon_Cucumber", caption="막았습니다! 이 골목에는 주인이 있습니다.", clock="17.42", prog=0.42, defs=(0.5, 0.62)):
    W, H = v.w, v.h
    top = 141 if H / W > 2 else 60
    badge = "SPR_RoleBadge_Run" if run else "SPR_RoleBadge_Block"
    nine(v, badge, 30, top + 14, 330, 108)
    v.text("달리기" if run else "막기", 226, top + 68, 50)
    nine(v, "SPR_Clock_Plate", W // 2 - 160, top + 8, 320, 124)
    v.text(clock, W / 2, top + 66, 78)
    v._paste(v.load("SPR_PauseButton_Normal"), W - 178, top - 4)
    nine(v, "SPR_Caption_Strip", 120, top + 158, W - 240, 104)
    v.text(caption, W / 2, top + 210, 46, "#fff6e3")
    bx, by, bh = 24, top + 340, 900
    nine(v, "SPR_ProgressBar_Frame", bx, by, 44, bh)
    nine(v, "SPR_ProgressBar_Fill", bx + 10, int(by + bh * (1 - prog)), 24, int(bh * prog) - 10)
    for i in range(1, 6):
        v._paste(v.load("SPR_ProgressBar_Tick"), bx, by + bh * (1 - i / 6) - 7)
    v._paste(v.load("SPR_ProgressBar_Finish"), bx - 14, by - 46)
    for n, p in (("Ghost", prog + 0.13), ("Enemy", defs[0] + 0.02), ("Enemy", defs[1] + 0.06), ("Runner", prog)):
        v._paste(v.load("SPR_ProgressMarker_" + n), bx + 42, by + bh * (1 - p) - 36)
    v._paste(v.load("SPR_Stick_Base"), 150, H - 590)
    v._paste(v.load("SPR_Stick_Knob"), 285, H - 560)
    v._paste(v.load("SPR_ShoveButton_ChargeTrack"), W - 382, H - 520)
    v._paste(v.load("SPR_ShoveButton_Normal"), W - 350, H - 484)
    v._paste(v.load("SPR_PropButton_Normal"), W - 560, H - 660)
    ic = v.load(icon)
    v._paste(ic, W - 560 + 38, H - 660 + 30)
    v._paste(v.load("SPR_UseDot_On"), W - 560 + 62, H - 466)
    v._paste(v.load("SPR_UseDot_Off"), W - 560 + 108, H - 466)


def sticker(v, kind, x, y, s, size):
    v.spr("SPR_WordSticker_" + kind, x, y)
    v.text(s, v.sx(x), v.sy(y) - 4, size)


# ---------- 맵마다의 장면 ----------

def choke(v, wall, y, gaps, boxes=(), post="SPR_Gap_Post", number=None, decor=()):
    """길목 하나: 벽 조각을 틈 사이에 늘이고, 틈 양옆에 기둥, 바닥에 빗금."""
    edge = -3.5
    walls = []
    for c, w in sorted(list(gaps) + [b[:2] for b in boxes]):
        if c - w / 2 - edge > 0.05:
            walls.append((edge, c - w / 2))
        edge = c + w / 2
    if 3.5 - edge > 0.05:
        walls.append((edge, 3.5))
    base = y - 0.4
    for c, w in gaps:
        v.wide("SPR_Gap_Mark", c - w / 2, c + w / 2, y)
    for x0, x1 in walls:
        v.at(base, lambda x0=x0, x1=x1: v.wide(wall, x0, x1, base))
    for c, w, st in boxes:
        v.add(f"SPR_AlleyBoxPile_{st}", c, base if st < 3 else y)
    if post:
        for c, w in gaps:
            for e in (c - w / 2, c + w / 2):
                v.add(post, e, base - 0.001)
    if number:
        x0, x1 = max(walls, key=lambda q: q[1] - q[0])
        v.at(base - 0.002, lambda: v.spr(f"SPR_ChokeNumber_{number}", (x0 + x1) / 2, base + 0.46))
    for n, x, dy in decor:
        v.at(base - 0.01 + min(dy, 0) * 0.01, lambda n=n, x=x, dy=dy: v.spr(n, x, base + dy))


def alley(v, sides=("SPR_AlleySide_A", "SPR_AlleySide_B", "SPR_AlleySide_C")):
    v.fill("SPR_AlleyGround_A", -3.5, 3.5, 10.5, 24.5)
    v.fill("SPR_AlleyGround_B", -3.5, 3.5, 24.5, 35)
    v.fill("SPR_AlleyGround_A", -3.5, 3.5, 35, 49)
    for y in (24.5, 35):
        v.wide("SPR_AlleyGround_Seam", -3.5, 3.5, y)
    for n, x, y in (("ChalkFish", -1.6, 20.9), ("CrackA", 2.0, 22.2), ("Manhole", 1.8, 27.6), ("ChalkArrow", 0.0, 22.2), ("Drain", -2.6, 30.8),
                    ("Puddle", -1.9, 26.3), ("PawPrints", 2.4, 31.5), ("Patch", -1.9, 39), ("CrackB", 1.5, 38.4)):
        v.spr("SPR_AlleyDecal_" + n, x, y)
    v.sides(sides)
    choke(v, "SPR_AlleyChoke_Wall", 24, [(0, 2.6)], [(-2.5, 1.6, 2)], number=2,
          decor=(("SPR_Alley_Poster_A", 1.9, 0.45), ("SPR_Alley_TrashCan", 3.1, -0.05)))
    choke(v, "SPR_AlleyChoke_Wall", 36, [(-2.2, 2.0), (1.6, 2.4)], number=3, decor=(("SPR_Alley_FlowerPot_A", 3.2, -0.05),))
    for n, x, y in (("TrashBag", 3.35, 21.4), ("FlowerPot_B", -3.3, 28.6), ("Pallet", 3.3, 29.6), ("FlowerPot_A", 3.4, 33.0), ("TrashCan", -3.4, 33.6)):
        v.add("SPR_Alley_" + n, x, y)


def cast(v, y, runner=("Hero_CheeseTabby_Walk", -0.5)):
    """깃발 고양이와 막는 둘, 날아가는 하나, 소품 몇."""
    v.cat(runner[0], runner[1], y, "Ally", flag=True, me=True, grit=2)


def scene_alley(out):
    v = View(1170, 2532, 19.2)
    alley(v)
    v.cat("Hero_CheeseTabby_Walk", -0.4, 25.5, "Ally", flag=True, me=True, grit=2)
    v.cat("Nabi_Stand", 0.9, 28.4, "Enemy")
    v.cat("Kkami_Stand", -2.1, 34.7, "Enemy")
    v.cat("Mochi_Stand", 2.2, 22.4, "Ally")
    v.add("SPR_Cucumber_Idle", 1.7, 34.9)
    v.add("SPR_Yarn_Ball", -2.2, 30.0)
    v.add("SPR_Spring_Idle", -2.4, 21.6)
    v.flush()
    sticker(v, "Puff", 2.2, 30.4, "휙", 84)
    hud(v)
    v.im.save(os.path.join(out, "alley_run.png"))

    # 부딪치는 순간과 색이 어두운 고양이
    v = View(1170, 2532, 31.0)
    alley(v)
    v.add("SPR_AlleyBoxPile_3", 2.2, 48)
    v.cat("Kkami_Walk", -2.0, 37.3, "Ally", flag=True, me=True, grit=3)
    v.cat("Mochi_Sleep", 0.5, 39.9, "Enemy", rot=40)
    v.cat("Nabi_Walk", 2.0, 34.0, "Enemy", extra=None)
    v.cat("Hero_GreyTabby_Stand", 0.2, 42.2, "Enemy", extra="SPR_Box_Worn")
    v.flush()
    v.spr("SPR_HitStar_Big", -0.9, 38.6)
    v.spr("SPR_Dust_1", -2.6, 36.4)
    sticker(v, "Burst", 0.9, 41.6 - 0.9, "퍽!", 96)
    hud(v, False, "SPR_Icon_Box", "날아갑니다. 생각보다 멀리 갑니다.", "08.15", 0.55, (0.6, 0.7))
    v.im.save(os.path.join(out, "alley_hit.png"))

    # 결승과 iPad 폭
    v = View(2048, 2732, 63.2)
    v.fill("SPR_AlleyGround_B", -3.5, 3.5, 56, 63)
    v.fill("SPR_AlleyGround_A", -3.5, 3.5, 63, 80.5)
    v.sides(("SPR_AlleySide_A", "SPR_AlleySide_B", "SPR_AlleySide_C"))
    v.wide("SPR_Alley_FinishLine", -3.5, 3.5, 72)
    choke(v, "SPR_AlleyChoke_Wall", 60, [(-1.9, 2.2), (1.9, 2.2)], number=5)
    v.spr("SPR_AlleyDecal_ChalkArrow", 0, 66)
    v.cat("Hero_Tuxedo_Walk", 0.3, 71.0, "Ally", flag=True, me=True, grit=0)
    v.cat("Mochi_Happy", -1.8, 73.2, "Ally")
    v.cat("Nabi_Walk", 1.8, 67.3, "Enemy")
    v.add("SPR_FinishArch_Post", -3.5, 71.8)
    v.add("SPR_FinishArch_Post", 3.5, 71.8)
    v.at(71.7, lambda: v.spr("SPR_FinishArch_Banner", 0, 74.5))
    v.flush()
    for i, (x, y) in enumerate(((-2.2, 71.0), (-0.9, 72.3), (1.4, 71.3), (2.5, 70.1), (-2.9, 69.2), (0.9, 73.0))):
        v.spr(("SPR_Confetti_FishBone", "SPR_Confetti_Pink", "SPR_Confetti_Mint")[i % 3], x, y, rot=i * 47 + 10)
    hud(v, True, "SPR_Icon_Vacuum", "들어옵니다! 생선 깃발이 골목 끝에 닿았습니다!", "24.08", 0.9, (0.8, 0.82))
    v.im.save(os.path.join(out, "alley_finish_ipad.png"))


SCENES = {"Alley": scene_alley}


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    try:
        sys.modules["art_review"] = sys.modules[__name__]
        import art_review_maps
        SCENES.update(art_review_maps.SCENES)
    except ImportError:
        pass
    for n in (sys.argv[2].split(",") if len(sys.argv) > 2 else list(SCENES)):
        SCENES[n](out)


if __name__ == "__main__":
    main()
