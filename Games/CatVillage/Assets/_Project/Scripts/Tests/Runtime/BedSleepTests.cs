using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 침대 안에서 자기 (M10h S3). 자는 동안 고양이는 침대의 자는 자리에 보이고, 고양이의 자리(뿌리)와 저장은 그대로다.
    /// 세 길(스스로 잠, 24:00 의 억지 잠, 그동안)마다 켜지고 꺼지는 때, 깨우는 한 곳(아니오·예외·씬 내려감 뒤에 침대에 남는 것이 없다),
    /// 깨는 칸과 방향, 그리고 자는 자리가 있을 때와 없을 때의 저장이 바이트까지 같은지 본다.
    /// </summary>
    public sealed class BedSleepTests : SceneTestBase
    {
        private const string FurSectionId = "fur";
        private const int ExpandedLevel = 1;
        private const int OneAwayDay = 1;

        // 침대 (1, 5), 그 아래의 깨는 칸 (1, 4), 침대의 오른쪽 칸 (2, 5), 침대와 떨어진 칸.
        private readonly Vector2Int _bedCell = new Vector2Int(1, 5);
        private readonly Vector2Int _wakeCell = new Vector2Int(1, 4);
        private readonly Vector2Int _rightCell = new Vector2Int(2, 5);
        private readonly Vector2Int _elsewhere = new Vector2Int(5, 3);

        // 예외를 내려고 시험이 먼저 열어 둔 정산 패널의 취소 토큰. 정리 단계에서도 닿게 필드로 둔다.
        private CancellationTokenSource _pendingShow;

        /// <summary>잠의 세 길.</summary>
        public enum SleepPath
        {
            Self,
            Forced,
            Away,
        }

        [TearDown]
        public void TearDown()
        {
            ReleasePendingShow();
        }

        [UnityTest]
        public IEnumerator SelfSleep_Accepted_DropsIntoBedBeforeDarkAndRootStays(
            [Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur, [Values(false, true)] bool fromRight)
        {
            Vector2Int stand = fromRight ? _rightCell : _wakeCell;
            yield return LoadHome(true, stand, null, FurSectionId, FurJson(fur));
            BedSleepSpot spot = Spot();
            CatStateDriver cat = Cat();
            Assert.IsFalse(spot.IsShown, "전제: 깨어 있는 동안 침대는 비어 있다");
            yield return OpenConfirmAt(stand);
            Assert.IsFalse(spot.IsShown, "묻는 동안에는 아직 눕지 않았다");
            Vector3 root = Player.transform.position;
            Vector3 rest = spot.Cat.transform.localPosition;

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => spot.IsShown, "예를 누르자 자는 자리가 켜짐");

            // 켜진 것을 처음 본 프레임이다: 아직 다 검어지기 전이고, 내려앉는 중이다.
            Assert.Less(FaderAlpha, 1f, "화면이 다 검어진 뒤에야 침대에 들었다");
            Assert.IsTrue(spot.IsSettling, "스스로 누웠는데 내려앉지 않는다");
            Assert.Greater(spot.Cat.transform.localPosition.y, rest.y, "내려앉는 그림이 제자리보다 위에서 시작하지 않는다");
            Assert.IsTrue(cat.IsPictureHidden, "침대에 누웠는데 선 자리의 그림이 남아 있다");
            Assert.IsTrue(cat.IsAsleep);
            Assert.AreSame(cat.Animator.Poses.GetSprite(CatPose.Sleep), spot.Cat.sprite, "그 털의 자는 그림이 아니다: " + fur);
            Assert.IsFalse(spot.Cat.flipX, "자는 그림은 뒤집지 않는다 (머리가 베개 쪽이다)");
            Assert.AreEqual(root, Player.transform.position, "고양이의 자리가 옮겨졌다");

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.IsTrue(spot.IsShown, "정산이 떴는데 침대가 비어 있다");
            Assert.IsFalse(spot.IsSettling, "검어지는 동안 내려앉기가 끝나지 않았다");
            Assert.AreEqual(rest, spot.Cat.transform.localPosition, "내려앉은 그림이 제자리가 아니다");
            Assert.AreEqual(Vector3.one, spot.Cover.transform.localScale, "덮개가 부푼 채다");
            Assert.AreEqual(root, Player.transform.position, "자는 동안 고양이의 자리가 옮겨졌다");
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.HomeRegionId, stand.x, stand.y),
                PlayModeTestHelpers.ReadSection(SaveDirectory, "world"),
                "저장된 자리가 선 칸이 아니다");

            yield return DismissSummary();
            AssertAwake(spot, cat);
            Assert.AreEqual(stand, PlayerCell, "선 칸에서 깨어나야 한다");
            Assert.AreEqual(root, Player.transform.position, "깨어난 고양이의 자리가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator SelfSleep_Declined_BedStaysEmptyAndCatKeepsFacing()
        {
            yield return LoadHome(true, _wakeCell, null);
            BedSleepSpot spot = Spot();
            CatStateDriver cat = Cat();
            yield return OpenConfirmAt(_wakeCell);

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (Cycle.IsBusy)
            {
                Assert.IsFalse(spot.IsShown, "아니오를 눌렀는데 침대에 들었다");
                Assert.Less(Time.realtimeSinceStartup, deadline, "아니오 뒤에 흐름이 끝나지 않는다");
                yield return null;
            }

            Assert.IsFalse(spot.IsShown);
            Assert.IsFalse(cat.IsPictureHidden, "자지 않았는데 고양이의 그림이 꺼졌다");
            Assert.IsFalse(cat.IsAsleep);
            Assert.AreEqual(Vector2Int.up, Player.Facing, "자지 않았는데 돌아섰다");
            Assert.IsFalse(cat.Animator.IsNudging, "자지 않았는데 통 튀었다");
        }

        [UnityTest]
        public IEnumerator ForcedSleep_OutsideHome_CurlsWhereItFellThenIsInBedAtSummary()
        {
            yield return LoadGameFrozen();
            Assert.AreNotEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집 밖에서 쓰러진다");
            CatStateDriver cat = Cat();

            RequestSleep(true);
            Assert.IsTrue(cat.IsAsleep, "쓰러졌는데 잠들지 않았다");
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (FaderAlpha < 1f && !SummaryPanel.IsOpen)
            {
                // 검어지는 동안에는 있던 자리에서 제 그림으로 웅크린다 (전과 같다).
                Assert.IsFalse(cat.IsPictureHidden, "검어지기 전에 쓰러진 자리의 그림이 사라졌다");
                Assert.Less(Time.realtimeSinceStartup, deadline, "화면이 검어지지 않는다");
                yield return null;
            }

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id);
            BedSleepSpot spot = Spot();
            Assert.IsTrue(spot.IsShown, "정산이 떴는데 침대가 비어 있다");
            Assert.IsFalse(spot.IsSettling, "가려진 사이에 들었는데 내려앉는다");
            Assert.IsTrue(cat.IsPictureHidden, "침대에 들었는데 깨는 칸의 그림이 남아 있다");
            Assert.AreSame(cat.Animator.Poses.GetSprite(CatPose.Sleep), spot.Cat.sprite);
            Assert.AreEqual(_wakeCell, PlayerCell, "고양이의 자리는 깨는 칸이다");

            yield return DismissSummary();
            AssertAwake(spot, cat);
            Assert.AreEqual(_wakeCell, PlayerCell, "깨는 칸에서 깨어나야 한다");
        }

        [UnityTest]
        public IEnumerator Away_AtSummary_CatIsInBedAndWakesOnWakeSpotFacingRoom([Values(false, true)] bool isExpanded)
        {
            yield return LoadHome(
                true,
                _elsewhere,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(isExpanded ? ExpandedLevel : 0));
            Assert.AreEqual(isExpanded ? ExpandedLevel : 0, Decor.HomeLevel, "전제: 집의 단계");
            BedSleepSpot spot = Spot();
            CatStateDriver cat = Cat();

            Assert.IsTrue(Cycle.SkipAhead(OneAwayDay, true), "그동안의 흐름이 시작되지 않았다");

            // 날 넘기기와 침대에 드는 일이 그 호출 안에서 끝난다 (화면은 이미 검다).
            Assert.IsTrue(spot.IsShown, "날을 넘겼는데 침대가 비어 있다");
            Assert.IsFalse(spot.IsSettling);
            Assert.IsTrue(cat.IsPictureHidden);
            Assert.AreEqual(_wakeCell, PlayerCell, "고양이의 자리는 깨는 칸이다");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "그동안의 정산 패널이 뜸");
            Assert.IsTrue(spot.IsShown, "정산이 떴는데 침대가 비어 있다");

            yield return DismissSummary();
            AssertAwake(spot, cat);
            Assert.AreEqual(_wakeCell, PlayerCell);
        }

        [UnityTest]
        public IEnumerator SelfSleep_ExpandedHome_UsesThatHomesBed()
        {
            yield return LoadHome(
                true, _rightCell, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "전제: 넓힌 집이다");
            BedSleepSpot spot = Spot();
            yield return OpenConfirmAt(_rightCell);

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.IsTrue(spot.IsShown, "넓힌 집의 침대가 비어 있다");

            yield return DismissSummary();
            AssertAwake(spot, Cat());
            Assert.AreEqual(_rightCell, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Sleep_FlowThrows_LeavesNoCatInBed([Values] SleepPath path)
        {
            yield return LoadHome(true, _wakeCell, null);
            BedSleepSpot spot = Spot();
            CatStateDriver cat = Cat();
            _pendingShow = new CancellationTokenSource();
            try
            {
                // 정산 패널을 시험이 먼저 열어 둔다. 흐름이 같은 패널을 띄우려는 순간, 곧 고양이가 침대에 든 뒤에 InvalidOperationException 이 난다.
                SummaryPanel.ShowAsync("Busy", "Busy", _pendingShow.Token);
                LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));
                Assert.IsNull(spot.Cat.sprite, "전제: 아직 한 번도 침대에 들지 않았다");
                if (path == SleepPath.Self)
                {
                    yield return OpenConfirmAt(_wakeCell);
                    PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                }
                else if (path == SleepPath.Forced)
                {
                    RequestSleep(true);
                }
                else
                {
                    Assert.IsTrue(Cycle.SkipAhead(OneAwayDay, true));
                }

                float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
                while (Cycle.IsBusy)
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline, "예외 뒤에 흐름이 잠금을 풀지 않는다");
                    yield return null;
                }

                // 억지 잠과 그동안은 침대에 든 그 호출 안에서 예외가 나 켜진 틀이 없다. 들었었다는 것은 넣어 둔 자는 그림으로 안다.
                Assert.IsNotNull(spot.Cat.sprite, "전제: 예외가 나기 전에 침대에 들었다");
                AssertNightIsOver();
                Assert.IsTrue(Player.enabled, "입력이 잠긴 채다");
                AssertAwake(spot, cat);

                PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !SummaryPanel.IsOpen, "시험이 연 패널이 닫힘");
            }
            finally
            {
                ReleasePendingShow();
            }
        }

        [UnityTest]
        public IEnumerator Sleep_SceneReloadedWhileInBed_NewSceneHasEmptyBedAndStandingCat()
        {
            yield return LoadHome(true, _wakeCell, null);
            yield return OpenConfirmAt(_wakeCell);
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.IsTrue(Spot().IsShown, "전제: 정산이 뜬 동안 침대 안이다");

            // 정산이 뜬 채 앱이 꺼졌다 켜진 것과 같다. 흐름은 취소되고 (씬이 내려간다) 이어하기는 잠의 흐름이 아니다.
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id);
            Assert.IsFalse(Spot().IsShown, "이어한 집의 침대에 자는 그림이 남아 있다");
            Assert.IsFalse(Cat().IsPictureHidden, "이어한 고양이의 그림이 꺼져 있다");
            Assert.IsFalse(Cat().IsAsleep);
            Assert.AreEqual(_wakeCell, PlayerCell, "저장된 자리에 서 있어야 한다");
            AssertNightIsOver();
        }

        [UnityTest]
        public IEnumerator Sleep_WithAndWithoutBedSpot_SaveBytesAreEqual([Values] SleepPath path)
        {
            // 자는 자리를 없앤 침대는 이 단계 전의 침대다 (고양이는 선 자리에서 웅크린다). 같은 저장에서 같은 하루를 두 번 돌린다.
            byte[][] with = new byte[2][];
            byte[][] without = new byte[2][];
            yield return RunDay(path, true, with);
            yield return RunDay(path, false, without);

            CollectionAssert.AreEqual(without[0], with[0], "날을 넘긴 저장이 자는 자리 때문에 달라졌다 (" + path + ")");
            CollectionAssert.AreEqual(without[1], with[1], "깨어난 뒤의 저장이 자는 자리 때문에 달라졌다 (" + path + ")");
        }

        // 심은 저장에서 그 길로 하루를 넘기고, 정산이 뜬 때의 저장 파일과 깨어난 뒤 다시 저장한 파일을 담는다.
        private IEnumerator RunDay(SleepPath path, bool hasSpot, byte[][] saved)
        {
            Now = StartUnixSeconds;
            Vector2Int stand = path == SleepPath.Self ? _rightCell : _elsewhere;

            // 가방을 심는다: 심지 않은 섹션은 앞의 저장에서 남아, 두 번째 하루가 첫 번째 하루의 선물까지 들고 시작한다.
            yield return LoadHome(true, stand, PlayModeTestHelpers.StarterInventoryJson(0));
            string file = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            if (!hasSpot)
            {
                Object.DestroyImmediate(Spot().gameObject);
                Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed) && bed.SleepSpot == null, "전제: 자는 자리가 없는 침대다");
            }

            if (path == SleepPath.Self)
            {
                yield return OpenConfirmAt(stand);
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            }
            else if (path == SleepPath.Forced)
            {
                RequestSleep(true);
            }
            else
            {
                Assert.IsTrue(Cycle.SkipAhead(OneAwayDay, true));
            }

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Assert.AreEqual(hasSpot, Cat().IsPictureHidden, "전제: 자는 자리가 있을 때만 침대 안이다");
            saved[0] = File.ReadAllBytes(file);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.WelcomeRugItemId), "전제: 두 하루가 같은 가방에서 시작해 첫 아침의 선물이 하나다");
            yield return DismissSummary();

            // 깨어난 뒤의 상태 (자리, 그 밖의 섹션) 를 한 번 더 담는다. 내용이 같으면 파일은 그대로다.
            Services.Get<SaveSystem>().Save();
            saved[1] = File.ReadAllBytes(file);
        }

        // 그 칸에 서서 침대를 보고 동작 버튼을 눌러 확인 창을 띄운다.
        private IEnumerator OpenConfirmAt(Vector2Int stand)
        {
            StandFacing(stand, _bedCell - stand);
            Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
        }

        // 깨어난 뒤: 침대는 비었고 고양이는 제 그림으로 서서 방 쪽 (아래) 을 보고 한 번 통 튄다.
        private void AssertAwake(BedSleepSpot spot, CatStateDriver cat)
        {
            Assert.IsFalse(spot.IsShown, "깨어났는데 침대에 자는 그림이 남아 있다");
            Assert.IsFalse(spot.IsSettling);
            Assert.IsFalse(cat.IsPictureHidden, "깨어났는데 고양이의 그림이 꺼져 있다");
            Assert.IsTrue(cat.Animator.Renderer.enabled);
            Assert.IsFalse(cat.IsAsleep, "흐름이 끝났는데 자고 있다");
            Assert.AreEqual(Vector2Int.down, Player.Facing, "깨어난 고양이가 방 쪽 (아래) 을 보지 않는다");

            // [정지] 라 통 튐이 흐르지 않고 남아 있다.
            Assert.IsTrue(cat.Animator.IsNudging, "깨어난 고양이가 통 튀지 않는다");
        }

        private BedSleepSpot Spot()
        {
            Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "지금 지역에 침대가 없다");
            Assert.IsNotNull(bed.SleepSpot, "침대에 자는 자리가 없다");
            return bed.SleepSpot;
        }

        private CatStateDriver Cat()
        {
            return Player.GetComponent<CatStateDriver>();
        }

        private static string FurJson(string furId)
        {
            return "{\"_furId\":\"" + furId + "\"}";
        }

        private void ReleasePendingShow()
        {
            if (_pendingShow == null)
            {
                return;
            }

            _pendingShow.Cancel();
            _pendingShow.Dispose();
            _pendingShow = null;
        }
    }
}
