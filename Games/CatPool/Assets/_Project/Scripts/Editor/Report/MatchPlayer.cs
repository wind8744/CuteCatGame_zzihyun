using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>봇 둘을 끝까지 겨루게 하고 센다.</summary>
    internal sealed class MatchPlayer
    {
        private const int DryShots = 8;
        private const int LongTurn = 3;
        private const int BigTurn = 3;

        // 한 판의 때 (추정, M1 §7.4): 내 샷 9, 내 자리 2.5, 상대의 샷 1.2, 멎은 뒤 0.9, 상대의 자리 0.6, 판의 앞뒤 6 초
        private const long MyShotMillis = 9000;
        private const long MySeatMillis = 2500;
        private const long RivalShotMillis = 1200;
        private const long AfterStopMillis = 900;
        private const long RivalSeatMillis = 600;
        private const long AroundMillis = 6000;
        private const long SecondMillis = 1000;

        private readonly MatchSetup _setup;
        private readonly PoolBot[] _bots;
        private readonly PoolMatch _match;
        private readonly bool _seesLooks;

        /// <param name="seesLooks">A 가 자리를 고를 때마다 B 의 눈길을 자리마다 센다. 봇의 생각이 몇 배로 는다.</param>
        public MatchPlayer(MatchSetup setup, BotStyle styleOfA, Hand handOfA, BotStyle styleOfB, Hand handOfB, bool seesLooks = false)
        {
            _setup = setup;
            _seesLooks = seesLooks;
            _match = new PoolMatch(setup);
            _bots = new[] { new PoolBot(setup, styleOfA, handOfA), new PoolBot(setup, styleOfB, handOfB) };
        }

        public MatchStats Stats { get; } = new MatchStats();

        /// <summary>같은 씨앗의 판을 A 가 먼저, B 가 먼저 한 번씩 친다. games 는 짝수로 준다. isAFirst 면 판마다 다른 씨앗으로 늘 A 가 먼저 친다.</summary>
        public static MatchStats Many(MatchSetup setup, BotStyle styleOfA, Hand handOfA, BotStyle styleOfB, Hand handOfB, int games, ulong series = 1, bool seesLooks = false, bool isAFirst = false)
        {
            const ulong SeriesStride = 1000003UL;
            var total = new MatchStats();
            Parallel.For(
                0,
                games,
                () => new MatchPlayer(setup, styleOfA, handOfA, styleOfB, handOfB, seesLooks),
                (i, state, player) =>
                {
                    if (isAFirst) player.Play(series * SeriesStride + (ulong)i, 0);
                    else player.Play(series * SeriesStride + (ulong)(i / PoolMatch.Sides), i % PoolMatch.Sides);
                    return player;
                },
                player =>
                {
                    lock (total) total.Add(player.Stats);
                });
            return total;
        }

        public void Play(ulong seed, int first)
        {
            _match.Open(seed, first);
            long rollTicks = 0;
            long waitMillis = 0;
            long longestWait = 0;
            int dry = 0;
            int driest = 0;
            int mostBehindOfA = 0;
            int mostBehindOfB = 0;
            int turnsOfA = 0;
            int turnsOfB = 0;
            int shotsOfA = 0;
            int seatsOfA = 0;
            int mineAtTurn = 0;
            int theirsAtTurn = 0;
            bool hasBigTurn = false;
            bool hasTurnaround = false;
            bool hasBigTurnaround = false;
            int lastCatch = PoolMatch.NoSeat;
            while (_match.Phase != MatchPhase.Over)
            {
                int side = _match.Shooter;
                if (_match.Phase == MatchPhase.Seat)
                {
                    if (side == 0) seatsOfA++;
                    PickSeat(side);
                    continue;
                }

                if (_match.RunLength == 0)
                {
                    longestWait = Math.Max(longestWait, waitMillis);
                    waitMillis = 0;
                    if (side == 0) turnsOfA++;
                    else turnsOfB++;
                    mineAtTurn = _match.ScoreOf(0);
                    theirsAtTurn = _match.ScoreOf(1);
                }

                BotShot chosen = _bots[side].ChooseShot(_match);
                if (chosen.Kind == ShotKind.Blind) Stats[Tally.BlindShots]++;
                _match.Shoot(_bots[side].Tremble(_match, chosen));
                ShotOutcome outcome = _match.LastShot;
                Count(outcome);
                if (side == 0)
                {
                    CountAim(chosen.Kind, outcome);
                    if (chosen.Kind == ShotKind.Catch)
                    {
                        if (chosen.Pocket == lastCatch) Stats[Tally.CatchesAgain]++;
                        lastCatch = chosen.Pocket;
                    }

                    bool isAhead = _match.Winner == 0 || (!outcome.IsAgain && _match.ScoreOf(0) > _match.ScoreOf(1));
                    hasBigTurn |= _match.ScoreOf(0) - mineAtTurn >= BigTurn;
                    hasTurnaround |= isAhead && mineAtTurn < theirsAtTurn;
                    hasBigTurnaround |= isAhead && mineAtTurn < theirsAtTurn - 1;
                }

                rollTicks += outcome.Ticks;
                if (side == 0) shotsOfA++;
                else waitMillis += RivalShotMillis + AfterStopMillis + ToMillis(outcome.Ticks);
                if (side == 1 && _match.RunLength == LongTurn) Stats[Tally.LongTurnsOfB]++;
                dry = outcome.OwnPoints + outcome.RivalPoints > 0 ? 0 : dry + 1;
                driest = Math.Max(driest, dry);
                mostBehindOfA = Math.Max(mostBehindOfA, _match.ScoreOf(1) - _match.ScoreOf(0));
                mostBehindOfB = Math.Max(mostBehindOfB, _match.ScoreOf(0) - _match.ScoreOf(1));
            }

            int shots = _match.ShotCount;
            int winner = _match.Winner;
            Stats[Tally.Games]++;
            Stats[Tally.Shots] += shots;
            Stats[Tally.ShotsOfA] += shotsOfA;
            Stats[Tally.TurnsOfA] += turnsOfA;
            Stats[Tally.TurnsOfB] += turnsOfB;
            Stats[Tally.RollTicks] += rollTicks;
            if (winner == 0) Stats[Tally.WinsOfA]++;
            if (winner == first) Stats[Tally.WinsOfFirst]++;
            if (shots >= _setup.Tuning.ShotLimit) Stats[Tally.AtShotLimit]++;
            if ((winner == 0 ? mostBehindOfA : mostBehindOfB) >= 2) Stats[Tally.Comebacks]++;
            if (_match.ScoreOf(1 - winner) == 0) Stats[Tally.Sweeps]++;
            if (driest >= DryShots) Stats[Tally.DryGames]++;
            if (seatsOfA <= 1) Stats[Tally.GamesOfFewSeats]++;
            if (hasBigTurn) Stats[Tally.GamesOfBigTurn]++;
            if (hasTurnaround) Stats[Tally.GamesOfTurnaround]++;
            if (hasBigTurnaround) Stats[Tally.GamesOfBigTurnaround]++;
            if (winner == 1 && _match.Shooter == 1 && _match.RunLength > 1 && _setup.Rack.Target - theirsAtTurn > 1) Stats[Tally.GamesRunOut]++;
            long waited = turnsOfB * RivalSeatMillis + (shots - shotsOfA) * RivalShotMillis;
            long millis = AroundMillis + shotsOfA * MyShotMillis + turnsOfA * MySeatMillis + waited + shots * AfterStopMillis + ToMillis(rollTicks);
            Stats[Tally.GameMillis] += millis;
            Stats[Tally.LongestWaitMillis] += longestWait;
            Stats[Tally.LongestWaitToEndMillis] += Math.Max(longestWait, waitMillis);
            Stats.EndGame(shots, millis);
        }

        private void PickSeat(int side)
        {
            if (side == 0 && _seesLooks) CountLooks();
            int seat = _bots[side].ChooseSeat(_match);
            Stats[Tally.SeatPicks]++;
            if (side == 0) Stats[Tally.SeatPicksOfA]++;
            if (side == 0 && _setup.Table.PocketAt(seat).FacesX) Stats[Tally.MiddlePicksOfA]++;
            if (seat != _match.SeatOf(side)) Stats[Tally.Moves]++;
            else if (side == 0) Stats[Tally.StaysOfA]++;
            if (!_match.Sit(seat)) throw new InvalidOperationException("봇이 못 앉을 자리를 골랐다: " + seat);
        }

        private void CountAim(ShotKind kind, in ShotOutcome outcome)
        {
            if (kind == ShotKind.Direct)
            {
                Stats[Tally.PotsAimed]++;
                if (outcome.Direct > 0) Stats[Tally.PotsMade]++;
            }
            else if (kind == ShotKind.Catch)
            {
                Stats[Tally.CatchesAimed]++;
                if (outcome.OwnPawBall > BallSet.Cue) Stats[Tally.CatchesMade]++;
            }
        }

        private void CountLooks()
        {
            BotShot look = _bots[1].LookIfSeated(_match, _match.SeatOf(0));
            Stats[Tally.LooksSeen]++;
            if (look.Pocket == _match.SeatOf(1)) Stats[Tally.LooksAtOwnPaw]++;
            else if (look.Pocket != BallSet.None) Stats[Tally.LooksAtOpenHole]++;
            for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
            {
                if (pocket == _match.SeatOf(0) || !_match.CanSit(pocket)) continue;
                BotShot other = _bots[1].LookIfSeated(_match, pocket);
                if (other.Ball == look.Ball && other.Pocket == look.Pocket) continue;
                Stats[Tally.LooksThatTurn]++;
                return;
            }
        }

        private void Count(in ShotOutcome outcome)
        {
            Stats[Tally.Direct] += outcome.Direct;
            if (outcome.OwnPawBall > BallSet.Cue) Stats[Tally.OwnPaw]++;
            if (outcome.RivalPawBall > BallSet.Cue) Stats[Tally.RivalPaw]++;
            if (outcome.OwnPawBall != BallSet.None) Stats[Tally.Taps]++;
            if (outcome.RivalPawBall != BallSet.None) Stats[Tally.Taps]++;
            if (outcome.CueLoss == CueLoss.Pocket) Stats[Tally.CuePotted]++;
            else if (outcome.CueLoss != CueLoss.None) Stats[Tally.CueTapped]++;
            if (outcome.Shooter == 1) Stats[Tally.WaitMillis] += RivalShotMillis + AfterStopMillis + ToMillis(outcome.Ticks);
        }

        private long ToMillis(long ticks) => (long)(ticks * SecondMillis * _setup.TickTime);
    }
}
