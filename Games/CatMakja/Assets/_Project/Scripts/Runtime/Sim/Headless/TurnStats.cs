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
        }

        /// <summary>틱 하나가 끝난 뒤 그 틱의 사건을 센다.</summary>
        public void Observe(World world)
        {
            float t = world.ClockSeconds;
            SimEventBuffer events = world.Events;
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
                }
            }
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
