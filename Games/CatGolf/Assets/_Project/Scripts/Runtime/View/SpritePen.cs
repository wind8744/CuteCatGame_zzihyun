using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>그림을 부모 아래에 하나씩 만드는 도우미. 만든 뒤에는 자리만 옮긴다.</summary>
    internal sealed class SpritePen
    {
        private readonly Material _material;

        public SpritePen(Transform parent, Material material, string name)
        {
            _material = material;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
        }

        public Transform Root { get; }

        /// <summary>그림 하나. 색은 흰색(그림 그대로)이고 켜져 있다.</summary>
        public SpriteRenderer Add(string name, Sprite sprite, int order, Transform parent = null)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent != null ? parent : Root, false);
            renderer.sharedMaterial = _material;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        /// <summary>한 번 놓고 잊는 그림 하나.</summary>
        public SpriteRenderer Stamp(string name, Sprite sprite, int order, Vector2 place, float scale = 1f, float degrees = 0f)
        {
            SpriteRenderer renderer = Add(name, sprite, order);
            Put(renderer.transform, place, scale);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            return renderer;
        }

        /// <summary>같은 그림 여럿. 꺼진 채로 만든다.</summary>
        public SpriteRenderer[] AddMany(string name, Sprite sprite, int order, int count)
        {
            var renderers = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                renderers[i] = Add(name, sprite, order);
                Show(renderers[i], false);
            }

            return renderers;
        }

        /// <summary>그림이 길이를 따라 되풀이되는 선. tileLength 는 그림 한 장의 길이(u)다.</summary>
        public LineRenderer AddTiledLine(string name, Material material, float width, float tileLength, int order)
        {
            const int CornerVertices = 4;
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(Root, false);
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.widthMultiplier = width;
            line.numCornerVertices = CornerVertices;
            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(1f / tileLength, 1f);
            line.sortingOrder = order;
            line.positionCount = 0;
            return line;
        }

        public static void Show(Component shown, bool isShown)
        {
            if (shown.gameObject.activeSelf != isShown) shown.gameObject.SetActive(isShown);
        }

        public static void Put(Transform target, Vector2 position, float scale = 1f)
        {
            target.localPosition = position;
            target.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>오른쪽을 보는 그림을 그쪽으로 돌린다.</summary>
        public static void Turn(Transform target, Vector2 toward, float extraDegrees = 0f)
        {
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg + extraDegrees);
        }

        public static void Fade(SpriteRenderer renderer, float alpha)
        {
            Color color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }
    }
}
