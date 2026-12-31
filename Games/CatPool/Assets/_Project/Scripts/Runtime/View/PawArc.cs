using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 앞발이 닿는 호 하나: 천 위만 덮는 옅은 부채꼴과 그 테. 공이 테에 닿으면 앞발이 닿는다 (부르는 쪽이 공의 반지름을 뺀 거리를 준다). 메시는 자리가 바뀔 때만 다시 놓고 할당하지 않는다.
    /// </summary>
    internal sealed class PawArc
    {
        private const int Steps = 96;
        private const float RimWidth = 0.007f;

        private readonly PoolTable _table;
        private readonly Mesh _fill;
        private readonly Mesh _rim;
        private readonly MeshRenderer _fillRenderer;
        private readonly MeshRenderer _rimRenderer;
        private readonly Material _fillMaterial;
        private readonly Material _rimMaterial;
        private readonly Vector3[] _fillPoints = new Vector3[Steps + 2];
        private readonly Vector3[] _rimPoints = new Vector3[(Steps + 1) * 2];
        private int _pocket = PoolMatch.NoSeat;
        private double _reach;

        public PawArc(Transform parent, Material material, PoolTable table, string name)
        {
            _table = table;
            _fillMaterial = new Material(material);
            _rimMaterial = new Material(material);
            _fill = CreateMesh(name + "Fill", _fillPoints.Length, true);
            _rim = CreateMesh(name + "Rim", _rimPoints.Length, false);
            _fillRenderer = Add(parent, _fill, _fillMaterial, ViewOrder.ArcFill);
            _rimRenderer = Add(parent, _rim, _rimMaterial, ViewOrder.ArcRim);
            Hide();
        }

        public void Hide()
        {
            SpritePen.Show(_fillRenderer, false);
            SpritePen.Show(_rimRenderer, false);
        }

        public void Show(int pocket, double reach, Color color, float fillAlpha, float rimAlpha)
        {
            if (pocket != _pocket || reach != _reach) Lay(pocket, reach);
            SpritePen.Show(_fillRenderer, true);
            SpritePen.Show(_rimRenderer, true);
            color.a = fillAlpha;
            _fillMaterial.color = color;
            color.a = rimAlpha;
            _rimMaterial.color = color;
        }

        /// <summary>코드로 만든 메시와 재질은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_fill);
            Object.Destroy(_rim);
            Object.Destroy(_fillMaterial);
            Object.Destroy(_rimMaterial);
        }

        private void Lay(int pocket, double reach)
        {
            _pocket = pocket;
            _reach = reach;
            ref readonly Pocket hole = ref _table.PocketAt(pocket);
            var middle = new Vector2((float)hole.X, (float)hole.Y);
            var size = new Vector2((float)_table.Width, (float)_table.Length);
            _fillPoints[0] = middle;
            for (int i = 0; i <= Steps; i++)
            {
                float angle = 2f * Mathf.PI * i / Steps;
                var toward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float room = Mathf.Min(RoomTo(middle.x, toward.x, size.x), RoomTo(middle.y, toward.y, size.y));
                float run = Mathf.Min((float)reach, room);

                // 천이 끝나는 데는 앞발의 끝이 아니다. 거기에는 테를 긋지 않는다.
                float width = room < (float)reach ? 0f : RimWidth;
                _fillPoints[i + 1] = middle + toward * run;
                _rimPoints[i * 2] = middle + toward * run;
                _rimPoints[i * 2 + 1] = middle + toward * (run - width);
            }

            _fill.SetVertices(_fillPoints);
            _fill.RecalculateBounds();
            _rim.SetVertices(_rimPoints);
            _rim.RecalculateBounds();
        }

        private static float RoomTo(float from, float toward, float size)
        {
            const float Flat = 1e-5f;
            if (Mathf.Abs(toward) < Flat) return float.PositiveInfinity;
            return Mathf.Max(0f, ((toward > 0f ? size : 0f) - from) / toward);
        }

        private static Mesh CreateMesh(string name, int points, bool isFan)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.SetVertices(new Vector3[points]);
            mesh.SetUVs(0, new Vector2[points]);
            var colors = new Color[points];
            for (int i = 0; i < points; i++) colors[i] = Color.white;
            mesh.SetColors(colors);
            var triangles = new int[isFan ? Steps * 3 : Steps * 6];
            for (int i = 0; i < Steps; i++)
            {
                if (isFan)
                {
                    triangles[i * 3 + 1] = i + 2;
                    triangles[i * 3 + 2] = i + 1;
                    continue;
                }

                int at = i * 6;
                int point = i * 2;
                triangles[at] = point;
                triangles[at + 1] = point + 1;
                triangles[at + 2] = point + 2;
                triangles[at + 3] = point + 2;
                triangles[at + 4] = point + 1;
                triangles[at + 5] = point + 3;
            }

            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static MeshRenderer Add(Transform parent, Mesh mesh, Material material, int order)
        {
            var shown = new GameObject(mesh.name);
            shown.transform.SetParent(parent, false);
            shown.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shown.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
