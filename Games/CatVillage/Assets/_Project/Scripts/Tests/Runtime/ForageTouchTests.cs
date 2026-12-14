using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 손가락으로 채집의 실제 입력 경로를 검증한다 (M10d S4a 에서 화면 동작 버튼으로 바꿈): 자리를 보고 동작 버튼을 누르면 줍고, 화면 아래쪽 Farm 의 자리도 주워지고,
    /// 고양이가 그 위에 섰을 때 어느 자리도 누름을 받는 UI 밑이 아니다. 전부 [정지] 다. 배치 모드의 화면(4:3)에서 본다.
    /// </summary>
    public sealed class ForageTouchTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string FromVillageSpawnId = "FromVillage";

        // 재는 방식이 맞는지 보는 전제의 칸: 핫바의 첫 칸은 탭을 받는 UI 다.

        // 채집 자리의 수 (Village 넷, Farm 넷).
        private const int SpotCount = 8;

        // Village: 자리 0 과 그 옆. Farm: 자리 6 과 그 위의 길. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);
        private readonly Vector2Int _spotSix = new Vector2Int(12, 5);
        private readonly Vector2Int _pathAboveSpotSix = new Vector2Int(12, 6);

        // 화면 좌표에 걸린 UI 를 받는 목록. 자리마다 다시 쓴다.
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        [UnityTest]
        public IEnumerator ActionButton_FacingSpot_PicksIt()
        {
            yield return LoadStandingAt(VillageRegionId, _besideSpotZero);
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "전제: 자리 0 에 주울 것이 있다");
            StandFacing(_besideSpotZero, Vector2Int.left);

            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.DandelionItemId) == 1, "바라본 자리의 것을 동작 버튼으로 주움");

            Assert.AreEqual(1, Forage.ForagedToday);
            Assert.IsFalse(Mover.IsMoving, "동작 버튼을 눌렀는데 고양이가 걷는다");
            Assert.AreEqual(_besideSpotZero, PlayerCell, "선 자리에서 줍는다");
        }

        [UnityTest]
        public IEnumerator ActionButton_FarmSpotAtBottomOfScreen_PicksIt()
        {
            // 자리 6 은 Farm 의 아래쪽이다. 고양이가 그 위 길에 서서 아래를 보면 화면 아래 가장자리 근처지만 동작 버튼으로 줍는다.
            yield return LoadStandingAt(FarmRegionId, _pathAboveSpotSix);
            Assert.IsTrue(Forage.CanPickAt(_spotSix), "전제: 자리 6 에 주울 것이 있다");
            StandFacing(_pathAboveSpotSix, Vector2Int.down);

            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.DandelionItemId) == 1, "아래 자리를 동작 버튼으로 주움");

            Assert.AreEqual(1, Forage.ForagedToday);
            Assert.AreEqual(_pathAboveSpotSix, PlayerCell, "선 자리에서 줍는다");
        }

        [UnityTest]
        public IEnumerator Spots_CatStandingOnThem_AreNotUnderUi()
        {
            yield return LoadStandingAt(VillageRegionId, _besideSpotZero);

            // 재는 방식이 맞는지의 전제: 접힌 핫바의 칸(늘 보이는 것)은 탭을 받는 UI 다.
            Assert.Greater(
                CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle())), 0, "전제: 핫바의 칸에서 UI 가 맞지 않았다 (재는 방식이 틀렸다)");

            int checkedSpots = AssertSpotsHereAreNotUnderUi();
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            checkedSpots += AssertSpotsHereAreNotUnderUi();

            Assert.AreEqual(SpotCount, checkedSpots, "두 지역에서 본 채집 자리의 수");
        }

        // [정지] 그 지역의 그 칸에 섰다 (날 1, 분 600, 진짜 시작 가방). 화면 좌표를 구할 수 있게 카메라를 맞춘다.
        private IEnumerator LoadStandingAt(string regionId, Vector2Int catCell)
        {
            yield return LoadWild(true, regionId, catCell, SeededDay, SeededMinute, null);
            StandAt(catCell);
            Assert.AreEqual(catCell, PlayerCell, "전제: 고양이가 준비한 칸에 있다");
        }

        // 지금 지역의 채집 자리마다: 고양이를 그 위에 세워 카메라를 맞추고, 그 칸의 가운데에 탭을 받는 UI 가 없는지 본다. 본 자리의 수를 돌려준다.
        private int AssertSpotsHereAreNotUnderUi()
        {
            Region region = World.CurrentRegion;
            int count = 0;
            for (int i = 0; i < Wilds.ForageSpotCount; i++)
            {
                if (Wilds.GetForageRegionId(i) != region.Id)
                {
                    continue;
                }

                Vector2Int cell = Wilds.GetForageCell(i);
                StandAt(cell);
                int hits = CountUiHitsAt(PlayModeTestHelpers.ScreenPointOfCell(region, cell));
                Assert.AreEqual(0, hits, "채집 자리가 탭을 받는 UI 밑에 있다: " + region.Id + " " + cell);
                count++;
            }

            return count;
        }

        // 그 화면 좌표에서 레이캐스트를 받는 UI 의 수. PlayerController 가 탭이 UI 위인지 묻는 방식과 같다.
        private int CountUiHitsAt(Vector2 screenPoint)
        {
            EventSystem eventSystem = EventSystem.current;
            Assert.IsNotNull(eventSystem, "씬에 EventSystem 이 없다");
            var pointer = new PointerEventData(eventSystem) { position = screenPoint };
            _hits.Clear();
            eventSystem.RaycastAll(pointer, _hits);
            int count = 0;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (!IsUnderStickZone(_hits[i].gameObject.transform))
                {
                    count++;
                }
            }

            _hits.Clear();
            return count;
        }

        // 조이스틱 구역은 그림 없이 누름만 받는 판이다 (설계 2.2). 월드는 누름을 받지 않으므로(M10d S5) 그 밑의 칸은 가려지지 않은 것이다.
        private static bool IsUnderStickZone(Transform transform)
        {
            for (Transform t = transform; t != null; t = t.parent)
            {
                if (t.name == StickZoneName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
