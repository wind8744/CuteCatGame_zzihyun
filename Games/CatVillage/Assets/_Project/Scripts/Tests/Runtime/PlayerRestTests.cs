using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가구 위에서 쉬는 고양이 (M10h S6). 밟는 가구 위에 가만히 서 있으면 웅크리고 (처음 집과 넓힌 집), 그 밖의 바닥에서는 쉬지 않는다.
    /// 입력의 종류마다 그 입력을 읽은 프레임의 그림에서 이미 깨어 있고, 그 입력이 하려던 일 (걷기, 놓기) 도 같은 프레임에 된다.
    /// 창, 24:00 의 억지 잠, 씬 다시 열기, 발밑의 가구를 거두기와 겹칠 때, 저장과 시계와 제안과 안내가 그대로인지, 옛 배치의 쿠션도 본다.
    /// </summary>
    public sealed class PlayerRestTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string MouseName = "RestMouse";
        private const string PenName = "RestPen";
        private const int TapFinger = 5;
        private const int ExpandedLevel = 1;
        private const float Tick = 1f / 60f;
        private const float LongSeconds = 60f;
        private const float DriftingStick = 0.03f;
        private const float GentleStick = 0.4f;
        private const float PositionTolerance = 0.001f;

        // 밟는 가구를 놓는 칸 (처음 집, 넓힌 집의 새 방) 과 그 이웃, 빈 바닥, 침대 아래의 깨는 칸, 농장에서 시작하는 칸.
        private static readonly Vector2Int s_cell = new Vector2Int(4, 3);
        private static readonly Vector2Int s_newRoomCell = new Vector2Int(10, 3);
        private static readonly Vector2Int s_bareCell = new Vector2Int(6, 2);
        private static readonly Vector2Int s_wakeCell = new Vector2Int(1, 4);
        private static readonly Vector2Int s_farmSpot = new Vector2Int(4, 9);

        private static readonly string[] s_walkable =
        {
            PlayModeTestHelpers.RugItemId, PlayModeTestHelpers.WelcomeRugItemId, PlayModeTestHelpers.CatnipPillowItemId,
        };

        private Mouse _mouse;
        private Pen _pen;

        /// <summary>깨우는 입력의 종류.</summary>
        public enum Stir
        {
            Finger,
            FingerTapWithinOneFrame,
            MouseLeft,
            MouseRight,
            Pen,
            MoveKey,
            OtherKey,
            PadStick,
            PadStickGently,
            PadAct,
            PadDpad,
            PadShoulder,
        }

        [TearDown]
        public void TearDown()
        {
            RemoveDevice(_mouse);
            RemoveDevice(_pen);
            _mouse = null;
            _pen = null;
        }

        [UnityTest]
        public IEnumerator Stand_OnWalkableFurniture_CurlsUpAfterDelayInsideItsCell(
            [ValueSource(nameof(s_walkable))] string id, [Values(false, true)] bool isExpanded)
        {
            Vector2Int cell = isExpanded ? s_newRoomCell : s_cell;
            yield return LoadOn(false, id, cell, isExpanded ? ExpandedLevel : 0);
            Assert.AreEqual(isExpanded ? ExpandedLevel : 0, Decor.HomeLevel, "전제: 집의 단계");
            CatStateDriver cat = Cat();
            PlayerRest rest = Rest();
            Mover.Teleport(World.CurrentRegion.CellToWorld(cell) + new Vector3(0.15f, -0.15f, 0f));

            // 진짜 길 (LateUpdate) 로 흘린다. 시각은 게임 시간이라 8배속이다.
            Time.timeScale = FastTimeScale;
            float start = Time.time;
            yield return PlayModeTestHelpers.WaitUntil(() => rest.IsResting, "밟는 가구 위에서 쉬기 시작");
            Assert.GreaterOrEqual(Time.time - start, Controls().RestDelaySeconds - FastTimeScale * 0.1f, "멈춤의 길이보다 일찍 쉰다");
            Assert.IsTrue(cat.IsResting);
            Assert.IsFalse(cat.IsAsleep, "쉬기는 하루를 넘기는 잠이 아니다");
            Assert.AreSame(cat.Animator.Poses.GetSprite(CatPose.Sleep), cat.Animator.Renderer.sprite, "웅크린 그림이 아니다");

            float settle = Time.time + Controls().RestSettleSeconds * 2f;
            yield return PlayModeTestHelpers.WaitUntil(() => Time.time > settle, "옮겨 앉기가 끝남");
            Assert.IsTrue(rest.IsResting, "옮겨 앉다가 깼다");
            Assert.IsTrue(Decor.TryGetRestSpot(cell, out Vector3 spot));
            Assert.Less((spot - Player.transform.position).magnitude, PositionTolerance, "가구의 가운데에 앉지 않았다");
            Assert.AreEqual(cell, PlayerCell, "옮겨 앉다가 칸을 벗어났다");

            // 가구 위에 그려진다.
            TilemapRenderer furniture = FurnitureLayer();
            var group = Player.GetComponentInChildren<SortingGroup>();
            Assert.AreEqual(furniture.sortingLayerID, group.sortingLayerID);
            Assert.Greater(group.sortingOrder, furniture.sortingOrder, "고양이가 가구 뒤에 그려진다");
        }

        [UnityTest]
        public IEnumerator Stand_WhereNothingToRestOn_NeverRests([Values("Bare", "BesideRug", "Farm")] string place)
        {
            if (place == "Farm")
            {
                // 집의 같은 칸에 깔개가 있어도 농장의 그 칸은 바닥이다.
                yield return LoadWild(
                    true, FarmRegionId, s_farmSpot, SeededDay, SeededMinute, null,
                    PlayModeTestHelpers.DecorSectionId,
                    PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, s_cell.x, s_cell.y)));
                Assert.IsTrue(Decor.TryGetPieceAt(s_cell, out DecorPiece _), "전제: 집에는 깔개가 있다");
                StandAt(s_cell);
            }
            else
            {
                yield return LoadOn(true, PlayModeTestHelpers.RugItemId, s_cell, 0);
                StandAt(place == "Bare" ? s_bareCell : s_cell + Vector2Int.right);
            }

            Rest().Advance(LongSeconds);

            Assert.IsFalse(Rest().IsResting, "깔개가 아닌 바닥에서 쉰다");
            Assert.AreEqual(0f, Rest().WaitedSeconds);
            Assert.IsFalse(Cat().IsResting);
        }

        [UnityTest]
        public IEnumerator Rest_AnyInput_IsAwakeInTheFrameThatReadsIt([Values] Stir stir)
        {
            yield return LoadOn(false, PlayModeTestHelpers.RugItemId, s_cell, 0);
            AddDevices();
            yield return null;
            yield return RestNow();
            RestFrameProbe probe = new GameObject(nameof(RestFrameProbe)).AddComponent<RestFrameProbe>();
            probe.Watch(Rest(), Cat(), Player, Mover);
            int presses = Player.ActCount + Player.RefusedCount;

            // 지금은 이번 프레임의 Update 뒤다. 넣은 입력은 다음 프레임의 첫머리에 읽힌다.
            int frame = Time.frameCount;
            Queue(stir);
            yield return null;
            yield return null;

            Assert.AreEqual(frame + 1, probe.FirstAwakeFrame, "입력을 읽은 프레임에 깨지 않았다");
            Assert.AreNotSame(Cat().Animator.Poses.GetSprite(CatPose.Sleep), probe.FirstAwakeSprite, "깬 프레임의 그림이 아직 웅크린 것이다");
            if (stir == Stir.MoveKey || stir == Stir.PadStick || stir == Stir.PadStickGently)
            {
                Assert.AreEqual(frame + 1, probe.FirstMovingFrame, "깨느라 첫 걸음이 늦었다");
            }

            if (stir == Stir.PadAct)
            {
                Assert.AreEqual(presses + 1, probe.PressCountWhenAwake, "깨느라 동작을 먹었다");
            }
        }

        [UnityTest]
        public IEnumerator Rest_ActWithChairInHand_PlacesItInTheSameFrame()
        {
            yield return LoadOn(
                false, PlayModeTestHelpers.CatnipPillowItemId, s_cell, 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, 1)));
            _ = Pad;
            SelectItem(PlayModeTestHelpers.ChairItemId);
            StandFacing(s_cell, Vector2Int.right);
            yield return null;
            yield return RestNow();
            Assert.AreEqual(s_cell + Vector2Int.right, Player.Offer.Cell, "전제: 쉬는 동안에도 앞 칸을 가리킨다");

            HoldAct();
            yield return null;

            Assert.AreEqual(2, Decor.PieceCount, "누른 프레임에 놓이지 않았다");
            AssertPiece(s_cell + Vector2Int.right, PlayModeTestHelpers.ChairItemId);
            ReleaseAct();
            yield return null;
            Assert.IsFalse(Rest().IsResting);
        }

        [UnityTest]
        public IEnumerator Stand_WhileSomethingIsHeld_DoesNotCountAndDriftDoes()
        {
            yield return LoadOn(true, PlayModeTestHelpers.RugItemId, s_cell, 0);
            HoldKeys(Key.Tab);
            yield return null;
            yield return null;
            Rest().Advance(LongSeconds);
            Assert.IsFalse(Rest().IsResting, "글쇠를 쥐고 있는데 쉰다");
            Assert.AreEqual(0f, Rest().WaitedSeconds);

            // 가만히 둔 스틱의 떨림은 누름이 아니다.
            HoldKeys();
            yield return null;
            yield return null;
            Rest().Advance(Controls().RestDelaySeconds * 0.5f);
            float waited = Rest().WaitedSeconds;
            Assert.Greater(waited, 0f, "전제: 놓은 뒤에는 센다");
            HoldStick(new Vector2(DriftingStick, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(waited, Rest().WaitedSeconds, "스틱의 떨림이 쉬기를 막는다");
        }

        [UnityTest]
        public IEnumerator Rest_WindowOpens_StandsUpAndCountsAgainAfterItCloses()
        {
            yield return LoadOn(true, PlayModeTestHelpers.WelcomeRugItemId, s_cell, 0);
            yield return RestNow();

            yield return OpenAlmanac();
            yield return null;
            Assert.IsFalse(Rest().IsResting, "창이 떴는데 쉬고 있다");
            Assert.IsFalse(Cat().IsResting);
            Rest().Advance(LongSeconds);
            Assert.IsFalse(Rest().IsResting, "창 뒤에서 쉬기 시작했다");

            yield return CloseAlmanac();
            yield return null;
            Rest().Advance(Controls().RestDelaySeconds * 0.9f);
            Assert.IsFalse(Rest().IsResting, "창이 떠 있던 시간까지 셌다");
            Rest().Advance(Controls().RestDelaySeconds * 0.2f);
            Assert.IsTrue(Rest().IsResting, "창을 닫은 뒤 다시 쉬지 않는다");
        }

        [UnityTest]
        public IEnumerator Rest_ForcedSleepTakesOver_StaysCurledThenWakesStanding()
        {
            yield return LoadOn(true, PlayModeTestHelpers.CatnipPillowItemId, s_cell, 0);
            yield return RestNow();
            CatStateDriver cat = Cat();
            Sprite curled = cat.Animator.Poses.GetSprite(CatPose.Sleep);

            // [정지] 라 웅크릴 때의 통 튐이 남아 있다. 다 흘려 보낸다.
            cat.Animator.Tick(1f);
            Assert.IsFalse(cat.Animator.IsNudging, "전제: 통 튐이 끝났다");

            RequestSleep(true);
            yield return null;
            yield return null;
            Assert.IsFalse(Rest().IsResting, "잠의 흐름이 시작됐는데 쉬기가 남아 있다");
            Assert.IsTrue(cat.IsAsleep);
            Assert.AreSame(curled, cat.Animator.Renderer.sprite, "쉬던 고양이가 일어났다가 쓰러진다");
            Assert.IsFalse(cat.Animator.IsNudging, "억지 잠이 이어받는데 깨는 통 튐이 났다");

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
            Rest().Advance(LongSeconds);
            Assert.IsFalse(Rest().IsResting, "잠의 흐름 중에 쉬기가 시작됐다");
            yield return DismissSummary();
            Assert.AreEqual(s_wakeCell, PlayerCell, "깨는 칸에서 깨어나야 한다");
            Assert.IsFalse(cat.IsAsleep);
            Assert.IsFalse(cat.IsResting);
            Assert.AreNotSame(curled, cat.Animator.Renderer.sprite, "깨어났는데 웅크린 채다");
        }

        [UnityTest]
        public IEnumerator Rest_SceneReloaded_NewSceneStandsInTheSavedCell()
        {
            yield return LoadOn(true, PlayModeTestHelpers.RugItemId, s_cell, 0);
            yield return RestNow();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.IsFalse(Rest().IsResting);
            Assert.IsFalse(Cat().IsResting);
            Assert.AreEqual(s_cell, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Rest_MovedOntoAnotherRugWithoutWalking_CountsAgain()
        {
            Vector2Int next = s_cell + Vector2Int.right;
            yield return LoadHome(
                true,
                s_cell,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    0,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, s_cell.x, s_cell.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, next.x, next.y)));
            yield return RestNow();

            StandAt(next);
            Rest().Advance(Tick);

            Assert.IsFalse(Rest().IsResting, "옮겨졌는데 그대로 쉬고 있다");
            Assert.AreEqual(next, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Rest_PieceTakenFromUnderneath_StandsUp()
        {
            yield return LoadOn(true, PlayModeTestHelpers.CatnipPillowItemId, s_cell, 0);
            yield return RestNow();
            SelectRod();

            Assert.IsTrue(Decor.UseAt(s_cell), "발밑의 쿠션을 거두지 못했다");
            Rest().Advance(Tick);

            AssertNoPiece(s_cell);
            Assert.IsFalse(Rest().IsResting, "가구가 없는데 쉬고 있다");
            Assert.IsFalse(Cat().IsResting);
        }

        [UnityTest]
        public IEnumerator Rest_SaveClockOfferAndGuide_AreUntouched()
        {
            // 두 의자 사이의 깔개. 오른쪽 의자를 보고 서서, 쉬는 동안에도 제안이 그대로여야 한다.
            yield return LoadHome(
                true,
                s_cell,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    0,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, s_cell.x, s_cell.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, s_cell.x - 1, s_cell.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, s_cell.x + 1, s_cell.y)));
            StandFacing(s_cell, Vector2Int.right);
            yield return null;
            string file = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Services.Get<SaveSystem>().Save();
            byte[] before = File.ReadAllBytes(file);
            ActionOffer offer = Player.Offer;
            Assert.IsTrue(offer.HasAction, "전제: 의자를 가리킨다");
            int minute = Cycle.MinuteOfDay;
            float idle = GuideIdleSeconds();

            yield return RestNow();
            Services.Get<SaveSystem>().Save();

            CollectionAssert.AreEqual(before, File.ReadAllBytes(file), "쉬는 것이 저장을 바꿨다");
            Assert.IsTrue(offer.SameAs(Player.Offer), "쉬기 시작하자 동작 버튼의 대상이 바뀌었다");
            Assert.AreEqual(minute, Cycle.MinuteOfDay, "쉬는 것이 시계를 바꿨다");
            Assert.GreaterOrEqual(GuideIdleSeconds(), idle, "쉬는 것을 안내가 진전으로 쳤다");
        }

        [UnityTest]
        public IEnumerator Load_OldLayoutWithPillowInTheOnlyGap_CatWalksOutOverIt()
        {
            // 의자로 두른 구석의 하나뿐인 틈에 쿠션이 있는 옛 저장. 전에는 갇힌 고양이를 깨는 자리로 옮겼다. 이제는 쿠션을 밟고 나온다.
            var corner = new Vector2Int(7, 1);
            var gap = new Vector2Int(6, 1);
            yield return LoadHome(
                false,
                corner,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    0,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, 7, 2),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.CatnipPillowItemId, gap.x, gap.y)));

            Assert.AreEqual(corner, PlayerCell, "길이 있는데 고양이를 옮겼다");
            Assert.AreEqual(0, DecorWarningCount, "옛 저장을 읽는데 꾸미기의 경고가 났다");
            AssertPiece(gap, PlayModeTestHelpers.CatnipPillowItemId);
            HoldStick(Vector2.left);
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell == gap + Vector2Int.left, "쿠션을 밟고 빠져나옴");
            ReleaseStick();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Advance_WaitingRestingWakingAndAPress_DoesNotAllocate()
        {
            yield return LoadOn(true, PlayModeTestHelpers.CatnipPillowItemId, s_cell, 0);

            // 기기가 붙어 있어야 쥔 것을 묻는 고리가 돈다. 기기가 없으면 묶인 컨트롤이 하나도 없어 재는 것이 없다 (M10h S8).
            AddDevices();
            yield return null;
            PlayerRest rest = Rest();
            yield return RestNow();
            Mover.Teleport(World.CurrentRegion.CellToWorld(s_cell + Vector2Int.right));
            rest.Advance(Tick);
            Assert.IsFalse(rest.IsResting, "전제: 한 번 쉬었다 깼다");
            Vector3 on = World.CurrentRegion.CellToWorld(s_cell);
            Vector3 off = World.CurrentRegion.CellToWorld(s_cell + Vector2Int.right);
            float delay = Controls().RestDelaySeconds;

            // 게임의 어느 동작에도 묶이지 않은 글쇠 하나. 누름은 입력의 갱신을 지나 PlayerRest 의 콜백으로 온다.
            // 입력의 갱신 (InputSystem.Update) 은 에디터에서 스스로 할당하므로 재지 않는다 (실측, M10h S8). 그 사이사이의 PlayerRest 쪽 길을 조각마다 잰다.
            Keyboard keys = Keys;
            var down = new KeyboardState(Key.P);
            var up = default(KeyboardState);

            // 기다리다 웅크린다.
            Action settle = () =>
            {
                Mover.Teleport(on);
                rest.Advance(Tick);
                rest.Advance(delay);
                rest.Advance(Tick);
            };

            // 누름이 온 뒤: 깨고, 쥐고 있는 동안에는 (쥔 것을 묻는 고리가 눌린 컨트롤을 만난다) 눕지 않는다.
            Action stirred = () =>
            {
                rest.Advance(Tick);
                rest.Advance(delay);
            };

            // 뗀 뒤: 다시 웅크린다.
            Action released = () =>
            {
                rest.Advance(Tick);
                rest.Advance(delay);
                rest.Advance(Tick);
            };

            // 옮겨져 깬다.
            Action moved = () =>
            {
                Mover.Teleport(off);
                rest.Advance(Tick);
            };

            // 첫 호출의 지연 초기화를 재지 않게 같은 길을 한 번 미리 지난 뒤 (isMeasured 가 false) 잰다.
            // 걸음마다 누름이 실제로 닿았는지 본다. 닿지 않으면 재는 것이 누름의 길이 아니다.
            for (int pass = 0; pass < 2; pass++)
            {
                bool isMeasured = pass > 0;
                Run(settle, isMeasured);
                Assert.IsTrue(rest.IsResting, "전제: 웅크렸다");
                InputSystem.QueueStateEvent(keys, down);
                InputSystem.Update();
                Run(stirred, isMeasured);
                Assert.IsFalse(rest.IsResting, "전제: 누름이 깨웠고, 쥐고 있는 동안에는 눕지 않는다");
                InputSystem.QueueStateEvent(keys, up);
                InputSystem.Update();
                Run(released, isMeasured);
                Assert.IsTrue(rest.IsResting, "전제: 뗀 뒤 다시 웅크렸다");
                Run(moved, isMeasured);
                Assert.IsFalse(rest.IsResting, "전제: 옮겨져 깼다");
                Assert.AreEqual(0f, rest.WaitedSeconds, "전제: 깬 뒤에는 처음부터 다시 센다");
            }
        }

        private static void Run(Action step, bool isMeasured)
        {
            if (isMeasured)
            {
                Assert.That(() => step(), Is.Not.AllocatingGCMemory());
            }
            else
            {
                step();
            }
        }

        // ------------------------------------------------------------------ 도우미

        private IEnumerator LoadOn(bool isFrozen, string id, Vector2Int cell, int level, string bag = null)
        {
            yield return LoadHome(
                isFrozen,
                cell,
                bag,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(level, PlayModeTestHelpers.PieceJson(id, cell.x, cell.y)));
            AssertPiece(cell, id);
            Assert.AreEqual(cell, PlayerCell, "전제: 가구 위에 서 있다");
        }

        // 기다림을 건너뛰고 가구의 가운데에 다 앉은 데까지 흘린다.
        private IEnumerator RestNow()
        {
            Rest().Advance(Controls().RestDelaySeconds);
            Rest().Advance(Controls().RestSettleSeconds);
            Assert.IsTrue(Rest().IsResting, "전제: 쉬고 있다");
            yield return null;
            yield return null;
            Assert.IsTrue(Rest().IsResting, "전제: 아무것도 누르지 않으면 계속 쉰다");
        }

        private void AddDevices()
        {
            // 처음 부를 때 배치 모드의 입력 설정까지 맞춘다.
            _ = Pad;
            _ = Keys;
            _ = ControlTouch;
            _mouse = InputSystem.AddDevice<Mouse>(MouseName);
            _pen = InputSystem.AddDevice<Pen>(PenName);
        }

        private void Queue(Stir stir)
        {
            // HUD 와 조이스틱 구역 어느 쪽도 아닌 화면의 오른쪽 위 안쪽.
            var point = new Vector2(Screen.width * 0.6f, Screen.height * 0.6f);
            switch (stir)
            {
                case Stir.Finger:
                    PlayModeTestHelpers.QueueTouch(ControlTouch, TapFinger, TouchPhase.Began, point);
                    break;
                case Stir.FingerTapWithinOneFrame:
                    PlayModeTestHelpers.QueueTouch(ControlTouch, TapFinger, TouchPhase.Began, point);
                    PlayModeTestHelpers.QueueTouch(ControlTouch, TapFinger, TouchPhase.Ended, point);
                    break;
                case Stir.MouseLeft:
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                    break;
                case Stir.MouseRight:
                    InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Right));
                    break;
                case Stir.Pen:
                    InputSystem.QueueStateEvent(_pen, new PenState { position = point }.WithButton(PenButton.Tip));
                    break;
                case Stir.MoveKey:
                    HoldKeys(Key.D);
                    break;
                case Stir.OtherKey:
                    HoldKeys(Key.P);
                    break;
                case Stir.PadStick:
                    HoldStick(Vector2.right);
                    break;
                case Stir.PadStickGently:
                    // 누름으로 치는 값 (0.5) 보다 작지만 걷는다. 걷기로만 안다.
                    HoldStick(new Vector2(GentleStick, 0f));
                    break;
                case Stir.PadAct:
                    HoldAct();
                    break;
                case Stir.PadDpad:
                    InputSystem.QueueStateEvent(Pad, new GamepadState(GamepadButton.DpadUp));
                    break;
                case Stir.PadShoulder:
                    InputSystem.QueueStateEvent(Pad, new GamepadState(GamepadButton.LeftShoulder));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stir));
            }
        }

        private TilemapRenderer FurnitureLayer()
        {
            foreach (TilemapRenderer renderer in World.CurrentRegion.GetComponentsInChildren<TilemapRenderer>())
            {
                if (renderer.name == "Decor")
                {
                    return renderer;
                }
            }

            Assert.Fail("꾸미기 층이 없다");
            return null;
        }

        private static PlayerRest Rest()
        {
            PlayerRest rest = Object.FindAnyObjectByType<PlayerRest>();
            Assert.IsNotNull(rest, "Game 씬에 PlayerRest 가 없다");
            return rest;
        }

        private CatStateDriver Cat()
        {
            return Player.GetComponent<CatStateDriver>();
        }

        private static ControlSettings Controls()
        {
            return PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
        }

        private static float GuideIdleSeconds()
        {
            FieldInfo field = typeof(GuideController).GetField("_hintTimer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "GuideController 에 _hintTimer 가 없다 (이름이 바뀌었으면 여기도 고친다)");
            return ((GuideHintTimer)field.GetValue(Object.FindAnyObjectByType<GuideController>())).IdleSeconds;
        }

        private static void RemoveDevice(InputDevice device)
        {
            if (device != null && device.added)
            {
                InputSystem.RemoveDevice(device);
            }
        }

        // 그 프레임에 그려질 모습을 적는다: 모든 LateUpdate 가 끝난 뒤, 그리기 직전.
        [DefaultExecutionOrder(30000)]
        private sealed class RestFrameProbe : MonoBehaviour
        {
            private PlayerRest _rest;
            private CatStateDriver _cat;
            private PlayerController _player;
            private CatMover _mover;

            public int FirstAwakeFrame { get; private set; } = -1;

            public int FirstMovingFrame { get; private set; } = -1;

            public int PressCountWhenAwake { get; private set; }

            public Sprite FirstAwakeSprite { get; private set; }

            private void LateUpdate()
            {
                if (FirstMovingFrame < 0 && _mover.IsMoving)
                {
                    FirstMovingFrame = Time.frameCount;
                }

                if (FirstAwakeFrame < 0 && !_rest.IsResting && !_cat.IsResting)
                {
                    FirstAwakeFrame = Time.frameCount;
                    FirstAwakeSprite = _cat.Animator.Renderer.sprite;
                    PressCountWhenAwake = _player.ActCount + _player.RefusedCount;
                }
            }

            public void Watch(PlayerRest rest, CatStateDriver cat, PlayerController player, CatMover mover)
            {
                _rest = rest;
                _cat = cat;
                _player = player;
                _mover = mover;
            }
        }
    }
}
