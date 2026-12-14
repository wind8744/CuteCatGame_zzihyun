using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집의 책장과 도감 창의 흐름을 Game 씬에서 확인한다: 책장을 탭하면 그 옆까지 걸어가 창이 뜨고, 떠 있는 동안 시계와 입력이 잠기고, 닫으면 풀린다.
    /// 책장의 앞 칸은 가구를 놓을 수 있는 칸이다. 그 칸이 막히면 대각의 비워 두는 칸에서 닿는다.
    /// 창은 보기만 한다: 열고 탭을 넘기고 닫아도 가방, 재화, 저장이 그대로다.
    /// 걸어가서 일어나는 일만 시간을 흘리고 조건으로 기다린다. 나머지는 [정지] 에서 버스의 요청으로 창을 연다.
    /// </summary>
    public sealed class AlmanacBookshelfTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";

        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // 집의 열린 바닥(고양이의 시작 칸), 책장(막힌 칸), 그 앞 칸, 앞이 막혔을 때 서는 대각의 칸, 잠금을 볼 때 탭하는 바닥.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _bookshelf = new Vector2Int(3, 6);
        private readonly Vector2Int _front = new Vector2Int(3, 5);
        private readonly Vector2Int _diagonal = new Vector2Int(4, 5);
        private readonly Vector2Int _otherFloor = new Vector2Int(4, 4);

        // 앞 칸이 막혔을 때: 책장의 다른 대각선 칸(작업대 아래), 앞 칸의 아래, 작업대, 게시판.
        private readonly Vector2Int _otherDiagonal = new Vector2Int(2, 5);
        private readonly Vector2Int _belowFront = new Vector2Int(3, 4);
        private readonly Vector2Int _craftTable = new Vector2Int(2, 6);
        private readonly Vector2Int _workBoard = new Vector2Int(4, 6);

        // [흐름]
        [UnityTest]
        public IEnumerator Bookshelf_Tap_WalksAndOpensAlmanac()
        {
            yield return LoadHome(false, _homeFloor, null);
            Time.timeScale = FastTimeScale;

            Assert.IsTrue(UseCell(_bookshelf), "책장 옆까지 가는 길을 찾지 못했다");
            Assert.IsTrue(AlmanacWindow.IsOpen, "탭한 프레임에 창이 뜨지 않았다 (M10c S2)");
            yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "책장 옆까지 걸어가 도감 창이 뜸");

            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_front, PlayerCell, "책장 바로 아래의 칸에 서야 한다");
            Assert.IsTrue(Cycle.IsBusy, "도감 창이 떴는데 흐름이 잠기지 않았다");
            yield return CloseAlmanac();
        }

        // [흐름]
        [UnityTest]
        public IEnumerator Bookshelf_TapWithFrontBlocked_OpensFromDiagonal()
        {
            yield return LoadHome(
                false,
                _homeFloor,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _front.x, _front.y)));
            AssertPiece(_front, PlayModeTestHelpers.ChairItemId);
            Interactable bookshelf = TargetAt(_bookshelf);

            // M10d S4b (G5): 앞 칸이 막힌 책장은 대각선에서만 닿는다. 대각선 두 칸에서 책장 쪽(가구 쪽)을 보면 앞 칸의 가구 거두기와
            // 바로 위의 게시판·작업대(더 가깝다)보다 책장이 먼저다. 위를 보면 바로 위의 것, 등지면 가까운 이웃이다.
            AssertOffer(_diagonal, Vector2Int.left, ActionKind.Open, _bookshelf, bookshelf);
            AssertOffer(_otherDiagonal, Vector2Int.right, ActionKind.Open, _bookshelf, bookshelf);
            AssertOffer(_diagonal, Vector2Int.up, ActionKind.Open, _workBoard, TargetAt(_workBoard));
            AssertOffer(_otherDiagonal, Vector2Int.up, ActionKind.Open, _craftTable, TargetAt(_craftTable));
            AssertOffer(_diagonal, Vector2Int.right, ActionKind.Open, _workBoard, TargetAt(_workBoard));

            // 가구는 막지 않은 옆(아래)에서 보면 거둔다.
            AssertOffer(_belowFront, Vector2Int.up, ActionKind.Take, _front, null);

            StandFacing(_diagonal, Vector2Int.left);
            Assert.IsTrue(Act(), "앞 칸이 막힌 책장을 대각선에서 본 동작 버튼이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "대각선에서 도감 창이 뜸");
            Assert.AreEqual(_diagonal, PlayerCell, "동작 버튼인데 고양이가 걸었다");
            AssertPiece(_front, PlayModeTestHelpers.ChairItemId);
            yield return CloseAlmanac();
        }

        // [흐름]
        [UnityTest]
        public IEnumerator Bookshelf_TapInLargeHome_Opens()
        {
            yield return LoadHome(
                false, _homeFloor, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "전제: 넓힌 집이다");
            Time.timeScale = FastTimeScale;

            Assert.IsTrue(UseCell(_bookshelf), "넓힌 집의 책장 옆까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "넓힌 집의 책장 옆까지 걸어가 도감 창이 뜸");

            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_front, PlayerCell, "책장 바로 아래의 칸에 서야 한다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Bookshelf_Request_LocksInputAndStopsClock()
        {
            yield return LoadHome(true, _homeFloor, null);
            Assert.IsFalse(AlmanacWindow.IsOpen, "전제: 도감 창이 닫혀 있다");

            RequestBookshelf();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(AlmanacWindow.IsOpen, "요청했는데 도감 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "도감 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "도감 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(SeededDay, SeededMinute);
            Assert.IsFalse(UseCell(_otherFloor), "입력이 잠겨 있는데 탭이 받아들여졌다");

            yield return CloseAlmanac();

            // 닫힌 뒤에는 같은 걸음이 시계를 민다. 위의 단언이 "원래 흐르지 않아서"가 아님을 본다.
            Cycle.Advance(LongAdvanceSeconds);
            Assert.Greater(Cycle.MinuteOfDay, SeededMinute, "창이 닫혔는데 시계가 흐르지 않는다");
        }

        [UnityTest]
        public IEnumerator Bookshelf_Close_ReleasesInput()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            Assert.IsFalse(Player.enabled, "전제: 창이 떠 있는 동안 입력이 잠긴다");

            yield return CloseAlmanac();

            Assert.IsFalse(AlmanacWindow.IsOpen, "닫았는데 도감 창이 열려 있다");
            Assert.IsFalse(Cycle.IsBusy, "창이 닫혔는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");

            // M10d S4b (L): 잠금이 풀렸으면 스틱으로 걷는다 ([정지] 를 풀고 실제로 걷는다).
            Time.timeScale = 1f;
            yield return WalkToCell(_otherFloor);
            Assert.AreEqual(_otherFloor, PlayerCell, "창이 닫혔는데 스틱으로 걷지 못했다");
        }

        [UnityTest]
        public IEnumerator Bookshelf_RequestWhileOtherWindowOpen_IsIgnored()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenCraft();

            RequestBookshelf();

            Assert.IsFalse(AlmanacWindow.IsOpen, "다른 창이 떠 있는데 도감 창이 떴다");
            Assert.IsTrue(FurnitureWindow.IsOpen, "도감의 요청이 떠 있던 가구 창을 닫았다");

            // 무시된 요청은 쌓이지 않는다. 앞의 창이 닫힌 뒤에 뒤늦게 뜨지 않는다.
            yield return CloseFurniture();
            yield return null;
            Assert.IsFalse(AlmanacWindow.IsOpen, "무시된 요청이 가구 창이 닫힌 뒤에 떴다");
            Assert.IsFalse(Cycle.IsBusy, "무시된 요청이 흐름을 잠갔다");
        }

        [UnityTest]
        public IEnumerator CraftTable_RequestWhileAlmanacOpen_IsIgnored()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();

            RequestCraftTable();

            Assert.IsFalse(FurnitureWindow.IsOpen, "도감 창이 떠 있는데 가구 창이 떴다");
            Assert.IsTrue(AlmanacWindow.IsOpen, "작업대의 요청이 떠 있던 도감 창을 닫았다");

            yield return CloseAlmanac();
            yield return null;
            Assert.IsFalse(FurnitureWindow.IsOpen, "무시된 요청이 도감 창이 닫힌 뒤에 떴다");
        }

        [UnityTest]
        public IEnumerator Bookshelf_ReopenAfterClose_Works()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            yield return CloseAlmanac();

            yield return OpenAlmanac();

            // 앞번의 Close 가 남아 있으면 다시 연 창이 다음 프레임에 닫힌다.
            yield return null;
            Assert.IsTrue(AlmanacWindow.IsOpen, "다시 연 도감 창이 저절로 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "다시 연 창이 흐름을 잠그지 않았다");

            yield return CloseAlmanac();
            Assert.IsFalse(Cycle.IsBusy, "둘째로 닫았는데 흐름이 잠긴 채다");
        }

        // [흐름]
        [UnityTest]
        public IEnumerator Bookshelf_FrontCell_StillTakesFurniture()
        {
            yield return LoadHome(
                false,
                _homeFloor,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, 1)));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);

            // 책장의 앞 칸은 비워 두는 칸이 아니다. 가구가 놓인다.
            Assert.IsTrue(UseCell(_front), "책장의 앞 칸에 가구를 놓는 동작 버튼이 거절됐다");
            AssertPiece(_front, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 의자가 가방에 남았다");

            // 앞이 막혀도 책장은 대각에서 닿는다 (M10d S4b G5: 대각선에서만 닿는 대상은 바라보는 쪽이면 앞 칸처럼 친다).
            Assert.IsTrue(UseCell(_bookshelf), "앞 칸에 가구를 놓은 뒤 책장을 본 동작 버튼이 거절됐다");
            Assert.AreNotEqual(_front, PlayerCell, "가구의 칸 위에 섰다");
            yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "앞 칸이 막힌 책장 옆에서 도감 창이 뜸");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Bookshelf_OpenDoesNotChangeBagCoinsOrSave()
        {
            yield return LoadHome(
                true, _homeFloor, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)));
            Saver.SaveNow();
            string savedBefore = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
            Assert.IsNotNull(savedBefore, "전제: 도감의 섹션이 저장됐다");
            StringAssert.Contains(CarrotItemId, savedBefore, "전제: 가방의 Carrot 이 기록돼 저장됐다");
            string[] bag = SnapshotBag();
            int coins = Economy.Coins;

            yield return OpenAlmanac();
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);
                Assert.AreEqual(tab, AlmanacWindow.SelectedTab, "전제: 탭이 넘어갔다");
            }

            yield return CloseAlmanac();

            // 창은 보기만 한다.
            AssertBagUnchanged(bag, "도감 창을 보기만 했는데 가방이 바뀌었다");
            Assert.AreEqual(coins, Economy.Coins, "도감 창을 보기만 했는데 재화가 바뀌었다");
            Saver.SaveNow();
            Assert.AreEqual(
                savedBefore,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "도감 창을 보기만 했는데 저장이 바뀌었다");
        }

        // 그 칸에 서서 그쪽을 보면 동작 버튼의 제안이 그 종류·칸(·대상)이다.
        private void AssertOffer(Vector2Int stand, Vector2Int facing, ActionKind kind, Vector2Int cell, Interactable target)
        {
            StandFacing(stand, facing);
            ActionOffer offer = Player.PickOffer();
            string where = stand + " 에서 " + facing + " 을 봄";
            Assert.AreEqual(kind, offer.Kind, where + ": 종류");
            Assert.AreEqual(cell, offer.Cell, where + ": 칸");
            if (target != null)
            {
                Assert.AreSame(target, offer.Target, where + ": 대상");
            }
        }

        private Interactable TargetAt(Vector2Int cell)
        {
            Assert.IsTrue(World.CurrentRegion.TryGetInteractableAt(cell, out Interactable target), "전제: 그 칸에 대상이 있다: " + cell);
            return target;
        }
    }
}
