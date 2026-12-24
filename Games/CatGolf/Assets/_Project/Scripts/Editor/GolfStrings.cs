using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core.Localization.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>GameText 표의 키와 글. 화면 문구는 표가 원천이라 빠진 키만 더하고, 게임과 홀의 이름, 규칙서의 조문은 GameName 과 홀의 글과 Rulebook.txt 가 원천이라 표를 거기에 맞춘다.</summary>
    internal static class GolfStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        public const string TitleName = "title.name";
        public const string TitleSettings = "title.settings";
        public const string TitleBook = "title.book";
        public const string TitleDaily = "title.daily";
        public const string PauseResume = "pause.resume";
        public const string PauseRestart = "pause.restart";
        public const string PauseTitle = "pause.title";
        public const string HudLater = "hud.later";
        public const string FurTitle = "fur.title";
        public const string DailyPlay = "daily.play";
        public const string BookLicenses = "book.licenses";
        public const string EndingFirst = "ending.first";
        public const string EndingSecond = "ending.second";
        public const string EndingAgain = "ending.again";

        public const string SettingLanguage = "settings.language";
        public const string SettingMusic = "settings.music";
        public const string SettingEffects = "settings.effects";
        public const string SettingVibration = "settings.vibration";
        public const string SettingCalm = "settings.calm";
        public const string SettingLeftHand = "settings.lefthand";
        public const string SettingPull = "settings.pull";
        public const string SettingAutoSlow = "settings.autoslow";
        public const string SettingSlower = "settings.slower";
        public const string SettingGhost = "settings.ghost";

        // 크레딧의 항목과 라이선스는 허브 §19 의 표와 같다
        private const string PictureLicenses = "Animagine XL 4.0\nCreativeML Open RAIL++-M\n\nControlNet, IP-Adapter\nApache License 2.0";
        private const string FontLicenses = "Jua\nCopyright 2018 The Jua Project Authors\n\nFredoka One\nCopyright 2010 The Fredoka Project Authors\n\nLiberation Sans\nCopyright 2010 Google, 2012 Red Hat\n\nSIL Open Font License 1.1\n\nJson.NET, SmartFormat\nMIT License";
        private const string CreditPicturesKorean = "고양이의 자세는 아래의 모델로 그리고 손보았다.\n\n" + PictureLicenses + "\n\n홀과 공, 책과 단추는 코드로 그렸다.";
        private const string CreditPicturesEnglish = "The cats' poses were drawn with these models, then touched up.\n\n" + PictureLicenses + "\n\nHoles, balls, books and buttons were drawn by code.";
        private const string CreditSoundsKorean = "소리와 고양이의 목소리와 음악은 코드로 만들었다.\n\n" + FontLicenses;
        private const string CreditSoundsEnglish = "The sounds, the cat's voice and the music were made by code.\n\n" + FontLicenses;

        private const char Column = '|';
        private const char Comment = '#';
        private const int ColumnCount = 3;

        /// <summary>화면 문구의 시작 글.</summary>
        public static TextLine[] Lines()
        {
            return new[]
            {
                Line(GameText.TitleStart, "시작", "Start"),
                Line(TitleSettings, "설정", "Settings"),
                Line(TitleBook, "규칙서", "Rulebook"),
                Line(TitleDaily, "오늘의 홀", "Today's Hole"),
                Line(PauseResume, "계속", "Resume"),
                Line(PauseRestart, "다시", "Restart"),
                Line(PauseTitle, "타이틀로", "Title"),
                Line(GameText.Score(ScoreName.Ace), "홀인원", "Hole in One"),
                Line(GameText.Score(ScoreName.Eagle), "이글", "Eagle"),
                Line(GameText.Score(ScoreName.Birdie), "버디", "Birdie"),
                Line(GameText.Score(ScoreName.Par), "파", "Par"),
                Line(GameText.Score(ScoreName.Bogey), "보기", "Bogey"),
                Line(GameText.Score(ScoreName.Done), "넣었다", "In the Cup"),
                Line(HudLater, "이 홀은 나중에", "Skip for Now"),
                Line(FurTitle, "어떤 고양이?", "Which cat?"),
                Line(GameText.NewsBest, "새 기록 {0}타", "New best: {0}"),
                Line(GameText.NewsBall, "새 공: {0}", "New ball: {0}"),
                Line(GameText.NewsRule, "규칙서에 부칙이 늘었다", "New addendum in the rulebook"),
                Line(GameText.NewsDaily, "오늘의 홀이 열렸다", "Today's Hole is open"),
                Line(GameText.SaveFailed, "저장하지 못했다. 기기에 자리가 모자란 듯하니 조금 비워 보자.", "Couldn't save. Your device may be full. Try freeing up some space."),
                Line(GameText.SaveUsedBackup, "마지막 저장을 읽지 못했다. 바로 앞의 저장에서 잇는다.", "Couldn't read the last save. Going on from the one before."),
                Line(GameText.SaveDamaged, "저장을 다 읽지 못했다. 원본은 지우지 않았다.", "Couldn't read all of the save. The original file is kept."),
                Line(GameText.SaveNewer, "더 새 버전의 저장이라 읽지 못했다. 게임을 업데이트하자.", "This save is from a newer version. Please update the game."),
                Line(SettingLanguage, "언어", "Language"),
                Line(SettingMusic, "음악", "Music"),
                Line(SettingEffects, "효과음", "Sounds"),
                Line(SettingVibration, "진동", "Vibration"),
                Line(SettingCalm, "흔들림 줄이기", "Less motion"),
                Line(SettingLeftHand, "왼손으로 하기", "Left-handed"),
                Line(SettingPull, "당긴 쪽으로 치기", "Ball goes where I pull"),
                Line(SettingAutoSlow, "덮칠 때 저절로 느려지기", "Auto slow-mo for pounces"),
                Line(SettingSlower, "덮칠 때 더 느리게", "Extra slow-mo for pounces"),
                Line(SettingGhost, "어제의 나 (가장 잘한 판)", "Ghost of my best"),
                Line(GameText.DateForm, "M월 d일", "MMMM d"),
                Line(GameText.DateLine, "{0}의 홀", "{0}"),
                Line(GameText.DailyDone, "오늘 {1}번 만에 넣었다.\n가장 적게 {0}타", "In on try {1}.\nBest: {0}"),
                Line(GameText.DailyTried, "오늘 {0}번 해 봄", "Tries today: {0}"),
                Line(GameText.DailyFresh, "아직 안 해 본 홀", "Not played yet"),
                Line(DailyPlay, "하러 가기", "Play"),
                Line(GameText.BookStamps, "도장 {0}/{1}", "Stamps {0}/{1}"),
                Line(GameText.BookRules, "조문", "Rules"),
                Line(GameText.BookExtras, "부칙", "Addenda"),
                Line(GameText.BookBalls, "공", "Balls"),
                Line(GameText.BookCredits, "만든 것들", "Credits"),
                Line(BookLicenses, "라이선스 전문", "Full licenses"),
                Line(GameText.BookLicensePage, "라이선스 {0}/{1}", "Licenses {0}/{1}"),
                Line(GameText.BookUnwritten, "아직 쓰지 않은 조문", "Not written yet"),
                Line(GameText.BookArticle, "제{0}조", "Art. {0}"),
                Line(GameText.BookExtra, "부칙 {0}", "Add. {0}"),
                Line(GameText.BallOwned, "누르면 이 공으로 친다. 구르는 것은 모두 같다.", "Tap a ball to play with it. They all roll the same."),
                Line(GameText.BallNext, "도장 {0}개를 더 모으거나 코스를 하나 마치면 나온다.", "Stamps to go: {0}. Or finish a course."),
                Line(GameText.BallNextStamps, "도장 {0}개를 더 모으면 나온다.", "Stamps to go: {0}."),
                Line(GameText.BallNextCourse, "코스를 하나 마치면 나온다.", "Finish a course."),
                Line(GameText.BallLater, "앞의 공이 나온 다음에 나온다.", "It comes after the balls before it."),
                Line(GameText.BallGolf, "마지막 홀 뒤에 집사가 준다.", "The human gives it to you after the last hole."),
                Line(GameText.BallMoon, "발바닥 도장을 홀마다 모으면 나온다 ({0}/{1}).", "Collect the paw stamp on every hole ({0}/{1})."),
                Line(GameText.Ball(BallKind.Bell), "방울공", "Bell Ball"),
                Line(GameText.Ball(BallKind.Yarn), "털실공", "Yarn Ball"),
                Line(GameText.Ball(BallKind.PingPong), "탁구공", "Ping-Pong"),
                Line(GameText.Ball(BallKind.Walnut), "호두", "Walnut"),
                Line(GameText.Ball(BallKind.Tomato), "방울토마토", "Cherry Tomato"),
                Line(GameText.Ball(BallKind.Foil), "은박 뭉치", "Foil Ball"),
                Line(GameText.Ball(BallKind.Mouse), "쥐 인형", "Toy Mouse"),
                Line(GameText.Ball(BallKind.BottleCap), "병뚜껑", "Bottle Cap"),
                Line(GameText.Ball(BallKind.Acorn), "도토리", "Acorn"),
                Line(GameText.Ball(BallKind.Snowball), "눈송이 공", "Snowball"),
                Line(GameText.Ball(BallKind.Golf), "골프공", "Golf Ball"),
                Line(GameText.Ball(BallKind.Moon), "달", "The Moon"),
                Line(GameText.Course(0), "거실", "The Living Room"),
                Line(GameText.Course(1), "마당", "The Backyard"),
                Line(GameText.Course(2), "골목", "The Alley"),
                Line(GameText.Course(3), "새벽의 골프장", "The Great Lawn"),
                Line(GameText.Extra(RuleExtra.FirstDaily), "내일도 한다.", "Again tomorrow."),
                Line(GameText.Extra(RuleExtra.FirstSplash), "젖은 것은 공이다. 고양이는 젖은 적이 없다.", "The ball got wet. The cat has never been wet."),
                Line(GameText.Extra(RuleExtra.EighthStroke), "세는 것은 사람이 하는 일이다.", "Counting is a human habit."),
                Line(GameText.Extra(RuleExtra.EveryStamp), "규칙을 다 지킨 고양이는 규칙서 위에 앉아도 된다.", "A cat who has kept every rule may sit on the rulebook."),
                Line(GameText.Story(StoryPage.Start), "토요일. 집사는 오늘도 긴 가방을 메고 나갔다. 어디로 가는지는 아무도 모른다.", "Saturday. The long bag has left the house again. Nobody knows where it goes."),
                Line(GameText.Story(StoryPage.AfterLiving), "공이 나갔다. 따라가 보는 수밖에 없다.", "The ball has left. There is no choice but to follow."),
                Line(GameText.Story(StoryPage.AfterBackyard), "공은 서지 않았다. 그러므로 고양이도 서지 않았다.", "The ball did not stop. Therefore, neither did the cat."),
                Line(GameText.Story(StoryPage.AfterAlley), "길 끝에 풀밭이 있었다. 구멍마다 깃털이 꽂혀 있었다. 고양이를 위한 곳이 분명했다.", "At the end of the road was a great lawn, with a feather in every hole. Clearly, it was built for cats."),
                Line(EndingFirst, "제36조. 넣으면, 다시 굴려 준다.", "Article 36. Put it in, and they roll it back to you."),
                Line(EndingSecond, "그래서 넣는다.", "That is why."),
                Line(EndingAgain, "마지막 장면 다시 보기", "See the last scene again"),
                Line(GameText.Credit(0, true), "고양이 골프 규칙서", "The Rules of Cat Golf"),
                Line(GameText.Credit(0, false), "만든 곳\nCat Games", "Made by\nCat Games"),
                Line(GameText.Credit(1, true), "그림", "Pictures"),
                Line(GameText.Credit(1, false), CreditPicturesKorean, CreditPicturesEnglish),
                Line(GameText.Credit(2, true), "소리와 글꼴", "Sounds and Fonts"),
                Line(GameText.Credit(2, false), CreditSoundsKorean, CreditSoundsEnglish),
                Line(GameText.Credit(3, true), "끝", "The End"),
                Line(GameText.Credit(3, false), "함께 걸어 줘서 고맙다.\n공은 아직 여기 있다.", "Thank you for walking along.\nThe ball is still here."),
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
