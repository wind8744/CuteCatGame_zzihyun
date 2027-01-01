using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 구멍마다 고양이가 놓이는 자리. 고양이는 천 쪽으로 0.06 까지만 나오고 나머지는 난간 바깥이다 (허브 §12).
    /// 자리에는 고개를 빼고 기울일 틈이 들어 있다. 그림은 창(Window) 밖으로 나가지 못한다.
    /// </summary>
    internal static class SeatSpot
    {
        /// <summary>앉은 고양이가 쓰는 폭. 가운데 구멍의 고양이가 옆 여백 0.12 와 천의 0.06 에 꼭 맞는다.</summary>
        public const float CatWidth = 0.18f;

        /// <summary>고양이가 천 쪽으로 나와도 되는 만큼.</summary>
        public const float Overhang = 0.06f;

        /// <summary>고개를 빼는 만큼.</summary>
        public const float Crane = 0.014f;

        // 잘린 줄은 구멍의 앞 테에 가린다. 앞 난간의 고양이는 조금 더 깊이 앉는다: 천을 덜 덮는다.
        private const float Depth = 0.058f;
        private const float NearDepth = 0.072f;

        /// <summary>고양이의 잘린 줄의 한가운데. 고개는 구멍의 한가운데에 있고, 넓은 고양이만 천을 0.06 넘지 않을 만큼 바깥으로 비킨다.</summary>
        /// <param name="catHalf">보이는 폭의 절반.</param>
        public static Vector2 CatFoot(PoolTable table, int pocket, float catHalf)
        {
            ref readonly Pocket hole = ref table.PocketAt(pocket);
            float aside = Mathf.Max(0f, catHalf - Overhang);
            return new Vector2((float)hole.X + Outward(table, pocket) * aside, (float)hole.Y - DepthOf(table, pocket));
        }

        /// <summary>고양이의 몸이 보여도 되는 네모: 잘린 줄의 위, 천 쪽 0.06 까지.</summary>
        public static Rect Window(PoolTable table, int pocket, float catHeight)
        {
            const float Above = 0.05f;
            ref readonly Pocket hole = ref table.PocketAt(pocket);
            float middle = (float)hole.X + Outward(table, pocket) * (CatWidth * 0.5f - Overhang);
            return new Rect(middle - CatWidth * 0.5f, (float)hole.Y - DepthOf(table, pocket), CatWidth, catHeight + Above);
        }

        /// <summary>앉은 고양이가 차지하는 네모: 귀 끝에서 앞 테와 방울까지. 치러 나온 상대가 비켜 선다.</summary>
        public static Rect Body(PoolTable table, int pocket, float catHeight)
        {
            const float Bell = 0.03f;
            Rect window = Window(table, pocket, catHeight);
            return new Rect(window.x, window.y - Bell, CatWidth, catHeight + Crane + Bell);
        }

        /// <summary>당구대의 바깥이 오른쪽이면 1, 왼쪽이면 -1, 먼 난간 한가운데의 쥐구멍은 0.</summary>
        public static float Outward(PoolTable table, int pocket)
        {
            const double Middle = 0.2;
            double x = table.PocketAt(pocket).X / table.Width;
            return x < 0.5 - Middle ? -1f : x > 0.5 + Middle ? 1f : 0f;
        }

        private static float DepthOf(PoolTable table, int pocket)
        {
            const float Near = 0.2f;
            return table.PocketAt(pocket).Y < table.Length * Near ? NearDepth : Depth;
        }
    }
}
