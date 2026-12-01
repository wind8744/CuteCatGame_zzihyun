using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 한 단계의 집의 배치: 바닥과 비워 두는 칸, 놓인 조각 (놓은 순서). 놓기의 판정과 "문에서 닿는 칸"을 답한다.
    /// 길의 규칙은 하나다: 길을 막는 가구는 문에서 닿던 칸이, 그 칸 말고는, 하나도 닿지 않게 되지 않을 때만 놓인다.
    /// 에셋도 가방도 모른다. 바닥과 비워 두는 칸은 만든 쪽이 넣어 주고, 그 id 가 가구인가와 밟는가는 받은 함수에게 묻는다.
    /// 버퍼는 만들 때 한 번 잡는다. 그 뒤의 판정은 할당이 없다.
    /// </summary>
    public sealed class DecorLayout
    {
        /// <summary>placementOf 의 답: 가구가 아니다.</summary>
        public const int UnknownItem = -1;

        /// <summary>placementOf 의 답: 밟을 수 있는 가구.</summary>
        public const int WalkableItem = 0;

        /// <summary>placementOf 의 답: 길을 막는 가구.</summary>
        public const int BlockingItem = 1;

        private const int NoPiece = -1;
        private const int NoCell = -1;
        private const int NeighbourCount = 4;

        private readonly Func<string, int> _placementOf;
        private readonly bool[] _floor;
        private readonly bool[] _keepClear;

        // 칸 → 조각의 번호. 없으면 NoPiece.
        private readonly int[] _pieceAt;

        // 너비 우선 탐색의 줄과 도장. 도장이 지금 것과 같은 칸이 마지막 탐색에서 닿은 칸이다.
        private readonly int[] _queue;
        private readonly int[] _seen;
        private readonly List<DecorPiece> _pieces;
        private int _stamp;

        public DecorLayout(int width, int height, Vector2Int door, Func<string, int> placementOf)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            if (placementOf == null)
            {
                throw new ArgumentNullException(nameof(placementOf));
            }

            Width = width;
            Height = height;
            Door = door;
            _placementOf = placementOf;

            int cellCount = width * height;
            _floor = new bool[cellCount];
            _keepClear = new bool[cellCount];
            _pieceAt = new int[cellCount];
            _queue = new int[cellCount];
            _seen = new int[cellCount];
            _pieces = new List<DecorPiece>(cellCount);
            for (int i = 0; i < cellCount; i++)
            {
                _pieceAt[i] = NoPiece;
            }
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>문(포털)의 칸. 닿는 칸은 여기서부터 센다.</summary>
        public Vector2Int Door { get; }

        /// <summary>조각의 수.</summary>
        public int Count => _pieces.Count;

        /// <summary>준비: 그 칸은 바닥이다. 조각을 놓기 전에만 부른다. 격자 밖이면 ArgumentOutOfRangeException.</summary>
        public void MarkFloor(Vector2Int cell)
        {
            _floor[RequireIndex(cell)] = true;
        }

        /// <summary>준비: 그 칸은 비워 둔다. 바닥이 아닌 칸에도 표시만 한다. 격자 밖이면 ArgumentOutOfRangeException.</summary>
        public void MarkKeepClear(Vector2Int cell)
        {
            _keepClear[RequireIndex(cell)] = true;
        }

        /// <summary>그 칸이 바닥인가. 격자 밖이면 false.</summary>
        public bool IsFloor(Vector2Int cell)
        {
            int index = IndexOf(cell);
            return index != NoCell && _floor[index];
        }

        /// <summary>그 칸이 비워 두는 칸인가. 격자 밖이면 false.</summary>
        public bool IsKeepClear(Vector2Int cell)
        {
            int index = IndexOf(cell);
            return index != NoCell && _keepClear[index];
        }

        /// <summary>index 번째 조각 (놓은 순서). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public DecorPiece GetPiece(int index)
        {
            if (index < 0 || index >= _pieces.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _pieces[index];
        }

        /// <summary>그 칸의 조각. 없거나 격자 밖이면 false.</summary>
        public bool TryGetAt(Vector2Int cell, out DecorPiece piece)
        {
            int index = IndexOf(cell);
            if (index == NoCell || _pieceAt[index] == NoPiece)
            {
                piece = default;
                return false;
            }

            piece = _pieces[_pieceAt[index]];
            return true;
        }

        /// <summary>그 칸이 열려 있는가: 바닥이고, 비워 두는 칸이 아니고, 조각이 없다.</summary>
        public bool IsOpen(Vector2Int cell)
        {
            int index = IndexOf(cell);
            return index != NoCell && _floor[index] && !_keepClear[index] && _pieceAt[index] == NoPiece;
        }

        /// <summary>그 가구를 그 칸에 놓을 수 있는가. 아무것도 바꾸지 않고 할당이 없다.</summary>
        public DecorCheck Check(string itemId, Vector2Int cell)
        {
            DecorCheck structure = CheckStructure(itemId, cell, out int placement);
            if (structure != DecorCheck.Ok || placement == WalkableItem)
            {
                return structure;
            }

            // 길의 판정: 그 칸을 막아도 문에서 닿던 칸이, 그 칸 말고는, 줄지 않아야 한다.
            // 문에서 닿지 않던 칸(가구에 둘러싸인 빈 칸)은 막아도 닿는 칸이 줄지 않는다.
            int index = IndexOf(cell);
            int before = CountReachable(NoCell);
            bool wasReachable = _seen[index] == _stamp;
            int after = CountReachable(index);
            return after == before - (wasReachable ? 1 : 0) ? DecorCheck.Ok : DecorCheck.BlocksPath;
        }

        /// <summary>Check 가 Ok 일 때만 조각을 끝에 더한다. 더했으면 true.</summary>
        public bool Place(string itemId, Vector2Int cell)
        {
            if (Check(itemId, cell) != DecorCheck.Ok)
            {
                return false;
            }

            Add(itemId, cell);
            return true;
        }

        /// <summary>길을 보지 않고 조각을 끝에 더한다 (복원과 넓히기가 쓴다). Ok 가 아니면 더하지 않는다. BlocksPath 는 내지 않는다.</summary>
        public DecorCheck Restore(string itemId, Vector2Int cell)
        {
            DecorCheck structure = CheckStructure(itemId, cell, out int _);
            if (structure == DecorCheck.Ok)
            {
                Add(itemId, cell);
            }

            return structure;
        }

        /// <summary>그 칸의 조각을 뺀다. 뒤의 조각은 순서를 지킨 채 한 자리씩 당겨진다. 없으면 false 이고 itemId 는 빈 글자다.</summary>
        public bool Remove(Vector2Int cell, out string itemId)
        {
            int index = IndexOf(cell);
            if (index == NoCell || _pieceAt[index] == NoPiece)
            {
                itemId = string.Empty;
                return false;
            }

            itemId = RemovePiece(_pieceAt[index]);
            return true;
        }

        /// <summary>길을 막는 조각 가운데 가장 나중에 놓은 것을 뺀다. 없으면 false.</summary>
        public bool RemoveLastBlocking()
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                if (!_pieces[i].IsWalkable)
                {
                    RemovePiece(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>문에서 닿는 칸인가. 격자 밖, 바닥이 아닌 칸, 길을 막는 조각의 칸은 false.</summary>
        public bool IsReachable(Vector2Int cell)
        {
            int index = IndexOf(cell);
            if (index == NoCell)
            {
                return false;
            }

            CountReachable(NoCell);
            return _seen[index] == _stamp;
        }

        /// <summary>비워 두는 칸이 전부 문에서 닿는가.</summary>
        public bool AreKeepClearCellsReachable()
        {
            CountReachable(NoCell);
            for (int i = 0; i < _keepClear.Length; i++)
            {
                if (_keepClear[i] && _seen[i] != _stamp)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>문에서 닿는 칸의 수 (문 포함).</summary>
        public int CountReachable()
        {
            return CountReachable(NoCell);
        }

        /// <summary>조각을 놓은 순서대로 target 에 Restore 로 옮긴다. 자기는 바뀌지 않는다. 옮기지 못한 수를 돌려준다.</summary>
        public int CopyPiecesTo(DecorLayout target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            int skipped = 0;
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (target.Restore(_pieces[i].ItemId, _pieces[i].Cell) != DecorCheck.Ok)
                {
                    skipped++;
                }
            }

            return skipped;
        }

        // Check 에서 길의 판정만 뺀 것. placement 는 Ok 일 때만 뜻이 있다.
        private DecorCheck CheckStructure(string itemId, Vector2Int cell, out int placement)
        {
            placement = string.IsNullOrEmpty(itemId) ? UnknownItem : _placementOf(itemId);
            if (placement == UnknownItem)
            {
                return DecorCheck.UnknownItem;
            }

            int index = IndexOf(cell);
            if (index == NoCell || !_floor[index])
            {
                return DecorCheck.NotFloor;
            }

            if (_keepClear[index])
            {
                return DecorCheck.KeepClear;
            }

            if (_pieceAt[index] != NoPiece)
            {
                return DecorCheck.Occupied;
            }

            return DecorCheck.Ok;
        }

        // 밟는가는 놓는 그때의 답이다.
        private void Add(string itemId, Vector2Int cell)
        {
            _pieceAt[IndexOf(cell)] = _pieces.Count;
            _pieces.Add(new DecorPiece(itemId, cell, _placementOf(itemId) == WalkableItem));
        }

        // 조각 하나를 빼고 칸 → 번호의 표를 다시 적는다 (조각은 마흔아홉 이하다).
        private string RemovePiece(int pieceIndex)
        {
            string itemId = _pieces[pieceIndex].ItemId;
            _pieces.RemoveAt(pieceIndex);
            for (int i = 0; i < _pieceAt.Length; i++)
            {
                _pieceAt[i] = NoPiece;
            }

            for (int i = 0; i < _pieces.Count; i++)
            {
                _pieceAt[IndexOf(_pieces[i].Cell)] = i;
            }

            return itemId;
        }

        // 문 칸에서 시작하는 너비 우선 탐색. 상하좌우만 잇는다 (대각선은 양옆이 다 열려야 지나므로 같은 답이다).
        // blockedIndex 는 막은 것으로 치는 칸이다 (없으면 NoCell). 닿은 칸에는 지금의 도장이 찍힌다.
        private int CountReachable(int blockedIndex)
        {
            _stamp++;
            int head = 0;
            int tail = 0;
            int door = IndexOf(Door);
            if (door == NoCell || !_floor[door] || door == blockedIndex || IsBlocked(door))
            {
                return 0;
            }

            _queue[tail++] = door;
            _seen[door] = _stamp;
            while (head < tail)
            {
                int current = _queue[head++];
                int x = current % Width;
                int y = current / Width;
                for (int direction = 0; direction < NeighbourCount; direction++)
                {
                    // 오른쪽, 왼쪽, 위, 아래.
                    int nextX = direction == 0 ? x + 1 : direction == 1 ? x - 1 : x;
                    int nextY = direction == 2 ? y + 1 : direction == 3 ? y - 1 : y;
                    if (nextX < 0 || nextX >= Width || nextY < 0 || nextY >= Height)
                    {
                        continue;
                    }

                    int next = nextY * Width + nextX;
                    if (_seen[next] != _stamp && _floor[next] && next != blockedIndex && !IsBlocked(next))
                    {
                        _seen[next] = _stamp;
                        _queue[tail++] = next;
                    }
                }
            }

            return tail;
        }

        // 길을 막는 조각이 있는 칸인가. 밟는 조각은 막지 않는다.
        private bool IsBlocked(int index)
        {
            return _pieceAt[index] != NoPiece && !_pieces[_pieceAt[index]].IsWalkable;
        }

        private int IndexOf(Vector2Int cell)
        {
            if (cell.x < 0 || cell.x >= Width || cell.y < 0 || cell.y >= Height)
            {
                return NoCell;
            }

            return cell.y * Width + cell.x;
        }

        private int RequireIndex(Vector2Int cell)
        {
            int index = IndexOf(cell);
            if (index == NoCell)
            {
                throw new ArgumentOutOfRangeException(nameof(cell));
            }

            return index;
        }
    }
}
