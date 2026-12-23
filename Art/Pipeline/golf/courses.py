"""코스마다의 표. 홀 그림을 굽는 규칙(hole_bake.py)은 하나이고, 코스는 색과 붓만 바꿔 끼운다.

새 코스를 더하는 법: 그 코스의 붓을 golf_<코스>.py 에 쓰고 여기에 한 칸을 더한다. 칸이 뜻하는 것은 거실의 주석과 같다.
"""
import golf_living as living

COURSES = {
    "Living": dict(
        holes=range(1, 10),
        floor=living.floor,          # (a, 면, 상자, rng): 공이 다니는 바닥
        light=living.light,          # (a, 바닥 면, 창들, rng): 그 시간의 빛. 바닥의 무늬 위, 구역의 아래
        zones={"foil": living.foil},  # 구역의 붓. 홀에 있는데 여기 없으면 멈춘다
        high=living.high_wall,       # (a, 면): 높은 벽
        low=living.low_wall,         # (a, 면, 토막, rng): 낮은 것
        face=living.face,            # (a, 면, 이어진 곳들): 방 위쪽으로 보이는 벽의 앞면. None 이면 없다
        on_face=living.on_face,      # (a, 이어진 곳들, 위, 높이, rng) → 창의 자리
        face_tall=80,                # 벽 앞면의 높이 (px)
        rim=22,                      # 방을 두르는 테의 두께 (px)
        rim_color=living.TRIM,
        block_color=living.TRIM,     # 벽으로 막혀 아무도 못 가는 칸
        shade=(living.SHADE, 0.3),   # 바닥에 지는 그림자의 색과 진하기
        shadow_high=(9, 15),         # 높은 벽의 그림자가 가는 곳 (오른쪽, 아래 px)
        shadow_low=(3, 6),
        furniture=living.FURNITURE,
        backdrop=living.backdrop,
    ),
    # Backyard (10–18), Alley (19–27), Lawn (28–36): S6a
}


def course_of(number):
    for name, c in COURSES.items():
        if number in c["holes"]:
            return name, c
    raise SystemExit(f"홀 {number} 의 코스가 아직 표에 없다 (courses.py)")
