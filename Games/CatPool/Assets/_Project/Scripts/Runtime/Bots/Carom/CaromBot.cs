using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 옆 당구대에 앉은 봇 하나. 생각의 운은 판의 지문에서, 손떨림의 운은 판의 씨앗과 샷 번호에서 나온다: 같은 판이면 언제 몇 번을 물어도 같은 답이다.
    /// 밖에 상태가 없어 다른 스레드에서 생각해도 된다 (한 봇을 두 스레드가 함께 쓰지는 않는다). 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class CaromBot
    {
        private const ulong ThoughtStream = 2;
        private const ulong HandStream = 3;

        private readonly CaromSetup _setup;
        private readonly CaromMind _mind;
        private readonly CaromSeatMind _seatMind;
        private readonly CaromMatch _ahead;
        private readonly CaromStyle _eye;
        private readonly CaromHand _eyeHand;

        /// <param name="eyeHand">자리를 고르며 상대의 다음 샷을 어림할 때 놓는 상대의 손. 게임의 상대는 사람의 손을 모르므로 보통 손을 준다 (M2 §4).</param>
        /// <param name="eye">그때 놓는 상대의 버릇. 없으면 당점을 쓰고 길을 다 아는 사람이다.</param>
        public CaromBot(CaromSetup setup, CaromStyle style, CaromHand hand, CaromHand eyeHand, CaromStyle eye = null)
        {
            _setup = setup;
            Style = style;
            Hand = hand;
            _eyeHand = eyeHand;
            _eye = eye ?? new CaromStyle(true, CaromSeatHabit.Stay);
            _mind = new CaromMind(setup);
            _seatMind = new CaromSeatMind(setup, _mind);
            _ahead = new CaromMatch(setup);
        }

        /// <summary>그 상대가 그 놀이에 앉은 봇. normal 은 보통 손이다.</summary>
        public static CaromBot Of(CaromRival rival, CaromSetup setup, CaromHand normal)
        {
            return new CaromBot(setup, rival.StyleIn(setup.Game), normal.Times(rival.HandScale), normal);
        }

        public CaromStyle Style { get; }
        public CaromHand Hand { get; }

        /// <summary>지금 칠 쪽으로서 샷을 고른다. 손은 아직 떨리지 않았다. 판은 그대로다.</summary>
        public CaromBotShot ChooseShot(CaromMatch match)
        {
            if (match.Phase != CaromPhase.Shot) throw new InvalidOperationException("샷을 고를 때가 아니다: " + match.Phase);
            PoolRandom random = PoolRandom.Of(match.Fingerprint(), ThoughtStream);
            return _mind.NameBalls(match, _mind.Think(match, Style, Hand, CaromDepth.Full, ref random));
        }

        /// <summary>고른 샷을 이 손으로 칠 때 정말 나가는 샷.</summary>
        public CaromShot Tremble(CaromMatch match, in CaromBotShot chosen)
        {
            PoolRandom random = PoolRandom.Of(match.Seed, HandStream + (ulong)match.ShotCount);
            return Hand.Tremble(chosen.Shot, chosen.Distance, _setup.Tuning, ref random);
        }

        /// <summary>Shooter 로서 앉을 자리를 고른다: 사구는 놓친 뒤에, 삼구는 샷마다 치기 전에 한 번 부른다. 판은 그대로다.</summary>
        public int ChooseSeat(CaromMatch match)
        {
            RequireSeat(match);
            PoolRandom random = PoolRandom.Of(match.Fingerprint(), ThoughtStream);
            return _seatMind.Choose(match, Style, Hand, _eye, _eyeHand, ref random);
        }

        /// <summary>
        /// 상대의 눈길 (M2 §5.6): 지금 자리를 고르는 쪽이 seat 에 앉으면 이 봇이 다음에 칠 샷. 정말로 앉은 판에서 ChooseShot 을 부르는 것이라 거짓말이 아니다.
        /// 사구에서만 쓴다.
        /// </summary>
        public CaromBotShot LookIfSeated(CaromMatch match, int seat)
        {
            _ahead.CopyFrom(match);
            if (match.Phase != CaromPhase.Seat || !_ahead.Sit(seat)) throw new InvalidOperationException("앉을 수 없는 자리다: " + seat);
            return ChooseShot(_ahead);
        }

        /// <summary>상대의 그 샷을 보고 찜할 자리. 눈길만 읽는 사람 대역이 쓴다 (M2 §3.6).</summary>
        internal int ClaimAgainst(CaromMatch match, in CaromBotShot look)
        {
            RequireSeat(match);
            return _seatMind.Claim(match, look);
        }

        private static void RequireSeat(CaromMatch match)
        {
            if (!match.CanSit(match.SeatOf(match.Shooter))) throw new InvalidOperationException("자리를 고를 때가 아니다: " + match.Phase);
        }
    }
}
