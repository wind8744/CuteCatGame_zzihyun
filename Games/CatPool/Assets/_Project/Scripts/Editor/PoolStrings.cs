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
                Line(GameText.GameWon, "내가 이겼다!", "I won!"),
                Line(GameText.GameLost, "내가 졌다.", "I lost."),
                Line(GameText.ProtoSound, "공 소리", "Ball sound"),
                Line(GameText.BoardNine, "모찌는 앉으면 안 일어난다.", "Mochi sits down and stays down."),
                Line(GameText.BoardTen, "모찌는 앞발 닿는 공이 있어야 일어난다.", "Mochi only moves for a ball in reach."),
                Line(GameText.BoardEleven, "나비는 시계 방향으로만 돈다.", "Nabi only goes clockwise."),
                Line(GameText.BoardTwelve, "까미는 네가 노리는 구멍에 앉는다.", "Kkami sits where you are aiming."),
                Line(GameText.BoardSix, "창에 비친 고양이는 공이 아니라 나를 본다.", "The cat in the window watches you, not the balls."),
                Line(GameText.BoardRivalFirst, "지난 판은 내가 이겼다. 상대가 먼저 친다.", "I won the last game, so they go first."),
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
