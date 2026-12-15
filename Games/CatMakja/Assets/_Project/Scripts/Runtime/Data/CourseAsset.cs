using System;
using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>코스 하나: 골목의 크기와 길목마다의 틈·상자 더미 (허브 §9). 에셋 `SO_Course_<맵><A|B>`.</summary>
    [CreateAssetMenu(menuName = "CatMakja/Course", fileName = "SO_Course_New")]
    public sealed class CourseAsset : ScriptableObject
    {
        [SerializeField] private float _width = 7f;
        [SerializeField] private float _length = 72f;
        [SerializeField] private float _chokeThickness = 0.8f;
        [SerializeField] private Choke[] _chokes = Array.Empty<Choke>();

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

            return new CourseData { Width = _width, Length = _length, ChokeThickness = _chokeThickness, Chokes = chokes };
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
    }
}
