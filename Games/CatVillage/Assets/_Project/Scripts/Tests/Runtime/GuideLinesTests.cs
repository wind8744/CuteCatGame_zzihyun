using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 첫 만남의 한 줄을 실제 씬에서 본다 (M10f S6). 전부 [정지] 이고, 시간은 GuideLines.Advance 와 NoticeHud.Advance 로 넘긴다.
    /// 줄마다: 그 일을 정말로 하면 뜨고, 읽으면 저장에 남고, 이어한 뒤 같은 일을 다시 해도 뜨지 않는다.
    /// 그다음: 스스로 해낸 일, 지내던 저장, 첫날, 차례와 틈, 창·대사·정산·낚시·다른 안내와 부딪힐 때, 껐다 켜기.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 있으면 두 언어와 두 화면의 모습을 PNG 로 남긴다.
    /// </summary>
    public sealed class GuideLinesTests : SceneTestBase
    {
        private const string SectionId = "guide";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string FarmEntrance = "FromVillage";
        private const string VillageEntrance = "Start";
        private const string HomeId = PlayModeTestHelpers.HomeRegionId;
        private const string CatnipId = "Catnip";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const string MetIds =
            "\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\",\"waterAgain\",\"buySeeds\",\"greet\",\"seeBoard\"";
        private const string NoticePlatePath = "Notice/Plate";
        private const int Morning = 600;
        private const int LaterDay = 8;
        private const int ForageDay = 3;
        private const int FestivalEveDay = PlayModeTestHelpers.SpringFairDay - 1;

        // 봄의 끝에서 이틀 (당근은 사흘 걸린다).
        private const int LateSpringDay = 27;
        private const int Coins = 1000;
        private const float Tick = 0.1f;
        private const float PixelTolerance = 1f;

        private static readonly Vector2Int s_farmSpot = new Vector2Int(4, 11);
        private static readonly Vector2Int s_field = new Vector2Int(5, 11);
        private static readonly Vector2Int s_villageSpot = new Vector2Int(6, 16);
        private static readonly Vector2Int s_farFromBoard = new Vector2Int(19, 8);
        private static readonly Vector2Int s_homeSpot = new Vector2Int(6, 5);
        private static readonly Vector2Int s_homeFloor = new Vector2Int(6, 4);
        private static readonly Vector2Int s_shore = new Vector2Int(19, 10);
        private static readonly Vector2Int s_water = new Vector2Int(19, 11);
        private static readonly Vector2Int s_sparrow = new Vector2Int(29, 15);
        private static readonly Vector2Int s_besideSparrow = new Vector2Int(28, 15);

        private readonly List<string> _given = new List<string>();
        private EventBus _bus;
        private PhoneView _view;

        private static GuideController Guide => Object.FindAnyObjectByType<GuideController>();

        private static GuideLines Lines => Object.FindAnyObjectByType<GuideLines>();

        private static GuideSettings Settings => PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();

        private static float MinSeconds => Settings.LineReadSeconds;

        private static IEnumerable<string> LineIds()
        {
            return new[]
            {
                "fishing", "seasonEnd", "pet", "map", "festival", "rain", "repeat", "offline", "neighbor", "gift", "board", "forage", "ranch",
                "almanac", "kitchen", "furniture", "craft", "worker", "sleep", "rearrange",
            };
        }

        [TearDown]
        public void StopListening()
        {
            _bus?.Unsubscribe<GuideLineGiven>(OnGiven);
            _bus = null;
            _given.Clear();
            _view?.End();
            _view = null;
        }

        // ------------------------------------------------------------------ 줄마다

        [UnityTest]
        public IEnumerator Line_FirstMeeting_IsSaidOnceAndNeverAgain([ValueSource(nameof(LineIds))] string id)
        {
            yield return Open(id, AllBut(id));
            yield return Meet(id);
            yield return WaitForLine(id);
            Assert.IsFalse(Guide.HasSeenLine(id), "뜨자마자 읽은 것으로 쳤다");
            Notice.Advance(MinSeconds);
            Assert.IsTrue(Guide.HasSeenLine(id), "읽었는데 적지 않았다");

            // 이어한다. 처음과 같은 자리에서 같은 일을 한다.
            Assert.IsTrue(Saver.SaveNow());
            string section = PlayModeTestHelpers.ReadSection(SaveDirectory, SectionId);
            StringAssert.Contains(Quoted(id), section);
            yield return Open(id, AllBut(null));
            yield return Meet(id);
            for (int i = 0; i < 3; i++)
            {
                Lines.Advance(Settings.LineGapSeconds);
                Notice.Advance(Tick);
                Assert.AreNotEqual(TextOf(id), Notice.IsVisible ? Notice.Text : string.Empty, "이어하고 같은 일을 하니 다시 떴다");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Line_AlreadyDone_IsNotSaid()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, string.Empty);
            Listen();
            var done = new Dictionary<string, Action>
            {
                { "map", () => _bus.Publish(new MapRegionPicked()) },
                { "offline", () => _bus.Publish(new DayShown(DayShownKind.Away, LaterDay, Morning)) },
                { "fishing", () => _bus.Publish(new FishCaught()) },
                { "pet", () => _bus.Publish(new PetNotice(PetNoticeKind.Befriended, 0, 0)) },
                { "kitchen", () => _bus.Publish(new DishEaten()) },
                { "furniture", () => _bus.Publish(new DecorMoved(PlayModeTestHelpers.ChairItemId, Vector3.zero, true)) },
                { "craft", () => _bus.Publish(new FurnitureCrafted()) },
                { "worker", () => _bus.Publish(new WorkerHired()) },
                { "festival", () => _bus.Publish(new FestivalJudged(1, 4, 3)) },
            };
            foreach (KeyValuePair<string, Action> pair in done)
            {
                Assert.IsFalse(Guide.HasSeenLine(pair.Key), pair.Key);
                pair.Value();
                Assert.IsTrue(Guide.HasSeenLine(pair.Key), "스스로 해냈는데 적지 않았다: " + pair.Key);
            }

            // 가구를 거둔 것은 놓아 본 것이 아니고, 야생의 것이 한 번 먹은 것은 친구가 된 것이 아니다.
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, string.Empty);
            Listen();
            _bus.Publish(new DecorMoved(PlayModeTestHelpers.ChairItemId, Vector3.zero, false));
            _bus.Publish(new PetNotice(PetNoticeKind.Liked, 1, 3));
            Assert.IsFalse(Guide.HasSeenLine("furniture"));
            Assert.IsFalse(Guide.HasSeenLine("pet"));
        }

        [UnityTest]
        public IEnumerator Gift_GivenInTheWindow_IsAlreadyKnown()
        {
            yield return LoadGuide(
                VillageId, s_villageSpot, LaterDay, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipId, 2)), MetIds, AllBut("gift"));
            SelectItem(CatnipId);
            RequestTalk(AnyVisibleResident());
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsSecondaryShown, "주기 버튼");
            yield return GiveInDialogue();
            Assert.IsFalse(Guide.HasSeenLine("gift"));
            yield return CloseDialogue();
            Assert.IsTrue(Guide.HasSeenLine("gift"));
        }

        [UnityTest]
        public IEnumerator Repeat_HeldAcrossCells_IsAlreadyKnown_ButChainedPlantIsNot()
        {
            yield return LoadGuide(FarmId, s_farmSpot, LaterDay, null, MetIds, string.Empty);
            Listen();
            Work(ActionKind.Till, 0, false);
            yield return null;
            Work(ActionKind.Plant, 0, true);
            yield return null;
            Assert.IsFalse(Guide.HasSeenLine("repeat"), "한 칸을 갈고 심은 것을 이어서 한 것으로 쳤다");
            Work(ActionKind.Water, 1, true);
            yield return null;
            Assert.IsTrue(Guide.HasSeenLine("repeat"));
        }

        [UnityTest]
        public IEnumerator OldSave_TurnedOnLate_KnowsWhatTheSaveTells()
        {
            // 석 달을 지낸 저장. 안내 섹션이 없다.
            const int Day = 40;
            yield return LoadWild(
                true, FarmId, s_farmSpot, Day, Morning, null,
                "quest", PlayModeTestHelpers.CompletedQuestJson(9),
                "ranch", PlayModeTestHelpers.RanchJson(PlayModeTestHelpers.RanchAnimalJson(Day - 1, 0, 0)),
                "residents", PlayModeTestHelpers.ResidentsJson(PlayModeTestHelpers.ResidentJson(MochiId, 250, Day - 1, Day - 2)),
                "cooking", PlayModeTestHelpers.CookingJson(Day - 3),
                PlayModeTestHelpers.FestivalSectionId, PlayModeTestHelpers.FestivalJson(3, PlayModeTestHelpers.SpringFairDay, 50),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, 6, 4)),
                PlayModeTestHelpers.PetsSectionId, PlayModeTestHelpers.PetsJson(null, PlayModeTestHelpers.PetJson(PlayModeTestHelpers.SparrowPetId, 1, 0, 0, Day - 4)),
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.CloverItemId, PlayModeTestHelpers.CatnipPillowItemId }));
            Guide.SetOn(true);
            yield return null;
            yield return null;
            string[] known =
            {
                "neighbor", "gift", "board", "forage", "fishing", "pet", "kitchen", "furniture", "craft", "ranch", "festival", "rain", "sleep", "rearrange",
            };
            foreach (string id in LineIds())
            {
                Assert.AreEqual(Array.IndexOf(known, id) >= 0, Guide.HasSeenLine(id), id);
            }

            // 껐다 켜면 "다시 보기" 라 저장을 다시 훑지 않는다.
            Guide.SetOn(false);
            Guide.SetOn(true);
            yield return null;
            yield return null;
            Assert.IsFalse(Guide.HasSeenLine("ranch"));
        }

        // ------------------------------------------------------------------ 언제

        [UnityTest]
        public IEnumerator FirstDay_NothingIsSaid_AndItComesAfterTheMorningSummary()
        {
            yield return LoadGuide(VillageId, s_villageSpot, 1, null, MetIds, AllBut("board"));
            Listen();
            yield return OpenBoard();
            yield return CloseBoard();
            yield return Wait(3);
            CollectionAssert.IsEmpty(_given, "첫날인데 말했다");

            yield return SleepToSummary();
            Lines.Advance(Settings.LineGapSeconds);
            Notice.Advance(Tick);
            CollectionAssert.IsEmpty(_given, "정산이 떠 있는데 말했다");
            yield return DismissSummary();
            Assert.AreEqual(HomeId, World.CurrentRegion.Id, "전제: 집에서 깬다");
            Assert.IsFalse(IsWaiting("board"), "집에서 게시판의 말을 기다린다");

            // 둘째 날 게시판을 다시 보면 말한다.
            Assert.IsTrue(World.WarpTo(VillageId, VillageEntrance));
            StandAt(s_villageSpot);
            yield return null;
            yield return OpenBoard();
            yield return CloseBoard();
            Lines.Advance(Settings.LineGapSeconds);
            yield return WaitForLine("board");
        }

        // 첫날에도 하는 말 하나: 침대로 가라는 목표가 처음 뜰 때 자는 까닭을 말한다. 막혀야 나오는 힌트보다 먼저다.
        [UnityTest]
        public IEnumerator FirstDay_SleepGoal_SaysWhyAtOnce()
        {
            yield return Open("sleep", AllBut("sleep", "board"));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == GuideGoalKind.Sleep, "잠의 목표");
            yield return WaitForLine("sleep");
            Assert.AreEqual("Coins come after you sleep", Notice.Text);
        }

        [UnityTest]
        public IEnumerator Event_FarFromWhereItHappened_WaitsAndIsDroppedWithTheRegion()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, AllBut("board"));
            yield return OpenBoard();
            yield return CloseBoard();
            Assert.IsTrue(IsWaiting("board"));
            StandAt(s_farFromBoard);
            Listen();
            for (int i = 0; i < 3; i++)
            {
                Lines.Advance(Settings.LineGapSeconds);
                Notice.Advance(Tick);
                yield return null;
            }

            CollectionAssert.IsEmpty(_given, "게시판에서 멀리 왔는데 게시판의 말을 한다");
            StandAt(s_villageSpot);
            yield return WaitForLine("board");

            // 읽기 전에 멀어지면 떠 있던 것은 그대로 읽게 두고, 지역을 떠나면 버린다.
            Assert.IsTrue(World.WarpTo(FarmId, FarmEntrance));
            yield return null;
            Assert.IsFalse(IsWaiting("board"), "떠난 지역의 말이 줄에 남았다");
            Assert.IsFalse(Notice.IsVisible && Notice.Text == TextOf("board"), "다른 지역에서 게시판의 말이 떠 있다");
            Assert.IsFalse(Guide.HasSeenLine("board"));

            // 같은 일을 다시 하면 그 자리에서 뜬다.
            Assert.IsTrue(World.WarpTo(VillageId, VillageEntrance));
            StandAt(s_villageSpot);
            yield return OpenBoard();
            yield return CloseBoard();
            Lines.Advance(Settings.LineGapSeconds);
            yield return WaitForLine("board");
        }

        [UnityTest]
        public IEnumerator Map_JustToldInAHint_IsNotSaidAgainAtOnce()
        {
            yield return Open("map", AllBut("map"));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.IsPointingElsewhere, "전제: 다른 곳을 가리킨다");

            // 창이 끼어들어 아직 읽지 않은 채 줄에 있다.
            Services.Get<EventBus>().Publish(new ControlsLockChanged(true));
            Services.Get<EventBus>().Publish(new ControlsLockChanged(false));
            Assert.IsTrue(IsWaiting("map"), "전제: 지도의 말이 기다린다");
            FieldInfo given = typeof(GuideController).GetField("_isHintGiven", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo key = typeof(GuideController).GetField("_hintKey", BindingFlags.Instance | BindingFlags.NonPublic);
            given.SetValue(Guide, true);
            key.SetValue(Guide, TextKeys.NoticeGuideAway);
            Lines.Advance(Tick);
            Assert.IsFalse(IsWaiting("map"), "표시를 따라가라고 한 바로 뒤에 가는 길을 또 말한다");
        }

        [UnityTest]
        public IEnumerator FirstDayGoalLeft_HoldsLinesOnlyForTheFirstDays([Values(2, 3)] int day)
        {
            // 상자에 아직 넣지 않았다. 의뢰의 것만 들었으면 넣으라고 하지 않으므로 민들레를 든다.
            yield return LoadGuide(
                VillageId, s_villageSpot, day, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson("Dandelion", 2)),
                "\"harvest\",\"plant\",\"water\",\"sleep\"", AllBut("board"));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == GuideGoalKind.Ship, "전제: 첫날의 목표가 남아 있다");
            Listen();
            yield return OpenBoard();
            yield return CloseBoard();
            yield return Wait(3);
            Assert.AreEqual(day > Settings.LineHoldDays, _given.Contains("board"));
        }

        [UnityTest]
        public IEnumerator TwoLines_ComeOneByOneWithAGap()
        {
            yield return LoadGuide(HomeId, s_homeSpot, LaterDay, null, MetIds, AllBut("kitchen", "almanac"));
            yield return OpenKitchen();
            yield return CloseKitchen();
            yield return WaitForLine("kitchen");
            yield return OpenAlmanacAndClose();
            yield return WaitForLine("kitchen", "almanac");
            string first = Notice.Text;
            Notice.Advance(MinSeconds);
            Notice.Advance(MinSeconds * 10f);
            Assert.IsFalse(Notice.IsVisible);
            Lines.Advance(Settings.LineGapSeconds - 2f);
            Notice.Advance(Tick);
            Assert.IsFalse(Notice.IsVisible, "틈이 지나지 않았는데 다음 줄이 떴다");
            Lines.Advance(2f);
            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "둘째 줄");
            Assert.AreNotEqual(first, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Rain_NextDay_IsForgotten()
        {
            yield return LoadGuide(VillageId, s_villageSpot, PlayModeTestHelpers.FirstRainyDay, null, MetIds, AllBut("rain"));
            Assert.AreEqual(Weather.Clear, Seasons.GetWeather(PlayModeTestHelpers.FirstRainyDay + 1), "전제: 다음 날은 맑다");
            Assert.IsTrue(IsWaiting("rain"));
            _bus = Services.Get<EventBus>();
            _bus.Publish(new DayStarted(PlayModeTestHelpers.FirstRainyDay + 1, null, false));
            Assert.IsFalse(IsWaiting("rain"), "비 온 날의 말이 다음 날까지 기다린다");
        }

        [UnityTest]
        public IEnumerator DayTurns_BeforeTheLineIsRead_DropsWhatWasOnlyTrueThen_AndNeverMarksItSeen([ValueSource(nameof(LineIds))] string id)
        {
            // M10h S8: 그 순간에만 맞는 줄 (일어난 자리의 이야기, 그때의 상태, 그날의 소식) 은 밤을 넘기지 않는다. 집에서 잠들면 지역이 바뀌지 않아 아침까지 줄을 서 있었다.
            // 다음 날에도 그대로 맞는 줄은 남는다: 산 가구는 놓을 때까지, 맡길 이웃은 맡길 때까지다.
            yield return Open(id, AllBut(id));
            yield return Meet(id);
            yield return PlayModeTestHelpers.WaitUntil(() => IsQueued(id), "전제: 줄을 섰거나 판에 맡겨졌다: " + id);
            bool staysTrue = id == "furniture" || id == "worker";

            _bus = Services.Get<EventBus>();
            _bus.Publish(new DayStarted(Cycle.Day + 1, null, false));

            Assert.AreEqual(staysTrue, IsQueued(id), staysTrue ? "다음 날에도 맞는 줄을 버렸다" : "어제의 줄이 날을 넘겨 기다린다");
            Assert.IsFalse(Guide.HasSeenLine(id), "읽지 않은 줄을 본 것으로 적었다");
            if (!staysTrue)
            {
                Notice.Advance(Tick);
                Assert.AreNotEqual(TextOf(id), Notice.IsVisible ? Notice.Text : string.Empty, "거둔 줄이 판에 남았다");
            }
        }

        [UnityTest]
        public IEnumerator DayTurns_DroppedLine_IsSaidWhenItHappensAgain([Values("kitchen", "almanac", "board", "seasonEnd")] string id)
        {
            // 못 읽은 한 번뿐인 배움은 사라지지 않는다: 같은 일을 다시 하거나 (창) 같은 상태가 이어지면 (늦은 씨앗) 그 자리에서 다시 줄을 서고, 읽으면 그때 적힌다.
            yield return Open(id, AllBut(id));
            yield return Meet(id);
            yield return PlayModeTestHelpers.WaitUntil(() => IsQueued(id), "전제: 줄을 섰거나 판에 맡겨졌다: " + id);
            _bus = Services.Get<EventBus>();
            _bus.Publish(new DayStarted(Cycle.Day + 1, null, false));
            Assert.IsFalse(IsQueued(id), "전제: 날이 넘어가며 거뒀다");

            yield return Meet(id);
            yield return WaitForLine(id);
            Notice.Advance(MinSeconds);
            Assert.IsTrue(Guide.HasSeenLine(id), "다시 뜬 줄을 읽었는데 적지 않았다");
        }

        // ------------------------------------------------------------------ 부딪힐 때

        [UnityTest]
        public IEnumerator Window_BeforeItIsRead_TakesTheLineBackAndSaysItAgain()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, AllBut("board"));
            yield return OpenBoard();
            yield return CloseBoard();
            yield return WaitForLine("board");
            Notice.Advance(MinSeconds * 0.5f);
            yield return OpenShop();
            Assert.IsFalse(Notice.IsVisible, "창 위에 한 줄이 남았다");
            Notice.Advance(MinSeconds * 2f);
            Lines.Advance(Settings.LineGapSeconds);
            Assert.IsFalse(Notice.IsVisible, "창이 떠 있는데 말했다");
            Assert.IsFalse(Guide.HasSeenLine("board"));
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();
            yield return WaitForLine("board");

            // 대사도 같다: 대사 창이 안내 판을 숨기는 동안 시간이 흘러 버리지 않는다.
            Notice.Advance(MinSeconds * 0.5f);
            RequestTalk(AnyVisibleResident());
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "대사 창");
            Notice.Advance(MinSeconds * 2f);
            Assert.IsFalse(Guide.HasSeenLine("board"), "대사 뒤에 숨은 채 읽은 것이 됐다");
            yield return CloseDialogue();
            yield return WaitForLine("board");
            Notice.Advance(MinSeconds);
            Assert.IsTrue(Guide.HasSeenLine("board"));
        }

        [UnityTest]
        public IEnumerator OtherNotice_CoversEarly_LineReturns_AndLateHintGoesFirst()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, AllBut("board"));
            yield return OpenBoard();
            yield return CloseBoard();
            Services.Get<EventBus>().Publish(new GuideHint(true, TextKeys.NoticeGuideBoard));
            Lines.Advance(Tick);
            Notice.Advance(Tick);
            Assert.AreEqual(Text(TextKeys.NoticeGuideBoard), Notice.Text, "늦은 힌트가 먼저다");
            yield return WaitForLine("board");
            Notice.Advance(MinSeconds * 0.5f);
            Services.Get<EventBus>().Publish(new InventoryFull());
            Assert.AreEqual(Text(TextKeys.NoticeBagFull), Notice.Text, "거절이 한 줄 뒤로 밀렸다");
            Assert.IsFalse(Guide.HasSeenLine("board"));
            yield return WaitForLine("board");
            Notice.Advance(MinSeconds);
            Assert.IsTrue(Guide.HasSeenLine("board"));
        }

        [UnityTest]
        public IEnumerator FestivalEve_LineComesAfterTheNews()
        {
            yield return Open("festival", AllBut("festival"));
            yield return Meet("festival");
            Lines.Advance(Tick);
            Notice.Advance(Tick);
            StringAssert.EndsWith(FairTomorrowSuffix, Notice.Text);
            yield return WaitForLine("festival");
        }

        [UnityTest]
        public IEnumerator Fishing_OnlyItsOwnLine_AndABiteTakesItDown([Values(false, true)] bool isRead)
        {
            yield return LoadGuide(
                FarmId, s_shore, LaterDay, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot), MetIds, AllBut("fishing", "ranch"));
            Listen();
            Assert.IsTrue(UseCell(s_water));
            yield return null;
            _bus.Publish(new AnimalTouched("Cow", Vector3.zero, true, true));
            yield return WaitForLine("fishing");
            Notice.Advance(isRead ? MinSeconds : MinSeconds * 0.5f);
            Lines.Advance(Settings.LineGapSeconds * 2f);
            CollectionAssert.AreEqual(new[] { "fishing" }, _given.FindAll(id => id != null), "낚시 중에 다른 말을 했다");
            StartBite();
            Assert.IsFalse(Notice.IsVisible, "물었는데 한 줄이 떠 있다");
            Assert.AreEqual(isRead, Guide.HasSeenLine("fishing"));

            // 놓친 뒤 줄을 거두면 밀린 말이 나온다.
            Fishing.Cancel();
            Lines.Advance(Settings.LineGapSeconds);
            yield return WaitForLine("ranch");
        }

        [UnityTest]
        public IEnumerator Fishing_FirstCastRightAfterAnotherLine_DoesNotWaitForTheGap([Values(false, true)] bool isOtherRead)
        {
            yield return LoadGuide(
                FarmId, s_shore, LaterDay, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot), MetIds, AllBut("fishing", "ranch"));
            Services.Get<EventBus>().Publish(new AnimalTouched("Cow", Vector3.zero, true, true));
            yield return WaitForLine("ranch");
            Notice.Advance(isOtherRead ? MinSeconds : MinSeconds * 0.5f);
            Assert.AreEqual(isOtherRead, Guide.HasSeenLine("ranch"), "전제");

            // 느낌표의 뜻은 첫 입질 전에 들어야 쓸모가 있다. 떠 있던 말은 비키고, 다 읽지 않았으면 나중에 다시 뜬다.
            Assert.IsTrue(UseCell(s_water));
            yield return Wait(3);
            Notice.Advance(Tick);
            Assert.AreEqual(TextOf("fishing"), Notice.IsVisible ? Notice.Text : string.Empty, "첫 낚시의 한 줄이 다른 말의 틈에 밀렸다");
            Notice.Advance(MinSeconds);
            Assert.IsTrue(Guide.HasSeenLine("fishing"));
            Assert.AreEqual(isOtherRead, Guide.HasSeenLine("ranch"));
        }

        [UnityTest]
        public IEnumerator Fishing_BiteComesBeforeItCanBeRead_SaysNothingUntilTheNextCast()
        {
            yield return LoadGuide(
                FarmId, s_shore, LaterDay, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot), MetIds, AllBut("fishing"));
            Listen();
            Assert.IsTrue(UseCell(s_water));
            Fishing.Advance(Fishing.SecondsLeft - MinSeconds + Tick);
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 아직 물지 않았다");
            Lines.Advance(Tick);
            yield return Wait(3);
            CollectionAssert.DoesNotContain(_given, "fishing", "글을 읽느라 느낌표를 놓친다");
            Fishing.Cancel();
            yield return null;
            Assert.IsTrue(UseCell(s_water));
            yield return WaitForLine("fishing");
        }

        [UnityTest]
        public IEnumerator Ranch_WaitsUntilTheFarewellIsDown()
        {
            yield return LoadGuide(
                PlayModeTestHelpers.RanchRegionId, new Vector2Int(5, 9), LaterDay, null, MetIds, AllBut("ranch"),
                "quest", PlayModeTestHelpers.CompletedQuestJson(1));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == GuideGoalKind.TendAnimal, "전제: 돌보라고 한다");
            Assert.IsTrue(UseCell(RanchData.GetAnimalCell(0)));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == GuideGoalKind.Farewell, "끝의 인사");
            Lines.Advance(Settings.LineGapSeconds);
            Notice.Advance(Tick);
            Assert.IsTrue(IsWaiting("ranch"));
            Assert.AreNotEqual(TextOf("ranch"), Notice.IsVisible ? Notice.Text : string.Empty, "인사와 한 줄이 함께 떴다");
            _bus = Services.Get<EventBus>();
            _bus.Publish(new GuideFarewellSeen());
            yield return WaitForLine("ranch");
        }

        [UnityTest]
        public IEnumerator TurnedOff_StopsAtOnce_AndTurnedOnSaysThemAgain()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, AllBut("board"));
            yield return OpenBoard();
            yield return CloseBoard();
            yield return WaitForLine("board");
            Notice.Advance(MinSeconds * 0.5f);
            Guide.SetOn(false);
            yield return null;
            Assert.IsFalse(Notice.IsVisible, "껐는데 떠 있다");
            Assert.IsFalse(IsWaiting("board"));
            yield return OpenBoard();
            yield return CloseBoard();
            yield return Wait(3);
            Assert.IsFalse(Notice.IsVisible, "꺼졌는데 말한다");

            Guide.SetOn(true);
            yield return null;
            Assert.IsFalse(Guide.HasSeenLine("kitchen"), "다시 켰는데 본 것이 남았다");
        }

        [UnityTest]
        public IEnumerator OldSave_NeverTurnedOn_SaysNothingAndWritesNothing()
        {
            yield return LoadWild(true, VillageId, s_villageSpot, LaterDay, Morning, null);
            Listen();
            yield return OpenBoard();
            yield return CloseBoard();
            yield return Wait(3);
            CollectionAssert.IsEmpty(_given.FindAll(id => id != null));
            Assert.IsTrue(Saver.SaveNow());
            Assert.IsNull(PlayModeTestHelpers.ReadSection(SaveDirectory, SectionId));
        }

        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate()
        {
            // 가리킴이 문에 있고 (지도의 줄이 기다린다), 틈이 지나지 않아 맡기지는 않는 프레임.
            yield return Open("map", AllBut("map", "rain"));
            yield return WaitForLine("map");
            Notice.Advance(MinSeconds);
            GuideLines lines = Lines;
            Services.Get<EventBus>().Publish(new DayShown(DayShownKind.Slept, PlayModeTestHelpers.FirstRainyDay, Morning));
            Assert.IsTrue(IsWaiting("rain"));
            TestDelegate frame = () => lines.Advance(0.001f);
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ------------------------------------------------------------------ 모양

        [UnityTest]
        public IEnumerator EveryLine_FitsBesideTheMapAndTheGoal(
            [Values("ko", "en")] string language, [Values(PhoneView.SmallWidth, PhoneView.WideWidth)] int width)
        {
            yield return LoadGuide(FarmId, s_farmSpot, LaterDay, null, MetIds, AllBut(null));
            bool isWide = width == PhoneView.WideWidth;
            _view = PhoneView.Begin(width, isWide ? PhoneView.WideHeight : PhoneView.SmallHeight);
            SelectLocale(language);
            yield return _view.Settle(isWide);
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var plate = (RectTransform)hud.Find(NoticePlatePath);
            foreach (string id in LineIds())
            {
                Services.Get<EventBus>().Publish(new GuideLineGiven(id));
                Notice.Advance(Tick);
                Assert.AreEqual(TextOf(id), Notice.Text, id);
                Canvas.ForceUpdateCanvases();
                Rect rect = _view.RectOf(plate);
                Assert.IsTrue(
                    rect.xMin >= _view.SafeArea.xMin - PixelTolerance && rect.xMax <= _view.SafeArea.xMax + PixelTolerance
                    && rect.yMin >= _view.SafeArea.yMin - PixelTolerance, id + ": Safe Area 밖 " + rect);
                foreach (string other in new[] { ActionButtonName + "/Picture", "Map", "GuideGoal/Plate" })
                {
                    Assert.IsFalse(rect.Overlaps(_view.RectOf((RectTransform)hud.Find(other))), id + ": " + other + " 와 겹친다");
                }

                Capture("line-" + id + "-" + language + "-" + width);
                Services.Get<EventBus>().Publish(GuideLineGiven.Withdrawn);
                Assert.IsFalse(Notice.IsVisible);
            }
        }

        // ------------------------------------------------------------------ 그 줄의 자리에 서서 그 일을 한다

        private IEnumerator Open(string id, string lineIds)
        {
            switch (id)
            {
                case "fishing":
                    return LoadGuide(FarmId, s_shore, LaterDay, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot), MetIds, lineIds);
                case "seasonEnd":
                    return LoadGuide(
                        FarmId, s_farmSpot, LateSpringDay, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CarrotSeedsId, 5)), MetIds, lineIds,
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, s_field.x, s_field.y, string.Empty, 0, 0)));
                case "pet":
                    return LoadGuide(VillageId, s_besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null, MetIds, lineIds);
                case "map":
                    // 씨앗이 없고 들의 것은 다 냈으니 마을의 가게를 가리킨다.
                    return LoadGuide(
                        FarmId, s_farmSpot, LaterDay, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(string.Empty, 0)), MetIds, lineIds,
                        "quest", PlayModeTestHelpers.QuestJson(0, 0, 5, 5, 0, 0));
                case "festival":
                    return LoadGuide(VillageId, s_villageSpot, FestivalEveDay, null, MetIds, lineIds);
                case "rain":
                    return LoadGuide(VillageId, s_villageSpot, PlayModeTestHelpers.FirstRainyDay, null, MetIds, lineIds);
                case "forage":
                    return LoadGuide(VillageId, s_villageSpot, ForageDay, null, MetIds, lineIds);
                case "repeat":
                    return LoadGuide(FarmId, s_farmSpot, LaterDay, null, MetIds, lineIds);
                case "offline":
                    return LoadGuide(
                        FarmId, s_farmSpot, LaterDay, null, MetIds, lineIds,
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, s_field.x, s_field.y, CatnipId, 0, 0)));
                case "gift":
                    return LoadGuide(
                        VillageId, s_villageSpot, LaterDay, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipId, 2)), MetIds, lineIds);
                case "sleep":
                    return LoadGuide(FarmId, s_farmSpot, 1, null, "\"harvest\",\"plant\",\"water\",\"ship\"", lineIds);
                case "worker":
                    return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, lineIds, "residents", PlayModeTestHelpers.FriendlyResidentsJson());
                case "ranch":
                    return LoadGuide(
                        PlayModeTestHelpers.RanchRegionId, new Vector2Int(5, 9), LaterDay, null, MetIds + ",\"visitRanch\",\"tendAnimal\",\"farewell\"", lineIds,
                        "quest", PlayModeTestHelpers.CompletedQuestJson(1));
                case "rearrange":
                    return LoadGuide(
                        HomeId, s_homeSpot, LaterDay, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.WelcomeRugItemId, 1)), MetIds, lineIds,
                        PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0));
                case "almanac":
                case "kitchen":
                case "furniture":
                case "craft":
                    return LoadGuide(HomeId, s_homeSpot, LaterDay, null, MetIds, lineIds);
                default:
                    return LoadGuide(VillageId, s_villageSpot, LaterDay, null, MetIds, lineIds);
            }
        }

        private IEnumerator Meet(string id)
        {
            switch (id)
            {
                case "fishing":
                    Assert.IsTrue(UseCell(s_water));
                    break;
                case "seasonEnd":
                    SelectItem(CarrotSeedsId);
                    Assert.IsTrue(FaceCell(s_field));
                    yield return null;
                    Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "전제: 심기가 버튼에 있다");
                    break;
                case "pet":
                    Assert.IsTrue(FaceCell(s_sparrow));
                    break;
                case "festival":
                    // 전날 소식은 그날의 시계가 한 번 움직인 뒤에 온다.
                    Cycle.SetTime(FestivalEveDay, Morning);
                    Cycle.SetTime(FestivalEveDay, Morning + 10);
                    break;
                case "repeat":
                    for (int i = 0; i < Settings.RepeatPresses; i++)
                    {
                        Assert.IsTrue(UseCell(s_field + Vector2Int.right * i), "갈기 " + i);
                        yield return null;
                    }

                    break;
                case "offline":
                    Assert.IsTrue(UseCell(s_field));
                    break;
                case "neighbor":
                case "gift":
                    RequestTalk(AnyVisibleResident());
                    yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "대사 창");
                    Assert.IsFalse(DialoguePanel.IsSecondaryShown, "전제: 선물을 들고 있지 않다");
                    yield return CloseDialogue();
                    break;
                case "board":
                    yield return OpenBoard();
                    yield return CloseBoard();
                    break;
                case "forage":
                    Assert.IsTrue(Forage.PickAt(AnyForageHere()));
                    break;
                case "ranch":
                    Assert.IsTrue(UseCell(RanchData.GetAnimalCell(0)));
                    break;
                case "almanac":
                    yield return OpenAlmanacAndClose();
                    break;
                case "kitchen":
                    yield return OpenKitchen();
                    yield return CloseKitchen();
                    break;
                case "rearrange":
                    SelectItem(PlayModeTestHelpers.WelcomeRugItemId);
                    Assert.IsTrue(UseCell(s_homeFloor));
                    AssertPiece(s_homeFloor, PlayModeTestHelpers.WelcomeRugItemId);
                    break;
                case "craft":
                    yield return OpenCraft();
                    yield return CloseFurniture();
                    break;
                case "furniture":
                    yield return OpenFurnitureShop();
                    int pieces = Economy.Coins;
                    ClickOrder(0);
                    Assert.Less(Economy.Coins, pieces, "전제: 샀다");
                    yield return CloseFurniture();
                    break;
            }

            yield return null;
        }

        private IEnumerator OpenAlmanacAndClose()
        {
            yield return OpenAlmanac();
            yield return CloseAlmanac();
        }

        private string AnyVisibleResident()
        {
            foreach (string id in new[] { MochiId, NabiId, KkamiId })
            {
                if (IsResidentVisible(id))
                {
                    return id;
                }
            }

            Assert.Fail("전제: 이 지역에 나와 있는 주민이 없다");
            return null;
        }

        private Vector2Int AnyForageHere()
        {
            for (int i = 0; i < Wilds.ForageSpotCount; i++)
            {
                if (Wilds.GetForageRegionId(i) == World.CurrentRegion.Id && Forage.GetItemAtSpot(i) != null)
                {
                    return Wilds.GetForageCell(i);
                }
            }

            Assert.Fail("전제: 이 지역에 난 것이 없다");
            return default;
        }

        // ------------------------------------------------------------------ 도우미

        private IEnumerator LoadGuide(string regionId, Vector2Int cell, int day, string bag, string goalIds, string lineIds, params string[] extra)
        {
            var sections = new List<string>(extra)
            {
                "economy", PlayModeTestHelpers.EconomyJson(Coins),
                SectionId, "{\"_isOn\":true,\"_goalIds\":[" + goalIds + "],\"_lineIds\":[" + lineIds + "]}",
            };
            return LoadWild(true, regionId, cell, day, Morning, bag, sections.ToArray());
        }

        // 그 줄들만 아직 보지 않은 장부.
        private static string AllBut(params string[] ids)
        {
            var seen = new List<string> { "\"press\"", "\"walk\"" };
            foreach (string id in LineIds())
            {
                if (ids == null || Array.IndexOf(ids, id) < 0)
                {
                    seen.Add(Quoted(id));
                }
            }

            return string.Join(",", seen);
        }

        private static string Quoted(string id)
        {
            return "\"" + id + "\"";
        }

        private void Listen()
        {
            StopListening();
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<GuideLineGiven>(OnGiven);
        }

        private void OnGiven(GuideLineGiven message)
        {
            _given.Add(message.Id);
        }

        // 밭일 하나가 끝났다. isRepeat: 누른 채 이어 했다 (플레이어의 수가 함께 는다).
        private void Work(ActionKind kind, int step, bool isRepeat)
        {
            Services.Get<EventBus>().Publish(new FieldWorked(kind, World.CurrentRegion.CellToWorld(s_field + Vector2Int.right * step)));
            if (isRepeat)
            {
                FieldInfo repeats = typeof(PlayerController).GetField("_repeatCount", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(repeats);
                repeats.SetValue(Player, Player.RepeatCount + 1);
            }
        }

        private static bool IsWaiting(string id)
        {
            FieldInfo field = typeof(GuideLines).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var queue = (GuideLineQueue)field.GetValue(Lines);
            for (int i = 0; i < Settings.LineCount; i++)
            {
                if (Settings.GetGuideLine(i).Id == id)
                {
                    return queue.IsWanted(i);
                }
            }

            Assert.Fail("표에 없는 줄이다: " + id);
            return false;
        }

        // 줄을 섰거나 안내 판에 맡겨졌다 (급한 줄은 선 프레임에 맡겨진다).
        private static bool IsQueued(string id)
        {
            FieldInfo field = typeof(GuideLines).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var queue = (GuideLineQueue)field.GetValue(Lines);
            for (int i = 0; i < Settings.LineCount; i++)
            {
                if (Settings.GetGuideLine(i).Id == id)
                {
                    return queue.IsWanted(i) || queue.Given == i;
                }
            }

            Assert.Fail("표에 없는 줄이다: " + id);
            return false;
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        // 앞의 안내를 넘기며 그 줄 가운데 하나가 뜰 때까지 본다.
        private IEnumerator WaitForLine(params string[] ids)
        {
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    if (Notice.IsVisible && Array.Exists(ids, id => Notice.Text == TextOf(id)))
                    {
                        return true;
                    }

                    Notice.Advance(Tick);
                    return false;
                },
                "한 줄이 뜸: " + string.Join(", ", ids));
        }

        private static string TextOf(string id)
        {
            return Text(TextKeys.GuideLine(id));
        }

        private static string Text(string key)
        {
            return GameText.Get(GameText.CurrentTable(), key);
        }

        private void Capture(string name)
        {
            string folder = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                _view.Save(Path.Combine(folder, "m10f-fix1-" + name + ".png"));
            }
        }
    }
}
