using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>이 턴이 끝날 때까지 남은 시간을 센다. 시계와 막판의 소리가 같은 값을 본다.</summary>
    internal static class MatchClock
    {
        /// <summary>남은 시간 (초). 후반에 앞 팀이 완주했으면 그 기록까지다.</summary>
        public static float SecondsLeft(World world)
        {
            // 온라인의 넷 스텝과 한 벌이다 (결정 장면의 조건이 이 값을 본다)
            return FeelRules.SecondsLeft(world);
        }
    }
}
