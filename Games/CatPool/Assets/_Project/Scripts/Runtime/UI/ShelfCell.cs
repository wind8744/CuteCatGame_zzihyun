using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>목록의 한 칸: 문제의 번호와, 풀었으면 초크 발자국. 아직 안 열린 것은 흐리다. 그래도 눌린다: 언제 열리는지 말해야 한다.</summary>
    public sealed class ShelfCell : MonoBehaviour
    {
        private const float ClosedAlpha = 0.35f;

        [SerializeField] private Button _button;
        [SerializeField] private Image _plate;
        [SerializeField] private Image _print;
        [SerializeField] private TMP_Text _number;

        /// <summary>눌렸다. 눌린 칸을 함께 준다.</summary>
        public event Action<ShelfCell> Pressed;

        public bool IsOpen { get; private set; }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        public void Mark(bool isOpen, bool isSolved)
        {
            IsOpen = isOpen;
            _print.enabled = isSolved;
            _number.alpha = isOpen ? 1f : ClosedAlpha;
            Color plate = _plate.color;
            plate.a = isOpen ? 1f : ClosedAlpha;
            _plate.color = plate;
        }

        private void OnClicked() => Pressed?.Invoke(this);
    }
}
