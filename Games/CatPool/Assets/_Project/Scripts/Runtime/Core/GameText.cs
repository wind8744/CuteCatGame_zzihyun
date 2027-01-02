using UnityEngine.Localization.Settings;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;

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

        /// <summary>글꼴 표에 함께 있는 로고의 키. 이름은 그림에만 있다.</summary>
        public const string LogoKey = "art.logo";

        /// <summary>두 언어의 코드.</summary>
        public const string Korean = "ko";
        public const string English = "en";

        public const string TitleStart = "title.start";

        /// <summary>하던 판. {0} 이 시각, {1} 과 {2} 가 나와 상대의 점수다.</summary>
        public const string TitleGoing = "title.going";

        /// <summary>꾸미기 (허브 §10.3). 고를 것의 이름은 NameOf 로 찾는다. 얻는 법의 {0} 은 시각이나 풀어야 할 수, {1} 은 지금까지 푼 수다.</summary>
        public const string LooksPrefix = "looks.";
        public const string LooksTitle = LooksPrefix + "title";
        public const string LooksFur = LooksPrefix + "fur";
        public const string LooksChalk = LooksPrefix + "chalk";
        public const string LooksCloth = LooksPrefix + "cloth";
        public const string LooksByHour = LooksPrefix + "by-hour";
        public const string LooksByEnding = LooksPrefix + "by-ending";
        public const string LooksByShots = LooksPrefix + "by-shots";

        /// <summary>설정 (허브 §16).</summary>
        public const string SettingsPrefix = "settings.";
        public const string SettingsTitle = SettingsPrefix + "title";
        public const string SettingsLanguage = SettingsPrefix + "language";
        public const string SettingsMusic = SettingsPrefix + "music";
        public const string SettingsEffects = SettingsPrefix + "effects";
        public const string SettingsVibration = SettingsPrefix + "vibration";
        public const string SettingsCalm = SettingsPrefix + "calm";
        public const string SettingsLeftHand = SettingsPrefix + "left-hand";
        public const string SettingsFineAim = SettingsPrefix + "fine-aim";
        public const string SettingsAlwaysFast = SettingsPrefix + "always-fast";
        public const string SettingsCredits = SettingsPrefix + "credits";
        public const string CreditsTitle = "credits.title";
        public const string GameWon = "game.won";
        public const string GameLost = "game.lost";

        /// <summary>벽시계 (판 고르기). 고양이의 이름은 CatOf 로 찾는다.</summary>
        public const string CatPrefix = "cat.";
        public const string ClockPlay = "clock.play";
        public const string ClockHard = "clock.hard";
        public const string ClockHardLine = "clock.hard-line";
        public const string ClockTarget = "clock.target";
        public const string ClockShorter = "clock.reach-shorter";
        public const string ClockLonger = "clock.reach-longer";
        public const string ClockSame = "clock.reach-same";

        /// <summary>아직 안 열린 시각을 눌렀다. {0} 이 지금 시각이다.</summary>
        public const string ClockClosed = "clock.closed";

        /// <summary>하던 판을 접을까. {0} 이 그 시각이다.</summary>
        public const string FoldAsk = "fold.ask";
        public const string FoldCost = "fold.cost";
        public const string FoldYes = "fold.yes";
        public const string FoldNo = "fold.no";

        /// <summary>판이 끝난 뒤의 단추.</summary>
        public const string ResultNext = "result.next";
        public const string ResultAgain = "result.again";
        public const string ResultClock = "result.clock";

        /// <summary>한 수의 한 줄. 이 머리에 그 판의 시각을 잇는다.</summary>
        public const string LessonPrefix = "lesson.";
        public const string LessonSolved = LessonPrefix + "solved";
        public const string LessonSkip = LessonPrefix + "skip";
        public const string LessonMouseHole = LessonPrefix + "mouse-hole";

        /// <summary>색 공이 떨어졌는데 못 푼 까닭 (OneShotMiss). 다음 샷까지 칠판에 있다.</summary>
        public const string MissPrefix = "miss.";
        public const string MissCue = MissPrefix + "cue";
        public const string MissRival = MissPrefix + "rival";
        public const string MissOne = MissPrefix + "one";

        /// <summary>못 푼 뒤 자리가 그대로라는 말과, 힌트가 처음 나올 때의 말.</summary>
        public const string LessonSeatStays = LessonPrefix + "seat-stays";
        public const string HintSeat = "hint.seat";
        public const string HintMore = "hint.more";
        public const string HintAim = "hint.aim";

        /// <summary>한 수의 목록과 달력 (허브 §9). 묶음의 이름은 KindOf 로 찾는다.</summary>
        public const string ShelfPrefix = "shelf.";
        public const string ShelfTitle = ShelfPrefix + "title";
        public const string ShelfToday = ShelfPrefix + "today";

        /// <summary>오늘 것을 풀었을 때 이름의 자리에 서는 글과, 오늘 것이 열린 날. {0} 이 그 날짜 (DateTime) 다.</summary>
        public const string ShelfTodaySolved = ShelfPrefix + "today-solved";
        public const string ShelfOpened = ShelfPrefix + "opened";
        public const string ShelfAgain = ShelfPrefix + "again";

        /// <summary>안 열린 문제를 눌렀다. {0} 이 열리는 시각, {1} 이 지금 시각이다.</summary>
        public const string ShelfClosed = ShelfPrefix + "closed";

        /// <summary>한 수를 푼 뒤의 단추.</summary>
        public const string ShelfNext = ShelfPrefix + "next";
        public const string ShelfList = ShelfPrefix + "list";

        /// <summary>아직 안 열린 묶음. {0} 이 열리는 시각이다.</summary>
        public const string ShelfLocked = ShelfPrefix + "locked";

        /// <summary>월요일부터의 한 글자씩을 이어 적은 것.</summary>
        public const string ShelfWeekdays = ShelfPrefix + "weekdays";

        /// <summary>사장님의 두 줄 (허브 §10.2) 과 크레딧.</summary>
        public const string EndingFirst = "ending.first";
        public const string EndingSecond = "ending.second";
        public const string CreditsTagline = "credits.tagline";
        public const string CreditsBody = "credits.body";
        public const string CreditsDone = "credits.done";

        /// <summary>저장에 생긴 일 (허브 §17).</summary>
        public const string SaveFailed = "save.failed";
        public const string SaveUsedBackup = "save.used-backup";
        public const string SaveDamaged = "save.damaged";
        public const string SaveNewer = "save.newer";
        public const string SaveMatchLost = "save.match-lost";

        /// <summary>판이 끝난 뒤의 한 줄 (MatchTale). 고양이의 줄은 TaleOf 로 찾는다.</summary>
        public const string TalePrefix = "tale.";
        public const string TaleLeftOpen = TalePrefix + "left-open";
        public const string TaleStayed = TalePrefix + "stayed";
        public const string TaleCueFell = TalePrefix + "cue-fell";
        public const string TaleGifts = TalePrefix + "gifts";
        public const string TaleNothing = TalePrefix + "nothing";
        public const string TaleWasAhead = TalePrefix + "was-ahead";
        public const string TaleOneShort = TalePrefix + "one-short";
        public const string TaleHardWon = TalePrefix + "hard-won";
        public const string TaleTurned = TalePrefix + "turned";
        public const string TaleShutOut = TalePrefix + "shut-out";
        public const string TaleAllPaw = TalePrefix + "all-paw";
        public const string TaleNoPaw = TalePrefix + "no-paw";
        public const string TaleMouseHole = TalePrefix + "mouse-hole";
        public const string TaleByOne = TalePrefix + "by-one";
        public const string TaleShort = TalePrefix + "short";
        public const string TaleLong = TalePrefix + "long";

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

        /// <summary>같은 일을 상대가 했을 때. 한 번 더의 줄은 상대가 이미 친 뒤에도, 내 차례에도 참인 말이라 끝까지 읽게 둔다.</summary>
        public const string BoardRivalAgain = "board.rival-again";
        public const string BoardRivalAgainLost = "board.rival-again-lost";
        public const string BoardRivalTurnSpent = "board.rival-turn-spent";

        /// <summary>첫 판에서 그 순간이 처음 올 때 한 번만 하는 말.</summary>
        public const string TipWhySit = "tip.why-sit";
        public const string TipHoldToSee = "tip.hold-to-see";
        public const string TipFillSlots = "tip.fill-slots";

        /// <summary>고양이가 앉으면 무슨 일을 하나. 9시와 10시에 한 번씩, 둘이서는 판마다 편마다 한 번 말한다.</summary>
        public const string TipSitRule = "tip.sit-rule";

        /// <summary>내가 겨눌 때 하는 두 말: 바로 넣으면 (저쪽도) 한 번 더 친다, 내 고양이도 센 공은 튕긴다.</summary>
        public const string TipShootAgain = "tip.shoot-again";
        public const string TipHardBall = "tip.hard-ball";

        /// <summary>자리를 고르는 동안 세기 띠의 자리에 서는 안내.</summary>
        public const string SeatPrompt = "seat.prompt";

        // 옆 당구대 (M2 §5.9). 샷 뒤의 한 줄은 왜 점수가 아니었는지를 꼭 말한다.
        public const string CaromPrefix = "carom.";
        public const string CaromMochi = CaromPrefix + "mochi";
        public const string CaromNabi = CaromPrefix + "nabi";
        public const string CaromKkamiFour = CaromPrefix + "kkami-four";
        public const string CaromKkamiThree = CaromPrefix + "kkami-three";
        public const string CaromThree = CaromPrefix + "three-cushions";
        public const string CaromPoint = CaromPrefix + "point";
        public const string CaromNoBall = CaromPrefix + "no-ball";
        public const string CaromOneBall = CaromPrefix + "one-ball";
        public const string CaromRivalBall = CaromPrefix + "rival-ball";
        public const string CaromHeldBall = CaromPrefix + "held-ball";
        public const string CaromShort1 = CaromPrefix + "short-1";
        public const string CaromShort2 = CaromPrefix + "short-2";
        public const string CaromShort3 = CaromPrefix + "short-3";

        /// <summary>세기만 조금 더 셌으면 점수였다 (정말 굴려 본 결과).</summary>
        public const string CaromSoft = CaromPrefix + "soft";

        /// <summary>사구에서 공이 처음 끌려올 때 한 번.</summary>
        public const string CaromPulled = CaromPrefix + "pulled";

        // 같은 일을 저쪽이 했을 때. 누구의 일인지가 줄의 첫 낱말이다.
        public const string CaromRivalPoint = CaromPrefix + "rival-point";
        public const string CaromRivalNoBall = CaromPrefix + "rival-no-ball";
        public const string CaromRivalOneBall = CaromPrefix + "rival-one-ball";
        public const string CaromRivalMyBall = CaromPrefix + "rival-my-ball";
        public const string CaromRivalHeldBall = CaromPrefix + "rival-held-ball";
        public const string CaromRivalShort1 = CaromPrefix + "rival-short-1";
        public const string CaromRivalShort2 = CaromPrefix + "rival-short-2";
        public const string CaromRivalShort3 = CaromPrefix + "rival-short-3";

        // 연습 여섯의 줄 (M2 §5.8)
        public const string CaromFour1 = CaromPrefix + "lesson-four1";
        public const string CaromFour2 = CaromPrefix + "lesson-four2";
        public const string CaromFour3 = CaromPrefix + "lesson-four3";
        public const string CaromThree1 = CaromPrefix + "lesson-three1";
        public const string CaromThree2 = CaromPrefix + "lesson-three2";
        public const string CaromThree3 = CaromPrefix + "lesson-three3";

        /// <summary>그 놀이의 연습이 끝나고 모찌와의 첫 판이 열리기 전.</summary>
        public const string CaromReady = CaromPrefix + "ready";
        public const string CaromSeat = CaromPrefix + "seat";

        /// <summary>타이틀의 단추와 구슬판 (M2 §5.1, §5.2). 놀이와 칸의 이름은 NameOf 와 CaromStepOf 로 찾는다.</summary>
        public const string CaromTitle = CaromPrefix + "title";
        public const string CaromGames = CaromPrefix + "games";

        /// <summary>하던 판. {0} 이 놀이, {1} 과 {2} 가 점수다.</summary>
        public const string CaromGoing = CaromPrefix + "going";
        public const string CaromDuoGoing = CaromPrefix + "duo-going";

        /// <summary>고른 칸의 목표. {0} 이 상대, {1} 이 상대의 목표, {2} 가 내 목표다.</summary>
        public const string CaromTerms = CaromPrefix + "terms";

        /// <summary>삼구의 목표. CaromTerms 에 쿠션의 수 {3} 이 더 있다.</summary>
        public const string CaromTermsCushions = CaromPrefix + "termsCushions";

        /// <summary>칸의 이름 {0} 과, 그 놀이에서 가장 길게 이어 낸 점수 {1}.</summary>
        public const string CaromLongest = CaromPrefix + "longest";
        public const string CaromClosed = CaromPrefix + "closed";
        public const string CaromLessons = CaromPrefix + "lessons";
        public const string CaromBeads = CaromPrefix + "beads";
        public const string CaromNext = CaromPrefix + "next";

        /// <summary>하던 판을 접을까. {0} 이 놀이다.</summary>
        public const string CaromFold = CaromPrefix + "fold";

        /// <summary>둘이서: 편마다의 목표와, 친 쪽의 것이 아닌 공을 건드린 까닭.</summary>
        public const string CaromTarget = CaromPrefix + "target";
        public const string CaromOtherBall = CaromPrefix + "other-ball";

        // 당점의 한 낱말
        public const string TipCentre = CaromPrefix + "tip-centre";
        public const string TipFollow = CaromPrefix + "tip-follow";
        public const string TipDraw = CaromPrefix + "tip-draw";
        public const string TipLeft = CaromPrefix + "tip-left";
        public const string TipRight = CaromPrefix + "tip-right";

        /// <summary>둘이서 (허브 §10.3). 사람을 "나" 와 "저쪽" 으로 부르지 않고 편의 표시 (주황 점, 파란 세모) 로 부른다. 편마다 다른 글은 아래의 셋으로 찾는다.</summary>
        public const string DuoPrefix = "duo.";
        public const string DuoTitle = DuoPrefix + "title";
        public const string DuoSolo = DuoPrefix + "solo";
        public const string DuoLine = DuoPrefix + "line";
        public const string DuoReach = DuoPrefix + "reach";
        public const string DuoAfter = DuoPrefix + "after";

        /// <summary>둘이서 하던 판. {0} 이 시각, {1} 과 {2} 가 주황 점과 파란 세모의 점수다.</summary>
        public const string DuoGoing = DuoPrefix + "going";

        /// <summary>폰을 받을 편에게 하는 말.</summary>
        public static string DuoPassOf(int side) => DuoPrefix + "pass-" + side;

        /// <summary>자리를 고르는 편에게 하는 말.</summary>
        public static string DuoSeatOf(int side) => DuoPrefix + "seat-" + side;

        /// <summary>옆 당구대에서 자리를 고르는 편에게 하는 말.</summary>
        public static string CaromSeatOf(int side) => CaromPrefix + "duo-seat-" + side;

        /// <summary>그 편이 이겼다.</summary>
        public static string DuoWonOf(int side) => DuoPrefix + "won-" + side;

        /// <summary>한 수가 묻는 것의 이름.</summary>
        public static string KindOf(OneShotKind kind) => ShelfPrefix + "kind-" + (int)kind;

        public static string NameOf(CaromGame game) => CaromPrefix + "game-" + (int)game;

        /// <summary>구슬판의 칸의 이름: 한 점 받고, 똑같이, 한 점 접어 주고.</summary>
        public static string CaromStepOf(int step) => CaromPrefix + "step-" + step;

        /// <summary>삼구의 쿠션 수 (둘, 셋).</summary>
        public static string CushionsOf(int cushions) => CaromPrefix + "cushions-" + cushions;

        public static string NameOf(FurChoice fur) => LooksFur + "-" + (int)fur;

        public static string NameOf(ChalkChoice chalk) => LooksChalk + "-" + (int)chalk;

        public static string NameOf(ClothChoice cloth) => LooksCloth + "-" + (int)cloth;

        public static string CatOf(string cat) => CatPrefix + cat.ToLowerInvariant();

        /// <summary>그 고양이와의 판이 끝난 뒤의 줄. number 는 1 이나 2 다.</summary>
        public static string TaleOf(string cat, bool isWon, int number) => TalePrefix + cat.ToLowerInvariant() + (isWon ? ".won" : ".lost") + number;

        /// <summary>지금 언어의 글. 할당하므로 치는 동안 부르지 않는다.</summary>
        public static string Find(string key) => LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
    }
}
