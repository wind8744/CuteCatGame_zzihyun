"""옥상·생선 시장·거실의 검수 합성 (art_review.py 가 부른다)."""
import os

from art_review import View, choke, hud, sticker


def roofs(v, gaps_at):
    v.fill("SPR_RooftopGround_A", -3.5, 3.5, 11, 24)
    v.fill("SPR_RooftopGround_B", -3.5, 3.5, 24, 36)
    v.fill("SPR_RooftopGround_A", -3.5, 3.5, 36, 50)
    for y, bridges, n in gaps_at:
        v.wide("SPR_RooftopGap_Void", -3.5, 3.5, y)
        for c, w in bridges:
            v.wide("SPR_RooftopBridge_Plank", c - w / 2, c + w / 2, y)
            for e in (c - w / 2, c + w / 2):
                v.add("SPR_Gap_Post", e, y - 0.55)


def rooftop(out, size=(1170, 2532), tag=""):
    v = View(*size, 19.2)
    roofs(v, ((24, ((0, 2.6),), 2), (36, ((-2.1, 2.0), (1.9, 1.6)), 3)))
    v.sides(("SPR_RooftopSide_Rail", "SPR_RooftopSide_Open", "SPR_RooftopSide_Wall"))
    v.spr("SPR_AlleyDecal_ChalkArrow", 0, 21.8)
    v.spr("SPR_ChokeNumber_2", 2.3, 23.3)
    v.add("SPR_Rooftop_AcUnit", -3.2, 30.2)
    v.at(30.19, lambda: v.spr("SPR_Rooftop_AcFan", -3.2 - 0.22, 30.2 + 0.52))
    v.spr("SPR_Rooftop_Wind", -1.4, 30.6)
    v.spr("SPR_Rooftop_Wind", 1.2, 31.2)
    v.add("SPR_Rooftop_LaundryPole", -2.0, 33.0)
    v.add("SPR_Rooftop_LaundryPole", 2.2, 33.0)
    v.at(32.99, lambda: v.spr("SPR_Rooftop_Laundry_Flap", 0.1, 34.97))
    v.add("SPR_Rooftop_WaterTank", 3.0, 37.2)
    v.add("SPR_Rooftop_PepperPot", 3.3, 26.6)
    v.add("SPR_Rooftop_Dish", -3.2, 20.4)
    v.cat("Hero_CheeseTabby_Walk", -0.3, 25.6, "Ally", flag=True, me=True, grit=1)
    v.cat("Kkami_Stand", 0.9, 28.8, "Enemy")
    v.cat("Nabi_Stand", -1.8, 34.4, "Enemy")
    v.cat("Mochi_Sleep", 2.3, 30.6, "Ally", rot=-25)
    v.add("SPR_Cucumber_Idle", 2.2, 34.6)
    v.add("SPR_Spring_Idle", -2.3, 26.6)
    v.flush()
    hud(v, True, "SPR_Icon_Spring", "떨어졌습니다. 고양이라 괜찮습니다.")
    v.im.save(os.path.join(out, f"rooftop{tag}.png"))


