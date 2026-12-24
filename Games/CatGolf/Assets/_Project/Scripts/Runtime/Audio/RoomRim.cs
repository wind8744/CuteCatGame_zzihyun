using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Audio
{
    /// <summary>부딪친 벽이 방을 두른 것인지 방 안에 선 것인지 가른다: 벽 너머에서 막히지 않고 멀리 나가는 길이 있으면 두른 벽이다. 마당과 골프장은 둘의 재질이 다르다.</summary>
    internal sealed class RoomRim
    {
        private const int Rays = 16;
        private const float FarAway = 100f;
        private const float Behind = 0.3f;

        // 모서리의 틈으로 새지 않게 벽을 조금 늘이고, 길의 방향이 벽과 나란하지 않게 비튼다
        private const float Overlap = 0.02f;
        private const float FirstDegrees = 4.3f;

        private readonly Vector2[] _from;
        private readonly Vector2[] _to;

        public RoomRim(HoleData hole)
        {
            int count = 0;
            foreach (WallSegment wall in hole.Walls)
            {
                if (wall.IsHigh) count++;
            }

            _from = new Vector2[count];
            _to = new Vector2[count];
            int next = 0;
            foreach (WallSegment wall in hole.Walls)
            {
                if (!wall.IsHigh) continue;
                var from = new Vector2((float)wall.X1, (float)wall.Y1);
                var to = new Vector2((float)wall.X2, (float)wall.Y2);
                Vector2 more = (to - from).normalized * Overlap;
                _from[next] = from - more;
                _to[next++] = to + more;
            }
        }

        /// <summary>place 에서 벽에 부딪친 공이 맞은 것이 방을 두른 벽인가.</summary>
        public bool IsRim(Vector2 place)
        {
            Vector2 nearest = place;
            float least = float.MaxValue;
            for (int i = 0; i < _from.Length; i++)
            {
                Vector2 along = _to[i] - _from[i];
                float part = Mathf.Clamp01(Vector2.Dot(place - _from[i], along) / along.sqrMagnitude);
                Vector2 point = _from[i] + along * part;
                float distance = (point - place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = point;
            }

            Vector2 beyond = nearest + (nearest - place).normalized * Behind;
            for (int i = 0; i < Rays; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, FirstDegrees + i * 360f / Rays) * Vector2.right;
                if (!IsBlocked(beyond, beyond + way * FarAway)) return true;
            }

            return false;
        }

        private bool IsBlocked(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < _from.Length; i++)
            {
                bool isAcross = Side(from, to, _from[i]) != Side(from, to, _to[i]);
                if (isAcross && Side(_from[i], _to[i], from) != Side(_from[i], _to[i], to)) return true;
            }

            return false;
        }

        private static bool Side(Vector2 from, Vector2 to, Vector2 point)
        {
            return (to.x - from.x) * (point.y - from.y) - (to.y - from.y) * (point.x - from.x) > 0f;
        }
    }
}
