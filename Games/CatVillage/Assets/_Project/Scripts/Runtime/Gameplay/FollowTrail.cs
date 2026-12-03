using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 발자국 한 칸의 따라가기: 이끄는 쪽(고양이)의 칸과, 따라가는 쪽이 쉴 칸(이끄는 쪽이 마지막으로 떠난 칸)을 기억한다.
    /// 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class FollowTrail
    {
        /// <summary>한 칸의 이웃의 수.</summary>
        public const int NeighborCount = 8;

        /// <summary>한 번에 이보다 멀리 옮겨지면 걸음이 아니다. 1 이어야 쉴 칸이 언제나 이끄는 칸의 이웃이다.</summary>
        public const int JumpCells = 1;

        private const int WestIndex = 0;
        private const int EastIndex = 1;
        private const int SouthIndex = 2;
        private const int NorthIndex = 3;
        private const int SouthWestIndex = 4;
        private const int SouthEastIndex = 5;
        private const int NorthWestIndex = 6;
        private const int NorthEastIndex = 7;

        private bool _isSet;
        private Vector2Int _leaderCell;
        private Vector2Int _restCell;

        /// <summary>Reset 을 한 번이라도 불렀고 Clear 하지 않았으면 true.</summary>
        public bool IsSet => _isSet;

        /// <summary>이끄는 쪽이 마지막으로 보인 칸. IsSet 이 아니면 (0, 0).</summary>
        public Vector2Int LeaderCell => _leaderCell;

        /// <summary>따라가는 쪽이 쉴 칸. IsSet 이 아니면 (0, 0).</summary>
        public Vector2Int RestCell => _restCell;

        /// <summary>center 의 여덟 이웃을 서, 동, 남, 북, 남서, 남동, 북서, 북동 순서로 준다. index 가 0~7 밖이면 ArgumentOutOfRangeException.</summary>
        public static Vector2Int NeighborOf(Vector2Int center, int index)
        {
            switch (index)
            {
                case WestIndex:
                    return new Vector2Int(center.x - 1, center.y);
                case EastIndex:
                    return new Vector2Int(center.x + 1, center.y);
                case SouthIndex:
                    return new Vector2Int(center.x, center.y - 1);
                case NorthIndex:
                    return new Vector2Int(center.x, center.y + 1);
                case SouthWestIndex:
                    return new Vector2Int(center.x - 1, center.y - 1);
                case SouthEastIndex:
                    return new Vector2Int(center.x + 1, center.y - 1);
                case NorthWestIndex:
                    return new Vector2Int(center.x - 1, center.y + 1);
                case NorthEastIndex:
                    return new Vector2Int(center.x + 1, center.y + 1);
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        /// <summary>두 칸을 그대로 기억한다. 두 칸이 이웃인지 보지 않는다 (겹쳐 놓일 때는 둘이 같다).</summary>
        public void Reset(Vector2Int leaderCell, Vector2Int restCell)
        {
            _isSet = true;
            _leaderCell = leaderCell;
            _restCell = restCell;
        }

        /// <summary>기억을 지운다. 두 칸이 (0, 0) 으로 돌아간다.</summary>
        public void Clear()
        {
            _isSet = false;
            _leaderCell = Vector2Int.zero;
            _restCell = Vector2Int.zero;
        }

        /// <summary>이끄는 쪽의 지금 칸을 본다. 이웃 칸으로 걸었으면 쉴 칸이 방금 떠난 칸이 된다. IsSet 이 아니면 InvalidOperationException.</summary>
        public FollowStep Observe(Vector2Int leaderCell)
        {
            if (!_isSet)
            {
                throw new InvalidOperationException("Reset 을 부르기 전에는 볼 수 없다");
            }

            if (leaderCell == _leaderCell)
            {
                return FollowStep.Stayed;
            }

            // 가로·세로 차의 큰 쪽 (여덟 이웃이 거리 1 이다). 아주 먼 칸에서도 넘치지 않게 넓은 정수로 뺀다.
            long distance = Math.Max(
                Math.Abs((long)leaderCell.x - _leaderCell.x), Math.Abs((long)leaderCell.y - _leaderCell.y));
            if (distance > JumpCells)
            {
                // 쉴 칸은 그대로 둔다. 부른 쪽이 Reset 으로 다시 정한다.
                _leaderCell = leaderCell;
                return FollowStep.Jumped;
            }

            _restCell = _leaderCell;
            _leaderCell = leaderCell;
            return FollowStep.Moved;
        }
    }
}
