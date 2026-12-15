using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 자유 대전 (허브 §11.2): 칸을 누르면 다음 것으로 바뀐다. 고른 코스의 두 기록이 함께 보인다.
    /// 소품은 여기 없다: 언제나 하던 대로 대진 카드에서 고른다.
    /// </summary>
    public sealed class FreePage : MonoBehaviour
    {
        [SerializeField] private MatchMenuAsset _menu;

        [Header("Choices")]
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _courseButton;
        [SerializeField] private Button _partnerButton;
        [SerializeField] private Button _enemyButton;
        [SerializeField] private Button _levelButton;
        [SerializeField] private Button _orderButton;
        [SerializeField] private Button _mutatorButton;
        [SerializeField] private LocalizeStringEvent _map;
        [SerializeField] private TMP_Text _courseNumber;
        [SerializeField] private LocalizeStringEvent _partnerName;
        [SerializeField] private Image _partner;
        [SerializeField] private Image _enemyRunner;
        [SerializeField] private Image _enemyMate;
        [SerializeField] private LocalizeStringEvent _level;
        [SerializeField] private LocalizeStringEvent _order;
        [SerializeField] private LocalizeStringEvent _mutator;
        [SerializeField] private LocalizeStringEvent _mutatorNote;

        [Header("Records of the course")]
        [SerializeField] private LocalizeStringEvent _run;
        [SerializeField] private LocalizeStringEvent _hold;

        // 기록에 남지 않는 조건(순한 맛, 변형 규칙)이면 그렇다고 적는다
        [SerializeField] private CanvasGroup _noRecordNote;

        [Header("Keys")]
        [SerializeField] private string _mapPrefix;
        [SerializeField] private string _catPrefix;
        [SerializeField] private string _levelPrefix;
        [SerializeField] private string _mutatorPrefix;
        [SerializeField] private string _mutatorNotePrefix;
        [SerializeField] private string _noMutator;
        [SerializeField] private string _noMutatorNote;
        [SerializeField] private string _runFirst;
        [SerializeField] private string _blockFirst;
        [SerializeField] private string _noRecord;
        [SerializeField] private string _seconds;
        [SerializeField] private string _stopped;

        [Header("Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _backButton;

        private CourseRecords _records;
        private FreeChoice _choice;

        public event Action<FreeChoice> StartRequested;
        public event Action Closed;

        /// <summary>지금 고른 것.</summary>
        public FreeChoice Choice => _choice;

        private void Awake()
        {
            _records = Services.Get<CourseRecords>();
        }

        private void OnEnable()
        {
            _mapButton.onClick.AddListener(OnMapClicked);
            _courseButton.onClick.AddListener(OnCourseClicked);
            _partnerButton.onClick.AddListener(OnPartnerClicked);
            _enemyButton.onClick.AddListener(OnEnemyClicked);
            _levelButton.onClick.AddListener(OnLevelClicked);
            _orderButton.onClick.AddListener(OnOrderClicked);
            _mutatorButton.onClick.AddListener(OnMutatorClicked);
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            _choice = Services.Get<GameFlow>().Free ?? new FreeChoice { Level = _menu.NormalLevel };
            Show();
        }

        private void OnDisable()
        {
            _mapButton.onClick.RemoveListener(OnMapClicked);
            _courseButton.onClick.RemoveListener(OnCourseClicked);
            _partnerButton.onClick.RemoveListener(OnPartnerClicked);
            _enemyButton.onClick.RemoveListener(OnEnemyClicked);
            _levelButton.onClick.RemoveListener(OnLevelClicked);
            _orderButton.onClick.RemoveListener(OnOrderClicked);
            _mutatorButton.onClick.RemoveListener(OnMutatorClicked);
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        private void Show()
        {
            CourseAsset course = _menu.GetCourse(_choice.Course);
            PersonaAsset partner = _menu.GetCat(_choice.Partner);
            MutatorAsset mutator = _menu.GetMutator(_choice.Mutator);
            LineText.Write(_map, _mapPrefix + course.Map);
            _courseNumber.text = NumberText.Whole(_menu.NumberInMap(course));
            LineText.Write(_partnerName, _catPrefix + partner.PersonaName);
            _partner.sprite = FaceOf(partner);
            _enemyRunner.sprite = FaceOf(_menu.GetEnemy(_choice.Partner, _choice.SwapsEnemies, 0));
            _enemyMate.sprite = FaceOf(_menu.GetEnemy(_choice.Partner, _choice.SwapsEnemies, 1));
            LineText.Write(_level, _levelPrefix + _menu.GetLevel(_choice.Level).LevelName);
            LineText.Write(_order, _choice.BlocksFirst ? _blockFirst : _runFirst);
            LineText.Write(_mutator, mutator != null ? _mutatorPrefix + mutator.MutatorName : _noMutator);
            LineText.Write(_mutatorNote, mutator != null ? _mutatorNotePrefix + mutator.MutatorName : _noMutatorNote);
            ShowRecords(course.CourseName);

            // 엔딩 전의 시험용 길은 아무것도 적지 않는다 (GameSession)
            bool isTrial = !Services.Get<CampaignProgress>().IsEndingSeen;
            _noRecordNote.alpha = isTrial || mutator != null || _menu.IsGentle(_choice.Level) ? 1f : 0f;
        }

        private void ShowRecords(string course)
        {
            int run = _records.RunOf(course);
            if (run > 0) LineText.Write(_run, _seconds, LineText.Seconds(run));
            else LineText.Write(_run, _noRecord);

            HoldRecord hold = _records.HoldOf(course);
            if (hold.Ticks == 0) LineText.Write(_hold, _noRecord);
            else if (hold.Reach >= HoldRecord.FullReach) LineText.Write(_hold, _seconds, LineText.Seconds(hold.Ticks));
            else LineText.Write(_hold, _stopped, LineText.Seconds(hold.Ticks), NumberText.Whole(hold.Reach / HoldRecord.ReachPerPercent));
        }

        private static Sprite FaceOf(PersonaAsset cat)
        {
            return cat.Look.Poses.GetSprite(CatPose.Stand);
        }

        private void OnMapClicked()
        {
            _choice.Course = _menu.NextMap(_choice.Course);
            Show();
        }

        private void OnCourseClicked()
        {
            _choice.Course = _menu.NextCourseInMap(_choice.Course);
            Show();
        }

        private void OnPartnerClicked()
        {
            _choice.Partner = (_choice.Partner + 1) % _menu.CatCount;
            Show();
        }

        private void OnEnemyClicked()
        {
            _choice.SwapsEnemies = !_choice.SwapsEnemies;
            Show();
        }

        private void OnLevelClicked()
        {
            _choice.Level = (_choice.Level + 1) % _menu.LevelCount;
            Show();
        }

        private void OnOrderClicked()
        {
            _choice.BlocksFirst = !_choice.BlocksFirst;
            Show();
        }

        private void OnMutatorClicked()
        {
            _choice.Mutator = (_choice.Mutator + 1) % (_menu.MutatorCount + 1);
            Show();
        }

        private void OnStartButtonClicked()
        {
            StartRequested?.Invoke(_choice);
        }

        // 고르던 것은 남긴다: 나갔다 와도 처음부터 다시 누르지 않는다
        private void OnBackButtonClicked()
        {
            Services.Get<GameFlow>().Free = _choice;
            Closed?.Invoke();
        }
    }
}
