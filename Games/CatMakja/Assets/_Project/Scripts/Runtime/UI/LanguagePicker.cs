using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 언어 단추들. 누르면 기기 설정에 저장하고 SelectedLocale 에 대입한다 (이 게임에서 그 대입은 이 파일 하나다).
    /// 고른 단추의 색은 SelectedLocale 에서 읽는다. 언어를 따로 기억하지 않는다.
    /// </summary>
    public sealed class LanguagePicker : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;
        [SerializeField] private string[] _localeCodes;
        [SerializeField] private Color _idleColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.white;

        private UnityAction[] _actions;

        private void Awake()
        {
            _actions = new UnityAction[_buttons.Length];
            for (int i = 0; i < _actions.Length; i++)
            {
                int index = i;
                _actions[i] = () => OnLanguageButtonClicked(index);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].onClick.AddListener(_actions[i]);
            }

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh(LocalizationSettings.SelectedLocale);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].onClick.RemoveListener(_actions[i]);
            }

            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            Refresh(locale);
        }

        // 저장이 먼저다: 대입하는 자리에서 구독자들이 돌고, 그 사이에 문제가 생겨도 고른 언어는 남아야 한다.
        // 지금 언어를 다시 눌러도 저장한다 (기기 언어가 바뀌어도 이 언어로 고정).
        private void OnLanguageButtonClicked(int index)
        {
            string code = _localeCodes[index];
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale == null)
            {
                CatLog.Error("[Language] LocaleMissing: 그 언어의 Locale 이 없다: " + code, this);
                return;
            }

            Services.Get<DeviceSettings>().SetLanguageCode(code);
            LocalizationSettings.SelectedLocale = locale;
        }

        private void Refresh(Locale selected)
        {
            string code = selected != null ? selected.Identifier.Code : string.Empty;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].targetGraphic.color = _localeCodes[i] == code ? _pickedColor : _idleColor;
            }
        }
    }
}
