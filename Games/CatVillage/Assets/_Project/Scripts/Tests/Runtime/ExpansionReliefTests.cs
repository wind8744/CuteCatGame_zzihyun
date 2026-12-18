using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 넓힌 밭과 축사의 한 바퀴를 실제 조작으로 돌며 누른 수와 걸린 게임 시간을 잰다 (M11 S8, 설계 §2.2 "덜어 주는 것").
    /// 밭: 심은 밭 전체를 동작 버튼을 쥔 채 지그재그로 걸어 물을 준다 (넓히기 전 18 칸, 다 넓힌 40 칸). 누름은 한 번이고, 설계는 40 칸에 약 12 초다.
    /// 축사: 있는 동물을 한 마리씩 돌보고 산출물을 줍는다 (넓히기 전 3 마리, 다 넓힌 8 마리). 가까운 것부터 걸어가는 길이고 돌봄과 줍기가 한 번씩의 누름이다.
    /// 공방 (M11b S11, S18): 끝 단계의 설비 셋에서 다 된 것을 꺼내고 빈 칸을 다 채운다. 설비마다 꺼내기 한 번과 넣기 한 번 (쥐고 있으면 빈 칸이 찰 때까지 이어 넣는다) 이고,
    /// 밭·축사와 합친 누름이 기준 안인지 본다.
    /// 시간은 60 fps 로 고정한 게임 시간이다 (배치 모드의 프레임 속도에 기대지 않는다). 잰 수는 결과 파일의 출력에 남는다.
    /// </summary>
    public sealed class ExpansionReliefTests : SteerTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string CatnipCropId = "Catnip";

        private const float FrameSeconds = 1f / 60f;
        private const int NothingHarvested = 0;
        private const int FirstDay = 1;
        private const int StartDay = 2;

        // 밭: 처음의 흙은 x 5–10, y 10–12 (18 칸), 다 넓히면 x 5–14, y 9–12 (40 칸).
        private const int FieldMinX = 5;
        private const int BaseMaxX = 10;
        private const int FullMaxX = 14;
        private const int BaseMinY = 10;
        private const int FullMinY = 9;
        private const int FieldMaxY = 12;
        private const int BaseLevel = 0;
        private const int FullLevel = 2;
        private const int BaseCells = 18;
        private const int FullCells = 40;

        // 설계의 40 칸 물 한 바퀴 (초). 걸음은 초당 4 칸이라 줄 넷과 꺾임 셋 (39 칸의 걸음) 이 9.75 초다.
        private const float DesignFullLapSeconds = 12f;

        // 지그재그 한 다리에서 칸 가운데에 닿았다고 보는 남은 거리 (월드) 와 한 다리의 프레임 상한.
        private const float TurnTolerance = 0.05f;
        private const int MaxLegFrames = 600;

        // 마지막 칸의 일이 끝나기를 기다리는 게임 시간 (초).
        private const float SettleSeconds = 0.5f;

        // 축사: 처음 셋, 다 넓히면 여덟. 한 마리에 누름 둘 (돌봄, 줍기).
        private const int BaseAnimals = 3;
        private const int FullAnimals = 8;
        private const int PressesPerAnimal = 2;
        private const int MaxPressFrames = 30;

        // 여덟 마리의 한 바퀴가 세 마리의 한 바퀴보다 마리당으로 이만큼 넘게 길어지면 안 된다 (자리가 흩어졌다는 뜻이다).
        private const float PerAnimalSlack = 1.15f;

        // 공방: 끝 단계의 설비 셋에 칸이 넷씩. 넓힌 하루의 누름의 기준 (M11 §1-7) 과, 설비 셋을 도는 시간의 상한 (초. 걷는 길은 여덟 칸 남짓이다).
        private const int AtelierStations = 3;
        private const int AtelierSlots = 4;
        private const int DayPressBudget = 45;
        private const int PressesPerStation = 2;
        private const float AtelierLapLimitSeconds = 20f;

        private static readonly Vector2Int[] s_sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        // 공방의 길: 치즈 통 (왼쪽에 선다), 절임 항아리 (왼쪽), 숙성 선반 (오른쪽: 치즈 통과의 사이). 설비의 번호와 서는 쪽.
        private readonly int[] _atelierOrder = { 0, 1, 2 };
        private readonly Vector2Int[] _atelierStandSides = { Vector2Int.left, Vector2Int.left, Vector2Int.right };
        private readonly Vector2Int _atelierStart = new Vector2Int(11, 6);

        // 목장에 들어서는 자리 쪽 (표지판 왼쪽).
        private readonly Vector2Int _ranchStart = new Vector2Int(10, 11);

        private float _lapSeconds;
        private int _lapPresses;

        // 고양이가 한 칸을 걷는 게임 시간 (초). 밭의 한 바퀴를 재는 동안 실제 걸음에서 얻는다.
        private float _secondsPerCell;

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator WaterLap_WholeField_IsOnePressAndFullFieldFitsTheDesign()
        {
            yield return WaterLap(BaseLevel, BaseMaxX, BaseMinY, BaseCells);
            float baseSeconds = _lapSeconds;
            int basePresses = _lapPresses;
            yield return WaterLap(FullLevel, FullMaxX, FullMinY, FullCells);
            float fullSeconds = _lapSeconds;
            int fullPresses = _lapPresses;

            TestContext.Out.WriteLine(
                "물 한 바퀴: " + BaseCells + " 칸 " + baseSeconds.ToString("F2") + " 초 (칸당 " + (baseSeconds / BaseCells).ToString("F3")
                + "), " + FullCells + " 칸 " + fullSeconds.ToString("F2") + " 초 (칸당 " + (fullSeconds / FullCells).ToString("F3")
                + "), 누름 " + basePresses + " / " + fullPresses + " (설계 " + DesignFullLapSeconds.ToString("F0") + " 초)");
            Assert.AreEqual(1, basePresses, "처음의 밭: 누름은 한 번이다");
            Assert.AreEqual(1, fullPresses, "다 넓힌 밭: 누름은 한 번이다");
            Assert.LessOrEqual(fullSeconds, DesignFullLapSeconds, "다 넓힌 밭의 물 한 바퀴가 설계보다 길다");

            // 어느 밭이든 한 칸의 물은 한 칸의 걸음보다 길지 않다: 멈춰 서는 칸이 없고, 넓힌 밭의 모양이 헛걸음을 만들지 않는다.
            Assert.LessOrEqual(baseSeconds, BaseCells * _secondsPerCell, "처음의 밭: 칸당 시간이 한 칸의 걸음보다 길다");
            Assert.LessOrEqual(fullSeconds, FullCells * _secondsPerCell, "다 넓힌 밭: 칸당 시간이 한 칸의 걸음보다 길다");
        }

        [UnityTest]
        public IEnumerator RanchLap_EveryAnimal_CostsTwoPressesEachAndTheFullBarnDoesNotSprawl()
        {
            yield return RanchLap(BaseLevel, BaseAnimals);
            float baseSeconds = _lapSeconds;
            int basePresses = _lapPresses;
            yield return RanchLap(FullLevel, FullAnimals);
            float fullSeconds = _lapSeconds;
            int fullPresses = _lapPresses;

            TestContext.Out.WriteLine(
                "축사 한 바퀴: " + BaseAnimals + " 마리 " + baseSeconds.ToString("F2") + " 초 (마리당 "
                + (baseSeconds / BaseAnimals).ToString("F2") + "), " + FullAnimals + " 마리 " + fullSeconds.ToString("F2") + " 초 (마리당 "
                + (fullSeconds / FullAnimals).ToString("F2") + "), 누름 " + basePresses + " / " + fullPresses);
            Assert.AreEqual(BaseAnimals * PressesPerAnimal, basePresses, "처음의 축사의 누름");
            Assert.AreEqual(FullAnimals * PressesPerAnimal, fullPresses, "다 넓힌 축사의 누름");
            Assert.LessOrEqual(
                fullSeconds / FullAnimals, baseSeconds / BaseAnimals * PerAnimalSlack, "다 넓힌 축사의 마리당 시간이 처음보다 길다 (자리가 흩어졌다)");
        }

        [UnityTest]
        public IEnumerator AtelierLap_FullWorkshop_FitsThePressBudgetOfAnExpandedDay()
        {
            // 끝 단계의 가득한 날: 설비 셋의 칸 넷이 전부 다 됐고, 가방에 우유 넷과 달걀 넷이 있다. 치즈 통에서 꺼낸 치즈 넷이 숙성 선반의 재료다.
            // 설비마다 꺼내기 한 번 (전부 꺼낸다) 과, 쥐고 있는 넣기 한 번 (칸 넷에 이어 넣는다) 이다.
            var slots = new List<string>();
            string[] stationIds = { "CheeseVat", "PickleJar", "AgingShelf" };
            string[] productIds =
            {
                PlayModeTestHelpers.CheeseItemId, PlayModeTestHelpers.PickledEggItemId, PlayModeTestHelpers.AgedCheeseItemId,
            };
            for (int station = 0; station < AtelierStations; station++)
            {
                for (int i = 0; i < AtelierSlots; i++)
                {
                    slots.Add(PlayModeTestHelpers.AtelierSlotJson(stationIds[station], productIds[station], FirstDay));
                }
            }

            yield return LoadWild(
                false, PlayModeTestHelpers.RanchRegionId, _atelierStart, StartDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, AtelierSlots),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, AtelierSlots)),
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.AtelierJson(FullLevel, slots.ToArray()));
            Assert.AreEqual(FullLevel, Atelier.Level, "전제: 끝 단계의 공방");
            Region region = World.CurrentRegion;
            StationProp[] props = Atelier.GetComponentsInChildren<StationProp>(true);
            Assert.AreEqual(AtelierStations, props.Length);

            // 걷는 순서: 치즈 통 (꺼내고 넣는다), 절임 항아리, 숙성 선반 (치즈 통의 치즈를 올린다). 설비마다 왼쪽이나 오른쪽에 서서 마주 본다.
            Time.captureDeltaTime = FrameSeconds;
            int presses = 0;
            float started = Time.time;
            for (int order = 0; order < AtelierStations; order++)
            {
                int station = _atelierOrder[order];
                StationProp prop = props[station];
                Vector2Int cell = region.WorldToCell(prop.transform.position);
                Vector2Int stand = cell + _atelierStandSides[order];
                if (PlayerCell != stand)
                {
                    yield return WalkToCell(stand);
                }

                Player.Steer(Vector2.zero);
                Player.Face(cell - stand);
                yield return null;
                Assert.AreSame(prop, Player.PickOffer().Target, "그 옆에 섰는데 제안이 그 설비가 아니다: " + prop.name);

                // 꺼내기 한 번: 다 된 것을 전부 꺼내고 손을 뗀다.
                Assert.AreEqual(ActionKind.Collect, Atelier.GetAction(station), "전제: 다 된 것이 있다: " + prop.name);
                int acts = Player.ActCount;
                HoldAct();
                presses++;
                int frames = 0;
                while (Player.ActCount == acts)
                {
                    yield return null;
                    Assert.Less(frames++, MaxPressFrames, "누름이 받아들여지지 않았다: " + prop.name);
                }

                ReleaseAct();

                // 넣기 한 번: 꺼낸 누름에서 손을 떼고 틈이 지나면 넣기가 뜬다. 누르고 쥐고 있으면 빈 칸이 찰 때까지 이어 넣는다.
                yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Load, "꺼낸 뒤에 넣기가 뜸: " + prop.name);
                HoldAct();
                presses++;
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Atelier.GetAction(station) != ActionKind.Load, "쥐고 있는 동안 빈 칸이 다 참: " + prop.name);
                ReleaseAct();
                yield return null;
                yield return null;
            }

            float seconds = Time.time - started;
            Time.captureDeltaTime = 0f;
            int expected = AtelierStations * PressesPerStation;
            int dayPresses = 1 + FullAnimals * PressesPerAnimal + presses;
            TestContext.Out.WriteLine(
                "공방 한 바퀴 (끝 단계, 칸 열둘이 다 된 날): 누름 " + presses + ", " + seconds.ToString("F2") + " 초. 넓힌 하루의 누름: 물 1 + 동물 "
                + (FullAnimals * PressesPerAnimal) + " + 공방 " + presses + " = " + dayPresses + " (기준 " + DayPressBudget + ")");
            Assert.AreEqual(expected, presses, "설비마다 꺼내기 한 번과 쥐고 있는 넣기 한 번");
            for (int station = 0; station < AtelierStations; station++)
            {
                Assert.AreEqual(0, Atelier.CountReady(station), "꺼내지 않은 설비: " + station);
                Assert.AreEqual(AtelierSlots, Atelier.CountFilled(station), "다 채우지 않은 설비: " + station);
            }

            Assert.AreEqual(AtelierSlots, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId));
            Assert.AreEqual(AtelierSlots, Bag.CountOf(PlayModeTestHelpers.AgedCheeseItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 기준 7 (M11 §1-7): 넓힌 하루의 기본 일과가 45 누름 안이다. 누른 채 이어 넣기 (S18) 로 공방의 몫이 15 에서 6 으로 줄었다.
            Assert.LessOrEqual(dayPresses, DayPressBudget, "넓힌 하루의 누름이 기준을 넘는다");
            Assert.LessOrEqual(seconds, AtelierLapLimitSeconds, "공방 한 바퀴가 너무 길다 (설비가 흩어졌다)");
        }

        // ---- 밭 ----

        // 그 단계의 밭 전체에 갓 심은 작물을 두고, 왼쪽 위 칸에서 동작 버튼을 쥔 채 지그재그로 끝까지 걷는다. 걸린 게임 시간과 누른 수를 남긴다.
        private IEnumerator WaterLap(int level, int maxX, int minY, int cellCount)
        {
            var plots = new List<string>();
            for (int y = minY; y <= FieldMaxY; y++)
            {
                for (int x = FieldMinX; x <= maxX; x++)
                {
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmRegionId, x, y, CatnipCropId, 0, 0));
                }
            }

            Assert.AreEqual(cellCount, plots.Count, "전제: 밭의 칸 수");
            var start = new Vector2Int(FieldMinX, FieldMaxY);
            yield return LoadWild(
                false, FarmRegionId, start, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                FarmSectionId, PlayModeTestHelpers.FarmLevelJson(level, NothingHarvested, plots.ToArray()));
            Assert.AreEqual(level, Farm.Level, "전제: 밭의 단계");
            yield return Face(start, Vector2Int.right);
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "전제: 심은 칸은 물");

            // 줄마다 끝까지 간 뒤 한 칸 내려와 되돌아간다.
            var turns = new List<Vector2Int>();
            bool isRightward = true;
            for (int y = FieldMaxY; y >= minY; y--)
            {
                turns.Add(new Vector2Int(isRightward ? maxX : FieldMinX, y));
                if (y > minY)
                {
                    turns.Add(new Vector2Int(isRightward ? maxX : FieldMinX, y - 1));
                }

                isRightward = !isRightward;
            }

            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            Region region = World.CurrentRegion;
            float cellWorld = region.CellToWorld(Vector2Int.right).x - region.CellToWorld(Vector2Int.zero).x;
            _secondsPerCell = cellWorld / (Mover.StepLength / Time.deltaTime);
            int acts = Player.ActCount;
            float started = Time.time;
            Vector2Int from = start;
            for (int i = 0; i < turns.Count; i++)
            {
                yield return HoldActToward(from, turns[i]);
                from = turns[i];
            }

            _lapSeconds = Time.time - started;
            InputSystem.QueueStateEvent(Pad, new GamepadState());
            yield return null;
            float end = Time.time + SettleSeconds;
            yield return PlayModeTestHelpers.WaitUntil(() => Time.time >= end, "마지막 칸의 일이 끝남");
            Time.captureDeltaTime = 0f;
            _lapPresses = Player.ActCount - acts;

            string missed = string.Empty;
            for (int y = minY; y <= FieldMaxY; y++)
            {
                for (int x = FieldMinX; x <= maxX; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!Farm.TryGetPlot(FarmRegionId, cell, out FarmPlot plot) || !plot.IsWatered)
                    {
                        missed += " " + cell;
                    }
                }
            }

            Assert.IsEmpty(missed, "물을 빠뜨린 칸 (" + cellCount + " 칸의 밭):" + missed);
        }

        // 버튼을 쥔 채 from 에서 to 로 곧게 걷는다 (한 축만). to 칸 가운데에 닿으면 돌아온다 (버튼은 계속 쥔다).
        private IEnumerator HoldActToward(Vector2Int from, Vector2Int to)
        {
            var step = new Vector2Int(Math.Sign(to.x - from.x), Math.Sign(to.y - from.y));
            Vector3 target = World.CurrentRegion.CellToWorld(to);
            var stick = new Vector2(step.x, step.y);
            int frames = 0;
            while (Vector3.Dot(target - Player.transform.position, stick) > TurnTolerance)
            {
                Assert.Less(frames++, MaxLegFrames, from + " → " + to + " 에 닿지 못했다 (지금 " + PlayerCell + ")");
                InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = stick }.WithButton(GamepadButton.South));
                yield return null;
            }
        }

        private IEnumerator Face(Vector2Int stand, Vector2Int facing)
        {
            StandAt(stand);
            Player.Steer(Vector2.zero);
            Player.Steer(facing);
            Player.Steer(Vector2.zero);
            StandAt(stand);
            yield return null;
            yield return null;
        }

        // ---- 축사 ----

        // 그 단계의 축사에서, 있는 동물을 전부 어제 돌본 날 (산출물이 다 놓여 있다) 에 가까운 것부터 걸어가 돌보고 줍는다.
        private IEnumerator RanchLap(int level, int animalCount)
        {
            var animals = new string[animalCount];
            for (int i = 0; i < animalCount; i++)
            {
                animals[i] = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            }

            yield return LoadWild(
                false, PlayModeTestHelpers.RanchRegionId, _ranchStart, StartDay, SeededMinute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchLevelJson(level, animals));
            Assert.AreEqual(animalCount, Ranch.AnimalCount, "전제: 동물의 수");
            Region region = World.CurrentRegion;

            // 할 일: 동물마다 돌봄 하나와 줍기 하나.
            var targets = new List<Interactable>();
            for (int i = 0; i < animalCount; i++)
            {
                Assert.IsTrue(Ranch.HasProduct(i), "전제: 산출물이 놓여 있다: " + i);
                targets.Add(AnimalObject(i));
                targets.Add(ProductObject(i));
            }

            Time.captureDeltaTime = FrameSeconds;
            int presses = 0;
            float started = Time.time;
            while (targets.Count > 0)
            {
                // 지금 자리에서 걸어 닿는 길이 가장 짧은 것 (그 옆 칸에 선다).
                int best = -1;
                int bestLength = int.MaxValue;
                Vector2Int bestStand = default;
                for (int i = 0; i < targets.Count; i++)
                {
                    Vector2Int cell = region.WorldToCell(targets[i].transform.position);
                    for (int side = 0; side < s_sides.Length; side++)
                    {
                        Vector2Int stand = cell + s_sides[side];
                        if (!region.WalkGrid.IsWalkable(stand))
                        {
                            continue;
                        }

                        List<Vector2Int> path = FindCellPath(region, PlayerCell, stand);
                        if (path != null && path.Count < bestLength)
                        {
                            best = i;
                            bestLength = path.Count;
                            bestStand = stand;
                        }
                    }
                }

                Assert.GreaterOrEqual(best, 0, "걸어 닿는 할 일이 없다 (남은 " + targets.Count + ")");
                Interactable target = targets[best];
                targets.RemoveAt(best);
                Vector2Int targetCell = region.WorldToCell(target.transform.position);
                if (PlayerCell != bestStand)
                {
                    yield return WalkToCell(bestStand);
                }

                // 그쪽으로 스틱을 살짝 밀어 본다 (막힌 칸이라 걷지 않고 방향만 바뀐다).
                Player.Steer(Vector2.zero);
                Player.Face(targetCell - bestStand);
                yield return null;
                Assert.AreSame(target, Player.PickOffer().Target, "그 옆에 섰는데 제안이 그것이 아니다: " + target.name + " " + targetCell);

                int acts = Player.ActCount;
                HoldAct();
                presses++;
                int frames = 0;
                while (Player.ActCount == acts)
                {
                    yield return null;
                    Assert.Less(frames++, MaxPressFrames, "누름이 받아들여지지 않았다: " + target.name);
                }

                ReleaseAct();
                yield return null;
            }

            _lapSeconds = Time.time - started;
            _lapPresses = presses;
            Time.captureDeltaTime = 0f;
            for (int i = 0; i < animalCount; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i), "돌보지 않은 동물: " + i);
                Assert.IsFalse(Ranch.HasProduct(i), "줍지 않은 산출물: " + i);
            }
        }
    }
}
