using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatGolf.UI
{
    /// <summary>여럿 가운데 하나를 고르는 단추. 고른 것은 바탕의 색이 다르고 살짝 올라온다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ChoiceButton : MonoBehaviour
    {
        [SerializeField] private Image _plate;
        [SerializeField] private Sprite _plain;
        [SerializeField] private Sprite _chosen;
        [Tooltip("The chosen one stands this much higher, in points.")]
        [SerializeField] private float _lift;

        private Button _button;
        private bool _isChosen;

        /// <summary>눌렸다. 고르는 것은 듣는 쪽이 한다.</summary>
        public event Action<ChoiceButton> Pressed;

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

        public void SetChosen(bool isChosen)
        {
            _plate.sprite = isChosen ? _chosen : _plain;
            if (_isChosen == isChosen) return;
            _isChosen = isChosen;
            var rect = (RectTransform)transform;
            rect.anchoredPosition += new Vector2(0f, isChosen ? _lift : -_lift);
        }

        private void OnClicked()
        {
            Pressed?.Invoke(this);
        }
    }
}
