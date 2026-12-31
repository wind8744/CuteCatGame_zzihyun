using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>구멍마다 고양이와 편의 표시가 놓이는 자리. 고양이는 천 쪽으로 0.06 까지만 나오고 나머지는 난간 바깥이다 (허브 §12).</summary>
    internal static class SeatSpot
    {
        /// <summary>앉은 고양이(윗몸)의 폭. 가운데 구멍의 고양이가 옆 여백 0.12 와 천의 0.06 에 꼭 맞는다.</summary>
        public const float CatWidth = 0.18f;

        /// <summary>고양이가 천 쪽으로 나와도 되는 만큼.</summary>
        public const float Overhang = 0.06f;

        /// <summary>그림의 아래 가운데가 놓일 자리.</summary>
        public static Vector2 CatFoot(PoolTable table, int pocket, float catHeight)
        {
            ref readonly Pocket hole = ref table.PocketAt(pocket);
            float x = (float)hole.X + Outward(hole.X, table.Width) * (CatWidth * 0.5f - Overhang);
            int side = VerticalOf(table, pocket);
            float y = (float)hole.Y + (side > 0 ? -Overhang : side < 0 ? Overhang - catHeight : -catHeight * 0.5f);
            return new Vector2(x, y);
        }

        /// <summary>편의 표시가 놓일 자리: 고양이의 바깥 아래 모서리. 얼굴을 가리지 않는다.</summary>
        public static Vector2 Badge(PoolTable table, int pocket, float catHeight)
        {
            const float Aside = 0.055f;
            const float Under = 0.012f;
            float outward = Outward(table.PocketAt(pocket).X, table.Width);
            return CatFoot(table, pocket, catHeight) + new Vector2(outward * Aside, Under);
        }

        // 먼 난간의 구멍은 1, 앞 난간의 구멍은 -1, 양옆 한가운데는 0
        private static int VerticalOf(PoolTable table, int pocket)
        {
            const float Near = 0.2f;
            double share = table.PocketAt(pocket).Y / table.Length;
            return share > 1f - Near ? 1 : share < Near ? -1 : 0;
        }

        private static float Outward(double x, double width)
        {
            return x < width * 0.5 ? -1f : 1f;
        }
    }
}
