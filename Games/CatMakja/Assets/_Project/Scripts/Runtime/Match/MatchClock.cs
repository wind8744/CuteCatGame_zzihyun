using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>이 턴이 끝날 때까지 남은 시간을 센다. 시계와 막판의 소리가 같은 값을 본다.</summary>
    internal static class MatchClock
    {
        /// <summary>남은 시간 (초). 후반에 앞 팀이 완주했으면 그 기록까지다.</summary>
        public static float SecondsLeft(World world)
        {
            int ticks = world.HasChallenge && world.Challenge.Finished ? world.Challenge.Ticks : world.LimitTicks;
            return Mathf.Max(0, ticks - world.ClockTicks) * SimTuning.Dt;
        }
    }
}
