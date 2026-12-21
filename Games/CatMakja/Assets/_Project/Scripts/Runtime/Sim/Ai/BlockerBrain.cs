using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>막는 고양이의 두뇌: 자리 잡기, 맞붙기, 틈에 버티기, 앞지르기, 따라가 한 대 더, 물러나기 (허브 §10.1).</summary>
    public sealed partial class BlockerBrain : BrainBase
    {
        private const float PostReached = 0.15f;
        private const float ChargePostSlack = 0.8f;
        private const float ChargeApproachSpeed = 1f;
        private const float ImmuneSlack = 0.1f;

        private readonly TeamBoard _board;
        private bool _charging;
        private int _staggerTicks;
        private int _waitTicks;
        private int _yieldTicks;
        private bool _wasTumbling;
        private bool _follow;
        private int _retreatChoke;
        private bool _retreat;
        private int _chargeChoke;
        private int _patienceChoke;
        private bool _patient;
        private float _postX;
        private float _postY;

        public BlockerBrain(AiTuning ai, AiProfile profile, TeamBoard board)
            : base(ai, profile)
        {
            _board = board ?? throw new ArgumentNullException(nameof(board));
        }

        /// <summary>지금 지키러 가는 자리 (뷰가 짝꿍의 표식에 쓴다).</summary>
        public float PostX => _postX;
        public float PostY => _postY;

        // 칠판은 함께 쓰는 것이라 담는 쪽 (TurnRunner) 이 한 번 지난다
        protected override void VisitOwn<TV>(ref TV v)
        {
            _charging = v.Bool(_charging);
            _staggerTicks = v.Int(_staggerTicks);
            _waitTicks = v.Int(_waitTicks);
            _yieldTicks = v.Int(_yieldTicks);
            _wasTumbling = v.Bool(_wasTumbling);
            _follow = v.Bool(_follow);
            _retreatChoke = v.Int(_retreatChoke);
            _retreat = v.Bool(_retreat);
            _chargeChoke = v.Int(_chargeChoke);
            _patienceChoke = v.Int(_patienceChoke);
            _patient = v.Bool(_patient);
            _postX = v.Float(_postX);
            _postY = v.Float(_postY);
            VisitPlans(ref v);
        }

        protected override void OnReset(World world)
        {
            _charging = false;
            _staggerTicks = SimTuning.Ticks(Ai.StaggerMin);
            _waitTicks = 0;
            _yieldTicks = 0;
            _wasTumbling = false;
            _follow = false;
            _retreatChoke = -1;
            _retreat = false;
            _chargeChoke = -1;
            _patienceChoke = -1;
            _patient = false;
            CatBody me = world.GetCat(Me);
            _postX = me.X;
            _postY = me.Y;
            ResetItemPlans();
        }

        protected override void OnSense(World world)
        {
            _board.Update(world);
        }

        protected override void OnThink(World world)
        {
            _board.Update(world);
            CatBody me = world.GetCat(Me);
            CatBody runner = world.Runner;
            CatSnapshot seen = world.Observe(World.RunnerIndex, Profile.DelayTicks);
            AiPersona persona = Profile.Persona;

            if (me.State == CatState.Windup)
            {
                if (_charging) Hold();
                return;
            }

            if (me.State == CatState.Charge)
            {
                ThinkCharge(world, me, runner, seen);
                return;
            }

            _charging = false;
            if (me.State != CatState.Free) return;

            // 깃발 고양이가 새로 날아갔으면 따라가 한 대 더 칠지 한 번 정한다
            bool tumbling = seen.State == CatState.Air || seen.State == CatState.Roll || seen.State == CatState.GetUp || seen.State == CatState.Fall;
            if (tumbling && !_wasTumbling) _follow = Random() < persona.FollowLike;
            _wasTumbling = tumbling;

            // 근성 두 칸이면 물러날지 길목마다 한 번 정한다
            int passed = world.ChokesPassed;
            if (world.Grit < world.Tuning.GritMax - 1)
            {
                _retreat = false;
                _retreatChoke = -1;
            }
            else if (_retreatChoke != passed)
            {
                _retreatChoke = passed;
                _retreat = Random() < persona.RetreatLike;
            }

            bool armored = world.ArmorActive;
            bool giveUp = armored || _retreat;
            int mate = _board.Mate(world, Me);
            bool front = _board.Front == Me;

            // 뒤 지키기: 앞이 아니면 그다음 길목에 먼저 가 있는다. 사람도 짝꿍이 뒤 지키기면 번갈아 앞지른다.
            Formation formation = mate >= 0 && _board.IsHuman(mate) ? persona.FormationWithHuman : persona.Formation;
            if (!persona.IsHuman) _board.SetRearGuard(Me, formation == Formation.RearGuard);
            bool rear = persona.IsHuman ? mate >= 0 && _board.IsRearGuard(mate) : formation == Formation.RearGuard;

            // 본 것은 반응 시간만큼 옛것이다. 가던 대로 갔으리라 보고 어림한다 (그래서 꺾는 속임에 넘어간다).
            bool walking = seen.State == CatState.Free || seen.State == CatState.Charge;
            float lookAhead = walking ? persona.React * persona.Predict : 0f;
            if (walking && Mistake == MistakeKind.Fooled) lookAhead = Ai.FooledLook;
            float rx = seen.X + seen.Vx * lookAhead;
            float ry = seen.Y + seen.Vy * lookAhead;
            int choke = world.NextChokeIndex(MathF.Max(runner.Y, ry) + Ai.BehindSlack);
            if (giveUp && choke >= 0 && choke + 1 < world.ChokeCount) choke++;

            int postChoke = -1;
            _board.SetPostChoke(Me, -1);
            if (choke < 0)
            {
                // 마지막 길목 뒤: 결승선 앞을 지킨다
                _postX = rx;
                _postY = MathF.Min(world.Course.Length - 1f, MathF.Max(runner.Y + Ai.FinishGuardAhead, me.Y));
            }
            else
            {
                postChoke = choke;
                if (!front && rear && choke + 1 < world.ChokeCount) postChoke = choke + 1;
                _board.SetPostChoke(Me, postChoke);
                ChoosePost(world, postChoke, front, formation, rx, ry);
                if (world.HasHazards) LeaveWetPost(world);
            }

            float dx = rx - me.X;
            float dy = ry - me.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (Doze(world, me, d)) return;
            if (world.HasItems && ThinkWithItems(world, me, postChoke)) return;
            bool canShove = me.CooldownTicks <= 0 && world.Tick >= LapseUntil;
            bool hittable = !armored && seen.State != CatState.Air && seen.State != CatState.Carried && seen.State != CatState.Fall && runner.Immune <= ImmuneSlack;
            bool inFront = ry <= me.Y + Ai.OwnGoalMargin || Mistake == MistakeKind.OwnGoal;
            float trigger = Ai.EngageRange * Profile.Eager;
            if (Mistake == MistakeKind.Whiff) trigger *= Ai.WhiffReach;

            if (tumbling && _follow && !giveUp && hittable && d < Ai.FollowRange && runner.Y <= me.Y + Ai.OwnGoalMargin)
            {
                // 따라가 한 대 더
                if (canShove && d < Ai.CloseRange)
                {
                    PressAim(dx, dy, 0f);
                    return;
                }

                SteerTo(world, me, rx, ry + world.Tuning.CatRadius, -1);
                return;
            }

            // 헛친 빈틈을 받아친다 (허브 §4.4): 깃발 고양이가 돌진했거나 그 뒤에 굳어 있으면 내 돌진이 닿는 거리에서 바로 친다.
            // 본 것은 반응 시간만큼 옛것이라, 느린 두뇌와 짧은 굳음에서는 빈틈이 닫힌 뒤에 닿는다.
            bool opening = seen.State == CatState.Lunge || seen.State == CatState.Recover;
            bool mayHit = canShove && hittable && !giveUp && inFront;
            bool canPunish = mayHit && opening && d < PunishReach(world);
            bool canEngage = mayHit && d < trigger && !(tumbling && !_follow);

            // 양보한 시간을 세는 일이 안에 있어 생각마다 한 번만 부른다
            bool isHeld = (canPunish || canEngage) && HoldForMate(world, me, runner, mate, d);
            if (canPunish && !isHeld)
            {
                PressAim(dx + seen.Vx * Ai.AimLead, dy + seen.Vy * Ai.AimLead, Profile.AimSigma);
                return;
            }

            if (canEngage)
            {
                if (!isHeld && WantShove(world, seen, me, d))
                {
                    if (Random() > Profile.Mistake * 0.5f)
                    {
                        float lead = Ai.AimLead;
                        PressAim(dx + seen.Vx * lead, dy + seen.Vy * lead, Profile.AimSigma);
                        return;
                    }
                }
            }
            else
            {
                _waitTicks = 0;
                _yieldTicks = 0;
            }

            if (canShove && !giveUp && hittable && postChoke >= 0 && TryStartCharge(world, me, seen, d, postChoke))
            {
                return;
            }

            float px = _postX - me.X;
            float py = _postY - me.Y;
            if (px * px + py * py > PostReached * PostReached)
            {
                SteerTo(world, me, _postX, _postY, -1);
            }
        }

        // 지킬 자리: 맡은 틈의 바로 뒤 (틈에 버티는 고양이는 틈 안).
        private void ChoosePost(World world, int choke, bool front, Formation formation, float rx, float ry)
        {
            AiPersona persona = Profile.Persona;
            int count = world.GapCount(choke);
            bool shared = _board.Shared(world, Me, choke);
            int pick = persona.IsHuman && shared ? NearestGap(world, choke, world.GetCat(Me).X) : _board.GapFor(world, Me, choke, rx);
            GapData gap = world.GetGap(choke, pick);
            float wallY = world.ChokeY(choke);
            float behind = world.Course.ChokeThickness * 0.5f + Ai.PostBehind;
            _postX = gap.Center;
            _postY = persona.Plug && (shared || count == 1) ? wallY : wallY + behind;
            if (!shared || persona.IsHuman) return;

            if (count == 1)
            {
                // 틈이 하나뿐이면 뒤쪽이 옆에 비켜 선다 (날아오는 짝꿍에 치이지 않게)
                if (!front) Flank(gap.Center, wallY + behind, gap.Center >= 0f ? -1f : 1f);
                return;
            }

            if (persona.Plug || formation != Formation.Together) return;

            // 같이 덤빈다: 깃발 고양이가 짝꿍의 틈으로 붙으면 그 옆으로 모인다. 내 틈은 비지만 닿는 거리 안이다.
            if (ry > wallY || wallY - ry > Ai.ConvergeRange) return;
            int near = NearestGap(world, choke, rx);
            if (near == pick) return;
            float mateGap = world.GetGap(choke, near).Center;
            if (MathF.Abs(rx - mateGap) + Ai.ConvergeBias > MathF.Abs(rx - gap.Center)) return;
            Flank(mateGap, wallY + behind, gap.Center >= mateGap ? 1f : -1f);
        }

        // 나비의 버릇: 젖은 바닥에 서지 않고 그 뒤로 물러선다
        private void LeaveWetPost(World world)
        {
            if (Profile.Persona.WetShy <= 0f) return;
            foreach (AreaData wet in world.Course.Wet)
            {
                if (wet.Contains(_postX, _postY)) _postY = wet.Y1 + world.Tuning.CatRadius;
            }
        }

        private void Flank(float x, float y, float side)
        {
            _postX = x + side * Ai.FlankSide;
            _postY = y + Ai.FlankBack;
        }

        private static int NearestGap(World world, int choke, float x)
        {
            int pick = 0;
            float best = float.MaxValue;
            for (int g = 0; g < world.GapCount(choke); g++)
            {
                float off = MathF.Abs(world.GetGap(choke, g).Center - x);
                if (off < best)
                {
                    best = off;
                    pick = g;
                }
            }

            return pick;
        }

        private bool WantShove(World world, CatSnapshot seen, CatBody me, float d)
        {
            AiPersona persona = Profile.Persona;
            int passed = world.ChokesPassed;
            if (_patienceChoke != passed)
            {
                _patienceChoke = passed;
                _patient = Random() < persona.Patience;
            }

            bool opening = seen.State == CatState.Recover || seen.State == CatState.Windup || seen.State == CatState.Lunge;
            if (Mistake == MistakeKind.Whiff) return true;
            if (_patient || (Mistake == MistakeKind.Habit && persona.Patience > 0f))
            {
                // 상대의 헛손질을 기다렸다 받아친다
                return opening || d < Ai.PatienceCloseRange;
            }

            float closing = seen.Vx * (me.X - seen.X) + seen.Vy * (me.Y - seen.Y);
            if (d > 1e-4f) closing /= d;
            return closing > Ai.ClosingSpeed || d < Ai.CloseRange || Random() < Ai.PrematureRate * Profile.Eager;
        }

        // 사람이 앞에 있으면 길목마다 첫 맞붙음을 양보하고, 같은 길목의 둘째는 조금 늦게 친다.
        private bool HoldForMate(World world, CatBody me, CatBody runner, int mate, float d)
        {
            if (mate < 0) return false;
            CatBody other = world.GetCat(mate);
            float mx = other.X - runner.X;
            float my = other.Y - runner.Y;
            float mateDistance = MathF.Sqrt(mx * mx + my * my);
            bool mateReady = other.State == CatState.Free && other.CooldownTicks <= 0 && other.Y >= runner.Y - Ai.BehindSlack;

            if (_board.IsHuman(mate) && mateReady && _board.LastShoveChoke(mate) != world.ChokesPassed
                && mateDistance <= d + Ai.YieldSlack && _yieldTicks < SimTuning.Ticks(Ai.YieldMax))
            {
                _yieldTicks++;
                return true;
            }

            int since = world.Tick - _board.LastShoveTick(mate);
            if (since >= 0 && since < _staggerTicks) return true;

            if (!_board.IsHuman(mate) && mateReady && mateDistance < d && mateDistance < Ai.EngageRange
                && _waitTicks < SimTuning.Ticks(Ai.StaggerGiveUp))
            {
                _waitTicks++;
                return true;
            }

            _staggerTicks = SimTuning.Ticks(RandomRange(Ai.StaggerMin, Ai.StaggerMax));
            return false;
        }

        // 받아치러 나가는 거리: 성급한 만큼 멀리서, 그래도 돌진이 닿는 데까지만
        private float PunishReach(World world)
        {
            SimTuning t = world.Tuning;
            float tap = t.ShoveLungeSpeed * t.ShoveLungeTime + t.HitRange;
            float reach = Ai.PunishRange * Profile.Eager;
            return reach < tap ? reach : tap;
        }

        private void PressAim(float ax, float ay, float sigma)
        {
            Swerve(ax, ay, sigma > 0f ? RandomGauss(sigma) : 0f, out float x, out float y);
            Press(x, y);
        }

        // 겨눈 쪽을 angle 만큼 비튼 단위 벡터. 각으로 바꿨다 되돌리지 않고 회전으로 해, 초월함수는 작은 각의 cos·sin 둘이다 (M2 §3.2).
        // 겨눈 쪽이 0 이면 옛 Atan2(0, 0) 처럼 +x 에서 비튼다.
        private static void Swerve(float ax, float ay, float angle, out float x, out float y)
        {
            float m = MathF.Sqrt(ax * ax + ay * ay);
            if (m > 0f)
            {
                ax /= m;
                ay /= m;
            }
            else
            {
                ax = 1f;
                ay = 0f;
            }

            float cos = DetMath.Cos(angle);
            float sin = DetMath.Sin(angle);
            x = ax * cos - ay * sin;
            y = ax * sin + ay * cos;
        }

        // 한 틈 길목에서 다가오는 깃발 고양이를 보면 모으기 시작한다 (예고가 보인다).
        private bool TryStartCharge(World world, CatBody me, CatSnapshot seen, float d, int choke)
        {
            if (_chargeChoke == choke) return false;
            if (d < Ai.ChargeStartMin || d > Ai.ChargeStartMax) return false;
            if (seen.Vy < ChargeApproachSpeed || seen.Y > me.Y) return false;
            float px = _postX - me.X;
            float py = _postY - me.Y;
            if (px * px + py * py > ChargePostSlack * ChargePostSlack) return false;
            _chargeChoke = choke;
            float like = Profile.ChargeLike * (world.GapCount(choke) == 1 ? 1f : Ai.ChargeTwoGapScale);
            if (Random() >= like) return false;
            _charging = true;
            Press(seen.X - me.X, seen.Y - me.Y);
            return true;
        }

        private void ThinkCharge(World world, CatBody me, CatBody runner, CatSnapshot seen)
        {
            float dx = seen.X + seen.Vx * Ai.AimLead - me.X;
            float dy = seen.Y + seen.Vy * Ai.AimLead - me.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            bool hittable = !world.ArmorActive && seen.State != CatState.Air && seen.State != CatState.Fall && runner.Immune <= ImmuneSlack;
            bool held = me.HoldTime >= Ai.ChargeMinHold;
            if (_charging && held && hittable && d < Ai.ChargeReleaseRange && seen.Y <= me.Y + Ai.OwnGoalMargin)
            {
                // 놓는다: 이 틱의 스틱 방향으로 돌진한다
                _charging = false;
                Swerve(dx, dy, RandomGauss(Profile.AimSigma), out float x, out float y);
                Move(x, y);
                return;
            }

            if (_charging) Hold();
        }
    }
}
