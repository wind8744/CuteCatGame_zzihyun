using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>공이 지나간 길 (틱마다 한 점). 바로 앞 타의 길을 옅게 남길 때 쓴다.</summary>
    public sealed class BallTrail
    {
        private readonly Vector2[] _points = new Vector2[2 * BallTrack.MaxRollTicks + 1];

        public int Count { get; private set; }

        /// <summary>담을 때마다 바뀐다. 점의 수가 같은 다른 길을 가려낸다.</summary>
        public int Version { get; private set; }

        public Vector2 this[int index] => _points[index];

        /// <summary>톡에서 지금 틱까지를 담는다. 앞의 것은 지운다.</summary>
        public void Record(Stroke stroke)
        {
            Count = stroke.CurrentTick + 1;
            Version++;
            for (int tick = 0; tick < Count; tick++)
            {
                ref readonly BallState ball = ref stroke.BallAt(tick);
                _points[tick] = new Vector2((float)ball.X, (float)ball.Y);
            }
        }
    }
}
