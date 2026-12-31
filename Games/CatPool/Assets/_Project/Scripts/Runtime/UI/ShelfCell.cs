using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>목록의 한 칸: 문제의 번호와, 풀었으면 초크 발자국. 아직 안 열린 것은 흐리고 눌리지 않는다.</summary>
    public sealed class ShelfCell : MonoBehaviour
    {
        private const float ClosedAlpha = 0.35f;

        [SerializeField] private Button _button;
        [SerializeField] private Image _plate;
        [SerializeField] private Image _print;
        [SerializeField] private TMP_Text _number;

        public Button Button => _button;

        public void Mark(bool isOpen, bool isSolved)
        {
            _button.interactable = isOpen;
            _print.enabled = isSolved;
            _number.alpha = isOpen ? 1f : ClosedAlpha;
            Color plate = _plate.color;
            plate.a = isOpen ? 1f : ClosedAlpha;
            _plate.color = plate;
        }
    }
}
