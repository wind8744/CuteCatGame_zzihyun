"""코스마다의 표. 홀 그림을 굽는 규칙(hole_bake.py)은 하나이고, 코스는 색과 붓만 바꿔 끼운다.

새 코스를 더하는 법: 그 코스의 붓을 golf_<코스>.py 에 쓰고 여기에 한 칸을 더한다. 칸이 뜻하는 것은 거실의 주석과 같다.
홀마다 색이 달라지는 코스(골프장)는 make(홀 번호) 가 칸을 만들어 준다.
"""
import golf_alley as alley
import golf_backyard as backyard
import golf_lawn as lawn
import golf_living as living
import golf_zones as zones

LIVING = dict(
    floor=living.floor,          # (a, 면, 상자, rng): 공이 다니는 바닥
    light=living.light,          # (a, 바닥 면, 창들, rng): 그 시간의 빛. 바닥의 무늬 위, 구역의 아래
    # 구역의 붓 (a, 면, 구역, rng). 홀에 있는데 여기 없으면 멈춘다
    zones=dict(foil=living.foil, water=zones.water("#7dbdd6", "#69adc9", "#eef8f8", "#b89468", "#d9eff4"),
               sand=zones.sand("#efdcae", "#d8bd86", "#faeecb", "#c9ab74"), slope=zones.slope("#ecd2ae", "#c79f72"),
               sun=zones.sun("#ffeaa0", "#fff8d8", "#d9a441"), nip=zones.nothing),
    slope_marks=zones.slope_marks("#a0764a"),  # (a, 면, 구역): 비탈의 갈매기 줄. 다른 구역 위에 그린다
    high=living.high_wall,       # (a, 면, 토막들): 높은 벽
    low=living.low_wall,         # (a, 면, 토막, rng): 낮은 것
    face=living.face,            # (a, 면, 이어진 곳들): 방 위쪽으로 보이는 벽의 앞면. None 이면 없다
    on_face=living.on_face,      # (a, 이어진 곳들, 위, 높이, rng) → 창의 자리
    face_tall=80,                # 벽 앞면의 높이 (px)
    rim=22,                      # 방을 두르는 테의 두께 (px)
    rim_color=living.TRIM,       # rim_paint (a, 면, 테의 가운데 길, rng) 를 주면 그 위에 무늬를 놓는다
    block_color=living.TRIM,     # 벽으로 막혀 아무도 못 가는 칸
    shade=(living.SHADE, 0.3),   # 바닥에 지는 그림자의 색과 진하기
    shadow_high=(9, 15),         # 높은 벽의 그림자가 가는 곳 (오른쪽, 아래 px)
    shadow_low=(3, 6),
    furniture=living.FURNITURE,
    suite=("lounge", ("sofa", "lamp", "table", "yarn")),  # 넓은 자리에 통째로 놓는 것과, 그 안에 이미 든 것
    backdrop=living.backdrop,
    # tint=(r, g, b) 를 주면 가구를 그 빛으로 물들인다
)

COURSES = {
    "Living": dict(holes=range(1, 10), make=lambda n: LIVING),
    "Backyard": dict(holes=range(10, 19), make=lambda n: backyard.COURSE),
    "Alley": dict(holes=range(19, 28), make=lambda n: alley.COURSE),
    "Lawn": dict(holes=range(28, 37), make=lawn.course),
}
for _c in (backyard.COURSE, alley.COURSE):
    _c["zones"]["foil"] = living.foil


def course_of(number):
    for name, c in COURSES.items():
        if number in c["holes"]:
            return name, c["make"](number)
    raise SystemExit(f"홀 {number} 의 코스가 아직 표에 없다 (courses.py)")


def backdrop_of(number):
    """그 홀의 방 밖에 까는 무늬의 이름. 골프장은 홀마다 밝기가 달라 아홉 장이다."""
    name, _ = course_of(number)
    return f"SPR_Lawn_Backdrop{number}" if name == "Lawn" else f"SPR_{name}_Backdrop"
