using CatGames.CatPool.Core;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core.Localization.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>GameText 표의 키와 글. 화면 문구는 표가 원천이라 빠진 키만 더하고, 게임의 이름은 GameName 이 원천이라 표를 거기에 맞춘다.</summary>
    internal static class PoolStrings
    {
        public const string KoreanCode = GameText.Korean;
        public const string EnglishCode = GameText.English;

        // 받은 것과 그 라이선스의 이름. 전문은 설정에서 연다 (CreditsPages).
        private const string CreditsKorean = "만든 곳  Cat Games\n\n고양이의 자세를 그린 모델\nAnimagine XL 4.0\n(CreativeML Open RAIL++-M)\nControlNet, IP-Adapter (Apache 2.0)\n\n글꼴 (SIL Open Font License 1.1)\nJua, Fredoka One, Liberation Sans\n\n함께 쳐 줘서 고맙다.";
        private const string CreditsEnglish = "Made by  Cat Games\n\nCat poses drawn with\nAnimagine XL 4.0\n(CreativeML Open RAIL++-M)\nControlNet, IP-Adapter (Apache 2.0)\n\nFonts (SIL Open Font License 1.1)\nJua, Fredoka One, Liberation Sans\n\nThank you for playing along.";

        /// <summary>화면 문구의 시작 글.</summary>
        public static TextLine[] Lines()
        {
            return new[]
            {
                Line(GameText.TitleStart, "시작", "Start"),
                Line(GameText.TitleGoing, "{0}시 판  {1} : {2}", "{0}:00 game  {1} : {2}"),

                Line(GameText.LooksTitle, "꾸미기", "Looks"),
                Line(GameText.LooksFur, "털", "Fur"),
                Line(GameText.NameOf(FurChoice.Cheese), "치즈", "Orange tabby"),
                Line(GameText.NameOf(FurChoice.Tuxedo), "턱시도", "Tuxedo"),
                Line(GameText.NameOf(FurChoice.Grey), "회색", "Grey tabby"),
                Line(GameText.LooksChalk, "초크", "Chalk"),
                Line(GameText.NameOf(ChalkChoice.Blue), "파랑", "Blue"),
                Line(GameText.NameOf(ChalkChoice.Pink), "분홍", "Pink"),
                Line(GameText.NameOf(ChalkChoice.Orange), "주황", "Orange"),
                Line(GameText.NameOf(ChalkChoice.Yellow), "노랑", "Yellow"),
                Line(GameText.NameOf(ChalkChoice.White), "하양", "White"),
                Line(GameText.LooksCloth, "천", "Cloth"),
                Line(GameText.NameOf(ClothChoice.Green), "초록", "Green"),
                Line(GameText.NameOf(ClothChoice.Navy), "남색", "Navy"),
                Line(GameText.NameOf(ClothChoice.Brick), "벽돌색", "Brick"),
                Line(GameText.NameOf(ClothChoice.DawnViolet), "새벽 보라", "Dawn violet"),
                Line(GameText.LooksByHour, "{0}시 판을 이기면 얻는다.", "Win the {0}:00 game."),
                Line(GameText.LooksByEnding, "7시를 맞으면 얻는다.", "Make it to 7:00."),
                Line(GameText.LooksByShots, "한 수를 {0}개 풀면 얻는다. 지금 {1}개.", "Solve {0} shots. {1} so far."),

                Line(GameText.SettingsTitle, "설정", "Settings"),
                Line(GameText.SettingsLanguage, "언어", "Language"),
                Line(GameText.SettingsMusic, "음악", "Music"),
                Line(GameText.SettingsEffects, "효과음", "Sounds"),
                Line(GameText.SettingsVibration, "진동", "Vibration"),
                Line(GameText.SettingsCalm, "흔들림 줄이기", "Less motion"),
                Line(GameText.SettingsLeftHand, "띠를 왼쪽으로 당기기", "Pull the band left"),
                Line(GameText.SettingsFineAim, "더 곱게 겨누기", "Finer aim"),
                Line(GameText.SettingsAlwaysFast, "늘 빨리 감기", "Always fast-forward"),
                Line(GameText.SettingsCredits, "크레딧과 라이선스", "Credits and licenses"),
                Line(GameText.CreditsTitle, "크레딧", "Credits"),

                Line(GameText.GameWon, "내가 이겼다!", "I won!"),
                Line(GameText.GameLost, "내가 졌다.", "I lost."),
                Line(GameText.NightResume, "이어 하기", "Continue"),
                Line(GameText.NightSkip, "건너뛰기", "Skip hour"),
                Line(GameText.BoardNine, "모찌는 앉으면 안 일어난다.", "Mochi sits down and stays down."),
                Line(GameText.BoardTen, "모찌는 앞발에 닿을 공이 있어야 옮긴다.", "Mochi only moves for a ball in reach."),
                Line(GameText.BoardEleven, "나비는 시계 방향으로만 돈다.", "Nabi only goes clockwise."),
                Line(GameText.BoardTwelve, "까미는 제일 쉬운 구멍을 막는다. 둘째를 노리자.", "Kkami blocks your best hole. Try another."),
                Line(GameText.BoardOne, "모찌도 배웠다. 먹을 공이 없으면 막는다.", "No ball in reach? Now Mochi blocks, too."),
                Line(GameText.BoardTwo, "난간에 모찌가 잔다. 나비는 시계 방향.", "Mochi naps on a rail. Nabi goes clockwise."),
                Line(GameText.BoardThree, "쥐구멍이 열렸다. 까미는 쉬운 데를 막는다.", "Mouse hole open. Kkami blocks easy ones."),
                Line(GameText.BoardFour, "나비가 안 돈다. 먹을 공이 없으면 막는다.", "Nabi quit circling. No ball? It blocks."),
                Line(GameText.BoardFive, "둘이 잔다. 까미는 쉬운 구멍을 막는다.", "Two cats nap. Kkami blocks easy holes."),
                Line(GameText.BoardSix, "창 속 고양이는 칠 공만 들킨다. 갈 곳은 숨긴다.", "You see its next ball, not where it goes."),
                Line(GameText.BoardRivalFirst, "지난 판은 내가 이겼다. 저쪽이 먼저 친다.", "I won the last game, so they go first."),
                Line(GameText.BoardAgain, "바로 넣었다! 한 번만 더 친다.", "Straight in! One more shot, just one."),
                Line(GameText.BoardAgainLost, "흰 공도 빠져서 한 번 더는 없다.", "The cue ball fell too, so no extra shot."),
                Line(GameText.BoardTurnSpent, "또 넣었다! 한 차례는 두 샷까지다.", "In again! A turn is two shots at most."),
                Line(GameText.BoardCueSpared, "흰 공은 점수가 아니다. 제자리로 돌아온다.", "The cue ball scores nothing. It returns."),
                Line(GameText.BoardRivalAgain, "저쪽이 바로 넣어 한 번 더 얻었다.", "They potted one and got an extra shot."),
                Line(GameText.BoardRivalAgainLost, "저쪽 흰 공도 빠졌다. 이제 내 차례다.", "Their cue ball fell too. My turn next."),
                Line(GameText.BoardRivalTurnSpent, "저쪽이 두 번 다 넣었다. 이제 내 차례다.", "They potted twice. My turn next."),
                Line(GameText.TipWhySit, "파란 점선은 저쪽의 다음 샷이다. 막아 보자.", "Blue dots: their next shot. Block it."),
                Line(GameText.TipHoldToSee, "꾹 눌러 보자. 저쪽이 어디로 칠지 보인다.", "Hold a hole to see their next shot."),
                Line(GameText.TipSitRule, "고양이는 막고, 선 안에 멎은 공을 먹는다.", "Cats block, and eat balls left in reach."),
                Line(GameText.TipShootAgain, "바로 넣으면 한 번 더 친다. 저쪽도 그렇다.", "Straight in? Shoot again. So do they."),
                Line(GameText.TipHardBall, "센 공은 내 고양이도 튕긴다. 살살 보내자.", "My cat bounces hard balls, too. Go soft."),
                Line(GameText.SeatPrompt, "톡 하면 앉고, 꾹 누르면 보기만 한다.\n내 고양이를 톡 하면 그대로 있는다.", "Tap a hole to sit. Hold to just look.\nTap your cat to stay."),
                Line(GameText.TipFillSlots, "칸을 먼저 다 채우면 이긴다.", "Fill your slots first and you win."),

                Line(GameText.CatOf("Mochi"), "모찌", "Mochi"),
                Line(GameText.CatOf("Nabi"), "나비", "Nabi"),
                Line(GameText.CatOf("Kkami"), "까미", "Kkami"),
                Line(GameText.CatOf("Reflection"), "창 속 고양이", "Cat in the window"),
                Line(GameText.ClockPlay, "친다", "Play"),
                Line(GameText.ClockHard, "진심", "In earnest"),
                Line(GameText.ClockHardLine, "버릇을 지웠다. 앞을 내다본다.", "No habits now. It thinks ahead."),
                Line(GameText.ClockTarget, "먼저 채우면 이긴다.", "Fill these first to win."),
                Line(GameText.ClockShorter, "앞발이 나보다 짧다.", "Shorter reach."),
                Line(GameText.ClockLonger, "앞발이 나보다 길다.", "Longer reach."),
                Line(GameText.ClockSame, "앞발이 나랑 같다.", "Same reach."),
                Line(GameText.ClockClosed, "지금은 {0}시다. 시각은 차례로 열린다.", "It's {0}:00 now. Hours open in turn."),
                Line(GameText.FoldAsk, "하던 {0}시 판을 접을까?", "Fold the {0}:00 game?"),
                Line(GameText.FoldCost, "접으면 한 번 진 것으로 센다.", "Folding counts as a loss."),
                Line(GameText.FoldYes, "접는다", "Fold"),
                Line(GameText.FoldNo, "그대로 둔다", "Keep it"),
                Line(GameText.ResultNext, "다음 시각", "Next hour"),
                Line(GameText.ResultAgain, "다시", "Again"),
                Line(GameText.ResultClock, "시계", "Clock"),

                Line(GameText.DuoTitle, "둘이서", "Duo"),
                Line(GameText.DuoSolo, "혼자서", "Solo"),
                Line(GameText.DuoLine, "폰 하나로 번갈아 친다.", "Take turns on one phone."),
                Line(GameText.DuoReach, "둘의 앞발이 같다.", "Same reach."),
                Line(GameText.DuoAfter, "진 쪽이 다음 판을 먼저 친다.", "Whoever lost shoots first next game."),
                Line(GameText.DuoGoing, "둘이서 {0}시 판  {1} : {2}", "{0}:00 for two  {1} : {2}"),
                Line(GameText.DuoPassOf(0), "주황 점 차례다.\n폰을 받았으면 누르자.", "Orange dot's turn.\nGot the phone? Tap."),
                Line(GameText.DuoPassOf(1), "파란 세모 차례다.\n폰을 받았으면 누르자.", "Blue triangle's turn.\nGot the phone? Tap."),
                Line(GameText.DuoSeatOf(0), "주황 점이 앉을 구멍을 톡 하자.\n자기 고양이를 톡 하면 그대로 있는다.", "Orange dot, tap a hole to sit in it.\nTap your own cat to stay."),
                Line(GameText.DuoSeatOf(1), "파란 세모가 앉을 구멍을 톡 하자.\n자기 고양이를 톡 하면 그대로 있는다.", "Blue triangle, tap a hole to sit in it.\nTap your own cat to stay."),
                Line(GameText.DuoWonOf(0), "주황 점이 이겼다!", "Orange dot wins!"),
                Line(GameText.DuoWonOf(1), "파란 세모가 이겼다!", "Blue triangle wins!"),

                Line(GameText.LessonPrefix + 9, "공을 빈 구멍으로 보낸다.", "Send the ball into an open hole."),
                Line(GameText.LessonPrefix + 10, "내 앞에 공을 세우자. 앞발이 먹는다.", "Stop the ball by my cat. My paw eats it."),
                Line(GameText.LessonPrefix + 11, "저 앞발 곁의 공을 내 것으로 만들자.", "Win the ball that sits by their paw."),
                Line(GameText.LessonPrefix + 1, "공은 얻고 흰 공은 남기자.", "Win the ball and keep the cue ball."),
                Line(GameText.LessonPrefix + 2, "자는 고양이에 기대 보자. 공이 멎는다.", "Use the sleeping cat. Balls stop on it."),
                Line(GameText.LessonPrefix + 4, "공 둘을 한 샷에 얻자.", "Win both balls with one shot."),
                Line(GameText.LessonSolved, "됐다.", "Got it."),
                Line(GameText.LessonSkip, "넘기기", "Skip"),
                Line(GameText.MissCue, "흰 공도 빠졌다. 흰 공은 남겨야 한다.", "The cue ball fell too. It has to stay."),
                Line(GameText.MissRival, "저쪽이 먹었다. 다 내 것이어야 한다.", "That one went to them. I need every ball."),
                Line(GameText.MissOne, "하나가 남았다. 둘 다 내 것이어야 한다.", "One is left. I need both."),
                Line(GameText.LessonSeatStays, "자리는 그대로다. 빈 구멍을 누르면 옮긴다.", "Same seat. Tap an open hole to move."),
                Line(GameText.HintSeat, "힌트: 고리가 있는 구멍에 앉아 보자.", "Hint: sit in the hole with the ring."),
                Line(GameText.HintMore, "힌트: 고리에 앉으면 칠 방향도 보인다.", "Hint: sit at the ring to see the aim, too."),
                Line(GameText.HintAim, "힌트: 점을 따라 겨눠 보자.", "Hint: aim along the dots."),
                Line(GameText.LessonMouseHole, "쥐구멍도 구멍이다. 써 보자.", "The mouse hole counts, too. Use it."),

                Line(GameText.ShelfTitle, "한 수", "Shots"),
                Line(GameText.ShelfToday, "오늘의 한 수", "Today's shot"),
                Line(GameText.ShelfTodaySolved, "오늘 것은 풀었다.", "Solved for today"),
                Line(GameText.ShelfOpened, "{0:%M}월 {0:%d}일에 열렸다.", "Opened {0:MMM d}"),
                Line(GameText.ShelfAgain, "다시 친다", "Play again"),
                Line(GameText.ShelfClosed, "{0}시에 닿으면 열린다. 지금은 {1}시다.", "Opens at {0}:00. It's {1}:00 now."),
                Line(GameText.ShelfNext, "다음", "Next"),
                Line(GameText.ShelfList, "목록", "List"),
                Line(GameText.ShelfLocked, "{0}시에 닿으면 열린다.", "Opens at {0}:00."),
                Line(GameText.ShelfWeekdays, "월화수목금토일", "MTWTFSS"),
                Line(GameText.KindOf(OneShotKind.Pot), "넣기", "Pot it"),
                Line(GameText.KindOf(OneShotKind.Catch), "받기", "Catch it"),
                Line(GameText.KindOf(OneShotKind.Steal), "찜 뺏기", "Take it back"),
                Line(GameText.KindOf(OneShotKind.CueBall), "흰 공도 공이다", "Mind the cue ball"),
                Line(GameText.KindOf(OneShotKind.Sleeper), "자는 고양이", "Sleeping cat"),
                Line(GameText.KindOf(OneShotKind.Two), "둘을 한 번에", "Two at once"),
                Line(GameText.KindOf(OneShotKind.MouseHole), "쥐구멍 대", "Mouse hole"),

                Line(GameText.EndingFirst, "밤새 누가 쳤을까.", "Who was playing all night?"),
                Line(GameText.EndingSecond, "창문은 조금 열어 둔다.", "I'll leave the window open a little."),
                Line(GameText.CreditsTagline, "당구장 고양이 삼 년이면 공을 친다.", "Three years in a pool hall and a cat can play."),
                Line(GameText.CreditsBody, CreditsKorean, CreditsEnglish),
                Line(GameText.CreditsDone, "시계로", "To the clock"),

                Line(GameText.SaveFailed, "저장하지 못했다. 기기의 자리를 비워 보자.", "Couldn't save. Try freeing up space."),
                Line(GameText.SaveUsedBackup, "마지막 저장을 못 읽어 앞의 것을 잇는다.", "Last save unreadable. Using the one before."),
                Line(GameText.SaveDamaged, "저장을 다 읽지 못했다. 원본은 남아 있다.", "Couldn't read all of it. Original is kept."),
                Line(GameText.SaveNewer, "더 새로운 앱의 저장이다. 앱을 올리자.", "Save is from a newer app. Please update."),
                Line(GameText.SaveMatchLost, "하던 판을 되살리지 못해 접었다.", "Couldn't restore the last game."),

                Line(GameText.TaleLeftOpen, "저쪽이 노린 구멍을 비워 뒀다.", "I left open the hole they aimed at."),
                Line(GameText.TaleStayed, "한 구멍에만 앉아 있었다.", "I sat in one hole the whole time."),
                Line(GameText.TaleCueFell, "흰 공이 자꾸 떨어졌다. 다 고양이가 그랬다.", "The cue ball kept falling. Cats did it."),
                Line(GameText.TaleGifts, "저 앞발 앞에 자꾸 놓아 줬다.", "I kept leaving balls by that paw."),
                Line(GameText.TaleNothing, "내 칸은 하나도 안 켜졌다.", "Not one of my slots lit up."),
                Line(GameText.TaleWasAhead, "이기고 있었는데.", "I was ahead, too."),
                Line(GameText.TaleOneShort, "한 알이 모자랐다.", "One ball short."),
                Line(GameText.TaleHardWon, "진심으로 쳤는데 저쪽이 졌다.", "They meant it, and still lost."),
                Line(GameText.TaleTurned, "지고 있던 판이 뒤집혔다.", "I was behind. Then I wasn't."),
                Line(GameText.TaleShutOut, "저쪽 칸은 하나도 안 켜졌다.", "Not one of their slots lit up."),
                Line(GameText.TaleAllPaw, "하나도 안 넣었다. 다 앞발이 먹었다.", "Potted nothing. My paw ate them all."),
                Line(GameText.TaleNoPaw, "앞발은 한 번도 안 먹었다.", "My paw never got a bite."),
                Line(GameText.TaleMouseHole, "공 하나가 쥐구멍으로 갔다.", "One ball went down the mouse hole."),
                Line(GameText.TaleByOne, "한 알 차이였다.", "It came down to one ball."),
                Line(GameText.TaleShort, "금세 끝났다. 초크도 안 말랐다.", "Over already. The chalk is still wet."),
                Line(GameText.TaleLong, "긴 판이었다. 초크가 반이 됐다.", "A long one. Half the chalk is gone."),
                Line(GameText.TaleOf("Mochi", true, 1), "모찌가 졌다. 자는 척한다.", "Mochi lost. Pretends to be asleep."),
                Line(GameText.TaleOf("Mochi", true, 2), "모찌가 졌다. 그래도 안 일어난다.", "Mochi lost. Still won't get up."),
                Line(GameText.TaleOf("Mochi", false, 1), "모찌가 이겼다. 그대로 잠들었다.", "Mochi won. Fell asleep right there."),
                Line(GameText.TaleOf("Mochi", false, 2), "모찌가 이겼다. 앞발을 핥는다.", "Mochi won. Licks a paw."),
                Line(GameText.TaleOf("Nabi", true, 1), "나비가 졌다. 꼬리만 탁탁 친다.", "Nabi lost. The tail goes thump."),
                Line(GameText.TaleOf("Nabi", true, 2), "나비가 졌다. 벌써 창밖을 본다.", "Nabi lost. Already looking outside."),
                Line(GameText.TaleOf("Nabi", false, 1), "나비가 이겼다. 한 바퀴 돌고 앉는다.", "Nabi won. Turns once and sits."),
                Line(GameText.TaleOf("Nabi", false, 2), "나비가 이겼다. 수염이 앞으로 섰다.", "Nabi won. Whiskers point forward."),
                Line(GameText.TaleOf("Kkami", true, 1), "까미가 졌다. 눈만 깜빡인다.", "Kkami lost. Only blinks."),
                Line(GameText.TaleOf("Kkami", true, 2), "까미가 졌다. 구멍에서 안 나온다.", "Kkami lost. Won't come out."),
                Line(GameText.TaleOf("Kkami", false, 1), "까미가 이겼다. 아무 말도 안 한다.", "Kkami won. Says nothing."),
                Line(GameText.TaleOf("Kkami", false, 2), "까미가 이겼다. 하품을 한다.", "Kkami won. Yawns."),
                Line(GameText.TaleOf("Reflection", true, 1), "창 속 고양이가 먼저 고개를 돌렸다.", "The cat in the window looked away."),
                Line(GameText.TaleOf("Reflection", true, 2), "창 속 고양이도 숨이 찼다.", "The cat in the window is panting, too."),
                Line(GameText.TaleOf("Reflection", false, 1), "창 속 고양이가 이겼다. 나랑 똑같다.", "The cat in the window won. Just like me."),
                Line(GameText.TaleOf("Reflection", false, 2), "창 속 고양이가 똑같이 하품했다.", "The cat in the window yawned when I did."),
            };
        }

        private static TextLine Line(string key, string korean, string english)
        {
            return new TextLine(key, (KoreanCode, korean), (EnglishCode, english));
        }
    }
}
