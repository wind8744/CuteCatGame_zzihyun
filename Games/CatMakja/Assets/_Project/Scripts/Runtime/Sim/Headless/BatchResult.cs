using System.Collections.Generic;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>여러 턴을 모은 통계 (허브 §14.4 의 지표).</summary>
    public sealed class BatchResult
    {
        private const float StallThreshold = 8f;

        private readonly List<float> _finishTimes = new List<float>();
        private readonly List<float> _allTimes = new List<float>();
        private readonly List<float> _engageGaps = new List<float>();
        private readonly List<float>[] _actionGaps = new List<float>[World.MaxCats];
        private readonly int[] _stopsBy = new int[World.MaxCats];
        private readonly int[] _turnsWithStop = new int[World.MaxCats];
        private int _stalled;
        private int _watchdogTurns;
        private int _chokesPassed;
        private int _chokeStops;
        private int _blockerStops;
        private int _blockerWhiffs;
        private int _clashes;
        private int _ownGoals;
        private int _bowls;
        private int _runnerHits;
        private int _chargedHits;
        private int _boxCollapses;
        private int _armorBounces;
        private int _itemUses;
        private int _itemStops;
        private int _runnerItemHits;
        private int _ownItemHits;
        private int _yarnReturns;
        private int _itemBlocks;
        private int _hazardTurns;
        private int _hazardBumps;
        private int _runnerHazardBumps;
        private int _falls;
        private int _runnerFalls;
        private int _runTicks;
        private int _runnerDownTicks;
        private int _runnerTapDownTicks;
        private int _hitsOnRunner;
        private int _chargedHitsOnRunner;

        public BatchResult()
        {
            for (int i = 0; i < World.MaxCats; i++)
            {
                _actionGaps[i] = new List<float>();
            }
        }

        public int Turns { get; private set; }
        public float MaxStall { get; private set; }
        public float FinishRate => Turns == 0 ? 0f : (float)_finishTimes.Count / Turns;
        public float MedianFinish => Percentile(_finishTimes, 0.5f);
        public float P10Finish => Percentile(_finishTimes, 0.1f);
        public float P90Finish => Percentile(_finishTimes, 0.9f);

        /// <summary>미완주를 제한 시간으로 친 가운데값 (막는 쪽의 기록).</summary>
        public float MedianAll => Percentile(_allTimes, 0.5f);
        public float StopsPerChoke => _chokesPassed == 0 ? 0f : (float)_chokeStops / _chokesPassed;
        public float StallRate => Rate(_stalled);
        public float WatchdogRate => Rate(_watchdogTurns);
        public float EngageGapMedian => Percentile(_engageGaps, 0.5f);
        public float EngageGapP90 => Percentile(_engageGaps, 0.9f);
        public float StopsPerTurn => Rate(_blockerStops);
        public float WhiffsPerTurn => Rate(_blockerWhiffs);
        public float ClashesPerTurn => Rate(_clashes);
        public float OwnGoalsPerTurn => Rate(_ownGoals);
        public float BowlsPerTurn => Rate(_bowls);
        public float RunnerHitsPerTurn => Rate(_runnerHits);
        public float ChargedHitsPerTurn => Rate(_chargedHits);
        public float BoxCollapsesPerTurn => Rate(_boxCollapses);
        public float ArmorBouncesPerTurn => Rate(_armorBounces);
        public float ItemUsesPerTurn => Rate(_itemUses);
        public float ItemStopsPerTurn => Rate(_itemStops);
        public float RunnerItemHitsPerTurn => Rate(_runnerItemHits);
        public float OwnItemHitsPerTurn => Rate(_ownItemHits);
        public float YarnReturnsPerTurn => Rate(_yarnReturns);
        public float ItemBlocksPerTurn => Rate(_itemBlocks);

        /// <summary>장치가 한 번이라도 끼어든 턴의 몫.</summary>
        public float HazardRate => Rate(_hazardTurns);
        public float HazardBumpsPerTurn => Rate(_hazardBumps);
        public float RunnerHazardBumpsPerTurn => Rate(_runnerHazardBumps);
        public float FallsPerTurn => Rate(_falls);
        public float RunnerFallsPerTurn => Rate(_runnerFalls);

        /// <summary>달리는 시간 가운데 깃발 고양이가 조작할 수 없던 몫 (0..1).</summary>
        public float RunnerDownShare => _runTicks == 0 ? 0f : (float)_runnerDownTicks / _runTicks;

        /// <summary>달리는 시간 가운데 예고 없는 밀치기에 맞아 조작할 수 없던 몫 (0..1).</summary>
        public float RunnerTapDownShare => _runTicks == 0 ? 0f : (float)_runnerTapDownTicks / _runTicks;
        public float HitsOnRunnerPerTurn => Rate(_hitsOnRunner);
        public float ChargedHitsOnRunnerPerTurn => Rate(_chargedHitsOnRunner);

        /// <summary>한 틱에 생긴 사건 수의 최대.</summary>
        public int MaxEventsInTick { get; private set; }

        /// <summary>막는 쪽 밀치기 성공률 = 깨끗한 멈춤 ÷ (멈춤 + 헛손질 + 맞부딪침).</summary>
        public float SuccessRate
        {
            get
            {
                int total = _blockerStops + _blockerWhiffs + _clashes;
                return total == 0 ? 0f : (float)_blockerStops / total;
            }
        }

        public float ActionGapMedian(int cat)
        {
            return Percentile(_actionGaps[cat], 0.5f);
        }

        public float ActionGapP90(int cat)
        {
            return Percentile(_actionGaps[cat], 0.9f);
        }

        /// <summary>팀의 멈춤 가운데 그 고양이의 몫.</summary>
        public float StopShare(int cat)
        {
            int total = 0;
            for (int i = 1; i < World.MaxCats; i++)
            {
                total += _stopsBy[i];
            }

            return total == 0 ? 0f : (float)_stopsBy[cat] / total;
        }

        public float StopsPerTurnBy(int cat)
        {
            return Rate(_stopsBy[cat]);
        }

        /// <summary>그 고양이가 한 번이라도 멈춘 턴의 몫.</summary>
        public float TurnsWithStopBy(int cat)
        {
            return Rate(_turnsWithStop[cat]);
        }

        public void Add(TurnStats s, float limitSeconds)
        {
            Turns++;
            if (s.Record.Finished) _finishTimes.Add(s.Record.Seconds);
            _allTimes.Add(s.Record.Finished ? s.Record.Seconds : limitSeconds);
            if (s.MaxStallSeconds >= StallThreshold) _stalled++;
            if (s.MaxStallSeconds > MaxStall) MaxStall = s.MaxStallSeconds;
            if (s.Watchdogs > 0) _watchdogTurns++;
            foreach (int stops in s.StopsPerChoke)
            {
                _chokesPassed++;
                _chokeStops += stops;
            }

            AddGaps(_engageGaps, s.EngageTimes, s.EndSeconds);
            for (int i = 0; i < World.MaxCats; i++)
            {
                AddGaps(_actionGaps[i], s.ActionTimes(i), s.EndSeconds);
                _stopsBy[i] += s.StopsBy(i);
                if (s.StopsBy(i) > 0) _turnsWithStop[i]++;
            }

            _blockerStops += s.BlockerStops;
            _blockerWhiffs += s.BlockerWhiffs;
            _clashes += s.Clashes;
            _ownGoals += s.OwnGoals;
            _bowls += s.Bowls;
            _runnerHits += s.RunnerHits;
            _chargedHits += s.ChargedHits;
            _boxCollapses += s.BoxCollapses;
            _armorBounces += s.ArmorBounces;
            _itemUses += s.ItemUses;
            _itemStops += s.ItemStops;
            _runnerItemHits += s.RunnerItemHits;
            _ownItemHits += s.OwnItemHits;
            _yarnReturns += s.YarnReturns;
            _itemBlocks += s.ItemBlocks;
            if (s.HazardTouched) _hazardTurns++;
            _hazardBumps += s.HazardBumps;
            _runnerHazardBumps += s.RunnerHazardBumps;
            _falls += s.Falls;
            _runnerFalls += s.RunnerFalls;
            _runTicks += s.RunTicks;
            _runnerDownTicks += s.RunnerDownTicks;
            _runnerTapDownTicks += s.RunnerTapDownTicks;
            _hitsOnRunner += s.HitsOnRunner;
            _chargedHitsOnRunner += s.ChargedHitsOnRunner;
            if (s.MaxEventsInTick > MaxEventsInTick) MaxEventsInTick = s.MaxEventsInTick;
        }

        /// <summary>다른 묶음을 더한다 (고양이 번호별 통계는 더하지 않는다).</summary>
        public void Merge(BatchResult other)
        {
            Turns += other.Turns;
            _finishTimes.AddRange(other._finishTimes);
            _allTimes.AddRange(other._allTimes);
            _engageGaps.AddRange(other._engageGaps);
            _stalled += other._stalled;
            _watchdogTurns += other._watchdogTurns;
            _chokesPassed += other._chokesPassed;
            _chokeStops += other._chokeStops;
            _blockerStops += other._blockerStops;
            _blockerWhiffs += other._blockerWhiffs;
            _clashes += other._clashes;
            _ownGoals += other._ownGoals;
            _bowls += other._bowls;
            _runnerHits += other._runnerHits;
            _chargedHits += other._chargedHits;
            _boxCollapses += other._boxCollapses;
            _armorBounces += other._armorBounces;
            _itemUses += other._itemUses;
            _itemStops += other._itemStops;
            _runnerItemHits += other._runnerItemHits;
            _ownItemHits += other._ownItemHits;
            _yarnReturns += other._yarnReturns;
            _itemBlocks += other._itemBlocks;
            _hazardTurns += other._hazardTurns;
            _hazardBumps += other._hazardBumps;
            _runnerHazardBumps += other._runnerHazardBumps;
            _falls += other._falls;
            _runnerFalls += other._runnerFalls;
            _runTicks += other._runTicks;
            _runnerDownTicks += other._runnerDownTicks;
            _runnerTapDownTicks += other._runnerTapDownTicks;
            _hitsOnRunner += other._hitsOnRunner;
            _chargedHitsOnRunner += other._chargedHitsOnRunner;
            if (other.MaxEventsInTick > MaxEventsInTick) MaxEventsInTick = other.MaxEventsInTick;
            if (other.MaxStall > MaxStall) MaxStall = other.MaxStall;
        }

        private static void AddGaps(List<float> gaps, IReadOnlyList<float> times, float end)
        {
            float last = 0f;
            for (int i = 0; i < times.Count; i++)
            {
                gaps.Add(times[i] - last);
                last = times[i];
            }

            gaps.Add(end - last);
        }

        private static float Percentile(List<float> values, float q)
        {
            if (values.Count == 0) return float.NaN;
            var sorted = new List<float>(values);
            sorted.Sort();
            int index = (int)(q * (sorted.Count - 1) + 0.5f);
            return sorted[index];
        }

        private float Rate(int count)
        {
            return Turns == 0 ? 0f : (float)count / Turns;
        }
    }
}
