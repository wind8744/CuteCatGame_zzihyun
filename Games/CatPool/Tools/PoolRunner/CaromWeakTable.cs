using System;
using System.Linq;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// "조금 약했다" 를 얼마까지로 볼까 (M2 §5.9). 사람 대역이 놓친 샷마다 세기만 더한 같은 샷을 굴려, 처음 점수가 되는 만큼을 센다.
    /// 맞는 말은 둘로 가른다: 손이 뜻한 것보다 약하게 나갔나, 그리고 겨눔만 떨린 것이었다면 점수였나 (그렇지 않으면 세기가 까닭이 아니다).
    /// </summary>
    internal static class CaromWeakTable
    {
        private const ulong Series = 4111;
        private const int MostShots = 200;
        private static readonly double[] s_mores = { 1.05, 1.1, 1.15, 1.2, 1.25, 1.3, 1.4, 1.5 };

        public static void Print(CaromData data, int games)
        {
            CaromRival mochi = data.Rival("Mochi");
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                foreach (CaromPerson person in new[] { CaromPerson.First(data), CaromPerson.Novice(data), CaromPerson.Normal(data) })
                {
                    CaromSetup setup = data.Setup(mochi, game, 1);
                    Row[] rows = Enumerable.Range(0, games).AsParallel().Select(i => Play(data, setup, mochi, person, (ulong)i)).ToArray();
                    int missed = rows.Sum(row => row.Missed);
                    Console.WriteLine($"{game} {person.Name}: 말할 만한 실패 {missed}");
                    for (int k = 0; k < s_mores.Length; k++)
                    {
                        int fixedBy = rows.Sum(row => row.Fixed[k]);
                        int soft = rows.Sum(row => row.Soft[k]);
                        Console.WriteLine($"  x{s_mores[k]:0.00}까지 {100.0 * fixedBy / missed:0.0} % (그 가운데 손이 정말 약했던 것 {100.0 * soft / Math.Max(1, fixedBy):0} %)");
                    }
                }
            }
        }

        private static Row Play(CaromData data, CaromSetup setup, CaromRival rival, CaromPerson person, ulong seed)
        {
            var row = new Row();
            var match = new CaromMatch(setup);
            var before = new CaromMatch(setup);
            var trial = new CaromTrial(setup);
            var bots = new[] { new CaromBot(setup, person.StyleIn(setup.Game), person.Hand, data.Normal), CaromBot.Of(rival, setup, data.Normal) };
            match.Open(Series * 1000003UL + seed, (int)(seed % CaromMatch.Sides));
            while (match.Phase != CaromPhase.Over && match.ShotCount < MostShots)
            {
                CaromBot bot = bots[match.Shooter];
                if (match.CanSit(match.SeatOf(match.Shooter))) match.Sit(bot.ChooseSeat(match));
                if (match.Phase != CaromPhase.Shot) continue;
                bot = bots[match.Shooter];
                CaromShot meant = bot.ChooseShot(match).Shot;
                CaromShot shot = bot.Tremble(match, bot.ChooseShot(match));
                before.CopyFrom(match);
                bool isMine = match.Shooter == 0;
                match.Shoot(shot);
                CaromMiss miss = match.LastShot.Miss;
                if (!isMine || (miss != CaromMiss.NoBall && miss != CaromMiss.OneBall && miss != CaromMiss.FewCushions)) continue;
                row.Missed++;
                for (int k = 0; k < s_mores.Length; k++)
                {
                    if (!trial.Scores(before, CaromShot.Toward(shot.DirectionX, shot.DirectionY, shot.Power * s_mores[k], shot.TipX, shot.TipY))) continue;
                    for (int j = k; j < s_mores.Length; j++)
                    {
                        row.Fixed[j]++;
                        if (shot.Power < meant.Power) row.Soft[j]++;
                    }

                    break;
                }
            }

            return row;
        }

        private sealed class Row
        {
            public int Missed { get; set; }
            public int[] Fixed { get; } = new int[8];
            public int[] Soft { get; } = new int[8];
        }
    }
}
