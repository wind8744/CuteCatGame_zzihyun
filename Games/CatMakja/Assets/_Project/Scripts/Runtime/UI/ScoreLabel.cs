using UnityEngine;
using CatGames.CatMakja.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>한 팀의 기록 하나를 적는다. 아직 없으면 줄표다. 값이 바뀔 때만 글을 바꾼다.</summary>
    public sealed class ScoreLabel : MonoBehaviour
    {
        private const string NoScore = "-";
        private const int Nothing = -1;
        private const int Unset = int.MinValue;

        // 초와 % 를 한 값으로 견주려고 초를 이만큼 민다
        private const int SecondsOffset = 1000;

        [SerializeField] private TMP_Text _text;

        private int _shown = Unset;

        public void Show(in TeamScore score)
        {
            int key = KeyOf(score);
            if (key == _shown) return;
            _shown = key;
            if (key == Nothing) _text.text = NoScore;
            else _text.text = score.IsFinished ? NumberText.Seconds(key - SecondsOffset) : NumberText.PercentOf(key);
        }

        private static int KeyOf(in TeamScore score)
        {
            if (!score.Exists) return Nothing;
            return score.IsFinished ? NumberText.ToHundredths(score.Seconds) + SecondsOffset : NumberText.ToPercent(score.Progress);
        }
    }
}
