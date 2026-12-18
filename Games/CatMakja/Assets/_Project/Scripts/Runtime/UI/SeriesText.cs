using UnityEngine.Localization.Components;

namespace CatGames.CatMakja.UI
{
    /// <summary>결승의 승수를 글에 넣는다 (대진 카드와 결과 카드가 함께 쓴다).</summary>
    internal static class SeriesText
    {
        public static void Write(LocalizeStringEvent label, int ourWins, int theirWins)
        {
            label.StringReference.Arguments = new object[] { NumberText.Whole(ourWins), NumberText.Whole(theirWins) };
            label.RefreshString();
        }
    }
}
