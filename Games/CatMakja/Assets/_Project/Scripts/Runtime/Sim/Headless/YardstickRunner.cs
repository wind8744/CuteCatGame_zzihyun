using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 잣대의 달리기 (허브 §14.4): 막는 고양이가 서 있지 않은 틈으로 걷기만 하거나, 걸으며 쿨다운마다 가는 쪽으로 밀친다.
    /// 때를 재지 않는 손이 어디까지 가는지를 잰다. 그 손이 낼 수 있는 가장 좋은 결과를 보려고 늦지 않은 지금의 세계를 본다. 소품은 쓰지 않는다.
    /// </summary>
    public sealed class YardstickRunner : BrainBase
    {
        private const float FarAhead = 1000f;

        private readonly bool _mashes;
        private int _choke;
        private int _gap;
        private int _nextGapThink;

        public YardstickRunner(AiTuning ai, AiProfile profile, bool mashes)
            : base(ai, profile)
        {
            _mashes = mashes;
        }

        protected override void VisitOwn<TV>(ref TV v)
        {
            _choke = v.Int(_choke);
            _gap = v.Int(_gap);
            _nextGapThink = v.Int(_nextGapThink);
        }

        protected override void OnReset(World world)
        {
            _choke = -1;
            _gap = -1;
            _nextGapThink = 0;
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
            int choke = world.NextChokeIndex(me.Y - world.Tuning.CatRadius);
            if (choke >= 0 && (choke != _choke || world.Tick >= _nextGapThink || _gap >= world.GapCount(choke)))
            {
                _gap = ChooseGap(world, me, choke);
                _choke = choke;
                _nextGapThink = world.Tick + SimTuning.Ticks(Ai.GapThinkInterval);
            }

            SteerTo(world, me, me.X, me.Y + FarAhead, choke >= 0 ? _gap : -1);
            if (!_mashes || me.CooldownTicks > 0) return;
            SimInput forward = PeekMove();
            Press(forward.MoveX, forward.MoveY);
        }

        // 가깝고 넓고, 막는 고양이가 서 있지 않은 틈
        private int ChooseGap(World world, CatBody me, int choke)
        {
            float wallY = world.ChokeY(choke);
            int best = 0;
            float bestScore = float.MinValue;
            for (int g = 0; g < world.GapCount(choke); g++)
            {
                GapData gap = world.GetGap(choke, g);
                float score = -MathF.Abs(me.X - gap.Center) * Ai.GapNearWeight + gap.Width * Ai.GapWidthWeight;
                for (int i = 1; i < world.CatCount; i++)
                {
                    CatSnapshot b = world.Observe(i, 0);
                    bool standing = b.State == CatState.Free || b.State == CatState.Windup || b.State == CatState.Lunge || b.State == CatState.Charge;
                    if (standing && MathF.Abs(b.Y - wallY) < Ai.GapBlockRangeY && MathF.Abs(b.X - gap.Center) < gap.Width * 0.5f + Ai.GapBlockMargin)
                    {
                        score -= Ai.GapBlockedPenalty;
                    }
                }

                if (choke == _choke && g == _gap) score += Ai.GapKeepBonus;
                score -= GapHazard(world, choke, g);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = g;
                }
            }

            return best;
        }
    }
}
