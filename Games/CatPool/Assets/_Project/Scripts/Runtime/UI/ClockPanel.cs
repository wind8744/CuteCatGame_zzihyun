using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.Core;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 벽시계 (허브 §10.1): 판을 고르는 화면이자 밤이 어디까지 왔는지의 지도다. 이긴 시각에는 발자국, 두고 간 시각에는 끊긴 고리, 아직인 시각은 흐리다. 바늘은 지금 시각을 가리킨다.
    /// 여기서는 고르기만 한다: 무엇을 열지는 NightScreen 이 듣고 정한다.
    /// </summary>
    public sealed class ClockPanel : MonoBehaviour
    {
        /// <summary>엔딩의 시각.</summary>
        public const int EndingHour = 7;

        private const int OnTheClock = 12;
        private const float DegreesPerHour = 30f;
        private const float HandSeconds = 0.7f;
        private const float ClosedSeconds = 2.6f;

        [SerializeField] private NightAsset _nightAsset;
        [SerializeField] private ClockHour[] _hours;
        [SerializeField] private RectTransform _hand;
        [SerializeField] private SaveNotice _notice;
        [SerializeField] private ClockCard _card;
        [SerializeField] private GameObject _actions;
        [SerializeField] private Button _play;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _skip;
        [SerializeField] private Button _hard;
        [SerializeField] private Image _hardMark;
        [SerializeField] private GameObject _fold;
        [SerializeField] private TMP_Text _foldLine;
        [SerializeField] private GameObject _foldCost;
        [SerializeField] private Button _foldYes;
        [SerializeField] private Button _foldNo;
        [SerializeField] private Button _shelf;
        [SerializeField] private SoundSetAsset _sounds;

        private NightBook _night;
        private MatchBook _match;
        private int _picked;
        private bool _isHard;
        private float _handFrom;
        private float _handTo;
        private float _handTime = 1f;
        private float _untilHabit = float.PositiveInfinity;
        private float _untilStamped = float.PositiveInfinity;

        /// <summary>그 시각의 판을 새로 치겠다 (시각, 진심인가). 하던 판이 있었으면 접겠다고 답한 뒤다.</summary>
        public event Action<int, bool> Played;
        public event Action Resumed;
        public event Action Skipped;
        public event Action EndingAsked;

        /// <summary>한 수의 목록을 보겠다.</summary>
        public event Action ShelfAsked;

        /// <summary>바늘이 도는 중인가.</summary>
        public bool IsMoving => gameObject.activeInHierarchy && _handTime < 1f;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _night = Services.Get<NightBook>();
            _match = Services.Get<MatchBook>();
            foreach (ClockHour hour in _hours)
            {
                int number = hour.Hour;
                hour.Button.onClick.AddListener(() => OnHourClicked(number));
            }

            _play.onClick.AddListener(OnPlayClicked);
            _resume.onClick.AddListener(() => Resumed?.Invoke());
            _skip.onClick.AddListener(() => Skipped?.Invoke());
            _hard.onClick.AddListener(OnHardClicked);
            _foldYes.onClick.AddListener(() => Played?.Invoke(_picked, _isHard));
            _foldNo.onClick.AddListener(KeepGoing);
            _shelf.onClick.AddListener(() => ShelfAsked?.Invoke());
        }

        private void Update()
        {
            foreach (ClockHour hour in _hours) hour.Tick(Time.deltaTime);
            _untilStamped -= Time.deltaTime;
            if (_untilStamped <= 0f)
            {
                _untilStamped = float.PositiveInfinity;
                _sounds.Play(PoolSoundId.ChalkMark);
            }

            _untilHabit -= Time.deltaTime;
            if (_untilHabit <= 0f) SayHabit();
            if (_handTime >= 1f) return;
            _handTime = Mathf.Min(1f, _handTime + Time.deltaTime / HandSeconds);
            Turn(Mathf.Lerp(_handFrom, _handTo, Mathf.SmoothStep(0f, 1f, _handTime)));
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused) _notice.Refresh();
        }

        /// <summary>시계를 연다.</summary>
        /// <param name="from">바늘이 이 시각에서 지금 시각으로 돈다. 방금 이긴 시각이면 발자국이 찍힌다. 없으면 NightHours.None.</param>
        public void Open(int from)
        {
            gameObject.SetActive(true);
            int now = NowOnTheClock();
            _isHard = false;
            _picked = _night.Now != NightHours.None ? _night.Now : from != NightHours.None ? from : NightHours.Last;
            _handTo = -DegreesPerHour * now;
            _handTime = 1f;
            _untilStamped = float.PositiveInfinity;
            if (from != NightHours.None && from != now)
            {
                _handFrom = _handTo + DegreesPerHour * ((now - from + OnTheClock) % OnTheClock);
                _handTime = 0f;
                _sounds.Play(PoolSoundId.ClockWind);
                if (_night.MarkOf(from).IsWon) Stamp(from);
            }

            Turn(_handTime < 1f ? _handFrom : _handTo);
            if (_match.IsUnfinished) KeepGoing();
            else AskFold(false);
            _notice.Refresh();
        }

        public void Close()
        {
            _notice.Forget();
            gameObject.SetActive(false);
        }

        // 발자국이 내려앉는 때에 소리가 난다
        private void Stamp(int hour)
        {
            Find(hour).Stamp();
            _untilStamped = ClockHour.StampSeconds;
        }

        // 열 판을 다 지났으면 엔딩의 시각에 가 있다
        private int NowOnTheClock() => _night.Now == NightHours.None ? EndingHour : _night.Now;

        private void OnHourClicked(int hour)
        {
            if (!Find(hour).IsOpen)
            {
                AskFold(false);
                _card.SayClosed(string.Format(GameText.Find(GameText.ClockClosed), _night.Now));
                _untilHabit = ClosedSeconds;
                return;
            }

            if (hour == EndingHour)
            {
                EndingAsked?.Invoke();
                return;
            }

            _picked = hour;
            if (_match.IsUnfinished) _isHard = _match.Hour == hour && _match.IsHard;
            AskFold(false);
        }

        // 하던 판의 시각으로 간다. 거기에 이어 하기가 있다.
        private void KeepGoing()
        {
            _picked = _match.Hour;
            _isHard = _match.IsHard;
            AskFold(false);
        }

        private void SayHabit()
        {
            _untilHabit = float.PositiveInfinity;
            _card.SayClosed(null);
        }

        private void OnHardClicked()
        {
            _isHard = !_isHard;
            AskFold(false);
        }

        private void OnPlayClicked()
        {
            if (_match.IsUnfinished) AskFold(true);
            else Played?.Invoke(_picked, _isHard);
        }

        // 카드의 자리에 하던 판을 접을지 묻거나, 고른 시각을 말한다
        private void AskFold(bool isAsking)
        {
            _untilHabit = float.PositiveInfinity;
            _fold.SetActive(isAsking);
            _card.gameObject.SetActive(!isAsking);
            _actions.SetActive(!isAsking);
            Mark();
            if (!isAsking) return;
            _foldLine.text = string.Format(GameText.Find(GameText.FoldAsk), _match.Hour);
            _foldCost.SetActive(_match.HasShot && !_match.IsHard);
        }

        private void Mark()
        {
            int now = _night.Now;
            bool isPassed = now == NightHours.None;
            foreach (ClockHour hour in _hours)
            {
                if (hour.Hour == EndingHour)
                {
                    hour.Mark(false, false, false, isPassed, false, false);
                    continue;
                }

                HourMark mark = _night.MarkOf(hour.Hour);
                hour.Mark(mark.IsWon, mark.IsSkipped, mark.IsHardWon, _night.HasReached(hour.Hour), hour.Hour == _picked, _match.IsUnfinished && hour.Hour == _match.Hour);
            }

            bool isMine = _match.IsUnfinished && _match.Hour == _picked && _match.IsHard == _isHard;
            _resume.gameObject.SetActive(isMine);
            _play.gameObject.SetActive(!isMine);
            _skip.gameObject.SetActive(_night.CanSkip && _picked == now);
            _hard.gameObject.SetActive(_night.IsEndingSeen);
            _hardMark.enabled = _isHard;
            if (_nightAsset.TryGet(_picked, out RivalAsset rival)) _card.Show(rival, _isHard);
        }

        private ClockHour Find(int hour) => Array.Find(_hours, candidate => candidate.Hour == hour);

        private void Turn(float degrees)
        {
            _hand.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
