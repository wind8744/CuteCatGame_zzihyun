using UnityEngine;

namespace CatGames.CatPool.Data
{
    /// <summary>천에 남은 초크 발자국 하나: 자리와 앞을 보는 쪽. 저장에 적으려고 폭의 1000분의 1 과 1도로 끊는다.</summary>
    public readonly struct Footprint
    {
        private const float PerUnit = 1000f;
        private const int FullTurn = 360;

        /// <param name="degrees">오른쪽에서 반시계로 잰 도, 0–359.</param>
        public Footprint(int x, int y, int degrees)
        {
            X = x;
            Y = y;
            Degrees = degrees;
        }

        /// <summary>당구대 폭의 1000분의 1.</summary>
        public int X { get; }
        public int Y { get; }
        public int Degrees { get; }

        /// <summary>당구대의 자리.</summary>
        public Vector2 Place => new Vector2(X, Y) / PerUnit;

        public Vector2 Toward => new Vector2(Mathf.Cos(Degrees * Mathf.Deg2Rad), Mathf.Sin(Degrees * Mathf.Deg2Rad));

        public static Footprint Of(Vector2 place, Vector2 toward)
        {
            int degrees = Mathf.RoundToInt(Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg);
            return new Footprint(Mathf.RoundToInt(place.x * PerUnit), Mathf.RoundToInt(place.y * PerUnit), (degrees + FullTurn) % FullTurn);
        }
    }
}
