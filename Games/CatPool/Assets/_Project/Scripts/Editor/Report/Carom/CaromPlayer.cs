using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대에서 봇 둘을 끝까지 겨루게 하고 센다. A 가 0번 편, 사람의 자리다.</summary>
    internal sealed class CaromPlayer
    {
        // 규칙에는 한도가 없다. 둘 다 못 넣는 짝에서 끝없이 돌지 않게 여기서만 둔다
        private const int MostShots = 200;

        // 한 샷의 때 (M2 §5.7). 내 겨눔과 내 자리는 어림이다
        private const long PawMillis = 350;
        private const long QuietMillis = 250;

        // 삼구에서 내가 놓친 뒤: 까닭을 읽을 때다. 사구에서는 그동안 자리를 고른다
        private const long ReasonMillis = 800;
        private const long RivalAimMillis = 900;
        private const long RivalSeatMillis = 600;
        private const long MyAimMillis = 9000;
        private const long MySeatMillis = 2500;
        private const long RivalRush = 2;
        private const double SecondMillis = 1000.0;

        private readonly CaromBot[] _bots;
        private readonly CaromMatch _match;

        private CaromPlayer(CaromSetup setup, CaromBot a, CaromBot b)
        {
            _match = new CaromMatch(setup);
            _bots = new[] { a, b };
        }

        private CaromStats Stats { get; } = new CaromStats();

        /// <summary>같은 씨앗의 판을 A 가 먼저, B 가 먼저 한 번씩 친다. games 는 짝수로 준다. 봇은 스레드마다 하나씩 만든다.</summary>
        public static CaromStats Many(CaromSetup setup, Func<CaromBot> makeA, Func<CaromBot> makeB, int games, ulong series = 1)
        {
            const ulong SeriesStride = 1000003UL;
            var total = new CaromStats();
            Parallel.For(
                0,
                games,
                () => new CaromPlayer(setup, makeA(), makeB()),
                (i, state, player) =>
                {
                    player.Play(series * SeriesStride + (ulong)(i / CaromMatch.Sides), i % CaromMatch.Sides);
                    return player;
                },
                player =>
                {
                    lock (total) total.Add(player.Stats);
                });
            return total;
        }

        private void Play(ulong seed, int first)
        {
            _match.Open(seed, first);
            long rivalTurn = 0;
            while (_match.Phase != CaromPhase.Over && _match.ShotCount < MostShots)
            {
                int side = _match.Shooter;
                bool isRival = side == 1;
                if (_match.Phase == CaromPhase.Seat)
                {
                    PickSeat(side);
                    if (isRival) rivalTurn += Watch(RivalSeatMillis);
                    else Stats[CaromTally.GameMillis] += MySeatMillis;
                }
                else
                {
                    if (_match.Setup.Game == CaromGame.Three) PickSeat(side);
                    long watched = _match.PullOf(0).IsMoved || _match.PullOf(1).IsMoved ? Watch(PawMillis) : 0;
                    if (isRival) watched += Watch(RivalAimMillis);
                    else Stats[CaromTally.GameMillis] += MyAimMillis;
                    _match.Shoot(_bots[side].Tremble(_match, _bots[side].ChooseShot(_match)));
                    watched += Watch(Count(_match.LastShot));
                    if (isRival) rivalTurn += watched;
                }

                if (isRival && (_match.Phase == CaromPhase.Over || _match.Shooter == 0))
                {
                    Stats.EndRivalTurn(rivalTurn);
                    rivalTurn = 0;
                }
            }

            Stats[CaromTally.Games]++;
            if (_match.Winner == 0) Stats[CaromTally.WinsOfA]++;
            if (_match.Winner == first) Stats[CaromTally.WinsOfFirst]++;
            if (_match.Winner == CaromMatch.NoSide) Stats[CaromTally.Endless]++;
        }

        private long Watch(long millis)
        {
            Stats[CaromTally.GameMillis] += millis;
            Stats[CaromTally.WatchMillis] += millis;
            return millis;
        }

        // 샷 하나를 세고 구름과 정적의 때를 준다
        private long Count(in CaromOutcome outcome)
        {
            bool isRival = outcome.Shooter == 1;
            Stats[CaromTally.Shots]++;
            if (!isRival) Stats[CaromTally.ShotsOfA]++;
            if (outcome.IsPoint) Stats[isRival ? CaromTally.PointsOfB : CaromTally.PointsOfA]++;
            if (outcome.Miss == CaromMiss.HeldBall) Stats[CaromTally.HeldMisses]++;
            if (outcome.Miss == CaromMiss.FewCushions) Stats[CaromTally.FewCushions]++;
            if (_match.ShotCount == 1)
            {
                Stats[CaromTally.FirstShots]++;
                if (outcome.IsPoint) Stats[CaromTally.FirstShotsMade]++;
            }

            long rolled = (long)(outcome.Ticks * SecondMillis * _match.Setup.TickTime);
            long decided = (long)(outcome.DecidedAt * SecondMillis);
            Stats.EndRoll(rolled);
            bool isReasoned = !isRival && !outcome.IsPoint && _match.Setup.Game == CaromGame.Three;
            return (isRival ? decided + (rolled - decided) / RivalRush : rolled) + (isReasoned ? ReasonMillis : QuietMillis);
        }

        private void PickSeat(int side)
        {
            CaromBot bot = _bots[side];
            int from = _match.SeatOf(side);
            int seat;

            // 사람은 상대의 눈길을 읽는다: 그대로 앉으면 상대가 정말 칠 샷이 보인다. 상대는 사람을 모르니 어림한다
            if (side == 0 && bot.Style.Seat == CaromSeatHabit.Claim) seat = bot.ClaimAgainst(_match, _bots[1].LookIfSeated(_match, from));
            else seat = bot.ChooseSeat(_match);
            if (seat != from) Stats[CaromTally.Moves]++;
            if (!_match.Sit(seat)) throw new InvalidOperationException("봇이 못 앉을 자리를 골랐다: " + seat);
        }
    }
}
