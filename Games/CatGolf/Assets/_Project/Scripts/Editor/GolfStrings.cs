using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.Core.Localization.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>GameText 표의 키와 글. 화면 문구는 표가 원천이라 빠진 키만 더하고, 게임과 홀의 이름, 규칙서의 조문은 GameName 과 홀의 글과 Rulebook.txt 가 원천이라 표를 거기에 맞춘다.</summary>
    internal static class GolfStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        public const string TitleName = "title.name";
        public const string TitleStart = "title.start";
        public const string PauseResume = "pause.resume";
        public const string PauseRestart = "pause.restart";
        public const string PauseTitle = "pause.title";

        private const char Column = '|';
        private const char Comment = '#';
        private const int ColumnCount = 3;

        /// <summary>화면 문구의 시작 글.</summary>
        public static TextLine[] Lines()
        {
            return new[]
            {
                Line(TitleStart, "시작", "Start"),
                Line(PauseResume, "계속", "Resume"),
                Line(PauseRestart, "다시", "Restart"),
                Line(PauseTitle, "타이틀로", "Title"),
                Line(GameText.Score(ScoreName.Ace), "홀인원", "Hole in One"),
                Line(GameText.Score(ScoreName.Eagle), "이글", "Eagle"),
                Line(GameText.Score(ScoreName.Birdie), "버디", "Birdie"),
                Line(GameText.Score(ScoreName.Par), "파", "Par"),
                Line(GameText.Score(ScoreName.Bogey), "보기", "Bogey"),
                Line(GameText.Score(ScoreName.Done), "넣었다", "In the Cup"),
            };
        }

        /// <summary>표 밖에 원천이 있는 이름들.</summary>
        public static TextLine[] Names()
        {
            IEnumerable<TextLine> holes = HoleSource.ReadAll().Select(hole => Line(GameText.HoleName(hole.Number), hole.Korean, hole.English));
            return holes.Prepend(Line(TitleName, GameName.Korean, GameName.English)).Concat(Rules()).ToArray();
        }

        // 홀마다 한 조. 번호가 빠지거나 겹치면 던진다.
        private static List<TextLine> Rules()
        {
            var rules = new List<TextLine>();
            foreach (string line in File.ReadAllLines(GolfPaths.Rulebook))
            {
                if (line.Length == 0 || line[0] == Comment) continue;
                string[] columns = line.Split(Column);
                int number = HoleNumbers.First + rules.Count;
                if (columns.Length != ColumnCount || int.Parse(columns[0]) != number) throw new InvalidDataException("규칙서의 " + number + "조가 있을 자리다: " + line);
                rules.Add(Line(GameText.Rule(number), columns[1].Trim(), columns[2].Trim()));
            }

            if (rules.Count != HoleNumbers.Last) throw new InvalidDataException("규칙서가 " + rules.Count + "조뿐이다");
            return rules;
        }

        private static TextLine Line(string key, string korean, string english)
        {
            return new TextLine(key, (KoreanCode, korean), (EnglishCode, english));
        }
    }
}
