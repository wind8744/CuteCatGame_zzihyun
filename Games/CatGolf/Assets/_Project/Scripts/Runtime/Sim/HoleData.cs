using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>홀 하나의 배치. 좌표는 u, 아래가 티 쪽이고 x 는 가운데가 0 이다. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class HoleData
    {
        public double Width { get; set; }
        public double Height { get; set; }
        public int Par { get; set; }
        public double TeeX { get; set; }
        public double TeeY { get; set; }
        public double CupX { get; set; }
        public double CupY { get; set; }
        public WallSegment[] Walls { get; set; } = Array.Empty<WallSegment>();
        public ZoneData[] Zones { get; set; } = Array.Empty<ZoneData>();
        public MochiData[] Mochis { get; set; } = Array.Empty<MochiData>();
        public PusherData[] Nabis { get; set; } = Array.Empty<PusherData>();
        public PusherData[] Kkamis { get; set; } = Array.Empty<PusherData>();
        public BoxData[] Boxes { get; set; } = Array.Empty<BoxData>();
    }
}
