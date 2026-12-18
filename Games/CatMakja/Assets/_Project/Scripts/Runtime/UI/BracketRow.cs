using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>대진표의 한 줄: 판의 이름과 맵과 상대의 얼굴은 씬에 있고, 여기서는 열렸는지, 이겼는지, 순한 맛이었는지, 골랐는지만 바꾼다.</summary>
    public sealed class BracketRow : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _plate;
        [SerializeField] private CanvasGroup _body;
        [SerializeField] private GameObject _won;
        [SerializeField] private GameObject _gentle;
        [SerializeField] private GameObject _lock;
        [SerializeField] private Color _plainColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.yellow;
        [SerializeField] private float _lockedAlpha = 0.45f;

        public Button Button => _button;

        public void Show(bool isOpen, bool isWon, bool isGentle, bool isPicked)
        {
            _button.interactable = isOpen;
            _plate.color = isPicked ? _pickedColor : _plainColor;
            _body.alpha = isOpen ? 1f : _lockedAlpha;
            _won.SetActive(isWon);
            _gentle.SetActive(isGentle);
            _lock.SetActive(!isOpen);
        }
    }
}
