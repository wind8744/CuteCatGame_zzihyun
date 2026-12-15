"""UI: 크림색 바탕에 산호색 강조 하나. 1 px = 1170×2532 화면의 1 px (3 px = 1 pt)."""
from art_alley import CREAM, fish_body, little_fish, paw
from art_kit import Art, INK, OL, THIN, blob, curve, ell, mix, rect, sprite, star
from art_props import ALLY, ALLY_L, CORAL, CORAL_D, CORAL_L, ENEMY, ENEMY_L, GOLD, flag

CREAM_D = "#e9d8bc"   # 크림의 그늘 (단추의 두께, 줄)
GREY, GREY_D = "#cfc8c4", "#aaa19f"
UOL = 6.0             # 화면 단추의 먹선 (2 pt)


def round_button(a, cx, cy, r, face, edge, pressed=False, depth=12):
    """두께가 있는 둥근 단추. 눌리면 두께가 사라지고 그만큼 내려간다."""
    dy = depth - 2 if pressed else 0
    if not pressed:
        a.put(a.shape(ell(cx, cy, r), rect(cx - r, cy, cx + r, cy + depth), ell(cx, cy + depth, r)), edge, UOL)
    a.put(a.shape(ell(cx, cy + dy, r)), face, UOL)
    return cy + dy


def shove_icon(a, cx, cy, s, pad="#ffffff", ink=INK):
    """앞으로 뻗은 발바닥과 밀어내는 선 셋."""
    for dx, dy, deg in ((-62, -30, -28), (0, -66, 0), (62, -30, 28)):
        a.push(cx + dx * s, cy + dy * s, deg)
        a.lines([(0, 10 * s), (0, -14 * s)], 13 * s, ink)
        a.lines([(0, 10 * s), (0, -14 * s)], 6 * s, CREAM)
        a.pop()
    arm = a.put(a.shape(curve([(cx - 46 * s, cy + 4 * s), (cx - 34 * s, cy - 34 * s), (cx, cy - 46 * s), (cx + 34 * s, cy - 34 * s), (cx + 46 * s, cy + 4 * s), (cx + 34 * s, cy + 34 * s), (cx + 26 * s, cy + 66 * s), (cx - 26 * s, cy + 66 * s), (cx - 34 * s, cy + 34 * s)], closed=True)), pad, 5.4 * s + 1)
    paw(a, cx, cy + 4 * s, 30 * s, CORAL_D)
    return arm


def shove(state):
    def make():
        a = Art(276, 290, seed=201, wob=0.6)
        face, edge = {"Normal": (CORAL, CORAL_D), "Pressed": (CORAL_D, CORAL_D), "Cooldown": (GREY, GREY_D)}[state]
        cy = round_button(a, 138, 134, 126, face, edge, state == "Pressed", 16)
        a.lines(ell(138, cy, 110), 5, mix(face, "#ffffff", 0.45), closed=True)
        shove_icon(a, 138, cy + 8, 1.08, CREAM if state != "Cooldown" else "#efeae6")
        return a
    return make


for _s in ("Normal", "Pressed", "Cooldown"):
    sprite(f"SPR_ShoveButton_{_s}", "UI")(shove(_s))


@sprite("SPR_ShoveButton_ChargeRing", "UI")
def charge_ring():
    """모아 치기 고리: 단추 둘레를 채운다 (Image 의 Radial 360). 단추보다 크다."""
    a = Art(340, 340, wob=0)
    a.lines(ell(170, 170, 154, n=120), 26, INK, closed=True)
    a.lines(ell(170, 170, 154, n=120), 15, GOLD, closed=True)
    return a


@sprite("SPR_ShoveButton_ChargeTrack", "UI")
def charge_track():
    a = Art(340, 340, wob=0)
    a.lines(ell(170, 170, 154, n=120), 22, INK, closed=True, alpha=0.28)
    return a


def prop(state):
    def make():
        a = Art(204, 216, seed=202, wob=0.6)
        face, edge = (CREAM, CREAM_D) if state != "Empty" else (GREY, GREY_D)
        cy = round_button(a, 102, 98, 92, face if state != "Pressed" else CREAM_D, edge, state == "Pressed", 12)
        a.lines(ell(102, cy, 79), 4, CORAL_L if state != "Empty" else "#ddd7d3", closed=True)
        return a
    return make


for _s in ("Normal", "Pressed", "Empty"):
    sprite(f"SPR_PropButton_{_s}", "UI")(prop(_s))


