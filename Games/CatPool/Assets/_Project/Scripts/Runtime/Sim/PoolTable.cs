using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>당구대 하나: 크기, 구멍의 목록, 자는 고양이의 목록, 처음 자리. 왼아래가 (0, 0) 이고 안쪽 폭이 길이의 단위다. 바뀌지 않는다.</summary>
    public sealed class PoolTable
    {
        private readonly Pocket[] _pockets;
        private readonly SoftBody[] _sleepers;
        private readonly int[] _startSeats;

        internal PoolTable(double width, double length, double cueX, double cueY, List<Pocket> pockets, List<SoftBody> sleepers, int[] startSeats)
        {
            Width = width;
            Length = length;
            CueX = cueX;
            CueY = cueY;
            _pockets = pockets.ToArray();
            _sleepers = sleepers.ToArray();
            _startSeats = startSeats;
        }

        public double Width { get; }
        public double Length { get; }

        /// <summary>흰 공의 시작 점.</summary>
        public double CueX { get; }
        public double CueY { get; }

        public int PocketCount => _pockets.Length;
        public int SleeperCount => _sleepers.Length;

        /// <summary>구멍은 왼아래부터 시계 방향으로 센다.</summary>
        public ref readonly Pocket PocketAt(int pocket) => ref _pockets[pocket];

        public ref readonly SoftBody SleeperAt(int index) => ref _sleepers[index];

        /// <summary>판이 열릴 때 그 편의 고양이가 앉는 구멍.</summary>
        public int StartSeatOf(int side) => _startSeats[side];
    }
}
