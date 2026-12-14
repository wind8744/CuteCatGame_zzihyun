using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 함께 다니는 애완동물과 동작 버튼 (M10d R1): 동반은 늘 곁(이웃 칸)에 있어 이웃 물러서기로 고르면 버튼을 독차지한다.
    /// 그래서 동반은 마주 보거나 발밑일 때만 쓰다듬기이고, 곁에 있는 동안 요리를 들면 먹기, 수확물을 들거나 빈손이면 쓰다듬기가 아니다.
    /// 실제 씬에서 동반을 놓고(저장의 동반) 플레이어의 제안을 읽는다. 순수 규칙은 EditMode ActionPickerTests 가 본다.
    /// </summary>
    public sealed class CompanionOfferTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string CatnipItemId = "Catnip";
        private const int ThirdDay = 3;
        private const int SecondDay = 2;
        private const int Bond = 6;
        private const int OneItem = 1;

        // Farm 의 (6, 8) 에 서면 동반은 서쪽 (5, 8) 에 놓인다 (PetFollowTests 와 같다). 오른쪽(7, 8)은 빈 풀밭이다.
        private readonly Vector2Int _catCell = new Vector2Int(6, 8);
        private readonly Vector2Int _companionCell = new Vector2Int(5, 8);

        [UnityTest]
        public IEnumerator CompanionBeside_HoldingDish_OffersEat()
        {
            yield return LoadWithCompanion(
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneItem)));
            yield return Face(Vector2Int.right);
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind, "곁에 동반이 있어도 요리를 들면 먹기다: " + Player.Offer.Kind + " " + Player.Offer.Cell);
        }

        [UnityTest]
        public IEnumerator CompanionBeside_HoldingCrop_DoesNotOfferPet()
        {
            yield return LoadWithCompanion(PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, OneItem)));
            yield return Face(Vector2Int.right);
            Assert.AreNotEqual(ActionKind.Pet, Player.Offer.Kind, "등 뒤·곁의 동반이 수확물을 든 버튼을 차지했다");
        }

        [UnityTest]
        public IEnumerator CompanionBeside_EmptyHanded_OffersNothing_FacingIt_OffersPet()
        {
            yield return LoadWithCompanion(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            yield return Face(Vector2Int.right);
            Assert.IsFalse(Player.Offer.HasAction, "빈손에 곁의 동반만 있는데 할 일이 있다: " + Player.Offer.Kind + " " + Player.Offer.Cell);

            yield return Face(Vector2Int.left);
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "동반을 마주 보면 쓰다듬기다");
            Assert.AreEqual(_companionCell, Player.Offer.Cell, "마주 본 동반의 칸");
        }

        private IEnumerator LoadWithCompanion(string inventoryJson)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
            yield return LoadPets(true, FarmRegionId, _catCell, ThirdDay, inventoryJson, pets);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: 참새가 동반이다");
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell), "전제: 동반이 놓였다");
            Assert.AreEqual(_companionCell, cell, "전제: 동반은 고양이의 서쪽에 있다");
        }

        // 걷지 않고 방향만 정한 뒤, 제안이 새로 고쳐지게 한 프레임 넘긴다.
        private IEnumerator Face(Vector2Int facing)
        {
            StandFacing(_catCell, facing);
            yield return null;
            Assert.AreEqual(facing, Player.Facing, "전제: " + facing + " 을 본다");
        }
    }
}
