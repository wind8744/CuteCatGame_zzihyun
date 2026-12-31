using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 구멍마다 고양이와 편의 표시가 놓이는 자리. 고양이는 천 쪽으로 0.06 까지만 나오고 나머지는 난간 바깥이다 (허브 §12).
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

        // 고개를 빼고 들썩이고 기울이면 귀 끝이 올라가는 만큼. 앞 난간의 고양이는 이만큼 낮게 앉는다: 천 쪽 0.06 을 넘지 않는다.
        private const float Rise = 0.028f;

        /// <summary>구멍의 앞 테가 놓이는 자리: 고양이의 잘린 줄의 한가운데.</summary>
        public static Vector2 CatFoot(PoolTable table, int pocket, float catHeight)
        {
            ref readonly Pocket hole = ref table.PocketAt(pocket);
            float x = (float)hole.X + Outward(table, pocket) * (CatWidth * 0.5f - Overhang);
            int side = VerticalOf(table, pocket);
            float y = (float)hole.Y + (side > 0 ? -Overhang : side < 0 ? Overhang - Rise - catHeight : -catHeight * 0.5f);
            return new Vector2(x, y);
        }

        /// <summary>고양이가 보여도 되는 네모: 앞 테의 위, 천 쪽 0.06 까지.</summary>
        public static Rect Window(PoolTable table, int pocket, float catHeight)
        {
            const float Above = 0.05f;
            Vector2 foot = CatFoot(table, pocket, catHeight);
            float height = catHeight + (VerticalOf(table, pocket) < 0 ? Rise : Above);
            return new Rect(foot.x - CatWidth * 0.5f, foot.y, CatWidth, height);
        }

        /// <summary>편의 표시가 놓일 자리: 앞 테의 바깥 끝. 얼굴을 가리지 않는다.</summary>
        public static Vector2 Badge(PoolTable table, int pocket, float catHeight)
        {
            const float Aside = 0.057f;
            const float Up = 0.004f;
            float outward = Outward(table, pocket);
            return CatFoot(table, pocket, catHeight) + new Vector2((outward == 0f ? 1f : outward) * Aside, Up);
        }

        /// <summary>당구대의 바깥이 오른쪽이면 1, 왼쪽이면 -1, 먼 난간 한가운데의 쥐구멍은 0.</summary>
        public static float Outward(PoolTable table, int pocket)
        {
            const double Middle = 0.2;
            double x = table.PocketAt(pocket).X / table.Width;
            return x < 0.5 - Middle ? -1f : x > 0.5 + Middle ? 1f : 0f;
        }

        // 먼 난간의 구멍은 1, 앞 난간의 구멍은 -1, 양옆 한가운데는 0
        private static int VerticalOf(PoolTable table, int pocket)
        {
            const float Near = 0.2f;
            double share = table.PocketAt(pocket).Y / table.Length;
            return share > 1f - Near ? 1 : share < Near ? -1 : 0;
        }
    }
}
