using UnityEngine;

namespace CatGames.CatMakja.View
{
    /// <summary>코드로 놓는 그림을 만드는 도우미. 경기를 차릴 때만 쓴다.</summary>
    internal static class SpriteKit
    {
        public static SpriteRenderer Place(Transform parent, string name, Sprite sprite, Material material, Vector2 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        /// <summary>되풀이해 늘인 그림. size 는 u 이고 피벗은 그림의 것이다 (그림의 메시가 Full Rect 여야 한다).</summary>
        public static SpriteRenderer PlaceTiled(Transform parent, string name, Sprite sprite, Material material, Vector2 position, Vector2 size, int order)
        {
            SpriteRenderer renderer = Place(parent, name, sprite, material, position, order);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size;
            return renderer;
        }

        public static float Height(Sprite sprite)
        {
            return sprite.rect.height / sprite.pixelsPerUnit;
        }

        public static float Width(Sprite sprite)
        {
            return sprite.rect.width / sprite.pixelsPerUnit;
        }
    }
}