def use_dot(on):
    def make():
        a = Art(36, 36, wob=0)
        a.put(a.shape(ell(18, 18, 12.5)), CORAL if on else CREAM, 5)
        return a
    return make


sprite("SPR_UseDot_On", "UI")(use_dot(True))
sprite("SPR_UseDot_Off", "UI")(use_dot(False))


def pause(pressed):
    def make():
        a = Art(150, 158, seed=203, wob=0.4)
        cy = round_button(a, 75, 72, 64, CREAM if not pressed else CREAM_D, CREAM_D, pressed, 10)
        for x in (58, 92):
            a.flat(a.shape(rect(x - 8, cy - 25, x + 8, cy + 25, 6)), INK)
        return a
    return make


sprite("SPR_PauseButton_Normal", "UI")(pause(False))
sprite("SPR_PauseButton_Pressed", "UI")(pause(True))


# ---------- 스틱 ----------

@sprite("SPR_Stick_Base", "UI")
def stick_base():
    """스틱 바탕: 반투명 크림 원과 네 방향 표시. 골목이 비쳐 보인다."""
    a = Art(360, 360, wob=0)
    a.flat(a.shape(ell(180, 180, 172, n=120)), CREAM, 0.34)
    a.lines(ell(180, 180, 168, n=120), 8, INK, closed=True, alpha=0.55)
    for d in range(4):
        a.push(180, 180, d * 90)
        a.flat(a.shape([(0, -146), (20, -120), (-20, -120)], r=3), INK, 0.5)
        a.pop()
    return a


@sprite("SPR_Stick_Knob", "UI")
def stick_knob():
    a = Art(160, 160, seed=204, wob=0.4)
    a.put(a.shape(ell(80, 80, 72)), CREAM, UOL)
    a.lines(ell(80, 80, 58), 4, CREAM_D, closed=True)
    paw(a, 80, 84, 34, CORAL)
    return a


@sprite("SPR_Stick_Hint", "UI")
def stick_hint():
    """처음 몇 판에만 보이는 옅은 고리 (토막 여덟)."""
    a = Art(360, 360, wob=0)
    for i in range(8):
        a.flat(a.line(ell(180, 180, 160, 160, 14, i * 45 + 8, i * 45 + 37), 10), CREAM, 0.6)
    return a


# ---------- 판과 단추 (9조각) ----------

def nine(w, h, r, face, edge=None, depth=0, ol=UOL, inner=None):
    a = Art(w, h, wob=0)
    p = ol * 0.6 + 1
    if edge:
        a.put(a.shape(rect(p, p, w - p, h - p, r)), edge, ol)
    m = a.put(a.shape(rect(p, p, w - p, h - p - depth, r)), face, ol)
    if inner:
        a.lines(rect(p + 13, p + 13, w - p - 13, h - p - depth - 13, max(r - 12, 4)), 4, inner, closed=True)
    return a


sprite("SPR_Panel_Main", "UI", border=(56, 64, 56, 56))(lambda: nine(144, 152, 44, CREAM, CREAM_D, 10, inner=CORAL_L))
sprite("SPR_Panel_Inner", "UI", border=(32, 32, 32, 32))(lambda: nine(80, 80, 24, "#fffdf6", ol=4))
sprite("SPR_Panel_Dim", "UI", border=(8, 8, 8, 8))(lambda: _dim())
sprite("SPR_WideButton_Primary", "UI", border=(56, 60, 56, 52))(lambda: nine(144, 136, 48, CORAL, CORAL_D, 12))
sprite("SPR_WideButton_PrimaryPressed", "UI", border=(56, 60, 56, 52))(lambda: _pressed(CORAL_D))
sprite("SPR_WideButton_Secondary", "UI", border=(56, 60, 56, 52))(lambda: nine(144, 136, 48, CREAM, CREAM_D, 12))
sprite("SPR_WideButton_SecondaryPressed", "UI", border=(56, 60, 56, 52))(lambda: _pressed(CREAM_D))


def _dim():
    """창 뒤의 어둠 (반투명 먹색 한 장)."""
    a = Art(32, 32, wob=0)
    a.flat(a.shape(rect(-10, -10, 42, 42)), INK, 0.5)
    return a


def _pressed(c):
    a = Art(144, 136, wob=0)
    p = UOL * 0.6 + 1
    a.put(a.shape(rect(p, p + 10, 144 - p, 136 - p, 48)), c, UOL)
    return a


@sprite("SPR_Clock_Plate", "UI", border=(64, 40, 64, 40))
def clock_plate():
    return nine(168, 120, 50, CREAM, CREAM_D, 8, inner=None)


