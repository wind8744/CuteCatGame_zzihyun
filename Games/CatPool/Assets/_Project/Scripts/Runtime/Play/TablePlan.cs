using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 당구대 하나의 평면: 크기, 고양이가 앉는 자리마다의 한가운데와 반지름, 자는 고양이가 누운 데. 배치와 그림은 규칙의 당구대 대신 이것만 본다: 구멍이 있든 없든 같은 코드로 놓인다.
    /// 왼아래가 (0, 0) 이고 안쪽 폭이 길이의 단위다. 바뀌지 않는다.
    /// </summary>
    public sealed class TablePlan
    {
        private readonly Vector2[] _seats;
        private readonly float[] _seatRadii;
        private readonly Vector2[] _sleepers;
        private readonly float[] _sleeperRadii;

        private TablePlan(double width, double length, int seats, int sleepers)
        {
            Width = width;
            Length = length;
            _seats = new Vector2[seats];
            _seatRadii = new float[seats];
            _sleepers = new Vector2[sleepers];
            _sleeperRadii = new float[sleepers];
        }

        public double Width { get; }
        public double Length { get; }
        public int SeatCount => _seats.Length;
        public int SleeperCount => _sleepers.Length;

        /// <summary>구멍 있는 당구대의 평면. 자리는 구멍이다.</summary>
        public static TablePlan Of(PoolTable table)
        {
            var plan = new TablePlan(table.Width, table.Length, table.PocketCount, table.SleeperCount);
            for (int i = 0; i < table.PocketCount; i++)
            {
                ref readonly Pocket hole = ref table.PocketAt(i);
                plan._seats[i] = new Vector2((float)hole.X, (float)hole.Y);
                plan._seatRadii[i] = (float)hole.Radius;
            }

            for (int i = 0; i < table.SleeperCount; i++)
            {
                ref readonly SoftBody sleeper = ref table.SleeperAt(i);
                plan._sleepers[i] = new Vector2((float)sleeper.X, (float)sleeper.Y);
                plan._sleeperRadii[i] = (float)sleeper.Radius;
            }

            return plan;
        }

        /// <summary>구멍 없는 당구대의 평면. 자리는 쿠션 위의 점이고, 덮지 말아야 할 넓이는 그 앞에 멎은 공만큼이다. 자는 고양이는 없다.</summary>
        public static TablePlan Of(CaromTable table, double ballRadius)
        {
            var plan = new TablePlan(table.Width, table.Length, table.SeatCount, 0);
            for (int i = 0; i < table.SeatCount; i++)
            {
                plan._seats[i] = new Vector2((float)table.SeatX(i), (float)table.SeatY(i));
                plan._seatRadii[i] = (float)ballRadius;
            }

            return plan;
        }

        /// <summary>자리의 한가운데. 왼아래부터 시계 방향으로 센다.</summary>
        public Vector2 SeatAt(int seat) => _seats[seat];

        public float SeatRadiusOf(int seat) => _seatRadii[seat];

        /// <summary>당구대 위에서 자는 고양이의 한가운데.</summary>
        public Vector2 SleeperAt(int index) => _sleepers[index];

        public float SleeperRadiusOf(int index) => _sleeperRadii[index];
    }
}
