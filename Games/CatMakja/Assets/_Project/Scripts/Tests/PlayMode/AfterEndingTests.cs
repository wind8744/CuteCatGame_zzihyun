using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>엔딩을 본 뒤의 길 (허브 §11.2): 매운맛 리그에서 왕관까지, 날마다의 골목, 자유 대전의 모든 고르기, 결과 카드의 소식. 실제 씬을 손가락과 키보드로 지난다.</summary>
    public sealed class AfterEndingTests : GameSceneTestBase
    {
        private const int MaxMatches = 120;
        private const int MeasuredSteps = 900;
        private const string LeagueCard = LeagueCanvas + "/Card";
        private const string DailyCard = DailyCanvas + "/Card";
        private const string Crown = TitleMenu + "/Cats/Cat_Hero/Crown";
        private const string Trophy = TitleCanvas + "/Backdrop/Trophy_";
        private const string NewsChips = ResultCanvas + "/Content/Card/NewsPlace/News/Chip";
        private const string KeyboardName = "MakjaTestKeyboard";

        private static readonly string[] CupRounds = { "Qualifier", "Main", "Semifinal", "Final" };
        private static readonly string[] LeagueRounds = { "SpicyAlley", "SpicyRooftop", "SpicyMarket", "SpicyLiving" };

        private FakeCalendar _calendar;
        private Keyboard _keyboard;

        [SetUp]
        public void SeedEnding()
        {
            SeedCupWon();
            Services.Get<CampaignProgress>().FinishEnding();
            Services.Get<StickerBook>().FinishOpening();
            _calendar = new FakeCalendar(20261216);
            UseCalendar();
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            _keyboard = null;
        }

        /// <summary>매운맛은 넷을 다 이겨야 왕관이지만, 한 판을 이길 때마다 그 맵의 소품이 타이틀 골목의 담 밑에 놓인다. 이긴 기록에서 센다.</summary>
        [UnityTest]
        public IEnumerator League_EachRoundWon_PutsItsPropInTheTitleAlley()
        {
            Services.Get<CampaignProgress>().Win("SpicyMarket", false);
            yield return BootToTitle();
            foreach (string round in LeagueRounds) Assert.AreEqual(round == "SpicyMarket", IsShown(Trophy + round), round);
            Assert.IsFalse(IsShown(Crown), "왕관은 넷을 다 이긴 뒤다");

            Services.Get<CampaignProgress>().Win("SpicyAlley", false);
            yield return Relaunch(SystemLanguage.Korean);
            yield return BootToTitle();
            Find(Trophy + "SpicyAlley");
            Find(Trophy + "SpicyMarket");
            Assert.IsFalse(IsShown(Trophy + "SpicyLiving"));
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator League_WonToTheEnd_CrownsTheHeroForGood()
        {
            yield return BootToTitle();
            Assert.IsFalse(IsShown(Crown));
            yield return Tap(StartButton);
            Find(LeagueCard);
            var campaign = Services.Get<CampaignProgress>();
            int matches = 0;

            // 가까우면 누르는 손은 매운맛에서 거의 못 이긴다 (헛치면 받아친다). 길목을 지키는 손으로 한다.
            var hand = new GuardHand();

            // 어느 판부터든 할 수 있다: 뒤의 판부터 이긴다
            for (int i = LeagueRounds.Length - 1; i >= 0; i--)
            {
                yield return Tap(LeagueCard + "/Round_" + LeagueRounds[i]);
                yield return Tap(LeagueCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);
                Assert.IsNotNull(Match.Plan.Mutator);
                Assert.IsNotNull(Director.World.Mutator, "변형 규칙이 경기에 걸리지 않았다");
                Find(CardsCanvas + "/Lineup/Card/Mutator");
                while (true)
                {
                    Assert.Less(++matches, MaxMatches, "리그가 끝나지 않는다");
                    yield return FinishMatch(hand);
                    TestContext.WriteLine(LeagueRounds[i] + " " + matches + (Director.PlayerWon ? " 승" : " 패"));
                    Assert.IsFalse(IsShown(ResultButtons + "/GentleButton"), "매운맛 리그에는 순한 맛이 없다");
                    bool isWon = campaign.IsWon(LeagueRounds[i]);
                    Assert.AreEqual(Director.PlayerWon, isWon);
                    if (isWon && i == 0) Assert.AreEqual("Crown earned", Find(NewsChips + 0 + "/Name").GetComponent<TMP_Text>().text);
                    yield return Tap(RematchButton);
                    if (!isWon) continue;
                    yield return WaitForScene(SceneNames.Title);
                    break;
                }

                if (i > 0) Find(LeagueCard);
            }

            // 마지막 판을 이기고 나오면 왕관을 쓴 주인공부터 보인다
            Find(Crown);
            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            Find(Crown);
            Assert.IsTrue(Services.Get<StickerBook>().Owned.Has(StickerId.SpicyCrown));
            foreach (string round in CupRounds) Assert.IsTrue(Services.Get<CampaignProgress>().IsWon(round), "대회의 진행이 그대로다");
        }

        [UnityTest]
        public IEnumerator League_AndCup_LeadToEachOtherAndBothOpenMatches()
        {
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(LeagueCard + "/OtherButton");
            Assert.IsFalse(IsShown(LeagueCard));
            yield return Tap(BracketCanvas + "/Card/OtherButton");
            yield return Tap(LeagueCard + "/OtherButton");
            yield return Tap(BracketCanvas + "/Card/Round_Main");
            yield return Tap(BracketCanvas + "/Card/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual(MatchMode.Cup, Services.Get<GameFlow>().Mode);
            Assert.IsNull(Match.Plan.Mutator);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Daily_SameDateIsTheSameMatch_NextDateIsAnother()
        {
            yield return BootToTitle();
            yield return Tap(DailyButton);
            yield return Tap(DailyCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            string course = Match.Plan.Course.CourseName;
            string first = PlaySteps();

            // 다시 하기도, 껐다 켠 것도 같은 판이다
            Match.Restart();
            Assert.AreEqual(first, PlaySteps());
            yield return Relaunch(SystemLanguage.English);
            UseCalendar();
            yield return BootToTitle();
            yield return Tap(DailyButton);
            yield return Tap(DailyCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual(first, PlaySteps());

            // 하는 사이 자정이 지나도 하던 날의 판이다
            _calendar.Move(1);
            Match.Restart();
            Assert.AreEqual(first, PlaySteps());
            Match.enabled = true;
            yield return LeaveMatch();

            // 나오면 새 날이다
            yield return Tap(DailyCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.AreNotEqual(course, Match.Plan.Course.CourseName);
            Assert.AreNotEqual(first, PlaySteps());
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Daily_Won_StampsThatDayAndKeepsIt()
        {
            yield return BootToTitle();
            Assert.IsFalse(IsShown(DailyButton + "/TodayStamp"));

            yield return Tap(DailyButton);
            var diary = Services.Get<DailyDiary>();
            CalendarDay day;
            for (int i = 0; ; i++)
            {
                // 경기마다 하는 사이에 자정이 지난다. 지면 나와서 다음 날의 골목을 한다.
                Assert.Less(i, MaxMatches);
                yield return Tap(DailyCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);
                day = Services.Get<GameFlow>().Day;
                Assert.AreEqual(_calendar.Today, day);
                _calendar.Move(1);
                yield return FinishMatch();
                Assert.IsTrue(diary.TryGet(day, out DailyResult result), "져도 해 본 날로 남는다");
                Assert.AreEqual(Director.PlayerWon, result.IsWon);
                if (Director.PlayerWon) break;
                yield return Tap(ToTitleButton);
                yield return WaitForScene(SceneNames.Title);
            }

            Assert.IsFalse(diary.TryGet(_calendar.Today, out _), "자정을 넘겨 끝나도 시작한 날의 것이다");
            bool isStampTold = false;
            for (int i = 0; i < 4 && IsShown(NewsChips + i); i++) isStampTold |= Find(NewsChips + i + "/Name").GetComponent<TMP_Text>().text == "Day stamped";
            Assert.IsTrue(isStampTold, "결과 카드가 발도장을 알린다");
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);

            yield return Relaunch(SystemLanguage.English);
            UseCalendar();
            yield return BootToTitle();
            Assert.IsFalse(IsShown(DailyButton + "/TodayStamp"), "오늘은 아직 안 했다");
            yield return Tap(DailyButton);
            Assert.IsTrue(Object.FindAnyObjectByType<DailyPage>().GetComponentsInChildren<CalendarCell>()[DailyDiary.CalendarDays - 2].transform.Find("Won").gameObject.activeSelf);
            _calendar.Move(-1);
            yield return BootToTitle();
            Find(DailyButton + "/TodayStamp");
        }

        [UnityTest]
        public IEnumerator Daily_DateChangesWhileOpen_ShowsTheNewDayOnReturn()
        {
            yield return BootToTitle();
            yield return Tap(DailyButton);
            var page = Object.FindAnyObjectByType<DailyPage>();
            CalendarDay before = page.Day;
            _calendar.Move(1);
            page.Refresh();
            Assert.AreEqual(before.AddDays(1), page.Day);

            // 시계를 되돌려도, 적힌 날은 지워지지 않고 그날의 판이 열린다
            _calendar.Move(-5);
            page.Refresh();
            Assert.AreEqual(before.AddDays(-4), page.Day);
            yield return Tap(DailyCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual(before.AddDays(-4), Services.Get<GameFlow>().Day);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Free_EveryChoice_ReachesTheMatch()
        {
            yield return BootToTitle();
            yield return Tap(FreeButton);
            var courses = new HashSet<string>();
            var partners = new HashSet<string>();
            var enemies = new HashSet<string>();
            var levels = new HashSet<string>();
            var rules = new HashSet<string>();
            var orders = new HashSet<bool>();
            var items = new HashSet<ItemKind>();
            for (int i = 0; i < 10; i++)
            {
                yield return Tap(FreeCard + (i % 2 == 0 ? "/Course" : "/Map"));
                yield return Tap(FreeCard + "/Partner");
                if (i % 3 == 0) yield return Tap(FreeCard + "/Enemy");
                yield return Tap(FreeCard + "/Level");
                yield return Tap(FreeCard + "/Mutator");
                if (i % 2 == 0) yield return Tap(FreeCard + "/Order");
                FreeChoice choice = Object.FindAnyObjectByType<FreePage>().Choice;
                yield return Tap(FreeCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);

                Assert.AreEqual(Menu.GetCourse(choice.Course).CourseName, Director.World.Course.Name);
                Assert.AreSame(Menu.GetCat(choice.Partner), Match.Partner);
                Assert.AreSame(Menu.GetEnemy(choice.Partner, choice.SwapsEnemies, 0), Match.EnemyRunner);
                Assert.AreSame(Menu.GetEnemy(choice.Partner, choice.SwapsEnemies, 1), Match.EnemyMate);
                Assert.AreSame(Menu.GetLevel(choice.Level), Match.Plan.EnemyLevel);
                Assert.AreEqual(!choice.BlocksFirst, Director.PlayerRunsFirst);
                Assert.AreEqual(choice.Mutator > 0, Director.World.Mutator != null);
                Assert.AreEqual(0, Match.LockedItems, "엔딩 뒤에는 소품이 다 열려 있다");
                var item = (ItemKind)(1 + i % 5);
                yield return Tap(PickButtonPrefix + item);
                Assert.AreEqual(item, Director.PlayerItem);

                courses.Add(Director.World.Course.Name);
                partners.Add(Match.Partner.PersonaName);
                enemies.Add(Match.Partner.PersonaName + Match.EnemyRunner.PersonaName);
                levels.Add(Match.Plan.EnemyLevel.LevelName);
                rules.Add(Director.World.Mutator != null ? Match.Plan.Mutator.MutatorName : string.Empty);
                orders.Add(Director.PlayerRunsFirst);
                items.Add(Director.PlayerItem);
                yield return LeaveMatch();
                Assert.AreEqual(choice, Object.FindAnyObjectByType<FreePage>().Choice, "나오면 고르던 그대로다");
            }

            Assert.GreaterOrEqual(courses.Count, 6, "코스");
            Assert.AreEqual(3, partners.Count, "짝꿍");
            Assert.GreaterOrEqual(enemies.Count, 5, "상대");
            Assert.AreEqual(3, levels.Count, "난이도");
            Assert.AreEqual(5, rules.Count, "변형 규칙");
            Assert.AreEqual(2, orders.Count, "차례");
            Assert.AreEqual(5, items.Count, "소품");
        }

        // 음량이 끝에 닿으면 그 단추가 꺼진다. 고른 것은 남아 있어 Enter 가 큰 단추(닫기)로 새지 않고 거기서 옮겨 간다
        [UnityTest]
        public IEnumerator Settings_VolumeReachesItsEndByKeys_StaysOnThatRow()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            yield return BootToTitle();
            yield return Tap(SettingsButton);
            yield return Tap(SettingsCard + "/Sfx/LessButton");
            yield return PickByKeys(SettingsCard + "/Sfx/MoreButton");
            yield return Press(Key.Enter);
            Assert.AreEqual(1f, Services.Get<DeviceSettings>().SfxVolume, 0.001f);
            yield return Press(Key.Enter);
            Assert.IsTrue(IsShown(SettingsCard), "끝에서 한 번 더 누른 Enter 가 설정을 닫았다");
            yield return Press(Key.LeftArrow);
            yield return Press(Key.Enter);
            Assert.AreEqual(0.8f, Services.Get<DeviceSettings>().SfxVolume, 0.001f);
        }

        [UnityTest]
        public IEnumerator Free_CourseAndMapButtons_WalkThroughAllEight()
        {
            yield return BootToTitle();
            yield return Tap(FreeButton);
            var page = Object.FindAnyObjectByType<FreePage>();
            var seen = new HashSet<int>();
            for (int map = 0; map < 4; map++)
            {
                seen.Add(page.Choice.Course);
                yield return Tap(FreeCard + "/Course");
                seen.Add(page.Choice.Course);
                yield return Tap(FreeCard + "/Map");
            }

            Assert.AreEqual(8, seen.Count);
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator News_StickerAndRecords_ShowOnTheResultAndSurviveRelaunch()
        {
            // 느린 기록을 먼저 남긴다: 완주하거나 조금이라도 막으면 깨진다
            var records = Services.Get<CourseRecords>();
            records.OfferRun("AlleyA", 60 * 600);
            records.OfferHold("AlleyA", new HoldRecord(1, HoldRecord.FullReach));
            Services.Get<SaveSystem>().Save();
            yield return BootToTitle();
            yield return Tap(FreeButton);
            yield return Tap(FreeCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            StickerSet owned = Services.Get<StickerBook>().Owned;
            var told = new List<string>();
            for (int i = 0; !(told.Contains("Run") && told.Contains("Hold") && told.Contains("Sticker")); i++)
            {
                Assert.Less(i, MaxMatches, "소식이 나오지 않는다: " + string.Join(", ", told));
                yield return FinishMatch();
                StickerSet now = Services.Get<StickerBook>().Owned;
                int expected = now.Except(owned).Count;
                owned = now;
                int stickers = 0;
                for (int chip = 0; chip < 4 && IsShown(NewsChips + chip); chip++)
                {
                    string kind = ChipKind(chip);
                    if (kind == "New sticker") stickers++;
                    if (kind == "Best run yet") told.Add("Run");
                    if (kind == "Best hold yet") told.Add("Hold");
                }

                if (stickers > 0) told.Add("Sticker");
                Assert.LessOrEqual(stickers, expected, "얻지 않은 것을 알렸다");
                if (expected > 0) Assert.Greater(stickers, 0, "얻은 것을 알리지 않았다");
                yield return Tap(RematchButton);
            }

            int run = records.RunOf("AlleyA");
            HoldRecord hold = records.HoldOf("AlleyA");
            Assert.Less(run, 60 * 600);
            yield return Relaunch(SystemLanguage.English);
            Assert.AreEqual(run, Services.Get<CourseRecords>().RunOf("AlleyA"));
            Assert.AreEqual(hold, Services.Get<CourseRecords>().HoldOf("AlleyA"));
            Assert.IsTrue(owned.Except(Services.Get<StickerBook>().Owned).IsEmpty);

            yield return BootToTitle();
            yield return Tap(FreeButton);
            StringAssert.Contains(LineText.Seconds(run), Find(FreeCard + "/Records/Run").GetComponent<TMP_Text>().text);
            yield return Tap(FreeCard + "/BackButton");
            yield return Tap(StickersButton);
            foreach (StickerId id in Enum.GetValues(typeof(StickerId)))
            {
                yield return Tap(StickersCanvas + "/Card/Sticker_" + id);
                Assert.IsNotEmpty(Find(StickersCanvas + "/Card/Detail/Name").GetComponent<TMP_Text>().text);
                Assert.IsNotEmpty(Find(StickersCanvas + "/Card/Detail/How").GetComponent<TMP_Text>().text);
            }
        }

        [UnityTest]
        public IEnumerator Opening_AfterTheEnding_IsShownOnceAndThenTheMenuIsOpen()
        {
            yield return FreshInstall(SystemLanguage.English);
            SeedCupWon();
            UseCalendar();
            yield return BootToTitle();
            Assert.IsFalse(IsShown(OpeningCanvas));
            Assert.IsFalse(IsShown(DailyButton), "엔딩 전에는 잠긴 것을 보여 주지 않는다");
            Assert.IsFalse(IsShown(FreeButton));
            Find(StickersButton);

            Services.Get<CampaignProgress>().FinishEnding();
            yield return BootToTitle();
            Find(OpeningCanvas);

            // 닫기 전에 꺼지면 다음에 다시 보인다
            yield return Relaunch(SystemLanguage.English);
            UseCalendar();
            yield return BootToTitle();
            yield return Tap(OpeningCanvas + "/Content/Card/CloseButton");
            Assert.IsFalse(IsShown(OpeningCanvas));
            Find(DailyButton);
            Find(FreeButton);
            Find(StickersButton);
            Assert.IsFalse(IsShown(MapPickerButton));

            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            Assert.IsFalse(IsShown(OpeningCanvas), "한 번만 보인다");
        }

        [UnityTest]
        public IEnumerator FirstRun_MenuShowsOnlyTheWayAndSettings()
        {
            yield return FreshInstall(SystemLanguage.English);
            yield return BootToTitle();
            Find(StartButton);
            Find(SettingsButton);
            foreach (string hidden in new[] { DailyButton, FreeButton, StickersButton, Crown, OpeningCanvas }) Assert.IsFalse(IsShown(hidden), hidden);
        }

        [UnityTest]
        public IEnumerator MapPicker_BeforeTheEnding_WritesNothing()
        {
            yield return FreshInstall(SystemLanguage.English);
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            yield return BootToTitle();
            string before = SectionsOnDisk();
            yield return TouchStart();
            yield return Tap(PickButtonPrefix + ItemKind.Vacuum);
            yield return FinishMatch();
            for (int i = 0; i < 4; i++) Assert.IsFalse(IsShown(NewsChips + i), "적지 않는 경기가 소식을 알렸다");
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);
            Services.Get<SaveSystem>().Save();
            Assert.AreEqual(before, SectionsOnDisk());
        }

        [UnityTest]
        public IEnumerator Keyboard_ReachesEveryPageAndComesBack()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            yield return BootToTitle();
            foreach ((string Button, string Canvas) page in new[]
            {
                (StartButton, LeagueCanvas), (DailyButton, DailyCanvas), (FreeButton, FreeCanvas), (StickersButton, StickersCanvas),
            })
            {
                yield return PickByKeys(page.Button);
                yield return Press(Key.Enter);
                Find(page.Canvas);
                yield return Press(Key.Escape);
                Find(StartButton);
            }

            yield return PickByKeys(FreeButton);
            yield return Press(Key.Enter);
            yield return PickByKeys(FreeCard + "/Mutator");
            yield return Press(Key.Enter);
            Assert.AreEqual(1, Object.FindAnyObjectByType<FreePage>().Choice.Mutator);
            yield return PickByKeys(FreeCard + "/StartButton");
            yield return Press(Key.Enter);
            yield return WaitForScene(SceneNames.Game);
            Assert.IsNotNull(Match.Plan.Mutator);
        }

        [UnityTest]
        public IEnumerator GiantYarn_OnEveryCourse_RollsWithoutTrouble()
        {
            yield return BootToTitle();
            yield return Tap(FreeButton);
            yield return Tap(FreeCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Match.enabled = false;
            int rule = 1;
            while (Menu.GetMutator(rule).MutatorName != "GiantYarn") rule++;
            int last = -1;
            int most = -1;
            Match.SimEventRaised += e =>
            {
                if (e.Type == SimEventType.GiantYarnStart) last = Mathf.Max(last, e.Target);
            };
            for (int course = 0; course < Menu.CourseCount; course++)
            {
                last = -1;
                Match.Play(MatchPlan.ForFree(Menu, new FreeChoice { Course = course, Level = Menu.NormalLevel, Mutator = rule }));
                while (!Director.CanSkip) Match.Advance(Frame, default);
                Match.Skip();

                // 막는 쪽이 멈춰 선 깃발 고양이를 밀기만 하므로 60초가 다 간다
                while (Director.Half == 0 && Director.Stage <= MatchStage.Run) Match.Advance(Frame, default);
                Assert.GreaterOrEqual(last, 0, "전제: 굴러왔다");
                most = Mathf.Max(most, last);
            }

            Assert.GreaterOrEqual(most, World.MaxCats, "전제: 장치의 번호가 고양이의 수를 넘었다");
        }

        [UnityTest]
        public IEnumerator Frames_OfEveryRule_AllocateNothing()
        {
            yield return BootToTitle();
            yield return Tap(FreeButton);
            yield return Tap(FreeCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Match.enabled = false;
            for (int rule = 1; rule <= Menu.MutatorCount; rule++)
            {
                Match.Play(MatchPlan.ForFree(Menu, new FreeChoice { Course = rule * 2 - 1, Level = Menu.LevelCount - 1, Mutator = rule }));

                // 처음 한 번만 생기는 것(글자의 메시, 풀의 자리)을 한 경기로 먼저 만든다
                while (Director.Stage != MatchStage.Result) Step();
                Match.Restart();
                while (Director.Stage != MatchStage.Run) Step();
                MeasureFrames(Menu.GetMutator(rule).MutatorName, new SimInput { MoveY = 0.2f }, 8);
                Assert.AreEqual(MatchStage.Run, Director.Stage, "전제: 잰 동안 경기가 돌았다");
            }
        }

        // 방향키로 그 단추까지 간다. 네 방향을 번갈아 눌러 보는 대신 화면의 자리로 방향을 고른다.
        private IEnumerator PickByKeys(string path)
        {
            const int MaxPresses = 24;
            Transform target = Find(path).transform;
            KeyMenu menu = target.GetComponentInParent<KeyMenu>();
            if (menu == null) menu = Object.FindAnyObjectByType<KeyMenu>();
            yield return Press(Key.DownArrow);
            for (int i = 0; i < MaxPresses && menu.Picked.transform != target; i++)
            {
                Vector3 away = target.position - menu.Picked.transform.position;
                bool isSideways = Mathf.Abs(away.x) > Mathf.Abs(away.y) || i % 5 == 4 && Mathf.Abs(away.x) > 1f;
                yield return Press(isSideways ? away.x > 0f ? Key.RightArrow : Key.LeftArrow : away.y > 0f ? Key.UpArrow : Key.DownArrow);
            }

            Assert.AreEqual(target.name, menu.Picked.name, "방향키로 닿지 않는다");
        }

        private IEnumerator Press(Key key)
        {
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator LeaveMatch()
        {
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
        }

        // 정해진 손으로 정해진 만큼 돌린 세계의 자취
        private static string PlaySteps()
        {
            Match.enabled = false;
            var trace = new System.Text.StringBuilder(Director.World.Course.Name);
            while (Director.Stage != MatchStage.Run) Step();
            for (int i = 0; i < MeasuredSteps; i++)
            {
                Step();
                if (i % 60 == 0) trace.Append(' ').Append(Director.World.StateHash());
            }

            return trace.ToString();
        }

        private static string ChipKind(int index)
        {
            return Find(NewsChips + index + "/Kind").GetComponent<TMP_Text>().text;
        }

        private static string SectionsOnDisk()
        {
            string save = File.ReadAllText(Services.Get<SaveSystem>().FilePath);
            return save.Substring(save.IndexOf("_sections", StringComparison.Ordinal));
        }

        private static void SeedCupWon()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            foreach (string round in CupRounds) Services.Get<CampaignProgress>().Win(round, false);
        }

        private void UseCalendar()
        {
            Services.Unregister<ITodaySource>();
            Services.Register<ITodaySource>(_calendar);
        }

        private sealed class FakeCalendar : ITodaySource
        {
            public FakeCalendar(int key)
            {
                Assert.IsTrue(CalendarDay.TryParse(key, out CalendarDay day));
                Today = day;
            }

            public CalendarDay Today { get; private set; }

            public void Move(int days)
            {
                Today = Today.AddDays(days);
            }
        }
    }
}
