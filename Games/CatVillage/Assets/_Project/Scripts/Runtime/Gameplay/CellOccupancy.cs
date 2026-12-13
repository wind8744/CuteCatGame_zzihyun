using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 지금 지역의 칸 예약. 걷는 것마다 번호를 받고(Register), 서 있는 칸과 향하는 칸 두 칸을 적는다 (서 있으면 둘이 같다).
    /// 지역이 바뀌면 칸만 잊고(Clear) 번호는 남긴다. 걷는 것이 열 남짓이라 칸마다의 표 없이 번호를 훑는다.
    /// 번호를 받을 때만 배열을 늘리고 그 밖에는 할당이 없다. 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class CellOccupancy
    {
        /// <summary>아무도 아니다.</summary>
        public const int None = -1;

        private const int InitialCapacity = 8;

        private Vector2Int[] _first = new Vector2Int[InitialCapacity];
        private Vector2Int[] _second = new Vector2Int[InitialCapacity];
        private bool[] _isPresent = new bool[InitialCapacity];
        private int _count;

        /// <summary>번호 0..reserved-1 을 미리 준 채로 만든다 (정해진 몫, 예: 플레이어). 음수면 ArgumentOutOfRangeException.</summary>
        public CellOccupancy(int reserved = 0)
        {
            if (reserved < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reserved));
            }

            for (int i = 0; i < reserved; i++)
            {
                Register();
            }
        }

        /// <summary>받은 번호의 수.</summary>
        public int OccupantCount => _count;

        /// <summary>새 번호를 준다. 칸은 아직 없다 (Set 으로 적는다).</summary>
        public int Register()
        {
            if (_count == _first.Length)
            {
                int capacity = _count * 2;
                Array.Resize(ref _first, capacity);
                Array.Resize(ref _second, capacity);
                Array.Resize(ref _isPresent, capacity);
            }

            return _count++;
        }

        /// <summary>그 번호가 차지한 두 칸을 적는다 (앞의 것은 잊는다). 서 있으면 두 칸을 같게 준다. 모르는 번호면 ArgumentOutOfRangeException.</summary>
        public void Set(int occupant, Vector2Int standing, Vector2Int heading)
        {
            RequireOccupant(occupant);
            _first[occupant] = standing;
            _second[occupant] = heading;
            _isPresent[occupant] = true;
        }

        /// <summary>그 번호의 칸을 지운다 (지역에 없다). 이미 없으면 아무 일도 없다. 모르는 번호면 ArgumentOutOfRangeException.</summary>
        public void Remove(int occupant)
        {
            RequireOccupant(occupant);
            _isPresent[occupant] = false;
        }

        /// <summary>모든 번호의 칸을 지운다 (지역이 바뀌었다). 번호는 그대로다.</summary>
        public void Clear()
        {
            Array.Clear(_isPresent, 0, _count);
        }

        /// <summary>그 번호가 칸을 적어 두었으면 두 칸을 주고 true.</summary>
        public bool TryGetCells(int occupant, out Vector2Int standing, out Vector2Int heading)
        {
            RequireOccupant(occupant);
            standing = _first[occupant];
            heading = _second[occupant];
            return _isPresent[occupant];
        }

        /// <summary>except 가 아닌 누군가가 그 칸에 서 있거나 그 칸으로 향하면 true. except 에 None 을 주면 모두를 본다.</summary>
        public bool IsTaken(Vector2Int cell, int except)
        {
            return OccupantAt(cell, except) != None;
        }

        /// <summary>
        /// 번호 ownFirst..ownFirst+ownCount-1 (부르는 주인이 따로 보는 제 것들)과 alsoExcept (따로 보는 플레이어)를 뺀 누군가가 그 칸을 차지했으면 true.
        /// </summary>
        public bool IsTakenByOthers(Vector2Int cell, int ownFirst, int ownCount, int alsoExcept)
        {
            int ownEnd = ownFirst + ownCount;
            for (int i = 0; i < _count; i++)
            {
                if ((i < ownFirst || i >= ownEnd) && i != alsoExcept && _isPresent[i] && (_first[i] == cell || _second[i] == cell))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>except 가 아닌 것 가운데 그 칸을 차지한 첫 번호 (번호가 작은 쪽). 없으면 None.</summary>
        public int OccupantAt(Vector2Int cell, int except)
        {
            for (int i = 0; i < _count; i++)
            {
                if (i != except && _isPresent[i] && (_first[i] == cell || _second[i] == cell))
                {
                    return i;
                }
            }

            return None;
        }

        private void RequireOccupant(int occupant)
        {
            if (occupant < 0 || occupant >= _count)
            {
                throw new ArgumentOutOfRangeException(nameof(occupant));
            }
        }
    }
}
