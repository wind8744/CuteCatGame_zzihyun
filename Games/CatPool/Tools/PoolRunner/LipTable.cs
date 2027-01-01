using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 구멍 턱 (M1 §7.9): 열린 구멍에 걸쳐 보이는 데(공이 구멍의 검은 원에 겹친다)에서 난간에 튕겨 끝내 안 빠진 색 공이 얼마나 잦은가.
    /// 열 판에서 보통 솜씨의 사람 대역이 상대와 겨루고 두 편의 샷을 함께 센다.
    /// </summary>
    internal static class LipTable
    {
        private const ulong Series = 91;

        private enum Count
        {
            Games,
            Shots,
            Corner,
            Middle,
            GamesWithLip,
            CornerAimed,
            CornerMade,
            CornerLipped,
            MiddleAimed,
            MiddleMade,
            MiddleLipped,
            Last,
        }

        public static void Print(PoolData data, int games)
        {
            foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" })
            {
                var total = new long[(int)Count.Last];
                foreach (string name in data.NamesOf(PoolDataKind.Rivals))
                {
                    Rival rival = data.Rival(name);
                    if (rival.Style.IsPlanner) continue;
                    Parallel.For(0, games, i =>
                    {
                        long[] counts = Play(data, rival, data.Hand(person), Series + (ulong)i, i % PoolMatch.Sides);
                        lock (total)
                        {
                            for (int k = 0; k < total.Length; k++) total[k] += counts[k];
                        }
                    });
                }

                double Of(Count part, Count whole) => (double)total[(int)part] / total[(int)whole];
                Console.WriteLine($"{person}: 걸쳤다 튕김 한 판에 모서리 {Of(Count.Corner, Count.Games):F2}, 옆 {Of(Count.Middle, Count.Games):F2}번. 겪는 판 {100 * Of(Count.GamesWithLip, Count.Games):F0} %, 샷의 {100 * (Of(Count.Corner, Count.Shots) + Of(Count.Middle, Count.Shots)):F1} %");
                Console.WriteLine($"  바로 넣기를 노린 샷: 모서리 {total[(int)Count.CornerAimed]}개 들어감 {100 * Of(Count.CornerMade, Count.CornerAimed):F1}, 그 구멍의 턱에 튕김 {100 * Of(Count.CornerLipped, Count.CornerAimed):F1} %. 옆 {total[(int)Count.MiddleAimed]}개 들어감 {100 * Of(Count.MiddleMade, Count.MiddleAimed):F1}, 턱 {100 * Of(Count.MiddleLipped, Count.MiddleAimed):F1} %");
            }
        }

        private static long[] Play(PoolData data, Rival rival, Hand hand, ulong seed, int first)
        {
            var counts = new long[(int)Count.Last];
            MatchSetup setup = data.Setup(rival);
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            var bots = new[] { new PoolBot(setup, BotStyle.Sight(), hand), new PoolBot(setup, rival.Style, data.Hand(PoolData.NormalHand).Times(rival.HandScale)) };
            match.Open(seed, first);
            bool hasLip = false;
            while (match.Phase != MatchPhase.Over)
            {
                PoolBot bot = bots[match.Shooter];
                if (match.Phase == MatchPhase.Seat)
                {
                    match.Sit(bot.ChooseSeat(match));
                    continue;
                }

                int seat0 = match.SeatOf(0);
                int seat1 = match.SeatOf(1);
                BotShot chosen = bot.ChooseShot(match);
                match.Shoot(bot.Tremble(match, chosen), record);
                counts[(int)Count.Shots]++;
                bool isMiddleAim = false;
                bool isLipped = false;
                if (chosen.Kind == ShotKind.Direct)
                {
                    isMiddleAim = IsMiddle(setup, chosen.Pocket);
                    counts[(int)(isMiddleAim ? Count.MiddleAimed : Count.CornerAimed)]++;
                }

                for (int ball = 1; ball < setup.BallCount; ball++)
                {
                    int lip = FindLip(setup, record, ball, seat0, seat1, out bool isPotted, out int into);
                    if (isPotted && chosen.Kind == ShotKind.Direct && ball == chosen.Ball && into == chosen.Pocket) counts[(int)(isMiddleAim ? Count.MiddleMade : Count.CornerMade)]++;
                    if (isPotted || lip == PoolMatch.NoSeat) continue;
                    hasLip = true;
                    counts[(int)(IsMiddle(setup, lip) ? Count.Middle : Count.Corner)]++;
                    isLipped |= ball == chosen.Ball && lip == chosen.Pocket;
                }

                if (isLipped && chosen.Kind == ShotKind.Direct) counts[(int)(isMiddleAim ? Count.MiddleLipped : Count.CornerLipped)]++;
            }

            counts[(int)Count.Games]++;
            if (hasLip) counts[(int)Count.GamesWithLip]++;
            return counts;
        }

        // 그 공이 열린 구멍에 겹친 채 난간에 튕긴 마지막 구멍
        private static int FindLip(MatchSetup setup, ShotRecord record, int ball, int seat0, int seat1, out bool isPotted, out int into)
        {
            int lip = PoolMatch.NoSeat;
            isPotted = false;
            into = PoolMatch.NoSeat;
            for (int i = 0; i < record.EventCount; i++)
            {
                ShotEvent happened = record.EventAt(i);
                if (happened.Ball != ball) continue;
                if (happened.Kind == ShotEventKind.Pocketed)
                {
                    isPotted = true;
                    into = happened.Other;
                }

                if (happened.Kind != ShotEventKind.Cushion) continue;
                for (int pocket = 0; pocket < setup.Table.PocketCount; pocket++)
                {
                    if (pocket == seat0 || pocket == seat1) continue;
                    Pocket hole = setup.Table.PocketAt(pocket);
                    if (hole.IsWithin(happened.X, happened.Y, hole.Radius + setup.Tuning.BallRadius)) lip = pocket;
                }
            }

            return lip;
        }

        private static bool IsMiddle(MatchSetup setup, int pocket) => setup.Table.PocketAt(pocket).FacesX || setup.Table.PocketAt(pocket).FacesY;
    }
}
