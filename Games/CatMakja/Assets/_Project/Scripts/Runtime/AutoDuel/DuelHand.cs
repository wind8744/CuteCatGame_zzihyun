using System;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 사람 대신 경기를 하는 손: 달릴 때는 다음 길목의 가까운 틈으로, 막을 때는 달리는 고양이의 앞으로 가고, 가까이 온 상대를 밀치고, 몇 초마다 소품을 쓴다.
    /// 보이는 세계만 보고 정한다 (같은 세계에서는 같은 입력). 잘하려는 손이 아니다: 두 기기가 서로 다른 입력을 끝없이 내게 하는 손이다.
    /// </summary>
    public static class DuelHand
    {
        private const float ShoveRange = 1.7f;
        private const float BlockAhead = 1.2f;
        private const float ChokeLookBack = 0.6f;
        private const int ItemEveryTicks = 300;
        private const int ItemAtTick = 150;

        /// <summary>지금의 입력. 밀치기와 소품을 막 누를지는 알려만 준다: 부르는 쪽이 제 경기에 넘긴다.</summary>
        public static SimInput Think(IMatchScene scene, out bool pressShove, out bool pressItem)
        {
            if (scene == null) throw new ArgumentNullException(nameof(scene));
            World world = scene.World;
            pressShove = false;
            pressItem = false;
            if (world == null || scene.PlayerCat < 0 || scene.PlayerCat >= world.CatCount) return default;

            CatBody me = world.GetCat(scene.PlayerCat);
            float targetX;
            float targetY = me.Y + 1f;
            if (scene.PlayerRuns)
            {
                targetX = NextGapX(world, me);
            }
            else
            {
                targetX = world.Runner.X;
                targetY = world.Runner.Y + BlockAhead;
            }

            pressShove = EnemyNear(world, me) && me.Cooldown <= 0f;
            pressItem = world.ClockTicks % ItemEveryTicks == ItemAtTick;
            return new SimInput { MoveX = Clamp(targetX - me.X), MoveY = Clamp(targetY - me.Y), AimAssist = true };
        }

        private static float NextGapX(World world, CatBody me)
        {
            for (int choke = 0; choke < world.ChokeCount; choke++)
            {
                if (world.ChokeY(choke) + ChokeLookBack < me.Y) continue;
                float best = float.MaxValue;
                float x = 0f;
                for (int g = 0; g < world.GapCount(choke); g++)
                {
                    float center = world.GetGap(choke, g).Center;
                    if (Math.Abs(center - me.X) >= best) continue;
                    best = Math.Abs(center - me.X);
                    x = center;
                }

                return x;
            }

            return me.X;
        }

        private static bool EnemyNear(World world, CatBody me)
        {
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody other = world.GetCat(i);
                if (other.Team == me.Team || other.Tumbling) continue;
                float dx = other.X - me.X;
                float dy = other.Y - me.Y;
                if ((dx * dx) + (dy * dy) < ShoveRange * ShoveRange) return true;
            }

            return false;
        }

        private static float Clamp(float value)
        {
            return value < -1f ? -1f : (value > 1f ? 1f : value);
        }
    }
}
