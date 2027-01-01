using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 자리를 버릇대로 고른다 (M2 §4). 만든 뒤에는 할당하지 않는다.</summary>
    internal sealed class CaromSeatMind
    {
        // 내다보는 봇: 상대의 득점을 제 득점보다 크게 친다
        private const double RivalWeight = 1.4;
        private const int Replies = 3;

        private readonly CaromSetup _setup;
        private readonly CaromMind _mind;
        private readonly CaromMatch _ahead;
        private readonly CaromMatch _later;

        public CaromSeatMind(CaromSetup setup, CaromMind mind)
        {
            _setup = setup;
            _mind = mind;
            _ahead = new CaromMatch(setup);
            _later = new CaromMatch(setup);
        }

        /// <summary>Shooter 가 앉을 자리. 앉을 수 있는 때에만 부른다.</summary>
        /// <param name="eye">상대의 다음 샷을 어림할 때의 버릇과 손.</param>
        public int Choose(CaromMatch match, CaromStyle style, CaromHand hand, CaromStyle eye, CaromHand eyeHand, ref PoolRandom random)
        {
            int seat = match.SeatOf(match.Shooter);
            switch (style.Seat)
            {
                case CaromSeatHabit.Clockwise:
                    int next = (seat + 1) % _setup.Table.SeatCount;
                    return match.CanSit(next) ? next : (next + 1) % _setup.Table.SeatCount;
                case CaromSeatHabit.Claim:
                    return Claim(match, LookFrom(match, seat, eye, eyeHand, CaromDepth.Full, ref random));
                case CaromSeatHabit.Best:
                    return FindBest(match, style, hand, ref random);
                case CaromSeatHabit.Random:
                    return PickAny(match, random.Next(_setup.Table.SeatCount - 1));
                case CaromSeatHabit.LookAhead:
                    return LookAhead(match, style, hand, eye, eyeHand, ref random);
                default:
                    return seat;
            }
        }

        /// <summary>상대의 그 샷의 둘째 공을 찜하는 자리 가운데 지금 자리에서 가장 가까운 곳. 없거나 상대에게 길이 없으면 지금 자리다.</summary>
        public int Claim(CaromMatch match, in CaromBotShot look)
        {
            int seat = match.SeatOf(match.Shooter);
            if (!look.IsFound || look.Second == CaromBalls.None) return seat;
            int best = seat;
            double least = double.PositiveInfinity;
            for (int i = 0; i < _setup.Table.SeatCount; i++)
            {
                if (!match.CanSit(i)) continue;
                _ahead.CopyFrom(match);
                _ahead.Sit(i);
                if (_ahead.HeldBy(match.Shooter) != look.Second) continue;
                double far = Math.Abs(_setup.Table.SeatX(i) - _setup.Table.SeatX(seat)) + Math.Abs(_setup.Table.SeatY(i) - _setup.Table.SeatY(seat));
                if (far >= least) continue;
                least = far;
                best = i;
            }

            return best;
        }

        // 그 자리에 앉은 뒤 상대가 칠 샷
        private CaromBotShot LookFrom(CaromMatch match, int seat, CaromStyle eye, CaromHand eyeHand, CaromDepth depth, ref PoolRandom random)
        {
            _ahead.CopyFrom(match);
            _ahead.Sit(seat);
            return _mind.NameBalls(_ahead, _mind.Think(_ahead, eye, eyeHand, depth, ref random));
        }

        private int PickAny(CaromMatch match, int skip)
        {
            int seat = 0;
            while (!match.CanSit(seat) || skip-- > 0) seat++;
            return seat;
        }

        private int FindBest(CaromMatch match, CaromStyle style, CaromHand hand, ref PoolRandom random)
        {
            int seat = match.SeatOf(match.Shooter);
            int best = seat;
            double most = -1.0;
            for (int i = 0; i < _setup.Table.SeatCount; i++)
            {
                // 같으면 가만히 있게 지금 자리부터 본다
                int pick = i == 0 ? seat : i <= seat ? i - 1 : i;
                if (!match.CanSit(pick)) continue;
                _ahead.CopyFrom(match);
                _ahead.Sit(pick);
                double chance = _mind.Think(_ahead, style, hand, CaromDepth.Seat, ref random).Chance;
                if (chance <= most) continue;
                most = chance;
                best = pick;
            }

            return best;
        }

        private int LookAhead(CaromMatch match, CaromStyle style, CaromHand hand, CaromStyle eye, CaromHand eyeHand, ref PoolRandom random)
        {
            int me = match.Shooter;
            int best = match.SeatOf(me);
            double most = double.NegativeInfinity;
            for (int seat = 0; seat < _setup.Table.SeatCount; seat++)
            {
                if (!match.CanSit(seat)) continue;
                CaromBotShot rival = LookFrom(match, seat, eye, eyeHand, CaromDepth.Quick, ref random);
                double later = 0.0;
                for (int i = 0; i < Replies; i++)
                {
                    _later.CopyFrom(_ahead);
                    _later.Shoot(eyeHand.Tremble(rival.Shot, rival.Distance, _setup.Tuning, ref random));
                    if (_later.Phase != CaromPhase.Seat) continue;
                    _later.Sit(_later.SeatOf(1 - me));
                    later += _mind.Think(_later, style, hand, CaromDepth.Quick, ref random).Chance;
                }

                double value = later / Replies - RivalWeight * rival.Chance;
                if (value <= most) continue;
                most = value;
                best = seat;
            }

            return best;
        }
    }
}
