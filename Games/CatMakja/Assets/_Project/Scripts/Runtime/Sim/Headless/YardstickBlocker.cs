using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 잣대의 막기 (허브 §14.4): 깃발 고양이 앞 길목에서 그쪽에 가까운 틈 뒤에 선다.
    /// 연타는 깃발 고양이가 앞에 보이면 쿨다운마다 밀치고, 지키는 손은 돌진이 닿는 거리에 들어올 때만 민다.
    /// 근성이 찼으면 다음 길목으로 물러난다. 달리는 잣대처럼 늦지 않은 지금의 세계를 본다. 소품은 쓰지 않는다.
    /// </summary>
    public sealed class YardstickBlocker : BrainBase
    {
        // 밀치는 거리: 탭이 닿는 3.2 u 에, 시동 동안 깃발 고양이가 다가오는 몫을 더했다. 연타는 보이면 누른다.
        private const float GuardRange = 3.8f;
        private const float GuardJitter = 0.3f;
        private const float MashRange = 5f;
        private const float PostReached = 0.15f;
        private const float ImmuneSlack = 0.1f;

        private readonly bool _mashes;
        private float _range;

        public YardstickBlocker(AiTuning ai, AiProfile profile, bool mashes)
            : base(ai, profile)
        {
            _mashes = mashes;
        }

        protected override void VisitOwn<TV>(ref TV v)
        {
            _range = v.Float(_range);
        }

        protected override void OnReset(World world)
        {
            _range = GuardRange;
        }

        protected override bool WantItem(World world, CatBody me)
        {
            return false;
        }

        protected override void SteerVacuum(World world, CatBody me)
        {
        }

        protected override void OnThink(World world)
        {
            CatBody me = world.GetCat(Me);
            if (me.State != CatState.Free) return;
            CatBody runner = world.Runner;
            CatSnapshot seen = world.Observe(World.RunnerIndex, 0);
            float dx = seen.X - me.X;
            float dy = seen.Y - me.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            bool inFront = seen.Y <= me.Y + Ai.OwnGoalMargin;
            if (me.CooldownTicks <= 0 && inFront)
            {
                bool hittable = !world.ArmorActive && seen.State != CatState.Air && seen.State != CatState.Carried && seen.State != CatState.Fall
                    && seen.State != CatState.Fly && runner.Immune <= ImmuneSlack;
                if (_mashes ? d < MashRange : hittable && d < _range)
                {
                    Press(dx, dy);
                    _range = GuardRange + RandomRange(-GuardJitter, GuardJitter);
                    return;
                }
            }

            int choke = world.NextChokeIndex(MathF.Max(runner.Y, seen.Y) + Ai.BehindSlack);
            bool giveUp = world.ArmorActive || world.Grit >= world.Tuning.GritMax;
            if (giveUp && choke >= 0 && choke + 1 < world.ChokeCount) choke++;
            float px;
            float py;
            if (choke < 0)
            {
                px = seen.X;
                py = MathF.Min(world.Course.Length - 1f, MathF.Max(runner.Y + Ai.FinishGuardAhead, me.Y));
            }
            else
            {
                int pick = 0;
                float best = float.MaxValue;
                for (int g = 0; g < world.GapCount(choke); g++)
                {
                    float off = MathF.Abs(world.GetGap(choke, g).Center - seen.X);
                    if (off >= best) continue;
                    best = off;
                    pick = g;
                }

                px = world.GetGap(choke, pick).Center;
                py = world.ChokeY(choke) + world.Course.ChokeThickness * 0.5f + Ai.PostBehind;
            }

            float qx = px - me.X;
            float qy = py - me.Y;
            if (qx * qx + qy * qy > PostReached * PostReached) SteerTo(world, me, px, py, -1);
        }
    }
}
