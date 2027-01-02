using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Progress
{
    /// <summary>옆 당구대의 판의 약속 (M2 §4, §5.11): 놀이, 편마다의 목표, 삼구의 쿠션 수. 둘이서는 이것을 고르고, 혼자는 칸이 정한다. 바뀌지 않는다.</summary>
    public readonly struct CaromDeal : IEquatable<CaromDeal>
    {
        /// <summary>목표와 쿠션에서 고를 수 있는 끝. 혼자 치는 열여덟 칸도 모두 이 안에 있다.</summary>
        public const int LeastTarget = 2;
        public const int MostTarget = 6;
        public const int LeastCushions = 2;
        public const int MostCushions = 3;
        public const int UsualTarget = 3;

        public CaromDeal(CaromGame game, int target0, int target1, int cushions)
        {
            if (!IsTarget(target0) || !IsTarget(target1)) throw new ArgumentOutOfRangeException(nameof(target0), target0 + " 대 " + target1, "고를 수 없는 목표다");
            if (!IsCushions(cushions)) throw new ArgumentOutOfRangeException(nameof(cushions), cushions, "고를 수 없는 쿠션 수다");
            Game = game;
            Target0 = target0;
            Target1 = target1;
            Cushions = cushions;
        }

        public CaromGame Game { get; }
        public int Target0 { get; }
        public int Target1 { get; }

        /// <summary>삼구에서 둘째 공까지 맞힐 쿠션의 수. 사구에서는 쓰지 않는다.</summary>
        public int Cushions { get; }

        public CaromSetup ToSetup(CaromTuning tuning, CaromTable table) => new CaromSetup(tuning, table, Game, Target0, Target1, Cushions);

        /// <summary>같은 판이 열리는 약속인가. 사구의 쿠션 수는 뜻이 없어 보지 않는다.</summary>
        public bool Equals(CaromDeal other) => Game == other.Game && Target0 == other.Target0 && Target1 == other.Target1 && (Game == CaromGame.Four || Cushions == other.Cushions);

        public override bool Equals(object other) => other is CaromDeal deal && Equals(deal);

        public override int GetHashCode() => ((int)Game * MostTarget + Target0) * MostTarget + Target1;

        public int TargetOf(int side) => side == 0 ? Target0 : Target1;

        public static bool IsTarget(int target) => target >= LeastTarget && target <= MostTarget;

        public static bool IsCushions(int cushions) => cushions >= LeastCushions && cushions <= MostCushions;
    }
}
