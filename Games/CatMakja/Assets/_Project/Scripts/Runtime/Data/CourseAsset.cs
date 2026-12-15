using System;
using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>코스 하나: 맵, 골목의 크기, 길목마다의 틈·상자 더미, 장치의 자리 (허브 §9). 에셋 `SO_Course_<맵><A|B>`.</summary>
    [CreateAssetMenu(menuName = "CatMakja/Course", fileName = "SO_Course_New")]
    public sealed class CourseAsset : ScriptableObject
    {
        [SerializeField] private string _courseName;
        [SerializeField] private MapKind _map;
        [SerializeField] private float _width = 7f;
        [SerializeField] private float _length = 72f;
        [SerializeField] private float _chokeThickness = 0.8f;
        [SerializeField] private bool _openChokes;
        [SerializeField] private Choke[] _chokes = Array.Empty<Choke>();

        // 장치 (없는 맵은 비어 있다)
        [SerializeField] private Edge[] _edges = Array.Empty<Edge>();
        [SerializeField] private Wind[] _winds = Array.Empty<Wind>();
        [SerializeField] private Rect[] _wet = Array.Empty<Rect>();
        [SerializeField] private Boot[] _boots = Array.Empty<Boot>();
        [SerializeField] private Vector2[] _patrol = Array.Empty<Vector2>();
        [SerializeField] private Vector2[] _stalls = Array.Empty<Vector2>();

        public string CourseName => _courseName;
        public MapKind Map => _map;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public CourseData ToSim()
        {
            var chokes = new ChokeData[_chokes.Length];
            for (int i = 0; i < chokes.Length; i++)
            {
                chokes[i] = new ChokeData
                {
                    Y = _chokes[i].Y,
                    Gaps = ToSim(_chokes[i].Gaps),
                    Boxes = ToSim(_chokes[i].Boxes),
                };
            }

            return new CourseData
            {
                Name = _courseName,
                Map = _map,
                Width = _width,
                Length = _length,
                ChokeThickness = _chokeThickness,
                OpenChokes = _openChokes,
                Chokes = chokes,
                Edges = Array.ConvertAll(_edges, e => new EdgeData(e.Side, e.Y0, e.Y1)),
                Winds = Array.ConvertAll(_winds, w => new WindData(w.Y0, w.Y1, w.Dir, w.Offset)),
                Wet = Array.ConvertAll(_wet, r => new AreaData(r.xMin, r.xMax, r.yMin, r.yMax)),
                Boots = Array.ConvertAll(_boots, b => new BootData(b.Y, b.Dir, b.Offset)),
                Patrol = Array.ConvertAll(_patrol, p => new PointData(p.x, p.y)),
                Stalls = Array.ConvertAll(_stalls, p => new PointData(p.x, p.y)),
            };
        }

        private static GapData[] ToSim(Span[] spans)
        {
            var result = new GapData[spans.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = new GapData(spans[i].Center, spans[i].Width);
            }

            return result;
        }

        // 길목 하나. 틈은 처음부터 열린 곳, 상자 더미는 무너뜨리면 틈이 되는 벽 한 칸이다.
        [Serializable]
        private struct Choke
        {
            [SerializeField] private float _y;
            [SerializeField] private Span[] _gaps;
            [SerializeField] private Span[] _boxes;

            public float Y => _y;
            public Span[] Gaps => _gaps ?? Array.Empty<Span>();
            public Span[] Boxes => _boxes ?? Array.Empty<Span>();
        }

        [Serializable]
        private struct Span
        {
            [SerializeField] private float _center;
            [SerializeField] private float _width;

            public float Center => _center;
            public float Width => _width;
        }

        // 난간 없는 옆 가장자리
        [Serializable]
        private struct Edge
        {
            [SerializeField] private int _side;
            [SerializeField] private float _y0;
            [SerializeField] private float _y1;

            public int Side => _side;
            public float Y0 => _y0;
            public float Y1 => _y1;
        }

        // 실외기 바람의 구간
        [Serializable]
        private struct Wind
        {
            [SerializeField] private float _y0;
            [SerializeField] private float _y1;
            [SerializeField] private int _dir;
            [SerializeField] private float _offset;

            public float Y0 => _y0;
            public float Y1 => _y1;
            public int Dir => _dir;
            public float Offset => _offset;
        }

        // 장화가 가로지르는 줄
        [Serializable]
        private struct Boot
        {
            [SerializeField] private float _y;
            [SerializeField] private int _dir;
            [SerializeField] private float _offset;

            public float Y => _y;
            public int Dir => _dir;
            public float Offset => _offset;
        }
    }
}
