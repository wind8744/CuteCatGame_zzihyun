using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 칠판의 줄이 그 상대가 정말 하는 일과 맞나 (허브 §11: 거짓말을 하지 않는다). 상대가 자리를 고를 때마다 무엇을 했는지 센다.
    /// 보이는 만큼이 중요하다: 버릇이 있어도 한 판에 한 번도 안 나오면 그 줄은 거짓으로 읽힌다.
    /// </summary>
    internal static class LineTable
    {
        private const int Me = 0;
        private const int Rival = 1;

        public static void Print(PoolData data, int games)
        {
            Console.WriteLine($"상대마다 {games}판. 옮긴 뒤 먹음은 옮겨 앉은 자리의 앞발이 다음 내 차례 안에 색 공을 먹은 것");
            Console.WriteLine("| 시각 | 솜씨 | 자리 고르기/판 | 옮긴 % | 한 번도 안 옮긴 판 % | 시계 방향 다음 % | 공 곁으로 옮긴 수/판 | 옮겨 먹은 수/판 | 옮겨 먹은 일이 있는 판 % | 앞발이 먹은 수/판 | 제일 쉬운 구멍이 있던 때 그것을 막은 % | 바로 넣은 수/판 |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" }) Measure(data, name, person, games);
            }
        }

        private static void Measure(PoolData data, string name, string person, int games)
        {
            Rival rival = data.Rival(name);
            MatchSetup setup = data.Setup(rival);
            Hand normal = data.Hand(PoolData.NormalHand);
            var bots = new[] { new PoolBot(setup, BotStyle.Sight(), data.Hand(person)), new PoolBot(setup, rival.Style, normal.Times(rival.HandScale)) };
            var match = new PoolMatch(setup);
            var sight = new Sight(setup);
            int picks = 0, moves = 0, still = 0, clockwise = 0, toBall = 0, movedEats = 0, gamesOfMovedEat = 0, eats = 0, chances = 0, blocks = 0, straight = 0;
            for (int game = 0; game < games; game++)
            {
                match.Open((ulong)(game / PoolMatch.Sides) + 1UL, game % PoolMatch.Sides);
                int movesNow = 0;
                int eatsNow = 0;
                bool hasMoved = false;
                while (match.Phase != MatchPhase.Over)
                {
                    int side = match.Shooter;
                    if (match.Phase == MatchPhase.Shot)
                    {
                        match.Shoot(bots[side].Tremble(match, bots[side].ChooseShot(match)));
                        ShotOutcome outcome = match.LastShot;
                        int eaten = side == Rival ? outcome.OwnPawBall : outcome.RivalPawBall;
                        if (eaten > BallSet.Cue)
                        {
                            eats++;
                            if (hasMoved && side == Me) eatsNow++;
                        }

                        if (side == Rival) straight += outcome.Direct;
                        continue;
                    }

                    if (side == Me)
                    {
                        match.Sit(bots[side].ChooseSeat(match));
                        continue;
                    }

                    int from = match.SeatOf(Rival);
                    int easiest = FindEasiest(match, sight, normal);
                    int to = bots[side].ChooseSeat(match);
                    int next = (from + 1) % setup.Table.PocketCount;
                    if (!match.CanSit(next)) next = (next + 1) % setup.Table.PocketCount;
                    picks++;
                    hasMoved = to != from;
                    if (hasMoved) movesNow++;
                    if (to == next) clockwise++;
                    if (hasMoved && match.InReachFrom(Rival, to) > BallSet.Cue) toBall++;
                    if (easiest != PoolMatch.NoSeat)
                    {
                        chances++;
                        if (to == easiest) blocks++;
                    }

                    match.Sit(to);
                }

                moves += movesNow;
                movedEats += eatsNow;
                if (movesNow == 0) still++;
                if (eatsNow > 0) gamesOfMovedEat++;
            }

            double Per(int count) => (double)count / games;
            double Share(int count, int whole) => whole == 0 ? 0.0 : 100.0 * count / whole;
            Console.WriteLine($"| {name} | {person} | {Per(picks):F1} | {Share(moves, picks):F0} | {Share(still, games):F0} | {Share(clockwise, picks):F0} | {Per(toBall):F2} | {Per(movedEats):F2} | {Share(gamesOfMovedEat, games):F0} | {Per(eats):F2} | {Share(blocks, chances):F0} | {Per(straight):F2} |");
        }

        // 보통 손의 내가 바로 넣기 가장 쉬운 구멍. 없으면 NoSeat 다.
        private static int FindEasiest(PoolMatch match, Sight sight, Hand hand)
        {
            int best = PoolMatch.NoSeat;
            double most = 0.0;
            for (int pocket = 0; pocket < match.Setup.Table.PocketCount; pocket++)
            {
                if (!match.CanSit(pocket)) continue;
                for (int ball = 1; ball < match.Balls.Count; ball++)
                {
                    if (!match.Balls.IsOn(ball) || !sight.TryAim(match.Balls, ball, pocket, out AimLine line)) continue;
                    double chance = sight.PotChance(match.Balls, ball, pocket, line, hand);
                    if (chance <= most) continue;
                    most = chance;
                    best = pocket;
                }
            }

            return best;
        }
    }
}
