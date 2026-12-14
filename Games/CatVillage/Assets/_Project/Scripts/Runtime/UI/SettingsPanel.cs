using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 설정 창. 언어 버튼 둘, 조작 손 버튼 둘(오른손·왼손, M10d R2 좌우 반전), Close 다.
    /// 조작 손 버튼은 기기 설정에 저장하고 버스에 HandednessChanged 를 낸다 (Game 의 HUD 가 그 자리에서 배치를 바꾼다). 고른 칸은 기기 설정에서 읽어 칠한다. 언어 버튼은 먼저 기기 설정에 고른 언어를 저장하고, 그다음 패키지의 SelectedLocale 에 대입한다
    /// (런타임에서 그 대입은 이 파일 하나다). 화면은 같은 프레임에 새 언어로 바뀌고 창은 열린 채다.
    /// 고른 칸은 SelectedLocale 에서 읽어 칠한다 (이 컴포넌트는 언어를 따로 기억하지 않는다).
    /// Game 에서는 DayCycle 이 ShowAsync 로 띄우고 (시계가 멈춘 독점 흐름), Title 에서는 TitleScreen 이 Open 으로 연다.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        // 조작 손 버튼의 순서: 0 오른손, 1 왼손.
        private const int LeftHandIndex = 1;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button[] _languageButtons;
        [SerializeField] private string[] _localeCodes;
        [SerializeField] private Image[] _languageMarks;
        [Tooltip("Right-handed then left-handed.")]
        [SerializeField] private Button[] _handButtons = new Button[0];
        [SerializeField] private Image[] _handMarks = new Image[0];
        [SerializeField] private Color _plateColor = new Color32(255, 250, 240, 255);
        [SerializeField] private Color _pickedColor = new Color32(184, 230, 196, 255);

        private UnityAction[] _languageActions;
        private UnityAction[] _handActions;
        private bool _isOpen;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            int count = _languageButtons.Length;
            _languageActions = new UnityAction[count];
            for (int i = 0; i < count; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 버튼의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _languageActions[i] = () => OnLanguageButtonClicked(index);
            }

            _handActions = new UnityAction[_handButtons.Length];
            for (int i = 0; i < _handButtons.Length; i++)
            {
                bool isLeft = i == LeftHandIndex;
                _handActions[i] = () => OnHandButtonClicked(isLeft);
            }
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            for (int i = 0; i < _languageButtons.Length; i++)
            {
                _languageButtons[i].onClick.AddListener(_languageActions[i]);
            }

            for (int i = 0; i < _handButtons.Length; i++)
            {
                _handButtons[i].onClick.AddListener(_handActions[i]);
            }

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            for (int i = 0; i < _languageButtons.Length; i++)
            {
                _languageButtons[i].onClick.RemoveListener(_languageActions[i]);
            }

            for (int i = 0; i < _handButtons.Length; i++)
            {
                _handButtons[i].onClick.RemoveListener(_handActions[i]);
            }

            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>창을 켜고 지금 언어의 칸을 칠한다. 이미 떠 있으면 아무것도 하지 않는다.</summary>
        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            _content.SetActive(true);
            RefreshMarks();
        }

        /// <summary>창을 끈다. 떠 있지 않으면 아무것도 하지 않는다.</summary>
        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _content.SetActive(false);
        }

        /// <summary>창을 띄우고 닫힐 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("설정 창이 이미 떠 있다: " + name);
            }

            Open();
            try
            {
                while (_isOpen)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
            }
            finally
            {
                if (this != null)
                {
                    Close();
                }
            }
        }

        // 지금 언어의 칸만 고른 색이다. 코드가 같으면 같은 칸이다.
        private void RefreshMarks()
        {
            Locale selected = LocalizationSettings.SelectedLocale;
            string code = selected != null ? selected.Identifier.Code : string.Empty;
            for (int i = 0; i < _languageMarks.Length; i++)
            {
                _languageMarks[i].color = _localeCodes[i] == code ? _pickedColor : _plateColor;
            }

            bool isLeftHanded = Services.TryGet(out DeviceSettings settings) && settings.IsLeftHanded;
            for (int i = 0; i < _handMarks.Length; i++)
            {
                _handMarks[i].color = (i == LeftHandIndex) == isLeftHanded ? _pickedColor : _plateColor;
            }
        }

        // 저장이 먼저다 (언어와 같은 까닭). 그다음 HUD 에 알린다.
        private void OnHandButtonClicked(bool isLeftHanded)
        {
            if (!_isOpen)
            {
                return;
            }

            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            if (Services.TryGet(out EventBus bus))
            {
                bus.Publish(new HandednessChanged(isLeftHanded));
            }

            RefreshMarks();
        }

        private void OnLocaleChanged(Locale locale)
        {
            RefreshMarks();
        }

        // 저장이 먼저다: 대입하면 화면이 바뀌는 그 자리에서 구독자들이 돌고, 그 사이에 문제가 생겨도 고른 언어는 남아야 한다.
        // 같은 언어를 다시 눌러도 저장한다 ("이 언어로 고정"). 패키지는 같은 언어의 대입을 무시한다.
        private void OnLanguageButtonClicked(int index)
        {
            if (!_isOpen)
            {
                return;
            }

            string code = _localeCodes[index];
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale == null)
            {
                CatLog.Error("[Settings] LocaleMissing: 그 언어의 Locale 이 없다: " + code, this);
                return;
            }

            Services.Get<DeviceSettings>().SetLanguageCode(code);
            LocalizationSettings.SelectedLocale = locale;
        }

        private void OnCloseButtonClicked()
        {
            Close();
        }
    }
}
