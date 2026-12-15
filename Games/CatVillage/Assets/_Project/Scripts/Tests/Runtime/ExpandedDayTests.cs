using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭·축사·공방을 끝까지 넓힌 하루를 아침부터 잠까지 실제 조작 (스틱, 동작 버튼, 화면의 버튼) 으로 돌며 마디마다 누른 수와 실제 시간을 잰다 (M11b S17, 기준 7).
    /// 본보기는 DayLoopControlTests (실제 시간) 와 ExpansionReliefTests (밭·축사·공방의 한 바퀴) 다.
    /// 하루 하나에 1–2 분이 걸리므로 환경 변수 CATVILLAGE_MEASURE_DIR 이 있을 때만 돌고, 마디마다의 값을 그 폴더의 day.csv 에 적는다.
    /// </summary>
    public sealed class ExpandedDayTests : SteerTestBase
    {
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "day.csv";
        private const string HomeId = PlayModeTestHelpers.HomeRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string RanchId = PlayModeTestHelpers.RanchRegionId;
        private const string FarmSectionId = "farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string CookingSectionId = "cooking";
        private const string TomatoCropId = "Tomato";
        private const string TomatoSeedsItemId = "TomatoSeeds";
        private const string PortalNamePrefix = "Portal_To";
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string CardsPath = "Content/Window";
        private const string PictureName = "Picture";
        private const string MapPicturePrefix = "SPR_Map_";

        // 하루의 모양: 이름에 든 낱말로 정한다. map 은 지도로, walk 는 문으로 오간다. harvest 는 밭을 거두고 다시 심는 날, hired 는 일꾼 셋 (물, 목장, 공방) 을 둔 날, fed 는 요리를 먹은 날.
        private static readonly string[] s_days =
        {
            "water-map", "water-walk", "water-walk-fed", "water-map-fed", "harvest-map", "harvest-walk", "hired-map", "hired-walk", "hired-harvest-map",
        };

        private static readonly Vector2Int[] s_sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private const int FullLevel = 2;
        private const int AtelierSlots = 4;
        private const int Animals = 8;

        // 여름의 맑은 날. 토마토 (나흘) 가 자란다.
        private const int Today = 31;
        private const int TomatoDays = 4;
        private const int Coins = 5000;
        private const int SeedsNeeded = 48;

        // 기준 7 의 상한.
        private const int MaxRoutinePresses = 45;
        private const float MaxRoutineSeconds = 90f;

        private const float TurnTolerance = 0.05f;
        private const float SettleSeconds = 0.3f;
        private const float LegTimeoutSeconds = 15f;
        private const int MaxPressFrames = 60;

        // 하루 아홉 번 (맥에서 약 9 분).
        private const int MeasureTimeoutMilliseconds = 1800000;

        // 흙의 사각형: 왼쪽 아래 칸과 크기.
        private readonly RectInt _villageField = new RectInt(16, 4, 4, 2);
        private readonly RectInt _farmField = new RectInt(5, 9, 10, 4);

        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _stallFront = new Vector2Int(5, 12);
        private readonly Vector2Int _bin = new Vector2Int(24, 4);

        // 설비마다 서는 쪽 (ExpansionReliefTests 와 같다).
        private readonly Vector2Int[] _stationSides = { Vector2Int.left, Vector2Int.left, Vector2Int.right };

        private int _presses;
        private int _markedPresses;
        private int _routinePresses;
        private float _routineSeconds;
        private float _markedTime;
        private string _path;
        private string _dayName;

        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator Measure_EveryKindOfDay_WritesEveryPart()
        {
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("환경 변수 " + MeasureDirectoryVariable + " 이 없다");
            }

            _path = Path.Combine(directory, MeasureFileName);
            foreach (string dayName in s_days)
            {
                yield return LiveDay(dayName);
            }
        }

        // 하루를 아침부터 잠까지 돈다. 줄 하나: 하루의 이름, 마디, 누름, 실제 시간 (초).
        private IEnumerator LiveDay(string dayName)
        {
            _dayName = dayName;
            _presses = 0;
            bool usesMap = dayName.Contains("map");
            bool isHarvest = dayName.Contains("harvest");
            bool isHired = dayName.Contains("hired");
            yield return LoadDay(isHarvest, isHired, dayName.Contains("fed"));

            float started = Time.realtimeSinceStartup;
            _markedTime = started;
            _markedPresses = 0;

            if (isHired)
            {
                yield return TakeFromBoard();
                Mark("board");
            }

            // 일꾼이 물을 준 날에는 마을에 갈 일이 없다.
            if (isHarvest || !isHired)
            {
                yield return Go(usesMap, VillageId);
                Mark("go-village");
                if (isHarvest)
                {
                    yield return BuySeeds();
                    Mark("shop");
                }

                yield return WorkField(_villageField, isHarvest);
                Mark("village-field");
                yield return Go(usesMap, FarmId);
                Mark("go-farm");
                _routinePresses = -_presses;
                _routineSeconds = -Time.realtimeSinceStartup;
                yield return WorkField(_farmField, isHarvest);
                Mark("farm-field");
            }

            yield return Go(usesMap, RanchId);
            Mark("go-ranch");
            if (!isHired)
            {
                yield return TendAnimals();
                Mark("animals");
            }

            yield return UseStations();
            Mark("atelier");
            _routinePresses += _presses;
            _routineSeconds += Time.realtimeSinceStartup;

            // 돌아오는 길은 언제나 걷는다: 출하 상자가 목장 문과 집 사이에 있다.
            yield return Go(false, FarmId);
            yield return WalkBeside(_bin);
            yield return Press("출하 상자");
            Assert.Greater(Economy.ShippedCount, 0, "출하하지 못했다");
            Mark("ship");
            yield return Go(false, HomeId);
            yield return WalkAndFace(_bedSide, Vector2Int.up);
            yield return Press("침대");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잘지 묻는 창이 뜸");
            yield return null;
            yield return Tap(CenterOnScreen(ButtonNamed(SleepConfirm, PrimaryButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == Today + 1, "다음 날이 됨");
            Mark("sleep");

            // 기준 7 (M11 §1-7): 기본 일과 (밭 40 칸의 물, 동물 여덟, 설비 셋) 가 90 초, 45 누름 안이다. 하루 전체는 적기만 한다.
            if (!isHarvest && !isHired)
            {
                Assert.LessOrEqual(_routinePresses, MaxRoutinePresses, dayName + ": 기본 일과의 누름");
                Assert.LessOrEqual(_routineSeconds, MaxRoutineSeconds, dayName + ": 기본 일과의 시간");
            }

            File.AppendAllText(
                _path, dayName + ",total," + _presses + "," + (Time.realtimeSinceStartup - started).ToString("F2") + "\n");
        }

        private IEnumerator LoadDay(bool isHarvest, bool isHired, bool isFed)
        {
            var plots = new List<string>();
            AddPlots(plots, VillageId, _villageField, isHarvest, isHired);
            AddPlots(plots, FarmId, _farmField, isHarvest, isHired);
            var animals = new string[Animals];
            for (int i = 0; i < Animals; i++)
            {
                animals[i] = PlayModeTestHelpers.RanchAnimalJson(isHired ? Today : Today - 1, 0, 0);
            }

            // 손으로 한 날은 설비 셋이 다 됐다. 일꾼을 둔 날은 치즈 통과 절임 항아리를 일꾼이 아침에 다시 채웠고 숙성 선반만 남았다.
            var slots = new List<string>();
            for (int i = 0; i < AtelierSlots; i++)
            {
                int loaded = isHired ? Today + 1 : Today;
                slots.Add(PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, loaded));
                slots.Add(PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, loaded));
                slots.Add(PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, Today));
            }

            string[] crate = isHired
                ? new[]
                {
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, AtelierSlots),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PickledEggItemId, AtelierSlots),
                }
                : new string[0];
            yield return LoadWork(
                false, HomeId, _bedSide, Today,
                PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)),
                PlayModeTestHelpers.EconomyJson(Coins), null, PlayModeTestHelpers.WorkJson(null, crate),
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(1),
                FarmSectionId, PlayModeTestHelpers.FarmLevelJson(FullLevel, 0, plots.ToArray()),
                RanchSectionId, PlayModeTestHelpers.RanchLevelJson(FullLevel, animals),
                PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.AtelierJson(FullLevel, slots.ToArray()),
                CookingSectionId, PlayModeTestHelpers.CookingJson(isFed ? Today : 0));
            Assert.AreEqual(
                new Vector3Int(FullLevel, FullLevel, FullLevel), new Vector3Int(Farm.Level, Ranch.Level, Atelier.Level), "전제: 끝 단계");
            Assert.AreEqual(isFed ? PlayModeTestHelpers.FedSpeedMultiplier : 1f, Mover.SpeedMultiplier, "전제: 걸음의 배수");
        }

        private static void AddPlots(List<string> plots, string regionId, RectInt field, bool isHarvest, bool isWatered)
        {
            foreach (Vector2Int cell in field.allPositionsWithin)
            {
                plots.Add(PlayModeTestHelpers.PlotJson(
                    regionId, cell.x, cell.y, TomatoCropId, isHarvest ? TomatoDays : 1, isWatered && !isHarvest ? 1 : 0));
            }
        }

        private void Mark(string part)
        {
            float now = Time.realtimeSinceStartup;
            File.AppendAllText(_path, _dayName + "," + part + "," + (_presses - _markedPresses) + "," + (now - _markedTime).ToString("F2") + "\n");
            _markedTime = now;
            _markedPresses = _presses;
        }

        // ------------------------------------------------------------------ 마디

        // 일꾼 게시판: 열기, 전부 받기, 닫기 (누름 셋).
        private IEnumerator TakeFromBoard()
        {
            yield return WalkAndFace(_boardFront, Vector2Int.up);
            yield return Press("일꾼 게시판");
            yield return PlayModeTestHelpers.WaitUntil(() => WorkWindow.IsOpen, "일꾼 창이 뜸");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return null;
            yield return Tap(CenterOnScreen(ButtonNamed(WorkWindow, TakeButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => Work.CrateCount == 0, "받는 상자를 비움");
            yield return Tap(CenterOnScreen(ButtonNamed(WorkWindow, CloseButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "일꾼 창을 닫음");
        }

        // 씨앗 가게: 열기, 열 개씩 다섯 번, 닫기 (누름 일곱).
        private IEnumerator BuySeeds()
        {
            yield return WalkAndFace(_stallFront, Vector2Int.up);
            yield return Press("씨앗 가게");
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "가게 창이 뜸");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            int row = FindSeedRow();
            while (Bag.CountOf(TomatoSeedsItemId) < SeedsNeeded)
            {
                int before = Bag.CountOf(TomatoSeedsItemId);
                yield return Tap(CenterOnScreen((RectTransform)ShopRow(row).Find(BuyManyButtonName)));
                yield return null;
                Assert.Greater(Bag.CountOf(TomatoSeedsItemId), before, "씨앗을 사지 못했다");
            }

            yield return Tap(CenterOnScreen(ButtonNamed(Shop, CloseButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "가게를 닫음");
        }

        private int FindSeedRow()
        {
            for (int row = 0; row < Shop.RowCount; row++)
            {
                if (Shop.GetRowItemId(row) == TomatoSeedsItemId)
                {
                    return row;
                }
            }

            Assert.Fail("가게에 토마토 씨앗이 없다");
            return 0;
        }

        // 자라는 날은 물 한 바퀴. 거두는 날은 거두기, 심기, 물의 세 바퀴 (한 바퀴에 누름 하나) 와 씨앗 고르기 (둘).
        private IEnumerator WorkField(RectInt field, bool isHarvest)
        {
            string regionId = World.CurrentRegion.Id;
            if (isHarvest)
            {
                yield return HoldLap(field, ActionKind.Harvest);
                if (Bag.SelectedItem == null || Bag.SelectedItem.Id != TomatoSeedsItemId)
                {
                    yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
                    yield return null;
                    int slot = SlotOf(TomatoSeedsItemId);
                    yield return Tap(PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(slot)));
                    yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == slot, "씨앗 칸을 고름");
                }

                yield return HoldLap(field, ActionKind.Plant);
            }

            yield return HoldLap(field, ActionKind.Water);
            foreach (Vector2Int cell in field.allPositionsWithin)
            {
                Assert.IsTrue(Farm.TryGetPlot(regionId, cell, out FarmPlot plot) && plot.HasCrop && plot.IsWatered, "일이 남은 칸: " + cell);
            }
        }

        // 가까운 쪽의 위나 아래 모서리에서 동작 버튼을 쥔 채 지그재그로 끝까지 걷는다 (누름 하나).
        private IEnumerator HoldLap(RectInt field, ActionKind kind)
        {
            bool isLeft = Math.Abs(PlayerCell.x - field.xMin) <= Math.Abs(PlayerCell.x - (field.xMax - 1));
            bool isTop = Math.Abs(PlayerCell.y - (field.yMax - 1)) <= Math.Abs(PlayerCell.y - field.yMin);
            var corner = new Vector2Int(isLeft ? field.xMin : field.xMax - 1, isTop ? field.yMax - 1 : field.yMin);
            if (PlayerCell != corner)
            {
                yield return WalkToCell(corner);
            }

            yield return Nudge(isLeft ? Vector2Int.right : Vector2Int.left);
            Assert.AreEqual(kind, Player.Offer.Kind, "밭 한 바퀴의 첫 칸의 제안: " + PlayerCell);
            yield return HoldActUntilActed("밭 " + kind);

            Vector2Int from = corner;
            int rowStep = isTop ? -1 : 1;
            for (int i = 0; i < field.height; i++)
            {
                var end = new Vector2Int(from.x == field.xMin ? field.xMax - 1 : field.xMin, from.y);
                yield return SteerTo(from, end);
                from = end;
                if (i < field.height - 1)
                {
                    var down = new Vector2Int(from.x, from.y + rowStep);
                    yield return SteerTo(from, down);
                    from = down;
                }
            }

            // 마지막 칸의 일이 끝나야 손을 뗀다.
            ReleaseStick();
            string regionId = World.CurrentRegion.Id;
            yield return PlayModeTestHelpers.WaitUntil(() => IsLapDone(regionId, field, kind), "밭 한 바퀴가 끝남: " + kind);
            ReleaseAct();
            yield return null;
            yield return null;
        }

        private bool IsLapDone(string regionId, RectInt field, ActionKind kind)
        {
            foreach (Vector2Int cell in field.allPositionsWithin)
            {
                bool hasCrop = Farm.TryGetPlot(regionId, cell, out FarmPlot plot) && plot.HasCrop;
                bool isDone = kind == ActionKind.Harvest ? !hasCrop : kind == ActionKind.Plant ? hasCrop : hasCrop && plot.IsWatered;
                if (!isDone)
                {
                    return false;
                }
            }

            return true;
        }

        // 가까운 것부터 걸어가 돌보고 줍는다 (한 마리에 누름 둘).
        private IEnumerator TendAnimals()
        {
            Region region = World.CurrentRegion;
            var targets = new List<Interactable>();
            for (int i = 0; i < Animals; i++)
            {
                Assert.IsTrue(Ranch.HasProduct(i), "전제: 산출물이 놓여 있다: " + i);
                targets.Add(AnimalObject(i));
                targets.Add(ProductObject(i));
            }

            while (targets.Count > 0)
            {
                int best = 0;
                int bestLength = int.MaxValue;
                for (int i = 0; i < targets.Count; i++)
                {
                    int length = StandLength(region.WorldToCell(targets[i].transform.position), out Vector2Int _);
                    if (length < bestLength)
                    {
                        best = i;
                        bestLength = length;
                    }
                }

                Interactable target = targets[best];
                targets.RemoveAt(best);
                yield return WalkBeside(region.WorldToCell(target.transform.position));
                Assert.AreSame(target, Player.Offer.Target, "그 옆에 섰는데 제안이 그것이 아니다: " + target.name);
                yield return Press(target.name);
            }

            for (int i = 0; i < Animals; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i) && !Ranch.HasProduct(i), "일이 남은 동물: " + i);
            }
        }

        // 설비마다 할 일이 없어질 때까지: 꺼내기 하나, 넣기 넷.
        private IEnumerator UseStations()
        {
            Region region = World.CurrentRegion;
            StationProp[] props = Atelier.GetComponentsInChildren<StationProp>(true);
            for (int station = 0; station < Atelier.StationCount; station++)
            {
                if (Atelier.CountReady(station) == 0 && Atelier.CountFree(station) == 0)
                {
                    continue;
                }

                Vector2Int cell = region.WorldToCell(props[station].transform.position);
                yield return WalkAndFace(cell + _stationSides[station], -_stationSides[station]);
                Assert.AreSame(props[station], Player.Offer.Target, "그 옆에 섰는데 제안이 그 설비가 아니다: " + station);
                while (Atelier.CountReady(station) > 0 || Atelier.CountFree(station) > 0)
                {
                    yield return Press(props[station].name);
                }
            }
        }

        // ------------------------------------------------------------------ 걷기와 누르기

        private IEnumerator Go(bool usesMap, string regionId)
        {
            if (usesMap)
            {
                yield return TravelByMap(regionId);
                yield break;
            }

            // 마을, 집, 목장은 전부 농장에 붙어 있다. 농장이 아닌 곳 사이는 농장을 지난다.
            if (World.CurrentRegion.Id != FarmId && regionId != FarmId)
            {
                yield return WalkThrough(FarmId);
            }

            yield return WalkThrough(regionId);
        }

        private IEnumerator WalkThrough(string regionId)
        {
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

        private IEnumerator WalkBeside(Vector2Int cell)
        {
            int length = StandLength(cell, out Vector2Int stand);
            Assert.Less(length, int.MaxValue, "걸어 닿지 못한다: " + cell);
            yield return WalkAndFace(stand, cell - stand);
        }

        // 그 칸의 옆 가운데 걸어 닿는 길이 가장 짧은 자리와 그 길이.
        private int StandLength(Vector2Int cell, out Vector2Int stand)
        {
            Region region = World.CurrentRegion;
            int best = int.MaxValue;
            stand = default;
            for (int side = 0; side < s_sides.Length; side++)
            {
                Vector2Int beside = cell + s_sides[side];
                List<Vector2Int> path = region.WalkGrid.IsWalkable(beside) ? FindCellPath(region, PlayerCell, beside) : null;
                if (path != null && path.Count < best)
                {
                    best = path.Count;
                    stand = beside;
                }
            }

            return best;
        }

        private IEnumerator WalkAndFace(Vector2Int cell, Vector2Int facing)
        {
            if (PlayerCell != cell)
            {
                yield return WalkToCell(cell);
            }

            yield return Nudge(facing);
        }

        // 스틱을 살짝 밀어 그쪽을 본다.
        private IEnumerator Nudge(Vector2Int facing)
        {
            HoldStick(facing);
            yield return null;
            yield return null;
            ReleaseStick();
            yield return null;
            yield return null;
        }

        // from 에서 to 로 곧게 걷는다 (동작 버튼은 쥔 채다).
        private IEnumerator SteerTo(Vector2Int from, Vector2Int to)
        {
            Vector2 step = ((Vector2)(to - from)).normalized;
            Vector2 target = World.CurrentRegion.CellToWorld(to);
            float deadline = Time.realtimeSinceStartup + LegTimeoutSeconds;
            while (Vector2.Dot(target - (Vector2)Player.transform.position, step) > TurnTolerance)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, from + " → " + to + " 에 닿지 못했다 (지금 " + PlayerCell + ")");
                HoldStick(step);
                yield return null;
            }
        }

        // 동작 버튼을 한 번 눌렀다 뗀다 (누름 하나).
        private IEnumerator Press(string what)
        {
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return HoldActUntilActed(what);
            ReleaseAct();
            yield return null;
            yield return null;
        }

        private IEnumerator HoldActUntilActed(string what)
        {
            int acts = Player.ActCount;
            _presses++;
            HoldAct();
            int frames = 0;
            while (Player.ActCount == acts)
            {
                yield return null;
                Assert.Less(frames++, MaxPressFrames, "누름이 받아들여지지 않았다: " + what);
            }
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
