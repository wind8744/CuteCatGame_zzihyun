using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using NUnit.Framework;
using TMPro;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 안내의 모양을 실제 씬에서 본다 (M10f S4). 전부 [정지] 다.
    /// 앞의 묶음은 안내가 꺼진 저장에서 버스에 사건을 직접 내어 UI 만 본다: 목표 판의 도장과 끝의 인사, 가리킴의 자리와 보이는 때, 겹침.
    /// 뒤의 묶음은 안내가 켜진 저장에서 주인과 UI 를 함께 본다: 첫 누름의 튐, 늦은 힌트, 창과 낚시 중에 멈추는 시계, 꺼진 안내.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 있으면 겹침 시험이 화면을 PNG 로 남긴다.
    /// </summary>
    public sealed class GuideHudTests : SceneTestBase
    {
        private const string SectionId = "guide";
        private const string CatnipItemId = "Catnip";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string CaptureVariable = "CATVILLAGE_CAPTURE_DIR";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string FirstThree = "\"harvest\",\"plant\",\"water\"";
        private const string OpeningIds = FirstThree + ",\"ship\",\"sleep\",\"waterAgain\",\"buySeeds\"";
        private const string PressedLine = "\"press\"";
        private const string BothLines = "\"walk\",\"press\"";
        private const string PlatePath = "GuideGoal/Plate";
        private const string TapPath = PlatePath + "/Tap";
        private const string DiscPath = "GuidePointer/Disc";
        private const string NoticePath = "Notice/Plate";
        private const string GainName = "Gain";
        private const string PictureName = "Picture";

        private const int Morning = 600;
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const float Step = 0.25f;
        private const float PixelTolerance = 1f;

        // 가리킴의 대상을 화면 안팎으로 훑는 폭과 간격 (칸).
        private const float SweepX = 9f;

        // SE 의 가로 (pt) 와 누르는 것의 가장 작은 크기 (pt).
        private const float SmallScreenPoints = 667f;
        private const float MinTapPoints = 44f;
        private const float SweepY = 6f;
        private const float SweepStep = 0.75f;

        private static readonly GuideGoalKind[] s_afterQuest = { GuideGoalKind.VisitRanch, GuideGoalKind.TendAnimal, GuideGoalKind.Farewell };
        private static readonly Vector2Int s_farmSpot = new Vector2Int(8, 9);

        // 집의 가운데와 책장의 아래 칸. 집과 농장의 스폰.
        private static readonly Vector2Int s_homeMiddle = new Vector2Int(4, 3);
        private static readonly Vector2Int s_belowBookshelf = new Vector2Int(3, 5);
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromVillageSpawnId = "FromVillage";

        // 접힌 판의 폭이 펴진 폭에서 차지해도 되는 몫과, 누르는 자리의 오른쪽 끝에서 안으로 들어온 누름의 자리 (캔버스 단위).
        private const float FoldedShare = 0.7f;
        private const float TapEdge = 12f;
        private static readonly Vector2Int s_shore = new Vector2Int(19, 10);
        private static readonly Vector2Int s_water = new Vector2Int(19, 11);

        private readonly List<GuideHint> _hints = new List<GuideHint>();
        private readonly List<GuideNudge> _nudges = new List<GuideNudge>();
        private EventBus _bus;

        private static GuideController Guide => Object.FindAnyObjectByType<GuideController>();

        private static GuideGoalPlate Plate => Object.FindAnyObjectByType<GuideGoalPlate>();

        private static GuidePointer Pointer => Object.FindAnyObjectByType<GuidePointer>();

        private static GuideSettings Settings => PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();

        private static Transform Hud => GameObject.Find(HudCanvasName).transform;

        [TearDown]
        public void StopListening()
        {
            if (_bus != null)
            {
                _bus.Unsubscribe<GuideHint>(_hints.Add);
                _bus.Unsubscribe<GuideNudge>(_nudges.Add);
                _bus = null;
            }

            _hints.Clear();
            _nudges.Clear();
        }

        // ------------------------------------------------------------------ 목표 판

        [UnityTest]
        public IEnumerator Plate_Reached_StampsThenShowsTheNextGoal()
        {
            yield return LoadGameFrozen();
            GuideGoalPlate plate = Plate;
            Assert.IsFalse(plate.IsVisible);
            ShowGoal(GuideGoalKind.Harvest, 3, 4, false);
            Assert.IsTrue(plate.IsVisible);
            StringAssert.Contains("3/4", plate.Text);
            Sprite basket = plate.Picture;

            ShowGoal(GuideGoalKind.Plant, 0, 4, true);
            Assert.IsTrue(plate.IsStamping);
            Assert.AreEqual(GuideGoalKind.Harvest, plate.Goal, "도장은 이룬 목표에 찍힌다");
            StringAssert.Contains("4/4", plate.Text, "마지막 하나가 차지 않은 채 도장이 찍혔다");
            Assert.AreNotSame(basket, plate.Picture);

            // 도장이 찍힌 동안 다음 목표의 수가 바뀌어도 도장은 그대로다.
            ShowGoal(GuideGoalKind.Plant, 1, 4, false);
            Assert.AreEqual(GuideGoalKind.Harvest, plate.Goal);
            plate.Advance(Settings.StampSeconds + Step);
            Assert.IsFalse(plate.IsStamping);
            Assert.AreEqual(GuideGoalKind.Plant, plate.Goal);
            StringAssert.Contains("1/4", plate.Text);
        }

        [UnityTest]
        public IEnumerator Plate_SkippedOrTurnedOff_HasNoStamp()
        {
            yield return LoadGameFrozen();
            GuideGoalPlate plate = Plate;
            ShowGoal(GuideGoalKind.Plant, 1, 4, false);
            ShowGoal(GuideGoalKind.Water, 0, 4, false);
            Assert.IsFalse(plate.IsStamping, "건너뛴 목표에 도장이 찍혔다");
            Assert.AreEqual(GuideGoalKind.Water, plate.Goal);

            ShowGoal(GuideGoalKind.Ship, 0, 0, true);
            Assert.IsTrue(plate.IsStamping);
            ShowGoal(GuideGoalKind.None, 0, 0, false);
            Assert.IsFalse(plate.IsVisible, "껐는데 도장이 남았다");
            Assert.IsFalse(plate.IsStamping);
        }

        [UnityTest]
        public IEnumerator Plate_Farewell_LeavesByItself()
        {
            yield return LoadGameFrozen();
            GuideGoalPlate plate = Plate;
            ShowGoal(GuideGoalKind.Farewell, 0, 0, false);
            plate.Advance(Settings.FarewellSeconds * 0.5f);
            Assert.IsTrue(plate.IsVisible, "읽기도 전에 내렸다");

            // 창에 가린 동안에는 시간이 흐르지 않는다.
            using (var seen = new EventLog<GuideFarewellSeen>())
            {
                EventBus bus = Services.Get<EventBus>();
                bus.Publish(new ControlsLockChanged(true));
                plate.Advance(Settings.FarewellSeconds * 10f);
                Assert.IsTrue(plate.IsVisible, "창에 가린 사이에 흘러갔다");
                Assert.AreEqual(0, seen.Count);
                bus.Publish(new ControlsLockChanged(false));
                plate.Advance(Settings.FarewellSeconds);
                Assert.IsFalse(plate.IsVisible);
                Assert.AreEqual(1, seen.Count, "다 보였다고 알리지 않았다");
            }
        }

        [UnityTest]
        public IEnumerator Plate_Touched_ShowsThePointerAgain()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.SeeBoard, 0, 0, false);
            PointAt(CameraSpot(1f, 0f), false);
            Tick();
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown, "전제: 사라졌다");
            Canvas.ForceUpdateCanvases();
            var tap = (RectTransform)Hud.Find(TapPath);
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, RectTransformUtility.WorldToScreenPoint(null, tap.TransformPoint(tap.rect.center)));
            yield return PlayModeTestHelpers.WaitUntil(() => Pointer.IsShown, "목표 판을 누르면 다시 가리킴");
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown, "누른 뒤로 계속 가리킨다");
        }

        [UnityTest]
        public IEnumerator Plate_LocaleChanged_IsWrittenAgainAndHugsTheText()
        {
            yield return LoadGameFrozen();
            GuideGoalPlate plate = Plate;
            ShowGoal(GuideGoalKind.Harvest, 1, 4, false);
            string english = plate.Text;
            SelectLocale(KoreanCode);
            yield return null;
            Assert.AreNotEqual(english, plate.Text);
            var rect = (RectTransform)Hud.Find(PlatePath);
            float harvest = rect.rect.width;
            ShowGoal(GuideGoalKind.Sleep, 0, 0, false);
            Assert.AreNotEqual(harvest, rect.rect.width, "판이 글의 폭을 따르지 않는다");
        }

        // ------------------------------------------------------------------ 실내의 목표 판 (M10g 고침)

        [UnityTest]
        public IEnumerator Plate_InTheHome_ShowsItsWordsForAWhileThenFoldsToThePictureAndCount()
        {
            yield return LoadHome(true, s_homeMiddle, null);
            GuideGoalPlate plate = Plate;
            GuideSettings settings = Settings;
            var rect = (RectTransform)Hud.Find(PlatePath);
            var tap = (RectTransform)Hud.Find(TapPath);
            ShowGoal(GuideGoalKind.Harvest, 2, 4, false);
            Assert.IsFalse(plate.IsFolded, "새 목표가 실내에서 접힌 채 떴다");
            string words = plate.Text;
            Assert.AreEqual(words, plate.ShownText);
            float fullWidth = rect.rect.width;
            float tapRight = TapRight(tap);

            // 글을 펴 두는 시간이 다하기 직전까지 펴져 있고, 다하면 그림과 수만 남게 접힌다.
            PassPlate(settings.RoomGoalSeconds - 2f * Step);
            Assert.IsFalse(plate.IsFolded, "글을 펴 두는 시간이 다하기 전에 접혔다");
            PassPlate(3f * Step + settings.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, "글을 펴 두는 시간이 지났는데 접히지 않았다");
            Assert.AreEqual("2/4", plate.ShownText, "접힌 판에는 수만 남는다");
            Assert.AreEqual(words, plate.Text, "접혀도 판의 글 (읽는 쪽이 보는 것) 은 그대로다");
            float foldedWidth = rect.rect.width;
            Assert.Less(foldedWidth, fullWidth * FoldedShare, "접힌 판이 좁아지지 않았다");
            Assert.AreEqual(tapRight, TapRight(tap), PixelTolerance, "접히자 누르는 자리가 줄었다");

            // 수가 오르면 접힌 채 수만 바뀐다.
            ShowGoal(GuideGoalKind.Harvest, 3, 4, false);
            Assert.IsTrue(plate.IsFolded, "수가 올랐다고 판이 펴졌다");
            Assert.AreEqual("3/4", plate.ShownText);

            // 판을 누르면 다시 편다. 누르는 자리는 펴진 폭 그대로라, 접힌 판의 오른쪽 밖 (글이 있던 자리) 을 눌러도 된다.
            Canvas.ForceUpdateCanvases();
            Vector3 beyond = tap.TransformPoint(new Vector3(tap.rect.xMax - TapEdge, tap.rect.center.y, 0f));
            Assert.Greater(beyond.x, rect.TransformPoint(new Vector3(rect.rect.xMax, 0f, 0f)).x, "전제: 누르는 곳은 접힌 판의 오른쪽 밖이다");
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, RectTransformUtility.WorldToScreenPoint(null, beyond));
            yield return PlayModeTestHelpers.WaitUntil(() => !plate.IsFolded, "접힌 판을 누르면 편다");
            Assert.AreEqual(plate.Text, plate.ShownText);
            Assert.AreEqual(fullWidth, rect.rect.width, PixelTolerance, "다시 편 판의 폭이 처음과 다르다");

            // 다시 접힌 뒤 새 목표가 오면 펴서 보인다. 수를 세지 않는 목표는 접히면 그림만 남는다.
            PassPlate(settings.RoomGoalSeconds + settings.GoalFoldSeconds + Step);
            Assert.IsTrue(plate.IsFolded);
            ShowGoal(GuideGoalKind.Sleep, 0, 0, false);
            Assert.IsFalse(plate.IsFolded, "새 목표가 접힌 채 왔다");
            PassPlate(settings.RoomGoalSeconds + settings.GoalFoldSeconds + Step);
            Assert.IsTrue(plate.IsFolded);
            Assert.IsEmpty(plate.ShownText, "수를 세지 않는 목표의 접힌 판에 글이 남았다");
            Assert.LessOrEqual(rect.rect.width, foldedWidth, "그림만 남은 판이 수가 있는 판보다 넓다");

            // 아침 (정산이 닫혔다) 에는 무엇을 할 날인지 다시 펴서 보인다.
            Services.Get<EventBus>().Publish(new DayShown(DayShownKind.Slept, 2, Morning));
            Assert.IsFalse(plate.IsFolded, "아침에 판이 접힌 채다");
        }

        [UnityTest]
        public IEnumerator Plate_InTheHome_FoldsWhileSomethingIsAimedAt_AndThatTimeIsNotSpent()
        {
            yield return LoadHome(true, s_homeMiddle, null);
            GuideGoalPlate plate = Plate;
            GuideSettings settings = Settings;
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            ShowGoal(GuideGoalKind.Harvest, 2, 4, false);
            PassPlate(Step);
            Assert.IsFalse(plate.IsFolded, "전제: 방금 온 목표는 펴져 있다");

            // 책장 앞에 서서 올려다본다: 동작 버튼이 할 일을 내고 꺾쇠가 뜬다. 판이 그 위에 있으므로 접는다.
            StandFacing(s_belowBookshelf, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreNotEqual(ActionKind.None, player.Offer.Kind, "전제: 책장을 겨눴다");
            PassPlate(Step);
            Assert.IsTrue(plate.IsFolded, "시설을 겨눴는데 판이 펴져 있다");

            // 겨누는 동안에는 글을 펴 둘 시간이 닳지 않는다: 오래 겨누다 물러서도 남은 시간만큼 다시 편다.
            PassPlate(settings.RoomGoalSeconds * 2f);
            StandFacing(s_homeMiddle, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.None, player.Offer.Kind, "전제: 겨누는 것이 없다");
            PassPlate(Step);
            Assert.IsFalse(plate.IsFolded, "물러섰는데 남은 시간 동안 다시 펴지 않았다");
            PassPlate(settings.RoomGoalSeconds + settings.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, "물러선 뒤 남은 시간이 지났는데 접히지 않았다");
        }

        [UnityTest]
        public IEnumerator Plate_StampAndFarewellStayOpen_AndOutdoorsNeverFolds()
        {
            yield return LoadHome(true, s_homeMiddle, null);
            GuideGoalPlate plate = Plate;
            GuideSettings settings = Settings;
            EventBus bus = Services.Get<EventBus>();
            float longWhile = settings.RoomGoalSeconds + settings.GoalFoldSeconds + Step;
            ShowGoal(GuideGoalKind.Harvest, 3, 4, false);
            PassPlate(longWhile);
            Assert.IsTrue(plate.IsFolded, "전제: 접혔다");

            // 이루면 접힌 판이 펴지며 도장이 찍힌다 (다 찬 수와 글이 보인다). 도장이 끝나면 다음 목표가 펴져서 온다.
            ShowGoal(GuideGoalKind.Plant, 0, 4, true);
            Assert.IsTrue(plate.IsStamping);
            Assert.IsFalse(plate.IsFolded, "도장이 접힌 판에 찍혔다");
            StringAssert.Contains("4/4", plate.ShownText);
            Assert.AreEqual(plate.Text, plate.ShownText);
            plate.Advance(settings.StampSeconds + Step);
            Assert.AreEqual(GuideGoalKind.Plant, plate.Goal);
            Assert.IsFalse(plate.IsFolded, "도장 뒤의 새 목표가 접힌 채 왔다");

            // 끝의 인사는 떠 있는 내내 펴져 있다 (겨누고 있어도).
            ShowGoal(GuideGoalKind.Farewell, 0, 0, false);
            bus.Publish(new ActionOfferChanged(ActionKind.Sleep));
            PassPlate(Mathf.Min(longWhile, settings.FarewellSeconds - Step));
            Assert.AreEqual(GuideGoalKind.Farewell, plate.Goal, "전제: 끝의 인사가 아직 떠 있다");
            Assert.IsFalse(plate.IsFolded, "끝의 인사가 접혔다");
            bus.Publish(new ActionOfferChanged(ActionKind.None));

            // 바깥에서는 시간이 지나도, 무엇을 겨눠도 접지 않는다.
            Assert.IsTrue(World.WarpTo(FarmId, FromVillageSpawnId), "농장으로 옮기지 못했다");
            ShowGoal(GuideGoalKind.Harvest, 1, 4, false);
            PassPlate(longWhile * 2f);
            Assert.IsFalse(plate.IsFolded, "바깥에서 판이 접혔다");
            bus.Publish(new ActionOfferChanged(ActionKind.Harvest));
            PassPlate(Step);
            Assert.IsFalse(plate.IsFolded, "바깥에서 겨누자 판이 접혔다");
            bus.Publish(new ActionOfferChanged(ActionKind.None));

            // 집에 들어서면 글을 잠깐 펴 보이고 접는다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            Assert.IsFalse(plate.IsFolded, "집에 들어선 순간에 판이 접혀 있다");
            PassPlate(longWhile);
            Assert.IsTrue(plate.IsFolded, "집에 들어선 뒤 시간이 지났는데 접히지 않았다");
        }

        // ------------------------------------------------------------------ 가리킴

        [UnityTest]
        public IEnumerator Pointer_StandsByTheTargetOrAtTheEdge()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.Ship, 0, 0, false);

            // 고양이는 화면의 가운데에 있다. 곁에 있을 때의 자리는 Pointer_AroundTheCat_… 이 본다.
            PointAt(CameraSpot(3f, 0f), false);
            Tick();
            Assert.IsTrue(Pointer.IsShown);
            Assert.IsTrue(Pointer.IsInside);
            Assert.AreEqual(270f, TailAngle(), 1f, "대상 위에서 아래를 가리킨다");

            PointAt(CameraSpot(20f, 0f), false);
            Tick();
            Assert.IsFalse(Pointer.IsInside);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, TailAngle()), 20f, "오른쪽 밖인데 오른쪽을 가리키지 않는다");

            // 대상이 위 띠에 붙었다. 아래에 서서 위를 가리킨다.
            PointAt(CameraSpot(3f, 2.8f), false);
            Tick();
            Assert.IsTrue(Pointer.IsInside);
            Assert.AreEqual(90f, TailAngle(), 1f);
        }

        [UnityTest]
        public IEnumerator Pointer_AroundTheCat_NeverCoversIt()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.Ship, 0, 0, false);
            var failures = new List<string>();
            int shown = 0;
            for (float y = -2f; y <= 2f; y += 0.25f)
            {
                for (float x = -2f; x <= 2f; x += 0.25f)
                {
                    PointAt(Player.transform.position + new Vector3(x, y, 0f), false);
                    Tick();
                    Tick();
                    if (Pointer.IsShown)
                    {
                        shown++;
                        if (PinRect().Overlaps(CatRect()))
                        {
                            failures.Add(x + ", " + y);
                        }
                    }
                }
            }

            Assert.IsEmpty(failures, "가리킴이 고양이를 덮는 대상의 자리 (고양이에서, 칸): " + string.Join(" / ", failures));
            Assert.Greater(shown, 17 * 17 / 2, "거의 숨기만 한다");
        }

        [UnityTest]
        public IEnumerator Pointer_CatPassesBy_TurnsOnceAndStaysPut()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.Ship, 0, 0, false);
            Vector3 start = Player.transform.position;
            Vector3 target = start + new Vector3(0f, 1f, 0f);
            Player.transform.position = start + new Vector3(0f, -1f, 0f);
            PointAt(target, false);
            Tick();
            Tick();
            Assert.AreEqual(270f, TailAngle(), 1f, "전제: 고양이가 멀면 대상의 위다");

            // 대상의 위쪽으로 걸어 올라가며 매 프레임 조금씩 떤다. 자리는 한 번만 바뀐다.
            int turns = 0;
            float angle = TailAngle();
            for (int i = 0; i <= 300; i++)
            {
                float shake = i % 2 == 0 ? 0.03f : -0.03f;
                Player.transform.position = start + new Vector3(0f, -1f + i * 0.01f + shake, 0f);
                Pointer.Advance(0.02f);
                turns += Mathf.Abs(Mathf.DeltaAngle(angle, TailAngle())) > 1f ? 1 : 0;
                angle = TailAngle();
            }

            Assert.AreEqual(90f, TailAngle(), 1f, "대상의 바로 위에 선 고양이를 비켜 아래로 가지 않았다");
            Assert.AreEqual(1, turns, "자리를 오간다");
        }

        [UnityTest]
        public IEnumerator Pointer_NoRoomByTheCat_HidesWithoutUsingItsTime()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.SeeBoard, 0, 0, false);
            Assert.IsTrue(TryFindCrowded(out Vector3 target, out Vector3 cat), "전제: 설 자리가 없는 때가 있다");
            Services.Get<EventBus>().Publish(new GuideHint(true, null));
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown, "전제: 그동안 숨어 있다");

            // 고양이가 비키면 숨어 있던 동안은 없던 것과 같다.
            Player.transform.position = cat + (cat - target).normalized * 6f;
            Tick();
            Tick();
            Assert.IsTrue(Pointer.IsShown, "숨어 있는 동안 보일 시간이 닳았다");
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown, "보인 뒤에도 시간이 닳지 않는다");
        }

        [UnityTest]
        public IEnumerator Pointer_AtTheEdgeOfNoRoom_NeverFlickers()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.Ship, 0, 0, false);
            var failures = new List<string>();
            int hidden = 0;
            int shown = 0;
            foreach (Vector3 target in EdgeTargets())
            {
                PointAt(target, false);
                for (float y = -1.5f; y <= 1f; y += 0.125f)
                {
                    for (float x = -1.5f; x <= 1.5f; x += 0.02f)
                    {
                        // 고양이가 제자리에서 조금씩 떤다. 보였다 숨는 일은 한 번까지다.
                        int changes = 0;
                        bool wasShown = false;
                        for (int i = 0; i < 6; i++)
                        {
                            Player.transform.position = target + new Vector3(x + (i % 2 == 0 ? 0.01f : -0.01f), y, 0f);
                            Tick();
                            changes += i > 0 && Pointer.IsShown != wasShown ? 1 : 0;
                            wasShown = Pointer.IsShown;
                        }

                        hidden += wasShown ? 0 : 1;
                        shown += wasShown ? 1 : 0;
                        if (changes > 1)
                        {
                            failures.Add(target + " 에서 " + x + ", " + y);
                        }
                    }
                }
            }

            TestContext.Out.WriteLine("보임 " + shown + ", 숨음 " + hidden);
            Assert.Greater(hidden, 0, "전제: 설 자리가 없는 때가 있다");
            Assert.Greater(shown, hidden, "거의 숨기만 한다");
            Assert.IsEmpty(failures, failures.Count + " 곳에서 깜박인다: " + string.Join(" / ", failures.GetRange(0, Mathf.Min(8, failures.Count))));
        }

        [UnityTest]
        public IEnumerator Pointer_HidesWhenItWouldGetInTheWay()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.Harvest, 0, 4, false);
            PointAt(CameraSpot(1f, 0f), true);
            Tick();
            Assert.IsFalse(Pointer.IsShown, "버튼이 이미 그 일을 하겠다는데 가리킨다");

            PointAt(CameraSpot(1f, 0f), false);
            Tick();
            Assert.IsTrue(Pointer.IsShown);
            Services.Get<EventBus>().Publish(new ControlsLockChanged(true));
            Tick();
            Assert.IsFalse(Pointer.IsShown, "창이 떴는데 가리킨다");
            Services.Get<EventBus>().Publish(new ControlsLockChanged(false));
            Tick();
            Assert.IsTrue(Pointer.IsShown);

            ShowGoal(GuideGoalKind.Plant, 0, 4, true);
            Tick();
            Assert.IsFalse(Pointer.IsShown, "도장이 찍히는 동안 가리킨다");
            Plate.Advance(Settings.StampSeconds + Step);
            Tick();
            Assert.IsTrue(Pointer.IsShown);
        }

        [UnityTest]
        public IEnumerator Pointer_AfterTheFirstDay_ShowsForAWhileOnly()
        {
            yield return LoadGameFrozen();
            ShowGoal(GuideGoalKind.SeeBoard, 0, 0, false);
            PointAt(CameraSpot(1f, 0f), false);
            Tick();
            Assert.IsTrue(Pointer.IsShown);
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown, "첫날이 지났는데 계속 가리킨다");

            EventBus bus = Services.Get<EventBus>();
            bus.Publish(new GuideHint(true, null));
            Tick();
            Assert.IsTrue(Pointer.IsShown, "막혔는데 다시 보이지 않는다");
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown);
            bus.Publish(GuideHint.Withdrawn);
            Tick();
            Assert.IsFalse(Pointer.IsShown, "거둔 힌트에 다시 보인다");

            // 같은 목표 안에서 할 일이 바뀌었다 (심기 뒤의 물 주기).
            Vector3 next = CameraSpot(2f, 0f);
            bus.Publish(new GuidePointerChanged(true, next, next.y + 0.5f, false, false, 1));
            Tick();
            Assert.IsTrue(Pointer.IsShown, "할 일이 바뀌었는데 가리키지 않는다");
            PassPointerSeconds();
            Assert.IsFalse(Pointer.IsShown);

            ShowGoal(GuideGoalKind.Ship, 0, 0, false);
            Tick();
            PassPointerSeconds();
            Assert.IsTrue(Pointer.IsShown, "첫날의 목표는 늘 가리킨다");
        }

        [UnityTest]
        public IEnumerator ReduceShake_NothingHops()
        {
            yield return LoadGameFrozen();
            Services.Get<DeviceSettings>().SetReduceShake(true);
            ShowGoal(GuideGoalKind.Ship, 0, 0, false);
            PointAt(CameraSpot(0f, 0f), false);
            Tick();
            Tick();
            var disc = (RectTransform)Hud.Find(DiscPath);
            Vector2 place = disc.anchoredPosition;
            Transform icon = Hud.Find(PlatePath + "/Icon");
            for (int i = 0; i < 12; i++)
            {
                Pointer.Advance(0.05f);
                Plate.Advance(0.05f);
                Assert.AreEqual(0f, Vector2.Distance(place, disc.anchoredPosition), 0.01f);
                Assert.AreEqual(Vector3.one, icon.localScale);
            }

            Services.Get<DeviceSettings>().SetReduceShake(false);
            float farthest = 0f;
            for (int i = 0; i < 30; i++)
            {
                Pointer.Advance(0.05f);
                farthest = Mathf.Max(farthest, Vector2.Distance(place, disc.anchoredPosition));
            }

            Assert.Greater(farthest, Settings.HopHeight * 0.5f, "전제: 설정을 끄면 튄다");
        }

        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, BothLines, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            GuideController guide = Guide;
            GuidePointer pointer = Pointer;
            GuideGoalPlate plate = Plate;
            Tick();
            Assert.IsTrue(pointer.IsShown, "전제: 가리키고 있다");
            TestDelegate frame = () =>
            {
                guide.Help(0.01f);
                plate.Advance(0.01f);
                pointer.Advance(0.01f);
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // 화면 셋 × 양손 × 두 언어: 목표 판과 가리킴이 위 띠, 조작 뭉치, 안내 판, 쉬는 스틱과 겹치지 않고 Safe Area 안이다.
        [UnityTest]
        public IEnumerator Layout_NothingOverlaps(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(KoreanCode, EnglishCode)] string locale)
        {
            yield return LoadGameFrozen();
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            var failures = new List<string>();
            try
            {
                yield return view.Settle(screen.z != 0);
                SelectLocale(locale);
                Hud.GetComponent<HudMirror>().SetMirrored(isMirrored);
                Canvas.ForceUpdateCanvases();
                PhoneView.ReportHudCorner();
                yield return null;

                // 꼬리까지 단 모든 글이 잘리지 않는지 보고, 그 가운데 가장 넓은 것으로 겹침을 잰다.
                var plate = (RectTransform)Hud.Find(PlatePath);
                ShowWidestGoal(plate, failures);
                Dictionary<string, Rect> others = Others(view);
                Rect plateRect = view.RectOf(plate);
                CheckInside(plateRect, view.SafeArea, "목표 판", failures);
                CheckTap(view, screen, failures);
                foreach (KeyValuePair<string, Rect> other in others)
                {
                    CheckApart(plateRect, other.Value, "목표 판과 " + other.Key, failures);
                }

                // 훑는 동안에는 늘 가리키는 목표로 둔다. 목표 판의 자리는 위에서 잰 가장 넓은 것이다.
                others.Add("목표 판", plateRect);
                ShowGoal(GuideGoalKind.Ship, 0, 0, false);
                Vector3 middle = CameraSpot(0f, 0f);
                int seen = 0;
                for (float y = -SweepY; y <= SweepY; y += SweepStep)
                {
                    for (float x = -SweepX; x <= SweepX; x += SweepStep)
                    {
                        PointAt(middle + new Vector3(x, y, 0f), false);
                        Tick();
                        Tick();
                        Assert.IsTrue(Pointer.IsShown);
                        seen++;
                        CheckPointer(view, others, new Vector2(x, y), failures);
                    }
                }

                Assert.Greater(seen, 0);
                Capture(view, "layout-" + screen.x + (isMirrored ? "-left-" : "-right-") + locale);
            }
            finally
            {
                view.End();
            }

            Assert.IsEmpty(failures, failures.Count + " 곳: " + string.Join("\n", failures.GetRange(0, Mathf.Min(12, failures.Count))));
        }

        /// <summary>고양이가 바로 곁에 선 대상들을 가리키는 화면 (M10f 고침 6): 윗줄과 아랫줄의 작물, 침대, 상자, 물가. 핀이 고양이를 덮지 않는다.</summary>
        [UnityTest]
        public IEnumerator Pointer_TargetNextToTheCat_IsCaptured([Values("crop-above", "crop-below", "bed", "box", "water")] string id)
        {
            GuideGoalKind goal = GuideGoalKind.Harvest;
            Vector2Int cell = new Vector2Int(9, 11);
            switch (id)
            {
                case "bed":
                    yield return LoadHome(true, new Vector2Int(2, 5), null);
                    goal = GuideGoalKind.Sleep;
                    cell = CellOf(Object.FindAnyObjectByType<Bed>());
                    break;
                case "box":
                    yield return LoadWild(true, FarmId, s_farmSpot, 1, Morning, null);
                    goal = GuideGoalKind.Ship;
                    cell = CellOf(Object.FindAnyObjectByType<ShippingBin>());
                    break;
                case "water":
                    yield return LoadWild(true, FarmId, s_shore, 1, Morning, null);
                    goal = GuideGoalKind.SeeBoard;
                    cell = s_water;
                    break;
                default:
                    var plots = new List<string>();
                    for (int i = 0; i < 40; i++)
                    {
                        plots.Add(PlayModeTestHelpers.PlotJson(FarmId, 5 + i % 10, 9 + i / 10, i / 10 % 2 == 0 ? "Tomato" : "Pumpkin", 5, 0));
                    }

                    yield return LoadGameWithFarm(true, FarmId, new Vector2Int(9, 10), PlayModeTestHelpers.FarmLevelJson(2, 0, plots.ToArray()), null);
                    cell = id == "crop-above" ? new Vector2Int(9, 11) : new Vector2Int(9, 9);
                    break;
            }

            SelectLocale(KoreanCode);
            bool isBelow = id == "crop-below";
            Vector3 spot = World.CurrentRegion.CellToWorld(cell + (isBelow ? Vector2Int.up : Vector2Int.down));
            Player.transform.position = spot;
            ShowGoal(goal, 0, 0, false);
            Rect area = World.CurrentRegion.TryGetInteractableAt(cell, out Interactable facility)
                ? World.CurrentRegion.TargetArea(facility)
                : World.CurrentRegion.CellArea(cell);
            Services.Get<EventBus>().Publish(new GuidePointerChanged(true, World.CurrentRegion.CellToWorld(cell), area.yMax, false, false, 0));
            foreach (Vector3Int screen in Screens())
            {
                PhoneView view = PhoneView.Begin(screen.x, screen.y);
                try
                {
                    yield return view.Settle(screen.z != 0);
                    Tick();
                    Tick();
                    Canvas.ForceUpdateCanvases();
                    string folder = Environment.GetEnvironmentVariable(CaptureVariable);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        view.Save(Path.Combine(folder, "m10f-fix6-pin-" + id + "-" + screen.x + ".png"));
                    }

                    Assert.IsTrue(Pointer.IsShown, "설 자리가 있는데 숨었다: " + screen.x);
                    Assert.IsFalse(PinRect().Overlaps(CatRect()), "핀이 고양이를 덮는다: " + screen.x);
                }
                finally
                {
                    view.End();
                }
            }
        }

        private Vector2Int CellOf(Interactable facility)
        {
            return World.CurrentRegion.WorldToCell(facility.transform.position);
        }

        // 집은 화면보다 작아 카메라가 서 있다. 실제로 뜨는 가장 넓은 목표의 판이 북쪽 벽의 시설을 얼마나 덮는지, 접히면 비키는지 화면으로 남긴다.
        [UnityTest]
        public IEnumerator Home_LongestGoal_IsCaptured([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            yield return LoadHome(true, s_homeMiddle, null);
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                SelectLocale(EnglishCode);
                KoreanLayoutTests.ShowWidestGuideGoal(out _);
                yield return null;
                Assert.IsTrue(Plate.IsVisible);
                Assert.IsFalse(Plate.IsFolded, "방금 온 목표가 접혀 있다");
                Capture(view, "home-" + screen.x);

                // 글을 펴 두는 시간이 지나 접힌 판 (그림과 수).
                PassPlate(Settings.RoomGoalSeconds + Settings.GoalFoldSeconds + Step);
                Assert.IsTrue(Plate.IsFolded);
                Capture(view, "home-folded-" + screen.x);
            }
            finally
            {
                view.End();
            }
        }

        // 말로 하는 것들이 실제로 판에 뜬 화면: 다른 곳의 힌트, 물 앞의 낚싯대. 글이 떠 있는지 확인한 뒤에 찍는다.
        [UnityTest]
        public IEnumerator Words_OnTheScreen_AreCaptured(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(KoreanCode, EnglishCode)] string locale)
        {
            yield return LoadWild(true, FarmId, s_shore, 8, Morning, PlayModeTestHelpers.StarterBagJson());
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                SelectLocale(locale);
                StandFacing(s_shore, Vector2Int.up);
                yield return null;
                yield return null;
                Assert.AreEqual(ActionKind.HoldRod, Object.FindAnyObjectByType<ActionPadButton>().ShownKind, "전제: 물 앞이다");
                ShowGoal(GuideGoalKind.WaterCrops, 5, 14, false);
                Services.Get<EventBus>().Publish(new GuideHint(true, TextKeys.NoticeGuideAway));
                Notice.Advance(Step);
                Assert.AreEqual(GameText.Get(GameText.CurrentTable(), TextKeys.NoticeGuideAway), Notice.IsVisible ? Notice.Text : string.Empty);
                Canvas.ForceUpdateCanvases();
                Capture(view, "away-" + screen.x + "-" + locale);
                Assert.IsTrue(Notice.IsVisible);
            }
            finally
            {
                view.End();
            }
        }

        // 의뢰의 것과 재화의 차례가 보이는 순간들 (결정 200·201·202): 게시판의 흐린 재화 줄과 제 차례의 재화 줄, 상자가 남긴 말과 묻는 말, 선물 목표.
        [UnityTest]
        public IEnumerator QuestTurns_OnTheScreen_AreCaptured(
            [Values("board-part", "board-full", "box-kept", "box-ask", "gift")] string id, [Values(KoreanCode, EnglishCode)] string locale)
        {
            string pumpkins = PlayModeTestHelpers.SlotJson("Pumpkin", 3);
            string catnip = PlayModeTestHelpers.SlotJson(CatnipItemId, 4);
            bool isBoard = id.StartsWith("board", StringComparison.Ordinal);
            string bag = id == "box-ask" || isBoard ? PlayModeTestHelpers.StarterBagJson(catnip) : PlayModeTestHelpers.StarterBagJson(pumpkins, catnip);
            int given = id == "board-full" ? 1 : 0;
            string quest = PlayModeTestHelpers.QuestJson(
                PlayModeTestHelpers.QuestCatnip * given, PlayModeTestHelpers.QuestCarrot * given, id == "gift" ? 0 : PlayModeTestHelpers.QuestMinnow,
                PlayModeTestHelpers.QuestClover * given, 0, 0);
            string known = id == "gift" ? OpeningIds + ",\"greet\"" : OpeningIds + ",\"greet\",\"gift\",\"seeBoard\"";
            bool isBox = id.StartsWith("box", StringComparison.Ordinal);
            yield return LoadWild(
                true, isBox ? FarmId : VillageId, isBox ? new Vector2Int(24, 3) : new Vector2Int(6, 16), id == "gift" ? 3 : 8, Morning, bag,
                "economy", PlayModeTestHelpers.EconomyJson(isBoard ? 520 : 0, id == "gift" ? new[] { PlayModeTestHelpers.SlotJson("Pumpkin", 100) } : new string[0]), "quest", quest, SectionId, GuideJson(true, known, BothLines));
            SelectLocale(locale);
            yield return null;
            yield return null;
            switch (id)
            {
                case "board-part":
                case "board-full":
                    yield return OpenBoard();
                    Assert.AreEqual(given == 0, Board.IsCoinsWaiting);
                    break;
                case "gift":
                    yield return WaitForGoal(GuideGoalKind.Gift);
                    break;
                default:
                    RequestShip();
                    string words = id == "box-kept"
                        ? GameText.Format(GameText.CurrentTable(), TextKeys.NoticeShippedKept, "3", "4")
                        : GameText.Format(GameText.CurrentTable(), TextKeys.NoticeShipQuest, "4");
                    Assert.AreEqual(words, Notice.Text);
                    Assert.AreEqual(4, Bag.CountOf(CatnipItemId));
                    break;
            }

            foreach (Vector3Int screen in Screens())
            {
                PhoneView view = PhoneView.Begin(screen.x, screen.y);
                try
                {
                    yield return view.Settle(screen.z != 0);
                    Canvas.ForceUpdateCanvases();
                    string folder = Environment.GetEnvironmentVariable(CaptureVariable);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        view.Save(Path.Combine(folder, "m10f-fix6-" + id + "-" + screen.x + "-" + locale + ".png"));
                    }
                }
                finally
                {
                    view.End();
                }
            }
        }

        // ------------------------------------------------------------------ 주인과 함께

        [UnityTest]
        public IEnumerator FirstPress_ButtonHopsUntilItIsPressedOnce_AndNeverAgain()
        {
            FreezeTime();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            PlayModeTestHelpers.Click(GameObject.Find(TitleCanvasName).transform, "NewGameButton");
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
            yield return WaitForGoal(GuideGoalKind.Harvest);
            Listen();
            Assert.IsTrue(UseCellIsOffered(), "전제: 버튼이 수확을 제안한다");
            Pass(Settings.NudgeSeconds + Step);
            Assert.AreEqual(1, CountNudges(GuideNudgeKind.Press));
            Assert.AreEqual(0, CountNudges(GuideNudgeKind.Walk), "할 일이 버튼에 있는데 걸으라고 한다");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.AreEqual(1, button.NudgeCount);
            Assert.IsFalse(Pointer.IsShown, "할 일이 버튼에 있는데 가리킴이 떴다");

            Assert.IsTrue(UseCell(new Vector2Int(5, 11)));
            yield return null;
            Pass(Settings.NudgeSeconds * 3f);
            Assert.AreEqual(1, CountNudges(GuideNudgeKind.Press), "눌렀는데 또 튄다");
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.Contains(PressedLine, PlayModeTestHelpers.ReadSection(SaveDirectory, SectionId), "이어하면 다시 튄다");
        }

        [UnityTest]
        public IEnumerator FirstStep_StickHopsWhenTheWorkIsAway()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, PressedLine, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            Listen();
            Pass(Settings.NudgeSeconds + Step);
            Assert.AreEqual(1, CountNudges(GuideNudgeKind.Walk));

            // 스무 초를 서 있으면 걷는 법을 말로 한다.
            Pass(Settings.HintIdleSeconds);
            Assert.AreEqual(TextKeys.NoticeGuideWalk, _hints[0].Key);
        }

        [UnityTest]
        public IEnumerator LateHint_ComesInWords_AndIsTakenBackOnProgress()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, BothLines, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            Listen();
            Pass(Settings.HintIdleSeconds - 2f);
            Assert.AreEqual(0, _hints.Count, "이르다");
            Pass(4f);
            Assert.AreEqual(1, _hints.Count);
            Assert.AreEqual(TextKeys.NoticeGuideBox, _hints[0].Key);
            NoticeHud notice = Object.FindAnyObjectByType<NoticeHud>();
            yield return PlayModeTestHelpers.WaitUntil(() => notice.IsVisible, "늦은 힌트가 뜸");
            Assert.AreEqual(GameText.Get(GameText.CurrentTable(), TextKeys.NoticeGuideBox), notice.Text);

            RequestShip();
            yield return null;
            yield return null;
            Assert.IsFalse(_hints[_hints.Count - 1].IsGiven, "풀렸는데 거두지 않았다");
        }

        [UnityTest]
        public IEnumerator LateHint_ClockStopsInWindowsAndWhileFishing()
        {
            yield return LoadGuide(VillageId, new Vector2Int(6, 16), 8, OpeningIds, BothLines, 0);
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "목표가 뜸");
            yield return PlayModeTestHelpers.WaitUntil(() => IdleSeconds() > 0f, "전제: 시계가 흐른다");
            yield return OpenShop();
            float before = IdleSeconds();
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.3f);
            Assert.AreEqual(before, IdleSeconds(), "가게 창이 떠 있는데 센다");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();

            yield return LoadWild(
                true, FarmId, s_shore, 8, Morning, PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot),
                "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, OpeningIds, BothLines));
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal != GuideGoalKind.None, "목표가 뜸");
            Assert.IsTrue(UseCell(s_water));
            yield return null;
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 드리웠다");
            Guide.Help(Step);
            before = IdleSeconds();
            Pass(Settings.HintIdleSeconds * 2f);
            Assert.AreEqual(before, IdleSeconds(), "낚시 중인데 센다");
            Tick();
            Assert.IsFalse(Pointer.IsShown, "낚시 중인데 가리킨다");
        }

        [UnityTest]
        public IEnumerator WalkHint_LastInputWasTheKeyboard_IsNotSaid()
        {
            yield return LoadGameFrozen();
            NoticeHud notice = Object.FindAnyObjectByType<NoticeHud>();
            HoldKeys(Key.LeftShift);
            yield return null;
            yield return null;
            HoldKeys();
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<KeyHints>().IsShown, "전제: 키 표시가 보인다");
            Services.Get<EventBus>().Publish(new GuideHint(true, TextKeys.NoticeGuideWalk));
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.2f);
            Assert.IsFalse(notice.IsVisible, "키보드로 하는 사람에게 스틱을 밀라고 한다");
            Services.Get<EventBus>().Publish(new GuideHint(true, TextKeys.NoticeGuideBox));
            yield return PlayModeTestHelpers.WaitUntil(() => notice.IsVisible, "다른 힌트는 뜸");
        }

        [UnityTest]
        public IEnumerator GuideOffOrNeverStarted_ShowsNothing([Values(false, true)] bool hasSection)
        {
            yield return hasSection
                ? LoadWild(true, FarmId, s_farmSpot, 1, Morning, null, SectionId, GuideJson(false, FirstThree, string.Empty))
                : LoadGameFrozen();
            Listen();
            yield return null;
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.3f);
            Assert.IsFalse(Guide.IsOn);
            Assert.IsFalse(Plate.IsVisible);
            Assert.IsFalse(Pointer.IsShown);
            Assert.AreEqual(0, _hints.Count + _nudges.Count);
        }

        /// <summary>폰 셋: x 폭, y 높이 (픽셀), z 노치(1)인가. SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        // ------------------------------------------------------------------ 도우미

        private void Listen()
        {
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<GuideHint>(_hints.Add);
            _bus.Subscribe<GuideNudge>(_nudges.Add);
        }

        private int CountNudges(GuideNudgeKind kind)
        {
            return _nudges.FindAll(nudge => nudge.Kind == kind).Count;
        }

        private IEnumerator LoadGuide(string regionId, Vector2Int cell, int day, string goalIds, string lineIds, int catnip)
        {
            string bag = catnip > 0 ? PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, catnip)) : null;
            yield return LoadWild(
                true, regionId, cell, day, Morning, bag, "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, goalIds, lineIds));
        }

        private static string GuideJson(bool isOn, string goalIds, string lineIds)
        {
            return "{\"_isOn\":" + (isOn ? "true" : "false") + ",\"_goalIds\":[" + goalIds + "],\"_lineIds\":[" + lineIds + "]}";
        }

        private static IEnumerator WaitForGoal(GuideGoalKind goal)
        {
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == goal && Plate.Goal == goal, "목표: " + goal);
        }

        private bool UseCellIsOffered()
        {
            return Object.FindAnyObjectByType<PlayerController>().Offer.Kind == ActionKind.Harvest;
        }

        // 막힌 때를 재는 시계로 실제 시간을 넘긴다.
        private static void Pass(float seconds)
        {
            GuideController guide = Guide;
            for (float passed = 0f; passed < seconds; passed += Step)
            {
                guide.Help(Step);
            }
        }

        private static float IdleSeconds()
        {
            FieldInfo field = typeof(GuideController).GetField("_hintTimer", BindingFlags.Instance | BindingFlags.NonPublic);
            return ((GuideHintTimer)field.GetValue(Guide)).IdleSeconds;
        }

        // 뜰 수 있는 글을 하나씩 꼬리와 함께 띄워 보고, 가장 넓었던 글을 띄워 둔다. 글은 표에서 만든 것을 그대로 넣는다.
        private static void ShowWidestGoal(RectTransform plate, List<string> failures)
        {
            Services.Get<EventBus>().Publish(
                new GuideGoalChanged(GuideGoalKind.WaterCrops, string.Empty, 4, 14, ActionKind.Water, false, 4, 5));
            Assert.IsNotEmpty(Plate.QuestText, "전제: 꼬리가 붙었다");
            var label = plate.Find("Label").GetComponent<TMP_Text>();
            var tail = plate.Find("Quest").GetComponent<TMP_Text>();
            Action fit = (Action)Delegate.CreateDelegate(
                typeof(Action), Plate, typeof(GuideGoalPlate).GetMethod("FitWidth", BindingFlags.Instance | BindingFlags.NonPublic));
            string widest = string.Empty;
            float width = 0f;
            StringTable table = GameText.CurrentTable();
            foreach (string text in KoreanLayoutTests.GuideGoalTexts(table))
            {
                // 의뢰를 마친 뒤의 셋에는 꼬리가 붙지 않는다.
                tail.gameObject.SetActive(!Array.Exists(
                    s_afterQuest, goal => GameText.Format(table, TextKeys.GuideGoal(goal), "44/44") == text));
                label.text = text;
                fit();
                Canvas.ForceUpdateCanvases();
                if (label.preferredWidth > label.rectTransform.rect.width + 0.5f || tail.preferredWidth > tail.rectTransform.rect.width + 0.5f)
                {
                    failures.Add("판에 다 들지 않는다: " + text);
                }

                if (plate.rect.width > width)
                {
                    width = plate.rect.width;
                    widest = text;
                }
            }

            TestContext.Out.WriteLine("가장 넓은 판 " + width + ": " + widest);
            label.text = widest;
            tail.gameObject.SetActive(!Array.Exists(s_afterQuest, goal => GameText.Get(table, TextKeys.GuideGoal(goal)) == widest));
            fit();
            Canvas.ForceUpdateCanvases();
        }

        // 목표 판의 실제 시간을 흘린다.
        private static void PassPlate(float seconds)
        {
            GuideGoalPlate plate = Plate;
            for (float passed = 0f; passed < seconds; passed += Step)
            {
                plate.Advance(Mathf.Min(Step, seconds - passed));
            }
        }

        // 누르는 자리의 오른쪽 끝 (HUD 캔버스의 로컬 x).
        private static float TapRight(RectTransform tap)
        {
            Canvas.ForceUpdateCanvases();
            return Hud.InverseTransformPoint(tap.TransformPoint(new Vector3(tap.rect.xMax, 0f, 0f))).x;
        }

        private static void ShowGoal(GuideGoalKind goal, int count, int total, bool isPreviousReached)
        {
            ActionKind picture = goal == GuideGoalKind.Harvest ? ActionKind.Harvest : goal == GuideGoalKind.Plant ? ActionKind.Plant : ActionKind.Ship;
            Services.Get<EventBus>().Publish(new GuideGoalChanged(goal, string.Empty, count, total, picture, isPreviousReached));
        }

        private static void PointAt(Vector3 world, bool isMuted)
        {
            Services.Get<EventBus>().Publish(new GuidePointerChanged(true, world, world.y + 0.5f, false, isMuted, 0));
        }

        // 화면의 가장자리와 모서리에 가까운 대상들. 네 쪽 가운데 몇이 화면 밖이라 고양이가 나머지를 막을 수 있다.
        private static List<Vector3> EdgeTargets()
        {
            Camera view = Camera.main;
            var targets = new List<Vector3>();
            foreach (float y in new[] { 0.15f, 0.25f, 0.7f, 0.8f, 0.9f })
            {
                foreach (float x in new[] { 0.05f, 0.1f, 0.5f, 0.9f, 0.95f })
                {
                    Vector3 spot = view.ViewportToWorldPoint(new Vector3(x, y, 0f));
                    targets.Add(new Vector3(spot.x, spot.y, 0f));
                }
            }

            return targets;
        }

        // 핀이 설 자리가 없어 숨는 대상과 고양이의 자리. 찾으면 그대로 세워 둔다.
        private bool TryFindCrowded(out Vector3 target, out Vector3 cat)
        {
            foreach (Vector3 spot in EdgeTargets())
            {
                target = spot;
                PointAt(target, false);
                for (float y = -1.5f; y <= 1f; y += 0.125f)
                {
                    for (float x = -1.5f; x <= 1.5f; x += 0.125f)
                    {
                        cat = target + new Vector3(x, y, 0f);
                        Player.transform.position = cat;
                        Services.Get<EventBus>().Publish(new GuideHint(true, null));
                        Tick();
                        Tick();
                        if (!Pointer.IsShown)
                        {
                            return true;
                        }
                    }
                }
            }

            target = cat = Vector3.zero;
            return false;
        }

        // 핀이 화면에서 덮는 자리 (픽셀): 둥근 쪽에 뾰족한 끝까지 더한 것.
        private static Rect PinRect()
        {
            var corners = new Vector3[4];
            var disc = (RectTransform)Hud.Find(DiscPath);
            disc.GetWorldCorners(corners);
            FieldInfo reach = typeof(GuidePointer).GetField("_reach", BindingFlags.Instance | BindingFlags.NonPublic);
            Vector3 tipAt = Hud.Find(DiscPath + "/Tail").TransformPoint(Vector3.right * (float)reach.GetValue(Pointer));
            Vector2 low = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 high = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            Vector2 tip = RectTransformUtility.WorldToScreenPoint(null, tipAt);
            low = Vector2.Min(low, tip);
            high = Vector2.Max(high, tip);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private Rect CatRect()
        {
            Vector3 feet = Player.transform.position;
            Vector2 low = Camera.main.WorldToScreenPoint(feet + new Vector3(-0.3f, 0.02f, 0f));
            Vector2 high = Camera.main.WorldToScreenPoint(feet + new Vector3(0.3f, 0.7f, 0f));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // 화면 가운데에서 그만큼 (칸) 떨어진 월드의 자리.
        private static Vector3 CameraSpot(float x, float y)
        {
            Vector3 middle = Camera.main.transform.position;
            return new Vector3(middle.x + x, middle.y + y, 0f);
        }

        private static void Tick()
        {
            Pointer.Advance(Step);
        }

        private static void PassPointerSeconds()
        {
            for (float passed = 0f; passed < Settings.PointerSeconds + 1f; passed += Step)
            {
                Tick();
            }
        }

        private static float TailAngle()
        {
            return Hud.Find(DiscPath + "/Tail").localEulerAngles.z;
        }

        // 가리킴이 덮으면 안 되는 것들. 안내 판은 꺼져 있어도 자리는 그대로다.
        private Dictionary<string, Rect> Others(PhoneView view)
        {
            var others = new Dictionary<string, Rect>
            {
                { "동작 버튼", view.RectOf((RectTransform)Hud.Find(ActionButtonName + "/" + PictureName)) },
                { "든 것 칸", view.RectOf((RectTransform)HotbarToggle().Find(HotbarHeldName)) },
                { "지도", view.RectOf((RectTransform)Hud.Find("Map")) },
                { "획득 알약", view.RectOf((RectTransform)Hotbar.transform.Find(GainName)) },
                { "안내 판", view.RectOf((RectTransform)Hud.Find(NoticePath)) },
            };
            StickRestHint stick = Object.FindAnyObjectByType<StickRestHint>();
            Assert.IsNotNull(stick);
            if (stick.IsShown)
            {
                others.Add("쉬는 스틱", view.RectOf((RectTransform)stick.transform));
            }

            return others;
        }

        private static void CheckPointer(PhoneView view, Dictionary<string, Rect> others, Vector2 at, List<string> failures)
        {
            Rect disc = view.RectOf((RectTransform)Hud.Find(DiscPath));
            CheckInside(disc, view.SafeArea, at + " 원판", failures);
            foreach (KeyValuePair<string, Rect> other in others)
            {
                CheckApart(disc, other.Value, at + " 원판과 " + other.Key, failures);
            }
        }

        // 판의 누르는 자리: SE 에서 44 pt 이상, 스틱 구역과도 다른 버튼과도 겹치지 않는다.
        private static void CheckTap(PhoneView view, Vector3Int screen, List<string> failures)
        {
            Rect tap = view.RectOf((RectTransform)Hud.Find(TapPath));
            CheckInside(tap, view.SafeArea, "판의 누르는 자리", failures);
            float point = screen.x / SmallScreenPoints;
            if (screen.x == PhoneView.SmallWidth && (tap.height < MinTapPoints * point - PixelTolerance || tap.width < MinTapPoints * point))
            {
                failures.Add("판의 누르는 자리가 44 pt 보다 작다: " + tap);
            }

            CheckApart(tap, view.RectOf((RectTransform)Object.FindAnyObjectByType<FloatingStick>().transform), "판의 누르는 자리와 스틱 구역", failures);
            foreach (Button button in Hud.GetComponentsInChildren<Button>())
            {
                CheckApart(tap, view.RectOf((RectTransform)button.transform), "판의 누르는 자리와 " + button.name, failures);
            }
        }

        private static void CheckInside(Rect inner, Rect outer, string what, List<string> failures)
        {
            if (inner.xMin < outer.xMin - PixelTolerance || inner.xMax > outer.xMax + PixelTolerance
                || inner.yMin < outer.yMin - PixelTolerance || inner.yMax > outer.yMax + PixelTolerance)
            {
                failures.Add(what + ": Safe Area 밖 " + inner + " / " + outer);
            }
        }

        private static void CheckApart(Rect a, Rect b, string what, List<string> failures)
        {
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            if (overlapX > PixelTolerance && overlapY > PixelTolerance)
            {
                failures.Add(what + ": 겹침 " + a + " / " + b);
            }
        }

        private static void Capture(PhoneView view, string name)
        {
            string folder = Environment.GetEnvironmentVariable(CaptureVariable);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            PointAt(CameraSpot(SweepX * 2f, -1f), false);
            Tick();
            Tick();
            view.Save(Path.Combine(folder, "m10f-fix2-hud-" + name + ".png"));
        }
    }
}
