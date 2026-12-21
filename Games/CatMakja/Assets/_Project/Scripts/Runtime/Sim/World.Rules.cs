using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>턴의 규칙: 준비와 시계, 길목 통과, 근성, 감시 장치, 끝나는 조건 (허브 §4.3, §4.5, §10.4).</summary>
    public sealed partial class World
    {
        private const float WatchdogAheadSlack = 0.5f;

        private TurnPhase _phase;
        private int _prepTicks;
        private int _clockTicks;
        private bool _finished;
        private float _bestY;
        private int _chokesPassed;
        private int _grit;
        private int _stopsThisChoke;
        private int _armorTicks;
        private int _stuckTicks;
        private float _stallAnchorY;
        private int _stallTicks;
        private int _maxStallTicks;
        private int _watchdogCount;
        private bool _hasChallenge;
        private TurnRecord _challenge;

        public TurnPhase Phase => _phase;

        /// <summary>달린 시간 (틱). 준비 동안은 서 있다.</summary>
        public int ClockTicks => _clockTicks;
        public float ClockSeconds => _clockTicks * Dt;
        public float PrepSecondsLeft => _prepTicks * Dt;
        public int LimitTicks => _limitTicks;
        public bool Finished => _finished;

        /// <summary>깃발 고양이의 근성 칸 (0..GritMax).</summary>
        public int Grit => _grit;

        /// <summary>털이 서 있는가 (날아가지 않는다).</summary>
        public bool ArmorActive => _armorTicks > 0;
        public float ArmorSecondsLeft => _armorTicks * Dt;
        public int ChokesPassed => _chokesPassed;

        /// <summary>가장 멀리 간 거리의 몫 (0..1).</summary>
        public float Progress
        {
            get
            {
                float p = _bestY / _course.Length;
                return p < 0f ? 0f : (p > 1f ? 1f : p);
            }
        }

        /// <summary>새 거리가 없던 시간 (지금, 가장 길었던 것).</summary>
        public float StallSeconds => _stallTicks * Dt;
        public float MaxStallSeconds => _maxStallTicks * Dt;
        public int WatchdogCount => _watchdogCount;
        public bool HasChallenge => _hasChallenge;
        public TurnRecord Challenge => _challenge;
        public TurnRecord Record => new TurnRecord(_finished, _clockTicks, Progress);

        /// <summary>후반: 넘어야 할 전반 기록을 건다. 결과가 정해지는 순간 턴이 끝난다. Begin 뒤에 부른다.</summary>
        public void SetChallenge(TurnRecord first)
        {
            _hasChallenge = true;
            _challenge = first;
        }

        private void VisitRules<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _phase = (TurnPhase)v.Int((int)_phase);
            _prepTicks = v.Int(_prepTicks);
            _clockTicks = v.Int(_clockTicks);
            _finished = v.Bool(_finished);
            _bestY = v.Float(_bestY);
            _chokesPassed = v.Int(_chokesPassed);
            _grit = v.Int(_grit);
            _stopsThisChoke = v.Int(_stopsThisChoke);
            _armorTicks = v.Int(_armorTicks);
            _stuckTicks = v.Int(_stuckTicks);
            _stallAnchorY = v.Float(_stallAnchorY);
            _stallTicks = v.Int(_stallTicks);
            _maxStallTicks = v.Int(_maxStallTicks);
            _watchdogCount = v.Int(_watchdogCount);
            _hasChallenge = v.Bool(_hasChallenge);
            _challenge = SimState.Visit(ref v, _challenge);
        }

        private void ResetRules()
        {
            _phase = TurnPhase.Prep;
            _prepTicks = _prepTicksMax;
            _clockTicks = 0;
            _finished = false;
            _bestY = _t.RunnerStartY;
            _chokesPassed = 0;
            _grit = 0;
            _stopsThisChoke = 0;
            _armorTicks = 0;
            _stuckTicks = 0;
            _stallAnchorY = _t.RunnerStartY;
            _stallTicks = 0;
            _maxStallTicks = 0;
            _watchdogCount = 0;
            _hasChallenge = false;
            _challenge = default;
            _isPractice = false;
        }

        private void StepRules()
        {
            if (_phase == TurnPhase.Prep)
            {
                _prepTicks--;
                if (_prepTicks <= 0)
                {
                    _phase = TurnPhase.Run;
                    _events.Add(SimEventType.TurnStart, RunnerIndex, -1, 0f, 0f, 0f, 0);
                }

                return;
            }

            if (_isPractice)
            {
                StepPractice();
                return;
            }

            _clockTicks++;
            CatBody r = _cats[RunnerIndex];
            if (r.Y > _bestY) _bestY = r.Y;

            StepChokePass(r);
            StepGrit(r);
            StepWatchdog(r);

            if (r.Y >= _course.Length)
            {
                _finished = true;
                _phase = TurnPhase.Done;
                _events.Add(SimEventType.Finish, RunnerIndex, -1, r.X, r.Y, ClockSeconds, 0);
                return;
            }

            if (_hasChallenge)
            {
                // 후반은 결과가 정해지는 순간 끝난다
                bool lost = _challenge.Finished && _clockTicks >= _challenge.Ticks;
                bool won = !_challenge.Finished && Progress > _challenge.Progress;
                if (lost || won)
                {
                    _phase = TurnPhase.Done;
                    _events.Add(SimEventType.Decided, RunnerIndex, -1, r.X, r.Y, ClockSeconds, 0);
                    return;
                }
            }

            if (_clockTicks >= _limitTicks)
            {
                _phase = TurnPhase.Done;
                _events.Add(SimEventType.TimeUp, RunnerIndex, -1, r.X, r.Y, ClockSeconds, 0);
            }
        }

        private void StepChokePass(CatBody r)
        {
            float clear = _course.ChokeThickness * 0.5f + _t.CatRadius;
            while (_chokesPassed < _course.Chokes.Length && r.Y > _course.Chokes[_chokesPassed].Y + clear)
            {
                _events.Add(SimEventType.ChokePassed, RunnerIndex, _chokesPassed, r.X, r.Y, _stopsThisChoke, 0);
                _chokesPassed++;
                _stopsThisChoke = 0;
                _stuckTicks = 0;
                _grit = 0;
                if (_armorTicks > 0)
                {
                    _armorTicks = 0;
                    _events.Add(SimEventType.ArmorOff, RunnerIndex, -1, r.X, r.Y, 0f, 0);
                }
            }
        }

        private void StepGrit(CatBody r)
        {
            if (_armorTicks > 0)
            {
                _armorTicks--;
                if (_armorTicks == 0)
                {
                    // 털이 가라앉으면 두 칸으로 돌아간다: 한 번 더 막히면 다시 선다
                    _grit = _t.GritAfterArmor;
                    _events.Add(SimEventType.ArmorOff, RunnerIndex, -1, r.X, r.Y, 0f, 0);
                }

                return;
            }

            if (_chokesPassed >= _course.Chokes.Length) return;
            float chokeY = _course.Chokes[_chokesPassed].Y;
            if (r.Y < chokeY - _t.StuckZone)
            {
                _stuckTicks = 0;
                return;
            }

            _stuckTicks++;
            if (_stuckTicks >= _stuckTicksMax)
            {
                GainGrit(SimEvent.FlagStuck);
            }
        }

        // 근성 한 칸. 세 칸이 차면 털이 선다.
        private void GainGrit(int flags)
        {
            if (_isPractice && !_hasPracticeGrit) return;
            CatBody r = _cats[RunnerIndex];
            _stuckTicks = 0;
            _stopsThisChoke++;
            if (_grit < _t.GritMax) _grit++;
            _events.Add(SimEventType.GritGain, RunnerIndex, -1, r.X, r.Y, _grit, flags);
            if (_grit >= _t.GritMax && _armorTicks == 0)
            {
                _armorTicks = _armorTicksMax;
                _events.Add(SimEventType.ArmorOn, RunnerIndex, -1, r.X, r.Y, 0f, 0);
            }
        }

        private bool InAnyGap(int choke, float x)
        {
            for (int g = 0; g < GapCount(choke); g++)
            {
                GapData gap = GetGap(choke, g);
                if (x > gap.Left && x < gap.Right) return true;
            }

            return false;
        }

        // 새 거리가 오래 없으면 집사의 손이 틈에 선 고양이를 들어 옆에 내려놓는다 (허브 §10.3).
        private void StepWatchdog(CatBody r)
        {
            if (r.Y >= _stallAnchorY + _t.ProgressStep)
            {
                _stallAnchorY = r.Y;
                _stallTicks = 0;
                return;
            }

            _stallTicks++;
            if (_stallTicks > _maxStallTicks) _maxStallTicks = _stallTicks;
            if (_stallTicks % _watchdogTicks != 0) return;

            // 손은 깃발 고양이가 다음에 만날 길목의 틈에 선 고양이만 든다. 멀리 날아가 되돌아오는 중이라면 들 고양이가 없다.
            int choke = NextChokeIndex(r.Y);
            if (choke < 0) return;
            float lineY = ChokeY(choke);
            CatBody pick = null;
            float best = float.MaxValue;
            for (int i = 1; i < _catCount; i++)
            {
                CatBody b = _cats[i];
                if (!b.Grounded || b.Y < r.Y - WatchdogAheadSlack) continue;
                float off = b.Y - lineY;
                if (off < -_t.WatchdogZone || off > _t.WatchdogZone || !InAnyGap(choke, b.X)) continue;
                float dx = b.X - r.X;
                float dy = b.Y - r.Y;
                float d2 = dx * dx + dy * dy;
                if (d2 < best)
                {
                    best = d2;
                    pick = b;
                }
            }

            if (pick == null) return;
            float hw = _course.Width * 0.5f - _t.CatRadius;
            float x = pick.X + (pick.X >= 0f ? -_t.WatchdogShift : _t.WatchdogShift);
            pick.X = x < -hw ? -hw : (x > hw ? hw : x);
            if (_hasItems) DropItemsInHand(pick);
            pick.State = CatState.Carried;
            pick.StateTicks = _carryTicks;
            pick.HoldTicks = 0;
            CollideStatic(pick, false);
            _watchdogCount++;
            _events.Add(SimEventType.Watchdog, pick.Index, -1, pick.X, pick.Y, 0f, 0);
        }
    }
}
