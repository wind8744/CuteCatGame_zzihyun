using System.Collections.Generic;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>한 턴에서 센 것. 재는 말의 뜻은 M1 §7 과 같다.</summary>
    public sealed class TurnStats
    {
        private readonly List<float> _engageTimes = new List<float>(64);
        private readonly List<float>[] _actionTimes = new List<float>[World.MaxCats];
        private readonly List<int> _stopsPerChoke = new List<int>(8);
        private readonly int[] _stopsBy = new int[World.MaxCats];
        private bool _downByTap;

        public TurnStats()
        {
            for (int i = 0; i < World.MaxCats; i++)
            {
                _actionTimes[i] = new List<float>(64);
            }
        }

        public TurnRecord Record { get; private set; }
        public float EndSeconds { get; private set; }
        public float MaxStallSeconds { get; private set; }
        public int Watchdogs { get; private set; }
        public int BlockerStops { get; private set; }
        public int BlockerWhiffs { get; private set; }
        public int Clashes { get; private set; }
        public int ArmorBounces { get; private set; }
        public int OwnGoals { get; private set; }
        public int RunnerHits { get; private set; }
        public int RunnerWhiffs { get; private set; }
        public int Bowls { get; private set; }
        public int GritGains { get; private set; }
        public int ChargedHits { get; private set; }
        public int BoxCollapses { get; private set; }

        /// <summary>달리는 동안의 틱 수와, 그 가운데 깃발 고양이가 조작할 수 없던 틱 수 (날아감, 구름, 일어남, 떨어짐, 들림, 놀람, 어질함).</summary>
        public int RunTicks { get; private set; }
        public int RunnerDownTicks { get; private set; }

        /// <summary>그 가운데 예고 없는 밀치기(탭)에 맞아서 못 움직인 틱 수. 모아 치기는 예고가 보이므로 세지 않는다.</summary>
        public int RunnerTapDownTicks { get; private set; }

        /// <summary>깃발 고양이가 밀치기에 맞은 횟수와, 그 가운데 예고가 보이는 모아 치기의 것.</summary>
        public int HitsOnRunner { get; private set; }
        public int ChargedHitsOnRunner { get; private set; }

        /// <summary>한 틱에 생긴 사건 수의 최대 (버퍼가 넘치는지 본다).</summary>
        public int MaxEventsInTick { get; private set; }

        /// <summary>소품을 쓴 횟수.</summary>
        public int ItemUses { get; private set; }

        /// <summary>소품이 깃발 고양이를 멈춘 횟수 (제 것은 빼고).</summary>
        public int ItemStops { get; private set; }

        /// <summary>깃발 고양이의 소품이 막는 고양이를 맞히거나 놀래킨 횟수.</summary>
        public int RunnerItemHits { get; private set; }

        /// <summary>제 소품에 당한 횟수 (누구든).</summary>
        public int OwnItemHits { get; private set; }

        /// <summary>털실을 되돌려 보낸 횟수와, 상자·청소기의 정면에 튕긴 밀치기의 횟수.</summary>
        public int YarnReturns { get; private set; }
        public int ItemBlocks { get; private set; }

        /// <summary>장치에 밀린 횟수 (누구든)와 그 가운데 깃발 고양이의 것.</summary>
        public int HazardBumps { get; private set; }
        public int RunnerHazardBumps { get; private set; }
        public int Falls { get; private set; }
        public int RunnerFalls { get; private set; }

        /// <summary>바람에 밀리거나 젖은 바닥에서 구른 고양이가 있었는가.</summary>
        public bool FloorTouched { get; private set; }

        /// <summary>장치가 한 번이라도 끼어든 턴인가.</summary>
        public bool HazardTouched => FloorTouched || HazardBumps > 0 || Falls > 0;
        public IReadOnlyList<float> EngageTimes => _engageTimes;
        public IReadOnlyList<int> StopsPerChoke => _stopsPerChoke;

        public IReadOnlyList<float> ActionTimes(int cat)
        {
            return _actionTimes[cat];
        }

        /// <summary>그 막는 고양이가 깃발 고양이를 멈춘 횟수 (밀쳐 맞힘, 맞부딪침, 볼링).</summary>
        public int StopsBy(int cat)
        {
            return _stopsBy[cat];
        }

        public void Clear()
        {
            _engageTimes.Clear();
            _stopsPerChoke.Clear();
            for (int i = 0; i < World.MaxCats; i++)
            {
                _actionTimes[i].Clear();
                _stopsBy[i] = 0;
            }

            Record = default;
            EndSeconds = 0f;
            MaxStallSeconds = 0f;
            Watchdogs = 0;
            BlockerStops = 0;
            BlockerWhiffs = 0;
            Clashes = 0;
            ArmorBounces = 0;
            OwnGoals = 0;
            RunnerHits = 0;
            RunnerWhiffs = 0;
            Bowls = 0;
            GritGains = 0;
            ChargedHits = 0;
            BoxCollapses = 0;
            RunTicks = 0;
            RunnerDownTicks = 0;
            RunnerTapDownTicks = 0;
            _downByTap = false;
            HitsOnRunner = 0;
            ChargedHitsOnRunner = 0;
            MaxEventsInTick = 0;
            ItemUses = 0;
            ItemStops = 0;
            RunnerItemHits = 0;
            OwnItemHits = 0;
            YarnReturns = 0;
            ItemBlocks = 0;
            HazardBumps = 0;
            RunnerHazardBumps = 0;
            Falls = 0;
            RunnerFalls = 0;
            FloorTouched = false;
        }

        /// <summary>틱 하나가 끝난 뒤 그 틱의 사건을 센다.</summary>
        public void Observe(World world)
        {
            float t = world.ClockSeconds;
            SimEventBuffer events = world.Events;
            if (events.Count > MaxEventsInTick) MaxEventsInTick = events.Count;
            for (int i = 0; i < events.Count; i++)
            {
                // 깃발 고양이를 마지막으로 넘어뜨린 것이 탭인가
                SimEvent e = events[i];
                if (e.Target != World.RunnerIndex) continue;
                if (e.Type == SimEventType.Hit) _downByTap = (e.Flags & SimEvent.FlagCharged) == 0;
                else if (e.Type == SimEventType.Bowl || e.Type == SimEventType.YarnHit || e.Type == SimEventType.HazardBump
                    || e.Type == SimEventType.CucumberScare || e.Type == SimEventType.VacuumBump || e.Type == SimEventType.SpringBump) _downByTap = false;
            }

            if (world.Phase == TurnPhase.Run)
            {
                RunTicks++;
                if (IsDown(world.Runner.State))
                {
                    RunnerDownTicks++;
                    if (_downByTap) RunnerTapDownTicks++;
                }
                else
                {
                    _downByTap = false;
                }
            }

            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                switch (e.Type)
                {
                    case SimEventType.ShoveStart:
                        _actionTimes[e.Actor].Add(t);
                        break;
                    case SimEventType.Hit:
                        _engageTimes.Add(t);
                        _actionTimes[e.Target].Add(t);
                        if ((e.Flags & SimEvent.FlagCharged) != 0) ChargedHits++;
                        if (e.Target == World.RunnerIndex)
                        {
                            HitsOnRunner++;
                            if ((e.Flags & SimEvent.FlagCharged) != 0) ChargedHitsOnRunner++;
                            if ((e.Flags & SimEvent.FlagOwnGoal) != 0)
                            {
                                OwnGoals++;
                            }
                            else
                            {
                                BlockerStops++;
                                _stopsBy[e.Actor]++;
                            }
                        }
                        else
                        {
                            RunnerHits++;
                        }

                        break;
                    case SimEventType.Whiff:
                        if (e.Actor == World.RunnerIndex) RunnerWhiffs++;
                        else BlockerWhiffs++;
                        break;
                    case SimEventType.Clash:
                        _engageTimes.Add(t);
                        _actionTimes[e.Actor].Add(t);
                        _actionTimes[e.Target].Add(t);
                        Clashes++;
                        _stopsBy[e.Actor == World.RunnerIndex ? e.Target : e.Actor]++;
                        break;
                    case SimEventType.Bowl:
                        _engageTimes.Add(t);
                        _actionTimes[e.Target].Add(t);
                        Bowls++;
                        if (e.Target == World.RunnerIndex && e.Actor != World.RunnerIndex) _stopsBy[e.Actor]++;
                        break;
                    case SimEventType.ArmorBounce:
                        _actionTimes[e.Actor].Add(t);
                        ArmorBounces++;
                        break;
                    case SimEventType.GritGain:
                        GritGains++;
                        break;
                    case SimEventType.ChokePassed:
                        _stopsPerChoke.Add((int)e.Value);
                        break;
                    case SimEventType.BoxCollapse:
                        BoxCollapses++;
                        break;
                    case SimEventType.ItemUsed:
                        ItemUses++;
                        break;
                    case SimEventType.YarnReturned:
                        YarnReturns++;
                        break;
                    case SimEventType.ItemBlocked:
                        // 밀치기가 상대에게 닿았고, 친 쪽이 날아간다
                        _engageTimes.Add(t);
                        _actionTimes[e.Actor].Add(t);
                        ItemBlocks++;
                        break;
                    case SimEventType.YarnHit:
                    case SimEventType.SpringBump:
                    case SimEventType.VacuumBump:
                        _actionTimes[e.Target].Add(t);
                        CountItemStop(e, e.Target == World.RunnerIndex);
                        break;
                    case SimEventType.CucumberScare:
                        CountItemStop(e, e.Target == World.RunnerIndex);
                        break;
                    case SimEventType.SpringLaunch:
                        FieldItemStop(world, e);
                        break;
                    case SimEventType.HazardBump:
                        _actionTimes[e.Target].Add(t);
                        HazardBumps++;
                        if (e.Target == World.RunnerIndex) RunnerHazardBumps++;
                        break;
                    case SimEventType.Fall:
                        Falls++;
                        if (e.Actor == World.RunnerIndex) RunnerFalls++;
                        break;
                }
            }

            if (world.HasHazards && !FloorTouched) FloorTouched = TouchesFloor(world);
        }

        private static bool IsDown(CatState state)
        {
            return state == CatState.Air || state == CatState.Roll || state == CatState.GetUp || state == CatState.Fall
                || state == CatState.Carried || state == CatState.Startle || state == CatState.Dizzy;
        }

        private static bool TouchesFloor(World world)
        {
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody c = world.GetCat(i);
                if (c.State == CatState.Roll && world.IsWet(c.X, c.Y)) return true;
                if (!c.IsRunner && !c.Tumbling) continue; // 바람 속에 서서 지키는 고양이는 세지 않는다
                for (int w = 0; w < world.WindCount; w++)
                {
                    WindData wind = world.Course.Winds[w];
                    if (c.Y > wind.Y0 && c.Y < wind.Y1 && world.GetWind(w, out _) == HazardPhase.Active) return true;
                }
            }

            return false;
        }

        private void CountItemStop(SimEvent e, bool runnerHit)
        {
            if ((e.Flags & SimEvent.FlagOwnItem) != 0)
            {
                OwnItemHits++;
                return;
            }

            if (!runnerHit && e.Actor == World.RunnerIndex) RunnerItemHits++;
            if (!runnerHit || e.Actor == World.RunnerIndex) return;
            ItemStops++;
            if (e.Actor >= 0) _stopsBy[e.Actor]++; // 변형 규칙이 놓은 오이는 임자가 없다
        }

        // 발판은 앞으로 보내면 도움이고 뒤로 보내야 멈춤이다
        private void FieldItemStop(World world, SimEvent e)
        {
            if (e.Target != World.RunnerIndex || world.Runner.Vy >= 0f) return;
            CountItemStop(e, true);
        }

        public void Finish(World world)
        {
            Record = world.Record;
            EndSeconds = world.ClockSeconds;
            MaxStallSeconds = world.MaxStallSeconds;
            Watchdogs = world.WatchdogCount;
        }
    }
}
