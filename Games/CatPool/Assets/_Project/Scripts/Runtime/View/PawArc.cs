using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 앞발이 닿는 호 하나: 천 위만 덮는 옅은 부채꼴과 그 테. 테에는 가는 초크 선이 붙어 있다: 어느 천에서나 두 편의 선이 보인다. 공이 테에 닿으면 앞발이 닿는다 (부르는 쪽이 공의 반지름을 뺀 거리를 준다). 공이 걸친 데는 테가 굵어진다: 안쪽에 든 공이 아니어도 닿았다. 메시는 자리나 걸친 공이 바뀔 때만 다시 놓고 할당하지 않는다. 색은 꼭짓점에 둔다: 재질이 하나라 그리는 상태가 호마다 바뀌지 않는다.
    /// </summary>
    internal sealed class PawArc
    {
        private const int Steps = 192;
        private const float RimWidth = 0.007f;

        // 테의 안쪽에 붙은 가는 초크 선: 어두운 천에서 상대의 파랑이, 붉은 천에서 내 주황이 떠오른다
        private const float EdgeWidth = 0.0035f;
        internal const float EdgeShare = 0.75f;
        private const int RimRow = 4;
        private const float TouchWidth = 0.019f;
        private const float TouchLength = 0.1f;
        private const int MostTouches = 10;

        private readonly PoolTable _table;
        private readonly Mesh _fill;
        private readonly Mesh _rim;
        private readonly MeshRenderer _fillRenderer;
        private readonly MeshRenderer _rimRenderer;
        private readonly Vector3[] _fillPoints = new Vector3[Steps + 2];
        private readonly Vector3[] _rimPoints = new Vector3[(Steps + 1) * RimRow];
        private readonly Color[] _fillColors = new Color[Steps + 2];
        private readonly Color[] _rimColors = new Color[(Steps + 1) * RimRow];
        private readonly bool[] _isRim = new bool[Steps + 1];
        private int _pocket = PoolMatch.NoSeat;
        private double _reach;
        private readonly Vector2[] _touches = new Vector2[MostTouches];
        private readonly Vector2[] _laidTouches = new Vector2[MostTouches];
        private int _touchCount;
        private int _laidCount;

        public PawArc(Transform parent, Material material, PoolTable table, string name)
        {
            _table = table;
            _fill = CreateMesh(name + "Fill", _fillPoints.Length, true);
            _rim = CreateMesh(name + "Rim", _rimPoints.Length, false);
            _fillRenderer = Add(parent, _fill, material, ViewOrder.ArcFill);
            _rimRenderer = Add(parent, _rim, material, ViewOrder.ArcRim);
            Hide();
        }

        public void Hide()
        {
            SpritePen.Show(_fillRenderer, false);
            SpritePen.Show(_rimRenderer, false);
        }

        /// <summary>다음 Show 에서 테가 굵어질 데를 비운다.</summary>
        public void ClearTouches()
        {
            _touchCount = 0;
        }

        /// <summary>테에 걸친 공 하나.</summary>
        public void Touch(Vector2 ball)
        {
            if (_touchCount < MostTouches) _touches[_touchCount++] = ball;
        }

        public void Show(int pocket, double reach, Color color, float fillAlpha, float rimAlpha)
        {
            if (pocket != _pocket || reach != _reach || HasNewTouches()) Lay(pocket, reach);
            SpritePen.Show(_fillRenderer, true);
            SpritePen.Show(_rimRenderer, true);
            color.a = fillAlpha;
            Paint(_fill, _fillColors, color);
            color.a = rimAlpha;
            Color edge = PoolPalette.Chalk;
            edge.a = rimAlpha * EdgeShare;
            PaintRim(color.linear, edge.linear);
        }

        /// <summary>코드로 만든 메시는 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_fill);
            Object.Destroy(_rim);
        }

        private static void Paint(Mesh mesh, Color[] colors, Color color)
        {
            // 스프라이트의 색은 그리는 쪽이 바꿔 주지만 메시의 꼭짓점 색은 그대로 쓰인다: 선형으로 바꿔 넣어야 정한 색이 나온다
            color = color.linear;
            if (colors[0] == color) return;
            for (int i = 0; i < colors.Length; i++) colors[i] = color;
            mesh.SetColors(colors);
        }

        private void PaintRim(Color line, Color edge)
        {
            if (_rimColors[0] == line) return;
            for (int i = 0; i < _rimColors.Length; i++) _rimColors[i] = i % RimRow < RimRow / 2 ? line : edge;
            _rim.SetColors(_rimColors);
        }

        private bool HasNewTouches()
        {
            if (_touchCount != _laidCount) return true;
            for (int i = 0; i < _touchCount; i++) if (_touches[i] != _laidTouches[i]) return true;
            return false;
        }

        // 걸친 공의 앞에서 가장 굵고 양옆으로 가늘어진다
        private float WidthAt(Vector2 middle, Vector2 toward)
        {
            float most = 0f;
            for (int i = 0; i < _touchCount; i++)
            {
                float along = Vector2.Angle(toward, _touches[i] - middle) * Mathf.Deg2Rad * (float)_reach;
                most = Mathf.Max(most, Mathf.SmoothStep(1f, 0f, along / TouchLength));
            }

            return Mathf.Lerp(RimWidth, TouchWidth, most);
        }

        private void Lay(int pocket, double reach)
        {
            _laidCount = _touchCount;
            for (int i = 0; i < _touchCount; i++) _laidTouches[i] = _touches[i];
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
                float width = room < (float)reach ? 0f : WidthAt(middle, toward);
                _isRim[i] = width > 0f;
                _fillPoints[i + 1] = middle + toward * run;
                int row = i * RimRow;
                _rimPoints[row] = middle + toward * run;
                _rimPoints[row + 1] = middle + toward * (run - width);
                _rimPoints[row + 2] = _rimPoints[row + 1];
                _rimPoints[row + 3] = middle + toward * (run - width - (width > 0f ? EdgeWidth : 0f));
            }

            // 테가 끝나는 데와 난간을 따라가는 점 사이에 가는 조각이 남지 않게, 바로 곁의 점을 테의 끝에 모은다
            for (int i = 0; i <= Steps; i++)
            {
                if (HasRim(i)) continue;
                int from = HasRim(i - 1) ? i - 1 : HasRim(i + 1) ? i + 1 : i;
                for (int k = 0; k < RimRow; k++) _rimPoints[i * RimRow + k] = _rimPoints[Wrap(from) * RimRow];
            }

            _fill.SetVertices(_fillPoints);
            _fill.RecalculateBounds();
            _rim.SetVertices(_rimPoints);
            _rim.RecalculateBounds();
        }

        private bool HasRim(int step) => _isRim[Wrap(step)];

        // 첫 점과 마지막 점은 같은 자리다
        private static int Wrap(int step) => step < 0 ? step + Steps : step > Steps ? step - Steps : step;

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
            mesh.SetColors(new Color[points]);
            var triangles = new int[isFan ? Steps * 3 : Steps * 12];
            for (int i = 0; i < Steps; i++)
            {
                if (isFan)
                {
                    triangles[i * 3 + 1] = i + 2;
                    triangles[i * 3 + 2] = i + 1;
                    continue;
                }

                for (int band = 0; band < RimRow; band += 2)
                {
                    int at = i * 12 + band * 3;
                    int point = i * RimRow + band;
                    triangles[at] = point;
                    triangles[at + 1] = point + 1;
                    triangles[at + 2] = point + RimRow;
                    triangles[at + 3] = point + RimRow;
                    triangles[at + 4] = point + 1;
                    triangles[at + 5] = point + RimRow + 1;
                }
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
