using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatPool.UI
{
    /// <summary>구슬판의 칸 하나 (M2 §5.2): 얻은 칸은 찬 구슬, 열린 칸은 빈 구슬, 잠긴 칸은 꿰는 줄만 보인다. 잠긴 칸도 눌린다: 까닭을 말해야 한다.</summary>
    public sealed class BeadCell : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _picked;
        [SerializeField] private Image _full;
        [SerializeField] private Image _empty;
        [SerializeField] private Image _going;
        [SerializeField] private Image _goingMark;

        /// <summary>눌렸다. 눌린 칸을 함께 준다.</summary>
        public event Action<BeadCell> Pressed;

        public bool IsWon { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsPicked { get; private set; }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        /// <param name="isPicked">지금 밑의 카드가 이 칸을 말한다.</param>
        /// <param name="isGoing">하던 판이 이 칸의 것이다.</param>
        public void Mark(bool isWon, bool isOpen, bool isPicked, bool isGoing)
        {
            IsWon = isWon;
            IsOpen = isOpen;
            IsPicked = isPicked;
            _picked.enabled = isPicked;
            _full.enabled = isWon;
            _empty.enabled = isOpen && !isWon;
            _going.enabled = isGoing;
            _goingMark.enabled = isGoing;
        }

        private void OnClicked() => Pressed?.Invoke(this);
    }
}
