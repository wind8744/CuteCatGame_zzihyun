using System;
using System.Collections.Generic;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>한 수의 합격 기준 (허브 §9 의 표). 굽는 실행기와 도장의 시험이 같은 것을 본다.</summary>
    internal static class OneShotLimits
    {
        public const int MostSeats = 2;
        public const double LeastHand = 35.0;
        public const double LeastFirstHand = 70.0;
        public const double MostBlind = 1.5;
        public const double MostPotBlind = 3.0;
        public const double MostNaive = 25.0;
        public const int MostKnocks = 5;
        public const double MostSeconds = 5.0;

        /// <summary>두 답의 방향이 이 안이면 같은 쪽이다 (도).</summary>
        public const double AlikeDegrees = 20.0;

        /// <summary>오늘의 한 수에서 비슷한 짝이 없어야 하는 날 수.</summary>
        public const int AlikeDays = 14;

        public static bool AsksSeat(OneShotKind kind) => kind != OneShotKind.Pot;

        public static bool NeedsCat(OneShotKind kind) => kind != OneShotKind.Pot && kind != OneShotKind.CueBall;

        public static double MostBlindOf(OneShotKind kind) => kind == OneShotKind.Pot ? MostPotBlind : MostBlind;

        /// <summary>자리와 맞는 공이 같고 방향이 20도 안인가. 가까운 문제끼리는 이러면 안 된다.</summary>
        public static bool AreAlike(OneShot one, int firstHit, OneShot other, int otherFirstHit)
        {
            if (one.AnswerSeat != other.AnswerSeat || firstHit != otherFirstHit) return false;
            return one.AnswerX * other.AnswerX + one.AnswerY * other.AnswerY >= Math.Cos(AlikeDegrees * Math.PI / 180.0);
        }

        /// <summary>기준을 벗어난 것마다 한 마디. 다 맞으면 비었다.</summary>
        /// <param name="isFirst">묶음의 첫 문제: 알고 치면 더 잘 되어야 하고, 첫 생각으로 풀려도 된다.</param>
        public static List<string> FindFaults(OneShotKind kind, bool isFirst, OneShotMeasure measured)
        {
            var faults = new List<string>();
            if (!measured.IsRobust) faults.Add("손으로 되는 답이 아니다");
            if (AsksSeat(kind) && (measured.Seats < 1 || measured.Seats > MostSeats)) faults.Add("되는 자리 " + measured.Seats);
            if (measured.Hand < (isFirst ? LeastFirstHand : LeastHand)) faults.Add("알고 치면 " + measured.Hand);
            if (measured.Blind > MostBlindOf(kind)) faults.Add("아무렇게나 " + measured.Blind);
            if (kind != OneShotKind.Pot && !isFirst && measured.Naive > MostNaive) faults.Add("첫 생각으로 " + measured.Naive);
            if (NeedsCat(kind) && measured.WithoutCat > 0) faults.Add("고양이 없이 되는 답 " + measured.WithoutCat);
            if (!measured.UsesKind) faults.Add("묶음의 것을 안 쓴다");
            if (measured.Knocks > MostKnocks) faults.Add("부딪힘 " + measured.Knocks);
            if (measured.Seconds > MostSeconds) faults.Add("멎기까지 " + measured.Seconds);
            return faults;
        }
    }
}
