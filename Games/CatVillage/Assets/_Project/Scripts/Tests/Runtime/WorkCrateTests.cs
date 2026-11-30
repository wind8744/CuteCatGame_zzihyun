using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 받는 상자와 일꾼 창의 Take 를 Game 씬에서 확인한다: 창의 머리줄에 상자의 수가 보이고, Take 가 가방에 들어가는 만큼만 항목의 순서대로 옮긴다.
    /// 가방에 들어간 수만큼만 상자에서 빠진다 (아이템이 생기지도 사라지지도 않는다). 하나도 못 옮기면 가방이 가득 찼다는 안내가 뜬다.
    /// 상자의 것은 가방을 거쳐 요리의 재료가 된다. 창은 열 때마다 지금의 상자로 채워진다.
    /// 전부 [정지] 다. 받는 상자를 심은 저장으로 집의 게시판 앞에서 시작한다.
    /// </summary>
    public sealed class WorkCrateTests : SceneTestBase
    {
        // 받는 상자에 심는 수.
        private const int FiveMinnows = 5;
        private const int FourMinnows = 4;
        private const int ThreeMinnows = 3;
        private const int TwoEggs = 2;

        // 창의 머리줄에 적히는 상자의 글자.
        private const string EmptyBoxText = "Box 0/60";
        private const string TwoInBoxText = "Box 2/60";
        private const string FiveInBoxText = "Box 5/60";
        private const string SixInBoxText = "Box 6/60";
        private const string ThirteenInBoxText = "Box 13/60";

        // 옮긴 수 (안내의 뒷부분).
        private const string SixTakenText = "6";
        private const string FourTakenText = "4";
        private const string TwoTakenText = "2";

        // 가방의 Minnow 묶음: 최대 99 에서 둘이 모자란 수. 상자의 넷 가운데 둘만 들어간다.
        private const int MinnowStackWithRoomForTwo = 97;
        private const int MinnowMaxStack = 99;
        private const int MinnowsLeftInCrate = 2;

        // 가방의 Egg 묶음: 최대 99 에서 아홉이 모자란 수. 상자의 둘이 다 들어간다.
        private const int EggStackWithRoom = 90;
        private const int EggStackAfterTake = 92;

        // 칸 0 만 비운 가방에서 그 칸.
        private const int FreeSlot = 0;

        // FishSkewer 는 레시피 0 이고 Minnow 셋으로 하나를 만든다.
        private const int FishSkewerRecipe = 0;

        // 심는 날과 재화 (채집 일꾼의 일당 40 을 낼 수 있다).
        private const int ThirdDay = 3;
        private const int SeededCoins = 200;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        [UnityTest]
        public IEnumerator Window_NoAssignmentAndFiveInCrate_ShowsBoxCountAndTake()
        {
            // 배정이 없어도 상자는 보인다 (상자를 쓰는 일이 목록에 있으면 된다).
            yield return LoadCrate(null, PlayModeTestHelpers.WorkJson(null, Minnows(FiveMinnows)));
            yield return OpenWorkBoard();

            Assert.IsTrue(WorkWindow.IsCrateShown, "받는 상자가 보이지 않는다");
            Assert.AreEqual(FiveInBoxText, WorkWindow.CrateText);
            Assert.IsTrue(WorkWindow.IsTakeEnabled, "든 것이 있는데 Take 가 꺼져 있다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Window_EmptyCrate_ShowsZeroAndDisablesTake()
        {
            yield return LoadCrate(null, KkamiGather());
            yield return OpenWorkBoard();
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");
            string[] bag = SnapshotBag();

            Assert.AreEqual(EmptyBoxText, WorkWindow.CrateText);
            Assert.IsFalse(WorkWindow.IsTakeEnabled, "빈 상자인데 Take 가 켜져 있다");

            // 꺼진 버튼의 요청이 와도 빈 상자면 아무 일도 없다.
            RequestTake();

            Assert.IsFalse(Notice.IsVisible, "옮긴 것이 없는데 안내가 떴다");
            AssertBagUnchanged(bag, "빈 상자의 Take 가 가방을 바꿨다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_EverythingFits_MovesAllAndShowsGotCount()
        {
            yield return LoadCrate(null, KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
            yield return OpenWorkBoard();
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 가방에 Minnow 가 없다");

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            Assert.AreEqual(FourMinnows, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "가방의 Minnow");
            Assert.AreEqual(TwoEggs, Bag.CountOf(PlayModeTestHelpers.EggItemId), "가방의 Egg");
            Assert.AreEqual(0, Work.CrateCount, "전부 옮겼는데 상자에 남았다");
            Assert.AreEqual(EmptyBoxText, WorkWindow.CrateText);
            Assert.IsFalse(WorkWindow.IsTakeEnabled, "빈 상자인데 Take 가 켜져 있다");
            Assert.IsTrue(Notice.IsVisible, "옮겼는데 안내가 없다");
            Assert.AreEqual(GotPrefix + SixTakenText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_BagFull_MovesNothingAndShowsBagFull()
        {
            yield return LoadCrate(
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection), KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
            yield return OpenWorkBoard();
            string[] bag = SnapshotBag();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            // 가방이 차도 잃지 않는다. 상자에 그대로 남는다.
            AssertBagUnchanged(bag, "가득 찬 가방이 바뀌었다");
            Assert.AreEqual(FourMinnows, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "상자의 Minnow");
            Assert.AreEqual(TwoEggs, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "상자의 Egg");
            Assert.AreEqual(SixInBoxText, WorkWindow.CrateText);
            Assert.IsTrue(Notice.IsVisible, "하나도 못 옮겼는데 안내가 없다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_OneFreeSlot_MovesFirstEntryAndKeepsTheRest()
        {
            yield return LoadOneFreeSlot();
            yield return OpenWorkBoard();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            // 항목의 순서대로다. 앞의 항목이 빈 칸을 차지하고 뒤의 항목은 상자에 남는다.
            Assert.AreEqual(PlayModeTestHelpers.MinnowItemId, Bag.GetItemId(FreeSlot), "빈 칸에 들어온 것");
            Assert.AreEqual(FourMinnows, Bag.GetCount(FreeSlot), "빈 칸에 들어온 수");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "자리가 없는데 Egg 가 들어왔다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "옮긴 Minnow 가 상자에 남았다");
            Assert.AreEqual(TwoEggs, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "못 옮긴 Egg 가 상자에서 사라졌다");
            Assert.AreEqual(TwoInBoxText, WorkWindow.CrateText);
            Assert.AreEqual(GotPrefix + FourTakenText, Notice.Text);
            Assert.IsTrue(WorkWindow.IsTakeEnabled, "남은 것이 있는데 Take 가 꺼져 있다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_StackWithRoomForTwo_MovesPartOfEntry()
        {
            // 빈 칸이 없고 칸 0 의 Minnow 묶음에 둘만 더 들어간다.
            yield return LoadCrate(
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection,
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowStackWithRoomForTwo)),
                KkamiGather(Minnows(FourMinnows)));
            yield return OpenWorkBoard();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            // 항목의 일부만 들어가도 들어가는 만큼 옮긴다. 가방에 들어간 수만큼만 상자에서 빠진다.
            Assert.AreEqual(MinnowMaxStack, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "가방의 Minnow");
            Assert.AreEqual(MinnowsLeftInCrate, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "상자의 Minnow");
            Assert.AreEqual(MinnowsLeftInCrate, Work.CrateCount, "상자의 합");
            Assert.AreEqual(GotPrefix + TwoTakenText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_RoomOnlyForSecondEntry_SkipsFirstAndMovesSecond()
        {
            // 빈 칸이 없고 Minnow 묶음도 없다. 칸 0 의 Egg 묶음에만 자리가 있다.
            yield return LoadCrate(
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection,
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, EggStackWithRoom)),
                KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
            yield return OpenWorkBoard();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            // 안 들어가는 항목에서 멈추지 않는다. 건너뛰고 뒤의 항목을 옮긴다.
            Assert.AreEqual(EggStackAfterTake, Bag.CountOf(PlayModeTestHelpers.EggItemId), "가방의 Egg");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "자리가 없는데 Minnow 가 들어왔다");
            Assert.AreEqual(FourMinnows, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "못 옮긴 Minnow 가 상자에서 사라졌다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "옮긴 Egg 가 상자에 남았다");
            Assert.AreEqual(FourMinnows, Work.CrateCount, "상자의 합");
            Assert.AreEqual(GotPrefix + TwoTakenText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_FirstEntryFitsPartly_MovesPartAndThenTheNextEntry()
        {
            // 빈 칸이 없다. 칸 0 의 Minnow 묶음에 둘만, 칸 1 의 Egg 묶음에 아홉이 더 들어간다.
            yield return LoadCrate(
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection,
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowStackWithRoomForTwo),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, EggStackWithRoom)),
                KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
            yield return OpenWorkBoard();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            // 일부만 들어간 항목은 남기고 뒤의 항목으로 간다.
            Assert.AreEqual(MinnowMaxStack, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "가방의 Minnow");
            Assert.AreEqual(EggStackAfterTake, Bag.CountOf(PlayModeTestHelpers.EggItemId), "가방의 Egg");
            Assert.AreEqual(MinnowsLeftInCrate, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "상자의 Minnow");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "옮긴 Egg 가 상자에 남았다");
            Assert.AreEqual(TwoInBoxText, WorkWindow.CrateText);
            Assert.AreEqual(GotPrefix + FourTakenText, Notice.Text);

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_Twice_SecondMovesNothingMore()
        {
            // 전부 옮긴 뒤의 둘째 Take: 빈 상자라 아무 일도 없다.
            yield return LoadCrate(null, KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
            yield return OpenWorkBoard();
            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);
            Assert.AreEqual(0, Work.CrateCount, "전제: 전부 옮겼다");
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 내려갔다");
            string[] bag = SnapshotBag();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            AssertBagUnchanged(bag, "빈 상자의 둘째 Take 가 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "빈 상자의 둘째 Take 에 안내가 떴다");
            yield return CloseWorkBoard();

            // 일부만 옮긴 뒤의 둘째 Take: 남은 것이 들어갈 자리가 없다.
            yield return LoadOneFreeSlot();
            yield return OpenWorkBoard();
            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);
            Assert.AreEqual(TwoEggs, Work.CrateCount, "전제: Egg 가 상자에 남았다");
            bag = SnapshotBag();

            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);

            AssertBagUnchanged(bag, "자리가 없는 둘째 Take 가 가방을 바꿨다");
            Assert.AreEqual(TwoEggs, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "못 옮긴 Egg 가 상자에서 사라졌다");
            Assert.AreEqual(TwoEggs, Work.CrateCount, "상자의 합");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Take_Minnows_CanBeCookedIntoASkewer()
        {
            yield return LoadCrate(null, KkamiGather(Minnows(ThreeMinnows)));
            yield return OpenWorkBoard();
            PlayModeTestHelpers.Click(WorkWindow, TakeButtonName);
            yield return CloseWorkBoard();
            Assert.AreEqual(ThreeMinnows, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 상자의 Minnow 가 가방에 들어왔다");

            // 상자의 것은 가방을 거치면 여느 아이템이다. 재료가 된다.
            Assert.IsTrue(Cooking.Cook(FishSkewerRecipe), "상자에서 꺼낸 Minnow 로 요리하지 못했다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "가방의 FishSkewer");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "재료가 남았다");
        }

        [UnityTest]
        public IEnumerator Window_ReopenedAfterANight_ShowsTheNewBoxCount()
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(SeededCoins),
                null,
                KkamiGather(Minnows(FiveMinnows)));
            yield return OpenWorkBoard();
            Assert.AreEqual(FiveInBoxText, WorkWindow.CrateText);
            yield return CloseWorkBoard();

            yield return Sleep();

            // 창은 열 때마다 채운다. 닫힌 사이에 든 날 4 의 여덟이 보인다.
            yield return OpenWorkBoard();
            Assert.AreEqual(ThirteenInBoxText, WorkWindow.CrateText);
            yield return CloseWorkBoard();
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. 재화 100, 주민 셋 다 문턱의 호감도. inventoryJson 이 null 이면 시작 가방이다.
        private IEnumerator LoadCrate(string inventoryJson, string workJson)
        {
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, inventoryJson, null, null, workJson);
        }

        // 칸 0 만 빈 가방 (나머지는 낚싯대) 과, 받는 상자의 Minnow 넷과 Egg 둘 (이 순서).
        private IEnumerator LoadOneFreeSlot()
        {
            yield return LoadCrate(
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(string.Empty, 0)),
                KkamiGather(Minnows(FourMinnows), Eggs(TwoEggs)));
        }

        // Kkami 가 낚시와 채집을 맡은 "work" 섹션. 받는 상자의 항목은 준 순서대로 든다.
        private static string KkamiGather(params string[] crateEntryJsons)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0) },
                crateEntryJsons);
        }

        // 받는 상자의 항목.
        private static string Minnows(int count)
        {
            return PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, count);
        }

        private static string Eggs(int count)
        {
            return PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, count);
        }
    }
}
