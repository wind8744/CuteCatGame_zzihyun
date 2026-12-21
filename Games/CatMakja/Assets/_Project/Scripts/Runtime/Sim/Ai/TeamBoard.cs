namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>
    /// 막는 편의 칠판 (허브 §10.1): 누가 앞을 맡는지, 누가 언제 밀쳤는지. 세계 상태만 읽으므로 사람이 낀 팀에서도 같다.
    /// </summary>
    public sealed class TeamBoard : ISimState
    {
        private const int Never = -100000;

        private readonly float _aheadSlack;
        private readonly float _coverRange;
        private readonly float _humanBias;
        private readonly bool[] _human = new bool[World.MaxCats];
        private readonly bool[] _rearGuard = new bool[World.MaxCats];
        private readonly int[] _lastShove = new int[World.MaxCats];
        private readonly int[] _shoveChoke = new int[World.MaxCats];
        private readonly CatState[] _prev = new CatState[World.MaxCats];
        private readonly int[] _postChoke = new int[World.MaxCats];
        private int _tick;
        private int _front;
        private int _frontChoke;

        public TeamBoard(AiTuning ai)
        {
            _aheadSlack = ai.BehindSlack;
            _coverRange = ai.GapCoverRange;
            _humanBias = ai.FrontHumanBias;
        }

        /// <summary>앞을 맡은 막는 고양이의 번호.</summary>
        public int Front => _front;

        public void Reset()
        {
            _tick = -1;
            _front = -1;
            _frontChoke = -2;
            for (int i = 0; i < World.MaxCats; i++)
            {
                _human[i] = false;
                _rearGuard[i] = false;
                _lastShove[i] = Never;
                _shoveChoke[i] = -1;
                _prev[i] = CatState.Free;
                _postChoke[i] = -1;
            }
        }

        /// <summary>상태 한 벌의 칠판 몫 (M2 §3.1). 거리 수치는 설정이다.</summary>
        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            for (int i = 0; i < World.MaxCats; i++)
            {
                _human[i] = v.Bool(_human[i]);
                _rearGuard[i] = v.Bool(_rearGuard[i]);
                _lastShove[i] = v.Int(_lastShove[i]);
                _shoveChoke[i] = v.Int(_shoveChoke[i]);
                _prev[i] = (CatState)v.Int((int)_prev[i]);
                _postChoke[i] = v.Int(_postChoke[i]);
            }

            _tick = v.Int(_tick);
            _front = v.Int(_front);
            _frontChoke = v.Int(_frontChoke);
        }

        public void SetHuman(int cat, bool human)
        {
            _human[cat] = human;
        }

        public bool IsHuman(int cat)
        {
            return _human[cat];
        }

        /// <summary>두뇌가 제 대형을 적는다. 뒤 지키기인 짝꿍과는 사람도 번갈아 앞지른다 (허브 §5).</summary>
        public void SetRearGuard(int cat, bool rearGuard)
        {
            _rearGuard[cat] = rearGuard;
        }

        public bool IsRearGuard(int cat)
        {
            return _rearGuard[cat];
        }

        /// <summary>그 고양이가 마지막으로 밀치기를 시작한 틱.</summary>
        public int LastShoveTick(int cat)
        {
            return _lastShove[cat];
        }

        /// <summary>그 고양이가 마지막으로 밀치기를 시작했을 때 깃발 고양이가 지난 길목의 수.</summary>
        public int LastShoveChoke(int cat)
        {
            return _shoveChoke[cat];
        }

        /// <summary>두뇌가 지금 지키려는 길목을 적는다 (사람 자리는 적지 않는다).</summary>
        public void SetPostChoke(int cat, int choke)
        {
            _postChoke[cat] = choke;
        }

        /// <summary>
        /// 그 길목에서 내가 맡을 틈. 같은 길목을 둘이 지키면 깃발 고양이에게 가까운 두 틈을 덜 걷는 쪽으로 나눈다
        /// (깃발 고양이가 옆으로 움직여도 둘이 엇갈려 자리를 바꾸지 않는다). 혼자면 깃발 고양이에게 가까운 틈이다.
        /// </summary>
        public int GapFor(World world, int me, int choke, float runnerX)
        {
            int count = world.GapCount(choke);
            int near = -1;
            int next = -1;
            float nearOff = float.MaxValue;
            float nextOff = float.MaxValue;
            for (int g = 0; g < count; g++)
            {
                float off = world.GetGap(choke, g).Center - runnerX;
                if (off < 0f) off = -off;
                if (off < nearOff)
                {
                    next = near;
                    nextOff = nearOff;
                    near = g;
                    nearOff = off;
                }
                else if (off < nextOff)
                {
                    next = g;
                    nextOff = off;
                }
            }

            int mate = Mate(world, me);
            if (mate < 0 || next < 0) return near;
            bool mateHere = _human[mate] ? MateCovers(world, mate, choke) : _postChoke[mate] == choke;
            if (!mateHere) return near;
            float myX = world.GetCat(me).X;
            float mateX = world.GetCat(mate).X;
            float a = world.GetGap(choke, near).Center;
            float b = world.GetGap(choke, next).Center;
            if (_human[mate])
            {
                // 사람은 선 자리에서 가까운 틈을 맡는다고 본다. 나는 남은 틈이다.
                return Abs(mateX - a) <= Abs(mateX - b) ? next : near;
            }

            float keep = Abs(myX - a) + Abs(mateX - b);
            float swap = Abs(myX - b) + Abs(mateX - a);
            if (keep == swap) return me < mate ? near : next;
            return keep < swap ? near : next;
        }

        /// <summary>같은 길목을 둘이 지키는가.</summary>
        public bool Shared(World world, int me, int choke)
        {
            int mate = Mate(world, me);
            if (mate < 0) return false;
            return _human[mate] ? MateCovers(world, mate, choke) : _postChoke[mate] == choke;
        }

        /// <summary>나 말고 같은 편 하나 (없으면 −1).</summary>
        public int Mate(World world, int me)
        {
            for (int i = 1; i < world.CatCount; i++)
            {
                if (i != me) return i;
            }

            return -1;
        }

        private static float Abs(float v)
        {
            return v < 0f ? -v : v;
        }

        // 사람은 어디를 지키는지 말해 주지 않는다: 그 길목 벽 가까이 서 있으면 지키는 것으로 본다
        private bool MateCovers(World world, int mate, int choke)
        {
            CatBody c = world.GetCat(mate);
            return !c.Tumbling && Abs(c.Y - world.ChokeY(choke)) <= _coverRange;
        }

        /// <summary>틱마다 한 번 세계를 읽는다. 여러 두뇌가 불러도 한 번만 계산한다.</summary>
        public void Update(World world)
        {
            if (_tick == world.Tick) return;
            _tick = world.Tick;
            CatBody runner = world.Runner;
            int choke = world.NextChokeIndex(runner.Y + _aheadSlack);
            float lineY = choke >= 0 ? world.ChokeY(choke) : runner.Y;
            // 앞을 맡은 쪽이 그 길목에서 뚫리기 전에는 바꾸지 않는다. 날아가는 동안에도, 짝꿍이 앞질러 지나가도 그대로다
            // (뒤 지키기가 자리를 비우고 되돌아오는 일이 없게).
            bool keep = false;
            if (_front > 0 && _frontChoke == choke)
            {
                CatBody f = world.GetCat(_front);
                keep = f.Y >= runner.Y - _aheadSlack;
            }

            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 1; i < world.CatCount; i++)
            {
                CatBody c = world.GetCat(i);
                if (c.State == CatState.Windup && _prev[i] != CatState.Windup)
                {
                    _lastShove[i] = world.Tick;
                    _shoveChoke[i] = world.ChokesPassed;
                }

                _prev[i] = c.State;
                if (keep) continue;

                // 앞: 깃발 고양이보다 앞에 있는 쪽 가운데, 깃발 고양이가 다음에 만날 길목에 더 가까운 쪽. 비슷하면 사람이다.
                bool ahead = c.Y >= runner.Y - _aheadSlack && c.State != CatState.Carried;
                float dy = c.Y - lineY;
                float score = (ahead ? 0f : 1000f) + (dy < 0f ? -dy : dy);
                if (_human[i]) score -= _humanBias;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            if (keep) return;
            _frontChoke = choke;
            _front = best;
        }
    }
}
