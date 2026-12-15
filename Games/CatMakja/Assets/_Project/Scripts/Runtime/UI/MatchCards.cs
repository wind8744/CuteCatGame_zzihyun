using UnityEngine;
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
        [SerializeField] private ScoreLabel _record;

        // 화면을 덮는 투명한 판 둘. 카드의 것은 전부를 덮고, 훑는 동안의 것은 HUD 의 맨 뒤라 엄지를 미리 얹어 둘 수 있다.
        [SerializeField] private Button _skipArea;
        [SerializeField] private Button _sweepSkipArea;
        [SerializeField] private CanvasGroup _skipHint;

        private EventBus _bus;
        private bool _hasStage;
        private MatchStage _stage;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _skipArea.onClick.AddListener(OnSkipAreaClicked);
            _sweepSkipArea.onClick.AddListener(OnSkipAreaClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _skipArea.onClick.RemoveListener(OnSkipAreaClicked);
            _sweepSkipArea.onClick.RemoveListener(OnSkipAreaClicked);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _hasStage = false;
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
                Set(_swapRun, willRun);
                Set(_swapBlock, !willRun);
                Set(_swap, isSwap);
                Set(_skipArea.gameObject, isSwap || frame.Stage == MatchStage.Lineup);
                Set(_sweepSkipArea.gameObject, frame.Stage == MatchStage.Sweep);
                if (isSwap) _record.Show(willRun ? frame.Theirs : frame.Ours);
            }

            bool isCard = _stage == MatchStage.Lineup || _stage == MatchStage.Swap;
            _skipHint.alpha = isCard && frame.CanSkip ? 1f : 0f;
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
