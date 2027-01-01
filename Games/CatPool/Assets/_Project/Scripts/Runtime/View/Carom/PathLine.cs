using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>굽은 선 하나: 점들을 잇는 얇은 띠의 메시. 회전이 먹은 길은 휘므로 네모 하나로는 못 그린다. 메시 하나를 다시 쓰고 할당하지 않는다.</summary>
    internal sealed class PathLine
    {
        private const int Corners = 4;

        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly Vector3[] _points;
        private readonly Color[] _colors;
        private int _shown;

        public PathLine(Transform parent, Material material, string name, int order, int most)
        {
            _points = new Vector3[most * Corners];
            _colors = new Color[most * Corners];
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_points);
            _mesh.SetUVs(0, new Vector2[_points.Length]);
            _mesh.SetColors(_colors);
            var triangles = new int[most * 6];
            for (int i = 0; i < most; i++)
            {
                int at = i * 6;
                int from = i * Corners;
                triangles[at] = from;
                triangles[at + 1] = from + 1;
                triangles[at + 2] = from + 2;
                triangles[at + 3] = from + 2;
                triangles[at + 4] = from + 1;
                triangles[at + 5] = from + 3;
            }

            _mesh.SetTriangles(triangles, 0);

            // 점이 바뀔 때마다 재지 않게 당구대보다 넉넉히 잡아 둔다
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            var shown = new GameObject(name);
            shown.transform.SetParent(parent, false);
            shown.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = shown.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = order;
        }

        public void Show(bool isShown) => SpritePen.Show(_renderer, isShown);

        /// <summary>점들을 새로 긋기 시작한다. Add 를 부르고 End 로 맺는다.</summary>
        public void Begin()
        {
            _shown = 0;
        }

        /// <summary>한 마디. 자리가 다 차면 버린다.</summary>
        public void Add(Vector2 from, Vector2 to, float width)
        {
            int at = _shown * Corners;
            if (at >= _points.Length) return;
            Vector2 side = Vector2.Perpendicular((to - from).normalized) * (width * 0.5f);
            _points[at] = from + side;
            _points[at + 1] = to + side;
            _points[at + 2] = from - side;
            _points[at + 3] = to - side;
            _shown++;
        }

        public void End(Color color)
        {
            for (int i = _shown * Corners; i < _points.Length; i++) _points[i] = Vector3.zero;
            _mesh.SetVertices(_points, 0, _points.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);

            // 메시의 꼭짓점 색은 그대로 쓰인다: 선형으로 바꿔 넣어야 정한 색이 나온다 (PawArc 와 같다)
            color = color.linear;
            if (_colors[0] == color) return;
            for (int i = 0; i < _colors.Length; i++) _colors[i] = color;
            _mesh.SetColors(_colors);
        }

        /// <summary>코드로 만든 메시는 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_mesh);
        }
    }
}
