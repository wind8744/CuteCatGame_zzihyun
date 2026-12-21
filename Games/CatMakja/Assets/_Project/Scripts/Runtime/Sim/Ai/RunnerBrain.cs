using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>깃발 고양이의 두뇌: 틈 고르기, 속이기, 예고 보고 비키기, 돌진으로 빠지기, 밀치고 가기 (허브 §10.1).</summary>
    public sealed partial class RunnerBrain : BrainBase
    {
        private const float FarAhead = 1000f;
        private const float SideStep = 1.2f;
        private const float DodgeSide = 0.85f;
        private const float DodgeForward = 0.5f;
        private const float DashSide = 0.8f;
        private const float DashForward = 0.6f;
        private const float ClearAngle = 0.2f;
        private const float FeintBack = 0.7f;
        private const float FeintSide = 0.5f;

        private int _choke;
        private int _gap;
        private int _nextGapThink;
        private int _dodgeUntil;
        private float _dodgeX;
        private float _dodgeY;
        private int _feintUntil;
        private int _feintCool;
        private int _strikeTicks;
        private int _strikeDelay;
        private int _avoidChoke;
        private int _avoidGap;
        private bool _wasDown;
        private int _zoneChoke;
        private int _zoneTicks;
        private int _dodgeRollTick;

        public RunnerBrain(AiTuning ai, AiProfile profile)
            : base(ai, profile)
        {
        }

        protected override void VisitOwn<TV>(ref TV v)
        {
            _choke = v.Int(_choke);
            _gap = v.Int(_gap);
            _nextGapThink = v.Int(_nextGapThink);
            _dodgeUntil = v.Int(_dodgeUntil);
            _dodgeX = v.Float(_dodgeX);
            _dodgeY = v.Float(_dodgeY);
            _feintUntil = v.Int(_feintUntil);
            _feintCool = v.Int(_feintCool);
            _strikeTicks = v.Int(_strikeTicks);
            _strikeDelay = v.Int(_strikeDelay);
            _avoidChoke = v.Int(_avoidChoke);
            _avoidGap = v.Int(_avoidGap);
            _wasDown = v.Bool(_wasDown);
            _zoneChoke = v.Int(_zoneChoke);
            _zoneTicks = v.Int(_zoneTicks);
            _dodgeRollTick = v.Int(_dodgeRollTick);
        }

        protected override void OnReset(World world)
        {
            _choke = -1;
            _gap = -1;
            _nextGapThink = 0;
            _dodgeUntil = 0;
            _feintUntil = 0;
            _feintCool = 0;
            _strikeTicks = 0;
            _strikeDelay = 0;
            _avoidChoke = -1;
            _avoidGap = -1;
            _wasDown = false;
            _zoneChoke = -1;
            _zoneTicks = 0;
            _dodgeRollTick = -1000;
        }

        protected override void OnThink(World world)
        {
            CatBody me = world.GetCat(Me);
            if (me.State != CatState.Free)
            {
                if (me.Tumbling) _wasDown = true;
                return;
            }

            if (_wasDown)
            {
                // 방금 막힌 틈은 한동안 꺼린다
                _wasDown = false;
                _avoidChoke = _choke;
                _avoidGap = _gap;
                _nextGapThink = 0;
            }

            int delay = Profile.DelayTicks;
            float r = world.Tuning.CatRadius;
            int tick = world.Tick;

            int choke = world.NextChokeIndex(me.Y - r);
            if (choke >= 0 && (choke != _choke || tick >= _nextGapThink || _gap >= world.GapCount(choke)))
            {
                _gap = ChooseGap(world, me, choke, delay);
                _choke = choke;
                _nextGapThink = tick + SimTuning.Ticks(Ai.GapThinkInterval);
            }

            // 길목 앞에서 오래 서 있지 않는다: 시간이 차면 밀고 들어간다
            bool inZone = choke >= 0 && me.Y > world.ChokeY(choke) - Ai.CommitZone;
            if (!inZone || choke != _zoneChoke)
            {
                _zoneChoke = inZone ? choke : -1;
                _zoneTicks = 0;
            }
            else
            {
                _zoneTicks++;
            }

            bool bull = world.ArmorActive || world.Grit >= Ai.BullGrit || _zoneTicks > SimTuning.Ticks(Ai.CommitSeconds);

            if (tick < _dodgeUntil)
            {
                Move(_dodgeX, _dodgeY);
                return;
            }

            SteerTo(world, me, me.X, me.Y + FarAhead, choke >= 0 ? _gap : -1);
            SimInput forward = PeekMove();
            float mx = forward.MoveX;
            float my = forward.MoveY;

            // 가장 가까운 위협
            int threat = -1;
            float td = float.MaxValue;
            CatSnapshot seen = default;
            for (int i = 1; i < world.CatCount; i++)
            {
                CatSnapshot b = world.Observe(i, delay);
                if (b.State == CatState.Air || b.State == CatState.Roll || b.State == CatState.GetUp || b.State == CatState.Carried || b.State == CatState.Fall) continue;
                if (b.Y <= me.Y - Ai.ThreatBehindSlack) continue;
                float d = Distance(b.X - me.X, b.Y - me.Y);
                if (d < td)
                {
                    td = d;
                    threat = i;
                    seen = b;
                }
            }

            if (threat < 0 || td >= Ai.ThreatRange) return;
            float ux = (seen.X - me.X) / (td > 1e-4f ? td : 1f);
            float uy = (seen.Y - me.Y) / (td > 1e-4f ? td : 1f);
            bool ready = me.CooldownTicks <= 0 && tick >= LapseUntil;
            bool lunging = seen.State == CatState.Windup || seen.State == CatState.Lunge;
            bool blockerReady = (seen.State == CatState.Free || seen.State == CatState.Charge) && seen.Cooldown <= Ai.ReadyCooldown;

            if (bull)
            {
                // 근성을 믿는다: 길을 막은 몸은 밀쳐 낸다
                if (ready && td < Ai.StrikeRange) PressAt(ux, uy, seen.X < me.X ? 1f : -1f);
                return;
            }

            if (lunging)
            {
                // 예고를 보고 옆으로 비킨다. 돌진이 남아 있으면 돌진으로.
                if (tick - _dodgeRollTick > SimTuning.Ticks(Ai.DodgeTime) * 2)
                {
                    _dodgeRollTick = tick;
                    if (Random() < Profile.Mistake || Mistake == MistakeKind.Fooled) return;
                    float side = me.X - seen.X >= 0f ? 1f : -1f;
                    float hw = world.Course.Width * 0.5f - r;
                    if (MathF.Abs(me.X + side * SideStep) > hw) side = -side;
                    _dodgeX = side * DodgeSide;
                    _dodgeY = DodgeForward;
                    _dodgeUntil = tick + SimTuning.Ticks(Ai.DodgeTime);
                    if (ready && Random() > Profile.Mistake)
                    {
                        Press(side * DashSide, DashForward);
                        return;
                    }

                    Move(_dodgeX, _dodgeY);
                }

                return;
            }

            if (seen.State == CatState.Charge && td < Ai.ChargeDangerRange)
            {
                // 모으는 것이 보인다: 닿는 거리 밖에서 옆으로 흔든다
                float side = me.X - seen.X >= 0f ? 1f : -1f;
                Move(-ux * FeintBack + side * FeintSide, -uy * FeintBack);
                return;
            }

            if (!blockerReady && td < Ai.DashRange)
            {
                // 빈틈: 돌진으로 지나간다
                if (ready)
                {
                    Press(mx, my);
                }

                return;
            }

            if (!blockerReady) return;

            if (seen.Immune > 0f && td < Ai.FeintRange)
            {
                // 막 일어난 상대는 밀쳐도 안 날아간다: 닿는 거리 밖에서 기다린다
                Move(-ux * FeintBack - uy * FeintSide, -uy * FeintBack + ux * FeintSide);
                return;
            }

            if (tick < _feintUntil)
            {
                Move(-ux * FeintBack - uy * FeintSide, -uy * FeintBack + ux * FeintSide);
                return;
            }

            if (td < Ai.FeintRange && tick > _feintCool && Random() < Profile.Persona.Juke * Ai.FeintRate)
            {
                // 속이기: 닿는 거리 끝에서 멈칫했다 물러난다
                _feintUntil = tick + SimTuning.Ticks(RandomRange(Ai.FeintMin, Ai.FeintMax));
                _feintCool = tick + SimTuning.Ticks(RandomRange(Ai.FeintCooldownMin, Ai.FeintCooldownMax));
                Move(-ux, -uy);
                return;
            }

            float reach = Mistake == MistakeKind.Whiff ? Ai.StrikeRange * Ai.WhiffReach : Ai.StrikeRange;
            if (td < reach && ready)
            {
                // 길을 막은 몸은 닿는 거리 끝에서 먼저 비스듬히 밀쳐 낸다. 망설이는 성격은 더 걸어 들어간다.
                if (_strikeTicks == 0)
                {
                    float wait = 1f - Profile.Persona.Strike;
                    _strikeDelay = SimTuning.Ticks(Ai.StrikeDelayMax * wait * wait * RandomRange(0.5f, 1.5f));
                }

                _strikeTicks++;
                if (_strikeTicks >= _strikeDelay)
                {
                    _strikeTicks = 0;
                    PressAt(ux, uy, seen.X < me.X ? 1f : -1f);
                }
            }
            else if (_strikeTicks > 0)
            {
                _strikeTicks--;
            }
        }

        private static float Distance(float dx, float dy)
        {
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private void PressAt(float ux, float uy, float side)
        {
            Press(ux - uy * ClearAngle * side, uy + ux * ClearAngle * side);
        }

        private int ChooseGap(World world, CatBody me, int choke, int delay)
        {
            int count = world.GapCount(choke);
            float wallY = world.ChokeY(choke);
            int best = 0;
            float bestScore = float.MinValue;
            for (int g = 0; g < count; g++)
            {
                GapData gap = world.GetGap(choke, g);
                float score = -MathF.Abs(me.X - gap.Center) * Ai.GapNearWeight + gap.Width * Ai.GapWidthWeight;
                for (int i = 1; i < world.CatCount; i++)
                {
                    CatSnapshot b = world.Observe(i, delay);
                    bool standing = b.State == CatState.Free || b.State == CatState.Windup || b.State == CatState.Lunge || b.State == CatState.Charge;
                    if (standing && MathF.Abs(b.Y - wallY) < Ai.GapBlockRangeY && MathF.Abs(b.X - gap.Center) < gap.Width * 0.5f + Ai.GapBlockMargin)
                    {
                        score -= Ai.GapBlockedPenalty;
                    }
                }

                if (choke == _choke && g == _gap) score += Ai.GapKeepBonus;
                if (choke == _avoidChoke && g == _avoidGap) score -= Ai.GapStoppedPenalty;
                score -= GapHazard(world, choke, g);
                score += RandomRange(-Ai.GapNoise, Ai.GapNoise);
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
