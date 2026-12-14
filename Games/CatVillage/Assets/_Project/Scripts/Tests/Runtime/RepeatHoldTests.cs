using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 동작 버튼을 누른 채 걷기의 반복 (M10d S3, 설계 기준 4): 흙 한 줄 여섯 칸을 누른 채 걸으면 여섯 칸 모두 (요리 먹은 1.5 배 속도에서도),
    /// 씨앗 셋으로 맨흙 다섯 칸을 지나면 세 칸만 갈고 심음, 반복하는 동안 걷기가 끊기지 않음, 물로 시작하면 다 자란 칸을 거두지 않음,
    /// 누르기만 하는 일(말걸기 등)은 반복하지 않음, 뗀 뒤에는 하지 않음. 그리고 서서 방향만 바꿔도(시계가 멈춰도) 그림의 좌우가 바라보는 쪽을 따른다.
    /// 버튼은 가상 게임패드의 남쪽 버튼(화면 동작 버튼과 같은 길)이다. 걷기는 한 프레임 1/60 초로 고정해 프레임마다의 걸음을 잰다.
    /// </summary>
    public sealed class RepeatHoldTests : SteerTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipCropId = "Catnip";
        private const int CatnipDays = 2;
        private const int NothingHarvested = 0;
        private const int RowLength = 6;
        private const int ShortRowLength = 5;
        private const int ThreeSeeds = 3;
        private const int MatureIndex = 3;
        private const float FrameSeconds = 1f / 60f;

        // 느린 프레임 (5 fps): 1.5 배 속도(6 칸/초)면 한 프레임에 1.2 칸을 간다. 프레임 사이에 지나간 칸도 빠뜨리지 않는지 본다.
        private const float SlowFrameSeconds = 0.2f;

        // 걸음이 끊기지 않았다고 보는 한 프레임의 걸음 (기대 걸음의 비율). 줄 맞춤이 옆으로 당기는 몫만 빼 준다.
        private const float MinStepRatio = 0.9f;

        // 다 자란 줄을 지난 뒤 심기를 기다리는 시간 (게임 초, FarmTaskSeconds 0.2 초보다 넉넉히).
        private const float PlantWaitSeconds = 0.5f;
        private const string CaptureFileName = "m10d-s3-row-after-hold.png";
        private const string HeldCaptureFileName = "m10d-s3-row-held-at-end.png";
        private const string FacingFilePrefix = "m10d-s3-facing-";
        private const string PngExtension = ".png";

        // 흙 가운데 줄 (Farm 지도의 밭은 (5..10, 10..12)). 그 왼쪽 풀밭에서 오른쪽을 보고 시작한다.
        private static readonly Vector2Int RowStart = new Vector2Int(5, 11);
        private static readonly Vector2Int StartCell = new Vector2Int(4, 11);

        // 밭 전체 (5..10, 10..12) 와 지그재그의 출발 칸 (밭 왼쪽 위 흙).
        private const int FieldMinX = 5;
        private const int FieldMaxX = 10;
        private const int FieldMinY = 10;
        private const int FieldMaxY = 12;
        private const int FieldCellCount = 18;
        private static readonly Vector2Int ZigzagStart = new Vector2Int(FieldMinX, FieldMaxY);

        // 지그재그 한 다리에서 칸 가운데에 닿았다고 보는 남은 거리 (월드)와 한 다리의 프레임 상한.
        private const float TurnTolerance = 0.05f;
        private const int MaxLegFrames = 600;

        // 키보드 설정 변경을 흉내 내는 간격 (프레임).
        private const int ConfigChangeEveryFrames = 5;

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator HoldWalk_SixBareSoil_TillsAllSixWithoutStopping()
        {
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "전제: 앞 흙은 갈기");
            PlayerCues cues = UnityEngine.Object.FindAnyObjectByType<PlayerCues>();
            int bumps = cues.BumpCount;

            yield return HoldActAndWalkRow(RowLength, 1f, FrameSeconds, HeldCaptureFileName);

            // M10d R2: 칸마다 한 번 통 튀고 흙 조각이 뜬다. 걷기가 끊기지 않은 것은 HoldActAndWalkRow 가 프레임마다 봤다.
            Assert.AreEqual(bumps + RowLength, cues.BumpCount, "칸마다 한 번 튀지 않았다");

            for (int i = 0; i < RowLength; i++)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, Row(i), out FarmPlot _), "빠뜨린 칸: " + Row(i));
            }

            Assert.AreEqual(RowLength, Farm.PlotCount, "줄 밖의 흙을 갈았다");
            Assert.AreEqual(1, Player.ActCount, "누름은 한 번이다");
            Assert.AreEqual(RowLength - 1, Player.RepeatCount, "첫 칸 뒤 다섯 칸은 반복이 했다");
            Capture(CaptureFileName);
        }

        [UnityTest]
        public IEnumerator HoldWalk_KeyboardConfigurationChangedMidRow_KeepsRepeatingAndWalking()
        {
            // M10d R2: OS 가 키보드 설정이 바뀌었다고 알리면(입력기 전환, 하드웨어 키보드 연결) Input System 이 Act 를 다시 묶어 단계를 Waiting 으로 되돌린다.
            // 버튼은 그대로 쥐고 있으므로 누른 채 반복은 그치지 않는다. 줄 가운데에서 그 이벤트를 몇 번 흉내 낸다.
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            Keyboard keyboard = Keys;
            Time.captureDeltaTime = FrameSeconds;
            InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
            yield return PlayModeTestHelpers.WaitUntil(() => Player.IsRepeating, "누른 채 반복이 시작됨");

            int lastX = Row(RowLength - 1).x;
            int frames = 0;
            float previousX = BodyPosition.x;
            while (PlayerCell.x < lastX)
            {
                if (frames % ConfigChangeEveryFrames == 0)
                {
                    InputSystem.QueueConfigChangeEvent(keyboard);
                }

                yield return null;
                frames++;
                Assert.Less(frames, MaxLegFrames, "줄 끝에 닿지 못했다");
                Assert.IsTrue(Player.IsRepeating, "키보드 설정 변경 뒤 반복이 그쳤다 (프레임 " + frames + ")");

                // 스틱도 그대로 밀고 있으므로 걸음이 한 프레임도 서지 않는다.
                Assert.Greater(BodyPosition.x - previousX, 0f, "키보드 설정 변경 뒤 걸음이 섰다 (프레임 " + frames + ")");
                previousX = BodyPosition.x;
            }

            InputSystem.QueueStateEvent(Pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.IsFalse(Player.IsRepeating, "뗀 뒤에는 반복하지 않는다");
            for (int i = 0; i < RowLength; i++)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, Row(i), out FarmPlot _), "빠뜨린 칸: " + Row(i));
            }

            Assert.AreEqual(1, Player.ActCount, "설정 변경이 누름을 하나 더 만들지 않는다");
        }

        [UnityTest]
        public IEnumerator HoldWalk_FedSpeed_TillsAllSix([Values(FrameSeconds, SlowFrameSeconds)] float frameSeconds)
        {
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            Mover.SetSpeedMultiplier(PlayModeTestHelpers.FedSpeedMultiplier);

            yield return HoldActAndWalkRow(RowLength, PlayModeTestHelpers.FedSpeedMultiplier, frameSeconds);

            for (int i = 0; i < RowLength; i++)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, Row(i), out FarmPlot _), "1.5 배 속도에서 빠뜨린 칸: " + Row(i));
            }
        }

        [UnityTest]
        public IEnumerator HoldWalk_ThreeSeedsOverFiveBareSoil_TillsAndPlantsOnlyThree()
        {
            yield return LoadRow(
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, ThreeSeeds)), null);
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "전제: 씨앗을 들고 맨흙을 보면 갈기");

            yield return HoldActAndWalkRow(ShortRowLength, 1f, FrameSeconds);
            yield return WaitGameSeconds(PlantWaitSeconds);

            for (int i = 0; i < ShortRowLength; i++)
            {
                bool planted = Farm.TryGetPlot(FarmRegionId, Row(i), out FarmPlot plot) && plot.HasCrop;
                Assert.AreEqual(i < ThreeSeeds, planted, "앞 세 칸만 갈고 심는다: " + Row(i));
            }

            Assert.AreEqual(ThreeSeeds, Farm.PlotCount, "씨앗이 없는 칸까지 갈았다");
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "씨앗을 다 썼다");
        }

        [UnityTest]
        public IEnumerator HoldWalk_StartedWithWater_SkipsMatureCell()
        {
            var plots = new string[RowLength];
            for (int i = 0; i < RowLength; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(
                    FarmRegionId, Row(i).x, Row(i).y, CatnipCropId, i == MatureIndex ? CatnipDays : 0, 0);
            }

            yield return LoadRow(
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.FarmJson(NothingHarvested, plots));
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "전제: 심은 칸은 물");

            yield return HoldActAndWalkRow(RowLength, 1f, FrameSeconds);

            for (int i = 0; i < RowLength; i++)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, Row(i), out FarmPlot plot) && plot.HasCrop, "작물이 그대로다: " + Row(i));
                if (i == MatureIndex)
                {
                    Assert.IsTrue(Farm.IsMature(plot), "물로 시작했는데 다 자란 칸을 거뒀다");
                }
                else
                {
                    Assert.IsTrue(plot.IsWatered, "물을 빠뜨린 칸: " + Row(i));
                }
            }

            Assert.AreEqual(0, Bag.CountOf(CatnipCropId), "물로 시작했는데 거뒀다");
        }

        [UnityTest]
        public IEnumerator HoldWalk_ZigzagWholeField_TillsAllEighteenIncludingStart()
        {
            // M10d R1: 밭 안의 흙에 서서 시작해도 출발 칸을 빠뜨리지 않는다 (반복이 된 순간 출발 칸도 잠긴 일이면 한다).
            // 밭 6×3 을 누른 채 지그재그로 한 번 지나면 18 칸이 다 갈린다. 짧은 누름(반복이 되지 않음)은 발밑을 하지 않는 그대로다.
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            yield return Face(ZigzagStart, Vector2Int.right);
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "전제: 흙 위에서 앞 흙은 갈기");
            Assert.AreEqual(ZigzagStart + Vector2Int.right, Player.Offer.Cell, "전제: 앞 칸을 간다");
            Time.captureDeltaTime = FrameSeconds;

            Vector2Int[] turns =
            {
                new Vector2Int(FieldMaxX, FieldMaxY), new Vector2Int(FieldMaxX, FieldMaxY - 1),
                new Vector2Int(FieldMinX, FieldMaxY - 1), new Vector2Int(FieldMinX, FieldMinY),
                new Vector2Int(FieldMaxX, FieldMinY),
            };
            Vector2Int from = ZigzagStart;
            for (int i = 0; i < turns.Length; i++)
            {
                yield return HoldActToward(from, turns[i]);
                from = turns[i];
            }

            InputSystem.QueueStateEvent(Pad, new GamepadState());
            yield return null;
            yield return WaitGameSeconds(PlantWaitSeconds);

            string missed = string.Empty;
            for (int x = FieldMinX; x <= FieldMaxX; x++)
            {
                for (int y = FieldMinY; y <= FieldMaxY; y++)
                {
                    if (!Farm.TryGetPlot(FarmRegionId, new Vector2Int(x, y), out FarmPlot _))
                    {
                        missed += " " + new Vector2Int(x, y);
                    }
                }
            }

            Assert.IsEmpty(missed, "빠뜨린 칸 (반복 " + Player.RepeatCount + "):" + missed);

            Assert.AreEqual(FieldCellCount, Farm.PlotCount, "밭 밖을 갈았다");
            Assert.AreEqual(1, Player.ActCount, "누름은 한 번이다");
        }

        [UnityTest]
        public IEnumerator ShortPress_OnSoil_DoesNotTillOwnCell()
        {
            // 짧은 누름은 그대로다: 흙에 서서 앞 칸만 간다 (발밑은 반복이 된 때만).
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            yield return Face(ZigzagStart, Vector2Int.right);
            HoldAct();
            yield return null;
            yield return null;
            ReleaseAct();
            yield return WaitGameSeconds(PlantWaitSeconds);

            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, ZigzagStart + Vector2Int.right, out FarmPlot _), "앞 칸을 갈지 않았다");
            Assert.IsFalse(Farm.TryGetPlot(FarmRegionId, ZigzagStart, out FarmPlot _), "짧은 누름이 발밑을 갈았다");
        }

        [UnityTest]
        public IEnumerator HoldWalk_ReleasedHalfway_StopsRepeating()
        {
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            Time.captureDeltaTime = FrameSeconds;
            InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
            yield return PlayModeTestHelpers.WaitUntil(() => Player.IsRepeating, "누른 채 반복이 시작됨");

            // 둘째 칸을 지난 뒤 버튼만 뗀다. 걷기는 이어진다.
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x >= Row(1).x, "둘째 칸에 들어섬");
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => !Player.IsRepeating, "떼면 반복을 그침");
            int tilled = Farm.PlotCount;
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x >= Row(RowLength - 1).x, "줄 끝까지 걸음");
            ReleaseStick();
            yield return null;

            Assert.Less(tilled, RowLength, "전제: 줄을 다 갈기 전에 뗐다");
            Assert.AreEqual(tilled, Farm.PlotCount, "뗀 뒤에 지나간 칸을 갈았다");
        }

        [UnityTest]
        public IEnumerator HoldButton_OnSingleKind_DoesNotRepeat()
        {
            // 흙은 반복되지만 침대·주민·가게는 아니다: 반복되지 않는 종류로는 잠그지 않는다 (지나가는 주민에게 말을 걸지 않는다).
            Assert.IsFalse(RepeatLock.IsRepeatable(ActionKind.Talk));
            Assert.IsFalse(RepeatLock.IsRepeatable(ActionKind.Sleep));
            Assert.IsFalse(RepeatLock.IsRepeatable(ActionKind.Cast));
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);

            // 할 일 없는 풀밭 쪽(왼쪽)을 보고 누른 채 흙 위로 걸어도 반복이 아니다 (누른 순간의 일이 없다).
            yield return Face(StartCell, Vector2Int.left);
            Assert.AreEqual(ActionKind.None, Player.Offer.Kind, "전제: 왼쪽 풀밭에는 할 일이 없다");
            Time.captureDeltaTime = FrameSeconds;
            InputSystem.QueueStateEvent(Pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x >= Row(2).x, "흙 위로 걸음");
            InputSystem.QueueStateEvent(Pad, new GamepadState());
            yield return null;

            Assert.IsFalse(Player.IsRepeating, "할 일 없이 누른 버튼이 반복이 됐다");
            Assert.AreEqual(0, Farm.PlotCount, "누르기 시작한 순간의 일이 없으면 지나가는 흙을 갈지 않는다");
        }

        [UnityTest]
        public IEnumerator SteerInPlace_FrozenClock_PictureFollowsFacing()
        {
            yield return LoadWild(
                true, FarmRegionId, StartCell, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            Vector3 position = Player.transform.position;

            yield return Face(StartCell, Vector2Int.left);
            Assert.AreEqual(Vector2Int.left, Player.Facing);
            Assert.IsTrue(Mover.IsFacingLeft, "왼쪽을 보는데 그림이 오른쪽을 본다");
            Capture(FacingFilePrefix + "left" + PngExtension);

            yield return Face(StartCell, Vector2Int.right);
            Assert.AreEqual(Vector2Int.right, Player.Facing);
            Assert.IsFalse(Mover.IsFacingLeft, "오른쪽을 보는데 그림이 왼쪽을 본다");
            // 선 자세 그림은 꼬리가 오른쪽이라(왼쪽을 봄) 오른쪽을 보고 설 때 뒤집혀야 꼬리가 꺾쇠의 반대쪽에 온다 (S3b).
            var cat = Player.GetComponent<CatAnimator>();
            Assert.AreSame(cat.Poses.GetSprite(CatPose.Stand), cat.Renderer.sprite, "전제: 서 있다");
            Assert.AreEqual(cat.Poses.GetFacing(CatPose.Stand) == CatFacing.Left, cat.Renderer.flipX, "선 그림이 오른쪽을 보게 그려지지 않았다");
            Capture(FacingFilePrefix + "right" + PngExtension);

            // 위·아래는 그림이 없다. 가로 성분이 없는 입력은 좌우를 그대로 둔다.
            yield return Face(StartCell, Vector2Int.up);
            Assert.AreEqual(Vector2Int.up, Player.Facing);
            Assert.IsFalse(Mover.IsFacingLeft, "위를 보면 좌우는 그대로다");
            Assert.AreEqual(position, Player.transform.position, "시계가 멈춰 있어 걷지 않는다");
        }

        [UnityTest]
        public IEnumerator SteerIntoWall_Standing_PictureFollowsFacing()
        {
            // 흙 줄 왼쪽 끝(풀밭)에서 막힌 쪽을 찾아 민다. 걷지 못해도 바라봄과 그림은 그쪽이다.
            yield return LoadRow(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), null);
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            Vector2Int stand = default;
            Vector2Int blocked = default;
            bool found = false;
            for (int x = 1; x < grid.Width - 1 && !found; x++)
            {
                for (int y = 1; y < grid.Height - 1 && !found; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (grid.IsWalkable(cell) && !grid.IsWalkable(cell + Vector2Int.left) && grid.IsWalkable(cell + Vector2Int.right))
                    {
                        stand = cell;
                        blocked = Vector2Int.left;
                        found = true;
                    }
                }
            }

            Assert.IsTrue(found, "왼쪽이 막힌 칸이 없다");
            yield return Face(stand, Vector2Int.right);
            Assert.IsFalse(Mover.IsFacingLeft);
            Time.captureDeltaTime = FrameSeconds;
            Vector2 before = BodyPosition;
            HoldStick(blocked);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            ReleaseStick();
            yield return null;
            Assert.AreEqual(blocked, Player.Facing, "막힌 쪽을 밀면 그쪽을 본다");
            Assert.IsTrue(Mover.IsFacingLeft, "막혀 서 있는 채 왼쪽을 미는데 그림이 오른쪽을 본다");
            Assert.Less(Mathf.Abs(BodyPosition.x - before.x), 0.5f, "벽 앞에서 칸을 넘어 걸었다");
        }

        // ---- 도우미 ----

        // 흙 줄 왼쪽 풀밭에 서서 오른쪽(흙)을 보게 한다. 시계는 흐른다.
        private IEnumerator LoadRow(string inventoryJson, string farmJson)
        {
            if (farmJson == null)
            {
                yield return LoadWild(false, FarmRegionId, StartCell, SeededDay, SeededMinute, inventoryJson);
            }
            else
            {
                yield return LoadWild(
                    false, FarmRegionId, StartCell, SeededDay, SeededMinute, inventoryJson, "farm", farmJson);
            }

            Assert.IsTrue(IsOpenRun(StartCell, Vector2Int.right, RowLength + 1), "전제: 흙 줄과 그 오른쪽 칸이 걸을 수 있다");
            yield return Face(StartCell, Vector2Int.right);
        }

        // 버튼과 스틱(오른쪽)을 함께 누른 채 count 칸을 지나고(고양이가 마지막 칸에 들어서면) 둘 다 뗀다.
        // 누르는 동안 프레임마다의 걸음이 기대 걸음보다 줄지 않았는지(걷기가 끊기지 않았는지) 본다.
        private IEnumerator HoldActAndWalkRow(int count, float speedMultiplier, float frameSeconds, string heldCaptureFile = null)
        {
            Time.captureDeltaTime = frameSeconds;
            Region region = World.CurrentRegion;
            float cellWorld = region.CellToWorld(Vector2Int.right).x - region.CellToWorld(Vector2Int.zero).x;
            InputSystem.QueueStateEvent(Pad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
            yield return PlayModeTestHelpers.WaitUntil(() => Player.IsRepeating, "누른 채 반복이 시작됨");

            int lastX = Row(count - 1).x;
            float previousX = BodyPosition.x;
            int frames = 0;
            float smallestStep = float.MaxValue;
            float expectedStep = 0f;
            while (PlayerCell.x < lastX)
            {
                yield return null;
                frames++;

                // 이번 프레임의 걸음 (격자 단위). 속도 배율이 들어 있다.
                expectedStep = Mover.StepLength / cellWorld;
                Assert.Less(frames, 600, "줄 끝에 닿지 못했다");
                float x = BodyPosition.x;
                smallestStep = Mathf.Min(smallestStep, x - previousX);
                previousX = x;
                Assert.IsTrue(Player.IsRepeating, "줄을 다 지나기 전에 반복이 그쳤다 (프레임 " + frames + ")");
            }

            // 누른 채 줄 끝에 닿은 화면: 꺾쇠는 방금 한 칸, 버튼은 잠긴 종류. 그 프레임의 LateUpdate 를 지나 그린다.
            if (heldCaptureFile != null)
            {
                Time.captureDeltaTime = 0f;
                Time.timeScale = 0f;
                yield return null;
                Capture(heldCaptureFile);
                Time.timeScale = 1f;
                Time.captureDeltaTime = frameSeconds;
            }

            // 뗀 프레임의 화면 (꺾쇠는 방금 한 칸)을 캡처할 수 있게 LateUpdate 까지 흘린다.
            InputSystem.QueueStateEvent(Pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.AreEqual(speedMultiplier, Mover.SpeedMultiplier, "전제: 속도 배율");
            Assert.GreaterOrEqual(
                smallestStep, expectedStep * MinStepRatio, "반복하는 동안 걸음이 끊겼다 (가장 작은 걸음 " + smallestStep + ", 기대 " + expectedStep + ")");
        }

        // 버튼을 쥔 채 from 에서 to 로 곧게 걷는다 (한 축만). to 칸 가운데에 닿으면 돌아온다 (버튼은 계속 쥔다).
        private IEnumerator HoldActToward(Vector2Int from, Vector2Int to)
        {
            Vector2Int step = new Vector2Int(Math.Sign(to.x - from.x), Math.Sign(to.y - from.y));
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

            // 코루틴은 그 프레임의 LateUpdate(대상 표시) 앞에서 돌아온다. 한 프레임 더 흘려 꺾쇠까지 새 제안을 그리게 한다.
            yield return null;
            yield return null;
        }

        private IEnumerator WaitGameSeconds(float seconds)
        {
            float end = Time.time + seconds;
            yield return PlayModeTestHelpers.WaitUntil(() => Time.time >= end, seconds + " 게임 초");
        }

        private static Vector2Int Row(int index)
        {
            return new Vector2Int(RowStart.x + index, RowStart.y);
        }

        private static void Capture(string fileName)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            PlayModeTestHelpers.Capture(Path.Combine(directory, fileName), true);
        }
    }
}
