using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// GameText 표의 키와 시작 글. 빌더는 표에 없는 키만 더한다: 표에 이미 있는 글은 사람이 다듬은 것일 수 있어 덮어쓰지 않고 다르다고만 알린다.
    /// 표를 지우거나 다시 만들지 않는다 (키의 id 가 달라진다).
    /// </summary>
    internal static class MakjaStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        public const string TitleStart = "title.start";
        public const string ResultRematch = "result.rematch";
        public const string ResultToTitle = "result.toTitle";

        public const string HudRun = "hud.run";
        public const string HudBlock = "hud.block";
        public const string HudFirstHalf = "hud.half1";
        public const string HudSecondHalf = "hud.half2";
        public const string HudUs = "hud.us";
        public const string HudThem = "hud.them";
        public const string BannerRun = "banner.run";
        public const string BannerRunHint = "banner.runHint";
        public const string BannerBlock = "banner.block";
        public const string BannerBlockHint = "banner.blockHint";
        public const string BannerReady = "banner.ready";
        public const string BannerGo = "banner.go";
        public const string HudChase = "hud.chase";
        public const string HudMeters = "hud.meters";
        public const string RecordBroken = "record.broken";
        public const string RecordHeld = "record.held";
        public const string RecordTied = "record.tied";

        public const string CardLineup = "card.lineup";
        public const string CardVersus = "card.versus";
        public const string CardWeFirst = "card.weFirst";
        public const string CardSwap = "card.swap";
        public const string CardNextRun = "card.nextRun";
        public const string CardNextBlock = "card.nextBlock";
        public const string CardBeat = "card.beat";
        public const string CardDefend = "card.defend";
        public const string CardSkip = "card.skip";

        /// <summary>고양이의 이름 (`Docs/cat-roster.md` 의 표기). 뒤에 코드 이름이 붙는다.</summary>
        public const string CatPrefix = "cat.";

        public const string ResultWin = "result.win";
        public const string ResultLose = "result.lose";
        public const string ResultWinNote = "result.winNote";
        public const string ResultLoseNote = "result.loseNote";
        public const string ResultLoseMid = "result.loseMid";
        public const string ResultLoseMidNote = "result.loseMidNote";
        public const string ResultLoseFar = "result.loseFar";
        public const string ResultLoseFarNote = "result.loseFarNote";
        public const string ResultSeconds = "result.seconds";
        public const string ResultPercent = "result.percent";
        public const string ResultClose = "result.close";
        public const string ResultShort = "result.short";
        public const string ResultPassed = "result.passed";
        public const string ResultPassedUs = "result.passedUs";
        public const string ResultTie = "result.tie";

        public const string PauseTitle = "pause.title";
        public const string PauseResume = "pause.resume";

        // 판 위의 글자 딱지 (WordKind)
        public const string WordHit = "word.hit";
        public const string WordCharge = "word.charge";
        public const string WordWhiff = "word.whiff";
        public const string WordClash = "word.clash";
        public const string WordGrit = "word.grit";
        public const string WordBounce = "word.bounce";
        public const string WordScare = "word.scare";
        public const string WordSpring = "word.spring";
        public const string WordDizzy = "word.dizzy";

        /// <summary>소품의 이름과 한 줄 풀이. 뒤에 ItemKind 의 이름이 붙는다.</summary>
        public const string MapPrefix = "map.";
        public const string ItemPrefix = "item.";
        public const string ItemNotePrefix = "itemNote.";
        public const string CardPickItem = "card.pickItem";
        public const string CardStart = "card.start";

        // 타이틀
        public const string TitleContinue = "title.continue";
        public const string TitleMaps = "title.maps";
        public const string TitleWhiffLong = "title.whiffLong";
        public const string TitleWhiffShort = "title.whiffShort";
        public const string SaveUsedBackup = "save.usedBackup";
        public const string SaveDamaged = "save.damaged";
        public const string SaveNewer = "save.newer";
        public const string SaveFailed = "save.failed";
        public const string MapMissing = "map.missing";

        // 털 고르기
        public const string FurTitle = "fur.title";
        public const string FurNote = "fur.note";
        public const string FurPick = "fur.pick";

        /// <summary>털의 이름. 뒤에 cats 패키지의 털 id 가 붙는다.</summary>
        public const string FurPrefix = "fur.";

        // 연습 (허브 §11.1: 낱말 넷 이하)
        public const string PracticeMove = "practice.move";
        public const string PracticeBreak = "practice.break";
        public const string PracticePass = "practice.pass";
        public const string PracticeCharge = "practice.charge";
        public const string PracticeBlock = "practice.block";
        public const string PracticeArmored = "practice.armored";
        public const string PracticePraise = "practice.praise";
        public const string PracticeWait = "practice.wait";
        public const string PracticeNow = "practice.now";
        public const string PracticePassed = "practice.passed";
        public const string PracticeSkip = "practice.skip";
        public const string PracticeSkipKey = "practice.skipKey";
        public const string PracticeSkipNote = "practice.skipNote";
        public const string ResultSwapItem = "result.swapItem";
        public const string KeysMove = "keys.move";
        public const string KeysShove = "keys.shove";
        public const string KeysCharge = "keys.charge";

        // 대회. 판의 이름과 이야기 두 줄은 뒤에 판의 id 가 붙는다 (이야기는 그 뒤에 줄 번호).
        public const string CupTitle = "cup.title";
        public const string CupChampion = "cup.champion";
        public const string CupStart = "cup.start";
        public const string CupGentle = "cup.gentle";
        public const string CupBack = "cup.back";
        public const string RoundPrefix = "round.";
        public const string StoryPrefix = "story.";
        public const string CardSeries = "card.series";
        public const string CardWeBlock = "card.weBlock";
        public const string CardDeadline = "card.deadline";
        public const string ItemLocked = "item.locked";
        public const string ResultGentle = "result.gentle";
        public const string ResultToBracket = "result.toBracket";
        public const string ResultNextGame = "result.nextGame";
        public const string ResultNext = "result.next";
        public const string ResultEnding = "result.ending";
        public const string RewardTitle = "reward.title";
        public const string RewardTake = "reward.take";
        public const string PauseLeave = "pause.leave";

        // 설정
        public const string SettingsTitle = "settings.title";
        public const string SettingsMusic = "settings.music";
        public const string SettingsSfx = "settings.sfx";
        public const string SettingsLeftHanded = "settings.leftHanded";
        public const string SettingsVibration = "settings.vibration";
        public const string SettingsReduceShake = "settings.reduceShake";
        public const string SettingsAimAssist = "settings.aimAssist";
        public const string SettingsCommentary = "settings.commentary";
        public const string SettingsToneSolemn = "settings.toneSolemn";
        public const string SettingsToneExcited = "settings.toneExcited";
        public const string ConfirmRestart = "confirm.restart";
        public const string ConfirmLeave = "confirm.leave";
        public const string ConfirmNote = "confirm.note";
        public const string ConfirmBack = "confirm.back";
        public const string SettingsPractice = "settings.practice";
        public const string SettingsFur = "settings.fur";
        public const string SettingsCredits = "settings.credits";
        public const string SettingsClose = "settings.close";

        /// <summary>엔딩의 컷마다 두 줄. 뒤에 컷 번호와 줄 번호가 붙는다 (`ending.1.1`).</summary>
        public const string EndingPrefix = "ending.";

        // 크레딧 (허브 §16 의 표와 같은 항목)
        public const string CreditsCast = "credits.cast";
        public const string CreditsCatArt = "credits.catArt";
        public const string CreditsCatArtModel = "credits.catArtModel";
        public const string CreditsCatArtTools = "credits.catArtTools";
        public const string CreditsCatArtLicense = "credits.catArtLicense";
        public const string CreditsCatArtToolsLicense = "credits.catArtToolsLicense";
        public const string CreditsDrawn = "credits.drawn";
        public const string CreditsDrawnBy = "credits.drawnBy";
        public const string CreditsSound = "credits.sound";
        public const string CreditsSoundBy = "credits.soundBy";
        public const string CreditsFonts = "credits.fonts";
        public const string CreditsFontJua = "credits.fontJua";
        public const string CreditsFontLiberation = "credits.fontLiberation";
        public const string CreditsFontEnglish = "credits.fontEnglish";
        public const string CreditsLicenses = "credits.licenses";
        public const string CreditsThanks = "credits.thanks";
        public const string CreditsThanksNote = "credits.thanksNote";

        // 엔딩 뒤: 매운맛 리그, 오늘의 골목, 자유 대전, 스티커북
        public const string LeagueTitle = "league.title";
        public const string LeagueCrowned = "league.crowned";
        public const string CupShort = "cup.short";
        public const string DailyTitle = "daily.title";
        public const string DailyNoResult = "daily.noResult";
        public const string DailyWonSeconds = "daily.wonSeconds";
        public const string DailyWonPercent = "daily.wonPercent";
        public const string DailyLostSeconds = "daily.lostSeconds";
        public const string DailyLostPercent = "daily.lostPercent";
        public const string FreeTitle = "free.title";
        public const string FreeMap = "free.map";
        public const string FreeCourse = "free.course";
        public const string FreePartner = "free.partner";
        public const string FreeEnemy = "free.enemy";
        public const string FreeLevel = "free.level";
        public const string FreeOrder = "free.order";
        public const string FreeRunFirst = "free.runFirst";
        public const string FreeBlockFirst = "free.blockFirst";
        public const string FreeBestRun = "free.bestRun";
        public const string FreeBestHold = "free.bestHold";
        public const string FreeNoRecord = "free.noRecord";
        public const string FreeNotCounted = "free.notCounted";
        public const string RecordSeconds = "record.seconds";
        public const string RecordStopped = "record.stopped";

        /// <summary>난이도의 이름. 뒤에 AiLevelAsset 의 이름이 붙는다.</summary>
        public const string LevelPrefix = "level.";

        /// <summary>변형 규칙의 이름과 한 줄 풀이. 뒤에 MutatorAsset 의 이름이 붙는다.</summary>
        public const string MutatorPrefix = "mutator.";
        public const string MutatorNotePrefix = "mutatorNote.";
        public const string NoMutator = "mutator.none";
        public const string NoMutatorNote = "mutatorNote.none";

        /// <summary>스티커의 이름과 얻는 법. 뒤에 StickerId 가 붙는다.</summary>
        public const string StickerPrefix = "sticker.";
        public const string StickerHowPrefix = "stickerHow.";
        public const string StickerKindPrefix = "stickerKind.";
        public const string StickersTitle = "stickers.title";
        public const string OpeningTitle = "opening.title";
        public const string OpeningLeague = "opening.league";
        public const string OpeningDaily = "opening.daily";
        public const string OpeningFree = "opening.free";
        public const string OpeningStickers = "opening.stickers";
        public const string OpeningClose = "opening.close";

        // 결과 카드의 소식
        public const string NewsSticker = "news.sticker";
        public const string NewsCrown = "news.crown";
        public const string NewsStamp = "news.stamp";
        public const string NewsRun = "news.run";
        public const string NewsHold = "news.hold";
        public const string NewsMore = "news.more";
        public const string NewsMoreCount = "news.moreCount";
        public const string ResultToSetup = "result.toSetup";
        public const string ReplayTitle = "replay.title";
        public const string ReplaySkip = "replay.skip";
        public const string ResultToCalendar = "result.toCalendar";

        // 온라인 경기의 사람 일 (M2 S4c): 나가기 창, 접힌 까닭, 기다림, 결과의 한마디, 사람이 모는 고양이의 이름
        public const string OnlineMenuTitle = "online.menu.title";
        public const string OnlineMenuNote = "online.menu.note";
        public const string OnlineMenuNoteTeam = "online.menu.note.team";
        public const string ResultTieOnline = "online.result.tie";
        public const string OnlineMute = "online.emote.mute";
        public const string OnlineUnmute = "online.emote.unmute";
        public const string OnlineWaiting = "online.waiting";
        public const string FoldTitle = "online.fold.title";
        public const string FoldPrefix = "online.fold.";
        public const string ResultNotePrefix = "online.result.";

        // 온라인 경기의 대진 카드에서 소품 고르기 (M2 S4d): 다 골랐다는 단추, 나와 상대가 골랐는지
        public const string PickReady = "online.pick.ready";
        public const string PickMineChoosing = "online.pick.mine.choosing";
        public const string PickMineLocked = "online.pick.mine.locked";
        public const string PickRivalChoosing = "online.pick.rival.choosing";
        public const string PickRivalLocked = "online.pick.rival.locked";

        // 친구와 온라인 (M2 S6b): 타이틀의 문, 들머리 (처음 안내, 만들기와 들어가기, 코드 적기, 기다림, 탈), 방 화면, 방에서 한 경기의 결과와 기다림
        public const string TitleOnline = "title.online";
        public const string OnlineIntroTitle = "online.intro.title";
        public const string OnlineIntroMeet = "online.intro.meet";
        public const string OnlineIntroCode = "online.intro.code";
        public const string OnlineIntroSave = "online.intro.save";
        public const string OnlineIntroOk = "online.intro.ok";
        public const string OnlineDoorNote = "online.door.note";
        public const string OnlineCreate = "online.door.create";
        public const string OnlineJoin = "online.door.join";
        public const string OnlineCodeTitle = "online.code.title";
        public const string OnlineCodeDigits = "online.code.digits";
        public const string OnlineCodeLetters = "online.code.letters";
        public const string OnlineCodeBad = "online.code.bad";
        public const string OnlineCodeNoPaste = "online.code.noPaste";
        public const string OnlinePaste = "online.code.paste";
        public const string OnlineEnter = "online.code.enter";
        public const string OnlinePreparing = "online.wait.preparing";
        public const string OnlineCreating = "online.wait.creating";
        public const string OnlineJoining = "online.wait.joining";
        public const string OnlineGreeting = "online.wait.greeting";
        public const string OnlineCancel = "online.wait.cancel";
        public const string TroublePrefix = "online.trouble.";
        public const string TroubleNextPrefix = "online.next.";
        public const string RoomTitle = "room.title";
        public const string RoomCodeCaption = "room.code";
        public const string RoomCopy = "room.copy";
        public const string RoomShare = "room.share";
        public const string RoomShareText = "room.share.text";
        public const string RoomHostNote = "room.note.host";
        public const string RoomGuestNote = "room.note.guest";
        public const string RoomTagHost = "room.tag.host";
        public const string RoomTagReady = "room.tag.ready";
        public const string RoomTagPicking = "room.tag.picking";
        public const string RoomTagAi = "room.tag.ai";
        public const string RoomMine = "room.mine";
        public const string RoomAnyCourse = "room.course.any";
        public const string RoomMove = "room.move";
        public const string RoomStart = "room.start";
        public const string RoomReady = "room.ready";
        public const string RoomUnready = "room.unready";
        public const string RoomPressReady = "room.status.pressReady";
        public const string RoomWaitHost = "room.status.waitHost";
        public const string RoomOpening = "room.status.opening";
        public const string RoomBusy = "room.status.busy";
        public const string RoomChoosing = "room.status.choosing";
        public const string RoomLocked = "room.status.locked";
        public const string RoomBlockPrefix = "room.block.";
        public const string RoomNoticePrefix = "room.notice.";
        public const string ResultAgainOnline = "online.result.again";
        public const string ResultAgainWaiting = "online.result.again.waiting";
        public const string ResultAgainFriend = "online.result.again.friend";
        public const string ResultToRoom = "online.result.toRoom";
        public const string HoldTitle = "online.hold.title";
        public const string HoldNote = "online.hold.note";

        // 사람 2–4명과 협동의 화면 (M2 S7b)
        public const string RoomModePrefix = "room.mode.";
        public const string RoomModeHintPrefix = "room.mode.hint.";
        public const string RoomLevelNormal = "room.level.normal";
        public const string RoomLevelGentle = "room.level.gentle";
        public const string OnlineSeries = "online.series";
        public const string OnlineSeriesAfter = "online.series.after";
        public const string OnlineSeriesWon = "online.series.won";
        public const string OnlineSeriesLost = "online.series.lost";
        public const string ResultNextOnline = "online.result.next";
        public const string ResultNextFriend = "online.result.next.friend";
        public const string ResultRetryFriend = "online.result.retry.friend";
        public const string CardTurnPrefix = "card.turn.";
        public const string CardNextRest = "card.nextRest";
        public const string HudRest = "hud.rest";
        public const string BannerRest = "banner.rest";
        public const string BannerRestHint = "banner.restHint";
        public const string RestThenBlock = "hud.rest.thenBlock";
        public const string RestThenRun = "hud.rest.thenRun";
        public const string RestLast = "hud.rest.last";

        /// <summary>지금의 모양과 형식의 글 (RoomShape 의 차례).</summary>
        public static string[] RoomModeKeys()
        {
            return Array.ConvertAll((RoomShape[])Enum.GetValues(typeof(RoomShape)), shape => RoomModePrefix + shape);
        }

        /// <summary>그 모양의 귀띔 (RoomShape 의 차례). 협동의 자리에는 AI 의 수준이 선다.</summary>
        public static string[] RoomModeHintKeys()
        {
            return Array.ConvertAll((RoomShape[])Enum.GetValues(typeof(RoomShape)), shape => shape == RoomShape.Coop ? RoomLevelNormal : RoomModeHintPrefix + shape);
        }

        /// <summary>
        /// 같은 편에 사람이 또 있을 때 대진 카드가 알리는 한 줄의 차례 (LineupCard): 내가 달리고 먼저, 내가 달리고 나중, 짝꿍이 달리고 먼저, 짝꿍이 달리고 나중.
        /// </summary>
        public static string[] CardTurnKeys()
        {
            return new[] { CardTurnPrefix + "meFirst", CardTurnPrefix + "meSecond", CardTurnPrefix + "mateFirst", CardTurnPrefix + "mateSecond" };
        }

        /// <summary>방에 들어가지 못했거나 방이 닫힌 까닭의 글 (RoomTrouble 의 차례). None 의 자리는 빈 글이다.</summary>
        public static string[] TroubleKeys()
        {
            return Array.ConvertAll((RoomTrouble[])Enum.GetValues(typeof(RoomTrouble)), trouble => trouble == RoomTrouble.None ? string.Empty : TroublePrefix + trouble);
        }

        /// <summary>까닭 뒤에 권하는 행동의 단추 글 (TroubleNext 의 차례). None 의 자리는 빈 글이다.</summary>
        public static string[] TroubleNextKeys()
        {
            return Array.ConvertAll((TroubleNext[])Enum.GetValues(typeof(TroubleNext)), next => next == TroubleNext.None ? string.Empty : TroubleNextPrefix + next);
        }

        /// <summary>방장이 시작하지 못하는 까닭의 글 (RoomStartBlock 의 차례). None 은 시작할 수 있다는 한 줄이다.</summary>
        public static string[] RoomBlockKeys()
        {
            return Array.ConvertAll((RoomStartBlock[])Enum.GetValues(typeof(RoomStartBlock)), block => RoomBlockPrefix + block);
        }

        /// <summary>방 안에서 잠깐 알리는 글 (RoomNotice 의 차례). None 의 자리는 빈 글이다.</summary>
        public static string[] RoomNoticeKeys()
        {
            return Array.ConvertAll((RoomNotice[])Enum.GetValues(typeof(RoomNotice)), notice => notice == RoomNotice.None ? string.Empty : RoomNoticePrefix + notice);
        }

        /// <summary>접힌 까닭의 글 (FoldCause 의 차례).</summary>
        public static string[] FoldKeys()
        {
            return Array.ConvertAll((FoldCause[])Enum.GetValues(typeof(FoldCause)), cause => FoldPrefix + cause);
        }

        /// <summary>결과의 한마디 (ResultNote 의 차례). None 의 자리는 빈 글이다.</summary>
        public static string[] ResultNoteKeys()
        {
            return Array.ConvertAll((ResultNote[])Enum.GetValues(typeof(ResultNote)), note => note == ResultNote.None ? string.Empty : ResultNotePrefix + note);
        }

        // 언어 단추의 글. 어느 언어에서나 그 언어 자신의 이름이고 글꼴도 그 언어의 것이다.
        public const string LanguagePrefix = "language.";

        /// <summary>표를 가질 언어. 순서가 언어 단추의 순서다.</summary>
        public static string[] LocaleCodes()
        {
            return new[] { KoreanCode, EnglishCode };
        }

        /// <summary>표에 넣을 모든 글: 화면의 문구와 중계의 문구.</summary>
        public static MakjaLine[] Lines()
        {
            MakjaLine[] screen = ScreenLines();
            MakjaLine[] solemn = CommentaryLines.Lines(CommentaryTone.Solemn);
            MakjaLine[] excited = CommentaryLines.Lines(CommentaryTone.Excited);
            var all = new MakjaLine[screen.Length + solemn.Length + excited.Length];
            screen.CopyTo(all, 0);
            solemn.CopyTo(all, screen.Length);
            excited.CopyTo(all, screen.Length + solemn.Length);
            return all;
        }

        private static MakjaLine[] ScreenLines()
        {
            return new[]
            {
                new MakjaLine(TitleStart, "시작", "Start"),
                new MakjaLine(LanguagePrefix + KoreanCode, "한국어", "한국어"),
                new MakjaLine(LanguagePrefix + EnglishCode, "English", "English"),
                new MakjaLine(ResultRematch, "다시 하기", "Play Again"),
                new MakjaLine(ResultToTitle, "타이틀로", "Back to Title"),
                new MakjaLine(HudRun, "달리기", "RUN"),
                new MakjaLine(HudBlock, "막기", "BLOCK"),
                new MakjaLine(HudFirstHalf, "전반", "1st half"),
                new MakjaLine(HudSecondHalf, "후반", "2nd half"),
                new MakjaLine(HudUs, "우리", "Us"),
                new MakjaLine(HudThem, "상대", "Them"),
                new MakjaLine(BannerRun, "뚫어라!", "Break through!"),
                new MakjaLine(BannerRunHint, "깃발을 들고 결승선까지", "Carry the flag to the finish"),
                new MakjaLine(BannerBlock, "막아라!", "Block them!"),
                new MakjaLine(BannerBlockHint, "깃발 고양이를 밀어내기", "Shove the flag cat back"),
                new MakjaLine(BannerReady, "준비", "Ready"),
                new MakjaLine(BannerGo, "땅!", "GO!"),
                new MakjaLine(HudChase, "쫓아가라!", "Chase!"),
                new MakjaLine(HudMeters, "m", "m"),
                new MakjaLine(RecordBroken, "기록을 넘었다!", "Record broken!"),
                new MakjaLine(RecordHeld, "기록을 지켰다!", "Record stands!"),
                new MakjaLine(RecordTied, "기록이 똑같다!", "Dead even!"),
                new MakjaLine(CardLineup, "오늘의 대진", "Today's Match"),
                new MakjaLine(CardVersus, "대", "VS"),
                new MakjaLine(CardWeFirst, "우리가 먼저 달려요", "We run first"),
                new MakjaLine(CardSwap, "공수 교대!", "Switch sides!"),
                new MakjaLine(CardNextRun, "이번엔 우리가 달린다", "Our turn to run"),
                new MakjaLine(CardNextBlock, "이번엔 우리가 막는다", "Our turn to block"),
                new MakjaLine(CardBeat, "넘어야 할 기록", "Record to beat"),
                new MakjaLine(CardDefend, "지켜야 할 기록", "Record to defend"),
                new MakjaLine(CardSkip, "화면을 눌러 넘기기", "Tap to continue"),
                new MakjaLine(CatPrefix + BalanceReport.Hero, "주인공", "Hero"),
                new MakjaLine(CatPrefix + BalanceReport.Mochi, "모찌", "Mochi"),
                new MakjaLine(CatPrefix + BalanceReport.Nabi, "나비", "Nabi"),
                new MakjaLine(CatPrefix + BalanceReport.Kkami, "까미", "Kkami"),
                new MakjaLine(ResultWin, "이겼다!", "We won!"),
                new MakjaLine(ResultLose, "아깝다!", "So close!"),
                new MakjaLine(ResultWinNote, "오늘 이 골목의 주인은 우리", "This alley is ours today"),
                new MakjaLine(ResultLoseNote, "골목은 내일도 여기 있다", "The alley will be here tomorrow"),
                new MakjaLine(ResultLoseMid, "졌다!", "We lost!"),
                new MakjaLine(ResultLoseMidNote, "꼬리만은 끝까지 서 있었다", "Our tails stayed up to the end"),
                new MakjaLine(ResultLoseFar, "한 수 배웠다!", "Well schooled!"),
                new MakjaLine(ResultLoseFarNote, "지고도 걸음걸이는 챔피언", "Lost the race, kept the strut"),
                new MakjaLine(ResultSeconds, "{0}초 차이", "{0} s apart"),
                new MakjaLine(ResultPercent, "{0}% 차이", "{0}% apart"),
                new MakjaLine(ResultClose, "겨우 한 발짝 차이", "Just one paw apart"),
                new MakjaLine(ResultShort, "{0}% 남기고 시간이 다 됐다", "Time ran out {0}% short"),
                new MakjaLine(ResultPassed, "우리가 {0}초 남기고 기록을 넘었다", "We passed them with {0} s left"),
                new MakjaLine(ResultPassedUs, "상대가 {0}초 남기고 기록을 넘었다", "They passed us with {0} s left"),
                new MakjaLine(ResultTie, "판정: 도전자가 조금 더 귀여웠음", "Judges: the challenger was cuter"),
                new MakjaLine(PauseTitle, "잠깐 쉬는 중", "Paused"),
                new MakjaLine(PauseResume, "계속하기", "Resume"),
                new MakjaLine(WordHit, "퍽!", "POW!"),
                new MakjaLine(WordCharge, "쾅!", "BAM!"),
                new MakjaLine(WordWhiff, "휙", "whiff"),
                new MakjaLine(WordClash, "쿵!", "BONK!"),
                new MakjaLine(WordGrit, "근성!", "GRIT!"),
                new MakjaLine(WordBounce, "튕!", "BOING!"),
                new MakjaLine(WordScare, "오이다!", "EEK!"),
                new MakjaLine(WordSpring, "뾰옹!", "WHEE!"),
                new MakjaLine(WordDizzy, "어질", "dizzy"),
                new MakjaLine(CardPickItem, "가져갈 소품 하나 고르기", "Pick one item to bring"),
                new MakjaLine(MapPrefix + nameof(MapKind.Alley), "뒷골목", "Back Alley"),
                new MakjaLine(MapPrefix + nameof(MapKind.Rooftop), "옥상", "Rooftop"),
                new MakjaLine(MapPrefix + nameof(MapKind.Market), "생선 시장", "Fish Market"),
                new MakjaLine(MapPrefix + nameof(MapKind.Living), "거실", "Living Room"),
                new MakjaLine(CardStart, "화면을 눌러 시작", "Tap to start"),
                new MakjaLine(ItemPrefix + nameof(ItemKind.Yarn), "털실 뭉치", "Yarn Ball"),
                new MakjaLine(ItemPrefix + nameof(ItemKind.Box), "상자", "Cardboard Box"),
                new MakjaLine(ItemPrefix + nameof(ItemKind.Spring), "용수철 발판", "Spring Pad"),
                new MakjaLine(ItemPrefix + nameof(ItemKind.Cucumber), "오이", "Cucumber"),
                new MakjaLine(ItemPrefix + nameof(ItemKind.Vacuum), "로봇 청소기", "Robot Vacuum"),

                // 소품의 한 줄: 달릴 때와 막을 때의 쓸모가 둘 다 보인다. 줄이 하나라 짧게 쓴다 (칸은 CardBuilder 의 Note).
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Yarn), "앞을 뚫거나 멀리서 막는다. 벽에 튕겨 나도 맞는다", "Opens gaps, stops runs. Rebounds hit you too"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Box), "달릴 땐 방패, 막을 땐 문짝. 옆과 뒤는 뚫린다", "Blocks front shoves, running or guarding"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Spring), "밟으면 누구든 난다. 넘어가거나, 되돌려 보내거나", "Flings anyone: you over, them back"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Cucumber), "앞으로 굴려 길을 열거나 막는다. 나도 놀란다", "Rolls ahead. Scares blockers, runners, you"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Vacuum), "턴마다 한 번. 타고 뚫거나 밀어낸다. 단추로 내린다", "Once a turn. Ride past or ram. Tap to exit"),
                new MakjaLine(TitleContinue, "이어 하기", "Continue"),
                new MakjaLine(TitleMaps, "맵 골라 보기", "Pick a Map"),
                new MakjaLine(TitleWhiffLong, "헛치기 길게", "Whiff: Long"),
                new MakjaLine(TitleWhiffShort, "헛치기 짧게", "Whiff: Short"),
                new MakjaLine(SaveUsedBackup, "저장이 깨져 바로 앞의 저장에서 이어집니다", "Save damaged. Restored the previous one"),
                new MakjaLine(SaveDamaged, "저장을 읽지 못해 처음부터입니다. 원본은 남겨 두었습니다", "Save unreadable. Starting fresh, original kept"),
                new MakjaLine(SaveNewer, "더 새 버전의 저장입니다. 게임을 업데이트해 주세요", "This save is from a newer version. Please update"),
                new MakjaLine(SaveFailed, "저장할 수 없습니다. 기기의 빈 공간을 확인해 주세요", "Can't save. Please check your free space"),
                new MakjaLine(MapMissing, "골목을 열지 못했습니다. 앱을 껐다 켜 주세요", "Couldn't open the alley. Please restart the app"),
                new MakjaLine(FurTitle, "어떤 털로 나갈까요?", "Pick your coat"),
                new MakjaLine(FurNote, "나중에 설정에서 바꿀 수 있어요", "You can change it later in Settings"),
                new MakjaLine(FurPick, "이 고양이로!", "This one!"),
                new MakjaLine(FurPrefix + "CheeseTabby", "치즈 태비", "Cheese Tabby"),
                new MakjaLine(FurPrefix + "Tuxedo", "턱시도", "Tuxedo"),
                new MakjaLine(FurPrefix + "GreyTabby", "회색 태비", "Grey Tabby"),
                new MakjaLine(PracticeMove, "스틱을 밀어 걷기", "Push to walk"),
                new MakjaLine(PracticeBreak, "모아 쳐서 상자 무너뜨리기", "Charge down the boxes"),
                new MakjaLine(PracticePass, "모찌를 밀치고 지나가기", "Shove past Mochi"),
                new MakjaLine(PracticeCharge, "꾹 눌렀다 떼기", "Hold, then let go"),
                new MakjaLine(PracticeBlock, "나비를 밀쳐 막기", "Shove Nabi back"),
                new MakjaLine(PracticeArmored, "세 번째는 못 막는다!", "Third one breaks through!"),
                new MakjaLine(PracticePraise, "좋아요!", "Nice!"),
                new MakjaLine(PracticeWait, "가까이 올 때까지 기다리기", "Wait until Nabi's close"),
                new MakjaLine(PracticeNow, "지금 밀치기!", "Shove now!"),
                new MakjaLine(PracticePassed, "경기에서 다시 해 봐요", "Try again in matches"),
                new MakjaLine(PracticeSkip, "건너뛰기", "Skip"),
                new MakjaLine(PracticeSkipKey, "Enter", "Enter"),
                new MakjaLine(PracticeSkipNote, "설정에서 다시 할 수 있어요", "You can redo it in Settings"),
                new MakjaLine(ResultSwapItem, "바꾸기", "Swap"),
                new MakjaLine(KeysMove, "방향키 또는 WASD", "Arrow keys or WASD"),
                new MakjaLine(KeysShove, "스페이스 또는 Z", "Space or Z"),
                new MakjaLine(KeysCharge, "스페이스를 누르고 있다가 떼기", "Hold Space, then let go"),
                new MakjaLine(CupTitle, "제1회 골목대장배", "The 1st Annual Alley Cup"),
                new MakjaLine(CupChampion, "우승!", "Champions!"),
                new MakjaLine(CupStart, "출전!", "Compete!"),
                new MakjaLine(CupGentle, "순한 맛으로", "Make It Mild"),
                new MakjaLine(CupBack, "뒤로", "Back"),
                new MakjaLine(RoundPrefix + "Qualifier", "예선", "Heats"),
                new MakjaLine(RoundPrefix + "Main", "본선", "Main Round"),
                new MakjaLine(RoundPrefix + "Semifinal", "준결승", "Semifinal"),
                new MakjaLine(RoundPrefix + "Final", "결승", "Final"),
                new MakjaLine(StoryPrefix + "Qualifier.1", "참가자는 넷, 넷 모두 예선에 올랐습니다.", "Four entrants. All four made the heats."),
                new MakjaLine(StoryPrefix + "Qualifier.2", "모찌 선수는 벌써 졸고 있습니다.", "Mochi is already dozing off."),
                new MakjaLine(StoryPrefix + "Main.1", "예선의 나비 선수가 또 나왔습니다.", "Nabi from the heats is back. Again."),
                new MakjaLine(StoryPrefix + "Main.2", "바람 부는 옥상입니다. 발밑 조심하십시오.", "It is windy up here. Mind your paws."),
                new MakjaLine(StoryPrefix + "Semifinal.1", "작년 우승자 모찌, 드디어 달립니다.", "Last year's champ Mochi finally runs."),
                new MakjaLine(StoryPrefix + "Semifinal.2", "생선 좌판 앞에서도 느긋합니다.", "Still in no hurry, even past the fish."),
                new MakjaLine(StoryPrefix + "Final.1", "예선의 그 팀이 패자부활전으로 왔습니다.", "The team from the heats fought back in."),
                new MakjaLine(StoryPrefix + "Final.2", "모찌 선수, 이제 졸지 않습니다.", "This time Mochi is wide awake."),
                new MakjaLine(CardSeries, "우리 {0} : {1} 상대 (먼저 2승)", "Us {0} : {1} Them, first to 2"),
                new MakjaLine(CardWeBlock, "우리가 먼저 막아요", "We block first"),
                new MakjaLine(CardDeadline, "{0}초 안에 뚫어라!", "Break through in {0} s!"),
                new MakjaLine(ItemLocked, "대회에서 이기면 얻어요", "Win cup rounds to unlock"),
                new MakjaLine(ResultGentle, "순한 맛으로", "Make It Mild"),
                new MakjaLine(ResultToBracket, "대진표로", "Bracket"),
                new MakjaLine(ResultNextGame, "다음 경기", "Next Game"),
                new MakjaLine(ResultNext, "다음으로", "Continue"),
                new MakjaLine(ResultEnding, "시상식으로", "To the Podium"),
                new MakjaLine(RewardTitle, "새 소품!", "New item!"),
                new MakjaLine(RewardTake, "챙기기", "Take it"),
                new MakjaLine(PauseLeave, "나가기", "Leave"),
                new MakjaLine(SettingsTitle, "설정", "Settings"),
                new MakjaLine(SettingsMusic, "음악", "Music"),
                new MakjaLine(SettingsSfx, "효과음", "Sounds"),
                new MakjaLine(SettingsLeftHanded, "왼손 조작", "Left-handed"),
                new MakjaLine(SettingsVibration, "진동", "Vibration"),
                new MakjaLine(SettingsReduceShake, "흔들림 줄이기", "Reduce shake"),
                new MakjaLine(SettingsAimAssist, "조준 보정", "Aim assist"),
                new MakjaLine(SettingsCommentary, "중계", "Commentary"),
                new MakjaLine(SettingsToneSolemn, "진지하게", "Serious"),
                new MakjaLine(SettingsToneExcited, "신나게", "Excited"),
                new MakjaLine(ConfirmRestart, "처음부터 다시 할까요?", "Start over?"),
                new MakjaLine(ConfirmLeave, "여기서 나갈까요?", "Leave now?"),
                new MakjaLine(ConfirmNote, "지금까지 한 것은 남지 않아요", "This one won't count"),
                new MakjaLine(ConfirmBack, "돌아가기", "Go Back"),
                new MakjaLine(SettingsPractice, "연습 다시", "Practice"),
                new MakjaLine(SettingsFur, "털 바꾸기", "Coats"),
                new MakjaLine(SettingsCredits, "크레딧", "Credits"),
                new MakjaLine(SettingsClose, "닫기", "Done"),
                new MakjaLine(EndingPrefix + "1.1", "제1회 골목대장배, 우승입니다!", "Champions of the 1st Annual Alley Cup!"),
                new MakjaLine(EndingPrefix + "1.2", "시상대는 상자 더미입니다.", "The podium is a pile of boxes."),
                new MakjaLine(EndingPrefix + "2.1", "우승 상품은 로봇 청소기입니다.", "The grand prize: a robot vacuum."),
                new MakjaLine(EndingPrefix + "2.2", "리본까지 맸습니다.", "It even has a ribbon."),
                new MakjaLine(EndingPrefix + "3.1", "작년 우승자 모찌, 뒷걸음칩니다.", "Last year's champ Mochi backs away."),
                new MakjaLine(EndingPrefix + "3.2", "내내 느긋했던 까닭이 밝혀졌습니다.", "So that is why there was no hurry."),
                new MakjaLine(EndingPrefix + "4.1", "나비 선수는 상품 상자를 골랐습니다.", "Nabi went for the prize's box."),
                new MakjaLine(EndingPrefix + "4.2", "상품은 그대로 두었습니다.", "The prize was left where it was."),
                new MakjaLine(EndingPrefix + "5.1", "까미 선수가 한 번 울었습니다.", "Kkami meowed. Once."),
                new MakjaLine(EndingPrefix + "5.2", "중계석이 잠시 말을 잃었습니다.", "The booth was lost for words."),
                new MakjaLine(CreditsCast, "나온 고양이들", "The Cats"),
                new MakjaLine(CreditsCatArt, "고양이 그림", "Cat art"),
                new MakjaLine(CreditsCatArtModel, "Animagine XL 4.0", "Animagine XL 4.0"),
                new MakjaLine(CreditsCatArtLicense, "CreativeML Open RAIL++-M", "CreativeML Open RAIL++-M"),
                new MakjaLine(CreditsCatArtTools, "ControlNet, IP-Adapter", "ControlNet, IP-Adapter"),
                new MakjaLine(CreditsCatArtToolsLicense, "Apache License 2.0", "Apache License 2.0"),
                new MakjaLine(CreditsDrawn, "골목과 소품 그림", "Alley and item art"),
                new MakjaLine(CreditsDrawnBy, "이 게임의 코드가 그렸습니다", "Drawn by this game's own code"),
                new MakjaLine(CreditsSound, "소리와 음악", "Sound and music"),
                new MakjaLine(CreditsSoundBy, "이 게임의 코드가 만들었습니다", "Synthesized by this game's own code"),
                new MakjaLine(CreditsFonts, "글꼴", "Fonts"),
                new MakjaLine(CreditsFontJua, "Jua (SIL OFL 1.1)", "Jua (SIL OFL 1.1)"),
                new MakjaLine(CreditsFontLiberation, "Liberation Sans (SIL OFL 1.1)", "Liberation Sans (SIL OFL 1.1)"),
                new MakjaLine(CreditsFontEnglish, "Fredoka One (SIL OFL 1.1)", "Fredoka One (SIL OFL 1.1)"),
                new MakjaLine(CreditsLicenses, "글꼴 라이선스 전문", "Full font licenses"),
                new MakjaLine(CreditsThanks, "끝까지 함께해 주어 고맙습니다", "Thank you for playing"),
                new MakjaLine(CreditsThanksNote, "골목은 내일도 열려 있습니다", "The alley is open tomorrow, too"),
                new MakjaLine(LeagueTitle, "매운맛 리그", "Spicy League"),
                new MakjaLine(LeagueCrowned, "왕관!", "Crowned!"),
                new MakjaLine(CupShort, "골목대장배", "Alley Cup"),
                new MakjaLine(RoundPrefix + "SpicyAlley", "매운 골목", "Spicy Alley"),
                new MakjaLine(RoundPrefix + "SpicyRooftop", "매운 옥상", "Spicy Roof"),
                new MakjaLine(RoundPrefix + "SpicyMarket", "매운 시장", "Spicy Market"),
                new MakjaLine(RoundPrefix + "SpicyLiving", "매운 거실", "Spicy Lounge"),
                new MakjaLine(StoryPrefix + "SpicyAlley.1", "같은 골목, 이번에는 뒷길입니다.", "Same alley, but the back way in."),
                new MakjaLine(StoryPrefix + "SpicyAlley.2", "털실이 굴러옵니다. 고양이보다 큽니다.", "Yarn is rolling in. Bigger than a cat."),
                new MakjaLine(StoryPrefix + "SpicyRooftop.1", "오늘 옥상에서는 모두가 풍선입니다.", "Everyone is a balloon up here today."),
                new MakjaLine(StoryPrefix + "SpicyRooftop.2", "살짝 밀어도 멀리 갑니다.", "One small shove goes a long way."),
                new MakjaLine(StoryPrefix + "SpicyMarket.1", "생선보다 오이가 많은 날입니다.", "More cucumbers than fish today."),
                new MakjaLine(StoryPrefix + "SpicyMarket.2", "까미 선수, 발밑만 보고 걷습니다.", "Kkami is watching every step."),
                new MakjaLine(StoryPrefix + "SpicyLiving.1", "소품이 자꾸 다시 채워집니다.", "The items keep refilling."),
                new MakjaLine(StoryPrefix + "SpicyLiving.2", "치우는 고양이는 없습니다.", "No cat is tidying up."),
                new MakjaLine(DailyTitle, "오늘의 골목", "Daily Alley"),
                new MakjaLine(DailyNoResult, "하루 한 골목, 몇 번이든 다시 합니다", "One alley a day, as many tries as you like"),
                new MakjaLine(DailyWonSeconds, "오늘의 최고: {0}초, 승리", "Today's best: {0} s, won"),
                new MakjaLine(DailyWonPercent, "오늘의 최고: {0}%, 승리", "Today's best: {0}%, won"),
                new MakjaLine(DailyLostSeconds, "오늘의 최고: {0}초, 아직 못 이김", "Today's best: {0} s, no win yet"),
                new MakjaLine(DailyLostPercent, "오늘의 최고: {0}%, 아직 못 이김", "Today's best: {0}%, no win yet"),
                new MakjaLine(FreeTitle, "자유 대전", "Free Match"),
                new MakjaLine(FreeMap, "맵", "Map"),
                new MakjaLine(FreeCourse, "코스", "Course"),
                new MakjaLine(FreePartner, "짝꿍", "Partner"),
                new MakjaLine(FreeEnemy, "상대", "Rivals"),
                new MakjaLine(FreeLevel, "난이도", "Level"),
                new MakjaLine(FreeOrder, "순서", "Order"),
                new MakjaLine(FreeRunFirst, "먼저 뚫기", "Run first"),
                new MakjaLine(FreeBlockFirst, "먼저 막기", "Block first"),
                new MakjaLine(FreeBestRun, "가장 빨리 뚫기", "Fastest run"),
                new MakjaLine(FreeBestHold, "가장 오래 막기", "Longest hold"),
                new MakjaLine(FreeNoRecord, "아직 없음", "None yet"),
                new MakjaLine(FreeNotCounted, "이 조건의 경기는 기록에 남지 않습니다", "This setup does not count for records"),
                new MakjaLine(RecordSeconds, "{0}초", "{0} s"),
                new MakjaLine(RecordStopped, "{0}초 ({1}% 지점)", "{0} s (at {1}%)"),
                new MakjaLine(LevelPrefix + "Gentle", "순한 맛", "Mild"),
                new MakjaLine(LevelPrefix + "Normal", "보통", "Normal"),
                new MakjaLine(LevelPrefix + "Hard", "매운맛", "Spicy"),
                new MakjaLine(MutatorPrefix + "Balloon", "풍선 날", "Balloon Day"),
                new MakjaLine(MutatorPrefix + "Cucumbers", "오이 풍년", "Cucumber Harvest"),
                new MakjaLine(MutatorPrefix + "GiantYarn", "거대 털실", "Giant Yarn"),
                new MakjaLine(MutatorPrefix + "ItemFeast", "소품 잔치", "Item Feast"),
                new MakjaLine(MutatorNotePrefix + "Balloon", "누구든 밀치면 훨씬 멀리 날아갑니다", "Every shove sends cats much farther"),
                new MakjaLine(MutatorNotePrefix + "Cucumbers", "코스 곳곳에 오이가 놓여 있습니다", "Cucumbers lie all along the course"),
                new MakjaLine(MutatorNotePrefix + "GiantYarn", "결승선에서 큰 털실이 굴러 내려옵니다", "Giant yarn rolls down from the finish"),
                new MakjaLine(MutatorNotePrefix + "ItemFeast", "쓴 소품이 자꾸 다시 채워집니다", "Used items keep refilling"),
                new MakjaLine(NoMutator, "변형 규칙 없음", "No Special Rule"),
                new MakjaLine(NoMutatorNote, "늘 하던 그대로", "Just the usual alley"),
                new MakjaLine(StickersTitle, "스티커북", "Stickers"),
                new MakjaLine(StickerKindPrefix + "Skill", "솜씨", "Skills"),
                new MakjaLine(StickerKindPrefix + "Mishap", "사고", "Mishaps"),
                new MakjaLine(StickerKindPrefix + "Progress", "진행", "Feats"),
                new MakjaLine(OpeningTitle, "골목이 더 열렸습니다", "The alley just got bigger"),
                new MakjaLine(OpeningLeague, "네 골목의 뒷길, 왕관 하나", "Four back ways, one crown"),
                new MakjaLine(OpeningDaily, "날마다 새 판 하나, 달력에 발도장", "A new match every day, stamped"),
                new MakjaLine(OpeningFree, "맵도 짝꿍도 규칙도 마음대로", "Your map, your partner, your rules"),
                new MakjaLine(OpeningStickers, "솜씨와 사고를 모으는 스물네 장", "24 stickers for skills and mishaps"),
                new MakjaLine(OpeningClose, "둘러보기", "Look Around"),
                new MakjaLine(NewsSticker, "새 스티커", "New sticker"),
                new MakjaLine(NewsCrown, "왕관을 쓰다", "Crown earned"),
                new MakjaLine(NewsStamp, "발도장 꾹", "Day stamped"),
                new MakjaLine(NewsRun, "새 뚫기 기록", "Best run yet"),
                new MakjaLine(NewsHold, "새 막기 기록", "Best hold yet"),
                new MakjaLine(NewsMore, "스티커와 기록", "And more"),
                new MakjaLine(NewsMoreCount, "{0}개 더", "+{0}"),
                new MakjaLine(ReplayTitle, "다시 보기", "Replay"),
                new MakjaLine(ReplaySkip, "화면을 누르면 넘어가요", "Tap to skip"),
                new MakjaLine(ResultToSetup, "다시 고르기", "Change Setup"),
                new MakjaLine(ResultToCalendar, "달력으로", "Calendar"),
                new MakjaLine(OnlineMenuTitle, "멈추지 않는 경기예요", "This match can't pause"),
                new MakjaLine(OnlineMenuNote, "나가면 상대는 AI와 이어서 해요", "If you leave, an AI takes your spot"),

                // 같은 편에 사람이 있으면 남는 것은 상대만이 아니다 (2:2, 협동. S7c)
                new MakjaLine(OnlineMenuNoteTeam, "나가면 남은 사람들은 AI와 이어서 해요", "If you leave, an AI takes your spot"),

                // 온라인의 동률은 먼저 달린 편이 이긴다 (관점 없는 규칙, M2 §3.7): "도전자" 는 기기마다 다른 사람이라 쓰지 않는다
                new MakjaLine(ResultTieOnline, "판정: 먼저 달린 쪽이 조금 더 귀여웠음", "Judges: the first runners were cuter"),
                new MakjaLine(OnlineMute, "상대 이모트 끄기", "Mute Rival Emotes"),
                new MakjaLine(OnlineUnmute, "상대 이모트 켜기", "Show Rival Emotes"),
                new MakjaLine(OnlineWaiting, "상대를 기다리는 중", "Waiting for your rival"),
                new MakjaLine(FoldTitle, "경기를 이어갈 수 없어요", "The match can't go on"),
                new MakjaLine(FoldPrefix + FoldCause.Disconnected, "상대와 연결이 끊겼어요", "The connection was lost"),
                new MakjaLine(FoldPrefix + FoldCause.Replaced, "오래 닿지 않아 AI가 자리를 이어받았어요", "You were away too long, so an AI took your spot"),
                new MakjaLine(FoldPrefix + FoldCause.Desync, "두 기기의 경기가 서로 달라졌어요", "The two devices fell out of step"),
                new MakjaLine(FoldPrefix + FoldCause.Mismatch, "두 기기의 게임 버전이 달라요", "The two devices run different versions"),
                new MakjaLine(ResultNotePrefix + ResultNote.FinishedAlone, "방장과 끊겨 각자 끝냈어요", "Host lost: each side finished alone"),
                new MakjaLine(ResultNotePrefix + ResultNote.RivalGone, "상대가 나가 AI가 이어 뛰었어요", "Rival left: an AI finished the run"),
                new MakjaLine(ResultNotePrefix + ResultNote.FriendLeft, "친구가 방을 나갔어요", "Your friend left the room"),
                new MakjaLine(ResultNotePrefix + ResultNote.RoomClosed, "방이 닫혔어요", "The room has closed"),
                new MakjaLine(ResultNotePrefix + ResultNote.AllyGone, "짝꿍이 나가 AI가 이어 뛰었어요", "Partner left: an AI finished the run"),
                new MakjaLine(ResultNotePrefix + ResultNote.NotCounted, "혼자 끝낸 판이라 세지 않아요", "Finished alone: this game isn't counted"),

                // 친구와 온라인 (M2 S6b). 처음 온 사람이 설명 없이 1분 안에 시작하게: 무엇을 하는지 한 번, 그 뒤로는 단추의 글이 길을 말한다.
                new MakjaLine(TitleOnline, "친구와 온라인", "Play Online"),
                new MakjaLine(OnlineIntroTitle, "친구와 온라인", "Play Online"),
                new MakjaLine(OnlineIntroMeet, "친구 넷까지, 겨루거나 한편이 돼요", "Up to 4 friends: face off or team up"),
                new MakjaLine(OnlineIntroCode, "한 명이 방을 만들고, 나머지는 방 코드를 넣으면 만나요", "One of you creates a room, the others join with its code"),
                new MakjaLine(OnlineIntroSave, "온라인 경기는 내 기록과 진행을 바꾸지 않아요", "Online matches never change your records or progress"),
                new MakjaLine(OnlineIntroOk, "알겠어요", "Got It"),
                new MakjaLine(OnlineDoorNote, "방을 만들면 친구에게 알려 줄 코드가 나와요", "Create a room to get a code for your friend"),
                new MakjaLine(OnlineCreate, "방 만들기", "Create Room"),
                new MakjaLine(OnlineJoin, "코드로 들어가기", "Join with Code"),
                new MakjaLine(OnlineCodeTitle, "방 코드를 넣어 주세요", "Enter the room code"),
                new MakjaLine(OnlineCodeDigits, "숫자 {0}자리예요", "It's {0} digits"),
                new MakjaLine(OnlineCodeLetters, "글자와 숫자 {0}자리예요", "It's {0} letters and digits"),
                new MakjaLine(OnlineCodeBad, "코드는 {0}자리예요. 다시 확인해 주세요", "Codes have {0} characters. Check it again"),
                new MakjaLine(OnlineCodeNoPaste, "복사해 둔 코드가 없어요", "There's no code on the clipboard"),
                new MakjaLine(OnlinePaste, "붙여 넣기", "Paste"),
                new MakjaLine(OnlineEnter, "들어가기", "Join"),
                new MakjaLine(OnlinePreparing, "온라인을 준비하는 중", "Getting ready"),
                new MakjaLine(OnlineCreating, "방을 만드는 중", "Creating the room"),
                new MakjaLine(OnlineJoining, "방을 찾는 중", "Looking for the room"),
                new MakjaLine(OnlineGreeting, "방장과 인사하는 중", "Saying hello to the host"),
                new MakjaLine(OnlineCancel, "취소", "Cancel"),

                // 들어가지 못했거나 방이 닫힌 까닭: 한 줄, 그리고 다음 행동 (TroubleNext). 버전이 다르면 누가 업데이트할지 말한다.
                new MakjaLine(TroublePrefix + RoomTrouble.BadCode, "그런 방이 없어요. 코드를 다시 확인해 주세요", "No room has that code. Check it again"),
                new MakjaLine(TroublePrefix + RoomTrouble.RoomFull, "방이 가득 찼어요", "That room is full"),
                new MakjaLine(TroublePrefix + RoomTrouble.NoConnection, "인터넷에 연결되어 있지 않아요", "You're not connected to the internet"),
                new MakjaLine(TroublePrefix + RoomTrouble.TimedOut, "응답이 없어요. 잠시 뒤에 다시 해 주세요", "No answer. Try again in a moment"),
                new MakjaLine(TroublePrefix + RoomTrouble.Refused, "지금은 온라인을 쓸 수 없어요", "Online play isn't available right now"),
                new MakjaLine(TroublePrefix + RoomTrouble.UpdateMine, "내 게임이 옛 버전이에요. 업데이트한 뒤에 만나요", "Your game is out of date. Update it to play"),
                new MakjaLine(TroublePrefix + RoomTrouble.UpdateHost, "방장의 게임이 옛 버전이에요. 방장이 업데이트해야 해요", "The host's game is out of date. They need to update"),
                new MakjaLine(TroublePrefix + RoomTrouble.UpdateBoth, "두 기기의 게임 버전이 달라요. 둘 다 최신으로 맞춰 주세요", "Your versions differ. Both of you update to the latest"),
                new MakjaLine(TroublePrefix + RoomTrouble.DeviceClass, "이 기기와 방장의 기기는 함께 할 수 없는 조합이에요", "This device can't play with the host's device"),
                new MakjaLine(TroublePrefix + RoomTrouble.MatchRunning, "경기가 한창이에요. 끝난 뒤에 들어가 주세요", "A match is running. Join when it ends"),
                new MakjaLine(TroublePrefix + RoomTrouble.HostLeft, "방장이 나가서 방이 닫혔어요", "The host left, so the room closed"),
                new MakjaLine(TroublePrefix + RoomTrouble.HostSilent, "방장과 연결이 끊겨 방이 닫혔어요", "The host went quiet, so the room closed"),
                new MakjaLine(TroublePrefix + RoomTrouble.Dropped, "방과 연결이 끊겼어요", "You lost the connection to the room"),
                new MakjaLine(TroublePrefix + RoomTrouble.SlowLoad, "경기를 여는 데 너무 오래 걸려 방에서 나왔어요", "The match took too long to open, so you left the room"),
                new MakjaLine(TroublePrefix + RoomTrouble.RoomDied, "자리를 비운 사이 방이 닫혔어요", "The room closed while you were away"),
                new MakjaLine(TroublePrefix + RoomTrouble.Lost, "연결이 끊겼어요", "The connection was lost"),
                new MakjaLine(TroublePrefix + RoomTrouble.Broken, "온라인을 준비하지 못했어요", "Couldn't get online play ready"),
                new MakjaLine(TroubleNextPrefix + TroubleNext.Retry, "다시 해 보기", "Try Again"),
                new MakjaLine(TroubleNextPrefix + TroubleNext.EditCode, "코드 다시 넣기", "Edit Code"),
                new MakjaLine(TroubleNextPrefix + TroubleNext.Create, "새 방 만들기", "New Room"),

                // 방 화면
                new MakjaLine(RoomTitle, "우리 방", "Our Room"),
                new MakjaLine(RoomCodeCaption, "방 코드", "Room Code"),
                new MakjaLine(RoomCopy, "복사", "Copy"),
                new MakjaLine(RoomShare, "공유", "Share"),

                // 공유 창에 건네는 초대 문장. 코드가 맨 끝이고, 문장에는 숫자도 대문자뿐인 낱말도 없다: 통째로 붙여 넣은 글에서 코드가 하나만 찾아진다 (시험이 지킨다)
                new MakjaLine(RoomShareText, GameName.Korean + " 같이 해요! 방 코드: {0}", "Play " + GameName.English + " with me! Room code: {0}"),
                new MakjaLine(RoomHostNote, "내가 방장이에요. 내가 나가면 방이 닫혀요", "You're the host. If you leave, the room closes"),
                new MakjaLine(RoomGuestNote, "방장이 나가면 방이 닫혀요", "If the host leaves, the room closes"),
                new MakjaLine(RoomTagHost, "방장", "Host"),
                new MakjaLine(RoomTagReady, "준비 완료", "Ready"),
                new MakjaLine(RoomTagPicking, "고르는 중", "Choosing"),
                new MakjaLine(RoomTagAi, "AI", "AI"),
                new MakjaLine(RoomMine, "나", "You"),
                new MakjaLine(RoomAnyCourse, "아무 코스나", "Any Course"),
                new MakjaLine(RoomMove, "편 바꾸기", "Switch Team"),
                new MakjaLine(RoomStart, "경기 시작", "Start Match"),
                new MakjaLine(RoomReady, "준비 완료!", "I'm Ready!"),
                new MakjaLine(RoomUnready, "준비 풀기", "Not Ready"),
                new MakjaLine(RoomPressReady, "다 골랐으면 준비를 눌러 주세요", "Tap ready when you're set"),
                new MakjaLine(RoomWaitHost, "방장이 시작하기를 기다려요", "Waiting for the host to start"),
                new MakjaLine(RoomOpening, "경기를 여는 중", "Opening the match"),
                new MakjaLine(RoomBusy, "앞 경기가 끝나기를 기다려요", "Waiting for the last match to wrap up"),

                // 앞 경기는 끝났고 결과를 본 친구가 한 판 더와 방으로 가운데 고르는 중이다 (S7d)
                new MakjaLine(RoomChoosing, "친구가 고르기를 기다려요", "Waiting for your friend to choose"),
                new MakjaLine(RoomLocked, "준비를 풀어야 바꿀 수 있어요", "Undo ready to change this"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.None, "모두 준비됐어요. 시작해 볼까요?", "Everyone's ready. Start when you like"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.NotHost, "방장만 시작할 수 있어요", "Only the host can start"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.WrongPhase, "지금은 시작할 수 없어요", "Can't start right now"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.NeedPeople, "친구에게 방 코드를 알려 주세요", "Share the room code with your friend"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.ModeClosed, "같은 편으로는 아직 할 수 없어요. 한 명이 자리를 옮겨 주세요", "Same-team play isn't open yet. One of you switch seats"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.NotReady, "친구가 준비하기를 기다려요", "Waiting for your friend to get ready"),
                new MakjaLine(RoomBlockPrefix + RoomStartBlock.Measuring, "잠깐만요, 준비하는 중이에요", "One moment, getting ready"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.FriendJoined, "친구가 들어왔어요!", "Your friend is here!"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.FriendLeft, "친구가 나갔어요", "Your friend left"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.MatchCanceled, "경기를 열지 못해 방으로 돌아왔어요", "The match couldn't open, so you're back here"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.AskRejected, "방금 고른 것은 바꾸지 못했어요", "That choice didn't go through"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.GuestOutdated, "들어오려던 친구의 게임이 옛 버전이에요", "A friend tried to join with an old version"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.HostOutdated, "들어오려던 친구의 게임이 더 새 버전이에요. 내 게임을 업데이트해 주세요", "A friend has a newer version. Update your game"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.GuestOtherClass, "들어오려던 친구의 기기와는 함께 할 수 없어요", "A friend's device can't play with this one"),
                new MakjaLine(RoomNoticePrefix + RoomNotice.CodeCopied, "코드를 복사했어요. 친구에게 보내 주세요", "Code copied. Send it to your friend"),

                // 방에서 한 경기의 결과와 기다림
                new MakjaLine(ResultAgainOnline, "한 판 더", "Rematch"),
                new MakjaLine(ResultAgainWaiting, "친구를 기다리는 중", "Waiting for Friend"),
                new MakjaLine(ResultAgainFriend, "한 판 더! 친구가 기다려요", "Rematch! Friend's Ready"),
                new MakjaLine(ResultToRoom, "방으로", "To Room"),
                new MakjaLine(HoldTitle, "친구의 기기를 기다리는 중", "Waiting for your friend's device"),
                new MakjaLine(HoldNote, "경기를 여는 데 조금 걸리고 있어요", "The match is taking a moment to open"),

                // 사람 2–4명과 협동 (M2 S7b). 방 화면의 모양 한 줄: 지금 시작하면 무엇으로 열리는가와 그 모양의 귀띔.
                new MakjaLine(RoomModePrefix + RoomShape.Alone, "친구를 기다리는 중", "Waiting for friends"),
                new MakjaLine(RoomModePrefix + RoomShape.Duel, "1:1 (한 판)", "1-on-1 (one game)"),
                new MakjaLine(RoomModePrefix + RoomShape.Coop, "함께 AI에 맞서기 (먼저 2승)", "Co-op vs AI (first to 2)"),
                new MakjaLine(RoomModePrefix + RoomShape.TwoOnOne, "2 대 1 (먼저 2승)", "2-on-1 (first to 2)"),
                new MakjaLine(RoomModePrefix + RoomShape.TwoOnTwo, "2:2 (먼저 2승)", "2-on-2 (first to 2)"),
                new MakjaLine(RoomModeHintPrefix + RoomShape.Alone, "넷까지 모여 편을 짤 수 있어요", "Up to four can join and pick sides"),
                new MakjaLine(RoomModeHintPrefix + RoomShape.Duel, "편을 바꾸면 둘이 함께 AI에 맞서요", "Switch teams to play co-op vs AI"),
                new MakjaLine(RoomModeHintPrefix + RoomShape.TwoOnOne, "둘인 편은 판마다 번갈아 달려요", "The pair takes turns each game"),
                new MakjaLine(RoomModeHintPrefix + RoomShape.TwoOnTwo, "같은 편끼리 판마다 번갈아 달려요", "Teammates take turns each game"),
                new MakjaLine(RoomLevelNormal, "AI 상대: 보통", "AI rivals: Normal"),
                new MakjaLine(RoomLevelGentle, "AI 상대: 순한 맛", "AI rivals: Mild"),

                // 시리즈: 대진 카드의 몇째 판과 승수, 결과 카드의 승수 (도중, 끝), 큰 단추
                new MakjaLine(OnlineSeries, "{2}번째 판, 우리 {0} : {1} 상대", "Game {2}, Us {0} : {1} Them"),
                new MakjaLine(OnlineSeriesAfter, "{2}번째 판 끝! 우리 {0} : {1} 상대", "Game {2} done! Us {0} : {1} Them"),
                new MakjaLine(OnlineSeriesWon, "시리즈 승리! 우리 {0} : {1} 상대", "Series won! Us {0} : {1} Them"),
                new MakjaLine(OnlineSeriesLost, "시리즈는 내줬다. 우리 {0} : {1} 상대", "Series lost. Us {0} : {1} Them"),
                new MakjaLine(ResultNextOnline, "다음 판", "Next Game"),
                new MakjaLine(ResultNextFriend, "다음 판! 친구가 기다려요", "Next Game! Friend's Ready"),

                // 방장이 혼자 끝내 세지 않은 판을 다시 하려는데 친구가 먼저 눌렀다 (S7d). 큰 단추의 글은 혼자 하는 경기의 "다시 하기" 그대로다.
                new MakjaLine(ResultRetryFriend, "다시 하기! 친구가 기다려요", "Play Again! Friend's Ready"),

                // 같은 편에 사람이 또 있다: 이 판에 누가 달리는가, 쉬는 턴
                new MakjaLine(CardTurnPrefix + "meFirst", "이번 판은 내가 달려요. 우리가 먼저!", "You run this game. We go first!"),
                new MakjaLine(CardTurnPrefix + "meSecond", "이번 판은 내가 달려요. 먼저 막아요", "You run this game. We block first"),
                new MakjaLine(CardTurnPrefix + "mateFirst", "이번 판은 짝꿍이 달려요. 우리가 먼저!", "Partner runs this game. We go first!"),
                new MakjaLine(CardTurnPrefix + "mateSecond", "이번 판은 짝꿍이 달려요. 먼저 막아요", "Partner runs this game. We block first"),
                new MakjaLine(CardNextRest, "이번엔 짝꿍이 달린다", "Partner's turn to run"),
                new MakjaLine(HudRest, "응원", "CHEER"),
                new MakjaLine(BannerRest, "응원하자!", "Cheer them on!"),
                new MakjaLine(BannerRestHint, "이번 턴은 짝꿍이 달려요", "Your partner runs this turn"),
                new MakjaLine(RestThenBlock, "지금은 응원! 다음 턴에 함께 막아요", "Cheer now. You block next turn"),
                new MakjaLine(RestThenRun, "지금은 응원! 다음 판엔 내가 달려요", "Cheer now. You run next game"),
                new MakjaLine(RestLast, "지금은 응원! 이번 판의 마지막 턴이에요", "Cheer now. Last turn of this game"),
                new MakjaLine(PickReady, "골랐어요!", "Ready!"),
                new MakjaLine(PickMineChoosing, "나: 고르는 중", "You: choosing"),
                new MakjaLine(PickMineLocked, "나: 다 골랐어요!", "You: ready!"),
                new MakjaLine(PickRivalChoosing, "상대: 고르는 중", "Rival: choosing"),
                new MakjaLine(PickRivalLocked, "상대: 다 골랐어요!", "Rival: ready!"),

                // 사람이 모는 고양이를 부르는 이름 (M2 T1). 시안 A: 고른 털, 같은 털이 둘이면 번호. 대진 카드의 이름 칸에 들어가는 길이여야 한다.
                new MakjaLine(CastNames.FurKeyPrefix + "CheeseTabby", "치즈 태비", "Cheese"),
                new MakjaLine(CastNames.FurKeyPrefix + "CheeseTabby.1", "치즈 1번", "Cheese 1"),
                new MakjaLine(CastNames.FurKeyPrefix + "CheeseTabby.2", "치즈 2번", "Cheese 2"),
                new MakjaLine(CastNames.FurKeyPrefix + "CheeseTabby.3", "치즈 3번", "Cheese 3"),
                new MakjaLine(CastNames.FurKeyPrefix + "CheeseTabby.4", "치즈 4번", "Cheese 4"),
                new MakjaLine(CastNames.FurKeyPrefix + "Tuxedo", "턱시도", "Tuxedo"),
                new MakjaLine(CastNames.FurKeyPrefix + "Tuxedo.1", "턱시도 1번", "Tuxedo 1"),
                new MakjaLine(CastNames.FurKeyPrefix + "Tuxedo.2", "턱시도 2번", "Tuxedo 2"),
                new MakjaLine(CastNames.FurKeyPrefix + "Tuxedo.3", "턱시도 3번", "Tuxedo 3"),
                new MakjaLine(CastNames.FurKeyPrefix + "Tuxedo.4", "턱시도 4번", "Tuxedo 4"),
                new MakjaLine(CastNames.FurKeyPrefix + "GreyTabby", "회색 태비", "Grey"),
                new MakjaLine(CastNames.FurKeyPrefix + "GreyTabby.1", "회색 1번", "Grey 1"),
                new MakjaLine(CastNames.FurKeyPrefix + "GreyTabby.2", "회색 2번", "Grey 2"),
                new MakjaLine(CastNames.FurKeyPrefix + "GreyTabby.3", "회색 3번", "Grey 3"),
                new MakjaLine(CastNames.FurKeyPrefix + "GreyTabby.4", "회색 4번", "Grey 4"),

                // 시안 B: 보는 쪽에서의 자리. 나는 주인공 (cat.Hero) 그대로다.
                new MakjaLine(CastNames.RivalKey, "도전자", "Rival"),
                new MakjaLine(CastNames.AllyKey, "동료", "Ally"),
                new MakjaLine(StickerPrefix + "Untouched", "털끝 하나", "Not a Hair"),
                new MakjaLine(StickerHowPrefix + "Untouched", "한 번도 날아가거나 놀라지 않고 완주하기", "Finish a run without being knocked or spooked"),
                new MakjaLine(StickerPrefix + "PhotoFinish", "사진 판독", "Photo Finish"),
                new MakjaLine(StickerHowPrefix + "PhotoFinish", "나중에 달려 0.1초 안쪽의 차이로 이기기", "Run second and win by 0.1 s or less"),
                new MakjaLine(StickerPrefix + "LastInch", "코앞에서", "So Near"),
                new MakjaLine(StickerHowPrefix + "LastInch", "결승선 3m 안까지 온 상대를 막아 내고 이기기", "Stop the rivals within 3 m of the line and win"),
                new MakjaLine(StickerPrefix + "HeavyCounter", "받아치기 한 방", "Big Counter"),
                new MakjaLine(StickerHowPrefix + "HeavyCounter", "헛친 상대를 모아 친 한 방으로 날리기", "Answer a whiff with a charged shove"),
                new MakjaLine(StickerPrefix + "TripleStrike", "고양이 볼링", "Cat Bowling"),
                new MakjaLine(StickerHowPrefix + "TripleStrike", "한 번 달리는 동안, 날린 상대로 남은 상대를 세 번 쓰러뜨리기", "In one run, bowl a rival into the other 3 times"),
                new MakjaLine(StickerPrefix + "YarnReturn", "반송 처리", "Return to Sender"),
                new MakjaLine(StickerHowPrefix + "YarnReturn", "날아온 털실을 쳐 돌려보내 상대를 맞히기", "Shove a yarn ball back into a rival"),
                new MakjaLine(StickerPrefix + "BoxWall", "상자 요새", "Box Fortress"),
                new MakjaLine(StickerHowPrefix + "BoxWall", "상자 하나로 정면의 밀치기를 두 번 막기", "Block two shoves with a single box"),
                new MakjaLine(StickerPrefix + "SpringOver", "머리 위로 실례", "Pardon My Paws"),
                new MakjaLine(StickerHowPrefix + "SpringOver", "용수철로 한 번에 상대 둘의 머리 위를 넘기", "Fly over both rivals in one spring jump"),
                new MakjaLine(StickerPrefix + "CucumberCombo", "오이 한 접시", "Cucumber Combo"),
                new MakjaLine(StickerHowPrefix + "CucumberCombo", "내 오이에 놀라 굳은 상대를 밀치기", "Shove a rival frozen by your cucumber"),
                new MakjaLine(StickerPrefix + "VacuumSweep", "골목 대청소", "Clean Sweep"),
                new MakjaLine(StickerHowPrefix + "VacuumSweep", "청소기를 한 번 타고 상대 둘을 다 밀어내기", "Bump both rivals in one vacuum ride"),
                new MakjaLine(StickerPrefix + "NewGap", "길은 만드는 것", "Make a Way"),
                new MakjaLine(StickerHowPrefix + "NewGap", "상자 더미를 무너뜨리고 바로 그 자리로 지나가기", "Break a box pile and pass right through it"),
                new MakjaLine(StickerPrefix + "OwnGoal", "친절한 배웅", "Kind Send-off"),
                new MakjaLine(StickerHowPrefix + "OwnGoal", "막다가 깃발 고양이를 앞으로 날려 길목을 통과시켜 주기", "Shove the flag cat forward through a gap"),
                new MakjaLine(StickerPrefix + "OwnCucumber", "내 오이에 내가", "My Own Medicine"),
                new MakjaLine(StickerHowPrefix + "OwnCucumber", "내가 놓은 오이에 내가 놀라기", "Get spooked by your own cucumber"),
                new MakjaLine(StickerPrefix + "BowledPartner", "미안, 짝꿍", "Sorry, Partner"),
                new MakjaLine(StickerHowPrefix + "BowledPartner", "막다가 날린 상대로 짝꿍까지 쓰러뜨리기", "While blocking, bowl a rival into your partner"),
                new MakjaLine(StickerPrefix + "VacuumCrash", "면허 없음", "No License"),
                new MakjaLine(StickerHowPrefix + "VacuumCrash", "청소기를 타고 벽에 박기", "Ride the vacuum into a wall"),
                new MakjaLine(StickerPrefix + "LentSpring", "발판 빌려주기", "Spring Lender"),
                new MakjaLine(StickerHowPrefix + "LentSpring", "내 용수철을 상대가 밟고 날아가게 하기", "Let a rival fly off your spring pad"),
                new MakjaLine(StickerPrefix + "FellAndFinished", "두 번 떨어진 영웅", "Twice Fallen"),
                new MakjaLine(StickerHowPrefix + "FellAndFinished", "한 번 달리는 동안 지붕에서 두 번 떨어지고도 완주하기", "Fall off the roof twice in a run and still finish"),
                new MakjaLine(StickerPrefix + "PassingHelp", "지나가던 도움", "Passing Help"),
                new MakjaLine(StickerHowPrefix + "PassingHelp", "내가 날린 상대를 지나가던 장화나 청소기가 또 밀게 하기", "Have a passing boot or vacuum bump a rival you shoved"),
                new MakjaLine(StickerPrefix + "Champion", "골목대장", "Alley Champ"),
                new MakjaLine(StickerHowPrefix + "Champion", "제1회 골목대장배 우승하기", "Win the 1st Annual Alley Cup"),
                new MakjaLine(StickerPrefix + "NoGentle", "우유는 사양", "No Milk, Thanks"),
                new MakjaLine(StickerHowPrefix + "NoGentle", "골목대장배의 네 판을 모두 순한 맛 없이 이기기", "Win all four cup rounds without going Mild"),
                new MakjaLine(StickerPrefix + "SpicyCrown", "매운맛 왕관", "Spicy Crown"),
                new MakjaLine(StickerHowPrefix + "SpicyCrown", "매운맛 리그의 네 판을 모두 이기기", "Win all four Spicy League rounds"),
                new MakjaLine(StickerPrefix + "DailyWin", "오늘의 주인", "Today's Champ"),
                new MakjaLine(StickerHowPrefix + "DailyWin", "오늘의 골목에서 한 번 이기기", "Win a Daily Alley match"),
                new MakjaLine(StickerPrefix + "EveryItem", "만물상", "One of Everything"),
                new MakjaLine(StickerHowPrefix + "EveryItem", "다섯 소품을 하나씩 들고 모두 이겨 보기", "Win at least once with each of the five items"),
                new MakjaLine(StickerPrefix + "EveryCourse", "골목 지도", "Alley Map"),
                new MakjaLine(StickerHowPrefix + "EveryCourse", "여덟 코스 모두에 뚫은 기록 남기기", "Set a run record on all eight courses"),
            };
        }

        /// <summary>그 키의 영어 시작 글 (씬 라벨의 견본). 없는 키면 던진다.</summary>
        public static string English(string key)
        {
            MakjaLine line = Array.Find(Lines(), l => l.Key == key);
            return line.Key != null ? line.English : throw new ArgumentException("없는 문구의 키다: " + key, nameof(key));
        }

        /// <summary>표에 없는 키(와 빈 글)만 채운다. 하나라도 더했으면 true.</summary>
        public static bool AddMissing()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            if (collection == null)
            {
                throw new InvalidOperationException("문구의 표가 없다: " + GameText.TableName + ". MakjaLocalization.EnsureSettings 를 먼저 부른다");
            }

            bool changed = false;
            var kept = new List<string>();
            foreach (string code in LocaleCodes())
            {
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(code));
                bool tableChanged = false;
                foreach (MakjaLine line in Lines())
                {
                    StringTableEntry entry = table.GetEntry(line.Key);
                    if (entry == null || string.IsNullOrEmpty(entry.Value))
                    {
                        table.AddEntry(line.Key, line.Get(code));
                        tableChanged = true;
                    }
                    else if (entry.Value != line.Get(code))
                    {
                        kept.Add(code + "/" + line.Key);
                    }
                }

                if (tableChanged) EditorUtility.SetDirty(table);
                changed |= tableChanged;
            }

            if (kept.Count > 0)
            {
                CatLog.Warn("[MakjaStrings] KeptTableText: 표의 글이 시작 글과 달라 표의 것을 둔다: " + string.Join(", ", kept));
            }

            if (changed)
            {
                EditorUtility.SetDirty(collection);
                EditorUtility.SetDirty(collection.SharedData);
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
                AssetDatabase.SaveAssets();
            }

            return changed;
        }

        /// <summary>
        /// 고친 시작 글을 표에 다시 쓴다 (AddMissing 은 표에 이미 있는 글을 둔다). 고른 키만, 두 언어 모두. 키 id 는 그대로다. 다시 쓴 칸의 수를 돌려준다.
        /// </summary>
        public static int Reword(IReadOnlyList<string> keys)
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            if (collection == null) throw new InvalidOperationException("문구의 표가 없다: " + GameText.TableName);
            MakjaLine[] lines = Lines();
            int written = 0;
            foreach (string code in LocaleCodes())
            {
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(code));
                foreach (string key in keys)
                {
                    MakjaLine line = Array.Find(lines, l => l.Key == key);
                    if (line.Key == null) throw new ArgumentException("없는 문구의 키다: " + key, nameof(keys));
                    StringTableEntry entry = table.GetEntry(key);
                    if (entry == null) throw new InvalidOperationException("표에 없는 키다 (빌더를 먼저 돌린다): " + code + "/" + key);
                    if (entry.Value == line.Get(code)) continue;
                    entry.Value = line.Get(code);
                    EditorUtility.SetDirty(table);
                    written++;
                }
            }

            if (written > 0) AssetDatabase.SaveAssets();
            return written;
        }
    }
}
