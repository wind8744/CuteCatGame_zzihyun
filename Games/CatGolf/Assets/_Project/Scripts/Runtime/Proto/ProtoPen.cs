using UnityEngine;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 그리기 도우미 (S1b): 도형과 선을 부모 아래에 하나씩 만든다. 만든 뒤에는 자리만 옮긴다.</summary>
    internal sealed class ProtoPen
    {
        private const int CapVertices = 6;
        private const int CornerVertices = 3;

        private readonly Transform _parent;
        private readonly Material _material;

        public ProtoPen(ProtoShapes shapes, Transform parent, Material material, string name)
        {
            _material = material;
            Shapes = shapes;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            _parent = Root;
        }

        public ProtoShapes Shapes { get; }
        public Transform Root { get; }

        public SpriteRenderer Add(string name, Sprite shape, Color color, int order, Transform parent = null)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent != null ? parent : _parent, false);
            renderer.sharedMaterial = _material;
            renderer.sprite = shape;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        /// <summary>도형 하나를 만들어 놓는다.</summary>
        public SpriteRenderer Stamp(string name, Sprite shape, Color color, int order, Vector2 position, Vector2 size, float degrees = 0f, Transform parent = null)
        {
            SpriteRenderer renderer = Add(name, shape, color, order, parent);
            Transform place = renderer.transform;
            place.localPosition = position;
            place.localRotation = Quaternion.Euler(0f, 0f, degrees);
            place.localScale = new Vector3(size.x, size.y, 1f);
            return renderer;
        }

        public LineRenderer AddLine(string name, Color color, float width, int order)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(_parent, false);
            line.sharedMaterial = _material;
            line.useWorldSpace = false;
            line.startColor = color;
            line.endColor = color;
            line.widthMultiplier = width;
            line.numCapVertices = CapVertices;
            line.numCornerVertices = CornerVertices;
            line.sortingOrder = order;
            line.positionCount = 0;
            return line;
        }

        /// <summary>두 귀가 달린 동그라미 하나. 지름 1 이고 가운데가 원점이다.</summary>
        public Transform AddCat(string name, Color body, Color ears, int order, out Transform earRoot)
        {
            const float EarX = 0.3f;
            const float EarY = 0.4f;
            const float EarTilt = 24f;
            const float EyeX = 0.17f;
            var root = new GameObject(name).transform;
            root.SetParent(_parent, false);
            earRoot = new GameObject("Ears").transform;
            earRoot.SetParent(root, false);
            var earSize = new Vector2(0.4f, 0.46f);
            Stamp("EarLeft", Shapes.Triangle, ears, order, new Vector2(-EarX, EarY), earSize, EarTilt, earRoot);
            Stamp("EarRight", Shapes.Triangle, ears, order, new Vector2(EarX, EarY), earSize, -EarTilt, earRoot);
            Stamp("Body", Shapes.Disc, body, order + 1, Vector2.zero, Vector2.one, 0f, root);
            Stamp("EyeLeft", Shapes.Disc, ProtoPalette.Ink, order + 2, new Vector2(-EyeX, 0.06f), new Vector2(0.11f, 0.15f), 0f, root);
            Stamp("EyeRight", Shapes.Disc, ProtoPalette.Ink, order + 2, new Vector2(EyeX, 0.06f), new Vector2(0.11f, 0.15f), 0f, root);
            Stamp("Nose", Shapes.Triangle, ears, order + 2, new Vector2(0f, -0.1f), new Vector2(0.12f, 0.09f), 180f, root);
            return root;
        }

        /// <summary>발바닥 하나: 큰 살 하나와 발가락 넷. 지름 1 쯤이다.</summary>
        public Transform AddPaw(string name, Color color, int order)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_parent, false);
            Stamp("Pad", Shapes.Disc, color, order, new Vector2(0f, -0.16f), new Vector2(0.62f, 0.5f), 0f, root);
            var toe = new Vector2(0.24f, 0.3f);
            Stamp("Toe0", Shapes.Disc, color, order, new Vector2(-0.4f, 0.12f), toe, 24f, root);
            Stamp("Toe1", Shapes.Disc, color, order, new Vector2(-0.14f, 0.34f), toe, 8f, root);
            Stamp("Toe2", Shapes.Disc, color, order, new Vector2(0.14f, 0.34f), toe, -8f, root);
            Stamp("Toe3", Shapes.Disc, color, order, new Vector2(0.4f, 0.12f), toe, -24f, root);
            return root;
        }

        public static void Show(Component shown, bool isShown)
        {
            if (shown.gameObject.activeSelf != isShown) shown.gameObject.SetActive(isShown);
        }

        public static void Put(Transform target, Vector2 position, float size)
        {
            target.localPosition = position;
            target.localScale = new Vector3(size, size, 1f);
        }
    }
}