@sprite("SPR_Caption_Strip", "UI", border=(40, 30, 40, 30))
def caption():
    """중계 자막 띠: 반투명 먹색. 글자는 크림색으로 얹는다."""
    a = Art(120, 90, wob=0)
    a.flat(a.shape(rect(2, 2, 118, 88, 26)), INK, 0.72)
    return a


def role(run):
    def make():
        """역할 딱지: 왼쪽 동그라미에 그림, 오른쪽은 글자 자리 (3조각으로 늘어난다)."""
        a = Art(200, 108, wob=0)
        c, l = (GOLD, "#fff0bd") if run else (CORAL, CORAL_L)
        a.put(a.shape(rect(26, 16, 194, 92, 34)), l, UOL)
        a.put(a.shape(ell(54, 54, 46)), c, UOL)
        if run:
            a.push(26, 19, 0, 0.5, 0.5)
            a.put(a.shape(rect(14, 12, 24, 138, 4)), "#b8895c", 4.4)
            m = a.put(a.shape(curve([(22, 20), (60, 14), (112, 24)]) + curve([(112, 84), (60, 74), (22, 82)])), CREAM, 4.4)
            little_fish(a, 60, 49, 26, "#5fa9c8")
            a.pop()
        else:
            a.put(a.shape(ell(54, 56, 30, 29)), CREAM, 4)
            paw(a, 54, 58, 20, CORAL_D)
        return a
    return make


sprite("SPR_RoleBadge_Run", "UI", border=(104, 0, 44, 0))(role(True))
sprite("SPR_RoleBadge_Block", "UI", border=(104, 0, 44, 0))(role(False))


# ---------- 진행 막대 (세로, 위가 결승) ----------

@sprite("SPR_ProgressBar_Frame", "UI", border=(0, 26, 0, 26))
def bar_frame():
    a = Art(44, 100, wob=0)
    a.put(a.shape(rect(6, 5, 38, 95, 16)), CREAM, 5)
    return a


@sprite("SPR_ProgressBar_Fill", "UI", border=(0, 12, 0, 12))
def bar_fill():
    a = Art(24, 60, wob=0)
    a.flat(a.shape(rect(1, 1, 23, 59, 11)), CORAL)
    return a


@sprite("SPR_ProgressBar_Tick", "UI")
def bar_tick():
    """길목 눈금."""
    a = Art(44, 14, wob=0)
    a.flat(a.shape(rect(8, 4, 36, 10, 3)), INK, 0.8)
    return a


@sprite("SPR_ProgressBar_Finish", "UI")
def bar_finish():
    a = Art(72, 60, wob=0)
    m = a.put(a.shape(rect(6, 8, 66, 52, 8)), CREAM, 5)
    for r in range(2):
        for c in range(4):
            if (r + c) % 2 == 0:
                a.flat(a.shape(rect(6 + c * 15, 8 + r * 22, 21 + c * 15, 30 + r * 22)), "#5b5364", clip=a.grow(m, -2))
    return a


def marker(face, shape, icon=None, alpha=1.0):
    """막대 오른쪽에서 왼쪽을 가리키는 표식. 편마다 모양도 다르다."""
    def make():
        a = Art(84, 72, wob=0)
        tip = [(5, 36), (28, 16), (28, 56)]
        body = {"round": ell(48, 36, 28), "square": rect(22, 9, 76, 63, 9), "flag": ell(48, 36, 29)}[shape]
        a.put(a.shape(tip, body), face, 5)
        if icon == "fish":
            fish_body(a, 45, 36, 18, "#7dbdd6", "#e6f3f2", ol=2.4)
        elif icon == "paw":
            paw(a, 49, 37, 17, CREAM)
        elif icon == "ghost":
            for k in range(8):
                a.flat(a.shape(ell(48, 36, 20, 20, 8, k * 45, k * 45 + 24) + ell(48, 36, 13, 13, 8, k * 45 + 24, k * 45)), "#8d8794")
        return a
    return make


sprite("SPR_ProgressMarker_Runner", "UI")(marker(GOLD, "flag", "fish"))
sprite("SPR_ProgressMarker_Ally", "UI")(marker(ALLY, "round", "paw"))
sprite("SPR_ProgressMarker_Enemy", "UI")(marker(ENEMY, "square", "paw"))
sprite("SPR_ProgressMarker_Ghost", "UI")(marker("#f3eef2", "round", "ghost"))
