using System;
using System.Collections.Generic;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 한 턴의 고정 스텝(60 Hz) 세계: 깃발 고양이 하나와 막는 고양이들, 골목의 벽과 장치, 근성과 시계 (허브 §7.1).
    /// 같은 씨앗과 입력이면 같은 결과가 나오고, Step 은 할당하지 않는다.
    /// </summary>
    public sealed partial class World : ISimState
    {
        public const int MaxCats = 4;
        public const int MaxBlockers = MaxCats - 1;
        public const int RunnerIndex = 0;
        public const int HistoryLength = 64;

        private const float Dt = SimTuning.Dt;
        private const float Tiny = 1e-5f;

        private readonly SimTuning _t;
        private readonly CourseData _course;
        private readonly CatBody[] _cats = new CatBody[MaxCats];
        private readonly SimEventBuffer _events = new SimEventBuffer();
        private readonly CatSnapshot[] _history = new CatSnapshot[MaxCats * HistoryLength];
        private readonly Segment[] _segments;
        private readonly BoxState[] _boxes;
        private readonly GapData[][] _gaps;
        private readonly int[] _gapCounts;
        private readonly int[] _baseGapCounts;

        // 초로 적힌 수치를 틱으로 바꿔 둔 것 (플랫폼마다 반올림이 갈리지 않게 정수로 센다)
        private readonly int _windupTicks;
        private readonly int _lungeTicks;
        private readonly int _recoverTicks;
        private readonly int _recoverHitTicks;
        private readonly int _cooldownTicks;
        private readonly int _chargeMinTicks;
        private readonly int _chargeMaxTicks;
        private readonly int _chargeLungeTicks;
        private readonly int _chargeRecoverTicks;
        private readonly int _chargeRecoverHitTicks;
        private readonly int _chargeCooldownTicks;
        private readonly int _getUpTicks;
        private readonly int _immuneTicks;
        private readonly int _armorTicksMax;
        private readonly int _stuckTicksMax;
        private readonly int _limitTicks;
        private readonly int _prepTicksMax;
        private readonly int _watchdogTicks;
        private readonly int _carryTicks;
        private readonly int _boxGapTicks;
        private readonly float _aimAssistCos;

        private int _catCount;
        private int _tick;
        private int _historyCount;
        private int _historyHead;

        public World(SimTuning tuning, CourseData course, ItemTuning items, HazardTuning hazards)
        {
            _h = hazards ?? throw new ArgumentNullException(nameof(hazards));
            _it = items ?? throw new ArgumentNullException(nameof(items));
            _t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _course = course ?? throw new ArgumentNullException(nameof(course));
            for (int i = 0; i < MaxCats; i++)
            {
                _cats[i] = new CatBody(i);
            }

            _windupTicks = SimTuning.Ticks(tuning.ShoveWindup);
            _lungeTicks = SimTuning.Ticks(tuning.ShoveLungeTime);
            _recoverTicks = SimTuning.Ticks(tuning.ShoveRecover);
            _recoverHitTicks = SimTuning.Ticks(tuning.ShoveRecoverOnHit);
            _cooldownTicks = SimTuning.Ticks(tuning.ShoveCooldown);
            _chargeMinTicks = SimTuning.Ticks(tuning.ChargeMinHold);
            _chargeMaxTicks = SimTuning.Ticks(tuning.ChargeMaxHold);
            _chargeLungeTicks = SimTuning.Ticks(tuning.ChargeLungeTime);
            _chargeRecoverTicks = SimTuning.Ticks(tuning.ChargeRecover);
            _chargeRecoverHitTicks = SimTuning.Ticks(tuning.ChargeRecoverOnHit);
            _chargeCooldownTicks = SimTuning.Ticks(tuning.ChargeCooldown);
            _getUpTicks = SimTuning.Ticks(tuning.GetUpTime);
            _immuneTicks = SimTuning.Ticks(tuning.GetUpImmunity);
            _armorTicksMax = SimTuning.Ticks(tuning.ArmorSeconds);
            _stuckTicksMax = SimTuning.Ticks(tuning.StuckSeconds);
            _limitTicks = SimTuning.Ticks(tuning.TimeLimit);
            _prepTicksMax = SimTuning.Ticks(tuning.PrepSeconds);
            _watchdogTicks = SimTuning.Ticks(tuning.WatchdogSeconds);
            _carryTicks = SimTuning.Ticks(tuning.WatchdogCarrySeconds);
            _boxGapTicks = SimTuning.Ticks(tuning.BoxHitGap);
            _aimAssistCos = DetMath.Cos(tuning.AimAssistDegrees * (MathF.PI / 180f));

            InitItems(items);
            BuildWalls(course, out _segments, out _boxes, out _gaps, out _baseGapCounts);
            _gapCounts = new int[_baseGapCounts.Length];

            _movers = BuildMovers(course, out _firstGiant);
            _hasVoid = course.OpenChokes || course.Edges.Length > 0;
            _hasHazards = _hasVoid || _firstGiant > 0 || course.Winds.Length > 0 || course.Wet.Length > 0;
            _windPeriodTicks = SimTuning.Ticks(hazards.WindPeriodSeconds);
            _windWarnTicks = SimTuning.Ticks(hazards.WindWarnSeconds);
            _windBlowTicks = SimTuning.Ticks(hazards.WindBlowSeconds);
            _bootPeriodTicks = SimTuning.Ticks(hazards.BootPeriodSeconds);
            _bootWarnTicks = SimTuning.Ticks(hazards.BootWarnSeconds);
            _patrolTurnTicks = SimTuning.Ticks(hazards.PatrolTurnSeconds);
            _fallDropTicks = SimTuning.Ticks(hazards.FallDropSeconds);
            _fallRunnerTicks = SimTuning.Ticks(hazards.FallRunnerSeconds);
            _fallBlockerTicks = SimTuning.Ticks(hazards.FallBlockerSeconds);
        }

        public SimTuning Tuning => _t;
        public CourseData Course => _course;
        public SimEventBuffer Events => _events;
        public int Tick => _tick;
        public int CatCount => _catCount;
        public CatBody Runner => _cats[RunnerIndex];
        public int ChokeCount => _course.Chokes.Length;
        public int SegmentCount => _segments.Length;
        public int BoxCount => _boxes.Length;

        public CatBody GetCat(int index)
        {
            return _cats[index];
        }

        public float ChokeY(int choke)
        {
            return _course.Chokes[choke].Y;
        }

        /// <summary>그 길목에 지금 열려 있는 틈의 수 (무너진 상자 더미 포함).</summary>
        public int GapCount(int choke)
        {
            return _gapCounts[choke];
        }

        public GapData GetGap(int choke, int gap)
        {
            return _gaps[choke][gap];
        }

        /// <summary>y 보다 위에 벽의 윗변이 있는 첫 길목. 없으면 −1.</summary>
        public int NextChokeIndex(float y)
        {
            float half = _course.ChokeThickness * 0.5f;
            ChokeData[] chokes = _course.Chokes;
            for (int i = 0; i < chokes.Length; i++)
            {
                if (chokes[i].Y + half > y) return i;
            }

            return -1;
        }

        /// <summary>벽 조각 하나 (뷰가 그린다). 무너진 상자 더미는 active 가 거짓이다.</summary>
        public void GetSegment(int index, out float x0, out float x1, out float y0, out float y1, out int box, out bool active)
        {
            Segment s = _segments[index];
            x0 = s.X0;
            x1 = s.X1;
            y0 = s.Y0;
            y1 = s.Y1;
            box = s.Box;
            active = s.Active;
        }

        /// <summary>상자 더미가 맞은 횟수 (0 멀쩡, 1 기욺, 그 뒤 무너짐).</summary>
        public int BoxHits(int box)
        {
            return _boxes[box].Hits;
        }

        public int BoxChoke(int box)
        {
            return _boxes[box].Choke;
        }

        public GapData BoxSpan(int box)
        {
            return _boxes[box].Span;
        }

        public bool BoxCollapsed(int box)
        {
            return _boxes[box].Hits >= _t.BoxHitsToCollapse;
        }

        /// <summary>delayTicks 만큼 전의 고양이 모습. 기록이 모자라면 가장 오래된 것.</summary>
        public CatSnapshot Observe(int cat, int delayTicks)
        {
            if (_historyCount == 0) return Snapshot(_cats[cat]);
            int back = delayTicks < _historyCount - 1 ? delayTicks : _historyCount - 1;
            if (back < 0) back = 0;
            int slot = (_historyHead - 1 - back + HistoryLength * 2) % HistoryLength;
            return _history[cat * HistoryLength + slot];
        }

        /// <summary>
        /// 지금 밀치기 단추를 누르면 그 고양이가 시동을 거는가. 읽기만 한다: 온라인의 화면이 누른 프레임에 시동을 미리 보일지 묻는다
        /// (Step 과 StepCat 의 조건과 한 벌이다. 준비 시간의 깃발 고양이는 입력이 듣지 않는다).
        /// </summary>
        public bool CanStartShove(int cat)
        {
            CatBody c = _cats[cat];
            if (_phase == TurnPhase.Done || (_phase == TurnPhase.Prep && cat == RunnerIndex)) return false;
            // StepCat 은 쿨다운을 한 틱 줄인 뒤에 본다: 한 틱 남은 것은 이번 틱에 선다
            return c.State == CatState.Free && !c.ShoveConsumed && c.CooldownTicks <= 1;
        }

        /// <summary>새 턴을 차린다. 0번이 깃발 고양이, 그 뒤가 막는 고양이들이다.</summary>
        public void Begin(CatSpec runner, CatSpec[] blockers, int blockerCount, int runnerTeam)
        {
            if (blockerCount < 0 || blockerCount > MaxBlockers) throw new ArgumentOutOfRangeException(nameof(blockerCount));
            _catCount = 1 + blockerCount;
            _tick = 0;
            _historyCount = 0;
            _historyHead = 0;
            _events.Clear();
            ResetWalls();
            ResetRules();
            ResetItems();
            ResetHazards();

            ResetCat(_cats[RunnerIndex], runner, runnerTeam, true, 0f, _t.RunnerStartY, 1f);
            for (int i = 0; i < blockerCount; i++)
            {
                float x = blockerCount == 1 ? 0f : (i - (blockerCount - 1) * 0.5f) * 2f * _t.BlockerStartSpread / (blockerCount - 1) ;
                ResetCat(_cats[1 + i], blockers[i], 1 - runnerTeam, false, x, _t.BlockerStartY, -1f);
            }
        }

        /// <summary>한 틱 나아간다. inputs 는 고양이 번호 순서다.</summary>
        public void Step(SimInput[] inputs)
        {
            // 끝난 턴은 더 나아가지 않는다. 마지막 틱의 사건이 버퍼에 남아 다시 읽히지 않게 비운다.
            _events.Clear();
            if (_phase == TurnPhase.Done) return;
            bool prep = _phase == TurnPhase.Prep;
            for (int i = 0; i < _catCount; i++)
            {
                SimInput input = inputs[i];
                if (prep && i == RunnerIndex)
                {
                    input = default;
                }

                StepCat(_cats[i], ref input);
            }

            if (_hasItems) StepItems();
            if (HasHazards) StepHazards();
            if (_mutator != null) StepMutator();
            Separate();
            PushHistory();
            _tick++;
            StepRules();
        }

        /// <summary>
        /// 상태 한 벌의 세계 몫 (M2 §3.1): 고양이, 반응 지연이 보는 기록, 벽과 상자 더미, 규칙, 소품, 장치, 연습.
        /// 생성자가 코스와 수치에서 정한 것은 지나지 않는다. 사건은 상태가 아니다 (Step 이 비운다).
        /// </summary>
        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            v.Check((uint)_segments.Length);
            v.Check((uint)_boxes.Length);
            v.Check((uint)_movers.Length);
            _catCount = v.Int(_catCount);
            _tick = v.Int(_tick);
            for (int i = 0; i < _catCount; i++)
            {
                _cats[i].Visit(ref v);
            }

            VisitHistory(ref v);
            VisitWalls(ref v);
            VisitRules(ref v);
            VisitItems(ref v);
            VisitHazards(ref v);
            VisitPractice(ref v);
        }

        /// <summary>결정성 검사용: 지금 상태의 일부 (몸, 시계, 근성, 소품, 장치의 자리) 를 한 수로 줄인다. 모든 상태는 SimState.Hash 다.</summary>
        public uint StateHash()
        {
            uint h = 2166136261u;
            h = Fold(h, (uint)_tick);
            h = Fold(h, (uint)_clockTicks);
            h = Fold(h, (uint)_grit);
            h = Fold(h, (uint)_armorTicks);
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(c.X));
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(c.Y));
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(c.Vx));
                h = Fold(h, (uint)BitConverter.SingleToInt32Bits(c.Vy));
                h = Fold(h, (uint)c.State);
                h = Fold(h, (uint)c.StateTicks);
            }

            if (_hasItems) h = FoldItems(h);
            return HasHazards ? FoldHazards(h) : h;
        }

        private static uint Fold(uint hash, uint value)
        {
            return (hash ^ value) * 16777619u;
        }

        private static void ResetCat(CatBody c, CatSpec spec, int team, bool runner, float x, float y, float faceY)
        {
            c.Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            c.Team = team;
            c.IsRunner = runner;
            c.X = x;
            c.Y = y;
            c.PrevX = x;
            c.PrevY = y;
            c.Vx = 0f;
            c.Vy = 0f;
            c.State = CatState.Free;
            c.StateTicks = 0;
            c.CooldownTicks = 0;
            c.ImmuneTicks = 0;
            c.HoldTicks = 0;
            c.FaceX = 0f;
            c.FaceY = faceY;
            c.LungeX = 0f;
            c.LungeY = faceY;
            c.LungePower = 1f;
            c.LungeCharged = false;
            c.HitDone = false;
            c.Chasing = false;
            c.ShoveConsumed = false;
            c.LaunchedBy = -1;
            c.Item = ItemKind.None;
            c.ItemUses = 0;
            c.ItemUsesFull = 0;
            c.ItemCooldownTicks = 0;
            c.ItemConsumed = false;
            c.ItemAskTicks = 0;
            c.BoxTicks = 0;
            c.BoxHits = 0;
        }

        private static CatSnapshot Snapshot(CatBody c)
        {
            return new CatSnapshot
            {
                X = c.X,
                Y = c.Y,
                Vx = (c.X - c.PrevX) / Dt,
                Vy = (c.Y - c.PrevY) / Dt,
                State = c.State,
                HoldTime = c.HoldTime,
                Cooldown = c.Cooldown,
                Immune = c.Immune,
                FaceX = c.FaceX,
                FaceY = c.FaceY,
                Boxed = c.Boxed,
            };
        }

        // 반응 지연이 볼 수 있는 것만 지난다: 있는 고양이의, 쌓인 만큼 (오래된 것부터). 나머지 칸은 읽히지 않는다.
        private void VisitHistory<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _historyCount = v.Int(_historyCount);
            _historyHead = v.Int(_historyHead);
            for (int i = 0; i < _catCount; i++)
            {
                int row = i * HistoryLength;
                for (int k = 0; k < _historyCount; k++)
                {
                    ref CatSnapshot s = ref _history[row + (_historyHead - _historyCount + k + HistoryLength) % HistoryLength];
                    s.X = v.Float(s.X);
                    s.Y = v.Float(s.Y);
                    s.Vx = v.Float(s.Vx);
                    s.Vy = v.Float(s.Vy);
                    s.State = (CatState)v.Int((int)s.State);
                    s.HoldTime = v.Float(s.HoldTime);
                    s.Cooldown = v.Float(s.Cooldown);
                    s.Immune = v.Float(s.Immune);
                    s.FaceX = v.Float(s.FaceX);
                    s.FaceY = v.Float(s.FaceY);
                    s.Boxed = v.Bool(s.Boxed);
                }
            }
        }

        // 서 있는 벽, 상자 더미가 맞은 횟수, 길목마다 열린 틈. 무너진 더미는 무너진 차례로 틈 끝에 붙으므로 틈 자체도 지난다.
        private void VisitWalls<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                _segments[i].Active = v.Bool(_segments[i].Active);
            }

            for (int i = 0; i < _boxes.Length; i++)
            {
                _boxes[i].Hits = v.Int(_boxes[i].Hits);
                _boxes[i].LastHitTick = v.Int(_boxes[i].LastHitTick);
            }

            for (int c = 0; c < _gapCounts.Length; c++)
            {
                _gapCounts[c] = v.Int(_gapCounts[c]);
                GapData[] gaps = _gaps[c];
                for (int g = 0; g < gaps.Length; g++)
                {
                    gaps[g] = SimState.Visit(ref v, gaps[g]);
                }
            }
        }

        private void PushHistory()
        {
            for (int i = 0; i < _catCount; i++)
            {
                CatBody c = _cats[i];
                _history[i * HistoryLength + _historyHead] = Snapshot(c);
                c.PrevX = c.X;
                c.PrevY = c.Y;
            }

            _historyHead = (_historyHead + 1) % HistoryLength;
            if (_historyCount < HistoryLength) _historyCount++;
        }

        private static void BuildWalls(CourseData course, out Segment[] segments, out BoxState[] boxes, out GapData[][] gaps, out int[] baseGapCounts)
        {
            var segs = new List<Segment>();
            var boxList = new List<BoxState>();
            float hw = course.Width * 0.5f;
            float half = course.ChokeThickness * 0.5f;
            int chokeCount = course.Chokes.Length;
            gaps = new GapData[chokeCount][];
            baseGapCounts = new int[chokeCount];
            var cuts = new List<float>();
            for (int ci = 0; ci < chokeCount; ci++)
            {
                ChokeData choke = course.Chokes[ci];
                GapData[] open = choke.Gaps ?? Array.Empty<GapData>();
                GapData[] stacks = choke.Boxes ?? Array.Empty<GapData>();
                gaps[ci] = new GapData[open.Length + stacks.Length];
                Array.Copy(open, gaps[ci], open.Length);
                baseGapCounts[ci] = open.Length;

                // 벽을 틈과 상자 더미의 경계에서 자른다
                cuts.Clear();
                cuts.Add(-hw);
                cuts.Add(hw);
                foreach (GapData g in open)
                {
                    cuts.Add(g.Left);
                    cuts.Add(g.Right);
                }

                foreach (GapData b in stacks)
                {
                    cuts.Add(b.Left);
                    cuts.Add(b.Right);
                }

                cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k++)
                {
                    float x0 = cuts[k];
                    float x1 = cuts[k + 1];
                    if (x1 - x0 < 0.05f) continue;
                    float mid = (x0 + x1) * 0.5f;
                    if (Inside(open, mid) >= 0) continue;
                    int stack = Inside(stacks, mid);
                    int boxIndex = -1;
                    if (stack >= 0)
                    {
                        boxIndex = boxList.Count;
                        boxList.Add(new BoxState { Choke = ci, Span = new GapData(mid, x1 - x0), Segment = segs.Count });
                    }

                    segs.Add(new Segment { X0 = x0, X1 = x1, Y0 = choke.Y - half, Y1 = choke.Y + half, Box = boxIndex, Active = true });
                }
            }

            segments = segs.ToArray();
            boxes = boxList.ToArray();
        }

        private static int Inside(GapData[] spans, float x)
        {
            for (int i = 0; i < spans.Length; i++)
            {
                if (x > spans[i].Left && x < spans[i].Right) return i;
            }

            return -1;
        }

        private void ResetWalls()
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                _segments[i].Active = true;
            }

            for (int i = 0; i < _boxes.Length; i++)
            {
                _boxes[i].Hits = 0;
                _boxes[i].LastHitTick = -_boxGapTicks;
            }

            Array.Copy(_baseGapCounts, _gapCounts, _gapCounts.Length);
        }

        private struct Segment
        {
            public float X0;
            public float X1;
            public float Y0;
            public float Y1;
            public int Box;
            public bool Active;
        }

        private struct BoxState
        {
            public int Choke;
            public GapData Span;
            public int Segment;
            public int Hits;
            public int LastHitTick;
        }
    }
}
