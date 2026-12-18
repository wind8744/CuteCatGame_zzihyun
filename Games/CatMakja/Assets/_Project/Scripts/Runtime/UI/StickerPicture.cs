using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 스티커 한 장의 그림: 큰 그림과 귀퉁이의 작은 그림. 얻은 것은 흰 종이 테두리 위에 붙고, 못 얻은 것은 같은 그림의 그림자다.
    /// 그림마다 빈 가장자리가 달라도 보이는 곳이 같은 칸을 채운다 (고양이 자세 그림은 캔버스의 3분의 2 만 쓴다).
    /// </summary>
    public sealed class StickerPicture : MonoBehaviour
    {
        [SerializeField] private Image _picture;
        [SerializeField] private Image _badge;
        [SerializeField] private Image _pictureEdge;
        [SerializeField] private Image _badgeEdge;
        [SerializeField] private Color _shadowColor = Color.gray;

        // 보이는 그림의 긴 변이 차는 크기 (px), 작은 그림의 가운데
        [SerializeField] private float _size = 100f;
        [SerializeField] private float _badgeSize = 50f;
        [SerializeField] private Vector2 _badgeAt;

        public void Show(StickerAlbumAsset album, StickerId id, bool isOwned)
        {
            Color color = isOwned ? Color.white : _shadowColor;
            Place(_picture, _pictureEdge, album.GetPicture(id), isOwned ? album.GetPictureEdge(id) : null, Vector2.zero, _size, color);
            Place(_badge, _badgeEdge, album.GetBadge(id), isOwned ? album.GetBadgeEdge(id) : null, _badgeAt, _badgeSize, color);
        }

        /// <summary>스티커가 아닌 그림 하나 (왕관, 초시계).</summary>
        public void ShowPlain(Sprite picture)
        {
            Place(_picture, _pictureEdge, picture, null, Vector2.zero, _size, Color.white);
            Place(_badge, _badgeEdge, null, null, _badgeAt, _badgeSize, Color.white);
        }

        // 그림의 보이는 곳(메시의 둘레)을 at 에 가운데로, 긴 변이 box 가 되게 놓는다. 테두리의 피벗은 그림 칸의 가운데다.
        private static void Place(Image image, Image edge, Sprite sprite, Sprite edgeSprite, Vector2 at, float box, Color color)
        {
            image.enabled = sprite != null;
            edge.enabled = sprite != null && edgeSprite != null;
            if (sprite == null) return;

            Bounds seen = sprite.bounds;
            float perUnit = sprite.pixelsPerUnit;
            float scale = box / (Mathf.Max(seen.size.x, seen.size.y) * perUnit);
            Vector2 size = sprite.rect.size;
            Vector2 middle = at + (size * 0.5f - sprite.pivot - (Vector2)seen.center * perUnit) * scale;
            image.sprite = sprite;
            image.color = color;
            image.rectTransform.sizeDelta = size * scale;
            image.rectTransform.anchoredPosition = middle;
            if (edgeSprite == null) return;

            float edgeScale = scale * perUnit / edgeSprite.pixelsPerUnit;
            Vector2 edgeSize = edgeSprite.rect.size;
            edge.sprite = edgeSprite;
            edge.rectTransform.sizeDelta = edgeSize * edgeScale;
            edge.rectTransform.anchoredPosition = middle + (edgeSize * 0.5f - edgeSprite.pivot) * edgeScale;
        }
    }
}
