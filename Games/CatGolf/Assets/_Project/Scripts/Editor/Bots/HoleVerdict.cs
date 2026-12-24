using System;
using System.Collections.Generic;
using System.Globalization;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 잰 값이 합격 기준(허브 §17.2) 안인지 판정한다. 실행기는 도장을 주기 앞에, 빌더와 테스트는 도장에 적힌 값으로 같은 것을 부른다.
    /// 기준을 바꾸면 다시 풀지 않아도 도장의 값으로 바로 걸린다. 재는 법을 바꾸면 HoleStamp 의 Version 을 올린다.
    /// </summary>
    public static class HoleVerdict
    {
        /// <summary>한 코스의 홀 수.</summary>
        public const int CourseLength = 9;

        /// <summary>홀의 수.</summary>
        public const int HoleCount = 36;

        /// <summary>전문이 이만큼 넣어야 한 수다 (%).</summary>
        public const double LeastExpert = 55.0;

        /// <summary>오늘의 홀: 바탕 홀의 첫 톡에 덮치기만 새로 골라 사람이 넣는 비율(%)이 이보다 작아야 새 문제다.</summary>
        public const double MostOldTap = 30.0;

        private const double LeastSafe = 85.0;
        private const double LeastTwo = 40.0;
        private const double MostBounces = 2.0;
        private const double MostPlain = 15.0;
        private const double LeastLongGain = 0.5;
        private const double GimmickHumanChange = 25.0;
        private const double GimmickRouteChange = 40.0;
        private const int LeastPar = 2;
        private const int MostPar = 5;

        // 이 게임이 묻는 것이 고양이의 길이라고 말하려면 (허브 §17.3)
        private const double FilteredEnough = 30.0;
        private const int LeastFilteredHoles = 2;

        // 사람 봇의 띠: 거실, 마당, 골목, 골프장
        private static double[] LeastHuman => new[] { 50.0, 40.0, 35.0, 30.0 };
        private static double[] MostHuman => new[] { 95.0, 90.0, 95.0, 95.0 };

        // 덮치기와 장치를 처음 배우는 홀 (허브 §7), 마지막 홀. 쉬워도 된다.
        private static int[] OpenAbove => new[] { 1, 2, 4, 5, 6, 7, 10, 11, 12, 19, 21, 22, 24, 28, 36 };

        // 덮치기 없이도 한 타에 되는 홀: 첫 톡, 비탈의 첫 홀
        private static int[] PlainAllowed => new[] { 1, 28 };

        /// <summary>못 넘은 기준 가운데 예외 표에 없는 것. 비어 있으면 합격이다.</summary>
        /// <param name="name">도장의 이름 (예외 표의 이름).</param>
        /// <param name="number">코스를 가르는 홀의 번호.</param>
        public static List<HoleFault> FindFaults(string name, int number, HoleScore score)
        {
            List<HoleFault> faults = Judge(number, score);
            faults.RemoveAll(fault => HoleExceptions.Has(name, fault));
            return faults;
        }

        /// <summary>
        /// 오늘의 홀(변형)이 못 넘은 기준. 코스의 홀과 같되, 장치는 방의 것 가운데 하나라도 일하면 된다: 티와 컵을 옮겨 새 문제를 내는 것이지 장치를 가르치는 것이 아니다.
        /// 짧은 변형은 바탕 홀의 첫 톡을 그대로 치면 덮치기를 새로 골라도 거의 안 들어가야 한다.
        /// </summary>
        public static List<HoleFault> FindDailyFaults(int number, HoleScore score)
        {
            List<HoleFault> faults = Judge(number, score);
            int idle = faults.FindAll(fault => fault.Rule == HoleRule.GimmickWorks).Count;
            if (idle < score.Gimmicks.Count) faults.RemoveAll(fault => fault.Rule == HoleRule.GimmickWorks);
            if (!score.IsLong && !(score.OldTap < MostOldTap)) faults.Add(new HoleFault(HoleRule.NewQuestion, "바탕 홀의 첫 톡으로도 사람이 " + Text(score.OldTap) + " % 넣는다 (" + Text(MostOldTap) + " 미만)"));
            return faults;
        }

        /// <summary>파: 보이는 봇이 덮치기 없이 친 평균 타수를 반올림한 것 (2–5).</summary>
        public static int ParOf(double average)
        {
            return Math.Min(MostPar, Math.Max(LeastPar, (int)Math.Round(average, MidpointRounding.AwayFromZero)));
        }

        /// <summary>사람 봇의 한 수(%)가 짧은 홀의 띠 안인가.</summary>
        public static bool IsHumanInBand(int number, double human)
        {
            return human >= LeastHuman[(number - 1) / CourseLength] && human <= MostHumanOf(number);
        }

        /// <summary>덮치지 않는 사람이 넣는 비율(%)이 괜찮은가.</summary>
        public static bool IsPlainAllowed(int number, double plain)
        {
            return plain <= MostPlain || Array.IndexOf(PlainAllowed, number) >= 0;
        }

        /// <summary>못 넘은 기준 전부. 예외를 보지 않는다.</summary>
        public static List<HoleFault> Judge(int number, HoleScore score)
        {
            var faults = new List<HoleFault>();

            // 재지 않은 값(NaN)은 어떤 견줌에도 걸리지 않게 "안이 아니면" 으로 묻는다
            Expect(score.Unfinished <= 0.0 && score.Stranded <= 0.0, HoleRule.CanFinish, "못 끝낸 판 " + Text(score.Unfinished) + ", 고양이가 못 가는 데 선 톡 " + Text(score.Stranded));
            int par = ParOf(score.SightPlain);
            Expect(score.Par == par, HoleRule.Par, "파 " + Text(score.Par) + ", 보이는 봇의 평균 " + Text(score.SightPlain));
            Expect(score.Safe >= LeastSafe, HoleRule.SafeWay, "파 + 1 안 " + Text(score.Safe) + " % < " + Text(LeastSafe));
            Expect(score.Bounces <= MostBounces, HoleRule.FewBounces, "가장 적게 튕기는 길이 " + Text(score.Bounces) + "번");
            if (score.IsLong) JudgeLong();
            else JudgeShort();
            return faults;

            void JudgeShort()
            {
                Expect(
                    score.Expert >= LeastExpert && IsHumanInBand(number, score.Human),
                    HoleRule.BestStroke,
                    "전문 " + Text(score.Expert) + " (" + Text(LeastExpert) + " 이상), 사람 " + Text(score.Human) + " (" + Text(LeastHuman[(number - 1) / CourseLength]) + "–" + Text(MostHumanOf(number)) + ")");
                Expect(IsPlainAllowed(number, score.Plain), HoleRule.PounceWorks, "덮치기 없는 사람이 " + Text(score.Plain) + " % 넣는다");
                foreach (GimmickScore bare in score.Gimmicks)
                {
                    // 덮치지 않고 넣는 길도 길이다: 비탈을 빼면 휘어 들어가던 길이 사라진다
                    bool isNeeded = Math.Abs(score.Human - bare.Human) > GimmickHumanChange || bare.RouteChange > GimmickRouteChange
                        || (bare.Plain > MostPlain && score.Plain <= MostPlain)
                        || score.Plain - bare.Plain > GimmickRouteChange;
                    Expect(isNeeded, HoleRule.GimmickWorks, bare.Gimmick + " 을(를) 빼도 전문/사람 " + Text(score.Expert) + "/" + Text(score.Human) + " → " + Text(bare.Expert) + "/" + Text(bare.Human) + ", 가장 많이 바뀐 길 " + Text(bare.RouteChange), bare.Gimmick);
                }
            }

            void JudgeLong()
            {
                Expect(score.Two >= LeastTwo, HoleRule.BestStroke, "두 타 안 " + Text(score.Two) + " % < " + Text(LeastTwo));
                Expect(score.PlanPlain - score.Plan >= LeastLongGain, HoleRule.PounceWorks, "덮치기 없는 봇 " + Text(score.PlanPlain) + "타, 고르는 봇 " + Text(score.Plan) + "타");
                foreach (GimmickScore bare in score.Gimmicks)
                {
                    // 긴 홀의 한 수는 두 타다. 장치가 없으면 한 타로 끝나는 것도 답이 바뀐 것이다.
                    Expect(Math.Abs(score.Two - bare.Two) > GimmickHumanChange || bare.Expert > GimmickRouteChange, HoleRule.GimmickWorks, bare.Gimmick + " 을(를) 빼도 두 타 " + Text(score.Two) + " → " + Text(bare.Two) + " %", bare.Gimmick);
                }
            }

            void Expect(bool isMet, HoleRule rule, string message, string gimmick = null)
            {
                if (!isMet) faults.Add(new HoleFault(rule, message, gimmick));
            }
        }

        /// <summary>홀 서른여섯을 함께 보아야 아는 기준에서 어긋난 것. scores 는 번호 차례다.</summary>
        public static List<string> FindSetFaults(IReadOnlyList<HoleScore> scores)
        {
            var faults = new List<string>();
            int holes = 0;
            int many = 0;
            for (int course = 0; course * CourseLength < scores.Count; course++)
            {
                int filtered = 0;
                for (int i = course * CourseLength; i < Math.Min(scores.Count, (course + 1) * CourseLength); i++)
                {
                    if (scores[i].IsLong) continue;
                    holes++;
                    if (scores[i].Ways >= 2.0) many++;
                    if (scores[i].Filtered > FilteredEnough) filtered++;
                }

                if (filtered < LeastFilteredHoles) faults.Add("코스 " + (course + 1) + ": 고양이의 길이 답을 거르는 홀이 " + filtered + "개다");
            }

            if (2 * many < holes) faults.Add("갈래가 다른 한 수가 둘 이상인 홀이 " + many + "/" + holes);
            return faults;
        }

        /// <summary>고양이의 길이 답을 거르는 홀이, 잰 홀이 있는 코스마다 충분한가. 둘 다 홀 번호다.</summary>
        public static bool HasEnoughPerCourse(List<int> measured, List<int> filtered)
        {
            return measured.TrueForAll(number => filtered.FindAll(other => CourseOf(other) == CourseOf(number)).Count >= LeastFilteredHoles);
        }

        private static int CourseOf(int number)
        {
            return (number - 1) / CourseLength;
        }

        private static string Text(double value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static double MostHumanOf(int number)
        {
            return Array.IndexOf(OpenAbove, number) >= 0 ? 100.0 : MostHuman[(number - 1) / CourseLength];
        }
    }
}
