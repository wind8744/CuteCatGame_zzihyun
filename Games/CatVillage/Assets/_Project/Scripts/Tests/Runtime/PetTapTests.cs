using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 애완동물의 탭의 우선순위를 Game 씬에서 확인한다: 당기기, 던지기, 먹기, 주민의 대화가 먼저고, 애완동물의 탭은 평소의 이동 바로 앞의 한 갈래다.
    /// 걷던 중의 탭은 멈추고 받아들여지고, 걸어가는 동안 다른 곳을 누르면 기다리던 먹이가 버려지고, 도착한 순간의 선택으로 무엇을 할지 정한다.
    /// 애완동물은 길을 막지 않아 그 칸을 지나는 길이 그대로다. 판정과 프레임마다의 확인은 할당이 없다.
    /// Village 에서 시작하고 "pets" 섹션은 없다 (야생의 것뿐이다).
    /// </summary>
    public sealed class PetTapTests : SceneTestBase
    {
        // 장부의 빈 값.
        private const int NoDay = 0;
        private const int NoBond = 0;
        private const int NoProgress = 0;

        // 안내를 지우려고 흘리는 실제 시간 (초)과, 재는 호출 한 번이 흘리는 시간 (초).
        private const float NoticeClearSeconds = 10f;
        private const float MeasuredFrameSeconds = 0.016f;

        // 야생의 칸: 참새 (날 2) 와 수달 (날 3). 둘 다 Village 다.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _otterCell = new Vector2Int(16, 17);

        // 참새의 이웃, 수달의 이웃, 수달의 이웃이면서 연못의 물 (17, 16) 에 닿는 물가.
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);
        private readonly Vector2Int _besideOtter = new Vector2Int(15, 17);
        private readonly Vector2Int _shore = new Vector2Int(16, 16);
        private readonly Vector2Int _water = new Vector2Int(17, 16);

        // 참새에게서 먼 풀밭과, 걷기 시작하려고 누르는 먼 칸.
        private readonly Vector2Int _farFromSparrow = new Vector2Int(22, 13);
        private readonly Vector2Int _farAway = new Vector2Int(14, 13);

        // 참새의 칸을 지나는 곧은 길의 두 끝 (x = 29, y 13 ~ 18).
        private readonly Vector2Int _belowSparrow = new Vector2Int(29, 13);
        private readonly Vector2Int _aboveSparrow = new Vector2Int(29, 18);

        [UnityTest]
        public IEnumerator Tap_WhileFishing_PullsAndLeavesThePetAlone()
        {
            yield return LoadVillage(true, _shore, PlayModeTestHelpers.OtterVisitDay, null);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _otterCell);
            SelectRod();
            Assert.IsTrue(UseCell(_water), "전제: 물 칸의 탭");
            Assert.IsTrue(Fishing.IsActive, "전제: 줄을 드리웠다");
            Notice.Advance(NoticeClearSeconds);

            // 낚시 중의 탭은 어디를 누르든 당기기다. 기다리는 중의 당기기는 조용히 거둔다.
            Assert.IsTrue(UseCell(_otterCell), "낚시 중의 탭이 거절됐다");

            Assert.IsFalse(Fishing.IsActive, "당겼는데 줄이 그대로다");
            Assert.IsFalse(Notice.IsVisible, "낚시 중에 누른 애완동물의 칸이 안내를 냈다: " + Notice.Text);
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, NoProgress, false, NoBond, NoDay);
            Assert.AreEqual(_shore, PlayerCell, "당기기인데 걸었다");
        }

        [UnityTest]
        public IEnumerator Tap_PetCellWithTheRod_IsAPetTapNotACast()
        {
            yield return LoadVillage(true, _besideOtter, PlayModeTestHelpers.OtterVisitDay, null);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _otterCell);
            SelectRod();

            Assert.IsTrue(UseCell(_otterCell), "수달의 칸의 탭이 거절됐다");

            // 물가의 풀은 물이 아니다. 낚싯대는 먹이가 아니므로 먹이를 달라는 안내가 뜬다.
            Assert.IsFalse(Fishing.IsActive, "애완동물의 칸에 줄을 드리웠다");
            AssertNotice(PetHungryText);
            Assert.AreEqual(_besideOtter, PlayerCell, "닿는 칸인데 걸었다");
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, NoProgress, false, NoBond, NoDay);
        }

        [UnityTest]
        public IEnumerator Act_OwnCellOnAPetWithADish_OffersThePetAndEatsOneStepAway()
        {
            // M10d S4b (G1): 탭 길에서는 자기 칸의 탭이 애완동물보다 먹기가 먼저였다. 동작 버튼은 발밑의 애완동물이 먹기보다 먼저다 (ActionPickerTests).
            // 먹는 길은 애완동물에게서 비켜선 자리의 동작 버튼이다. 그동안 애완동물은 그대로다.
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1));
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, bag);
            StandAt(_sparrowCell);
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);

            ActionOffer onPet = Player.PickOffer();
            Assert.AreEqual(ActionKind.Pet, onPet.Kind, "요리를 든 채 애완동물의 칸에 서면 동작 버튼은 애완동물이다");
            Assert.AreEqual(_sparrowCell, onPet.Cell, "발밑의 애완동물이 대상이다");

            StandAt(_belowSparrow);
            Assert.AreEqual(ActionKind.Eat, Player.PickOffer().Kind, "전제: 애완동물에게서 비켜서면 동작 버튼은 먹기다");
            Assert.IsTrue(UseOwnCell(), "비켜선 자리의 먹기가 거절됐다");

            Assert.IsTrue(Cooking.IsFed, "비켜선 자리에서 동작 버튼을 눌렀는데 먹지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "먹은 요리가 줄지 않았다");
            AssertNotice(EatenText);
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
        }

        [UnityTest]
        public IEnumerator Tap_OwnCellOnAPetWithEmptyHand_IsThePetTap()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null);
            StandAt(_sparrowCell);
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");

            Assert.IsTrue(UseOwnCell(), "자기 칸의 탭이 거절됐다");

            AssertNotice(PetHungryText);
            Assert.IsFalse(Cooking.IsFed, "빈손인데 먹었다");
            Assert.AreEqual(_sparrowCell, PlayerCell, "자기 칸의 탭인데 걸었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
        }

        [UnityTest]
        public IEnumerator Tap_ResidentOnThePetCell_TalksInsteadOfFeeding()
        {
            yield return LoadVillage(false, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(2));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.IsTrue(Pets.CanUseAt(_sparrowCell), "전제: 주민이 오기 전에는 애완동물의 탭이다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            // 주민이 참새와 한 칸에 선다. 그 칸의 탭은 주민의 것이다 (선물과 대화가 먼저다).
            ResidentOf(MochiId).Place(World.CurrentRegion.CellToWorld(_sparrowCell), true);
            Assert.IsFalse(Pets.CanUseAt(_sparrowCell), "주민이 선 칸인데 애완동물의 탭이다");

            Assert.IsTrue(UseCell(_sparrowCell), "주민이 선 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "주민 옆에서 대사 창이 뜸");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);

            // 고른 것은 대사 창의 주기 버튼으로 주민에게 간다 (M10c R1).
            yield return GiveInDialogue();
            Assert.AreEqual(
                PlayModeTestHelpers.SparrowVisitDay, Residents.GetLastGiftDay(MochiId), "고른 것이 주민에게 선물로 가야 한다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "선물이 정확히 하나 줄어야 한다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
            yield return CloseDialogue();
        }

        // S5 에서 지움: 탭 걷기가 주제다 (걷는 중의 탭). 대신하는 시험: ActionPickerTests (발밑 애완동물 > 먹기) (M10d 분류표 B).
        [UnityTest]
        public IEnumerator Tap_PetCellWhileWalking_StopsAndIsAccepted()
        {
            yield return LoadVillage(false, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null);
            Assert.IsTrue(TapCell(_farAway), "전제: 먼 칸의 탭");
            Assert.IsTrue(Mover.IsMoving, "전제: 걷기 시작했다");

            Assert.IsTrue(TapCell(_sparrowCell), "걷던 중의 참새의 칸의 탭이 거절됐다");

            // 닿는 칸이라 그 호출 안에서 끝난다. 받아들인 탭이므로 걷던 길을 지운다.
            Assert.IsFalse(Mover.IsMoving, "애완동물의 탭이 걷던 길을 멈추지 않았다");
            AssertNotice(PetHungryText);
            yield return null;
            Assert.IsFalse(Mover.IsMoving, "멈춘 뒤에 다시 걸었다");
        }

        // S5 에서 지움: 탭 걷기가 주제다 (기다리던 먹이기를 다른 이동이 취소). 대기하는 일이 없다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator Tap_FarPetThenPlainMove_DropsTheWaitingFeed()
        {
            yield return LoadVillage(false, _farFromSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(3));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(TapCell(_sparrowCell), "먼 참새의 칸의 탭이 거절됐다");

            // 둘째 목적지는 참새에 닿는 빈 칸이다. 기다리던 먹이가 지워지지 않으면 도착했을 때 먹이가 줄어 이 테스트가 실패한다.
            // (참새에 닿지 않는 칸으로 가면 도착 때의 거리 검사가 대신 막아, 지우는 줄이 빠져도 통과한다.)
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_besideSparrow), "전제: 참새 옆의 칸은 걸을 수 있다");
            Assert.IsFalse(Pets.CanUseAt(_besideSparrow), "전제: 참새 옆의 칸에는 애완동물의 탭이 없다");
            Assert.IsTrue(
                Mathf.Max(Mathf.Abs(_besideSparrow.x - _sparrowCell.x), Mathf.Abs(_besideSparrow.y - _sparrowCell.y)) <= 1,
                "전제: 둘째 목적지가 참새에 닿는다");

            Assert.IsTrue(TapCell(_besideSparrow), "평소의 이동의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _besideSparrow, "나중에 누른 참새 옆의 칸에 도착함");
            yield return null;

            // 나중의 탭이 기다리던 먹이를 지웠다.
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "버린 먹이의 탭이 먹이를 줄였다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
            Assert.IsFalse(Notice.IsVisible, "버린 먹이의 탭이 안내를 냈다: " + Notice.Text);
        }

        // S5 에서 지움: 탭 걷기가 주제다 (가는 길에 고른 것을 풀면 도착해 묻기만). 동작 버튼은 걷지 않는다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator Tap_FarPetThenDeselect_ArrivesAndOnlyAsks()
        {
            yield return LoadVillage(false, _farFromSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(3));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(TapCell(_sparrowCell), "먼 참새의 칸의 탭이 거절됐다");

            // 걸어가는 동안 고른 칸을 다시 눌러 푼다. 무엇을 할지는 도착한 순간의 선택으로 정한다.
            TapSlot(Bag.SelectedIndex);
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것을 풀었다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && Notice.IsVisible, "참새 옆에 도착해 안내가 뜸");

            AssertNotice(PetHungryText);
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "고른 것을 풀었는데 먹이가 줄었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
        }

        // S5 에서 지움: 탭 걷기가 주제다 (애완동물 너머의 탭은 그 칸을 지나 걷기). 동작 버튼은 걷지 않는다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator Tap_CellBeyondThePet_WalksThroughItsCell()
        {
            yield return LoadVillage(false, _belowSparrow, PlayModeTestHelpers.SparrowVisitDay, null);
            Time.timeScale = FastTimeScale;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Region region = World.CurrentRegion;

            // 참새가 서 있어도 그 칸은 걸을 수 있고 탭으로 찾아지는 대상이 없다.
            Assert.IsTrue(region.WalkGrid.IsWalkable(_sparrowCell), "참새가 선 칸이 막혔다");
            Assert.IsFalse(region.TryGetInteractableAt(_sparrowCell, out Interactable _), "참새가 탭으로 찾아지는 대상이 됐다");

            // 곧은 길이 유일한 최단 길이다. 그 길은 참새의 칸을 지난다.
            var path = new List<Vector2Int>();
            Assert.IsTrue(
                new GridPathfinder().TryFindPath(region.WalkGrid, _belowSparrow, _aboveSparrow, path), "참새의 칸 너머로 가는 길이 없다");
            var expected = new List<Vector2Int>
            {
                new Vector2Int(29, 14),
                _sparrowCell,
                new Vector2Int(29, 16),
                new Vector2Int(29, 17),
                _aboveSparrow,
            };
            CollectionAssert.AreEqual(expected, path, "길이 참새의 칸을 지나는 곧은 길이 아니다");

            Assert.IsTrue(TapCell(_aboveSparrow), "참새 너머의 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _aboveSparrow, "참새의 칸을 지나 그 너머에 도착함");

            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
        }

        [UnityTest]
        public IEnumerator CanUseAtAndAdvance_Measured_DoNotAllocate()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate ask = AskSparrowCellOnce;
            ask();
            TestDelegate advance = AdvanceOnce;
            advance();

            Assert.That(ask, Is.Not.AllocatingGCMemory());
            Assert.That(advance, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 판정의 끝까지 갔다: 그 칸에 탭이 있다.
            Assert.IsTrue(Pets.CanUseAt(_sparrowCell), "참새가 선 칸에 탭이 없다");
            Assert.IsFalse(Pets.CanUseAt(_besideSparrow), "아무도 없는 칸에 탭이 있다");
        }

        private void AskSparrowCellOnce()
        {
            Pets.CanUseAt(_sparrowCell);
            Pets.CanUseAt(_besideSparrow);
        }

        private void AdvanceOnce()
        {
            Pets.Advance(MeasuredFrameSeconds);
        }

        // Village 의 그 칸에서 그 날 10:00 에 시작한다. "pets" 섹션은 없다. inventoryJson 이 null 이면 시작 가방이다.
        private IEnumerator LoadVillage(bool isFrozen, Vector2Int catCell, int day, string inventoryJson)
        {
            yield return LoadPets(isFrozen, PlayModeTestHelpers.VillageRegionId, catCell, day, inventoryJson, null);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "전제: Village 에서 시작한다");
            Assert.AreEqual(day, Cycle.Day, "전제: 심은 날짜");
        }

        // 시작 가방의 칸 4 에 Clover 를 count 개 든 가방.
        private static string CloverBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, count));
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }
    }
}
