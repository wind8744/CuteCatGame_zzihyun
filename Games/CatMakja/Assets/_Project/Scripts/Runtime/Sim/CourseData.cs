using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>코스 하나 (허브 §9). SO_Course_* 에서 복사해 온다.</summary>
    public sealed class CourseData
    {
        public string Name { get; set; }
        public MapKind Map { get; set; }
        public float Width { get; set; }
        public float Length { get; set; }
        public float ChokeThickness { get; set; }

        /// <summary>길목이 벽이 아니라 지붕 사이의 빈 곳이다 (옥상). 틈은 다리다.</summary>
        public bool OpenChokes { get; set; }
        public ChokeData[] Chokes { get; set; }

        // 맵마다의 장치 (허브 §9). 없는 맵은 비어 있다.
        public EdgeData[] Edges { get; set; } = Array.Empty<EdgeData>();
        public WindData[] Winds { get; set; } = Array.Empty<WindData>();
        public AreaData[] Wet { get; set; } = Array.Empty<AreaData>();
        public BootData[] Boots { get; set; } = Array.Empty<BootData>();

        /// <summary>순찰 청소기가 오가는 길점들. 둘보다 적으면 순찰이 없다.</summary>
        public PointData[] Patrol { get; set; } = Array.Empty<PointData>();

        /// <summary>생선 좌판의 자리 (모찌가 한눈을 판다).</summary>
        public PointData[] Stalls { get; set; } = Array.Empty<PointData>();
    }
}
