using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 엔딩 뒤에 모으는 것: 저장 섹션 records, stickers, daily 와 매운맛 리그의 진행, 그것을 한 번에 적는 MatchLedger (허브 §11.2, §14.2).
    /// 깨진 경우를 먼저 본다. 실제 저장 폴더는 쓰지 않는다.
    /// </summary>
    public sealed class KeepsakeTests
    {
        private const long Start = 1_700_000_000L;
        private const string OldGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSave.json";

        // campaign 섹션이 버전 1 이던 때의 여섯 섹션. 고치지 않는다: 이미 깔린 게임이 가진 형식이다.
        private const string OldFullGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveFull.json";
        private const string FullGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveFull2.json";
        private const string GoodCourse = "{\"_id\":\"AlleyA\",\"_run\":2000,\"_hold\":3000,\"_reach\":500}";
        private const string GoodDay = "{\"_day\":20261215,\"_course\":\"AlleyA\",\"_won\":1,\"_run\":2000,\"_reach\":1000}";

        private string _folder;
        private long _now;
        private CupAsset _cup;
        private CupAsset _league;
        private MatchMenuAsset _menu;

        private string MainFile => Path.Combine(_folder, SaveSystem.FileName);
        private string BackupFile => MainFile + ".bak";

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
            _now = Start;
            _cup = MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup);
            _league = MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.League);
            _menu = MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        // ---- 저장 파일 ----

        [Test]
        public void Save_WholeFile_MatchesTheGoldenText()
        {
            // 이 글은 저장 파일의 형식이다. 바뀌었다면 이미 깔린 게임의 진행을 읽을 수 있는지부터 따진다 (버전을 올리고 옮기는 길을 만든다).
            PlayThrough(false);
            Assert.AreEqual(File.ReadAllText(FullGolden).TrimEnd(), File.ReadAllText(MainFile));
        }

        [TestCase(OldFullGolden)]
        [TestCase(FullGolden)]
        public void Load_GoldenFile_RestoresEverything(string golden)
        {
            Directory.CreateDirectory(_folder);
            File.Copy(golden, MainFile);
            Session session = Open();

            Assert.AreEqual(SaveLoadProblem.None, session.Saves.LoadProblem);
            Assert.IsTrue(session.Cup.IsChampion);
            Assert.IsTrue(session.League.IsChampion);
            Assert.AreEqual(1900, session.Records.RunOf("AlleyA"));
            Assert.AreEqual(3600, session.Records.HoldOf("AlleyA").Ticks);
            Assert.AreEqual(620, session.Records.HoldOf("AlleyA").Reach);
            Assert.IsTrue(session.Diary.TryGet(Day(20261216), out DailyResult day));
            Assert.IsTrue(day.IsWon);
            Assert.IsTrue(session.Diary.TryGet(Day(20261217), out day));
            Assert.IsFalse(day.IsWon);
            Assert.AreEqual(500, day.Reach);
            foreach (StickerId id in new[] { StickerId.Untouched, StickerId.Champion, StickerId.NoGentle, StickerId.SpicyCrown, StickerId.DailyWin })
            {
                Assert.IsTrue(session.Book.Owned.Has(id), id.ToString());
            }

            Assert.AreEqual(5, session.Book.Owned.Count);
            Assert.IsTrue(session.Book.HasWonWith(ItemKind.Yarn));
            Assert.IsTrue(session.Book.IsOpeningShown);
        }

        [Test]
        public void Load_SaveFromBeforeThisStep_KeepsTheProgressAndStartsTheNewOnesEmpty()
        {
            Directory.CreateDirectory(_folder);
            File.Copy(OldGolden, MainFile);
            Session session = Open();

            Assert.AreEqual(SaveLoadProblem.None, session.Saves.LoadProblem, "새 섹션이 없다고 겁을 주지 않는다");
            Assert.IsTrue(session.Campaign.IsWon("Qualifier"));
            Assert.AreEqual(2, session.Campaign.LossesIn("Main"));
            Assert.AreEqual(ItemKind.Box, session.Loadout.Item);
            Assert.AreEqual("Tuxedo", session.Profile.Fur);
            Assert.AreEqual(0, session.League.Next);
            Assert.IsTrue(session.Book.Owned.IsEmpty);
            Assert.AreEqual(0, session.Records.RunOf("AlleyA"));
            Assert.IsFalse(session.Diary.HasWin);

            session.Ledger.Record(Report(MatchPlan.ForRound(_cup.GetRound(1), 0, false), true, 2000, 2500), new CupRun(session.Cup, session.Campaign, 1, false));
            Session next = Open();
            Assert.IsTrue(next.Campaign.IsWon("Qualifier"));
            Assert.IsTrue(next.Campaign.IsWon("Main"));
            Assert.AreEqual(2000, next.Records.RunOf(_cup.GetRound(1).Course.CourseName));
        }

        [Test]
        public void EndingSeenBeforeThisStep_GetsItsStickersWhenTheTitleOpens()
        {
            // 스티커북이 생기기 전에 대회를 끝낸 저장
            Session old = Open();
            for (int i = 0; i < _cup.RoundCount; i++) old.Campaign.Win(_cup.GetRound(i).RoundName, i == 1);
            old.Campaign.FinishEnding();
            Session session = Open();
            session.Ledger.CatchUp();

            Assert.IsTrue(Open().Book.Owned.Has(StickerId.Champion));
            Assert.IsFalse(Open().Book.Owned.Has(StickerId.NoGentle), "본선은 순한 맛이었다");
            Assert.IsFalse(Open().Book.IsOpeningShown, "무엇이 열렸는지는 아직 안 보여 줬다");
        }

        [Test]
        public void Everything_RelaunchedAfterEveryMatch_EndsTheSameAsPlayingThrough()
        {
            string through = PlayThrough(false);
            string relaunched = PlayThrough(true);
            Assert.AreEqual(through, relaunched);
        }

        [Test]
        public void Load_MainCutAtAnyLength_NeverThrowsAndKeepsTheOriginal()
        {
            PlayThrough(false);
            string whole = File.ReadAllText(MainFile);
            string backup = File.ReadAllText(BackupFile);
            LogAssert.ignoreFailingMessages = true;
            for (int length = 0; length < whole.Length; length += 23)
            {
                foreach (string file in Directory.GetFiles(_folder)) File.Delete(file);
                string cut = whole.Substring(0, length);
                File.WriteAllText(MainFile, cut);
                File.WriteAllText(BackupFile, backup);

                Session session = Open();
                Assert.IsTrue(session.League.IsWon(0), "잘린 길이 " + length);
                Assert.AreEqual(1900, session.Records.RunOf("AlleyA"));
                Assert.IsTrue(session.Diary.HasWin);

                _now += 60L;
                session.Ledger.Record(Report(Free("AlleyA"), true, 1800, 2500), null);
                Assert.IsTrue(Array.Exists(Directory.GetFiles(_folder), file => File.ReadAllText(file) == cut), "원본이 사라졌다. 길이 " + length);
                Assert.AreEqual(1800, Open().Records.RunOf("AlleyA"));
            }
        }

        [TestCase(CourseRecords.SectionId)]
        [TestCase(StickerBook.SectionId)]
        [TestCase(DailyDiary.SectionId)]
        public void Load_NewerOrBrokenSection_LosesOnlyItselfAndKeepsTheOriginal(string section)
        {
            foreach (string replacement in new[] { "\"_version\":7,\"_json\":\"", "\"_version\":1,\"_json\":\"{\\\"_x\\\":1}\",\"_old\":\"" })
            {
                if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
                PlayThrough(false);
                string text = File.ReadAllText(MainFile);
                string changed = Regex.Replace(text, "(\"_id\":\"" + section + "\",)\"_version\":1,\"_json\":\"", m => m.Groups[1].Value + replacement);
                Assert.AreNotEqual(text, changed, "전제: 섹션을 바꿨다");
                File.WriteAllText(MainFile, changed);
                LogAssert.ignoreFailingMessages = true;

                Session session = Open();
                Assert.AreNotEqual(SaveLoadProblem.None, session.Saves.LoadProblem, replacement);
                Assert.IsTrue(session.Cup.IsChampion, "대회의 진행");
                Assert.IsTrue(session.League.IsChampion, "리그의 진행");
                Assert.AreEqual(section != CourseRecords.SectionId, session.Records.RunOf("AlleyA") == 1900);
                Assert.AreEqual(section != StickerBook.SectionId, session.Book.Owned.Has(StickerId.Untouched));
                Assert.AreEqual(section != DailyDiary.SectionId, session.Diary.HasWin);

                _now += 60L;
                session.Ledger.Record(Report(Free("MarketA"), true, 1800, 2500), null);
                _now += 60L;
                session.Ledger.Record(Report(Free("MarketB"), true, 1800, 2500), null);
                Assert.IsTrue(Array.Exists(Directory.GetFiles(_folder), file => File.ReadAllText(file) == changed), "읽지 못한 원본을 덮었다");
            }
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"_courses\":[{\"_id\":\"AlleyA\"}]}")]
        [TestCase("{\"_courses\":[{\"_id\":\"\",\"_run\":1,\"_hold\":1,\"_reach\":1}]}")]
        [TestCase("{\"_courses\":[{\"_id\":\"A\",\"_run\":-1,\"_hold\":1,\"_reach\":1}]}")]
        [TestCase("{\"_courses\":[{\"_id\":\"A\",\"_run\":1,\"_hold\":-1,\"_reach\":1}]}")]
        [TestCase("{\"_courses\":[{\"_id\":\"A\",\"_run\":1,\"_hold\":1,\"_reach\":1001}]}")]
        [TestCase("{\"_courses\":[" + GoodCourse + "," + GoodCourse + "]}")]
        public void Records_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            Session session = Open();
            session.Records.OfferRun("MarketA", 2222);
            Assert.Throws(Is.InstanceOf<FormatException>(), () => session.Records.RestoreState(1, json));
            Assert.AreEqual(2222, session.Records.RunOf("MarketA"));
            Assert.AreEqual(0, session.Records.RunOf("AlleyA"), "반쯤 읽은 기록이 남았다");
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"_ids\":[\"Untouched\"],\"_items\":[]}")]
        [TestCase("{\"_ids\":[\"Untouched\"],\"_items\":[],\"_opening\":2}")]
        [TestCase("{\"_ids\":[\"Untouched\",\"Untouched\"],\"_items\":[],\"_opening\":0}")]
        [TestCase("{\"_ids\":[\"Untouched\",\"\"],\"_items\":[],\"_opening\":0}")]
        [TestCase("{\"_ids\":[\"Untouched\"],\"_items\":[\"Box\",\"Box\"],\"_opening\":0}")]
        [TestCase("{\"_ids\":[\"Untouched\"],\"_opening\":0}")]
        public void Stickers_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            Session session = Open();
            session.Book.Add(default(StickerSet).With(StickerId.LastInch));
            Assert.Throws(Is.InstanceOf<FormatException>(), () => session.Book.RestoreState(1, json));
            Assert.IsTrue(session.Book.Owned.Has(StickerId.LastInch));
            Assert.IsFalse(session.Book.Owned.Has(StickerId.Untouched));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"_days\":[" + GoodDay + "," + GoodDay + "]}")]
        [TestCase("{\"_days\":[" + GoodDay + ",{\"_day\":20261214,\"_course\":\"AlleyA\",\"_won\":1,\"_run\":2000,\"_reach\":1000}]}")]
        [TestCase("{\"_days\":[{\"_day\":20261315,\"_course\":\"AlleyA\",\"_won\":1,\"_run\":2000,\"_reach\":1000}]}")]
        [TestCase("{\"_days\":[{\"_day\":20261215,\"_course\":\"\",\"_won\":1,\"_run\":2000,\"_reach\":1000}]}")]
        [TestCase("{\"_days\":[{\"_day\":20261215,\"_course\":\"AlleyA\",\"_won\":3,\"_run\":2000,\"_reach\":1000}]}")]
        [TestCase("{\"_days\":[{\"_day\":20261215,\"_course\":\"AlleyA\",\"_won\":1,\"_run\":-5,\"_reach\":1000}]}")]
        [TestCase("{\"_days\":[{\"_day\":20261215,\"_course\":\"AlleyA\",\"_won\":1}]}")]
        public void Daily_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            Session session = Open();
            session.Diary.Offer(Day(20261201), new DailyResult("AlleyA", true, 2000, 1000));
            Assert.Throws(Is.InstanceOf<FormatException>(), () => session.Diary.RestoreState(1, json));
            Assert.IsTrue(session.Diary.TryGet(Day(20261201), out _));
            Assert.IsFalse(session.Diary.TryGet(Day(20261215), out _));
        }

        [Test]
        public void UnknownNames_FromANewerGame_AreKeptInTheFile()
        {
            Session session = Open();
            session.Records.RestoreState(1, "{\"_courses\":[{\"_id\":\"GardenC\",\"_run\":1111,\"_hold\":0,\"_reach\":0}]}");
            session.Book.RestoreState(1, "{\"_ids\":[\"MoonWalk\",\"Untouched\"],\"_items\":[\"Laser\"],\"_opening\":1}");
            Assert.AreEqual(1, session.Book.Owned.Count);
            session.Ledger.Record(Report(Free("AlleyA"), true, 2000, 2500), null);

            string text = File.ReadAllText(MainFile);
            StringAssert.Contains("GardenC", text);
            StringAssert.Contains("MoonWalk", text);
            StringAssert.Contains("Laser", text);
        }

        [Test]
        public void Killed_AtEveryPointOfAWrite_HasTheWholeMatchOrNoneOfIt()
        {
            // 리그의 마지막 판: 진행, 기록 밖의 스티커, 왕관이 한 번에 적힌다
            Session session = Open();
            session.Profile.ChooseFur("Tuxedo");
            for (int i = 0; i < 3; i++) session.Campaign.Win(_league.GetRound(i).RoundName, false);
            string older = File.Exists(BackupFile) ? File.ReadAllText(BackupFile) : null;
            string old = File.ReadAllText(MainFile);
            _now += 60L;
            MatchReport report = Report(MatchPlan.ForRound(_league.GetRound(3), 0, false), true, 2000, 2500);
            report.Stickers = default(StickerSet).With(StickerId.LastInch);
            session.Ledger.Record(report, new CupRun(session.League, session.Campaign, 3, false));
            string next = File.ReadAllText(MainFile);

            (string Main, string Backup, string Temp, bool IsNew)[] points =
            {
                (old, older, next.Substring(0, next.Length / 2), false),
                (old, older, next, false),
                (old, null, next, false),
                (null, old, next, false),
                (next, old, null, true),
            };
            for (int i = 0; i < points.Length; i++)
            {
                foreach (string file in Directory.GetFiles(_folder)) File.Delete(file);
                if (points[i].Main != null) File.WriteAllText(MainFile, points[i].Main);
                if (points[i].Backup != null) File.WriteAllText(BackupFile, points[i].Backup);
                if (points[i].Temp != null) File.WriteAllText(MainFile + ".tmp", points[i].Temp);

                Session reopened = Open();
                Assert.AreEqual(SaveLoadProblem.None, reopened.Saves.LoadProblem, "자리 " + i);
                Assert.IsTrue(reopened.League.IsWon(2), "자리 " + i + ": 앞서 이긴 것이 사라졌다");
                Assert.AreEqual(points[i].IsNew, reopened.League.IsChampion, "자리 " + i);
                Assert.AreEqual(points[i].IsNew, reopened.Book.Owned.Has(StickerId.LastInch), "자리 " + i + ": 반쪽만 남았다");
                reopened.Ledger.CatchUp();
                Assert.AreEqual(points[i].IsNew, reopened.Book.Owned.Has(StickerId.SpicyCrown), "자리 " + i);
            }
        }

        // ---- 경기의 결과를 적기 ----

        [Test]
        public void Record_WritesTheFileOnceWithEverythingInIt()
        {
            Session session = Open();
            MatchReport report = Report(MatchPlan.ForRound(_league.GetRound(0), 0, false), true, 2000, 2500);
            report.Stickers = default(StickerSet).With(StickerId.TripleStrike);
            session.Ledger.Record(report, new CupRun(session.League, session.Campaign, 0, false));
            Assert.IsFalse(File.Exists(BackupFile), "두 번 썼으면 앞의 저장이 백업으로 남는다");
            string text = File.ReadAllText(MainFile);
            StringAssert.Contains(_league.GetRound(0).RoundName, text);
            StringAssert.Contains(nameof(StickerId.TripleStrike), text);
        }

        [Test]
        public void Records_FirstIsQuiet_BetterIsNews_WorseIsIgnored()
        {
            Session session = Open();
            MatchNews first = session.Ledger.Record(Report(Free("AlleyA"), true, 2000, 2500), null);
            Assert.IsFalse(first.IsRunRecord || first.IsHoldRecord, "견줄 것이 없는 첫 기록은 알리지 않는다");
            MatchNews better = session.Ledger.Record(Report(Free("AlleyA"), true, 1999, 2501), null);
            Assert.IsTrue(better.IsRunRecord && better.IsHoldRecord);
            Assert.AreEqual(1999, better.RunTicks);
            Assert.AreEqual(2501, better.HoldTicks);
            MatchNews same = session.Ledger.Record(Report(Free("AlleyA"), true, 1999, 2501), null);
            Assert.IsTrue(same.IsEmpty);
            session.Ledger.Record(Report(Free("AlleyA"), false, 2300, 1500), null);
            Assert.AreEqual(1999, Open().Records.RunOf("AlleyA"));
            Assert.AreEqual(2501, Open().Records.HoldOf("AlleyA").Ticks);
        }

        [Test]
        public void Records_GentleOrRuledMatches_DoNotCount()
        {
            Session session = Open();
            MatchPlan ruled = Free("AlleyA");
            ruled.Mutator = _menu.GetMutator(1);
            session.Ledger.Record(Report(ruled, true, 900, 5000), null);
            int gentle = 0;
            while (!_menu.IsGentle(gentle)) gentle++;
            session.Ledger.Record(Report(MatchPlan.ForFree(_menu, new FreeChoice { Level = gentle }), true, 900, 5000), null);
            session.Ledger.Record(Report(MatchPlan.ForRound(_cup.GetRound(0), 0, true), true, 900, 5000), new CupRun(session.Cup, session.Campaign, 0, true));
            for (int i = 0; i < _menu.CourseCount; i++) Assert.AreEqual(0, session.Records.RunOf(_menu.GetCourse(i).CourseName));
        }

        [Test]
        public void Records_UnfinishedRun_LeavesNoTimeButTheHoldCounts()
        {
            Session session = Open();
            MatchReport report = Report(Free("AlleyA"), true, 2000, 2500);
            report.Ours = new TurnRecord(false, 3600, 0.8f);
            report.Theirs = new TurnRecord(false, 3600, 0.7999f);
            session.Ledger.Record(report, null);
            Assert.AreEqual(0, session.Records.RunOf("AlleyA"));
            Assert.AreEqual(3600, session.Records.HoldOf("AlleyA").Ticks);
            Assert.AreEqual(799, session.Records.HoldOf("AlleyA").Reach);

            // 같은 시간을 막았으면 덜 가게 한 쪽이 낫다
            report.Theirs = new TurnRecord(false, 3600, 0.75f);
            Assert.IsTrue(session.Ledger.Record(report, null).IsHoldRecord);
        }

        [Test]
        public void Daily_FirstWinStamps_LaterWinsOnlyImprove()
        {
            Session session = Open();
            CalendarDay day = Day(20261216);
            Assert.IsFalse(session.Ledger.Record(DayReport(day, false, 0), null).IsStamped);
            MatchNews win = session.Ledger.Record(DayReport(day, true, 2000), null);
            Assert.IsTrue(win.IsStamped);
            Assert.IsTrue(win.Stickers.Has(StickerId.DailyWin));
            Assert.IsFalse(session.Ledger.Record(DayReport(day, true, 1900), null).IsStamped, "하루에 한 번 찍힌다");
            Assert.IsTrue(Open().Diary.TryGet(day, out DailyResult best));
            Assert.AreEqual(1900, best.Ticks);
        }

        // ---- 매운맛 리그 ----

        [Test]
        public void League_AllOpenFromTheStart_NoGentle_AndDoesNotTouchTheCup()
        {
            Session session = Open();
            for (int i = 0; i < _league.RoundCount; i++)
            {
                Assert.IsTrue(session.League.IsOpen(i));
                Assert.IsNotNull(_league.GetRound(i).Mutator, "판마다 변형 규칙 하나");
                StringAssert.EndsWith("B", _league.GetRound(i).Course.CourseName);
                for (int j = 0; j < i; j++)
                {
                    Assert.AreNotSame(_league.GetRound(i).Mutator, _league.GetRound(j).Mutator);
                    Assert.AreNotEqual(_league.GetRound(i).Course.Map, _league.GetRound(j).Course.Map);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                var lost = new CupRun(session.League, session.Campaign, 0, false);
                session.Ledger.Record(Report(lost.Plan(), false, 2500, 2000), lost);
                Assert.IsFalse(lost.OffersGentle, "매운맛에는 순한 맛이 없다");
            }

            int[] order = { 2, 0, 3, 1 };
            for (int i = 0; i < order.Length; i++)
            {
                var run = new CupRun(session.League, session.Campaign, order[i], false);
                MatchNews news = session.Ledger.Record(Report(run.Plan(), true, 2000, 2500), run);
                Assert.AreEqual(ResultNext.Advance, run.Next, "리그에는 시상식이 없다");
                Assert.AreEqual(i == order.Length - 1, news.IsCrowned);
                session = Open();
            }

            Assert.IsTrue(session.League.IsChampion);
            Assert.AreEqual(0, session.Cup.Next, "대회의 진행은 그대로다");
            Assert.IsTrue(session.Book.Owned.Has(StickerId.SpicyCrown));
            Assert.IsFalse(session.Book.Owned.Has(StickerId.Champion));

            var again = new CupRun(session.League, session.Campaign, 0, false);
            Assert.IsFalse(session.Ledger.Record(Report(again.Plan(), true, 2000, 2500), again).IsCrowned, "왕관은 한 번만 알린다");
        }

        // ---- 진행 스티커 여섯 장: 얻는 경우와 하나 모자란 경우 ----

        [Test]
        public void Champion_AndNoGentle_NeedEveryRound()
        {
            Session session = Open();
            for (int i = 0; i < _cup.RoundCount; i++)
            {
                session.Ledger.CatchUp();
                Assert.IsFalse(session.Book.Owned.Has(StickerId.Champion), "판 " + i + " 이 남았다");
                session.Campaign.Win(_cup.GetRound(i).RoundName, i == 2);
            }

            session.Ledger.CatchUp();
            Assert.IsTrue(session.Book.Owned.Has(StickerId.Champion));
            Assert.IsFalse(session.Book.Owned.Has(StickerId.NoGentle), "준결승 하나가 순한 맛이었다");

            session.Campaign.Win(_cup.GetRound(2).RoundName, false);
            session.Ledger.CatchUp();
            Assert.IsTrue(session.Book.Owned.Has(StickerId.NoGentle), "다시 이기면 얻는다");
        }

        [Test]
        public void SpicyCrown_NeedsAllFour()
        {
            Session session = Open();
            for (int i = 0; i < _league.RoundCount - 1; i++) session.Campaign.Win(_league.GetRound(i).RoundName, false);
            session.Ledger.CatchUp();
            Assert.IsFalse(session.Book.Owned.Has(StickerId.SpicyCrown));
            session.Campaign.Win(_league.GetRound(_league.RoundCount - 1).RoundName, false);
            session.Ledger.CatchUp();
            Assert.IsTrue(session.Book.Owned.Has(StickerId.SpicyCrown));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DailyWin_NeedsAWinThatDay(bool won)
        {
            Session session = Open();
            MatchNews news = session.Ledger.Record(DayReport(Day(20261216), won, 2000), null);
            Assert.AreEqual(won, news.Stickers.Has(StickerId.DailyWin));
        }

        [Test]
        public void EveryItem_NeedsAWinWithEachOfTheFive()
        {
            Session session = Open();
            var kinds = new[] { ItemKind.Yarn, ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum };
            for (int i = 0; i < kinds.Length; i++)
            {
                MatchReport lost = Report(Free("AlleyA"), false, 2500, 2000);
                lost.Item = kinds[i];
                Assert.IsFalse(session.Ledger.Record(lost, null).Stickers.Has(StickerId.EveryItem), "진 경기는 세지 않는다");
                MatchReport won = Report(Free("AlleyA"), true, 2000, 2500);
                won.Item = kinds[i];
                Assert.AreEqual(i == kinds.Length - 1, session.Ledger.Record(won, null).Stickers.Has(StickerId.EveryItem));
                session = Open();
            }
        }

        [Test]
        public void EveryCourse_NeedsARunRecordOnEachCourse()
        {
            Session session = Open();
            for (int i = 0; i < _menu.CourseCount; i++)
            {
                MatchNews news = session.Ledger.Record(Report(Free(_menu.GetCourse(i).CourseName), false, 2500, 2000), null);
                Assert.AreEqual(i == _menu.CourseCount - 1, news.Stickers.Has(StickerId.EveryCourse), "져도 완주하면 된다. 코스 " + i);
            }
        }

        // ---- 도우미 ----

        // 대회, 리그, 자유 대전, 오늘의 골목을 정해진 대로 한다. 판마다 껐다 켜도 시각은 같게 흐른다.
        private string PlayThrough(bool relaunches)
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            _now = Start;
            Session session = Open();
            session.Profile.ChooseFur("Tuxedo");
            session.Profile.FinishPractice();
            void Next()
            {
                _now += 60L;
                if (relaunches) session = Open();
            }

            for (int i = 0; i < _cup.RoundCount; i++)
            {
                Next();
                var run = new CupRun(session.Cup, session.Campaign, i, false);
                session.Ledger.Record(Report(run.Plan(), true, 2000 - i, 2500 + i), run);
                while (run.Next == ResultNext.NextGame)
                {
                    run.NextGame();
                    session.Ledger.Record(Report(run.Plan(), true, 2000, 2500), run);
                }
            }

            session.Campaign.FinishEnding();
            Next();
            session.Book.FinishOpening();
            for (int i = 0; i < _league.RoundCount; i++)
            {
                Next();
                var run = new CupRun(session.League, session.Campaign, i, false);
                session.Ledger.Record(Report(run.Plan(), true, 2000, 2500), run);
            }

            Next();
            MatchReport free = Report(Free("AlleyA"), true, 1900, 3600);
            free.Theirs = new TurnRecord(false, 3600, 0.62f);
            free.Stickers = default(StickerSet).With(StickerId.Untouched);
            session.Ledger.Record(free, null);
            Next();
            session.Ledger.Record(DayReport(Day(20261216), true, 2100), null);
            Next();
            session.Ledger.Record(DayReport(Day(20261217), false, 0), null);
            return File.ReadAllText(MainFile);
        }

        private MatchPlan Free(string course)
        {
            var choice = new FreeChoice { Level = _menu.NormalLevel };
            while (_menu.GetCourse(choice.Course).CourseName != course) choice.Course++;
            return MatchPlan.ForFree(_menu, choice);
        }

        private static MatchReport Report(MatchPlan plan, bool won, int ours, int theirs)
        {
            return new MatchReport
            {
                Plan = plan,
                PlayerWon = won,
                Ours = new TurnRecord(true, ours, 1f),
                Theirs = new TurnRecord(true, theirs, 1f),
                Item = ItemKind.Yarn,
            };
        }

        // 완주 시간이 0 이면 절반에서 시간이 다 됐다
        private MatchReport DayReport(CalendarDay day, bool won, int ticks)
        {
            MatchReport report = Report(MatchPlan.ForDay(_menu, day), won, Math.Max(ticks, 1), 2500);
            if (ticks == 0) report.Ours = new TurnRecord(false, 3600, 0.5f);
            report.Day = day;
            return report;
        }

        private static CalendarDay Day(int key)
        {
            Assert.IsTrue(CalendarDay.TryParse(key, out CalendarDay day));
            return day;
        }

        private Session Open()
        {
            return new Session(new SaveSystem(_folder, () => _now), _cup, _league, _menu);
        }

        /// <summary>앱을 켠 것 하나: GameServices 와 같은 차례로 섹션을 연다.</summary>
        private sealed class Session
        {
            public Session(SaveSystem saves, CupAsset cup, CupAsset league, MatchMenuAsset menu)
            {
                Saves = saves;
                Profile = new PlayerProfile(saves);
                Campaign = new CampaignProgress(saves);
                Loadout = new ItemLoadout(saves);
                Records = new CourseRecords(saves);
                Book = new StickerBook(saves);
                Diary = new DailyDiary(saves);
                Cup = new CupBoard(cup, Campaign);
                League = new CupBoard(league, Campaign);
                Ledger = new MatchLedger(saves, Records, Book, Diary, Cup, League, menu);
            }

            public SaveSystem Saves { get; }
            public PlayerProfile Profile { get; }
            public CampaignProgress Campaign { get; }
            public ItemLoadout Loadout { get; }
            public CourseRecords Records { get; }
            public StickerBook Book { get; }
            public DailyDiary Diary { get; }
            public CupBoard Cup { get; }
            public CupBoard League { get; }
            public MatchLedger Ledger { get; }
        }
    }
}
