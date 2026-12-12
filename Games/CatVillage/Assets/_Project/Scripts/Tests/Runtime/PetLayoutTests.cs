using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 애완동물의 화면 배치를 Game 씬에서 확인한다: 안내 열하나가 가장 넓은 수로도 판 안에 들어가고,
    /// 애완동물 오브젝트는 Game 씬의 Pets 아래에 꺼진 채 저장돼 있고, 켜지면 작아진 그림의 발이 칸의 아랫변에 닿고 표시가 그 위에 뜬다.
    /// 전부 [정지] 다.
    /// </summary>
    public sealed class PetLayoutTests : SceneTestBase
    {
        private const string PlateName = "Plate";
        private const string LabelName = "Label";
        private const string DecorRootName = "Decor";
        private const string PetNamePrefix = "Pet";
        private const string SpriteName = "Sprite";
        private const string BadgeName = "Badge";

        // 판의 양쪽 여백의 합 (px).
        private const float PlatePadding = 32f;

        // 그림과 표시의 정렬 순서. 고양이(10)의 바로 아래와 바로 위다.
        private const int SpriteSortingOrder = 9;
        private const int BadgeSortingOrder = 11;

        // 칸의 절반, 작아진 그림의 폭 (칸), 자리의 허용 오차 (칸).
        private const float HalfCell = 0.5f;
        private const float ShownWidth = 0.45f;
        private const float PlaceTolerance = 0.02f;

        // 가장 넓은 수: 길들이는 진행 2/3 과 하트 5/5.
        private const int WidestProgress = 2;
        private const string WidestProgressText = "2/3";
        private const string WidestHeartsText = "5/5";

        private const int ThirdDay = 3;

        // 집의 한가운데와, 빈 집의 첫 후보 칸.
        private readonly Vector2Int _center = new Vector2Int(4, 3);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);

        [UnityTest]
        public IEnumerator Notices_EveryPetText_FitsThePlate()
        {
            yield return LoadGameFrozen();
            Transform plate = Notice.transform.Find(PlateName);
            Assert.IsNotNull(plate, NoticeName + " 아래에 판이 없다");
            Transform labelTransform = plate.Find(LabelName);
            Assert.IsNotNull(labelTransform, NoticeName + " 의 판 아래에 글자가 없다");
            TMP_Text label = labelTransform.GetComponent<TMP_Text>();
            Assert.IsNotNull(label, NoticeName + " 의 글자에 TMP_Text 가 없다");
            float limit = ((RectTransform)plate).rect.width - PlatePadding;
            EventBus bus = Services.Get<EventBus>();

            int tameFeeds = PlayModeTestHelpers.PetTameFeeds;
            int maxHearts = PlayModeTestHelpers.PetMaxHearts;
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Hungry, 0, 0), PetHungryText);
            AssertFits(
                bus, label, limit, new PetNotice(PetNoticeKind.Liked, WidestProgress, tameFeeds), PetLikedPrefix + WidestProgressText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Befriended, 0, 0), PetBefriendedText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.BefriendedHome, 0, 0), PetBefriendedHomeText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Fed, maxHearts, maxHearts), PetFedPrefix + WidestHeartsText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.AlreadyFed, 0, 0), PetAlreadyFedText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.NotFood, 0, 0), PetNotFoodText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Sulking, 0, 0), PetSulkingText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Follows, 0, 0), PetFollowsText);
            AssertFits(bus, label, limit, new PetNotice(PetNoticeKind.Stays, 0, 0), PetStaysText);
            AssertFits(
                bus, label, limit, new PetNotice(PetNoticeKind.Hearts, maxHearts, maxHearts), PetHeartsPrefix + WidestHeartsText);
        }

        [UnityTest]
        public IEnumerator Scene_PetObjects_AreUnderThePetsRoot()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(1, Cycle.Day, "전제: 날 1 에는 야생의 것이 없다");
            Transform root = Pets.transform;
            Assert.AreEqual(PetsRootName, root.name, "애완동물의 주인의 이름");
            Assert.IsNull(root.parent, PetsRootName + " 가 씬의 루트가 아니다");
            Assert.AreEqual(PetData.PetCount, root.childCount, PetsRootName + " 아래의 오브젝트의 수");

            for (int i = 0; i < PetData.PetCount; i++)
            {
                string petName = PetNamePrefix + i.ToString(CultureInfo.InvariantCulture);
                Transform child = root.GetChild(i);
                Assert.AreEqual(petName, child.name, PetsRootName + " 아래의 순서");
                Assert.AreSame(PetObject(i).transform, child, petName + " 이 그 자리의 오브젝트가 아니다");
                Assert.IsFalse(child.gameObject.activeSelf, petName + " 이 켜져 있다");
                Assert.IsNull(child.GetComponent<Interactable>(), petName + " 이 탭으로 찾아지는 대상이다");

                Transform sprite = child.Find(SpriteName);
                Assert.IsNotNull(sprite, petName + " 아래에 그림이 없다");
                Assert.AreEqual(
                    SpriteSortingOrder, sprite.GetComponent<SpriteRenderer>().sortingOrder, petName + " 의 그림의 정렬 순서");
                Transform badge = child.Find(BadgeName);
                Assert.IsNotNull(badge, petName + " 아래에 표시가 없다");
                Assert.AreEqual(
                    BadgeSortingOrder, badge.GetComponent<SpriteRenderer>().sortingOrder, petName + " 의 표시의 정렬 순서");
            }

            // 루트의 순서: Decor < Pets < UI_Hud.
            GameObject decorRoot = GameObject.Find(DecorRootName);
            GameObject hudRoot = GameObject.Find(HudCanvasName);
            Assert.IsTrue(decorRoot != null, "게임 씬에 루트가 없다: " + DecorRootName);
            Assert.IsTrue(hudRoot != null, "게임 씬에 루트가 없다: " + HudCanvasName);
            Assert.IsNull(decorRoot.transform.parent, DecorRootName + " 가 씬의 루트가 아니다");
            Assert.IsNull(hudRoot.transform.parent, HudCanvasName + " 가 씬의 루트가 아니다");
            Assert.Less(decorRoot.transform.GetSiblingIndex(), root.GetSiblingIndex(), PetsRootName + " 가 " + DecorRootName + " 보다 앞이다");
            Assert.Less(root.GetSiblingIndex(), hudRoot.transform.GetSiblingIndex(), PetsRootName + " 가 " + HudCanvasName + " 보다 뒤다");
        }

        [UnityTest]
        public IEnumerator Pet_Shown_StandsOnTheCellFloorWithTheBadgeAbove()
        {
            // 오늘 먹인 친구라 하트가 떠 있다.
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetStartBond, ThirdDay));
            yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, ThirdDay, null, pets);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Pet pet = PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
            Assert.AreSame(PetData.FedBadge, pet.BadgeSprite, "전제: 오늘 먹은 친구의 표시는 하트다");

            SpriteRenderer sprite = pet.transform.Find(SpriteName).GetComponent<SpriteRenderer>();
            SpriteRenderer badge = pet.transform.Find(BadgeName).GetComponent<SpriteRenderer>();
            Vector3 cellCenter = World.CurrentRegion.CellToWorld(_firstSpot);

            Assert.AreEqual(cellCenter.y - HalfCell, sprite.bounds.min.y, PlaceTolerance, "그림의 발이 칸의 아랫변에 닿지 않는다");
            Assert.AreEqual(ShownWidth, sprite.bounds.size.x, PlaceTolerance, "작아진 그림의 폭");
            Assert.AreEqual(cellCenter.x, sprite.bounds.center.x, PlaceTolerance, "그림이 칸의 가운데에 있지 않다");
            Assert.IsTrue(badge.gameObject.activeInHierarchy, "표시가 꺼져 있다");
            Assert.Greater(badge.bounds.center.y, sprite.bounds.center.y, "표시가 그림보다 위에 있지 않다");
        }

        // 버스에 그 안내를 내고, 글자가 기대한 것이고 판의 폭 안에 들어가는지 본다.
        private void AssertFits(EventBus bus, TMP_Text label, float limit, PetNotice notice, string expected)
        {
            bus.Publish(notice);

            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.GetPreferredValues().x, limit, "안내의 글자가 판을 넘친다: " + expected);
        }
    }
}
