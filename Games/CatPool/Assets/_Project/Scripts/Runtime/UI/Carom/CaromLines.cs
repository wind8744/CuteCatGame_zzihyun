using TMPro;
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 옆 당구대의 글 (M2 §5.4, §5.9): 칠판의 한 줄 (상대의 버릇, 왜 점수가 아니었나), 자리를 고르는 동안의 안내, 큰 공 옆의 한 낱말.
    /// 치는 동안 할당하지 않는다: 줄마다 글을 만들어 두고 비치기만 바꾼다 (BoardLines 와 같다).
    /// </summary>
    public sealed class CaromLines : MonoBehaviour
    {
        private const float NewsSeconds = 1.8f;

        // 까닭은 눈이 당구대에 가 있을 때 뜬다. 더 오래 둔다.
        private const float ReasonSeconds = 3f;
        private const int Words = 5;

        [SerializeField] private CaromScene _table;
        [SerializeField] private TMP_Text _habit;
        [SerializeField] private TMP_Text _point;
        [SerializeField] private TMP_Text _noBall;
        [SerializeField] private TMP_Text _oneBall;
        [SerializeField] private TMP_Text _rivalBall;
        [SerializeField] private TMP_Text _heldBall;
        [SerializeField] private TMP_Text _seatPrompt;

        [Tooltip("Centre, follow, draw, left, right.")]
        [SerializeField] private TMP_Text[] _words;

        private TMP_Text _news;
        private float _left;
        private int _word = -1;
        private Vector2 _wordPlace;

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void LateUpdate()
        {
            _left -= Time.deltaTime;
            if (_news != null && _left <= 0f) EndNews();
            FollowTip();
        }

        /// <summary>새 판이다. 버릇의 줄만 남긴다.</summary>
        public void Begin()
        {
            _news = null;
            _word = -1;
            Show(_habit, true);
            foreach (TMP_Text line in new[] { _point, _noBall, _oneBall, _rivalBall, _heldBall, _seatPrompt }) Show(line, false);
            foreach (TMP_Text word in _words) Show(word, false);
        }

        private void OnHappened(CaromMoment moment)
        {
            switch (moment.Kind)
            {
                case CaromMomentKind.Struck:
                    // 상대는 곧 친다. 읽고 있던 줄은 제 때를 다 채운다.
                    if (moment.Side == CaromPlay.Me) EndNews();
                    break;
                case CaromMomentKind.Scored:
                    // 이긴 샷은 이어 치지 않는다
                    if (_table.Play.Match.Phase != CaromPhase.Over) Say(_point, NewsSeconds);
                    break;
                case CaromMomentKind.Hushed:
                    TMP_Text why = LineOf(_table.Play.Match.LastShot.Miss);
                    if (why != null) Say(why, ReasonSeconds);
                    break;
                case CaromMomentKind.SeatAsked:
                    Show(_seatPrompt, true);
                    break;
                case CaromMomentKind.Seated:
                    if (moment.Side == CaromPlay.Me) Show(_seatPrompt, false);
                    break;
            }
        }

        private TMP_Text LineOf(CaromMiss miss)
        {
            switch (miss)
            {
                case CaromMiss.NoBall: return _noBall;
                case CaromMiss.OneBall: return _oneBall;
                case CaromMiss.RivalBall: return _rivalBall;
                case CaromMiss.HeldBall: return _heldBall;
                default: return null;
            }
        }

        private void Say(TMP_Text news, float seconds)
        {
            EndNews();
            _news = news;
            _left = seconds;
            Show(news, true);
            Show(_habit, false);
        }

        private void EndNews()
        {
            if (_news == null) return;
            Show(_news, false);
            Show(_habit, true);
            _news = null;
        }

        private void FollowTip()
        {
            bool isOpen = _table.Play != null && _table.Play.Stage == CaromStage.Aim && _table.IsTipOpen;
            int word = isOpen ? WordOf(_table.Tip) : -1;
            if (word != _word)
            {
                if (_word >= 0) Show(_words[_word], false);
                if (word >= 0) Show(_words[word], true);
                _word = word;
            }

            if (!isOpen) return;
            TableLayout layout = _table.Layout;
            Vector2 place = (_table.TipPlace.Word - layout.Safe.min) / layout.PixelsPerPoint;
            if (place == _wordPlace) return;
            _wordPlace = place;
            for (int i = 0; i < Words; i++) _words[i].rectTransform.anchoredPosition = place;
        }

        // 가장 많이 간 쪽의 낱말 하나
        private static int WordOf(Vector2 tip)
        {
            const int Centre = 0;
            const int Follow = 1;
            const int Draw = 2;
            const int Left = 3;
            const int Right = 4;
            if (tip == Vector2.zero) return Centre;
            if (Mathf.Abs(tip.y) >= Mathf.Abs(tip.x)) return tip.y > 0f ? Follow : Draw;
            return tip.x < 0f ? Left : Right;
        }

        private static void Show(TMP_Text text, bool isShown)
        {
            text.canvasRenderer.SetAlpha(isShown ? 1f : 0f);
        }
    }
}
