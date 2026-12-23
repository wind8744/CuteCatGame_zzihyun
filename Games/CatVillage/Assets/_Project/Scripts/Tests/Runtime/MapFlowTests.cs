using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 지도(M10c S6)의 흐름을 본다: HUD 의 지도 버튼과 카드, 탭 두 번으로 다른 지역의 입구에 서고, 연 동안 시계가 멈추고,
    /// 잠긴 목장으로는 가지 않고, 낚시 중·다른 창·전환 중에는 열리지 않고, 저장의 모양이 그대로다.
    /// 탭은 가상 마우스의 실제 클릭이다 (HotbarFoldTests 와 같은 준비). 막는 조건은 버튼의 onClick 을 바로 부른다.
    /// </summary>
    public sealed class MapFlowTests : SceneTestBase
    {
        private const string MouseDeviceName = "MapFlowTestMouse";
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string CardsPath = "Content/Window";
        private const string CardNamePrefix = "Card";
        private const string PictureName = "Picture";
        private const string MapPicturePrefix = "SPR_Map_";
        private const string LockName = "Lock";
        private const string HereName = "Here";
        private const string FaceNamePrefix = "Face";
        private const string FaceCatName = "Cat";

        // 지역과 그 지역의 지도 도착 스폰 (입구). 빌더의 표(PlaceholderMap)와 따로 적어 둔다.
        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";
        private const string LockShadeName = "Shade";
        private const string LockedSuffix = "_Locked";
        private const string VillageEntrance = "Start";
        private const string FarmEntrance = "FromVillage";
        private const string HomeEntrance = "FromFarm";
        private const string RanchEntrance = "FromFarm";

        // 저장 파일의 섹션 머리 ("_id":"…","_version":n).
        private const string SectionHeaderPattern = "\"_id\":\"[A-Za-z]+\",\"_version\":[0-9]+";
        private const string WorldSectionId = "world";
        private const string WorldJsonPattern = "^\\{\"_regionId\":\"[A-Za-z]+\",\"_cellX\":-?[0-9]+,\"_cellY\":-?[0-9]+\\}$";

        private const float LongAdvanceSeconds = 60f;
        private const float NothingHappensSeconds = 0.3f;

        // 지도 창 바깥의 한 점 (화면 비율). 창은 가운데에 있고 아래 모서리는 Blocker 다.
        private const float OutsideScreenRatio = 0.03f;
        private const string BlockerName = "Blocker";
        private const string TapGuardName = "TapGuard";
        private const string PressName = "Press";
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        // 낚시: 농장의 물가와 그 앞의 물 칸 (MealTests 와 같다).
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        [SetUp]
        public void SetUpMouse()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _mouse = InputSystem.AddDevice<Mouse>(MouseDeviceName);
        }

        [TearDown]
        public void TearDownMouse()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator TwoClicks_FromVillage_ArriveAtFarmEntrance()
        {
            yield return TravelByMap(VillageId, FarmId, FarmEntrance);
        }

        [UnityTest]
        public IEnumerator TwoClicks_FromFarm_ArriveAtRanchEntrance()
        {
            yield return TravelByMap(FarmId, RanchId, RanchEntrance);
        }

        [UnityTest]
        public IEnumerator TwoClicks_FromRanch_ArriveAtHomeEntrance()
        {
            yield return TravelByMap(RanchId, HomeId, HomeEntrance);
        }

        [UnityTest]
        public IEnumerator TwoClicks_FromHome_ArriveAtVillageEntrance()
        {
            yield return TravelByMap(HomeId, VillageId, VillageEntrance);
        }

        [UnityTest]
        public IEnumerator MapButton_OnTap_StopsClockAndLocksInput()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            int day = Cycle.Day;
            int minute = Cycle.MinuteOfDay;

            TapMapButton();

            Assert.IsTrue(panel.IsOpen, "지도 버튼을 눌렀는데 지도가 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "지도가 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "지도가 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(day, minute);

            yield return CloseMap(panel);

            Assert.IsTrue(Player.enabled, "지도를 닫았는데 입력이 풀리지 않았다");
            Cycle.Advance(LongAdvanceSeconds);
            Assert.Greater(Cycle.MinuteOfDay, minute, "지도를 닫았는데 시계가 흐르지 않는다");
        }

        [UnityTest]
        public IEnumerator Travel_ByMap_CostsNoTime()
        {
            yield return LoadGameFrozen();
            int day = Cycle.Day;
            int minute = Cycle.MinuteOfDay;

            yield return ClickMapButton();
            yield return ClickCardAndArrive(FarmId);

            AssertClock(day, minute);
        }

        [UnityTest]
        public IEnumerator LockedRanchCard_OnClick_StaysAndKeepsMapOpen()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(Ranch.IsOpen, "전제: 새 게임에서는 목장이 닫혀 있다");
            MapPanel panel = FindPanel();
            yield return ClickMapButton();

            Transform ranchCard = CardOf(panel, RanchId);
            Assert.IsTrue(ranchCard.Find(LockName).gameObject.activeSelf, "잠긴 목장의 카드에 자물쇠와 안내가 없다");
            Assert.IsFalse(ranchCard.GetComponent<Button>().interactable, "잠긴 목장의 카드가 눌린다");

            // 잠긴 카드는 채도를 뺀 그림으로 덮이고 (M10c R2), 그리로 가는 길만 옅다.
            Transform shade = ranchCard.Find(LockName + "/" + LockShadeName);
            Assert.IsNotNull(shade, "잠긴 카드에 덮는 그림이 없다");
            Sprite lockedPicture = shade.GetComponent<Image>().sprite;
            Assert.IsNotNull(lockedPicture, "잠긴 목장을 덮는 그림이 없다 (회색 막뿐이다)");
            Assert.AreEqual(MapPicturePrefix + RanchId + LockedSuffix, lockedPicture.name, "잠긴 목장을 덮는 그림");
            int faint = 0;
            for (int i = 0; i < panel.PathCount; i++)
            {
                faint += panel.IsPathFaint(i) ? 1 : 0;
            }

            Assert.Greater(faint, 0, "잠긴 목장으로 가는 길이 옅지 않다");
            Assert.Less(faint, panel.PathCount, "열린 지역 사이의 길까지 옅다");

            yield return PlayModeTestHelpers.ClickAt(_mouse, CenterOnScreen((RectTransform)ranchCard));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(panel.IsOpen, "잠긴 목장의 카드를 눌렀는데 지도가 닫혔다");
            Assert.IsFalse(World.IsTransitioning, "잠긴 목장의 카드를 눌렀는데 전환이 시작됐다");
            Assert.AreEqual(VillageId, World.CurrentRegion.Id, "잠긴 목장의 카드를 눌렀는데 지역이 바뀌었다");

            yield return CloseMap(panel);
        }

        [UnityTest]
        public IEnumerator HereCard_OnClick_ClosesWithoutTravel()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            Vector3 start = Player.transform.position;
            yield return ClickMapButton();

            Transform villageCard = CardOf(panel, VillageId);
            Assert.IsTrue(villageCard.Find(HereName).gameObject.activeSelf, "지금 지역의 카드에 '여기' 표시가 없다");
            for (int i = 0; i < panel.transform.Find(CardsPath).childCount; i++)
            {
                Transform card = panel.transform.Find(CardsPath).GetChild(i);
                if (card != villageCard && card.name.StartsWith(CardNamePrefix, System.StringComparison.Ordinal))
                {
                    Assert.IsFalse(card.Find(HereName).gameObject.activeSelf, card.name + " 에도 '여기' 표시가 있다");
                }
            }

            yield return PlayModeTestHelpers.ClickAt(_mouse, CenterOnScreen((RectTransform)villageCard));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "지금 지역의 카드를 눌러 지도가 닫힘");

            Assert.IsFalse(panel.IsOpen, "지금 지역의 카드를 눌렀는데 지도가 닫히지 않았다");
            Assert.AreEqual(VillageId, World.CurrentRegion.Id, "지금 지역의 카드를 눌렀는데 지역이 바뀌었다");
            Assert.AreEqual(start, Player.transform.position, "지금 지역의 카드를 눌렀는데 고양이가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator Blocker_OnClick_ClosesWithoutTravel()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            Vector3 start = Player.transform.position;
            yield return ClickMapButton();

            // 창 바깥(왼쪽 아래 모서리 근처, Blocker)을 누르면 고르지 않고 닫힌다 (M10c R1).
            Vector2 outside = new Vector2(Screen.width * OutsideScreenRatio, Screen.height * OutsideScreenRatio);
            AssertTopHitIs(outside, BlockerName);
            yield return PlayModeTestHelpers.ClickAt(_mouse, outside);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "바깥을 눌러 지도가 닫힘");

            Assert.IsFalse(panel.IsOpen, "바깥을 눌렀는데 지도가 닫히지 않았다");
            Assert.AreEqual(VillageId, World.CurrentRegion.Id, "바깥을 눌렀는데 지역이 바뀌었다");
            Assert.AreEqual(start, Player.transform.position, "바깥을 눌렀는데 고양이가 옮겨졌다");
        }

        [UnityTest]
        public IEnumerator MapOpenedByTap_SecondTapWithinGuard_HitsNoCard()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            TapMapButton();
            Assert.IsTrue(panel.IsOpen, "전제: 지도가 뜨지 않았다");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Vector2 farmCard = CenterOnScreen((RectTransform)CardOf(panel, FarmId));

            // 연 직후의 두 번째 탭은 창 안의 버튼이 아니라 막이 받는다 (M10c R1). 막은 설정의 시간 뒤에 걷힌다.
            AssertTopHitIs(farmCard, TapGuardName);
            yield return PlayModeTestHelpers.ClickAtNow(_mouse, farmCard);
            yield return null;
            Assert.IsTrue(panel.IsOpen, "막이 있는 동안의 탭이 카드를 눌렀다");
            Assert.AreEqual(VillageId, World.CurrentRegion.Id, "막이 있는 동안의 탭으로 옮겨졌다");

            float guardSeconds = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.GameSettings>().WindowTapGuardSeconds;
            Assert.Greater(guardSeconds, 0f, "전제: 막의 시간이 0 이다");
            yield return WaitForWindowTapGuards();
            Assert.AreNotEqual(TapGuardName, TopHitName(farmCard), "막의 시간이 지났는데 막이 탭을 받는다");
            yield return CloseMap(panel);
        }

        [UnityTest]
        public IEnumerator Card_PressedState_IsOverlayOverWholeCard()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            TapMapButton();
            yield return null;
            Canvas.ForceUpdateCanvases();

            // 누른 티는 카드 전체(그림 위)를 덮는 막의 색 전환이다 (M10c R1). 평소에는 보이지 않는다.
            var card = (RectTransform)CardOf(panel, FarmId);
            Button button = card.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(button, "카드에 Button 이 없다");
            Graphic press = button.targetGraphic;
            Assert.AreEqual(PressName, press.name, "카드의 누른 티가 덮는 막이 아니다");
            Assert.AreEqual(press.transform.parent.childCount - 1, press.transform.GetSiblingIndex(), "누른 티의 막이 그림 위(마지막)에 있지 않다");
            Assert.IsFalse(press.raycastTarget, "누른 티의 막이 탭을 받는다");
            Assert.AreEqual(Selectable.Transition.ColorTint, button.transition);
            Assert.AreEqual(0f, button.colors.normalColor.a, "평소에 누른 티가 보인다");
            Assert.Greater(button.colors.pressedColor.a, 0f, "누를 때 누른 티가 보이지 않는다");

            var corners = new Vector3[CornerCount];
            var cardCorners = new Vector3[CornerCount];
            press.rectTransform.GetWorldCorners(corners);
            ((RectTransform)press.transform.parent).GetWorldCorners(cardCorners);
            Assert.AreEqual(cardCorners[BottomLeft], corners[BottomLeft], "누른 티가 카드를 다 덮지 않는다 (왼쪽 아래)");
            Assert.AreEqual(cardCorners[TopRight], corners[TopRight], "누른 티가 카드를 다 덮지 않는다 (오른쪽 위)");
            yield return CloseMap(panel);
        }

        // 그 화면 점의 맨 위 UI 가 그 이름인지 본다.
        private static void AssertTopHitIs(Vector2 screenPoint, string name)
        {
            Assert.AreEqual(name, TopHitName(screenPoint), "그 점의 맨 위 UI");
        }

        private static string TopHitName(Vector2 screenPoint)
        {
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screenPoint };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hits);
            return hits.Count == 0 ? string.Empty : hits[0].gameObject.name;
        }

        [UnityTest]
        public IEnumerator MapButton_WhileFishing_DoesNotOpen()
        {
            yield return LoadWild(true, FarmId, _shore, SeededDay, SeededMinute, PlayModeTestHelpers.StarterBagJson());
            MapPanel panel = FindPanel();
            SelectRod();
            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 동작이 받아들여지지 않았다");
            Assert.IsTrue(Fishing.IsActive, "전제: 줄을 드리웠다");

            TapMapButton();

            Assert.IsFalse(panel.IsOpen, "낚시 중인데 지도가 떴다");
            Assert.IsFalse(Cycle.IsBusy, "낚시 중인데 지도 요청이 흐름을 잠갔다");
            Assert.IsTrue(Fishing.IsActive, "지도 요청이 줄을 거뒀다");
        }

        [UnityTest]
        public IEnumerator MapButton_WhileFishing_LooksOffAndSwallowsTheTap()
        {
            yield return LoadWild(true, FarmId, _shore, SeededDay, SeededMinute, PlayModeTestHelpers.StarterBagJson());
            Button button = MapButton().GetComponent<Button>();
            var disc = button.GetComponent<Image>();
            Image icon = button.transform.Find("Icon").GetComponent<Image>();
            yield return null;
            Assert.IsTrue(button.interactable, "전제: 줄을 드리우기 전");
            Sprite usual = disc.sprite;
            SelectRod();
            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 동작이 받아들여지지 않았다");
            yield return null;
            Assert.IsFalse(button.interactable, "낚시 중인데 지도 단추가 켜져 있다");
            Assert.AreEqual("SPR_UI_HudDiscIdle", disc.sprite.name);
            Assert.Less(icon.color.a, 0.5f, "꺼진 지도의 그림이 그대로다");
            Assert.AreEqual(MapButtonName, TopHitName(RectTransformUtility.WorldToScreenPoint(null, icon.transform.position)), "꺼진 단추 밑의 월드가 눌린다");

            // 진짜 누름은 톡도 요청도 내지 않는다
            using (var presses = new EventLog<ButtonPressed>())
            using (var requests = new EventLog<MapRequested>())
            {
                ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(0, presses.Count);
                Assert.AreEqual(0, requests.Count);
            }

            Fishing.Cancel();
            yield return null;
            Assert.IsTrue(button.interactable, "줄을 거뒀는데 지도 단추가 꺼진 채다");
            Assert.AreSame(usual, disc.sprite);
            Assert.AreEqual(1f, icon.color.a);
        }

        [UnityTest]
        public IEnumerator MapButton_DuringOtherFlow_DoesNotOpen()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            yield return OpenShop();

            TapMapButton();

            Assert.IsFalse(panel.IsOpen, "가게 창이 떠 있는데 지도가 떴다");
            Assert.IsTrue(Shop.IsOpen, "지도 요청이 가게 창을 닫았다");

            yield return CloseShop();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 버려진 요청이 줄 서 있다가 창을 닫은 뒤에 시작되지 않는다.
            Assert.IsFalse(panel.IsOpen, "버려진 요청이 가게를 닫은 뒤에 지도를 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "가게를 닫은 뒤에 다른 흐름이 시작됐다");
        }

        [UnityTest]
        public IEnumerator MapButton_DuringRegionTransition_DoesNotOpen()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            MapPanel panel = FindPanel();
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position), false);
            Assert.IsTrue(World.IsTransitioning, "전제: 지역 전환이 시작됐다");

            TapMapButton();

            Assert.IsFalse(panel.IsOpen, "지역 전환 중인데 지도가 떴다");
            Assert.IsFalse(Cycle.IsBusy, "지역 전환 중인데 지도 요청이 흐름을 잠갔다");

            yield return PlayModeTestHelpers.WaitUntil(() => !World.IsTransitioning, "지역 전환이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(panel.IsOpen, "버려진 요청이 전환이 끝난 뒤에 지도를 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "전환이 끝난 뒤에 흐름이 시작됐다");
        }

        [UnityTest]
        public IEnumerator Travel_ByMap_KeepsSaveShape()
        {
            yield return LoadGameFrozen();

            // 지도를 쓰기 전의 저장 모양: 지금 그대로 한 번 저장한다.
            Assert.IsTrue(Services.Get<SaveSystem>().Save(), "전제: 저장이 된다");
            List<string> before = SectionHeaders();
            Assert.Greater(before.Count, 0, "전제: 저장에 섹션이 있다");

            yield return ClickMapButton();
            yield return ClickCardAndArrive(FarmId);

            // 전환이 저장했다. 섹션과 그 버전은 그대로이고, 월드 섹션은 같은 모양에 지역만 바뀌었다.
            CollectionAssert.AreEqual(before, SectionHeaders(), "지도로 옮긴 뒤 저장의 섹션이나 버전이 달라졌다");
            string world = PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId);
            StringAssert.IsMatch(WorldJsonPattern, world, "월드 섹션의 모양");
            StringAssert.Contains("\"_regionId\":\"" + FarmId + "\"", world, "월드 섹션의 지역");
        }

        [UnityTest]
        public IEnumerator Map_ResidentFaces_MatchWhereaboutsAndDimIndoors()
        {
            yield return LoadGameFrozen();
            MapPanel panel = FindPanel();
            TapMapButton();
            Assert.IsTrue(panel.IsOpen, "전제: 지도가 떴다");

            // 카드마다 그 지역에 나와 있는 주민의 수만큼 얼굴이 켜지고, 집 안이면 흐리다.
            var expected = new Dictionary<string, int>();
            var indoors = new Dictionary<string, int>();
            int total = 0;
            for (int r = 0; r < Residents.ResidentCount; r++)
            {
                if (!Residents.TryGetWhereabouts(r, Cycle.MinuteOfDay, out string regionId, out bool isIndoors))
                {
                    continue;
                }

                expected[regionId] = (expected.TryGetValue(regionId, out int count) ? count : 0) + 1;
                indoors[regionId] = (indoors.TryGetValue(regionId, out int dim) ? dim : 0) + (isIndoors ? 1 : 0);
                total++;
            }

            Assert.Greater(total, 0, "전제: 이 시각에 나와 있는 주민이 있다");
            foreach (string regionId in new[] { VillageId, FarmId, HomeId, RanchId })
            {
                Transform card = CardOf(panel, regionId);
                int shown = 0;
                int dimmed = 0;
                for (int slot = 0; slot < panel.FacesPerCard; slot++)
                {
                    Transform face = card.Find(FaceNamePrefix + slot);
                    if (!face.gameObject.activeSelf)
                    {
                        continue;
                    }

                    shown++;
                    Image cat = face.Find(FaceCatName).GetComponent<Image>();
                    Assert.IsNotNull(cat.sprite, regionId + " 의 얼굴에 그림이 없다");
                    if (cat.color.a < 1f)
                    {
                        dimmed++;
                    }
                }

                Assert.AreEqual(expected.TryGetValue(regionId, out int want) ? want : 0, shown, regionId + " 의 주민 얼굴 수");
                Assert.AreEqual(indoors.TryGetValue(regionId, out int wantDim) ? wantDim : 0, dimmed, regionId + " 의 흐린 얼굴 수");
            }

            yield return CloseMap(panel);
        }

        // ---- 공통 ----------------------------------------------------------------------------------------------

        // 목장을 연 저장(완수한 퀘스트)으로 시작해 from 지역의 입구에 선 뒤, 지도 버튼과 그 카드를 실제로 눌러 to 의 입구에 선다.
        private IEnumerator TravelByMap(string from, string to, string entrance)
        {
            yield return LoadQuest(true, null, 0, PlayModeTestHelpers.CompletedQuestJson(SeededDay));
            Assert.IsTrue(Ranch.IsOpen, "전제: 목장이 열렸다");
            if (World.CurrentRegion.Id != from)
            {
                Assert.IsTrue(World.WarpTo(from, EntranceOf(from)), "전제: " + from + " 로 옮겨 선다");
            }

            yield return ClickMapButton();
            MapPanel panel = FindPanel();
            for (int i = 0; i < panel.PathCount; i++)
            {
                Assert.IsFalse(panel.IsPathFaint(i), "목장이 열렸는데 길 " + i + " 이 옅다");
            }

            yield return ClickCardAndArrive(to);

            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(entrance, out Vector3 spawn), to + " 에 입구 스폰이 없다: " + entrance);
            Assert.AreEqual(World.CurrentRegion.WorldToCell(spawn), PlayerCell, to + " 의 입구에 서지 않았다");
            Assert.IsTrue(Player.enabled, "도착했는데 입력이 풀리지 않았다");
        }

        private static string EntranceOf(string regionId)
        {
            switch (regionId)
            {
                case VillageId:
                    return VillageEntrance;
                case FarmId:
                    return FarmEntrance;
                case HomeId:
                    return HomeEntrance;
                default:
                    return RanchEntrance;
            }
        }

        // 탭 1: HUD 의 지도 버튼을 실제로 누른다.
        private IEnumerator ClickMapButton()
        {
            MapPanel panel = FindPanel();
            yield return PlayModeTestHelpers.ClickAt(_mouse, CenterOnScreen(MapButton()));
            yield return PlayModeTestHelpers.WaitUntil(() => panel.IsOpen, "지도 버튼을 눌러 지도가 뜸");

            // 막 연 창은 잠깐 탭을 받지 않는다 (M10c R1, 연타 막기). 사람의 두 번째 탭처럼 그 뒤에 누른다.
            yield return WaitForWindowTapGuards();
        }

        // 탭 2: 그 지역의 카드를 실제로 누르고 도착과 흐름의 끝을 기다린다.
        private IEnumerator ClickCardAndArrive(string regionId)
        {
            MapPanel panel = FindPanel();
            Canvas.ForceUpdateCanvases();
            yield return PlayModeTestHelpers.ClickAt(_mouse, CenterOnScreen((RectTransform)CardOf(panel, regionId)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == regionId && !Cycle.IsBusy && !World.IsTransitioning, regionId + " 의 카드를 눌러 도착함");
            Assert.IsFalse(panel.IsOpen, "도착했는데 지도가 떠 있다");
        }

        private IEnumerator CloseMap(MapPanel panel)
        {
            Assert.IsTrue(panel.IsOpen, "닫을 지도가 열려 있지 않다");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 지도 흐름이 끝남");
            Assert.IsFalse(panel.IsOpen, "Close 를 누르고 흐름이 끝났는데 지도가 열려 있다");
        }

        private static void TapMapButton()
        {
            Assert.IsTrue(MapButton().TryGetComponent(out Button button), MapButtonName + " 에 Button 이 없다");
            button.onClick.Invoke();
        }

        private static RectTransform MapButton()
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform button = hud.Find(MapButtonName);
            Assert.IsNotNull(button, HudCanvasName + " 아래에 지도 버튼이 없다: " + MapButtonName);
            return (RectTransform)button;
        }

        private static MapPanel FindPanel()
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform panel = hud.Find(MapPanelName);
            Assert.IsNotNull(panel, HudCanvasName + " 아래에 지도 창이 없다: " + MapPanelName);
            Assert.IsTrue(panel.TryGetComponent(out MapPanel map), MapPanelName + " 에 MapPanel 이 없다");
            return map;
        }

        // 그 지역의 카드: 카드 그림의 이름으로 찾는다 (카드의 순서와 따로 본다).
        private static Transform CardOf(MapPanel panel, string regionId)
        {
            Transform window = panel.transform.Find(CardsPath);
            for (int i = 0; i < window.childCount; i++)
            {
                Transform card = window.GetChild(i);
                Transform picture = card.Find(PictureName);
                if (picture != null && picture.TryGetComponent(out Image image) && image.sprite != null
                    && image.sprite.name == MapPicturePrefix + regionId)
                {
                    return card;
                }
            }

            Assert.Fail("지도에 그 지역의 카드가 없다: " + regionId);
            return null;
        }

        private List<string> SectionHeaders()
        {
            string text = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            var headers = new List<string>();
            foreach (Match match in Regex.Matches(text, SectionHeaderPattern))
            {
                headers.Add(match.Value);
            }

            headers.Sort(System.StringComparer.Ordinal);
            return headers;
        }

        // 그 사각형의 한가운데의 화면 좌표 (피벗이 아니다).
        private static Vector2 CenterOnScreen(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }
    }
}
