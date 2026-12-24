using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatGolf.UI
{
    /// <summary>켜고 끄는 설정 한 줄. 줄 전체를 누른다. 켜짐은 색, 손잡이의 자리, 체크와 가위표 셋으로 보인다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingSwitch : MonoBehaviour
    {
        [SerializeField] private Image _picture;
        [SerializeField] private Sprite _on;
        [SerializeField] private Sprite _off;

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
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        /// <summary>값을 보인다. Changed 는 나지 않는다.</summary>
        public void Show(bool isOn)
        {
            IsOn = isOn;
            _picture.sprite = isOn ? _on : _off;
        }

        private void OnClicked()
        {
            Show(!IsOn);
            Changed?.Invoke(IsOn);
        }
    }
}
