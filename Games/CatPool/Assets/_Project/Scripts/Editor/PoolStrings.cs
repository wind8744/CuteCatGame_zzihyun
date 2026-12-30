using CatGames.CatPool.Core;
using CatGames.Core.Localization.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>GameText 표의 키와 글. 화면 문구는 표가 원천이라 빠진 키만 더하고, 게임의 이름은 GameName 이 원천이라 표를 거기에 맞춘다.</summary>
    internal static class PoolStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        /// <summary>화면 문구의 시작 글.</summary>
        public static TextLine[] Lines()
        {
            return new[]
            {
                Line(GameText.TitleStart, "시작", "Start"),
                Line(GameText.GameBack, "돌아가기", "Back"),
            };
        }

        /// <summary>원천이 표 밖에 있는 글.</summary>
        public static TextLine[] Names()
        {
            return new[] { Line(GameText.TitleName, GameName.Korean, GameName.English) };
        }

        private static TextLine Line(string key, string korean, string english)
        {
            return new TextLine(key, (KoreanCode, korean), (EnglishCode, english));
        }
    }
}
