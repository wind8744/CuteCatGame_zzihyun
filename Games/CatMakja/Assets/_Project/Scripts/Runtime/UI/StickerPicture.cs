using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.UI
{
    /// <summary>스티커 한 장의 그림: 큰 그림과 귀퉁이의 작은 그림. 못 얻은 것은 같은 그림의 그림자다.</summary>
    public sealed class StickerPicture : MonoBehaviour
    {
        [SerializeField] private Image _picture;
        [SerializeField] private Image _badge;
        [SerializeField] private Color _shadowColor = Color.gray;

        public void Show(StickerAlbumAsset album, StickerId id, bool isOwned)
        {
            ShowPlain(album.GetPicture(id));
            Sprite badge = album.GetBadge(id);
            _badge.enabled = badge != null;
            _badge.sprite = badge;
            _picture.color = isOwned ? Color.white : _shadowColor;
            _badge.color = _picture.color;
        }

        /// <summary>스티커가 아닌 그림 하나 (왕관, 초시계).</summary>
        public void ShowPlain(Sprite picture)
        {
            _picture.sprite = picture;
            _picture.color = Color.white;
            _badge.enabled = false;
        }
    }
}
