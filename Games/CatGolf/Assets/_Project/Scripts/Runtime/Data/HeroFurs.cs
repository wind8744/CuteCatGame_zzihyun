using System;

namespace CatGames.CatGolf.Data
{
    /// <summary>주인공의 털 셋. 이름이 저장(balls 섹션)과 그림 에셋의 이름에 쓰이므로 바꾸지 않는다.</summary>
    public static class HeroFurs
    {
        /// <summary>고르기 전의 털.</summary>
        public const string Default = "CheeseTabby";

        /// <summary>고르는 차례.</summary>
        public static string[] All => new[] { Default, "Tuxedo", "GreyTabby" };

        /// <summary>쓸 수 있는 이름으로 바꾼다. 비었거나 모르는 이름은 기본 털이다.</summary>
        public static string Known(string fur)
        {
            return Array.IndexOf(All, fur) >= 0 ? fur : Default;
        }
    }
}
