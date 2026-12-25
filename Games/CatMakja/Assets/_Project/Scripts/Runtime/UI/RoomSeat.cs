using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>방 화면의 자리 하나: 고양이의 얼굴, 이름, 한 줄 (방장, 준비, AI), 내 자리의 표시, 눌러 바꿀 수 있다는 화살.</summary>
    public sealed class RoomSeat : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _plate;
        [SerializeField] private Image _face;
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private LocalizeStringEvent _tag;
        [SerializeField] private GameObject _mine;
        [SerializeField] private GameObject _arrow;
        [SerializeField] private Color _mineColor = Color.white;
        [SerializeField] private Color _otherColor = Color.white;

        public Button Button => _button;

        /// <summary>자리를 그린다. canChange 면 누르면 바뀐다고 화살이 보인다.</summary>
        public void Show(Sprite face, string nameKey, string tagKey, bool isMine, bool canChange)
        {
            _face.sprite = face;
            LineText.Write(_name, nameKey);
            LineText.Write(_tag, tagKey);
            _mine.SetActive(isMine);
            _arrow.SetActive(canChange);
            _plate.color = isMine ? _mineColor : _otherColor;
        }
    }
}
