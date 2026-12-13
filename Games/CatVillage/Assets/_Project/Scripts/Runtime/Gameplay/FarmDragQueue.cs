using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 밭 끌기 한 번의 예약. 첫 칸의 동작으로 고정하고, 손가락이 지나간 칸 가운데 지금 같은 동작이 되는 칸만 지나간 순서로 받는다.
    /// 같은 칸은 한 번만 받고(첫 칸과 이미 한 칸 포함), 한 끌기에 받는 칸은 첫 칸을 넣어 maxCells 까지다 (심기는 든 씨앗 수를 넘기지 않게 부르는 쪽이 줄인다).
    /// 첫 칸은 탭이 이미 했으면 꺼낼 차례에 들지 않고, 하러 걸어가는 중이면(firstPending) 첫 예약이다 (발자국이 그 칸에도 찍힌다).
    /// 버퍼는 생성자에서 한 번 만들고 할당이 없다.
    /// </summary>
    public sealed class FarmDragQueue
    {
        private readonly Vector2Int[] _cells;

        // _cells[0.._count) 가 이 끌기에 받은 칸 전부(첫 칸 포함)이고, _cells[_head.._count) 가 아직 하지 않은 예약이다.
        private int _count;
        private int _head;
        private int _maxCells;

        /// <summary>capacity: 한 끌기에 받을 수 있는 칸의 상한 (첫 칸 포함). 1 보다 작으면 던진다.</summary>
        public FarmDragQueue(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _cells = new Vector2Int[capacity];
        }

        /// <summary>한 끌기에 받을 수 있는 칸의 상한 (첫 칸 포함).</summary>
        public int Capacity => _cells.Length;

        /// <summary>이 끌기의 고정된 동작. 끌기가 없으면 None.</summary>
        public FarmAction Action { get; private set; }

        /// <summary>손가락이 아직 칸을 더할 수 있으면 true.</summary>
        public bool IsAccepting { get; private set; }

        /// <summary>아직 하지 않은 예약 칸의 수.</summary>
        public int PendingCount => _count - _head;

        /// <summary>더하는 중이거나 남은 예약이 있으면 true.</summary>
        public bool IsActive => IsAccepting || PendingCount > 0;

        /// <summary>예약이 바뀔 때마다 는다. 표시가 바뀐 때만 다시 그리려고 본다.</summary>
        public int Version { get; private set; }

        /// <summary>
        /// 새 끌기를 시작한다. 앞의 예약은 버린다. firstCell 은 탭이 맡은 첫 칸이고, maxCells 는 첫 칸을 넣은 이 끌기의 상한이다 (Capacity 로 자른다).
        /// firstPending 이 true 면 첫 칸은 아직 하지 않았다 (고양이가 하러 걸어가는 중): 남은 예약의 맨 앞이다.
        /// action 이 None 이거나 maxCells 가 1 보다 작으면 끌기를 시작하지 않는다.
        /// </summary>
        public void Begin(FarmAction action, Vector2Int firstCell, int maxCells, bool firstPending = false)
        {
            Clear();
            if (action == FarmAction.None || maxCells < 1)
            {
                return;
            }

            Action = action;
            _maxCells = Math.Min(maxCells, _cells.Length);
            _cells[0] = firstCell;
            _count = 1;
            _head = firstPending ? 0 : 1;
            IsAccepting = true;
            if (firstPending)
            {
                Version++;
            }
        }

        /// <summary>
        /// 이미 한 첫 칸을 다시 남은 예약의 맨 앞에 둔다 (씨앗을 든 채 맨흙을 끌면 탭이 간 첫 칸에도 심는다). 아직 아무것도 꺼내지 않았을 때만 하고 그때 true.
        /// </summary>
        public bool ReopenFirst()
        {
            if (_count < 1 || _head != 1)
            {
                return false;
            }

            _head = 0;
            Version++;
            return true;
        }

        /// <summary>
        /// 손가락이 지나간 칸 하나를 더한다. actionAtCell 은 그 칸의 지금 동작이다. 더하는 중이 아니거나, 동작이 다르거나, 이미 받은 칸이거나,
        /// 상한에 닿았으면 false 이고 아무것도 바꾸지 않는다.
        /// </summary>
        public bool TryAdd(Vector2Int cell, FarmAction actionAtCell)
        {
            if (!IsAccepting || actionAtCell != Action || _count >= _maxCells || Contains(cell))
            {
                return false;
            }

            _cells[_count] = cell;
            _count++;
            Version++;
            return true;
        }

        /// <summary>다음 예약 칸을 꺼내지 않고 본다 (고양이가 그 칸으로 걷는 동안에도 남은 예약이다). 남은 것이 없으면 false.</summary>
        public bool TryPeek(out Vector2Int cell)
        {
            if (_head >= _count)
            {
                cell = default;
                return false;
            }

            cell = _cells[_head];
            return true;
        }

        /// <summary>다음 예약 칸을 꺼낸다 (했거나 건너뛰었다). 남은 것이 없으면 false.</summary>
        public bool TryDequeue(out Vector2Int cell)
        {
            if (_head >= _count)
            {
                cell = default;
                return false;
            }

            cell = _cells[_head];
            _head++;
            Version++;
            return true;
        }

        /// <summary>index 번째로 남은 예약 칸 (0 이 다음 차례).</summary>
        public Vector2Int GetPending(int index)
        {
            if (index < 0 || index >= PendingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _cells[_head + index];
        }

        /// <summary>
        /// index 번째로 남은 예약 칸의 바로 앞 칸: 그 칸으로 끌려 온 칸이다 (0 번의 앞은 앞서 한 칸이거나 첫 칸).
        /// 첫 칸 자신이 남은 예약이면 앞 칸이 없어 그 칸을 돌려준다. 발자국이 끈 방향을 보는 데 쓴다.
        /// </summary>
        public Vector2Int GetPendingPrevious(int index)
        {
            if (index < 0 || index >= PendingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            int at = _head + index;
            return at == 0 ? _cells[0] : _cells[at - 1];
        }

        /// <summary>손가락을 뗐다. 더하지 않고 남은 예약은 끝까지 한다.</summary>
        public void StopAccepting()
        {
            IsAccepting = false;
        }

        /// <summary>끌기와 남은 예약을 모두 버린다 (새 탭, 누르고 걷기, 창, 지역 전환, 가방 가득).</summary>
        public void Clear()
        {
            bool hadAny = IsActive;
            Action = FarmAction.None;
            IsAccepting = false;
            _count = 0;
            _head = 0;
            _maxCells = 0;
            if (hadAny)
            {
                Version++;
            }
        }

        /// <summary>
        /// from 에서 to 로 손가락이 지나간 칸 가운데 step 번째 (1 이 from 다음 칸, StepCount 번째가 to). 한 프레임에 여러 칸을 건너뛴 빠른 끌기에서
        /// 그 사이의 칸을 빠뜨리지 않으려고 쓴다. 대각선 한 걸음도 한 칸이다.
        /// </summary>
        public static Vector2Int StepAlong(Vector2Int from, Vector2Int to, int step)
        {
            int steps = StepCount(from, to);
            if (steps == 0)
            {
                return from;
            }

            float t = (float)step / steps;
            return new Vector2Int(
                from.x + Mathf.RoundToInt((to.x - from.x) * t),
                from.y + Mathf.RoundToInt((to.y - from.y) * t));
        }

        /// <summary>from 에서 to 까지 지나가는 칸의 수 (체비쇼프 거리).</summary>
        public static int StepCount(Vector2Int from, Vector2Int to)
        {
            return Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.y - from.y));
        }

        private bool Contains(Vector2Int cell)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_cells[i] == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
