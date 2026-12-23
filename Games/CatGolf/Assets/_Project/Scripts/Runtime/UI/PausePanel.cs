using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 일시정지의 가장 간단한 판: 홀의 이름과 조문, 계속, 다시, 타이틀로. 설정과 규칙서는 S5 에서 붙는다.
    /// 맨 아래 줄은 해 보는 동안의 도구다 (앞뒤 홀, 저절로 느려지기). 개발 빌드에서만 보인다.
    /// </summary>
    public sealed class PausePanel : MonoBehaviour
    {
        private const float OffAlpha = 0.35f;

        [SerializeField] private GameObject _panel;
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private LocalizeStringEvent _rule;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _title;

        [Header("Development builds only")]
        [SerializeField] private GameObject _tools;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _slow;
        [SerializeField] private CanvasGroup _slowGroup;

        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action TitlePressed;
        public event Action PreviousPressed;
        public event Action NextPressed;
        public event Action SlowPressed;

        public bool IsShown => _panel.activeSelf;

        private void Awake()
        {
            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            _resume.onClick.AddListener(OnResumeClicked);
            _restart.onClick.AddListener(OnRestartClicked);
            _title.onClick.AddListener(OnTitleClicked);
            _previous.onClick.AddListener(OnPreviousClicked);
            _next.onClick.AddListener(OnNextClicked);
            _slow.onClick.AddListener(OnSlowClicked);
        }

        private void OnDisable()
        {
            _resume.onClick.RemoveListener(OnResumeClicked);
            _restart.onClick.RemoveListener(OnRestartClicked);
            _title.onClick.RemoveListener(OnTitleClicked);
            _previous.onClick.RemoveListener(OnPreviousClicked);
            _next.onClick.RemoveListener(OnNextClicked);
            _slow.onClick.RemoveListener(OnSlowClicked);
        }

        /// <param name="hasTools">개발용 줄을 보인다.</param>
        public void Show(int holeNumber, bool hasTools, bool isSlowOn)
        {
            _name.SetEntry(GameText.HoleName(holeNumber));
            _rule.SetEntry(GameText.Rule(holeNumber));
            _tools.SetActive(hasTools);
            ShowSlow(isSlowOn);
            _panel.SetActive(true);
        }

        public void ShowSlow(bool isOn)
        {
            _slowGroup.alpha = isOn ? 1f : OffAlpha;
        }

        public void Hide()
        {
            _panel.SetActive(false);
        }

        private void OnResumeClicked()
        {
            ResumePressed?.Invoke();
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }

        private void OnTitleClicked()
        {
            TitlePressed?.Invoke();
        }

        private void OnPreviousClicked()
        {
            PreviousPressed?.Invoke();
        }

        private void OnNextClicked()
        {
            NextPressed?.Invoke();
        }

        private void OnSlowClicked()
        {
            SlowPressed?.Invoke();
        }
    }
}
