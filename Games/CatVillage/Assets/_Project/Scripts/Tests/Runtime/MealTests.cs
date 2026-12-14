using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 먹기를 Game 씬에서 확인한다: 요리를 고른 채 자기 칸을 탭하면 그 자리에서 하나를 먹고 그날의 걷기가 빨라진다.
    /// 요리를 고르지 않았거나, 자기 칸이 아니거나, 그 칸에 밭일·줍기·다른 대상이 있으면 탭은 전과 같은 길로 간다.
    /// 먹은 상태는 먹은 날짜가 오늘과 같은가다: 날이 넘어가는 어떤 길에서도 꺼지고 먹은 날짜는 지우지 않는다.
    /// 먹기는 걷지 않으므로 거의 전부 [정지] 다. 도착해서 일어나는 것과 걷는 속도를 보는 테스트만 시간을 흘린다.
    /// M10d S4a 에서 자기 칸의 탭(TapSelf)을 자기 칸의 동작(UseOwnCell)으로 바꿨다. 시험 이름의 "Tap" 은 옛 이름이다. "S5 에서 지움" 이 붙은 시험만 탭 길로 남는다.
    /// </summary>
    public sealed class MealTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";

        private const string HoeItemId = "Hoe";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";

        // 새 게임의 가방에서 시작 물품 다음의 첫 칸.
        private const int FirstExtraSlot = 4;

        // 가방에 넣어 두는 요리의 수.
        private const int TwoDishes = 2;
        private const int OneDish = 1;
        private const int CarriedCarrotCount = 2;

        // 먹은 날이 없을 때의 값.
        private const int NoFedDay = 0;

        private const int FirstDay = 1;
        private const int SecondDay = 2;

        // 같은 날의 다른 분들.
        private const int LaterMinute = 700;
        private const int EvenLaterMinute = 800;
        private const int SecondDayLaterMinute = 610;

        // 평소의 속도 배율과 걷는 속도 (칸/초. P_CatPlayer 의 CatMover).
        private const float NormalSpeedMultiplier = 1f;
        private const float NormalWalkSpeed = 4f;
        private const float FedWalkSpeed = NormalWalkSpeed * PlayModeTestHelpers.FedSpeedMultiplier;
        private const float WalkSpeedTolerance = 0.05f;

        // 걷는 속도를 재는 프레임 수.
        private const int MeasureFrames = 10;

        // 걷던 길이 지워졌는지 볼 때 넘기는 프레임 수.
        private const int SettleFrames = 3;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        // 다 자란 Catnip 의 자란 날 수와 물을 주지 않은 표시.
        private const string CatnipCropId = "Catnip";
        private const int CatnipDays = 2;
        private const int Dry = 0;

        // 정산 본문에 없어야 하는 낱말 (요리의 정산 줄은 없다).
        private const string YumWord = "Yum";
        private const string CookedWord = "Cooked";
        private const string AteWord = "Ate";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Village: 스폰 Start, 그 위의 두 칸, 채집 자리 0, 10:00 의 Mochi 가 선 칸, 큰길의 왼쪽과 오른쪽.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _nearStart = new Vector2Int(7, 4);
        private readonly Vector2Int _farFromStart = new Vector2Int(7, 8);
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _mochiAtTen = new Vector2Int(13, 17);
        private readonly Vector2Int _roadWest = new Vector2Int(2, 10);
        private readonly Vector2Int _roadEast = new Vector2Int(30, 10);

        // Farm: 밭의 흙 칸, 물가(풀)와 물의 가장자리.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

        // 재는 길의 경유지. 테스트마다 새 인스턴스라 다른 테스트와 섞이지 않는다.
        private readonly List<Vector3> _measurePath = new List<Vector3>();

        // 20번: 받은 FedChanged 의 수와 마지막 값.
        private int _fedChangedCount;
        private bool _lastFedValue;

        [UnityTest]
        public IEnumerator TapSelf_WithDishSelected_EatsOneAndSpeedsUp()
        {
            yield return LoadWithSkewers(TwoDishes);
            AssertNotFed("전제");

            Assert.IsTrue(UseOwnCell(), "자기 칸의 탭이 받아들여지지 않았다");

            // 전부 그 호출 안에서 바뀐다.
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리가 하나 줄지 않았다");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날");
            AssertFed("먹은 뒤");
            Assert.IsTrue(Notice.IsVisible, "먹은 안내가 뜨지 않았다");
            Assert.AreEqual(EatenText, Notice.Text);
            Assert.IsFalse(Mover.IsMoving, "먹었는데 고양이가 걷는다");
            Assert.IsFalse(Cycle.IsBusy, "먹기는 흐름이 아니다");
            Assert.IsTrue(Player.enabled, "먹었는데 입력이 잠겼다");
        }

        [UnityTest]
        public IEnumerator TapSelf_SecondTimeSameDay_KeepsDishAndShowsAlreadyAte()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");
            Assert.AreEqual(EatenText, Notice.Text, "전제: 먹은 안내가 떴다");

            // 곧바로 다시 누른다 (두 번 연달아 누른 손가락). 탭은 받아들여지지만 먹지 않고, 먹은 안내를 덮지 않는다.
            Assert.IsTrue(UseOwnCell(), "둘째 탭이 받아들여지지 않았다");

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "같은 날 다시 먹어 요리가 줄었다");
            Assert.AreEqual(FirstDay, Cooking.FedDay);
            AssertFed("둘째 탭 뒤");
            Assert.IsTrue(Notice.IsVisible, "먹은 안내가 내려갔다");
            Assert.AreEqual(EatenText, Notice.Text, "먹은 안내가 떠 있는데 덮였다");

            // 안내가 내려간 뒤에 누르면 오늘 이미 먹었다고 알린다.
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 내려갔다");

            Assert.IsTrue(UseOwnCell(), "셋째 탭이 받아들여지지 않았다");

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "같은 날 다시 먹어 요리가 줄었다");
            Assert.IsTrue(Notice.IsVisible, "오늘 이미 먹었다는 안내가 뜨지 않았다");
            Assert.AreEqual(AlreadyFedText, Notice.Text);

            // 주인을 직접 불러도 먹지 않는다.
            Assert.IsFalse(Cooking.EatSelected(), "같은 날 다시 먹었다");
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId));
        }

        [UnityTest]
        public IEnumerator TapSelf_WithRawProduceSelected_DoesNotEat()
        {
            yield return LoadInVillage(PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount)));
            SelectItem(CarrotItemId);

            UseOwnCell();

            Assert.AreEqual(CarriedCarrotCount, Bag.CountOf(CarrotItemId), "수확물을 먹었다");
            AssertNotFed("수확물을 고른 탭 뒤");
            Assert.IsFalse(Cooking.CanEat(), "수확물은 먹을 수 없다");
            Assert.IsFalse(Notice.IsVisible, "먹지 않았는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator TapSelf_WithNothingOrToolSelected_DoesNotEat()
        {
            yield return LoadInVillage(PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, TwoDishes)));
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");

            UseOwnCell();

            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "고르지 않은 요리를 먹었다");
            AssertNotFed("아무것도 고르지 않은 탭 뒤");

            SelectItem(HoeItemId);
            UseOwnCell();

            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "호미를 골랐는데 요리를 먹었다");
            AssertNotFed("호미를 고른 탭 뒤");
        }

        // S5 에서 지움: 탭 걷기가 주제다 (다른 칸의 탭은 걷기). 동작 버튼에는 다른 칸이 없다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator TapOtherCell_WithDishSelected_WalksAndDoesNotEat()
        {
            yield return LoadWithSkewers(TwoDishes);

            Assert.IsTrue(TapCell(_nearStart), "다른 칸의 탭이 받아들여지지 않았다");

            // 요리를 골랐어도 자기 칸이 아니면 평소의 이동이다.
            Assert.IsTrue(Mover.IsMoving, "다른 칸을 탭했는데 길이 잡히지 않았다");
            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "다른 칸을 탭했는데 먹었다");
            AssertNotFed("다른 칸의 탭 뒤");
        }

        [UnityTest]
        public IEnumerator TapSelf_LastDish_EmptiesSlotAndKeepsSelection()
        {
            yield return LoadWithSkewers(OneDish);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 요리의 칸을 골랐다");

            Assert.IsTrue(UseOwnCell(), "자기 칸의 탭이 받아들여지지 않았다");

            Assert.AreEqual(string.Empty, Bag.GetItemId(FirstExtraSlot), "마지막 요리를 먹었는데 칸이 비지 않았다");
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot));
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "먹었다고 선택이 바뀌었다");
            AssertFed("마지막 요리를 먹은 뒤");

            // 고른 칸이 비었다. 다시 누르면 먹기의 갈래가 아니라 평소의 이동이라 안내가 바뀌지 않는다.
            UseOwnCell();

            Assert.IsFalse(Cooking.CanEat(), "빈 칸을 골랐는데 먹을 수 있다");
            Assert.AreEqual(EatenText, Notice.Text, "빈 칸을 고른 탭이 안내를 바꿨다");
            AssertFed("빈 칸을 고른 탭 뒤");
        }

        [UnityTest]
        public IEnumerator TapSelf_OnMatureCrop_HarvestsFirstThenEats()
        {
            yield return LoadGameWithFarm(
                true,
                FarmRegionId,
                _soil,
                PlayModeTestHelpers.FarmJson(
                    0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, CatnipDays, Dry)),
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneDish)));
            Assert.AreEqual(_soil, PlayerCell, "전제: 고양이가 다 자란 칸 위에 있다");
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);

            Assert.IsTrue(UseOwnCell(), "다 자란 칸의 탭이 받아들여지지 않았다");

            // 밭일이 먼저다. 수확하고 먹지 않는다.
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어오지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "수확하는 탭이 요리를 먹었다");
            AssertNotFed("수확한 탭 뒤");

            Assert.IsTrue(UseOwnCell(), "수확한 뒤의 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "밭일이 없는 칸에서 먹지 않았다");
            AssertFed("수확한 뒤의 탭 뒤");
        }

        // [8배속] 같은 칸의 주민에게 가는 걸음은 도착해야 대화가 된다.
        [UnityTest]
        public IEnumerator TapSelf_WithResidentOnSameCell_GiftsInsteadOfEating()
        {
            yield return LoadWild(
                false, VillageRegionId, _mochiAtTen, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish)));
            Time.timeScale = FastTimeScale;
            Assert.IsTrue(IsResidentVisible(MochiId), "전제: 10:00 의 Mochi 는 마을에 나와 있다");
            Assert.AreEqual(ResidentCell(MochiId), PlayerCell, "전제: 고양이가 Mochi 와 같은 칸에 있다");
            SelectItem(PlayModeTestHelpers.PuddingItemId);

            Assert.IsTrue(UseOwnCell(), "주민이 선 자기 칸의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "같은 칸의 주민에게 도착해 대사 창이 뜸");

            // 그 칸의 대상이 먼저다. 먹지 않고 대사 창이 뜨며, 요리는 주기를 누르면 선물이 된다 (M10c R1).
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "같은 칸의 주민 옆에 섬");
            AssertNotFed("대사 창이 뜬 뒤");
            yield return GiveInDialogue();
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints + PlayModeTestHelpers.LovedGiftPoints, Residents.GetPoints(MochiId), "Mochi 의 점수");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "선물한 것이 줄지 않았다");
            Assert.AreEqual(NoFedDay, Cooking.FedDay, "선물했는데 먹은 날이 적혔다");
            AssertNotFed("선물한 뒤");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapSelf_WhileFishing_PullsAndDoesNotEat()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneDish)));
            SelectRod();
            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 탭이 받아들여지지 않았다");
            Assert.IsTrue(Fishing.IsActive, "전제: 줄을 드리웠다");

            // 다른 칸을 골라도 줄은 그대로다.
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(Fishing.IsActive, "전제: 요리를 골라도 줄이 그대로다");

            Assert.IsTrue(UseOwnCell(), "낚시 중의 탭이 받아들여지지 않았다");

            // 낚시 중의 탭은 어디든 당기기다. 기다리는 중이라 조용히 거둔다.
            Assert.IsFalse(Fishing.IsActive, "낚시 중의 탭이 줄을 당기지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "낚시 중의 탭이 요리를 먹었다");
            AssertNotFed("낚시 중의 탭 뒤");
        }

        [UnityTest]
        public IEnumerator TapSelf_DuringFlow_IsRejected()
        {
            yield return LoadWithSkewers(TwoDishes);
            yield return OpenShop();

            Assert.IsFalse(UseOwnCell(), "흐름 중의 탭이 받아들여졌다");

            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "흐름 중에 먹었다");
            AssertNotFed("흐름 중의 탭 뒤");

            yield return CloseShop();
        }

        // S5 에서 지움: 탭 걷기가 주제다. 새 조작의 뜻은 ControlCarryOverTests.HoldAct_EatWhileWalking_EatsOnceAndKeepsWalking (M10d 분류표 B).
        // [8배속]
        [UnityTest]
        public IEnumerator TapSelf_WhileWalking_StopsAndEats()
        {
            yield return LoadWild(false, VillageRegionId, _villageStart, SeededDay, SeededMinute, SkewerBag(TwoDishes));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);

            Assert.IsTrue(TapCell(_farFromStart), "먼 칸의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell != _villageStart, "고양이가 시작 칸을 떠남");

            Assert.IsTrue(TapSelf(), "걷는 중의 자기 칸의 탭이 받아들여지지 않았다");

            // 받아들인 탭이므로 걷던 길이 지워지고 그 자리에서 먹는다. 칸 사이에 서지 않고 향하던 칸까지만 가서 선다 (M10c S1).
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "걷는 중에 먹지 않았다");
            AssertFed("걷는 중의 탭 뒤");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "향하던 칸에서 선다");

            for (int i = 0; i < SettleFrames; i++)
            {
                yield return null;
            }

            Assert.IsFalse(Mover.IsMoving, "걷던 길이 되살아났다");
            Assert.AreNotEqual(_farFromStart, PlayerCell, "걷던 길이 지워지지 않아 끝까지 갔다");
        }

        // [timeScale 1] 같은 프레임들의 이동 거리와 deltaTime 의 합의 비로 잰다. 잴 때마다 출발 칸에 다시 세운다.
        [UnityTest]
        public IEnumerator Walk_BeforeAndAfterEating_CoversSpeedTimesMultiplier()
        {
            yield return LoadWild(false, VillageRegionId, _roadWest, SeededDay, SeededMinute, SkewerBag(TwoDishes));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            float speed = 0f;

            yield return MeasureSpeed(value => speed = value);

            Assert.AreEqual(NormalWalkSpeed, speed, WalkSpeedTolerance, "먹기 전의 걷는 속도 (칸/초)");

            StandAt(_roadWest);
            Assert.IsTrue(UseOwnCell(), "자기 칸의 탭이 받아들여지지 않았다");
            AssertFed("먹은 뒤");

            yield return MeasureSpeed(value => speed = value);

            Assert.AreEqual(FedWalkSpeed, speed, WalkSpeedTolerance, "먹은 뒤의 걷는 속도 (칸/초)");

            StandAt(_roadWest);
        }

        [UnityTest]
        public IEnumerator Sleep_AfterEating_NextDayIsNotFedAndKeepsFedDay()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");
            Region region = World.CurrentRegion;

            // 평소의 잠: 확인 창을 거친다. 강제 취침과 다른 길이다.
            yield return SleepInBedToSummary();

            // 요리의 정산 줄은 없다.
            string body = SummaryPanel.BodyText;
            StringAssert.DoesNotContain(YumWord, body, "정산 본문에 먹기의 줄이 있다");
            StringAssert.DoesNotContain(CookedWord, body, "정산 본문에 조리의 줄이 있다");
            StringAssert.DoesNotContain(AteWord, body, "정산 본문에 먹기의 줄이 있다");

            yield return DismissSummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertNotFed("잔 뒤");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날을 지웠다");
            Assert.AreSame(region, World.CurrentRegion, "평소의 잠이 지역을 옮겼다");
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id);
        }

        [UnityTest]
        public IEnumerator ForcedSleep_AfterEating_NextDayIsNotFed()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");

            // 강제 취침: 확인 창 없이 하루의 끝으로 간다.
            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertNotFed("강제 취침 뒤");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날을 지웠다");
        }

        [UnityTest]
        public IEnumerator Away_AfterEating_ComesBackNotFed()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");

            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            yield return DismissSummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "자리를 비운 날이 넘어가지 않았다");
            AssertNotFed("자리를 비운 뒤");
        }

        [UnityTest]
        public IEnumerator SetTimeAndSkipAhead_FollowTheDate()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");

            Cycle.SetTime(SecondDay, SeededMinute);
            AssertNotFed("다음 날로 옮긴 뒤");

            // 먹은 상태는 날짜에서 나온다. 먹은 날로 돌아오면 다시 켜진다.
            Cycle.SetTime(FirstDay, LaterMinute);
            AssertFed("먹은 날로 돌아온 뒤");

            Assert.IsTrue(Cycle.SkipAhead(1, false), "한가한데 날을 넘기지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "날을 넘긴 뒤 정산 패널이 열림");
            yield return DismissSummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertNotFed("날을 넘긴 뒤");
        }

        [UnityTest]
        public IEnumerator TapSelf_NextDay_EatsAgain()
        {
            yield return LoadWithSkewers(TwoDishes);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 하나가 줄었다");

            Cycle.SetTime(SecondDay, SeededMinute);
            Assert.IsTrue(UseOwnCell(), "다음 날의 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "다음 날에 다시 먹지 않았다");
            Assert.AreEqual(SecondDay, Cooking.FedDay, "먹은 날");
            AssertFed("다음 날에 먹은 뒤");
            Assert.IsTrue(Notice.IsVisible, "먹은 안내가 뜨지 않았다");
            Assert.AreEqual(EatenText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Eat_DoesNotChangeResidentSpeed()
        {
            yield return LoadWithSkewers(TwoDishes);

            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");
            AssertFed("먹은 뒤");

            // 주민도 같은 CatMover 를 쓴다. 배율은 고양이의 것만 바뀐다.
            string[] residentIds = { MochiId, NabiId, KkamiId };
            for (int i = 0; i < residentIds.Length; i++)
            {
                CatMover residentMover = ResidentOf(residentIds[i]).GetComponent<CatMover>();
                Assert.IsTrue(residentMover != null, "주민에 CatMover 가 없다: " + residentIds[i]);
                Assert.AreEqual(
                    NormalSpeedMultiplier, residentMover.SpeedMultiplier, "주민의 속도 배율이 바뀌었다: " + residentIds[i]);
            }
        }

        [UnityTest]
        public IEnumerator EatSelected_BeforeAnyDish_ReturnsFalse()
        {
            yield return LoadInVillage(null);
            SelectItem(HoeItemId);

            Assert.IsFalse(Cooking.EatSelected(), "요리가 없는데 먹었다");

            Assert.IsFalse(Cooking.CanEat(), "호미는 먹을 수 없다");
            Assert.AreEqual(NoFedDay, Cooking.FedDay, "먹지 않았는데 먹은 날이 적혔다");
            Assert.IsFalse(Notice.IsVisible, "먹지 않았는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator ClockChanged_SameDay_DoesNotRepublishFed()
        {
            yield return LoadWithSkewers(TwoDishes);

            EventBus bus = Services.Get<EventBus>();
            _fedChangedCount = 0;
            _lastFedValue = true;
            bus.Subscribe<FedChanged>(OnFedChanged);
            try
            {
                // 날짜가 같으면 분이 바뀌어도 다시 내지 않는다.
                Cycle.SetTime(FirstDay, LaterMinute);
                Cycle.SetTime(FirstDay, EvenLaterMinute);
                Assert.AreEqual(0, _fedChangedCount, "날짜가 같은데 먹은 상태를 다시 냈다");

                Cycle.SetTime(SecondDay, SeededMinute);
                Assert.AreEqual(1, _fedChangedCount, "날짜가 바뀌었는데 먹은 상태를 한 번 내지 않았다");
                Assert.IsFalse(_lastFedValue, "먹지 않았는데 먹은 상태로 냈다");

                Cycle.SetTime(SecondDay, SecondDayLaterMinute);
                Assert.AreEqual(1, _fedChangedCount, "날짜가 같은데 먹은 상태를 다시 냈다");
            }
            finally
            {
                bus.Unsubscribe<FedChanged>(OnFedChanged);
            }
        }

        [UnityTest]
        public IEnumerator TapSelf_OnForageSpotWithDishSelected_PicksFirstThenEats()
        {
            yield return LoadWild(true, VillageRegionId, _spotZero, SeededDay, SeededMinute, SkewerBag(OneDish));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.AreEqual(_spotZero, PlayerCell, "전제: 고양이가 채집 자리 0 위에 있다");
            Assert.IsTrue(Forage.CanPickAt(PlayerCell), "전제: 선 칸에 주울 것이 있다");

            Assert.IsTrue(UseOwnCell(), "채집 자리의 탭이 받아들여지지 않았다");

            // 줍기가 먼저다. 줍고 먹지 않는다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "주운 것이 가방에 들어오지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "줍는 탭이 요리를 먹었다");
            AssertNotFed("주운 탭 뒤");
            Assert.AreEqual(NoFedDay, Cooking.FedDay, "주웠는데 먹은 날이 적혔다");
            Assert.IsFalse(Forage.CanPickAt(PlayerCell), "주웠는데 그 칸에 주울 것이 남았다");

            Assert.IsTrue(UseOwnCell(), "주운 뒤의 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "주울 것이 없는 칸에서 먹지 않았다");
            AssertFed("주운 뒤의 탭 뒤");
        }

        // [정지] 마을의 스폰에서 FishSkewer 를 count 개 들고 그 칸을 골랐다.
        private IEnumerator LoadWithSkewers(int count)
        {
            yield return LoadInVillage(SkewerBag(count));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
        }

        // [정지] 마을의 스폰, 날 1 10:00.
        private IEnumerator LoadInVillage(string inventoryJson)
        {
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, inventoryJson);
            Assert.AreEqual(_villageStart, PlayerCell, "전제: 고양이가 마을의 스폰에 있다");
        }

        // 시작 물품 뒤의 첫 칸에 FishSkewer 를 count 개 넣은 가방.
        private static string SkewerBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, count));
        }

        // 큰길의 왼쪽에 다시 세우고 오른쪽 끝으로 걷게 한 뒤, 같은 프레임들의 이동 거리와 deltaTime 의 합의 비(칸/초)를 알린다.
        // 경유지는 목적지 하나다. 큰길의 한 줄이라 가로로만 걷는다. 다시 세우지 않으면 재는 구간에 뒤로 걷는 프레임이 섞인다.
        private IEnumerator MeasureSpeed(Action<float> report)
        {
            StandAt(_roadWest);
            _measurePath.Clear();
            _measurePath.Add(World.CurrentRegion.CellToWorld(_roadEast));
            Mover.SetPath(_measurePath);
            yield return null;

            float startX = Mover.transform.position.x;
            float seconds = 0f;
            for (int i = 0; i < MeasureFrames; i++)
            {
                yield return null;
                seconds += Time.deltaTime;
            }

            Assert.IsTrue(Mover.IsMoving, "재는 동안 길의 끝에 닿았다 (프레임이 너무 길다)");
            report((Mover.transform.position.x - startX) / seconds);
            Mover.Stop();
        }

        // 먹은 상태: 주인, 고양이의 속도 배율, 시계 줄의 표시가 전부 켜져 있다.
        private void AssertFed(string when)
        {
            Assert.IsTrue(Cooking.IsFed, when + ": 먹은 상태가 아니다");
            Assert.AreEqual(
                PlayModeTestHelpers.FedSpeedMultiplier, Mover.SpeedMultiplier, when + ": 고양이의 속도 배율");
            Assert.IsTrue(FedDisplay.IsShown, when + ": 먹은 표시가 꺼져 있다");
        }

        // 먹지 않은 상태: 셋의 반대.
        private void AssertNotFed(string when)
        {
            Assert.IsFalse(Cooking.IsFed, when + ": 먹은 상태다");
            Assert.AreEqual(NormalSpeedMultiplier, Mover.SpeedMultiplier, when + ": 고양이의 속도 배율");
            Assert.IsFalse(FedDisplay.IsShown, when + ": 먹은 표시가 켜져 있다");
        }

        private void OnFedChanged(FedChanged message)
        {
            _fedChangedCount++;
            _lastFedValue = message.IsFed;
        }
    }
}
