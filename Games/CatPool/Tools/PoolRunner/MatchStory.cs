using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 판을 글로 적는다. 공은 번호 (0 이 흰 공), 구멍은 왼아래부터 시계 방향으로 0 부터다.</summary>
    internal static class MatchStory
    {
        public static void Print(PoolData data, string rivalName, ulong seed)
        {
            Hand hand = data.Hand(PoolData.NormalHand);
            Rival rival = rivalName == null ? null : data.Rival(rivalName);
            MatchSetup setup = rival == null ? data.Setup(PoolData.PlainTable, "Paw") : data.Setup(rival);
            var bots = new[]
            {
                new PoolBot(setup, BotStyle.Sight(), hand),
                rival == null ? new PoolBot(setup, BotStyle.Sight(), hand) : new PoolBot(setup, rival.Style, hand.Times(rival.HandScale)),
            };
            string[] names = { "나", rival == null ? "상대" : rival.Cat };
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            match.Open(seed, 0);
            Console.WriteLine($"씨앗 {seed}. 자리 {names[0]} {match.SeatOf(0)}, {names[1]} {match.SeatOf(1)}. 먼저 {setup.Rack.Target}");
            while (match.Phase != MatchPhase.Over)
            {
                int side = match.Shooter;
                if (match.Phase == MatchPhase.Seat)
                {
                    Sit(match, bots, names, side);
                    continue;
                }

                BotShot chosen = bots[side].ChooseShot(match);
                Shot shot = bots[side].Tremble(match, chosen);
                match.Shoot(shot, record);
                double degrees = Math.Atan2(shot.DirectionX, shot.DirectionY) * 180.0 / Math.PI;
                Console.WriteLine($"{match.ShotCount,2} {names[side]}: {Meaning(chosen)} (방향 {degrees:F1}도, 빠르기 {shot.Speed:F2}, {record.Duration:F1} s)");
                for (int i = 0; i < record.EventCount; i++) Tell(record.EventAt(i));
                Console.WriteLine($"     {match.ScoreOf(0)}:{match.ScoreOf(1)}{(match.LastShot.IsAgain ? "  한 번 더" : "")}");
            }

            Console.WriteLine($"{names[match.Winner]} 가 이겼다. {match.ShotCount}샷");
        }

        private static void Sit(PoolMatch match, PoolBot[] bots, string[] names, int side)
        {
            int from = match.SeatOf(side);
            int seat = bots[side].ChooseSeat(match);
            BotShot look = bots[1 - side].LookIfSeated(match, seat);
            match.Sit(seat);
            Console.WriteLine($"     {names[side]} 자리 {from} -> {seat}. 눈길: {names[1 - side]} 는 {Meaning(look)}");
        }

        private static string Meaning(in BotShot shot)
        {
            string pocket = shot.Pocket == BallSet.None ? "" : $" -> 구멍 {shot.Pocket}";
            return $"{shot.Kind} 공 {shot.Ball}{pocket}";
        }

        private static void Tell(in ShotEvent happened)
        {
            string what = happened.Kind switch
            {
                ShotEventKind.Ball => $"공 {happened.Ball} 이 공 {happened.Other} 에 부딪힘",
                ShotEventKind.Cushion => $"공 {happened.Ball} 쿠션",
                ShotEventKind.Cat => $"공 {happened.Ball} 이 구멍 {happened.Other} 의 고양이에 막힘",
                ShotEventKind.Sleeper => $"공 {happened.Ball} 이 자는 고양이에 닿음",
                ShotEventKind.Pocketed => $"공 {happened.Ball} 이 구멍 {happened.Other} 에 바로 들어감",
                ShotEventKind.Tapped => $"구멍 {happened.Other} 의 앞발이 공 {happened.Ball} 을 툭",
                _ => "흰 공이 돌아옴",
            };
            Console.WriteLine($"     {happened.Time:F2} s {what} ({happened.X:F2}, {happened.Y:F2})");
        }
    }
}
