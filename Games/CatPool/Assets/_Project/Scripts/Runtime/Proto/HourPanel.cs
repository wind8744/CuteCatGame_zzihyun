using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>시제품의 판 고르기: 시각 다섯, 공 소리 셋. 판이 끝나면 다시 뜬다. 진 쪽이 다음 판을 먼저 친다. 벽시계(S5b)가 오면 버린다.</summary>
    public sealed class HourPanel : MonoBehaviour
    {
        private const float AfterEnd = 1.8f;
        private const float NewsSeconds = 1.8f;

        // 차례가 왜 끝났는지는 눈이 당구대에 가 있을 때 뜬다. 더 오래 둔다.
        private const float ReasonSeconds = 3f;

        // 처음 하는 말은 9시 판에서만 한다
        private const int TipHour = 0;

        [SerializeField] private GameTable _table;
        [SerializeField] private TableSounds _sounds;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _menu;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private TMP_Text _again;
        [SerializeField] private TMP_Text _againLost;
        [SerializeField] private TMP_Text _turnSpent;
        [SerializeField] private TMP_Text _cueSpared;
        [SerializeField] private TMP_Text _whySit;
        [SerializeField] private TMP_Text _holdToSee;
        [SerializeField] private TMP_Text _seatPrompt;
        [SerializeField] private RivalAsset[] _rivals;
        [SerializeField] private string[] _lines;
        [SerializeField] private Button[] _hours;
        [SerializeField] private Button[] _ballSounds;

        private int _first = MatchPlay.Me;
        private string _habitLine;
        private float _untilPanel = float.PositiveInfinity;
        private float _untilHabit = float.PositiveInfinity;
        private TMP_Text _news;
        private FirstTips _tips;
        private bool _hasTips;

        /// <summary>고를 수 있는 판의 수.</summary>
        internal int Count => _rivals.Length;

        private void Awake()
        {
            for (int i = 0; i < _hours.Length; i++)
            {
                int hour = i;
                _hours[i].onClick.AddListener(() => Open(hour, (ulong)DateTime.UtcNow.Ticks));
            }

            for (int i = 0; i < _ballSounds.Length; i++)
            {
                var sound = (BallSound)i;
                _ballSounds[i].onClick.AddListener(() => Choose(sound));
            }

            // 이 화면이 GameScreen 보다 먼저 깨어날 수도 있다
            GameServices.EnsureRegistered();
            _tips = Services.Get<FirstTips>();
            _menu.onClick.AddListener(ShowPanel);
            ShowPanel();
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
            _untilHabit -= Time.deltaTime;
            if (_untilHabit <= 0f) MoveOn();
            _untilPanel -= Time.deltaTime;
            if (_untilPanel <= 0f) ShowPanel();
        }

        /// <summary>그 시각의 판을 연다.</summary>
        internal void Open(int hour, ulong seed)
        {
            _untilPanel = float.PositiveInfinity;
            _panel.SetActive(false);
            _hasTips = hour == TipHour;
            _menu.gameObject.SetActive(true);

            // 상대가 먼저 치면 그 까닭부터 말하고, 첫 샷이 나가면 버릇을 적는다
            _habitLine = TextOf(_lines[hour]);
            EndNews();
            _line.text = _first == MatchPlay.Rival ? TextOf(GameText.BoardRivalFirst) : _habitLine;
            _table.Open(_rivals[hour], seed, _first);
        }

        private void ShowPanel()
        {
            _untilPanel = float.PositiveInfinity;
            EndNews();
            Show(_again, false);
            Show(_againLost, false);
            Show(_turnSpent, false);
            Show(_cueSpared, false);
            Show(_whySit, false);
            Show(_holdToSee, false);
            Show(_seatPrompt, false);
            _table.Close();
            _line.text = string.Empty;
            _menu.gameObject.SetActive(false);
            _panel.SetActive(true);
            Mark();
        }

        private void Choose(BallSound sound)
        {
            _sounds.Choose(sound);
            Mark();
        }

        // 고른 소리만 또렷하다
        private void Mark()
        {
            const float Resting = 0.45f;
            for (int i = 0; i < _ballSounds.Length; i++) _ballSounds[i].image.color = new Color(1f, 1f, 1f, i == (int)_sounds.Ball ? 1f : Resting);
        }

        private void OnHappened(PlayMoment moment)
        {
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    SayHabit();
                    break;
                case PlayMomentKind.Again:
                    SayNews(_again, NewsSeconds);
                    break;
                case PlayMomentKind.AgainLost:
                    SayNews(_againLost, ReasonSeconds);
                    break;
                case PlayMomentKind.TurnSpent:
                    SayNews(_turnSpent, ReasonSeconds);
                    break;
                case PlayMomentKind.CueSpared:
                    SayNews(_cueSpared, ReasonSeconds);
                    break;
                case PlayMomentKind.SeatAsked:
                    Show(_seatPrompt, true);
                    if (_news == null) SayTip();
                    break;
                case PlayMomentKind.Seated:
                    Show(_seatPrompt, false);
                    if (_news == _whySit || _news == _holdToSee) SayHabit();
                    break;
                case PlayMomentKind.Won:
                    _first = PoolMatch.Sides - 1 - moment.Side;
                    EndNews();
                    _line.text = TextOf(moment.Side == MatchPlay.Me ? GameText.GameWon : GameText.GameLost);
                    _untilPanel = AfterEnd;
                    break;
            }
        }

        private void SayHabit()
        {
            EndNews();
            _line.text = _habitLine;
        }

        // 잠깐 적은 줄이 지나갔다. 아직 자리를 고르고 있으면 미뤄 둔 첫 말을 한다.
        private void MoveOn()
        {
            SayHabit();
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
            _tips.Tell(tip);
            SayNews(text, float.PositiveInfinity);
        }

        // 잠깐 적었다가 버릇의 줄로 돌아간다
        private void SayNews(TMP_Text news, float seconds)
        {
            EndNews();
            _news = news;
            Show(news, true);
            Show(_line, false);
            _untilHabit = seconds;
        }

        private void EndNews()
        {
            _untilHabit = float.PositiveInfinity;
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

        private static string TextOf(string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);
        }
    }
}
