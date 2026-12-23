using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Core
{
    /// <summary>씬 사이에 건네는 것: 어느 홀을 열까, 무엇을 배웠나. 저장하지 않는다 (S5 에서 저장으로 옮긴다).</summary>
    public sealed class GameFlow
    {
        /// <summary>Game 이 열릴 때의 홀. 홀을 넘기면 함께 바뀐다.</summary>
        public int HoleNumber { get; set; } = HoleNumbers.First;

        /// <summary>당겨서 톡 쳐 보았다. 그 전에는 처음 두 홀에서 안내 손이 보인다.</summary>
        public bool HasLearnedTap { get; set; }

        /// <summary>당겨서 덮쳐 쳐 보았다 (잡기는 세지 않는다).</summary>
        public bool HasLearnedPounce { get; set; }
    }
}