def market(out, size=(1170, 2532), tag=""):
    v = View(*size, 19.2)
    v.fill("SPR_MarketGround_A", -3.5, 3.5, 11, 25)
    v.fill("SPR_MarketGround_B", -3.5, 3.5, 25, 39)
    from art_review import nine  # 젖은 바닥은 월드 크기로 늘린다
    from PIL import Image
    src = v.load("SPR_MarketWet_Floor")
    w, h = 300, 420
    o = Image.new("RGBA", (w, h))
    for bx, dx in (((0, 50), (0, 50)), ((50, 150), (50, w - 50)), ((150, 200), (w - 50, w))):
        for by, dy in (((0, 50), (0, 50)), ((50, 150), (50, h - 50)), ((150, 200), (h - 50, h))):
            o.paste(src.crop((bx[0], by[0], bx[1], by[1])).resize((dx[1] - dx[0], dy[1] - dy[0])), (dx[0], dy[0]))
    v.spr(None, 1.8, 29.2, im=o, pivot=(0.5, 0.5))
    for x, y in ((1.2, 30.4), (2.4, 29.3), (1.3, 28.0)):
        v.spr("SPR_MarketWet_Shine", x, y)
    v.sides(("SPR_MarketSide_A", "SPR_MarketSide_B", "SPR_MarketSide_C"))
    choke(v, "SPR_MarketChoke_Stall", 24, [(0.2, 2.6)], number=2)
    choke(v, "SPR_MarketChoke_Stall", 36, [(-2.0, 2.2), (2.0, 2.0)], number=3)
    for n, x, y in (("FishBox", -3.2, 27.3), ("Basin", -3.1, 33.4), ("Scale", 3.35, 32.8), ("Crate", 3.3, 26.6), ("IcePile", -3.2, 21.0)):
        v.add("SPR_Market_" + n, x, y)
    v.spr("SPR_Boot_Shadow", -1.3, 31.3)
    v.add("SPR_Boot_Stand", -1.9, 31.1)
    v.add("SPR_Boot_Stand", -0.2, 31.5)
    v.cat("Hero_GreyTabby_Walk", 0.2, 25.6, "Ally", flag=True, me=True, grit=0)
    v.cat("Mochi_Stand", 1.7, 28.6, "Enemy")
    v.cat("Nabi_Walk", 2.0, 34.5, "Enemy", flip=True)
    v.cat("Kkami_Walk", -1.8, 22.2, "Ally")
    v.add("SPR_Cucumber_Idle", -1.9, 34.8)
    v.add("SPR_Yarn_Ball", 2.4, 31.6)
    v.flush()
    v.wide("SPR_Market_Bulbs", -4, 4, 34.2)
    v.spr("SPR_Market_Bell", 3.3, 31.0)
    hud(v, True, "SPR_Icon_Yarn", "청소 시간은 아닙니다. 장화가 지나갑니다.")
    v.im.save(os.path.join(out, f"market{tag}.png"))


def living(out, size=(1170, 2532), tag=""):
    v = View(*size, 19.2)
    v.fill("SPR_LivingGround_A", -3.5, 3.5, 10, 36)
    v.fill("SPR_LivingGround_B", -3.5, 3.5, 36, 39.5)
    v.spr("SPR_Living_Rug", 0, 30.6)
    v.spr("SPR_Living_WindowLight", -1.2, 21.6)
    for y in (25.4, 26.6, 27.8, 29.0, 30.2, 31.4, 32.6, 33.8):
        v.spr("SPR_Living_DustTrail", 1.9, y)
    v.sides(("SPR_LivingSide_A", "SPR_LivingSide_B", "SPR_LivingSide_C"))
    choke(v, "SPR_LivingChoke_Shelf", 24, [(-1.5, 2.4)], number=2)
    choke(v, "SPR_LivingChoke_Sofa", 36, [(-2.35, 2.3), (2.45, 2.1)], number=None)
    v.add("SPR_Vacuum_Patrol", 1.9, 30.6)
    v.add("SPR_Vacuum_Dock", 3.2, 33.6)
    v.add("SPR_Living_Plant", -3.3, 33.2)
    v.add("SPR_Living_CatTower", 3.3, 25.2)
    v.add("SPR_Living_ToyMouse", -2.7, 27.6)
    v.add("SPR_Living_YarnBasket", -3.1, 25.3)
    v.add("SPR_Living_Cushion", 2.9, 20.9)
    v.cat("Hero_CheeseTabby_Walk", -1.2, 25.5, "Ally", flag=True, me=True, grit=2)
    v.cat("Nabi_Stand", 0.1, 28.6, "Enemy")
    v.cat("Mochi_Stand", -2.2, 34.4, "Enemy")
    v.cat("Kkami_Happy", 0.8, 22.0, "Ally")
    v.add("SPR_Cucumber_Idle", 2.1, 34.7)
    v.flush()
    hud(v, True, "SPR_Icon_Vacuum", "청소기가 지나갑니다. 청소기는 누구의 편도 아닙니다.")
    v.im.save(os.path.join(out, f"living{tag}.png"))


def both(fn):
    def run(out):
        fn(out)
        fn(out, (2048, 2732), "_ipad")
    return run


SCENES = {"Rooftop": both(rooftop), "Market": both(market), "Living": both(living)}
