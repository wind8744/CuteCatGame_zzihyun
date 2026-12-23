using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.UI
{
    /// <summary>켜고 끄는 설정 한 줄. 줄 전체를 누른다. 켜짐은 색과 손잡이의 자리 둘로 보인다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingToggle : MonoBehaviour
    {
        [SerializeField] private Image _track;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private float _knobX = 36f;
        [SerializeField] private Color _onColor = Color.green;
        [SerializeField] private Color _offColor = Color.gray;

        private Button _button;

        /// <summary>눌려서 값이 바뀌었다.</summary>
        public event Action<bool> Changed;

        /// <summary>지금 보이는 값.</summary>
        public bool IsOn { get; private set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
        }

        /// <summary>값을 보인다. Changed 는 나지 않는다.</summary>
        public void Show(bool isOn)
        {
            IsOn = isOn;
            _track.color = isOn ? _onColor : _offColor;
            _knob.anchoredPosition = new Vector2(isOn ? _knobX : -_knobX, _knob.anchoredPosition.y);
        }

        private void OnButtonClicked()
        {
            Show(!IsOn);
            Changed?.Invoke(IsOn);
        }
    }
}
