using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Progress
{
    /// <summary>구슬판의 한 칸 (M2 §4): 놀이, 상대, 내 목표의 칸. 놀이마다 아홉이다.</summary>
    public readonly struct CaromCell : IEquatable<CaromCell>
    {
        /// <summary>놀이마다의 상대의 수.</summary>
        public const int Rivals = 3;

        /// <summary>한 놀이의 칸의 수.</summary>
        public const int Count = Rivals * CaromRival.Steps;

        /// <param name="rival">상대의 번호 (쉬운 쪽부터 0).</param>
        /// <param name="step">목표의 칸: 0 은 한 점 받고, 1 은 똑같이, 2 는 한 점 접어 준다.</param>
        public CaromCell(CaromGame game, int rival, int step)
        {
            if (rival < 0 || rival >= Rivals) throw new ArgumentOutOfRangeException(nameof(rival), rival, "없는 상대다");
            if (step < 0 || step >= CaromRival.Steps) throw new ArgumentOutOfRangeException(nameof(step), step, "없는 칸이다");
            Game = game;
            Rival = rival;
            Step = step;
        }

        public CaromGame Game { get; }
        public int Rival { get; }
        public int Step { get; }

        /// <summary>그 놀이의 몇째 칸인가. 상대마다 세 칸씩 이어진다.</summary>
        public int Index => Rival * CaromRival.Steps + Step;

        public static CaromCell At(CaromGame game, int index) => new CaromCell(game, index / CaromRival.Steps, index % CaromRival.Steps);

        public bool Equals(CaromCell other) => Game == other.Game && Index == other.Index;

        public override bool Equals(object other) => other is CaromCell cell && Equals(cell);

        public override int GetHashCode() => (int)Game * Count + Index;

        public static bool operator ==(CaromCell left, CaromCell right) => left.Equals(right);

        public static bool operator !=(CaromCell left, CaromCell right) => !left.Equals(right);
    }
}
