using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatMakja.Core;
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

        public const string TitleName = "title.name";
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
        public const string ResultOnlyOne = "result.onlyOne";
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
        public const string CardNextRivals = "card.nextRivals";
        public const string MapPrefix = "map.";
        public const string ItemPrefix = "item.";
        public const string ItemNotePrefix = "itemNote.";
        public const string CardPickItem = "card.pickItem";
        public const string CardStart = "card.start";

        // 타이틀
        public const string TitleContinue = "title.continue";
        public const string TitleMaps = "title.maps";
        public const string SaveUsedBackup = "save.usedBackup";
        public const string SaveDamaged = "save.damaged";
        public const string SaveNewer = "save.newer";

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
        public const string PracticeSkip = "practice.skip";
        public const string PracticeSkipKey = "practice.skipKey";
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
        public const string CreditsThanks = "credits.thanks";
        public const string CreditsThanksNote = "credits.thanksNote";

        // 언어 단추의 글. 어느 언어에서나 그 언어 자신의 이름이고 글꼴도 그 언어의 것이다.
        public const string LanguagePrefix = "language.";

        /// <summary>표를 가질 언어. 순서가 언어 단추의 순서다.</summary>
        public static string[] LocaleCodes()
        {
            return new[] { KoreanCode, EnglishCode };
        }

        public static MakjaLine[] Lines()
        {
            return new[]
            {
                // 영어 이름은 아직 가제다 (허브 §15)
                new MakjaLine(TitleName, "뚫냥막냥", "Makja Cats"),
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
                new MakjaLine(ResultOnlyOne, "한 팀만 결승선을 넘었다", "Only one team made it"),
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
                new MakjaLine(CardNextRivals, "상대 바꾸기", "Next Rivals"),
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
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Yarn), "멀리 굴려 맞힌다. 치면 되돌아온다", "Roll it far. A shove sends it back"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Box), "앞에서 치면 튕겨 낸다. 옆과 뒤는 뚫린다", "Blocks the front. Not the sides"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Spring), "밟으면 누구든 화살표 쪽으로 날아간다", "Launches anyone along the arrow"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Cucumber), "가까이 가면 누구든 놀라 뛴다. 나도 그렇다", "Scares any cat nearby. You too"),
                new MakjaLine(ItemNotePrefix + nameof(ItemKind.Vacuum), "턴마다 한 번. 타고 밀고, 단추로 내린다", "Once a turn. Ride, bump, tap to hop off"),
                new MakjaLine(TitleContinue, "이어 하기", "Continue"),
                new MakjaLine(TitleMaps, "맵 골라 보기", "Pick a Map"),
                new MakjaLine(SaveUsedBackup, "저장이 깨져 바로 앞의 저장에서 이어집니다", "Save damaged. Restored the previous one"),
                new MakjaLine(SaveDamaged, "저장을 읽지 못해 처음부터입니다. 원본은 남겨 두었습니다", "Save unreadable. Starting fresh, original kept"),
                new MakjaLine(SaveNewer, "더 새 버전의 저장입니다. 게임을 업데이트해 주세요", "This save is from a newer version. Please update"),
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
                new MakjaLine(PracticeSkip, "건너뛰기", "Skip"),
                new MakjaLine(PracticeSkipKey, "Enter", "Enter"),
                new MakjaLine(KeysMove, "WASD 또는 방향키", "WASD or arrow keys"),
                new MakjaLine(KeysShove, "J 또는 스페이스", "J or Space"),
                new MakjaLine(KeysCharge, "J 를 누르고 있다가 떼기", "Hold J, then let go"),
                new MakjaLine(CupTitle, "제1회 골목대장배", "The 1st Alley Cup"),
                new MakjaLine(CupChampion, "우승!", "Champions!"),
                new MakjaLine(CupStart, "출전!", "Enter!"),
                new MakjaLine(CupGentle, "순한 맛으로", "Go Gentle"),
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
                new MakjaLine(ResultGentle, "순한 맛으로", "Go Gentle"),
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
                new MakjaLine(SettingsPractice, "연습 다시", "Practice"),
                new MakjaLine(SettingsFur, "털 바꾸기", "Coats"),
                new MakjaLine(SettingsCredits, "크레딧", "Credits"),
                new MakjaLine(SettingsClose, "닫기", "Done"),
                new MakjaLine(EndingPrefix + "1.1", "제1회 골목대장배, 우승입니다!", "Champions of the 1st Alley Cup!"),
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
                new MakjaLine(CreditsThanks, "끝까지 함께해 주어 고맙습니다", "Thank you for playing"),
                new MakjaLine(CreditsThanksNote, "골목은 내일도 열려 있습니다", "The alley is open tomorrow, too"),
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
    }
}
