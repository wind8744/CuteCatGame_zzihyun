using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>결과 카드 아래의 소식 하나: 그림, 무엇이 생겼는지, 그 이름.</summary>
    public sealed class NewsChip : MonoBehaviour
    {
        [SerializeField] private Image _plate;
        [SerializeField] private StickerPicture _picture;
        [SerializeField] private LocalizeStringEvent _kind;
        [SerializeField] private LocalizeStringEvent _name;

        public Image Plate => _plate;
        public StickerPicture Picture => _picture;
        public LocalizeStringEvent Kind => _kind;
        public LocalizeStringEvent Name => _name;
    }
}
