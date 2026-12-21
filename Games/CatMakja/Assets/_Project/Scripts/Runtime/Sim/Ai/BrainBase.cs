using System;

namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>AI 두뇌의 공통: 씨앗 난수, 반응 지연, 틈을 지나는 길 찾기.</summary>
    public abstract partial class BrainBase : IBrain
    {
        private const float EntryStandOff = 0.3f;
        private const float GapTargetBias = 0.5f;
        private const float WallSlide = 0.15f;

        private SimRandom _rng;
        private SimInput _out;
        private int _nextLapseRoll;
        private readonly MistakeBag _bag;
        private int _mistakeUntil;

        protected BrainBase(AiTuning ai, AiProfile profile)
        {
            Ai = ai ?? throw new ArgumentNullException(nameof(ai));
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _bag = new MistakeBag(profile.Persona);
        }

        public AiProfile Profile { get; }
        protected AiTuning Ai { get; }
        protected int Me { get; private set; }
        protected int LapseUntil { get; private set; }

        /// <summary>지금 저지르고 있는 실수. 늦은 반응은 LapseUntil 이 따로 센다.</summary>
        public MistakeKind Mistake { get; private set; }

        public void Reset(World world, int catIndex, uint seed)
        {
            Me = catIndex;
            _rng = new SimRandom(SimRandom.Mix(seed, (uint)catIndex + 1u));
            _out = default;
            LapseUntil = 0;
            _nextLapseRoll = 0;
            _mistakeUntil = 0;
            Mistake = MistakeKind.None;
            _bag.Reset();
            ResetItems(seed);
            ResetHazards(world, seed);
            OnReset(world);
        }

        /// <summary>상태 한 벌의 두뇌 몫 (M2 §3.1): 공통, 소품 앞, 장치 앞, 그리고 두뇌마다의 것 (VisitOwn). 수치와 성격은 설정이다.</summary>
        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            Me = v.Int(Me);
            _rng.Visit(ref v);
            _out = SimState.Visit(ref v, _out);
            LapseUntil = v.Int(LapseUntil);
            _nextLapseRoll = v.Int(_nextLapseRoll);
            _mistakeUntil = v.Int(_mistakeUntil);
            Mistake = (MistakeKind)v.Int((int)Mistake);
            _bag.Visit(ref v);
            VisitItems(ref v);
            VisitHazards(ref v);
            VisitOwn(ref v);
        }

        public SimInput Think(World world)
        {
            _out = default;
            RollLapse(world);
            CatBody me = world.GetCat(Me);
            if (!world.HasHazards)
            {
                ThinkOnce(world, me);
                return _out;
            }

            OnSense(world);
            if (GazeAtStall(world, me)) return _out;
            ThinkOnce(world, me);
            AvoidMovers(world, me);
            return _out;
        }

        private void ThinkOnce(World world, CatBody me)
        {
            if (!world.HasItems)
            {
                OnThink(world);
                return;
            }

            OnSense(world);
            if (ReactToItems(world, me)) return;
            OnThink(world);
            FinishWithItems(world, me);
        }

        protected abstract void OnReset(World world);

        /// <summary>그 두뇌만의 틱 사이 상태를 지난다 (ISimState.Visit 의 끝).</summary>
        protected abstract void VisitOwn<TV>(ref TV v) where TV : struct, IStateVisitor;

        protected abstract void OnThink(World world);

        /// <summary>소품 때문에 OnThink 를 건너뛰는 틱에도 해야 하는 일 (팀 칠판 읽기).</summary>
        protected virtual void OnSense(World world)
        {
        }

        protected float Random()
        {
            return _rng.Next();
        }

        protected float RandomRange(float min, float max)
        {
            return _rng.Range(min, max);
        }

        protected float RandomGauss(float sigma)
        {
            return _rng.Gauss(sigma);
        }

        protected void Move(float dx, float dy)
        {
            float m = MathF.Sqrt(dx * dx + dy * dy);
            if (m < 1e-4f) return;
            _out.MoveX = dx / m;
            _out.MoveY = dy / m;
        }

        /// <summary>지금까지 정한 이번 틱의 입력.</summary>
        protected SimInput PeekMove()
        {
            return _out;
        }

        /// <summary>이번 틱에 밀치기 버튼을 누른다. 방향은 스틱이 정한다.</summary>
        protected void Press(float aimX, float aimY)
        {
            Move(aimX, aimY);
            _out.Shove = true;
        }

        /// <summary>모으는 동안 버튼을 누른 채로 둔다.</summary>
        protected void Hold()
        {
            _out.Shove = true;
        }

        /// <summary>
        /// (tx, ty) 로 가는 방향. 사이에 길목 벽이 있으면 틈 앞에 줄을 맞춘 뒤 지나간다.
        /// gap 이 0 이상이면 첫 벽에서 그 틈을 쓴다.
        /// </summary>
        protected void SteerTo(World world, CatBody me, float tx, float ty, int gap)
        {
            float r = world.Tuning.CatRadius;
            float half = world.Course.ChokeThickness * 0.5f + r;
            bool up = ty >= me.Y;
            int choke = -1;
            int count = world.ChokeCount;
            if (up)
            {
                for (int i = 0; i < count; i++)
                {
                    float y = world.ChokeY(i);
                    if (me.Y < y + half && ty > y - half)
                    {
                        choke = i;
                        break;
                    }
                }
            }
            else
            {
                for (int i = count - 1; i >= 0; i--)
                {
                    float y = world.ChokeY(i);
                    if (me.Y > y - half && ty < y + half)
                    {
                        choke = i;
                        break;
                    }
                }
            }

            if (choke < 0)
            {
                Move(tx - me.X, ty - me.Y);
                return;
            }

            int gaps = world.GapCount(choke);
            if (gap < 0 || gap >= gaps)
            {
                gap = 0;
                float best = float.MaxValue;
                for (int i = 0; i < gaps; i++)
                {
                    float c = world.GetGap(choke, i).Center;
                    float cost = MathF.Abs(c - me.X) + GapTargetBias * MathF.Abs(c - tx) + GapHazard(world, choke, i);
                    if (cost < best)
                    {
                        best = cost;
                        gap = i;
                    }
                }
            }

            float wallY = world.ChokeY(choke);
            float bottom = wallY - half;
            float top = wallY + half;
            bool inBand = me.Y > bottom && me.Y < top;
            if (inBand)
            {
                // 이미 어느 틈 안에 들어와 있으면 그 틈으로 지난다 (다른 틈으로 가려고 기둥을 밀고 서 있지 않는다)
                for (int i = 0; i < gaps; i++)
                {
                    GapData inside = world.GetGap(choke, i);
                    if (me.X > inside.Left && me.X < inside.Right)
                    {
                        gap = i;
                        break;
                    }
                }
            }

            GapData g = world.GetGap(choke, gap);
            float lim = g.Width * 0.5f - r - Ai.GapMargin;
            if (lim < 0f) lim = 0f;
            float off = me.X - g.Center;
            if (MathF.Abs(off) > lim)
            {
                // 벽 앞에서 틈에 줄을 맞춘다. 이미 벽에 붙어 있으면 옆으로만 간다 (벽을 밀고 서 있지 않는다).
                float entryY = up ? bottom - EntryStandOff : top + EntryStandOff;
                float entryX = g.Center + (off > 0f ? lim : -lim) * GapTargetBias;
                Move(entryX - me.X, inBand ? (up ? -WallSlide : WallSlide) : entryY - me.Y);
                return;
            }

            float throughX = tx < g.Center - lim ? g.Center - lim : (tx > g.Center + lim ? g.Center + lim : tx);
            Move(throughX - me.X, ty - me.Y);
        }

        // 가끔 실수한다. 늦은 반응이면 그동안 새로 밀치지 않고, 나머지는 두뇌가 Mistake 를 보고 저지른다.
        private void RollLapse(World world)
        {
            if (Mistake != MistakeKind.None && world.Tick >= _mistakeUntil) Mistake = MistakeKind.None;
            if (world.Tick < _nextLapseRoll) return;
            _nextLapseRoll = world.Tick + SimTuning.Ticks(Ai.ThinkInterval);
            if (world.Tick < LapseUntil || _rng.Next() >= Profile.Mistake * Ai.LapseRate) return;
            int ticks = SimTuning.Ticks(_rng.Range(Ai.LapseMin, Ai.LapseMax));
            if (Profile.Persona.IsHuman)
            {
                LapseUntil = world.Tick + ticks;
                return;
            }

            if (Mistake != MistakeKind.None) return;
            Mistake = _bag.Draw(ItemRandom(), HasItemOut(world), Me != World.RunnerIndex);
            if (Mistake == MistakeKind.OwnItem) ticks = SimTuning.Ticks(Ai.ForgetSeconds);
            if (Mistake == MistakeKind.Late) LapseUntil = world.Tick + ticks;
            if (Mistake == MistakeKind.Habit) IndulgeHabit();
            _mistakeUntil = world.Tick + ticks;
        }
    }
}
