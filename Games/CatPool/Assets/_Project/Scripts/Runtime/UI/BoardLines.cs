using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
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

        // 상대의 한 번 더는 적어도 이만큼 적혀 있다. 빨리 감아 다음 까닭이 먼저 오면 그 까닭이 기다린다.
        private const float LeastAgainSeconds = 1.5f;
        private const float SlotSeconds = 2.7f;

        // 자리의 뜻을 한 번 더 말하는 판. 여기서부터 자리가 이기고 지는 것을 가른다.
        private const int SecondHour = 10;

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
        [SerializeField] private TMP_Text _sitRule;
        [SerializeField] private TMP_Text _saveFailed;
        [SerializeField] private TMP_Text _seatPrompt;

        [Header("One shots")]
        [SerializeField] private TMP_Text _missedCue;
        [SerializeField] private TMP_Text _missedRival;
        [SerializeField] private TMP_Text _missedOne;
        [SerializeField] private TMP_Text _seatStays;
        [SerializeField] private TMP_Text _hintSeat;
        [SerializeField] private TMP_Text _hintMore;
        [SerializeField] private TMP_Text _hintAim;

        [Header("For two, by side")]
        [SerializeField] private TMP_Text[] _duoSeats;
        [SerializeField] private PassBar[] _passes;

        // 이 문제에서 이미 말한 것
        private readonly HashSet<TMP_Text> _told = new HashSet<TMP_Text>();

        // 방금 못 푼 까닭. 다음 샷까지 서 있다.
        private TMP_Text _miss;
        private bool _hasMissed;
        private bool _isSeatStayTold;

        private FirstTips _tips;
        private SaveSystem _saves;
        private TMP_Text _news;
        private float _newsTime;

        // 앞의 줄을 읽을 동안 기다리는 까닭
        private TMP_Text _waiting;
        private string _usual = string.Empty;
        private float _untilUsual = float.PositiveInfinity;

        // 처음 하는 말을 하는 판의 시각. 그런 판이 아니면 NightHours.None 이다.
        private int _tipHour;
        private FirstTip _tip;

        // 둘이서: 이 판에서 자리의 뜻을 이미 들은 편
        private readonly bool[] _knowsRule = new bool[PoolMatch.Sides];
        private bool _isFailureTold;

        private TMP_Text[] All => new[] { _again, _againLost, _turnSpent, _rivalAgain, _rivalAgainLost, _rivalTurnSpent, _cueSpared, _fillSlots, _whySit, _holdToSee, _sitRule, _saveFailed, _seatPrompt, _missedCue, _missedRival, _missedOne, _seatStays, _hintSeat, _hintMore, _hintAim };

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
            _newsTime += Time.deltaTime;
            if (_untilUsual <= 0f) MoveOn();
            if (_news == null) SayTip();
        }

        /// <summary>앞의 판에서 적던 것을 모두 지운다. 앉기 전에 거둔 첫 말은 하지 않은 말로 남는다.</summary>
        public void Clear()
        {
            EndNews();
            _tips.Withdraw();
            _tipHour = NightHours.None;
            Array.Clear(_knowsRule, 0, _knowsRule.Length);
            _told.Clear();
            _miss = null;
            _hasMissed = false;
            _usual = string.Empty;
            _line.text = string.Empty;
            foreach (TMP_Text text in All) Show(text, false);
            foreach (TMP_Text text in _duoSeats) Show(text, false);
            foreach (PassBar bar in _passes) bar.Show(false);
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
        /// <param name="tipHour">그 시각의 밤 판이다: 처음 하는 말을 할 수 있다. 진심이나 둘이서면 NightHours.None 이다.</param>
        public void BeginMatch(string usual, bool isRivalFirst, int tipHour)
        {
            Write(usual);
            _tipHour = tipHour;
            if (isRivalFirst) _line.text = GameText.Find(GameText.BoardRivalFirst);
        }

        /// <summary>판이 열렸다. 처음이면 무엇을 채우면 이기는지 말하며 칸을 가리킨다.</summary>
        public void PointAtSlots()
        {
            if (!HasTips || _tips.IsTold(FirstTip.FillSlots) || _news != null) return;
            SayTip(FirstTip.FillSlots, _fillSlots);
            _table.PointAtSlots(SlotSeconds);
        }

        // 둘이서 치는 판에서는 두 편의 일을 모두 "바로 넣었다" 처럼 누구인지 말하지 않는 줄로 적는다: 누구 차례인지는 칠판의 등과 띠가 말한다
        private void OnHappened(PlayMoment moment)
        {
            bool isByHand = _table.Play.IsByHand(moment.Side);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    _miss = null;
                    TurnPage(moment.Side);
                    break;
                case PlayMomentKind.Unsolved:
                    SayMiss();
                    break;
                case PlayMomentKind.Again:
                    if (isByHand) SayNews(_again, NewsSeconds);
                    else SayNews(_rivalAgain, ReasonSeconds);
                    break;
                case PlayMomentKind.AgainLost:
                    if (isByHand) SayNews(_againLost, ReasonSeconds);
                    break;
                case PlayMomentKind.TurnSpent:
                    if (isByHand) SayNews(_turnSpent, ReasonSeconds);
                    break;
                case PlayMomentKind.Hushed:
                    if (!isByHand) SayWhyRivalStops(_table.Play.Match.LastShot);
                    break;
                case PlayMomentKind.CueSpared:
                    SayAfterAgain(_cueSpared);
                    break;
                case PlayMomentKind.AimAsked:
                    // 상대의 차례에 뜬 줄은 모두 내 차례에도 참이다. 빨리 감아도 겨누는 동안 다 읽게 둔다.
                    foreach (PassBar bar in _passes) bar.Show(false);
                    SayDue();
                    break;
                case PlayMomentKind.PassAsked:
                    _passes[moment.Side].Show(true);
                    break;
                case PlayMomentKind.SeatAsked:
                    Show(PromptOf(moment.Side), true);
                    SayDue();
                    break;
                case PlayMomentKind.Seated:
                    if (!isByHand) break;
                    Show(PromptOf(moment.Side), false);
                    if (_table.Play.IsDuo && _news == _sitRule) _knowsRule[moment.Side] = true;
                    if (_news == _whySit || _news == _holdToSee || _news == _sitRule) SayUsual();
                    break;
            }

            TellFailure();
        }

        private TMP_Text PromptOf(int side) => _table.Play.IsDuo ? _duoSeats[side] : _seatPrompt;

        // 색 공이 떨어졌는데 되돌아가면 고장으로 읽힌다. 까닭을 말하고, 할 말이 더 있으면 그 뒤에 이어 한다.
        private void SayMiss()
        {
            _hasMissed = true;
            _miss = LineOf(_table.Play.Problem.MissOf(_table.Play.Match.LastShot));
            if (_miss != null) SayNews(_miss, FindDue() == null ? float.PositiveInfinity : ReasonSeconds);
        }

        private TMP_Text LineOf(OneShotMiss miss)
        {
            switch (miss)
            {
                case OneShotMiss.CueLost: return _missedCue;
                case OneShotMiss.RivalTook: return _missedRival;
                case OneShotMiss.OneLeft: return _missedOne;
                default: return null;
            }
        }

        // 힌트나 자리의 말. 까닭을 읽을 동안은 기다린다.
        private void SayDue()
        {
            bool isReading = _miss != null && _news == _miss && !float.IsPositiveInfinity(_untilUsual);
            if (isReading || _table.Play.Problem == null) return;
            TMP_Text due = FindDue();
            if (due == null) return;
            _told.Add(due);
            if (due == _seatStays) _isSeatStayTold = true;
            SayNews(due, FailureSeconds);
        }

        // 아직 안 한 말. 힌트는 처음 나올 때마다 힌트라고 말하고, 자리가 그대로인 것은 켠 동안 한 번만 말한다.
        private TMP_Text FindDue()
        {
            OneShot problem = _table.Play.Problem;
            bool isInPlace = !problem.AsksSeat || _table.Play.SeatOf(MatchPlay.Me) == problem.AnswerSeat;
            TMP_Text hint = _table.Tries >= LessonView.TriesToAimOf(problem) ? (isInPlace ? _hintAim : _hintMore)
                : _table.Tries >= LessonView.TriesToSeat ? _hintSeat : null;
            if (hint != null && !_told.Contains(hint)) return hint;
            return _hasMissed && problem.AsksSeat && !_isSeatStayTold ? _seatStays : null;
        }

        // 새 샷이 나갔다. 내가 쳤으면 그 전의 이야기는 끝이다. 상대가 쳤으면 읽고 있던 줄은 제 때를 다 채운다:
        // 상대는 1.8 초 만에, 빨리 감으면 0.6 초 만에 치므로 여기서 걷으면 읽을 수 없다.
        private void TurnPage(int side)
        {
            if (!_table.Play.IsByHand(side)) KeepUnreadTip();
            if (_table.Play.IsByHand(side) || float.IsPositiveInfinity(_untilUsual)) SayUsual();
            else _line.text = _usual;
        }

        // 상대의 차례가 왜 끝나는지는 공이 멎자마자 말한다: 그 까닭이 "이제 내 차례다" 까지 말한다
        private void SayWhyRivalStops(in ShotOutcome outcome)
        {
            if (_table.Play.Problem != null || _table.Play.Match.Phase == MatchPhase.Over) return;
            if (outcome.IsAgainLost) SayAfterAgain(_rivalAgainLost);
            else if (outcome.Direct > 0 && !outcome.IsAgain) SayAfterAgain(_rivalTurnSpent);
        }

        private void SayAfterAgain(TMP_Text reason)
        {
            if (_news != _rivalAgain || _newsTime >= LeastAgainSeconds)
            {
                SayNews(reason, ReasonSeconds);
                return;
            }

            _waiting = reason;
            _untilUsual = LeastAgainSeconds - _newsTime;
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

        // 잠깐 적은 줄이 지나갔다
        private void MoveOn()
        {
            if (_waiting != null)
            {
                SayNews(_waiting, ReasonSeconds);
                return;
            }

            SayUsual();
            if (_table.Play != null && _table.Play.Problem != null) SayNextOfProblem();
        }

        private void SayNextOfProblem()
        {
            SayDue();
            if (_news == null && _miss != null) SayNews(_miss, float.PositiveInfinity);
        }

        // 처음 하는 말은 9시와 10시의 밤 판에서만 한다
        private bool HasTips => _tipHour == NightHours.First || IsAtTen;
        private bool IsAtTen => _tipHour == SecondHour;

        // 자리를 고를 때마다 하나씩, 앉을 때까지 적혀 있다. 다른 소식을 읽는 동안에는 기다리고, 끝내 못 했으면 다음에 자리를 고를 때 한다.
        private void SayTip()
        {
            MatchPlay play = _table.Play;
            if (play == null || play.Stage != PlayStage.Seat || play.Problem != null) return;
            if (play.IsDuo)
            {
                if (!_knowsRule[play.Holder]) SayNews(_sitRule, float.PositiveInfinity);
                return;
            }

            if (HasTips && TryFindTip(play, out FirstTip tip, out TMP_Text text)) SayTip(tip, text);
        }

        private bool TryFindTip(MatchPlay play, out FirstTip tip, out TMP_Text text)
        {
            tip = FirstTip.SitRuleAtTen;
            text = _sitRule;
            if (IsAtTen && !_tips.IsTold(tip)) return true;

            // 점선이 가리키는 구멍에 앉을 수 있을 때만 막아 보라고 한다. 아직 저쪽이 생각하고 있으면 기다린다.
            if (!play.TryGetLook(out int ball, out int pocket)) return false;
            tip = FirstTip.WhySit;
            text = _whySit;
            if (!_tips.IsTold(tip) && ball != BallSet.None && pocket != BallSet.None && play.Match.CanSit(pocket)) return true;
            tip = FirstTip.HoldToSee;
            text = _holdToSee;
            if (!_tips.IsTold(tip)) return true;
            tip = FirstTip.SitRule;
            text = _sitRule;
            return !IsAtTen && !_tips.IsTold(tip);
        }

        private void SayTip(FirstTip tip, TMP_Text text)
        {
            _tips.Say(tip);
            _tip = tip;
            SayNews(text, float.PositiveInfinity);
        }

        private bool IsTip(TMP_Text text) => text == _fillSlots || text == _whySit || text == _holdToSee || text == _sitRule;

        // 다 읽히기 전에 다른 소식이나 상대의 샷에 밀린 첫 말은 하지 않은 말로 남는다
        private void KeepUnreadTip()
        {
            if (_news != null && IsTip(_news) && _newsTime < ReasonSeconds) _tips.Withdraw(_tip);
        }

        // 잠깐 적었다가 늘 있는 줄로 돌아간다
        private void SayNews(TMP_Text news, float seconds)
        {
            KeepUnreadTip();
            EndNews();
            _news = news;
            _newsTime = 0f;
            Show(news, true);
            Show(_line, false);
            _untilUsual = seconds;
        }

        private void EndNews()
        {
            _untilUsual = float.PositiveInfinity;
            _waiting = null;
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
