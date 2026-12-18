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

        // 초, 0.1%, % 를 한 값으로 견주려고 초와 0.1% 를 이만큼 민다
        private const int TenthsOffset = 1000;
        private const int SecondsOffset = 10000;

        [SerializeField] private TMP_Text _text;

        private int _shown = Unset;

        /// <summary>기록 하나만 적는다.</summary>
        public void Show(in TeamScore score)
        {
            Write(KeyOf(score));
        }

        /// <summary>상대의 기록과 나란히 적는다. 둘의 % 가 같으면 소수 한 자리까지 적고, 승패가 났으면(isFinal) 비기지 않은 둘이 같은 숫자로 보이지 않게 한다.</summary>
        public void Show(in TeamScore score, in TeamScore rival, bool isFinal)
        {
            bool isClose = score.Exists && rival.Exists && !score.IsFinished && !rival.IsFinished
                && NumberText.ToPercent(score.Progress) == NumberText.ToPercent(rival.Progress);
            Write(isClose ? TenthsOffset + TenthsBeside(score.Progress, rival.Progress, isFinal) : KeyOf(score));
        }

        /// <summary>완주하지 못했어도 걸린 시간을 적는다 (결과 카드: 시간으로 갈린 판).</summary>
        public void ShowSeconds(float seconds)
        {
            Write(NumberText.ToHundredths(seconds) + SecondsOffset);
        }

        // 0.1% 까지 같으면 앞선 쪽을 올려 적는다 (99.9 에서는 100 이 되지 않게 뒤진 쪽을 내린다)
        private static int TenthsBeside(float mine, float theirs, bool isFinal)
        {
            int tenths = NumberText.ToTenths(mine);
            if (!isFinal || mine == theirs || tenths != NumberText.ToTenths(theirs)) return tenths;
            bool isTop = tenths >= 100 * NumberText.PerPercent - 1;
            if (isTop) return mine < theirs ? tenths - 1 : tenths;
            return mine > theirs ? tenths + 1 : tenths;
        }

        private static int KeyOf(in TeamScore score)
        {
            if (!score.Exists) return Nothing;
            return score.IsFinished ? NumberText.ToHundredths(score.Seconds) + SecondsOffset : NumberText.ToPercent(score.Progress);
        }

        private void Write(int key)
        {
            if (key == _shown) return;
            _shown = key;
            if (key == Nothing) _text.text = NoScore;
            else if (key >= SecondsOffset) _text.text = NumberText.Seconds(key - SecondsOffset);
            else if (key >= TenthsOffset) _text.text = NumberText.TenthsOf(key - TenthsOffset);
            else _text.text = NumberText.PercentOf(key);
        }
    }
}
