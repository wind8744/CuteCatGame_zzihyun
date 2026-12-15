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
