using UnityEngine;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 판 위의 칠판에 적히는 한 줄 (허브 §11): 늘 있는 줄 (상대의 버릇, 한 수의 줄), 잠깐 적히는 까닭, 첫 판에서 한 번만 하는 말. 자리를 고르는 동안 아래에 서는 안내도 여기서 켜고 끈다.
    /// 판을 치는 동안에는 할당하지 않는다: 줄마다 글을 만들어 두고 비치기만 바꾼다.
    /// </summary>
    public sealed class BoardLines : MonoBehaviour
    {
        private const float NewsSeconds = 1.8f;

        // 차례가 왜 끝났는지는 눈이 당구대에 가 있을 때 뜬다. 더 오래 둔다.
        private const float ReasonSeconds = 3f;
        private const float FailureSeconds = 4f;
        private const float SlotSeconds = 2.7f;

        [SerializeField] private GameTable _table;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private TMP_Text _again;
        [SerializeField] private TMP_Text _againLost;
        [SerializeField] private TMP_Text _turnSpent;
        [SerializeField] private TMP_Text _rivalAgain;
        [SerializeField] private TMP_Text _rivalAgainLost;
        [SerializeField] private TMP_Text _rivalTurnSpent;
        [SerializeField] private TMP_Text _cueSpared;
        [SerializeField] private TMP_Text _fillSlots;
        [SerializeField] private TMP_Text _whySit;
        [SerializeField] private TMP_Text _holdToSee;
        [SerializeField] private TMP_Text _saveFailed;
        [SerializeField] private TMP_Text _seatPrompt;

        private FirstTips _tips;
        private SaveSystem _saves;
        private TMP_Text _news;
        private string _usual = string.Empty;
        private float _untilUsual = float.PositiveInfinity;
        private bool _hasTips;
        private bool _isFailureTold;

        // 지금 적힌 것이 상대가 한 일이다
        private bool _isOfRival;

        private TMP_Text[] All => new[] { _again, _againLost, _turnSpent, _rivalAgain, _rivalAgainLost, _rivalTurnSpent, _cueSpared, _fillSlots, _whySit, _holdToSee, _saveFailed, _seatPrompt };

        private void Awake()
        {
            // 이 화면이 GameScreen 보다 먼저 깨어날 수도 있다
            GameServices.EnsureRegistered();
            _tips = Services.Get<FirstTips>();
            _saves = Services.Get<SaveSystem>();
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void Update()
        {
            _untilUsual -= Time.deltaTime;
            if (_untilUsual <= 0f) MoveOn();
        }

        /// <summary>앞의 판에서 적던 것을 모두 지운다. 앉기 전에 거둔 첫 말은 하지 않은 말로 남는다.</summary>
        public void Clear()
        {
            EndNews();
            _tips.Withdraw();
            _hasTips = false;
            _usual = string.Empty;
            _line.text = string.Empty;
            foreach (TMP_Text text in All) Show(text, false);
        }

        /// <summary>한 수나 끝난 판의 줄 하나만 적는다.</summary>
        public void Write(string text)
        {
            Clear();
            _usual = text;
            _line.text = text;
        }

        /// <summary>이제 열 판의 줄이다. 판을 열기 바로 앞에 부른다.</summary>
        /// <param name="usual">상대의 버릇.</param>
        /// <param name="isRivalFirst">상대가 먼저 친다: 그 까닭부터 말하고, 첫 샷이 나가면 버릇을 적는다.</param>
        /// <param name="hasTips">처음 하는 말을 하는 판이다.</param>
        public void BeginMatch(string usual, bool isRivalFirst, bool hasTips)
        {
            Write(usual);
            _hasTips = hasTips;
            if (isRivalFirst) _line.text = GameText.Find(GameText.BoardRivalFirst);
        }

        /// <summary>판이 열렸다. 처음이면 무엇을 채우면 이기는지 말하며 칸을 가리킨다.</summary>
        public void PointAtSlots()
        {
            if (!_hasTips || _tips.IsTold(FirstTip.FillSlots) || _news != null) return;
            _tips.Say(FirstTip.FillSlots);
            SayNews(_fillSlots, float.PositiveInfinity);
            _table.PointAtSlots(SlotSeconds);
        }

        private void OnHappened(PlayMoment moment)
        {
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    if (_table.Play.Problem == null) SayUsual();
                    break;
                case PlayMomentKind.Again:
                    if (moment.Side == MatchPlay.Me) SayNews(_again, NewsSeconds);
                    else SayOfRival(_rivalAgain);
                    break;
                case PlayMomentKind.AgainLost:
                    if (moment.Side == MatchPlay.Me) SayNews(_againLost, ReasonSeconds);
                    break;
                case PlayMomentKind.TurnSpent:
                    if (moment.Side == MatchPlay.Me) SayNews(_turnSpent, ReasonSeconds);
                    break;
                case PlayMomentKind.Hushed:
                    if (moment.Side == MatchPlay.Rival) SayWhyRivalStops(_table.Play.Match.LastShot);
                    break;
                case PlayMomentKind.CueSpared:
                    if (moment.Side == MatchPlay.Me) SayNews(_cueSpared, ReasonSeconds);
                    else SayOfRival(_cueSpared);
                    break;
                case PlayMomentKind.AimAsked:
                    if (_isOfRival) SayUsual();
                    break;
                case PlayMomentKind.SeatAsked:
                    Show(_seatPrompt, true);
                    if (_news == null) SayTip();
                    break;
                case PlayMomentKind.Seated:
                    if (moment.Side != MatchPlay.Me) break;
                    Show(_seatPrompt, false);
                    if (_news == _whySit || _news == _holdToSee) SayUsual();
                    break;
            }

            TellFailure();
        }

        // 상대의 차례가 왜 끝나는지는 공이 멎자마자 말한다: 내 차례가 시작되면 걷으므로 그 사이에 읽어야 한다
        private void SayWhyRivalStops(in ShotOutcome outcome)
        {
            if (_table.Play.Problem != null || _table.Play.Match.Phase == MatchPhase.Over) return;
            if (outcome.IsAgainLost) SayOfRival(_rivalAgainLost);
            else if (outcome.Direct > 0 && !outcome.IsAgain) SayOfRival(_rivalTurnSpent);
        }

        private void SayOfRival(TMP_Text news)
        {
            SayNews(news, ReasonSeconds);
            _isOfRival = true;
        }

        // 못 쓰게 된 순간에 한 번만 말한다. 다시 써지면 다음 실패를 또 말한다.
        private void TellFailure()
        {
            if (!_saves.IsFailing)
            {
                _isFailureTold = false;
            }
            else if (!_isFailureTold)
            {
                _isFailureTold = true;
                SayNews(_saveFailed, FailureSeconds);
            }
        }

        private void SayUsual()
        {
            EndNews();
            _line.text = _usual;
        }

        // 잠깐 적은 줄이 지나갔다. 아직 자리를 고르고 있으면 미뤄 둔 첫 말을 한다.
        private void MoveOn()
        {
            SayUsual();
            if (_table.Play != null && _table.Play.Stage == PlayStage.Seat) SayTip();
        }

        // 첫 판에서 자리를 고를 때마다 하나씩, 앉을 때까지 적혀 있다
        private void SayTip()
        {
            if (!_hasTips) return;
            if (!_tips.IsTold(FirstTip.WhySit)) SayTip(FirstTip.WhySit, _whySit);
            else if (!_tips.IsTold(FirstTip.HoldToSee)) SayTip(FirstTip.HoldToSee, _holdToSee);
        }

        private void SayTip(FirstTip tip, TMP_Text text)
        {
            _tips.Say(tip);
            SayNews(text, float.PositiveInfinity);
        }

        // 잠깐 적었다가 늘 있는 줄로 돌아간다
        private void SayNews(TMP_Text news, float seconds)
        {
            EndNews();
            _news = news;
            Show(news, true);
            Show(_line, false);
            _untilUsual = seconds;
        }

        private void EndNews()
        {
            _untilUsual = float.PositiveInfinity;
            _isOfRival = false;
            if (_news == null) return;
            Show(_news, false);
            Show(_line, true);
            _news = null;
        }

        // 켜고 끄거나 글을 바꾸면 치는 동안 메모리가 할당된다. 다 만들어 두고 비치기만 바꾼다.
        private static void Show(TMP_Text text, bool isShown)
        {
            text.canvasRenderer.SetAlpha(isShown ? 1f : 0f);
        }
    }
}
