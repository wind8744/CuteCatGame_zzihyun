using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>구멍 없는 당구대: 크기와 난간의 자리, 처음 자리. 왼아래가 (0, 0) 이고 안쪽 폭이 길이의 단위다. 바뀌지 않는다.</summary>
    public sealed class CaromTable
    {
        private readonly double[] _seatXs;
        private readonly double[] _seatYs;
        private readonly int[] _startSeats;

        internal CaromTable(double width, double length, double[] seatXs, double[] seatYs, int[] startSeats)
        {
            Width = width;
            Length = length;
            _seatXs = seatXs;
            _seatYs = seatYs;
            _startSeats = startSeats;
        }

        public double Width { get; }
        public double Length { get; }

        /// <summary>자리는 왼아래부터 시계 방향으로 센다.</summary>
        public int SeatCount => _seatXs.Length;

        /// <summary>자리의 한가운데. 난간 위에 있다.</summary>
        public double SeatX(int seat) => _seatXs[seat];

        public double SeatY(int seat) => _seatYs[seat];

        /// <summary>긴 난간(왼쪽이나 오른쪽)의 자리인가.</summary>
        public bool IsOnSide(int seat) => _seatXs[seat] <= 0.0 || _seatXs[seat] >= Width;

        /// <summary>판이 열릴 때 그 편의 고양이가 앉는 자리.</summary>
        public int StartSeatOf(int side) => _startSeats[side];

        /// <summary>그 점에서 난간에 닿은 공이 그 자리의 고양이 앞인가: 같은 난간이고, 난간을 따라 reach 보다 가깝다. isSide 는 긴 난간에 닿았다는 뜻이다.</summary>
        public bool IsInFront(int seat, double x, double y, bool isSide, double reach)
        {
            if (isSide != IsOnSide(seat)) return false;
            if (isSide) return x > Width * 0.5 == _seatXs[seat] > 0.0 && Math.Abs(y - _seatYs[seat]) < reach;
            return y > Length * 0.5 == _seatYs[seat] > 0.0 && Math.Abs(x - _seatXs[seat]) < reach;
        }
    }
}
