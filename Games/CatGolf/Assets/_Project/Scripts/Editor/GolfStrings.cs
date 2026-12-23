using System.Collections.Generic;
using System.Linq;
using CatGames.CatGolf.Core;
using CatGames.Core.Localization.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>GameText 표의 키와 글. 화면 문구는 표가 원천이라 빠진 키만 더하고, 게임과 홀의 이름은 GameName 과 홀의 글이 원천이라 표를 거기에 맞춘다.</summary>
    internal static class GolfStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        public const string TitleName = "title.name";
        public const string TitleStart = "title.start";

        /// <summary>화면 문구의 시작 글.</summary>
        public static TextLine[] Lines()
        {
            return new[] { Line(TitleStart, "시작", "Start") };
        }

        /// <summary>표 밖에 원천이 있는 이름들.</summary>
        public static TextLine[] Names()
        {
            IEnumerable<TextLine> holes = HoleSource.ReadAll().Select(hole => Line(GameText.HoleName(hole.Number), hole.Korean, hole.English));
            return holes.Prepend(Line(TitleName, GameName.Korean, GameName.English)).ToArray();
        }

        private static TextLine Line(string key, string korean, string english)
        {
            return new TextLine(key, (KoreanCode, korean), (EnglishCode, english));
        }
    }
}
