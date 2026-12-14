using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 입력 잠금 (M10d 끝났다는 기준 5): 스틱을 민 채로 흐름 14종 가운데 하나가 시작되면 고양이가 서고, 흐름 동안 스틱 값이 걷기에 닿지 않는다.
    /// 흐름이 끝나도 민 채인 스틱으로는 걷지 않고, 한 번 놓았다 다시 밀어야 걷는다.
    /// 흐름은 실제 길(버스의 요청, DayCycle.SkipAhead)로 시작한다. 곧바로 끝나는 흐름(열리지 않은 축제의 부스)은 끝난 뒤의 잠금을 본다.
    /// </summary>
    public sealed class SteerLockTests : SteerTestBase
    {
        // 흐름이 시작된 뒤 스틱을 민 채로 지켜보는 실제 시간 (초). 4 칸/초면 한 칸 넘게 걸을 시간이다.
        private const float WatchSeconds = 0.35f;

        // 스틱을 놓았다 다시 밀 때 사이에 두는 프레임.
        private const int ReleaseFrames = 3;

        // 곧게 열려 있어야 하는 칸 수 (지켜보는 동안 벽에 닿아 선 것을 잠금으로 착각하지 않게).
        private const int OpenRunCells = 4;

        private const int SkippedDays = 1;

        // DayCycle 의 흐름 열넷 (DayCycle.Flow 와 같은 순서).
        private static readonly string[] s_flows =
        {
            "Sleep", "Away", "Skip", "Shop", "Talk", "Board", "Kitchen", "Work",
            "FurnitureShop", "Craft", "Almanac", "Festival", "Settings", "Map",
        };

        [UnityTest]
        public IEnumerator Flow_StartedWhileStickHeld_CatStaysPutWhileStickStaysHeld([ValueSource(nameof(s_flows))] string flow)
        {
            yield return LoadGame();
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);
            yield return SteerUntilWalking(direction);

            bool started = Begin(flow);
            Assert.IsTrue(started, flow + " 흐름이 시작되지 않았다 (다른 흐름이나 전환 중)");
            Assert.IsTrue(!Player.enabled || !Cycle.IsBusy, flow + ": 흐름 중인데 입력이 잠기지 않았다");
            Vector2 lockedAt = BodyPosition;

            float end = Time.realtimeSinceStartup + WatchSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                Assert.AreEqual(
                    0f, (BodyPosition - lockedAt).magnitude, StillTolerance,
                    flow + ": 스틱을 민 채인데 흐름 중(또는 흐름이 끝난 뒤 다시 대지 않았는데) 고양이가 움직였다");
            }

            ReleaseStick();
        }

        [UnityTest]
        public IEnumerator Flow_ClosedWhileStickStillHeld_WalksOnlyAfterStickIsPushedAgain()
        {
            yield return LoadGame();
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);
            yield return SteerUntilWalking(direction);

            yield return OpenShop();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();
            Assert.IsTrue(Player.enabled, "전제: 흐름이 끝나 입력이 풀렸다");

            Vector2 closedAt = BodyPosition;
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            Assert.AreEqual(0f, (BodyPosition - closedAt).magnitude, StillTolerance, "창이 닫힌 뒤 민 채인 스틱으로 걸었다");

            ReleaseStick();
            for (int i = 0; i < ReleaseFrames; i++)
            {
                yield return null;
            }

            yield return SteerUntilWalking(direction);
            ReleaseStick();
        }

        [UnityTest]
        public IEnumerator Keyboard_HeldThroughFlow_WalksOnlyAfterKeyIsPressedAgain()
        {
            yield return LoadGame();
            Vector2Int direction = OpenDirection(PlayerCell, OpenRunCells);
            UnityEngine.InputSystem.Key key = KeyFor(direction);
            Vector2 start = BodyPosition;
            HoldKeys(key);
            yield return PlayModeTestHelpers.WaitUntil(
                () => (BodyPosition - start).magnitude > WalkedCells, "키를 눌러 걷기 시작함");

            yield return OpenShop();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();

            Vector2 closedAt = BodyPosition;
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);
            Assert.AreEqual(0f, (BodyPosition - closedAt).magnitude, StillTolerance, "창이 닫힌 뒤 누른 채인 키로 걸었다");

            HoldKeys();
            for (int i = 0; i < ReleaseFrames; i++)
            {
                yield return null;
            }

            Vector2 again = BodyPosition;
            HoldKeys(key);
            yield return PlayModeTestHelpers.WaitUntil(
                () => (BodyPosition - again).magnitude > WalkedCells, "키를 떼었다 다시 눌러 걸음");
            HoldKeys();
        }

        private static UnityEngine.InputSystem.Key KeyFor(Vector2Int direction)
        {
            if (direction == Vector2Int.right)
            {
                return UnityEngine.InputSystem.Key.D;
            }

            if (direction == Vector2Int.left)
            {
                return UnityEngine.InputSystem.Key.A;
            }

            return direction == Vector2Int.up ? UnityEngine.InputSystem.Key.W : UnityEngine.InputSystem.Key.S;
        }

        // 그 흐름을 실제 길로 시작한다. DayCycle 이 받아들였으면(잠갔으면) true.
        private bool Begin(string flow)
        {
            EventBus bus = Services.Get<EventBus>();
            bool wasBusy = Cycle.IsBusy;
            switch (flow)
            {
                case "Sleep":
                    bus.Publish(new SleepRequested(false));
                    break;
                case "Away":
                    return Cycle.SkipAhead(SkippedDays, true);
                case "Skip":
                    return Cycle.SkipAhead(SkippedDays, false);
                case "Shop":
                    bus.Publish(new ShopRequested());
                    break;
                case "Talk":
                    bus.Publish(new TalkRequested(MochiId));
                    break;
                case "Board":
                    bus.Publish(new BoardRequested());
                    break;
                case "Kitchen":
                    bus.Publish(new KitchenRequested());
                    break;
                case "Work":
                    bus.Publish(new WorkBoardRequested());
                    break;
                case "FurnitureShop":
                    bus.Publish(new FurnitureShopRequested());
                    break;
                case "Craft":
                    bus.Publish(new CraftTableRequested());
                    break;
                case "Almanac":
                    bus.Publish(new BookshelfRequested());
                    break;
                case "Festival":
                    // 열리지 않은 날이면 안내만 내고 곧바로 끝난다 (잠갔다 푼 것은 같다).
                    bus.Publish(new FestivalBoothRequested());
                    return !wasBusy;
                case "Settings":
                    bus.Publish(new SettingsRequested());
                    break;
                case "Map":
                    bus.Publish(new MapRequested());
                    break;
                default:
                    Assert.Fail("모르는 흐름: " + flow);
                    break;
            }

            return !wasBusy && Cycle.IsBusy;
        }
    }
}
