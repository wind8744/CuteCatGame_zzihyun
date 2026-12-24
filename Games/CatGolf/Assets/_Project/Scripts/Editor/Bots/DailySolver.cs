using System;
using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>오늘의 홀 하나를 푼다: 홀의 보고에, 바탕 홀을 아는 사람의 첫 톡이 아직 통하는지를 더 잰다.</summary>
    public static class DailySolver
    {
        // 바탕 홀에서 기억하는 답의 수
        private const int Remembered = 3;

        /// <summary>바탕 방의 글로 변형을 푼다.</summary>
        public static HoleReport Solve(DailyHole hole, string roomText, ShotTuning tuning, ReportOptions options)
        {
            HoleReport report = HoleReport.Solve(hole.Name, roomText, tuning, options, hole.Variant.Apply);
            List<AceAnswer> answers = AnswersOf(HoleText.Parse(roomText), tuning);
            if (answers.Count == 0) return report;
            var field = new Field(hole.Variant.Apply(HoleText.Parse(roomText)), tuning);
            var map = new WalkMap(field);
            report.OldTap = OldTapOf(answers, hole.Variant, new AceSearch(field, map, BotNoise.Human, new DropTable(field, map)));
            return report;
        }

        /// <summary>바탕 홀의 답 셋. 한 타의 길이 없는 긴 홀은 비어 있다.</summary>
        public static List<AceAnswer> AnswersOf(HoleData room, ShotTuning tuning)
        {
            var field = new Field(room, tuning);
            var map = new WalkMap(field);
            var search = new AceSearch(field, map, BotNoise.Human, new DropTable(field, map));
            List<AceRoute> routes = search.FindRoutes(Remembered);
            if (routes.Count == 0 || routes[0].Chance < HoleReport.LongHoleChance) return new List<AceAnswer>();
            return routes.ConvertAll(search.AnswerOf);
        }

        /// <summary>바탕의 첫 톡 가운데 이 변형에서 가장 잘 통하는 것의 비율 (0–1). 덮치기는 변형을 보고 새로 고른다.</summary>
        public static double OldTapOf(List<AceAnswer> answers, HoleVariant variant, AceSearch human)
        {
            double best = 0.0;
            foreach (AceAnswer answer in answers) best = Math.Max(best, human.Retap(variant.IsFlipped ? answer.Mirrored : answer));
            return best;
        }
    }
}
