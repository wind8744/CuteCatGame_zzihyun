using System;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 남은 수만 아는 일(거두기, 심기, 사기)을 "3/8" 로 센다 (M10f). 판정은 상태를 갖지 않아 몇 개를 이미 했는지 모른다.
    /// 같은 목표가 이어지는 동안 남은 수가 준 만큼을 한 것으로 친다. 목표나 날이 바뀌면 처음부터다. 저장하지 않고 할당이 없다.
    /// </summary>
    public sealed class GuideTally
    {
        private GuidePick _last = GuidePick.None;
        private int _day;
        private int _left;
        private int _done;

        /// <summary>남은 수만 아는 목표면 Count 와 Total 을 채워 돌려준다. 다른 목표는 그대로다.</summary>
        public GuidePick Count(GuidePick pick, int day)
        {
            bool isSame = day == _day && pick.IsSameGoal(_last);
            _last = pick;
            _day = day;
            if (!IsCountedDown(pick.Goal))
            {
                return pick;
            }

            _done = isSame ? _done + Math.Max(0, _left - pick.Total) : 0;
            _left = pick.Total;
            return pick.WithCount(_done, _done + _left);
        }

        private static bool IsCountedDown(GuideGoalKind goal)
        {
            return goal == GuideGoalKind.PickCrops || goal == GuideGoalKind.PlantSeeds || goal == GuideGoalKind.BuySeeds || goal == GuideGoalKind.BuyMore;
        }
    }
}
