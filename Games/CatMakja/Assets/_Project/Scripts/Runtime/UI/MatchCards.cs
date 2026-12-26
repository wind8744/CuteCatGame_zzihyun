using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 경기 사이의 카드 둘 (허브 §4.2): 처음의 대진 카드와 가운데의 공수 교대 카드. 조금 본 뒤에는 화면 어디든 눌러 넘긴다.
    /// 카드는 시뮬레이션이 서 있을 때만 뜨므로 오브젝트를 켜고 꺼도 된다.
    /// </summary>
    public sealed class MatchCards : MonoBehaviour
    {
        [SerializeField] private GameObject _lineup;
        [SerializeField] private GameObject _swap;

        // 교대 카드의 두 모습: 이번에 달린다, 이번에 막는다
        [SerializeField] private GameObject _swapRun;
        [SerializeField] private GameObject _swapBlock;

        // 우리가 달릴 차례인데 이 판에 달리는 사람이 짝꿍이다 (M2 S7b): 달리는 모습의 자리에 짝꿍이 서고, 나는 응원한다고 알린다
        [SerializeField] private GameObject _swapRest;
        [SerializeField] private ScoreLabel _record;
        [SerializeField] private LineupFace[] _faces = Array.Empty<LineupFace>();

        // 달릴 차례의 글 둘: 보통의 것, 그리고 판이 갈리는 마지막 경기의 "N초 안에 뚫어라" (허브 §11.1)
        [SerializeField] private GameObject _runRole;
        [SerializeField] private LocalizeStringEvent _deadline;

        // 화면을 덮는 투명한 판. HUD 의 맨 뒤에 있다: 스틱과 밀치기가 손가락을 먼저 받아야 카드부터 쥔 엄지가 시작하는 순간 먹는다.
        [SerializeField] private Button _skipArea;
        [SerializeField] private CanvasGroup _skipHint;

        private EventBus _bus;
        private bool _hasStage;
        private MatchStage _stage;
        private bool _isDecider;
        private bool _playerRests;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _skipArea.onClick.AddListener(OnSkipAreaClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _skipArea.onClick.RemoveListener(OnSkipAreaClicked);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _hasStage = false;
        }

        private void OnLineupReady(LineupReady lineup)
        {
            if (lineup.Mode == MatchMode.Practice) return;
            _isDecider = lineup.IsDecider;
            _playerRests = lineup.PlayerRests;
            foreach (LineupFace face in _faces) face.Show(lineup);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            if (!_hasStage || frame.Stage != _stage)
            {
                _hasStage = true;
                _stage = frame.Stage;
                bool isSwap = frame.Stage == MatchStage.Swap;

                // 교대 카드는 다음 턴의 역할을 알린다: 지금 달렸으면 다음에는 막는다
                bool willRun = !frame.PlayerRuns;
                Set(_lineup, frame.Stage == MatchStage.Lineup);
                bool willRest = willRun && _playerRests;
                Set(_swapRun, willRun && !willRest);
                Set(_swapRest, willRest);
                Set(_swapBlock, !willRun);
                Set(_swap, isSwap);
                Set(_skipArea.gameObject, isSwap || frame.Stage == MatchStage.Lineup || frame.Stage == MatchStage.Sweep);
                if (isSwap) ShowRecord(frame, willRun);
            }

            // 대진 카드의 안내는 ItemPicker 가 카드 안에 그린다
            _skipHint.alpha = _stage == MatchStage.Swap && frame.CanSkip ? 1f : 0f;
        }

        private void ShowRecord(in MatchFrame frame, bool willRun)
        {
            _record.Show(willRun ? frame.Theirs : frame.Ours);
            bool hasDeadline = willRun && _isDecider && frame.Theirs.IsFinished;
            Set(_runRole, !hasDeadline);
            Set(_deadline.gameObject, hasDeadline);
            if (!hasDeadline) return;
            _deadline.StringReference.Arguments = new object[] { NumberText.Seconds(NumberText.ToHundredths(frame.Theirs.Seconds)) };
            _deadline.RefreshString();
        }

        private static void Set(GameObject target, bool isActive)
        {
            if (target.activeSelf != isActive) target.SetActive(isActive);
        }

        private void OnSkipAreaClicked()
        {
            _bus.Publish(new SkipRequested());
        }
    }
}
