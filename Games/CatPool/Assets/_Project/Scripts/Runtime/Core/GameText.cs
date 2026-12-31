namespace CatGames.CatPool.Core
{
    /// <summary>화면 문구와 글꼴의 표 이름, 그리고 코드와 빌더가 함께 쓰는 키. 지금 언어는 패키지의 LocalizationSettings.SelectedLocale 이 전부다 (여기에 상태를 두지 않는다).</summary>
    public static class GameText
    {
        /// <summary>화면 문구의 String Table Collection 이름.</summary>
        public const string TableName = "GameText";

        /// <summary>언어별 글꼴의 Asset Table Collection 이름.</summary>
        public const string AssetTableName = "GameAssets";

        /// <summary>글꼴 표의 키.</summary>
        public const string FontKey = "font.ui";

        public const string TitleName = "title.name";
        public const string TitleStart = "title.start";
        public const string GameBack = "game.back";
        public const string GameWon = "game.won";
        public const string GameLost = "game.lost";
        public const string ProtoSound = "proto.sound";

        /// <summary>하던 판으로 돌아가기와, 세 번 이어 진 시각을 두고 가기.</summary>
        public const string NightResume = "night.resume";
        public const string NightSkip = "night.skip";

        /// <summary>칠판의 한 줄 (허브 §8.2). 키는 이 머리에 상대 글의 이름 뒤에 붙은 시각을 이은 것이고, 빌더가 RivalAsset 에 적어 둔다.</summary>
        public const string BoardPrefix = "board.";
        public const string BoardNine = BoardPrefix + "nine";
        public const string BoardTen = BoardPrefix + "ten";
        public const string BoardEleven = BoardPrefix + "eleven";
        public const string BoardTwelve = BoardPrefix + "twelve";
        public const string BoardOne = BoardPrefix + "one";
        public const string BoardTwo = BoardPrefix + "two";
        public const string BoardThree = BoardPrefix + "three";
        public const string BoardFour = BoardPrefix + "four";
        public const string BoardFive = BoardPrefix + "five";
        public const string BoardSix = BoardPrefix + "six";

        /// <summary>상대가 먼저 치는 까닭. 상대의 첫 샷까지 위의 한 줄 대신 적힌다.</summary>
        public const string BoardRivalFirst = "board.rival-first";

        /// <summary>바로 넣어 한 번 더 치게 된 때와, 바로 넣고도 흰 공을 잃은 때 위의 한 줄 대신 잠깐 적힌다.</summary>
        public const string BoardAgain = "board.again";
        public const string BoardAgainLost = "board.again-lost";

        /// <summary>두 번째로 바로 넣고 차례가 끝난 까닭과, 잃은 것 없이 떨어진 흰 공이 어떻게 되는지.</summary>
        public const string BoardTurnSpent = "board.turn-spent";
        public const string BoardCueSpared = "board.cue-spared";

        /// <summary>첫 판에서 그 순간이 처음 올 때 한 번만 하는 말.</summary>
        public const string TipWhySit = "tip.why-sit";
        public const string TipHoldToSee = "tip.hold-to-see";

        /// <summary>자리를 고르는 동안 세기 띠의 자리에 서는 안내.</summary>
        public const string SeatPrompt = "seat.prompt";
    }
}
