using UnityEngine;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 난간의 자리마다 고양이가 놓이는 데 (M2 §5.3): 방석은 난간에 걸쳐 있고 고양이는 그 너머에서 윗몸을 내민다. 천은 방석에 덮이지 않는다.
    /// 먼 난간의 고양이의 귀는 칠판의 아래에, 앞 난간의 방석은 띠의 위에 들어간다 (배치의 자리 여유 0.15).
    /// 당구대의 옆은 화면마다 남는 것이 다르다. 좁은 화면(긴 폰)에서는 방석과 고양이를 함께 줄여 얼굴이 화면 밖으로 잘리지 않게 한다.
    /// </summary>
    internal sealed class RailSpot
    {
        private const float PillowWidth = 0.205f;
        private const float PillowHeight = 0.081f;

        // 옆 난간의 방석은 천의 끝에서 이만큼 바깥에서 시작한다
        private const float SideGap = 0.0255f;
        private const float Far = 0.022f;
        private const float Near = 0.086f;

        // 옆자리의 고양이는 자리의 점이 가슴의 높이에 오게 조금 내려앉는다
        private const float SideDrop = 0.045f;

        private readonly TablePlan _plan;

        public RailSpot(TablePlan plan)
        {
            _plan = plan;
        }

        /// <summary>방석과 고양이의 크기. 옆이 넉넉하면 1 이다.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>천의 끝에서 안전 영역의 끝까지가 이만큼이다 (당구대의 단위). 크기가 바뀌었으면 true 다.</summary>
        public bool Fit(float room)
        {
            const float Edge = 0.006f;
            const float Least = 0.6f;
            float scale = Mathf.Clamp((room - Edge - SideGap) / PillowWidth, Least, 1f);
            if (Mathf.Approximately(scale, Scale)) return false;
            Scale = scale;
            return true;
        }

        /// <summary>방석의 한가운데. 고양이의 잘린 줄이 여기에 있고 방석이 그 앞을 가린다.</summary>
        public Vector2 Pillow(int seat)
        {
            Vector2 place = _plan.SeatAt(seat);
            float outward = Outward(seat);
            if (outward != 0f) return place + new Vector2(outward * (SideGap + PillowWidth * 0.5f * Scale), -SideDrop);
            return place + (IsFar(seat) ? Vector2.up * Far : Vector2.down * (Near * Scale));
        }

        /// <summary>고양이가 차지하는 네모: 귀 끝에서 방석의 아래까지. 치러 나온 쪽이 비켜 선다.</summary>
        /// <param name="catHeight">줄이지 않은 고양이의 키.</param>
        public Rect Body(int seat, float catHeight)
        {
            const float Room = 0.015f;
            Vector2 pillow = Pillow(seat);
            return new Rect(pillow.x - PillowWidth * 0.5f * Scale, pillow.y - PillowHeight * 0.5f * Scale, PillowWidth * Scale, (PillowHeight * 0.5f + catHeight) * Scale + Room);
        }

        /// <summary>당구대의 바깥이 오른쪽이면 1, 왼쪽이면 -1, 먼 난간과 앞 난간은 0.</summary>
        public float Outward(int seat)
        {
            const float Middle = 0.2f;
            float x = _plan.SeatAt(seat).x / (float)_plan.Width;
            return x < 0.5f - Middle ? -1f : x > 0.5f + Middle ? 1f : 0f;
        }

        private bool IsFar(int seat) => _plan.SeatAt(seat).y > _plan.Length * 0.5;
    }
}
