using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 동작 버튼의 대상과 동작 (M10d S2):
    /// 모든 지역의 모든 대상이 정면 칸에서 제안된다 (전수), 좁은 곳 다섯의 표, 무작위 걷기 2000 프레임 동안 누른 결과 = 직전 표시(제안·버튼 그림·꺾쇠, 바뀐 밭 칸),
    /// 스페이스가 버튼과 같다, 시스템마다 동작 버튼 한 번의 일, 버튼 그림과 대상 표시, 제안 고르기와 표시의 할당 0.
    /// </summary>
    public sealed class ActionOfferTests : SteerTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string IconChildName = "Icon";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string EmptyPawSpriteName = "SPR_Action_PawEmpty";
        private const string DiscChildName = "Picture";
        private const string HoeSpriteName = "SPR_Action_Hoe";
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;
        private const int RanchDay = 2;
        private const string IdleDiscSpriteName = "SPR_UI_HudDiscIdle";
        private const string ActiveDiscSpriteName = "SPR_UI_HudDisc";
        private const float PicturePaddingAtLeast = 0.1f;
        private const float AreaTolerance = 0.0001f;

        // 무작위 걷기: 프레임 수, 한 프레임의 고정 시간(배치 모드는 초당 수천 프레임이라 걷기가 보이게 고정한다), 누를 확률, 한 방향을 미는 프레임.
        private const int WalkFrames = 2000;
        private const float WalkFrameSeconds = 1f / 30f;
        private const double PressChance = 0.25;
        private const double SlotChangeChance = 0.25;
        private const int MinSegmentFrames = 4;
        private const int MaxSegmentFrames = 40;
        private const int WalkSeed = 20261214;
        private const int MinActs = 30;
        private const int MinActedKinds = 3;
        private const int MaxLockedFrames = 600;

        // 무작위 걷기의 울타리 (Farm): 흙(5–10, 10–12)과 그 둘레 한 칸. 큰길·포털·문·출하 상자는 뺀다 (낚시는 SpaceKey 시험이 본다).
        // 고르는 칸은 앞 네 칸(StarterInventoryJson 의 빈 칸 둘과 씨앗 둘)이라 갈기·심기·물이 섞인다 (M11 S6: 빈손이 괭이·물뿌리개를 대신한다).
        private const int StarterSlotCount = 4;
        private const int WalkMinX = 4;
        private const int WalkMaxX = 11;
        private const int WalkMinY = 9;
        private const int WalkMaxY = 13;
        private const int FenceCellCount = (WalkMaxX - WalkMinX + 1) * (WalkMaxY - WalkMinY + 1);

        // 밭 칸 상태를 수 하나로 담는 비트.
        private const int PlotBit = 1;
        private const int CropBit = 2;
        private const int WaterBit = 4;
        private const int GrowthShift = 3;

        // 보인 일이 누른 프레임에 거절되어도 되는 수. 표시와 실행 사이 한 프레임에 그 칸이 바뀌는 길은 늦은 심기 하나뿐이다.
        private const int MaxRefused = 2;

        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private static readonly Vector2[] WalkInputs =
        {
            Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right,
            new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f),
        };

        // Village: 시작 칸, 씨앗 가게와 그 앞, 채집 자리 0 과 그 동쪽, 참새의 칸과 그 서쪽.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _seedShop = new Vector2Int(5, 13);
        private readonly Vector2Int _belowShop = new Vector2Int(5, 12);
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);

        // Farm: 큰길, 흙 한가운데, 물가와 그 위 물, 출하 상자, 길 위의 빈 칸 (밭과 넓히기 표지판 (15, 9) 의 둘레 밖).
        private readonly Vector2Int _farmRoad = new Vector2Int(8, 8);
        private readonly Vector2Int _soilMiddle = new Vector2Int(7, 11);
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);
        private readonly Vector2Int _shippingBin = new Vector2Int(24, 4);
        private readonly Vector2Int _emptyRoad = new Vector2Int(18, 8);

        // Home: 침대, 그 옆(깨는 자리), 북쪽 벽의 작업대·책장·게시판·벽·화덕, 가운데.
        private readonly Vector2Int _bed = new Vector2Int(1, 5);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _craftTable = new Vector2Int(2, 6);
        private readonly Vector2Int _bookshelf = new Vector2Int(3, 6);
        private readonly Vector2Int _workBoard = new Vector2Int(4, 6);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _homeCenter = new Vector2Int(3, 3);
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);

        private readonly List<string> _failures = new List<string>();
        private int _checkedTargets;
        private int _checkedStands;

        [TearDown]
        public void RestoreFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 기준 1: 전수 ----

        [UnityTest]
        public IEnumerator Offer_EveryInteractableInEveryRegion_IsTheFrontTarget()
        {
            _failures.Clear();
            _checkedTargets = 0;
            _checkedStands = 0;

            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            yield return CheckEveryTarget("Village");
            yield return LoadWild(true, FarmRegionId, _farmRoad, SeededDay, SeededMinute, null);
            yield return CheckEveryTarget("Farm");
            yield return LoadHome(true, _bedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            yield return CheckEveryTarget("Home");
            yield return LoadHome(true, _bedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "전제: 넓힌 집이다");
            yield return CheckEveryTarget("HomeLarge");
            yield return LoadRanch(true, _ranchSpawn, RanchDay, null, null);
            yield return CheckEveryTarget("Ranch");

            Debug.Log("[ActionOfferTests] 전수: 대상 " + _checkedTargets + ", 선 자리 " + _checkedStands);
            Assert.IsEmpty(_failures, string.Join("\n", _failures));
            Assert.Greater(_checkedTargets, 20, "대상을 거의 찾지 못했다");
        }

        // ---- 기준 1: 좁은 곳 다섯 ----

        [UnityTest]
        public IEnumerator Offer_ShopWithResidentInFront_FollowsTable()
        {
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            Region region = World.CurrentRegion;
            Interactable shop = TargetAt(_seedShop);
            Resident resident = AnyResidentHere();
            resident.GetComponent<CatMover>().Teleport(region.CellToWorld(_belowShop));
            _failures.Clear();

            // ① 좌판(씨앗 가게) 바로 앞 칸에 주민이 섰다. 앞 칸이 먼저고, 이웃은 가까운 쪽이다.
            yield return Expect(new Vector2Int(5, 11), Vector2Int.up, resident, ActionKind.Talk);
            yield return Expect(new Vector2Int(4, 12), Vector2Int.right, resident, ActionKind.Talk);
            yield return Expect(new Vector2Int(6, 12), Vector2Int.left, resident, ActionKind.Talk);
            yield return Expect(new Vector2Int(4, 12), Vector2Int.up, resident, ActionKind.Talk);
            yield return Expect(new Vector2Int(6, 13), Vector2Int.left, shop, ActionKind.Open);
            yield return Expect(new Vector2Int(6, 13), Vector2Int.down, shop, ActionKind.Open);
            Assert.IsEmpty(_failures, string.Join("\n", _failures));
        }

        [UnityTest]
        public IEnumerator Offer_HomeNorthRow_FollowsTable()
        {
            yield return LoadHome(true, _bedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            Interactable craft = TargetAt(_craftTable);
            Interactable bookshelf = TargetAt(_bookshelf);
            Interactable workBoard = TargetAt(_workBoard);
            Interactable stove = TargetAt(_stove);
            _failures.Clear();

            // ② 작업대·책장·게시판·(벽)·화덕이 붙은 북쪽 줄. 바로 위가 그것이다.
            // 벽 아래 (5, 5) 는 대각의 게시판과 화덕이 같은 거리다: 방금 고른 쪽(앞 칸이었던 것)을 그대로 둔다 (고정, 깜빡임 없음).
            // 책장 아래에서 왼쪽을 보면 바로 위 책장이 대각의 것보다 여유(0.3칸) 넘게 가까워 책장이다.
            yield return Expect(new Vector2Int(2, 5), Vector2Int.up, craft, ActionKind.Open);
            yield return Expect(new Vector2Int(3, 5), Vector2Int.up, bookshelf, ActionKind.Open);
            yield return Expect(new Vector2Int(4, 5), Vector2Int.up, workBoard, ActionKind.Open);
            yield return Expect(new Vector2Int(5, 5), Vector2Int.up, workBoard, ActionKind.Open);
            yield return Expect(new Vector2Int(6, 5), Vector2Int.up, stove, ActionKind.Open);
            yield return Expect(new Vector2Int(5, 5), Vector2Int.up, stove, ActionKind.Open);
            yield return Expect(new Vector2Int(3, 5), Vector2Int.left, bookshelf, ActionKind.Open);
            yield return Expect(new Vector2Int(6, 5), Vector2Int.left, stove, ActionKind.Open);
            Assert.IsEmpty(_failures, string.Join("\n", _failures));
        }

        [UnityTest]
        public IEnumerator Offer_MiddleOfSoilFourWays_TillsTheFrontCell()
        {
            yield return LoadWild(
                true, FarmRegionId, _soilMiddle, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            _failures.Clear();

            // ③ 맨흙 한가운데. 빈손이면 흙 상태로 갈기이고, 언제나 바라보는 쪽 칸이다 (옆 줄로 손이 가지 않는다).
            for (int i = 0; i < Directions.Length; i++)
            {
                yield return ExpectCell(_soilMiddle, Directions[i], ActionKind.Till, _soilMiddle + Directions[i]);
            }

            Assert.IsEmpty(_failures, string.Join("\n", _failures));
        }

        [UnityTest]
        public IEnumerator Offer_BesideBed_FollowsTable()
        {
            yield return LoadHome(true, _bedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            Interactable bed = TargetAt(_bed);
            Interactable craft = TargetAt(_craftTable);
            _failures.Clear();

            // ④ 침대 아래(깨는 자리)에서는 어느 쪽을 봐도 침대, 침대 오른쪽에서 위를 보면 작업대.
            yield return Expect(_bedSide, Vector2Int.up, bed, ActionKind.Sleep);
            yield return Expect(_bedSide, Vector2Int.right, bed, ActionKind.Sleep);
            yield return Expect(_bedSide, Vector2Int.down, bed, ActionKind.Sleep);
            yield return Expect(new Vector2Int(2, 5), Vector2Int.left, bed, ActionKind.Sleep);
            yield return Expect(new Vector2Int(2, 5), Vector2Int.up, craft, ActionKind.Open);
            Assert.IsEmpty(_failures, string.Join("\n", _failures));
        }

        [UnityTest]
        public IEnumerator Offer_AroundShippingBin_FollowsTable()
        {
            yield return LoadWild(true, FarmRegionId, _farmRoad, SeededDay, SeededMinute, null);
            Interactable bin = TargetAt(_shippingBin);
            _failures.Clear();

            // ⑤ 출하 상자의 세 옆 (서쪽은 집 벽)에서 마주 보면 출하다.
            yield return Expect(new Vector2Int(24, 3), Vector2Int.up, bin, ActionKind.Ship);
            yield return Expect(new Vector2Int(25, 4), Vector2Int.left, bin, ActionKind.Ship);
            yield return Expect(new Vector2Int(24, 5), Vector2Int.down, bin, ActionKind.Ship);

            // 출하는 가방의 수확물을 확인 없이 내보내므로 이웃 물러서기로는 고르지 않는다 (M10d R1): 옆을 보거나 등지거나 대각선이면 출하가 아니다.
            yield return ExpectNotShip(new Vector2Int(24, 3), Vector2Int.right);
            yield return ExpectNotShip(new Vector2Int(24, 3), Vector2Int.down);
            yield return ExpectNotShip(new Vector2Int(25, 3), Vector2Int.up);
            yield return ExpectNotShip(new Vector2Int(25, 5), Vector2Int.left);
            Assert.IsEmpty(_failures, string.Join("\n", _failures));
        }

        // ---- 기준 1: 불변식 ----

        [UnityTest]
        public IEnumerator Act_RandomWalkTwoThousandFrames_ExecutesWhatWasShown()
        {
            // 누르는 프레임에 보이는 것(제안 = 버튼 그림 = 꺾쇠)과 울타리 안 밭 칸들의 상태를 찍고, 다음 프레임에 그 누름이 한 일을 상태로 본다:
            // 바뀐 칸은 보인 칸뿐이다 (누른 채 반복과 심기가 한 칸 수만큼은 더 바뀔 수 있다). 실행 기록(LastActed)을 믿지 않고 결과로 본다.
            yield return LoadWild(
                false, FarmRegionId, _soilMiddle, SeededDay, SeededMinute, PlayModeTestHelpers.StarterInventoryJson(0));
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            Assert.IsNotNull(button, "동작 버튼이 없다");
            Assert.IsNotNull(mark, "대상 표시가 없다");
            Region region = World.CurrentRegion;
            Time.captureDeltaTime = WalkFrameSeconds;
            var random = new Random(WalkSeed);
            var actedKinds = new HashSet<ActionKind>();
            var before = new int[FenceCellCount];
            var after = new int[FenceCellCount];
            int acts = 0;
            int mismatches = 0;
            int refused = 0;
            int lockedFrames = 0;
            int segmentLeft = 0;
            Vector2 input = Vector2.zero;
            bool pressedLastFrame = false;
            bool pendingCheck = false;
            ActionOffer shown = ActionOffer.None;
            int countBefore = 0;
            int repeatBefore = 0;
            string firstMismatch = null;

            ReleaseStick();
            HoldKeys();
            yield return null;

            for (int frame = 0; frame < WalkFrames; frame++)
            {
                if (pendingCheck)
                {
                    pendingCheck = false;
                    string mismatch = CheckPress(region, mark, shown, before, after, countBefore, repeatBefore, ref acts, ref refused, actedKinds);
                    if (mismatch != null)
                    {
                        mismatches++;
                        firstMismatch ??= "프레임 " + frame + ": " + mismatch;
                    }
                }

                // 창이 뜨면(잡은 물고기의 안내 등) 잠금이 풀릴 때까지 기다린다.
                if (!Player.isActiveAndEnabled)
                {
                    lockedFrames++;
                    Assert.Less(lockedFrames, MaxLockedFrames, "입력이 오래 잠겼다 (울타리 안에서 창이 열렸다)");
                    InputSystem.QueueStateEvent(Pad, new GamepadState());
                    pressedLastFrame = false;
                    yield return null;
                    continue;
                }

                bool changedSlot = false;
                if (segmentLeft <= 0)
                {
                    input = WalkInputs[random.Next(WalkInputs.Length)];
                    segmentLeft = random.Next(MinSegmentFrames, MaxSegmentFrames);
                    if (random.NextDouble() < SlotChangeChance)
                    {
                        TapSlot(random.Next(StarterSlotCount));
                        changedSlot = true;
                    }
                }

                segmentLeft--;
                Vector2 steer = KeepInside(input);
                bool press = !pressedLastFrame && !changedSlot && random.NextDouble() < PressChance;
                bool useSpace = press && random.Next(2) == 0;
                var state = new GamepadState { leftStick = steer };
                if (press && !useSpace)
                {
                    state = state.WithButton(GamepadButton.South);
                }

                InputSystem.QueueStateEvent(Pad, state);
                if (useSpace)
                {
                    HoldKeys(Key.Space);
                }
                else
                {
                    HoldKeys();
                }

                if (press)
                {
                    // 이 프레임 끝에 그려질 것: 제안과 버튼 그림은 이미 같아야 한다 (꺾쇠는 다음 확인 때 본다).
                    shown = Player.Offer;
                    if (button.ShownKind != shown.Kind)
                    {
                        mismatches++;
                        firstMismatch ??= "프레임 " + frame + ": 제안 " + Describe(shown) + " 인데 버튼 그림은 " + button.ShownKind;
                    }

                    SnapshotFence(region, before);
                    countBefore = Player.ActCount;
                    repeatBefore = Player.RepeatCount;
                    pendingCheck = true;
                }

                pressedLastFrame = press;
                yield return null;
            }

            Time.captureDeltaTime = 0f;
            Debug.Log("[ActionOfferTests] 무작위 걷기: 한 일 " + acts + ", 종류 " + string.Join("/", actedKinds) + ", 거절 " + refused + ", 어긋남 " + mismatches);
            Assert.AreEqual(0, mismatches, firstMismatch);
            Assert.GreaterOrEqual(acts, MinActs, "누른 일이 너무 적다");
            Assert.GreaterOrEqual(actedKinds.Count, MinActedKinds, "한 일의 종류가 너무 적다: " + string.Join(",", actedKinds));
            Assert.LessOrEqual(refused, MaxRefused, "보인 일이 누른 프레임에 거절된 일이 많다 (표시와 실행 사이에 칸이 바뀐다)");
        }

        // 누른 다음 프레임의 확인. 어긋남이 없으면 null.
        // 꺾쇠: 누른 프레임 끝(지난 LateUpdate)에 그린 것이 보인 제안의 범위다. 칸: 한 일이면 보인 칸이 바뀌었고, 그 밖에 바뀐 칸은 반복·심기가 한 수를 넘지 않는다.
        private string CheckPress(
            Region region, ActionTargetMark mark, in ActionOffer shown, int[] before, int[] after, int countBefore, int repeatBefore,
            ref int acts, ref int refused, HashSet<ActionKind> actedKinds)
        {
            if (shown.HasAction && shown.Slot != ActionSlot.Self && shown.Kind != ActionKind.Pet)
            {
                Rect expected = shown.Target != null ? region.TargetArea(shown.Target) : region.CellArea(shown.Cell);
                if (!mark.IsVisible || !SameArea(expected, mark.Area))
                {
                    return "보인 " + Describe(shown) + " 인데 꺾쇠는 " + (mark.IsVisible ? mark.Area.ToString() : "숨음");
                }
            }
            else if (!shown.HasAction && mark.IsVisible)
            {
                return "할 일이 없는데 꺾쇠가 보인다";
            }

            SnapshotFence(region, after);
            int changed = 0;
            bool shownChanged = false;
            for (int i = 0; i < FenceCellCount; i++)
            {
                if (before[i] != after[i])
                {
                    changed++;
                    shownChanged |= FenceCell(i) == shown.Cell;
                }
            }

            int repeated = Player.RepeatCount - repeatBefore;
            bool acted = Player.ActCount > countBefore;
            if (!acted)
            {
                if (shown.HasAction)
                {
                    refused++;
                }

                return changed > repeated ? "누름이 거절됐는데 밭 칸 " + changed + " 곳이 바뀌었다 (반복 " + repeated + ")" : null;
            }

            acts++;
            actedKinds.Add(shown.Kind);
            if (IsFarmKind(shown.Kind) && !shownChanged)
            {
                return "보인 " + Describe(shown) + " 을 했다는데 그 칸이 그대로다";
            }

            int explained = (IsFarmKind(shown.Kind) ? 1 : 0) + repeated;
            return changed > explained ? "보인 " + Describe(shown) + " 말고도 밭 칸이 바뀌었다 (바뀐 " + changed + ", 반복 " + repeated + ")" : null;
        }

        // 울타리 안 칸마다 밭의 상태를 수 하나로: 흙이 있음, 작물이 있음, 물을 줌, 자란 날.
        private void SnapshotFence(Region region, int[] states)
        {
            for (int i = 0; i < FenceCellCount; i++)
            {
                int state = 0;
                if (Farm.TryGetPlot(region.Id, FenceCell(i), out FarmPlot plot))
                {
                    state = PlotBit | (plot.HasCrop ? CropBit : 0) | (plot.IsWatered ? WaterBit : 0) | (plot.GrowthDays << GrowthShift);
                }

                states[i] = state;
            }
        }

        private static Vector2Int FenceCell(int index)
        {
            int width = WalkMaxX - WalkMinX + 1;
            return new Vector2Int(WalkMinX + index % width, WalkMinY + index / width);
        }

        private static bool IsFarmKind(ActionKind kind)
        {
            return kind == ActionKind.Till || kind == ActionKind.Plant || kind == ActionKind.Water || kind == ActionKind.Harvest;
        }

        private static bool SameArea(Rect expected, Rect actual)
        {
            return Mathf.Abs(expected.xMin - actual.xMin) < AreaTolerance && Mathf.Abs(expected.xMax - actual.xMax) < AreaTolerance
                && Mathf.Abs(expected.yMin - actual.yMin) < AreaTolerance && Mathf.Abs(expected.yMax - actual.yMax) < AreaTolerance;
        }

        [UnityTest]
        public IEnumerator SpaceKey_AtWater_CastsThenReelsLikeTheButton()
        {
            yield return LoadWild(
                false, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            yield return FaceAndRefresh(_shore, Vector2Int.up);
            Assert.AreEqual(ActionKind.Cast, Player.Offer.Kind, "전제: 물을 보면 드리우기다");

            yield return TapSpace();
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "스페이스로 드리우지 않았다");
            Assert.AreEqual(_waterEdge, Fishing.TargetCell, "찌가 바라본 물에 놓인다");
            Assert.AreEqual(ActionKind.Reel, Player.Offer.Kind, "드리운 뒤에는 당기기다");

            yield return TapSpace();
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "스페이스로 줄을 거두지 않았다");
            Assert.AreEqual(2, Player.ActCount, "누름 둘에 일 둘");
        }

        // ---- 시스템마다 동작 버튼 한 번 ----

        [UnityTest]
        public IEnumerator Act_SoilEmptyHanded_TillsThenWatersAfterPlanting()
        {
            yield return LoadWild(
                true, FarmRegionId, _soilMiddle, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            yield return FaceAndRefresh(_soilMiddle, Vector2Int.right);
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "맨흙은 갈기");
            Assert.IsTrue(Player.Act(), "갈지 못했다");

            SelectItem(CatnipSeedsItemId);
            yield return null;
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "씨앗을 들면 갈린 흙에 심기");
            Assert.IsTrue(Player.Act(), "심지 못했다");
            yield return null;
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "심은 칸은 물");
            Assert.IsTrue(Player.Act(), "물을 주지 못했다");
            yield return null;
            Assert.AreNotEqual(ActionKind.Water, Player.Offer.Kind, "물을 준 칸에 또 물을 제안했다");
        }

        [UnityTest]
        public IEnumerator Act_BesideForage_PicksIt()
        {
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null);
            yield return FaceAndRefresh(_besideSpotZero, Vector2Int.left);
            Assert.AreEqual(ActionKind.Forage, Player.Offer.Kind);
            Assert.AreEqual(_spotZero, Player.Offer.Cell);
            Assert.IsTrue(Player.Act());
            Assert.AreEqual(1, Forage.ForagedToday, "줍지 않았다");
        }

        [UnityTest]
        public IEnumerator Act_DishSelectedNothingAround_Eats()
        {
            yield return LoadWild(
                true, VillageRegionId, _villageStart, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 2)));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            yield return FaceAndRefresh(_villageStart, Vector2Int.down);
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind);
            Assert.AreEqual(ActionSlot.Self, Player.Offer.Slot);
            Assert.IsTrue(Player.Act());
            Assert.AreEqual(SeededDay, Cooking.FedDay, "먹지 않았다");
        }

        [UnityTest]
        public IEnumerator Act_FurnitureInFront_PlacesThenTakesBack()
        {
            yield return LoadHome(
                true, _homeCenter,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, 1)),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            yield return FaceAndRefresh(_homeCenter, Vector2Int.right);
            Assert.AreEqual(ActionKind.Place, Player.Offer.Kind);
            Assert.IsTrue(Player.Act(), "놓지 못했다");
            Assert.AreEqual(1, Decor.PieceCount);

            yield return null;
            Assert.AreEqual(ActionKind.Take, Player.Offer.Kind, "놓은 가구는 거두기");
            Assert.IsTrue(Player.Act(), "거두지 못했다");
            Assert.AreEqual(0, Decor.PieceCount);
        }

        [UnityTest]
        public IEnumerator Act_WildPetInFront_FeedsIt()
        {
            yield return LoadPets(
                true, VillageRegionId, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 3)), null);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return FaceAndRefresh(_besideSparrow, Vector2Int.right);
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind);
            Assert.AreEqual(_sparrowCell, Player.Offer.Cell);
            Assert.IsTrue(Player.Act());
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이를 주지 않았다");
        }

        [UnityTest]
        public IEnumerator Act_ResidentBedAndShop_EachStartsItsFlow()
        {
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            Resident resident = AnyResidentHere();
            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(_belowShop));
            yield return FaceAndRefresh(new Vector2Int(5, 11), Vector2Int.up);
            Assert.AreSame(resident, Player.Offer.Target);
            Assert.IsTrue(Player.Act(), "말을 걸지 못했다");
            Assert.IsFalse(Player.enabled, "대사가 흐름을 잠그지 않았다");
            yield return CloseDialogue();

            yield return FaceAndRefresh(new Vector2Int(6, 13), Vector2Int.left);
            Assert.AreSame(TargetAt(_seedShop), Player.Offer.Target);
            Assert.IsTrue(Player.Act(), "가게를 열지 못했다");
            Assert.IsFalse(Player.enabled, "가게가 흐름을 잠그지 않았다");
            yield return CloseShop();

            yield return LoadHome(true, _bedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            yield return FaceAndRefresh(_bedSide, Vector2Int.up);
            Assert.AreEqual(ActionKind.Sleep, Player.Offer.Kind);
            Assert.IsTrue(Player.Act(), "침대를 쓰지 못했다");
            Assert.IsFalse(Player.enabled, "잠 확인이 흐름을 잠그지 않았다");
        }

        // ---- 버튼 그림과 대상 표시 ----

        [UnityTest]
        public IEnumerator Button_FollowsOffer_AndDimPawWhenNothing()
        {
            yield return LoadWild(
                true, FarmRegionId, _soilMiddle, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.IsNotNull(button, "동작 버튼이 없다");
            Image icon = FindIcon(button.transform);

            yield return FaceAndRefresh(_soilMiddle, Vector2Int.right);
            Assert.AreEqual(ActionKind.Till, button.ShownKind, "버튼이 제안을 따르지 않았다");
            Assert.AreEqual(HoeSpriteName, icon.sprite.name);
            Assert.AreEqual(1f, icon.color.a, AreaTolerance, "할 일이 있으면 또렷하다");

            yield return FaceAndRefresh(_emptyRoad, Vector2Int.down);
            Assert.AreEqual(ActionKind.None, button.ShownKind);
            // M10d R2: 빈 발바닥은 따뜻한 베이지로 그린 그림이고 (흰 원판 위에서 사라지지 않게 그림은 또렷하다).
            // M10d R3: 원판은 비치지 않고 흐린 베이지 원판(옅은 테)으로 바뀐다 (비치면 배경 선이 얼룩진다). 할 일이 생기면 크림 원판으로 돌아온다.
            Assert.AreEqual(EmptyPawSpriteName, icon.sprite.name, "할 일이 없으면 빈 발바닥");
            Assert.AreEqual(1f, icon.color.a, AreaTolerance, "빈 발바닥 그림은 또렷하다");
            Image disc = button.transform.Find(DiscChildName).GetComponent<Image>();
            Assert.AreEqual(IdleDiscSpriteName, disc.sprite.name, "할 일이 없으면 흐린 원판");
            Assert.AreEqual(1f, disc.color.a, AreaTolerance, "흐린 원판도 비치지 않는다");

            yield return FaceAndRefresh(_soilMiddle, Vector2Int.right);
            Assert.AreEqual(ActiveDiscSpriteName, disc.sprite.name, "할 일이 생겼는데 크림 원판으로 돌아오지 않았다");
            Assert.IsTrue(button.gameObject.activeInHierarchy, "할 일이 없어도 숨지 않는다");
        }

        [UnityTest]
        public IEnumerator Mark_WrapsCellOrPicture_AndHidesWhenNothing()
        {
            yield return LoadWild(
                true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            Assert.IsNotNull(mark, "대상 표시가 없다");
            Region region = World.CurrentRegion;

            Resident resident = AnyResidentHere();
            resident.GetComponent<CatMover>().Teleport(region.CellToWorld(_belowShop));
            yield return FaceAndRefresh(new Vector2Int(5, 11), Vector2Int.up);
            yield return null;
            Assert.IsTrue(mark.IsVisible, "주민에게 표시가 없다");
            AssertArea(region.TargetArea(resident), mark.Area, "주민의 그림");

            // M10d R2: 고양이 대상은 실루엣보다 넉넉히 바깥이고, 꺾쇠는 고양이(캐릭터 층) 뒤에 그린다.
            Rect outline = mark.Outline;
            Rect picture = mark.Area;
            Assert.GreaterOrEqual(picture.xMin - outline.xMin, PicturePaddingAtLeast, "꺾쇠가 주민의 왼변에 붙었다");
            Assert.GreaterOrEqual(outline.xMax - picture.xMax, PicturePaddingAtLeast, "꺾쇠가 주민의 오른변에 붙었다");
            Assert.GreaterOrEqual(outline.yMax - picture.yMax, PicturePaddingAtLeast, "꺾쇠가 주민의 머리에 붙었다");
            // M10f 고침 6: 한 정렬 순서에서 꺾쇠 묶음의 y 가 앞뒤를 정한다. 발보다 위(뒤)면 뒤다.
            int residentOrder = resident.GetComponentInChildren<SpriteRenderer>().sortingOrder;
            SortingGroup[] rows = mark.GetComponentsInChildren<SortingGroup>(true);
            Assert.AreEqual(2, rows.Length, "꺾쇠의 두 줄이 없다");
            for (int i = 0; i < rows.Length; i++)
            {
                Assert.AreEqual(residentOrder, rows[i].sortingOrder, "꺾쇠와 주민의 정렬 순서");
                Assert.Greater(rows[i].transform.position.y, resident.transform.position.y, "꺾쇠가 주민 앞에 그려진다");
                Assert.Greater(rows[i].transform.position.y, Player.transform.position.y, "꺾쇠가 플레이어 앞에 그려진다");
            }

            Rect cell = region.CellArea(_belowShop);
            Assert.IsFalse(
                Mathf.Abs(mark.Area.yMax - cell.yMax) < AreaTolerance && Mathf.Abs(mark.Area.xMin - cell.xMin) < AreaTolerance,
                "주민은 칸이 아니라 그림을 감싼다");

            yield return FaceAndRefresh(_besideSpotZero, Vector2Int.left);
            yield return null;
            Assert.IsTrue(mark.IsVisible);
            AssertArea(region.CellArea(_spotZero), mark.Area, "채집물의 칸");

            yield return FaceAndRefresh(_villageStart, Vector2Int.down);
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "전제: 시작 칸 아래에는 할 일이 없다");
            Assert.IsFalse(mark.IsVisible, "할 일이 없는데 표시가 있다");
        }

        [UnityTest]
        public IEnumerator OfferAndMark_EveryFrame_DoNotAllocate()
        {
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            Resident resident = AnyResidentHere();
            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(_belowShop));
            yield return FaceAndRefresh(new Vector2Int(4, 12), Vector2Int.up);
            Assert.IsTrue(Player.Offer.HasAction, "전제: 주민·가게 옆이다");

            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            Action refresh = PrivateAction(Player, "RefreshOffer");
            Action draw = PrivateAction(mark, "LateUpdate");
            TestDelegate frame = () =>
            {
                refresh();
                draw();
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ---- 도우미 ----

        // 지금 지역의 모든 켜진 대상을 그 네 옆에서 마주 보고, 제안이 그 대상(앞 칸)인지 본다.
        private IEnumerator CheckEveryTarget(string label)
        {
            Region region = World.CurrentRegion;
            WalkGrid grid = region.WalkGrid;
            Interactable[] all = Object.FindObjectsByType<Interactable>();
            int found = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Interactable target = all[i];
                if (!target.isActiveAndEnabled)
                {
                    continue;
                }

                Vector2Int cell = region.WorldToCell(target.transform.position);
                bool isHere = region.TryGetInteractableAt(cell, out Interactable atCell);
                if (!isHere || atCell != target)
                {
                    if (target.transform.IsChildOf(region.transform))
                    {
                        _failures.Add(label + ": " + target.name + " " + cell + " 이 그 칸에서 찾아지지 않는다");
                    }

                    continue;
                }

                found++;
                _checkedTargets++;
                int stands = 0;
                for (int d = 0; d < Directions.Length; d++)
                {
                    Vector2Int stand = cell + Directions[d];
                    if (!grid.IsWalkable(stand)
                        || region.TryGetPortalAt(stand, out RegionPortal _)
                        || region.TryGetInteractableAt(stand, out Interactable _))
                    {
                        continue;
                    }

                    stands++;
                    _checkedStands++;
                    yield return FaceAndRefresh(stand, -Directions[d]);
                    ActionOffer offer = Player.Offer;
                    if (offer.Target != target || offer.Slot != ActionSlot.Front || offer.Kind != target.ActionKind)
                    {
                        _failures.Add(label + ": " + target.name + " " + cell + " 을 " + stand + " 에서 보면 " + Describe(offer));
                    }
                }

                if (stands == 0)
                {
                    _failures.Add(label + ": " + target.name + " " + cell + " 옆에 설 칸이 없다");
                }
            }

            if (found == 0)
            {
                _failures.Add(label + ": 대상이 하나도 없다");
            }
        }

        private IEnumerator Expect(Vector2Int stand, Vector2Int facing, Interactable target, ActionKind kind)
        {
            yield return FaceAndRefresh(stand, facing);
            ActionOffer offer = Player.Offer;
            if (offer.Target != target || offer.Kind != kind)
            {
                _failures.Add(
                    stand + " 에서 " + facing + " 을 보면 " + target.name + "(" + kind + ") 이어야 하는데 " + Describe(offer));
            }
        }

        private IEnumerator ExpectNotShip(Vector2Int stand, Vector2Int facing)
        {
            if (!World.CurrentRegion.WalkGrid.IsWalkable(stand))
            {
                yield break;
            }

            yield return FaceAndRefresh(stand, facing);
            if (Player.Offer.Kind == ActionKind.Ship)
            {
                _failures.Add(stand + " 에서 " + facing + " 을 보면 출하가 아니어야 하는데 " + Describe(Player.Offer));
            }
        }

        private IEnumerator ExpectCell(Vector2Int stand, Vector2Int facing, ActionKind kind, Vector2Int cell)
        {
            yield return FaceAndRefresh(stand, facing);
            ActionOffer offer = Player.Offer;
            if (offer.Kind != kind || offer.Cell != cell)
            {
                _failures.Add(stand + " 에서 " + facing + " 을 보면 " + cell + " 의 " + kind + " 이어야 하는데 " + Describe(offer));
            }
        }

        // 그 칸 가운데에 서서 그쪽을 보고, 한 프레임 흘려 제안이 다시 골라지게 한다.
        private IEnumerator FaceAndRefresh(Vector2Int stand, Vector2Int facing)
        {
            StandFacing(stand, facing);
            yield return null;
            Assert.AreEqual(facing, Player.Facing, "전제: " + facing + " 을 본다");
        }

        private IEnumerator TapSpace()
        {
            HoldKeys(Key.Space);
            yield return null;
            yield return null;
            HoldKeys();
            yield return null;
        }

        private Vector2 KeepInside(Vector2 input)
        {
            Vector2 body = BodyPosition;
            Vector2 push = input;
            if (body.x < WalkMinX)
            {
                push = Vector2.right;
            }
            else if (body.x > WalkMaxX)
            {
                push = Vector2.left;
            }
            else if (body.y < WalkMinY)
            {
                push = Vector2.up;
            }
            else if (body.y > WalkMaxY)
            {
                push = Vector2.down;
            }

            return push;
        }

        private Interactable TargetAt(Vector2Int cell)
        {
            Assert.IsTrue(World.CurrentRegion.TryGetInteractableAt(cell, out Interactable target), cell + " 에 대상이 없다");
            return target;
        }

        private Resident AnyResidentHere()
        {
            Resident[] residents = Object.FindObjectsByType<Resident>();
            for (int i = 0; i < residents.Length; i++)
            {
                if (residents[i].isActiveAndEnabled)
                {
                    return residents[i];
                }
            }

            Assert.Fail("이 지역에 주민이 없다");
            return null;
        }

        private static Image FindIcon(Transform root)
        {
            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].name == IconChildName)
                {
                    return images[i];
                }
            }

            Assert.Fail("동작 버튼에 아이콘이 없다");
            return null;
        }

        private static void AssertArea(Rect expected, Rect actual, string what)
        {
            Assert.AreEqual(expected.xMin, actual.xMin, AreaTolerance, what + " 왼쪽");
            Assert.AreEqual(expected.xMax, actual.xMax, AreaTolerance, what + " 오른쪽");
            Assert.AreEqual(expected.yMin, actual.yMin, AreaTolerance, what + " 아래");
            Assert.AreEqual(expected.yMax, actual.yMax, AreaTolerance, what + " 위");
        }

        private static Action PrivateAction(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, target.GetType().Name + "." + methodName + " 이 없다");
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        private static string Describe(ActionOffer offer)
        {
            string target = offer.Target != null ? offer.Target.name : "-";
            return offer.Kind + " " + offer.Cell + " " + offer.Slot + " " + target;
        }
    }
}
