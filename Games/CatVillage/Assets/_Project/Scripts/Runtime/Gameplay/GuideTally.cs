using System;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 남은 수만 아는 일(거두기, 심기, 사기)을 "3/8" 로 센다 (M10f). 판정은 상태를 갖지 않아 몇 개를 이미 했는지 모른다.
    /// 같은 목표가 이어지는 동안 남은 수가 줄고 그 일의 결과(산 씨앗, 심은 작물)도 는 만큼만 한 것으로 친다: 재화를 딴 데 쓰거나 씨앗을 팔아도 남은 수는 준다.
    /// 목표나 날이 바뀌면 처음부터다. 저장하지 않고 할당이 없다.
    /// </summary>
    public sealed class GuideTally
    {
        private GuidePick _last = GuidePick.None;
        private int _day;
        private int _left;
        private int _result;
        private int _done;

        /// <summary>남은 수만 아는 목표면 Count 와 Total 을 채워 돌려준다. 다른 목표는 그대로다.</summary>
        public GuidePick Count(GuidePick pick, GuideFacts facts)
        {
            bool isSame = facts.Day == _day && pick.IsSameGoal(_last);
            _last = pick;
            _day = facts.Day;
            if (!IsCountedDown(pick.Goal))
            {
                return pick;
            }

            int result = ReadResult(pick, facts);
            _done = isSame ? _done + Math.Max(0, Math.Min(_left - pick.Total, result - _result)) : 0;
            _left = pick.Total;
            _result = result;
            return pick.WithCount(_done, _done + _left);
        }

        // 그 일을 하면 하나씩 느는 것. 다 자란 작물은 거두어야만 준다.
        private static int ReadResult(GuidePick pick, GuideFacts facts)
        {
            switch (pick.Goal)
            {
                case GuideGoalKind.PickCrops:
                    return -facts.RipeCrops;
                case GuideGoalKind.PlantSeeds:
                    return facts.GrowingCrops;
                default:
                    return pick.Entry == GuidePick.NoIndex ? facts.CheapestSeeds : facts.GetEntry(pick.Entry).Seeds;
            }
        }

        private static bool IsCountedDown(GuideGoalKind goal)
        {
            return goal == GuideGoalKind.PickCrops || goal == GuideGoalKind.PlantSeeds || goal == GuideGoalKind.BuySeeds || goal == GuideGoalKind.BuyMore;
        }
    }
}
