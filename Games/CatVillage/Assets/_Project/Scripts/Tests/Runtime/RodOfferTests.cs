using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 물 앞의 낚싯대 들기 (M10f 고침 1): 가방에 낚싯대가 있는데 다른 것을 들었거나 빈손이면, 물을 보고 멈춰 섰을 때 옅게 권한다.
    /// 한 번 누르면 들기만 하고 다음 누름이 드리운다. 안내가 꺼져 있어도 같다. 누름은 가상 손가락이다.
    /// </summary>
    public sealed class RodOfferTests : SceneTestBase
    {
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string CatnipSeeds = "CatnipSeeds";
        private const int Day = 3;
        private const int Morning = 600;
        private const float PushSeconds = 0.6f;

        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _water = new Vector2Int(19, 11);

        private static ActionPadButton Button => Object.FindAnyObjectByType<ActionPadButton>();

        [UnityTest]
        public IEnumerator Water_RodInTheBag_OnePressHoldsIt_NextOneCasts([Values(false, true)] bool holdsSeeds)
        {
            yield return LoadAtWater(true, PlayModeTestHelpers.StarterBagJson());
            if (holdsSeeds)
            {
                SelectItem(CatnipSeeds);
                yield return null;
            }

            Assert.AreEqual(ActionKind.HoldRod, Player.Offer.Kind, "물 앞에서 할 일이 없다");
            Assert.AreEqual(_water, Player.Offer.Cell);
            Assert.IsTrue(Button.IsSoftShown, "물을 볼 때마다 할 일처럼 또렷하다");
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.RodItemId, out ItemDefinition rod));
            Assert.AreSame(rod.Icon, Button.ShownIcon, "버튼의 그림이 낚싯대가 아니다");

            yield return TouchActionButton();
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "낚싯대를 들지 않았다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "들기만 했는데 드리웠다");
            Assert.AreEqual(ActionKind.Cast, Player.Offer.Kind);
            Assert.IsFalse(Button.IsSoftShown);
            yield return TouchActionButton();
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "다시 눌렀는데 드리우지 않았다");
        }

        [UnityTest]
        public IEnumerator Water_NoRod_OffersNothing()
        {
            yield return LoadAtWater(true, PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeeds, 3)));
            Assert.IsFalse(Player.Offer.HasAction, "낚싯대가 없는데 떴다: " + Player.Offer.Kind);
        }

        [UnityTest]
        public IEnumerator Water_WhilePushingTheStick_IsQuiet_ThenOffersOnStopping()
        {
            yield return LoadAtWater(false, PlayModeTestHelpers.StarterBagJson());
            HoldStick(Vector2.up);
            yield return null;
            yield return null;
            float end = Time.realtimeSinceStartup + PushSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                Assert.AreNotEqual(ActionKind.HoldRod, Player.Offer.Kind, "지나가는 중인데 낚싯대를 권한다");
                yield return null;
            }

            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.HoldRod, "멈춰 서면 권함");
        }

        [UnityTest]
        public IEnumerator Water_WithACompanion_LeavesTheButtonToIt()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, 3, Day - 1));
            yield return LoadPets(true, FarmId, _shore, Day, PlayModeTestHelpers.StarterBagJson(), pets);
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 곁에 있다");
            StandFacing(_shore, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreNotEqual(ActionKind.HoldRod, Player.Offer.Kind, "동반을 쓰다듬던 자리를 빼앗았다");
        }

        [UnityTest]
        public IEnumerator Water_StandingWithACompanion_OffersThePetting()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, 3, Day - 1));
            yield return LoadPets(false, FarmId, _shore, Day, PlayModeTestHelpers.StarterBagJson(), pets);
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 곁에 있다");
            StandFacing(_shore, Vector2Int.up);
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    Assert.AreNotEqual(ActionKind.HoldRod, Player.Offer.Kind, "동반을 쓰다듬던 자리를 빼앗았다");
                    return Player.Offer.Kind == ActionKind.Pet;
                },
                "물가에 멈춰 서면 곁의 동반이 대상이 됨");
            Assert.AreEqual(ActionKind.Pet, Button.ShownKind);
        }

        private IEnumerator LoadAtWater(bool isFrozen, string bag)
        {
            yield return LoadWild(isFrozen, FarmId, _shore, Day, Morning, bag);
            StandFacing(_shore, Vector2Int.up);
            yield return null;
            yield return null;
        }
    }
}
