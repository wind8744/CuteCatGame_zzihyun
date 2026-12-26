using UnityEngine.Localization.Components;

namespace CatGames.CatMakja.UI
{
    /// <summary>결승의 승수를 글에 넣는다 (대진 카드와 결과 카드가 함께 쓴다).</summary>
    internal static class SeriesText
    {
        /// <summary>방에서 하는 시리즈의 글: {0} 과 {1} 이 우리와 상대의 승수, {2} 가 몇째 판 (1 부터) 이다.</summary>
        public static void Write(LocalizeStringEvent label, string key, int ourWins, int theirWins, int game)
        {
            LineText.Write(label, key, NumberText.Whole(ourWins), NumberText.Whole(theirWins), NumberText.Whole(game));
        }

        /// <summary>승수만 있는 글 (결승, 끝난 시리즈): {0} 과 {1} 이 우리와 상대의 승수다.</summary>
        public static void Write(LocalizeStringEvent label, string key, int ourWins, int theirWins)
        {
            LineText.Write(label, key, NumberText.Whole(ourWins), NumberText.Whole(theirWins));
        }
    }
}
