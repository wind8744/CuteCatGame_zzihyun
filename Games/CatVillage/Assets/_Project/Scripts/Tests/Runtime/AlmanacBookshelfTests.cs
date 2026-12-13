using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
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

        // [흐름]
        [UnityTest]
        public IEnumerator Bookshelf_Tap_WalksAndOpensAlmanac()
        {
            yield return LoadHome(false, _homeFloor, null);
            Time.timeScale = FastTimeScale;

            Assert.IsTrue(TapCell(_bookshelf), "책장 옆까지 가는 길을 찾지 못했다");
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
            Time.timeScale = FastTimeScale;

            Assert.IsTrue(TapCell(_bookshelf), "앞 칸이 막힌 책장 옆까지 가는 길을 찾지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "대각의 칸까지 걸어가 도감 창이 뜸");

            // 책장에서 같은 거리인 두 대각 칸 가운데 출발에서 가까운 쪽에 선다.
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_diagonal, PlayerCell, "앞 칸이 막혔으면 대각의 비워 두는 칸에 서야 한다");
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

            Assert.IsTrue(TapCell(_bookshelf), "넓힌 집의 책장 옆까지 가는 길을 찾지 못했다");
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
            Assert.IsFalse(TapCell(_otherFloor), "입력이 잠겨 있는데 탭이 받아들여졌다");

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
            Assert.IsTrue(TapCell(_otherFloor), "창이 닫혔는데 탭이 받아들여지지 않는다");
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
            Assert.IsTrue(TapCell(_front), "책장의 앞 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "책장의 앞 칸까지 걸어가 의자를 놓음");
            AssertPiece(_front, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 의자가 가방에 남았다");

            // 앞이 막혀도 책장은 대각에서 닿는다.
            Assert.IsTrue(TapCell(_bookshelf), "앞 칸에 가구를 놓은 뒤 책장의 탭이 거절됐다");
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
    }
}
