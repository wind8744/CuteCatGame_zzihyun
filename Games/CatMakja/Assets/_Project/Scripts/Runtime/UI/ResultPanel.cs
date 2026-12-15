using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 결과 카드 (허브 §4.2): 이겼는지, 두 팀의 기록과 그 차이, 중계 한 줄, 그리고 단추 둘(다시 하기, 타이틀로).
    /// 단추는 조금 뒤에 살아난다: 막판에 밀치기를 두드리던 손이 결과를 넘겨 버리지 않게. Enter 는 다시 하기다.
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private GameObject _win;

        // 진 모습은 차이에 따라 셋이다: 간발, 그다음, 크게
        [SerializeField] private GameObject _loseClose;
        [SerializeField] private GameObject _lose;
        [SerializeField] private GameObject _loseFar;
        [SerializeField] private ScoreLabel _ours;
        [SerializeField] private ScoreLabel _theirs;
        [SerializeField] private LocalizeStringEvent _difference;
        [SerializeField] private CanvasGroup _buttons;
        [SerializeField] private Button _rematchButton;
        [SerializeField] private Button _titleButton;
        [SerializeField] private float _buttonDelay = 1f;

        [Header("How close a loss is (seconds, or the share of the course)")]
        [SerializeField] private float _closeSeconds = 2f;
        [SerializeField] private float _farSeconds = 8f;
        [SerializeField] private float _closeShare = 0.05f;
        [SerializeField] private float _farShare = 0.25f;

        [Header("Keys of the difference line")]
        [SerializeField] private string _secondsKey;
        [SerializeField] private string _percentKey;
        [SerializeField] private string _closeKey;
        [SerializeField] private string _onlyOneKey;
        [SerializeField] private string _tieKey;

        private EventBus _bus;
        private ConfirmKey _confirm;
        private float _age;

        private bool IsReady => _content.activeSelf && _age >= _buttonDelay;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _confirm = new ConfirmKey();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<MatchEnded>(OnMatchEnded);
            _rematchButton.onClick.AddListener(OnRematchButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
            _confirm.Pressed += OnConfirmPressed;
            _confirm.Enable();
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<MatchEnded>(OnMatchEnded);
            _rematchButton.onClick.RemoveListener(OnRematchButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            _confirm.Pressed -= OnConfirmPressed;
            _confirm.Disable();
        }

        private void OnDestroy()
        {
            _confirm?.Dispose();
        }

        private void Update()
        {
            if (!_content.activeSelf || _buttons.interactable) return;
            _age += Time.unscaledDeltaTime;
            if (IsReady) SetButtons(true);
        }

        private void SetButtons(bool isReady)
        {
            _buttons.alpha = isReady ? 1f : 0f;
            _buttons.interactable = isReady;
            _buttons.blocksRaycasts = isReady;
        }

        private void ShowDifference(in MatchEnded result)
        {
            if (result.IsTie) Write(_tieKey, null);
            else if (result.Ours.IsFinished != result.Theirs.IsFinished) Write(_onlyOneKey, null);
            else if (result.Ours.IsFinished)
            {
                int gap = NumberText.ToHundredths(result.Ours.Seconds) - NumberText.ToHundredths(result.Theirs.Seconds);
                Write(_secondsKey, NumberText.Seconds(Mathf.Abs(gap)));
            }
            else
            {
                int gap = Mathf.Abs(NumberText.ToPercent(result.Ours.Progress) - NumberText.ToPercent(result.Theirs.Progress));
                if (gap == 0) Write(_closeKey, null);
                else Write(_percentKey, NumberText.Whole(gap));
            }
        }

        // 둘 다 완주했으면 시간으로, 아니면 간 거리로 잰다 (한 팀만 완주했으면 남은 거리다)
        private GameObject LoseFor(in MatchEnded result)
        {
            bool isTimed = result.Ours.IsFinished && result.Theirs.IsFinished;
            float gap = isTimed ? Mathf.Abs(result.Ours.Seconds - result.Theirs.Seconds) : Mathf.Abs(result.Ours.Progress - result.Theirs.Progress);
            if (gap <= (isTimed ? _closeSeconds : _closeShare)) return _loseClose;
            return gap >= (isTimed ? _farSeconds : _farShare) ? _loseFar : _lose;
        }

        private void Write(string key, string value)
        {
            _difference.StringReference.Arguments = new object[] { value };
            _difference.SetEntry(key);
            _difference.RefreshString();
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _content.SetActive(false);
        }

        private void OnMatchEnded(MatchEnded message)
        {
            _age = 0f;
            SetButtons(false);
            _win.SetActive(message.PlayerWon);
            GameObject lose = message.PlayerWon ? null : LoseFor(message);
            _loseClose.SetActive(lose == _loseClose);
            _lose.SetActive(lose == _lose);
            _loseFar.SetActive(lose == _loseFar);
            _content.SetActive(true);
            _ours.Show(message.Ours, message.Theirs, true);
            _theirs.Show(message.Theirs, message.Ours, true);
            ShowDifference(message);
        }

        private void OnConfirmPressed()
        {
            if (IsReady) OnRematchButtonClicked();
        }

        private void OnRematchButtonClicked()
        {
            _bus.Publish(new RematchRequested());
        }

        private void OnTitleButtonClicked()
        {
            _bus.Publish(new LeaveMatchRequested());
        }
    }
}
