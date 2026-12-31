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
                Line(GameText.NightResume, "이어 하기", "Continue"),
                Line(GameText.NightSkip, "다음 시간으로", "Next hour"),
                Line(GameText.BoardNine, "모찌는 앉으면 안 일어난다.", "Mochi sits down and stays down."),
                Line(GameText.BoardTen, "구멍 앞에 공을 남기면 모찌가 와서 먹는다.", "Mochi comes for balls left by a hole."),
                Line(GameText.BoardEleven, "나비는 시계 방향으로만 돈다.", "Nabi only goes clockwise."),
                Line(GameText.BoardTwelve, "까미는 제일 쉬운 구멍을 막는다. 둘째를 노리자.", "Kkami blocks your best hole. Try another."),
                Line(GameText.BoardOne, "모찌가 까미를 보고 배웠다.", "Mochi picked up tricks from Kkami."),
                Line(GameText.BoardTwo, "모찌가 난간에서 잔다.", "Mochi is asleep on the rail."),
                Line(GameText.BoardThree, "쥐구멍 마개가 빠졌다.", "The mouse hole lost its plug."),
                Line(GameText.BoardFour, "나비가 시계를 그만 봤다.", "Nabi stopped following the clock."),
                Line(GameText.BoardFive, "모찌도 나비도 잔다. 까미는 안 졸리다.", "Mochi and Nabi sleep. Kkami is awake."),
                Line(GameText.BoardSix, "창 속 고양이는 칠 공만 들킨다. 갈 곳은 숨긴다.", "You see its next ball, not where it goes."),
                Line(GameText.BoardRivalFirst, "지난 판은 내가 이겼다. 상대가 먼저 친다.", "I won the last game, so they go first."),
                Line(GameText.BoardAgain, "바로 넣었다! 한 번 더 친다.", "Straight in! One more shot."),
                Line(GameText.BoardAgainLost, "흰 공도 빠져서 한 번 더는 없다.", "The cue ball fell too, so no extra shot."),
                Line(GameText.BoardTurnSpent, "또 넣었다! 한 차례는 두 샷까지다.", "In again! A turn is two shots at most."),
                Line(GameText.BoardCueSpared, "흰 공은 점수가 아니다. 제자리로 돌아온다.", "The cue ball scores nothing. It returns."),
                Line(GameText.TipWhySit, "앉아서 막거나, 선에 닿은 공을 먹는다.", "Block a hole, or eat a ball on your line."),
                Line(GameText.TipHoldToSee, "꾹 눌러 보자. 상대가 어디로 칠지 보인다.", "Hold a hole to see their next shot."),
                Line(GameText.SeatPrompt, "앉을 구멍을 누르자.\n내 고양이를 누르면 그대로 있는다.", "Tap a hole to sit in it.\nTap your cat to stay."),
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
