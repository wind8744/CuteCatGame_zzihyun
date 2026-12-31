using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 판에 앉은 봇 하나. 생각의 운은 판의 지문에서, 손떨림의 운은 판의 씨앗과 샷 번호에서 나온다: 같은 판이면 언제 몇 번을 물어도 같은 답이다.
    /// 밖에 상태가 없어 다른 스레드에서 생각해도 된다 (한 봇을 두 스레드가 함께 쓰지는 않는다). 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class PoolBot
    {
        private const ulong ThoughtStream = 2;
        private const ulong HandStream = 3;

        private readonly MatchSetup _setup;
        private readonly SightMind _sightMind;
        private readonly PlanMind _planMind;
        private readonly SeatMind _seatMind;
        private readonly PoolMatch _ahead;
        private readonly PoolMatch _rolled;

        public PoolBot(MatchSetup setup, BotStyle style, Hand hand)
        {
            _setup = setup;
            Style = style;
            Hand = hand;
            var sight = new Sight(setup);
            _sightMind = new SightMind(setup, sight);
            _planMind = new PlanMind(setup, sight);
            _seatMind = new SeatMind(setup, sight, _planMind);
            _ahead = new PoolMatch(setup);
            _rolled = new PoolMatch(setup);
        }

        public BotStyle Style { get; }
        public Hand Hand { get; }

        /// <summary>지금 칠 쪽으로서 샷을 고른다. 손은 아직 떨리지 않았다. 판은 그대로다.</summary>
        public BotShot ChooseShot(PoolMatch match)
        {
            if (match.Phase != MatchPhase.Shot) throw new InvalidOperationException("샷을 고를 때가 아니다: " + match.Phase);
            PoolRandom random = PoolRandom.Of(match.Fingerprint(), ThoughtStream);
            BotShot chosen = Style.IsPlanner
                ? _planMind.Think(match, Style, Hand, PlanDepth.Full, ref random)
                : _sightMind.Think(match, Style, Hand, ref random);
            return chosen.Pocket == BallSet.None ? NameFirstHit(match, chosen) : chosen;
        }

        // 구멍을 노리지 않는 샷은 앞이 막힌 공이나 쿠션을 돌아가는 길에서도 나온다. 떨지 않고 쳤을 때 정말 처음 맞는 공을 적는다.
        private BotShot NameFirstHit(PoolMatch match, in BotShot chosen)
        {
            _rolled.CopyFrom(match);
            _rolled.Shoot(chosen.Shot);
            return new BotShot(chosen.Kind, chosen.Shot, _rolled.LastShot.FirstHit, chosen.Pocket, chosen.CueDistance, chosen.Value);
        }

        /// <summary>고른 샷을 이 손으로 칠 때 정말 나가는 샷.</summary>
        public Shot Tremble(PoolMatch match, in BotShot chosen)
        {
            PoolRandom random = PoolRandom.Of(match.Seed, HandStream + (ulong)match.ShotCount);
            double sideways = Hand.AimError(chosen.CueDistance, _setup.Tuning.BallRadius) * random.NextGauss();
            return chosen.Shot.Trembled(sideways, Hand.Power * random.NextGauss(), _setup.Tuning);
        }

        /// <summary>차례가 끝난 쪽으로서 앉을 구멍을 고른다. 판은 그대로다.</summary>
        public int ChooseSeat(PoolMatch match)
        {
            if (match.Phase != MatchPhase.Seat) throw new InvalidOperationException("자리를 고를 때가 아니다: " + match.Phase);
            PoolRandom random = PoolRandom.Of(match.Fingerprint(), ThoughtStream);
            return _seatMind.Choose(match, Style, Hand, ref random);
        }

        /// <summary>
        /// 상대의 눈길 (허브 §6.4): 지금 자리를 고르는 쪽이 pocket 에 앉으면 이 봇이 다음에 칠 샷. 정말로 앉은 판에서 ChooseShot 을 부르는 것이라 거짓말이 아니다.
        /// </summary>
        public BotShot LookIfSeated(PoolMatch match, int pocket)
        {
            _ahead.CopyFrom(match);
            if (!_ahead.Sit(pocket)) throw new InvalidOperationException("앉을 수 없는 자리다: " + pocket);
            return ChooseShot(_ahead);
        }
    }
}
