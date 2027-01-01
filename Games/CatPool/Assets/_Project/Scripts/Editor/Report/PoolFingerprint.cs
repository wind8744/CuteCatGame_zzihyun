using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 규칙과 봇이 하는 일의 지문: 정해진 판 몇을 끝까지 돌리고 일어난 일을 모두 섞는다. 코드가 바뀌어 한 자리라도 달라지면 다른 수가 된다.
    /// 도장에 적어 두고 EditMode 와 Unity 밖의 실행기가 같은 수를 내는지 본다.
    /// </summary>
    internal static class PoolFingerprint
    {
        private const ulong Seed = 20261231;
        private const int RandomMatches = 4;

        /// <summary>열 판의 당구대와 그림에서 아무 데나 치고 아무 데나 앉은 판들.</summary>
        public static ulong OfRules(PoolData data)
        {
            var hash = new StateHash();
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                MatchSetup setup = data.Setup(data.Rival(name));
                var match = new PoolMatch(setup);
                var record = new ShotRecord(setup);
                var preview = new ShotPreview(setup);
                for (int i = 0; i < RandomMatches; i++) AddRandomMatch(ref hash, match, record, preview, Seed + (ulong)i);
            }

            return hash.Value;
        }

        /// <summary>열 상대가 사람 대역과 겨룬 판 하나씩.</summary>
        public static ulong OfBots(PoolData data)
        {
            var hash = new StateHash();
            Hand hand = data.Hand(PoolData.NormalHand);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                Rival rival = data.Rival(name);
                MatchSetup setup = data.Setup(rival);
                var match = new PoolMatch(setup);
                var bots = new[] { new PoolBot(setup, BotStyle.Sight(), hand), new PoolBot(setup, rival.Style, hand.Times(rival.HandScale)) };
                match.Open(Seed, 1);
                while (match.Phase != MatchPhase.Over)
                {
                    PoolBot bot = bots[match.Shooter];
                    if (match.Phase == MatchPhase.Seat) match.Sit(bot.ChooseSeat(match));
                    else match.Shoot(bot.Tremble(match, bot.ChooseShot(match)));
                    hash.Add((long)match.Fingerprint());
                }
            }

            return hash.Value;
        }

        private static void AddRandomMatch(ref StateHash hash, PoolMatch match, ShotRecord record, ShotPreview preview, ulong seed)
        {
            const double LeastSpeed = 0.2;
            const double HalfWay = 0.5;
            PoolTuning tuning = match.Setup.Tuning;
            PoolRandom random = PoolRandom.Of(seed, Seed);
            match.Open(seed, (int)(seed % PoolMatch.Sides));
            while (match.Phase != MatchPhase.Over)
            {
                if (match.Phase == MatchPhase.Seat)
                {
                    match.Sit(random.Next(match.Setup.Table.PocketCount));
                    continue;
                }

                double x = random.NextSigned();
                double y = random.NextSigned();
                if (x == 0.0 && y == 0.0) y = 1.0;
                preview.Compute(match, x, y);
                hash.Add((long)preview.Hit);
                hash.Add(preview.CueEndX);
                hash.Add(preview.ObjectEndY);
                match.Shoot(Shot.Toward(x, y, tuning.MaxSpeed * (LeastSpeed + (1.0 - LeastSpeed) * random.Next())), record);
                for (int i = 0; i < record.EventCount; i++)
                {
                    ref readonly ShotEvent happened = ref record.EventAt(i);
                    hash.Add((long)happened.Kind | ((long)happened.Ball << 8) | ((long)happened.Other << 16));
                    hash.Add(happened.Time);
                    hash.Add(happened.Speed);
                }

                record.PositionAt(BallSet.Cue, record.Duration * HalfWay, out double cueX, out double cueY);
                hash.Add(cueX);
                hash.Add(cueY);
                hash.Add((long)match.Fingerprint());
            }
        }
    }
}
