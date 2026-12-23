using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>그림을 그리려고 남긴 한 타의 틱마다의 공과 고양이.</summary>
    public sealed class AceTrace
    {
        public List<BallState> Balls { get; } = new List<BallState>();
        public List<CatState> Cats { get; } = new List<CatState>();

        /// <summary>발이 공에 닿은 틱. 안 덮쳤으면 -1.</summary>
        public int ContactTick { get; private set; } = -1;

        internal void Copy(Stroke stroke, int lastTick)
        {
            for (int tick = 0; tick <= lastTick; tick++)
            {
                Balls.Add(stroke.BallAt(tick));
                Cats.Add(stroke.CatAt(tick));
            }
        }

        internal void CopyAfter(BallTrack after, int contactTick)
        {
            ContactTick = contactTick;
            for (int tick = 0; tick <= after.LastTick; tick++) Balls.Add(after[tick]);
        }
    }
}
