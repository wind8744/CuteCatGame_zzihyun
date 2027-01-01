using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 규칙과 봇이 하는 일의 지문 (PoolFingerprint 와 같은 꼴). 코드가 바뀌어 한 자리라도 달라지면 다른 수가 된다.</summary>
    internal static class CaromFingerprint
    {
        private const ulong Seed = 20270101;
        private const int RandomMatches = 4;
        private const int ShotsPerMatch = 40;
        private const int MostShots = 200;

        /// <summary>상대 셋의 판에서 아무 데나 치고 아무 데나 앉은 판들.</summary>
        public static ulong OfRules(CaromData data)
        {
            var hash = new StateHash();
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                foreach (string name in data.NamesOf(CaromData.Rivals))
                {
                    CaromSetup setup = data.Setup(data.Rival(name), game, 1);
                    var match = new CaromMatch(setup);
                    var record = new CaromRecord(setup);
                    var preview = new CaromPreview(setup);
                    for (int i = 0; i < RandomMatches; i++) AddRandomMatch(ref hash, match, record, preview, Seed + (ulong)i);
                }
            }

            return hash.Value;
        }

        /// <summary>상대 셋이 사람 대역과 놀이마다 겨룬 판 하나씩.</summary>
        public static ulong OfBots(CaromData data)
        {
            var hash = new StateHash();
            CaromPerson person = CaromPerson.Normal(data);
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                foreach (string name in data.NamesOf(CaromData.Rivals))
                {
                    CaromRival rival = data.Rival(name);
                    CaromSetup setup = data.Setup(rival, game, 1);
                    var match = new CaromMatch(setup);
                    var bots = new[] { new CaromBot(setup, person.StyleIn(game), person.Hand, data.Normal), CaromBot.Of(rival, setup, data.Normal) };
                    match.Open(Seed, 1);
                    while (match.Phase != CaromPhase.Over && match.ShotCount < MostShots)
                    {
                        CaromBot bot = bots[match.Shooter];
                        if (match.CanSit(match.SeatOf(match.Shooter))) match.Sit(bot.ChooseSeat(match));
                        if (match.Phase == CaromPhase.Shot) match.Shoot(bots[match.Shooter].Tremble(match, bots[match.Shooter].ChooseShot(match)));
                        hash.Add((long)match.Fingerprint());
                    }
                }
            }

            return hash.Value;
        }

        private static void AddRandomMatch(ref StateHash hash, CaromMatch match, CaromRecord record, CaromPreview preview, ulong seed)
        {
            const double LeastPower = 0.2;
            const double HalfWay = 0.5;
            PoolRandom random = PoolRandom.Of(seed, Seed);
            match.Open(seed, (int)(seed % CaromMatch.Sides));
            while (match.Phase != CaromPhase.Over && match.ShotCount < ShotsPerMatch)
            {
                match.Sit(random.Next(match.Setup.Table.SeatCount));
                if (match.Phase == CaromPhase.Seat) continue;
                double x = random.NextSigned();
                double y = random.NextSigned();
                if (x == 0.0 && y == 0.0) y = 1.0;
                CaromShot shot = CaromShot.Toward(x, y, LeastPower + (1.0 - LeastPower) * random.Next(), random.NextSigned(), random.NextSigned());
                preview.Compute(match, shot);
                hash.Add((long)preview.Hit | ((long)preview.PointCount << 8) | ((long)preview.CushionCount << 32));
                hash.Add(preview.PointX(preview.PointCount - 1));
                hash.Add(preview.ArrowY);
                match.Shoot(shot, record);
                for (int i = 0; i < record.EventCount; i++)
                {
                    ref readonly CaromEvent happened = ref record.EventAt(i);
                    hash.Add((long)happened.Kind | ((long)happened.Ball << 8) | ((long)happened.Other << 16) | ((long)happened.Cushions << 24));
                    hash.Add(happened.Time);
                    hash.Add(happened.Speed);
                }

                record.PositionAt(record.Cue, record.Duration * HalfWay, out double cueX, out double cueY);
                record.SpinAt(record.Cue, record.Duration * HalfWay, out double spinX, out double spinY, out double spinZ);
                hash.Add(cueX);
                hash.Add(cueY);
                hash.Add(spinX + spinY);
                hash.Add(spinZ);
                hash.Add((long)match.LastShot.Miss);
                hash.Add(match.LastShot.DecidedAt);
                hash.Add((long)match.Fingerprint());
            }
        }
    }
}
