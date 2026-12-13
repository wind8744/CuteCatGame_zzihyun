using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>칸 예약에서 except 가 아닌 누군가가 차지한 칸을 막힌 칸으로 본다. 구조체라 길찾기의 제네릭 인자로 넘겨도 할당이 없다.</summary>
    public readonly struct OccupiedCells : IBlockedCells
    {
        private readonly CellOccupancy _occupancy;
        private readonly int _except;

        /// <summary>occupancy 가 null 이면 ArgumentNullException.</summary>
        public OccupiedCells(CellOccupancy occupancy, int except)
        {
            _occupancy = occupancy ?? throw new ArgumentNullException(nameof(occupancy));
            _except = except;
        }

        /// <summary>except 가 아닌 누군가가 그 칸에 서 있거나 그 칸으로 향하면 true.</summary>
        public bool IsBlocked(Vector2Int cell)
        {
            return _occupancy.IsTaken(cell, _except);
        }
    }
}
