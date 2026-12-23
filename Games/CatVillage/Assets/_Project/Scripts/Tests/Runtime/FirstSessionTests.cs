using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 새 게임에서 첫 수확과 첫 재화까지의 최소 시간과 누름을 잰다 (M10f S0). 다 아는 사람이 가장 짧은 길로 하고, 할 일이 끝나면 바로 자는 자동 주행이다. 본보기는 DayLoopControlTests 와 ExpandedDayTests 다.
    /// 누름(동작 버튼, UI)은 가상 손가락이 화면을 누르고, 걷기는 화면 조이스틱과 같은 Move 액션이다.
    /// 시작 자리와 밭의 모습을 단언하지 않고 지금 상태를 보고 할 일을 고른다: 다 자란 줄이면 거두고, 빈 줄이면 갈고 심고, 마른 줄이면 물을 준다. 그래서 새 게임의 시작이 바뀌어도 (S2) 같은 시험으로 견준다.
    /// 하나에 1–2 분이 걸리므로 환경 변수 CATVILLAGE_MEASURE_DIR 이 있을 때만 돌고, 마디마다의 값을 그 폴더의 first-session.csv 에 덧붙인다 (길, 마디, 누름, 초, 게임의 날, 게임의 분).
    /// </summary>
    public sealed class FirstSessionTests : SceneTestBase
    {
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "first-session.csv";
        private const int MeasureTimeoutMilliseconds = 600000;

        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string PickerConfirmName = "ConfirmButton";
        private const string HomeId = PlayModeTestHelpers.HomeRegionId;
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string PortalNamePrefix = "Portal_To";
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string CardsPath = "Content/Window";
        private const string PictureName = "Picture";
        private const string MapPicturePrefix = "SPR_Map_";
        private const string CatnipItemId = "Catnip";
        private const string CatnipSeedsItemId = "CatnipSeeds";

        // 화면의 동작 버튼을 누르는 손가락 (UI 탭의 손가락과 다르다).
        private const int ActionFingerId = 2;

        // 첫 재화는 지금 게임에서 넷째 날 아침이다. 넉넉히 두고 넘으면 길이 잘못된 것이다.
        private const int MaxDays = 8;
        private const float SettleSeconds = 0.3f;

        // 밭의 줄 (5, 11)–(8, 11). 왼쪽 풀밭에서 오른쪽을 보고 시작한다. 앞 칸과 발밑이 함께 일이 되므로 끝 칸의 앞에서 선다.
        private const int RowLength = 4;
        private readonly Vector2Int _rowStart = new Vector2Int(5, 11);
        private readonly Vector2Int _rowStand = new Vector2Int(4, 11);
        private readonly Vector2Int _binFront = new Vector2Int(24, 3);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        private string _path;
        private string _route;
        private int _presses;
        private int _markedPresses;
        private float _markedTime;
        private Vector2 _actPoint;

        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator Measure_NewGameToFirstCoins_WritesEveryPart([Values("walk", "map")] string route)
        {
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("환경 변수 " + MeasureDirectoryVariable + " 이 없다");
            }

            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, MeasureFileName);
            _route = route;
            yield return StartNewGame();

            // 첫 화면부터 센다. 타이틀의 누름과 불러오기는 따로 적었다.
            float started = Time.realtimeSinceStartup;
            _presses = 0;
            _markedPresses = 0;
            _markedTime = started;
            bool isHarvested = false;
            Assert.AreEqual(0, Economy.Coins, "전제: 재화 없이 시작한다");
            while (Economy.Coins == 0)
            {
                Assert.LessOrEqual(Cycle.Day, MaxDays, "첫 재화까지 너무 오래 걸린다");
                yield return Go(FarmId);
                yield return WalkAndFace(_rowStand, Vector2Int.right);
                Mark("go-field");
                if (IsRow((hasPlot, plot) => hasPlot && Farm.IsMature(plot)))
                {
                    int before = _presses;
                    yield return HoldLap(ActionKind.Harvest, _rowStand, Vector2Int.right, (hasPlot, plot) => !plot.HasCrop, () =>
                    {
                        if (!isHarvested && Bag.CountOf(CatnipItemId) > 0)
                        {
                            isHarvested = true;
                            Write("TOTAL-first-harvest", before + 1, Time.realtimeSinceStartup - started);
                        }
                    });
                    Assert.IsTrue(isHarvested, "첫 누름에 거두지 못했다");
                    Mark("harvest");
                    yield return Ship();
                    Mark("ship");
                }
                else
                {
                    yield return TendRow();
                }

                yield return SleepInBed();
                Mark("sleep");
            }

            Write("TOTAL-first-coins", _presses, Time.realtimeSinceStartup - started);
            File.AppendAllText(_path, _route + ",coins," + Economy.Coins + "\n");
        }

        // ------------------------------------------------------------------ 마디

        // 타이틀에서 손가락으로: 시작, 털 고르기의 확인 (저장이 없어 묻는 창은 없다).
        private IEnumerator StartNewGame()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            _markedTime = Time.realtimeSinceStartup;
            yield return Tap(CenterOnScreen(ButtonNamed(GameObject.Find(TitleCanvasName).transform, NewGameButtonName)));
            FurPickerPanel picker = PlayModeTestHelpers.FindFurPicker();
            yield return PlayModeTestHelpers.WaitUntil(() => picker.IsOpen, "털 고르기가 뜸");
            Canvas.ForceUpdateCanvases();
            yield return Tap(CenterOnScreen(ButtonNamed(picker, PickerConfirmName)));
            Mark("title", false);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.enabled && !World.IsTransitioning, "첫 화면에서 걸을 수 있음");
            Mark("load");
        }

        // 빈 줄이면 씨앗을 들고 갈며 심고, 마른 줄이면 물을 준다.
        private IEnumerator TendRow()
        {
            if (!IsRow((hasPlot, plot) => hasPlot && plot.HasCrop))
            {
                yield return PickSeeds();
                Mark("pick-seeds");
                yield return HoldLap(ActionKind.Till, _rowStand, Vector2Int.right, (hasPlot, plot) => hasPlot && plot.HasCrop, null);
                Mark("till-plant");
                yield return HoldLap(ActionKind.Water, RowCell(RowLength - 1), Vector2Int.left, (hasPlot, plot) => plot.IsWatered, null);
            }
            else if (!IsRow((hasPlot, plot) => plot.IsWatered))
            {
                yield return HoldLap(ActionKind.Water, _rowStand, Vector2Int.right, (hasPlot, plot) => plot.IsWatered, null);
            }

            Mark("water");
        }

        // 접힌 칸 → 씨앗 칸 (누름 둘). 이미 들었으면 하지 않는다.
        private IEnumerator PickSeeds()
        {
            int slot = SlotOf(CatnipSeedsItemId);
            if (Bag.SelectedIndex == slot)
            {
                yield break;
            }

            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return null;
            yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(slot)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == slot, "씨앗 칸을 고름");
        }

        // 동작 버튼을 쥔 채 stand 에서 facing 쪽으로 줄을 지난다 (누름 하나). 줄이 전부 isDone 이 되면 뗀다.
        private IEnumerator HoldLap(
            ActionKind kind, Vector2Int stand, Vector2Int facing, Func<bool, FarmPlot, bool> isDone, Action onEveryFrame)
        {
            yield return WalkAndFace(stand, facing);
            Assert.AreEqual(kind, Player.Offer.Kind, "줄의 첫 칸의 제안 (선 칸 " + PlayerCell + ")");
            yield return HoldAction();
            onEveryFrame?.Invoke();

            // 끝 칸은 앞 칸으로 닿는다.
            Vector2Int end = facing.x > 0 ? RowCell(RowLength - 2) : RowCell(1);
            yield return WalkToCell(end);
            yield return PlayModeTestHelpers.WaitUntil(() => IsRow(isDone), "줄이 끝남: " + kind);
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Ended, _actPoint);
            yield return null;
            yield return null;
        }

        private IEnumerator Ship()
        {
            yield return WalkAndFace(_binFront, Vector2Int.up);
            Assert.AreEqual(ActionKind.Ship, Player.Offer.Kind, "출하 상자의 제안");
            yield return Press();
            yield return PlayModeTestHelpers.WaitUntil(() => Economy.ShippedCount > 0, "출하함");
        }

        // 침대, 잘까요의 확인, 아침의 하루 정리 닫기.
        private IEnumerator SleepInBed()
        {
            yield return Go(HomeId);
            yield return WalkAndFace(_bedSide, Vector2Int.up);
            Assert.AreEqual(ActionKind.Sleep, Player.Offer.Kind, "침대의 제안");
            int day = Cycle.Day;
            yield return Press();
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잘지 묻는 창이 뜸");
            yield return null;
            yield return Tap(CenterOnScreen(ButtonNamed(SleepConfirm, PrimaryButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == day + 1, "다음 날이 됨");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen || !Cycle.IsBusy, "아침이 됨");
            if (SummaryPanel.IsOpen)
            {
                yield return null;
                yield return Tap(CenterOnScreen(ButtonNamed(SummaryPanel, PrimaryButtonName)));
            }

            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy && Player.enabled, "아침에 걸을 수 있음");
        }

        // ------------------------------------------------------------------ 적기

        private void Mark(string part, bool usesClock = true)
        {
            float now = Time.realtimeSinceStartup;
            Write(part, _presses - _markedPresses, now - _markedTime, usesClock);
            _markedTime = now;
            _markedPresses = _presses;
        }

        private void Write(string part, int presses, float seconds, bool usesClock = true)
        {
            string clock = usesClock ? "," + Cycle.Day + "," + Cycle.MinuteOfDay : ",,";
            string line = _route + "," + part + "," + presses + "," + seconds.ToString("F2", CultureInfo.InvariantCulture) + clock;
            File.AppendAllText(_path, line + "\n");
            TestContext.Out.WriteLine(line);
        }

        // ------------------------------------------------------------------ 밭의 줄

        private Vector2Int RowCell(int index)
        {
            return new Vector2Int(_rowStart.x + index, _rowStart.y);
        }

        private bool IsRow(Func<bool, FarmPlot, bool> matches)
        {
            for (int i = 0; i < RowLength; i++)
            {
                bool hasPlot = Farm.TryGetPlot(FarmId, RowCell(i), out FarmPlot plot);
                if (!matches(hasPlot, plot))
                {
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------ 걷기와 누르기

        // 이미 그 지역이면 가지 않는다. 마을과 집은 전부 농장에 붙어 있어 걷는 길은 농장을 지난다.
        private IEnumerator Go(string regionId)
        {
            if (World.CurrentRegion.Id == regionId)
            {
                yield break;
            }

            if (_route == "map")
            {
                yield return TravelByMap(regionId);
                yield break;
            }

            GameObject portal = GameObject.Find(PortalNamePrefix + regionId);
            Assert.IsNotNull(portal, World.CurrentRegion.Id + " 에 " + regionId + " 로 가는 문이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position));
            Assert.AreEqual(regionId, World.CurrentRegion.Id);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy && Player.enabled, "문을 지난 뒤 걸을 수 있음");
        }

        // 지도 버튼과 그 지역의 카드 (누름 둘).
        private IEnumerator TravelByMap(string regionId)
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var map = hud.Find(MapPanelName).GetComponent<MapPanel>();
            yield return Tap(CenterOnScreen((RectTransform)hud.Find(MapButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => map.IsOpen, "지도가 뜸");
            Canvas.ForceUpdateCanvases();
            yield return Tap(CenterOnScreen((RectTransform)CardOf(map, regionId)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == regionId && !Cycle.IsBusy && !World.IsTransitioning, regionId + " 에 도착함");
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
        }

        // 그 칸까지 걷고 그쪽을 본다. 스틱을 밀어 돌면 느린 프레임에 열린 칸으로 넘어간다 (실측).
        private IEnumerator WalkAndFace(Vector2Int cell, Vector2Int facing)
        {
            if (PlayerCell != cell)
            {
                yield return WalkToCell(cell);
            }

            Player.Face(facing);
            yield return null;
            yield return null;
        }

        private IEnumerator Press()
        {
            _presses++;
            yield return TouchActionButton();
        }

        // 화면의 동작 버튼에 손가락을 대고 둔다 (누름 하나).
        private IEnumerator HoldAction()
        {
            _presses++;
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            _actPoint = CenterOnScreen((RectTransform)GameObject.Find(HudCanvasName).transform.Find(ActionButtonName));
            PlayModeTestHelpers.QueueTouch(ControlTouch, ActionFingerId, TouchPhase.Began, _actPoint);
            yield return null;
            yield return null;
        }

        // UI 탭 한 번 (누름 하나).
        private IEnumerator Tap(Vector2 screenPoint)
        {
            _presses++;
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, screenPoint);
            yield return null;
        }

        private static RectTransform ButtonNamed(Component root, string buttonName)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == buttonName)
                {
                    return (RectTransform)button.transform;
                }
            }

            Assert.Fail(root.name + " 아래에 버튼이 없다: " + buttonName);
            return null;
        }

        // 그 지역의 카드: 카드 그림의 이름으로 찾는다 (MapFlowTests 와 같다).
        private static Transform CardOf(MapPanel panel, string regionId)
        {
            Transform window = panel.transform.Find(CardsPath);
            for (int i = 0; i < window.childCount; i++)
            {
                Transform picture = window.GetChild(i).Find(PictureName);
                if (picture != null && picture.TryGetComponent(out Image image) && image.sprite != null
                    && image.sprite.name == MapPicturePrefix + regionId)
                {
                    return window.GetChild(i);
                }
            }

            Assert.Fail("지도에 그 지역의 카드가 없다: " + regionId);
            return null;
        }

        private static Vector2 CenterOnScreen(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }
    }
}
