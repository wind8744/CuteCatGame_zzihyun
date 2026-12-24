using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 사람 대신 경기를 하는 간단한 손: 달릴 때는 다음 길목의 가까운 틈으로, 막을 때는 깃발 고양이의 앞으로 간다. 가까이 온 상대를 밀친다.
    /// 같은 세계에서는 같은 입력을 낸다. 화면과 할당을 보는 테스트가 쓴다.
    /// </summary>
    internal static class ScriptedPlayer
    {
        private const float ShoveRange = 1.7f;
        private const float BlockAhead = 1.2f;
        private const float BoxStandOff = 1.4f;
        private const float BoxAim = 0.6f;
        private const float ChokeLookBack = 0.6f;

        public static SimInput Think(MatchDirector director)
        {
            SimInput input = Think(director, out bool isPressing);
            if (isPressing) director.QueuePress();
            return input;
        }

        /// <summary>어느 경기든 (온라인의 창도) 같은 손이다. 누를지는 알려만 준다: 부르는 쪽이 제 경기에 넘긴다.</summary>
        public static SimInput Think(IMatchScene director, out bool isPressing)
        {
            World world = director.World;
            CatBody me = world.GetCat(director.PlayerCat);
            float targetX = me.X;
            float targetY = me.Y + 1f;
            if (director.PlayerRuns)
            {
                targetX = NextGapX(world, me);
            }
            else
            {
                targetX = world.Runner.X;
                targetY = world.Runner.Y + BlockAhead;
            }

            var move = new Vector2(Mathf.Clamp(targetX - me.X, -1f, 1f), Mathf.Clamp(targetY - me.Y, -1f, 1f));
            isPressing = EnemyNear(world, me) && me.Cooldown <= 0f;
            return new SimInput { MoveX = move.x, MoveY = move.y, AimAssist = true };
        }

        /// <summary>달리는 턴에 첫 상자 더미 앞으로 가서 모아 치기로 무너뜨린다.</summary>
        public static SimInput BreakBox(MatchDirector director)
        {
            World world = director.World;
            CatBody me = world.GetCat(director.PlayerCat);
            float boxX = world.BoxSpan(0).Center;
            float standY = world.ChokeY(world.BoxChoke(0)) - BoxStandOff;
            if (!director.PlayerRuns || world.BoxCollapsed(0) || me.Y < standY - 1f) return Think(director);

            var move = new Vector2(Mathf.Clamp(boxX - me.X, -1f, 1f), 1f);
            bool ready = Mathf.Abs(boxX - me.X) < BoxAim;
            bool charged = me.State == CatState.Charge && me.HoldTime >= world.Tuning.ChargeMaxHold * 0.8f;
            if (!ready) move.y = 0f;
            return new SimInput { MoveX = move.x, MoveY = move.y, Shove = ready && !charged };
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
                    if (Mathf.Abs(center - me.X) >= best) continue;
                    best = Mathf.Abs(center - me.X);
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
                if (dx * dx + dy * dy < ShoveRange * ShoveRange) return true;
            }

            return false;
        }
    }
}
