using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>도형 그림의 도우미: 도형과 선을 부모 아래에 하나씩 만든다. 만든 뒤에는 자리만 옮긴다.</summary>
    internal sealed class ShapePen
    {
        private const int CapVertices = 6;
        private const int CornerVertices = 3;

        private readonly Transform _parent;
        private readonly Material _material;

        public ShapePen(ShapeSprites shapes, Transform parent, Material material, string name)
        {
            _material = material;
            Shapes = shapes;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            _parent = Root;
        }

        public ShapeSprites Shapes { get; }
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
    }
}
