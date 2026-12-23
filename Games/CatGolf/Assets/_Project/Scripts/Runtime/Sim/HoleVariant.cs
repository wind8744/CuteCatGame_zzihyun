using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 오늘의 홀 하나 (허브 §9.2): 아는 방의 티와 컵을 옮기고 때로 좌우를 뒤집은 것. 벽과 장치는 그대로라 방의 그림을 다시 쓴다.
    /// 티와 컵은 뒤집기 앞의 방 좌표로 적는다: 방 그림에 티와 컵을 놓고 통째로 뒤집으면 된다. 게임과 봇이 이것 하나로 홀을 만든다.
    /// </summary>
    public sealed class HoleVariant
    {
        private const double HalfTurn = 180.0;

        public HoleVariant(int number, bool isFlipped, double teeX, double teeY, double cupX, double cupY, int par)
        {
            Number = number;
            IsFlipped = isFlipped;
            TeeX = teeX;
            TeeY = teeY;
            CupX = cupX;
            CupY = cupY;
            Par = par;
        }

        /// <summary>바탕이 되는 홀의 번호.</summary>
        public int Number { get; }

        /// <summary>좌우를 뒤집었나. 방의 그림도 x = 0 을 두고 뒤집어 그린다.</summary>
        public bool IsFlipped { get; }
        public double TeeX { get; }
        public double TeeY { get; }
        public double CupX { get; }
        public double CupY { get; }
        public int Par { get; }

        /// <summary>바탕 홀에서 이 변형의 홀을 만든다. 바탕은 건드리지 않는다.</summary>
        public HoleData Apply(HoleData room)
        {
            double side = IsFlipped ? -1.0 : 1.0;
            return new HoleData
            {
                Width = room.Width,
                Height = room.Height,
                Par = Par,
                TeeX = side * TeeX,
                TeeY = TeeY,
                CupX = side * CupX,
                CupY = CupY,
                Walls = Turn(room.Walls, Flip),
                Zones = Turn(room.Zones, Flip),
                Mochis = Turn(room.Mochis, mochi => new MochiData(-mochi.X, mochi.Y, mochi.Radius)),
                Nabis = Turn(room.Nabis, Flip),
                Kkamis = Turn(room.Kkamis, Flip),
                Boxes = Turn(room.Boxes, box => new BoxData(-box.InX, box.InY, -box.OutX, box.OutY, HalfTurn - box.OutDegrees)),
            };
        }

        private T[] Turn<T>(T[] things, Converter<T, T> flip)
        {
            return IsFlipped ? Array.ConvertAll(things, flip) : (T[])things.Clone();
        }

        private static WallSegment Flip(WallSegment wall)
        {
            return new WallSegment(-wall.X1, wall.Y1, -wall.X2, wall.Y2, wall.IsHigh);
        }

        private static PusherData Flip(PusherData cat)
        {
            return new PusherData(-cat.X, cat.Y, cat.Radius, HalfTurn - cat.DirectionDegrees, cat.Speed);
        }

        private static ZoneData Flip(ZoneData zone)
        {
            return zone.IsCircle
                ? ZoneData.Circle(zone.Kind, -zone.X1, zone.Y1, zone.X2, -zone.PullX, zone.PullY)
                : ZoneData.Rect(zone.Kind, -zone.X2, zone.Y1, -zone.X1, zone.Y2, -zone.PullX, zone.PullY);
        }
    }
}
