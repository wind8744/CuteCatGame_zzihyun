using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Core
{
    /// <summary>씬 사이에 건네는 것: 어느 홀을 열까. 저장하지 않는다.</summary>
    public sealed class GameFlow
    {
        /// <summary>Game 이 열릴 때의 홀. 홀을 넘기면 함께 바뀐다.</summary>
        public int HoleNumber { get; set; } = HoleNumbers.First;
    }
}
