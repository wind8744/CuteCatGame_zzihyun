using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>숫자판의 시각 하나: 숫자, 이긴 자리의 초크 발자국, 두고 간 자리의 끊긴 고리, 진심까지 이긴 별. 뜻은 모양이 나르고 색은 거들 뿐이다.</summary>
    public sealed class ClockHour : MonoBehaviour
    {
        private const float ClosedAlpha = 0.35f;
        private const float StampSeconds = 0.4f;
        private const float StampFrom = 2.4f;

        [SerializeField] private int _hour;
        [SerializeField] private Button _button;
        [SerializeField] private Image _plate;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private Image _print;
        [SerializeField] private Image _ring;
        [SerializeField] private Image _star;

        private float _stamp = 1f;

        public int Hour => _hour;
        public Button Button => _button;

        /// <param name="isOpen">고를 수 있다.</param>
        /// <param name="isPicked">지금 아래의 카드가 이 시각을 말한다.</param>
        public void Mark(bool isWon, bool isSkipped, bool isHardWon, bool isOpen, bool isPicked)
        {
            _button.interactable = isOpen;
            _plate.enabled = isPicked;
            _print.enabled = isWon;
            _ring.enabled = isSkipped && !isWon;
            _star.enabled = isHardWon;
            _number.alpha = isOpen ? 1f : ClosedAlpha;
        }

        /// <summary>발자국이 쿵 찍히게 한다.</summary>
        public void Stamp()
        {
            _stamp = 0f;
            Tick(0f);
        }

        public void Tick(float seconds)
        {
            if (_stamp >= 1f && _print.transform.localScale.x == 1f) return;
            _stamp = Mathf.Min(1f, _stamp + seconds / StampSeconds);
            _print.transform.localScale = Vector3.one * Mathf.Lerp(StampFrom, 1f, _stamp * _stamp);
            _print.canvasRenderer.SetAlpha(_stamp);
        }
    }
}
