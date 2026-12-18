using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감의 애완동물 탭을 Game 씬에서 확인한다: 친구가 된 종만 이름과 하트가 드러나고, 친해지는 중인 종은 아직 실루엣이다.
    /// 친구와 하트는 "pets" 섹션에서 읽는다 (도감이 저장하지 않는다). 먹는 것은 보여 주지 않는다 (표시가 없다).
    /// 칸의 순서는 Sparrow 0, Squirrel 1, Otter 2 다. 집에서 시작하고 전부 [정지] 다.
    /// </summary>
    public sealed class AlmanacPetTests : SceneTestBase
    {
        private const int SparrowCell = 0;
        private const int SquirrelCell = 1;
        private const int OtterCell = 2;
        private const int PetCellCount = 3;

        // 친밀도 8 은 하트 둘이다 (하트 하나에 4, 최대 20 이라 하트는 다섯까지).
        private const int TwoHeartBond = 8;
        private const int TwoHearts = 2;
        private const string TwoHeartsDetail = "Hearts 2/5";

        // 먹이를 두 번 받았고 아직 친구가 아니다 (세 번째에 친구가 된다).
        private const int AlmostTamed = 2;
        private const int NoDay = 0;
        private const int NoBond = 0;
        private const int FirstDay = 1;

        private const int TabCount = 8;
        private const string PetsTitle = "Pets";
        private const string NeighborsTitle = "Neighbors";

        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator NewGame_PetsAreUnknown()
        {
            yield return LoadHome(true, _homeFloor, null);

            yield return OpenPets();

            Assert.AreEqual(PetCellCount, AlmanacWindow.CellCount, "애완동물의 칸의 수");
            AssertProgress("0/3");
            Assert.AreEqual(0, Almanac.GetProgress(PlayModeTestHelpers.PetsTab), "주인이 센 진행");
            Assert.AreEqual(PetCellCount, Almanac.GetTotal(PlayModeTestHelpers.PetsTab), "주인이 센 채울 수");
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.PetsTab), "친구가 없는데 다 찼다");
            for (int cell = 0; cell < PetCellCount; cell++)
            {
                AssertCell(cell, PlayModeTestHelpers.UnknownName, false);
                Assert.IsEmpty(AlmanacWindow.GetCellDetail(cell), "모르는 종의 자세한 줄: " + Text(cell));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Friend_IsKnownWithHearts()
        {
            yield return LoadWithPets(PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay));
            Assert.IsTrue(Pets.IsFriend(PlayModeTestHelpers.SparrowPetId), "전제: 참새가 친구다");
            Assert.AreEqual(TwoHearts, Pets.GetHearts(PlayModeTestHelpers.SparrowPetId), "전제: 참새의 하트");

            yield return OpenPets();

            // 최대 하트는 애완동물의 모델과 같은 식에서 나온다. 어긋나면 이 글자가 달라진다.
            AssertCell(SparrowCell, PlayModeTestHelpers.SparrowPetId, true);
            Assert.AreEqual(TwoHeartsDetail, AlmanacWindow.GetCellDetail(SparrowCell), "친구의 자세한 줄");
            AssertCell(SquirrelCell, PlayModeTestHelpers.UnknownName, false);
            AssertCell(OtterCell, PlayModeTestHelpers.UnknownName, false);
            AssertProgress("1/3");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Taming_IsStillUnknown()
        {
            yield return LoadWithPets(
                PlayModeTestHelpers.PetJson(PlayModeTestHelpers.SparrowPetId, AlmostTamed, NoDay, NoBond, FirstDay));
            Assert.AreEqual(AlmostTamed, Pets.GetTameCount(PlayModeTestHelpers.SparrowPetId), "전제: 먹이를 두 번 받았다");
            Assert.IsFalse(Pets.IsFriend(PlayModeTestHelpers.SparrowPetId), "전제: 아직 친구가 아니다");

            yield return OpenPets();

            AssertCell(SparrowCell, PlayModeTestHelpers.UnknownName, false);
            Assert.IsEmpty(AlmanacWindow.GetCellDetail(SparrowCell), "친해지는 중인 종의 자세한 줄");
            AssertProgress("0/3");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Cells_ShowPetSprites()
        {
            // 아는 칸도 모르는 칸도 그 종의 그림이다 (모르는 칸은 같은 그림의 실루엣이다).
            yield return LoadWithPets(PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay));
            string[] petIds =
            {
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.SquirrelPetId, PlayModeTestHelpers.OtterPetId,
            };

            yield return OpenPets();

            Assert.AreEqual(PetCellCount, AlmanacData.PetCount, "전제: 도감의 종의 수");
            for (int cell = 0; cell < PetCellCount; cell++)
            {
                PetDefinition pet = AlmanacData.GetPet(cell);
                Assert.AreEqual(petIds[cell], pet.Id, "칸의 순서: " + Text(cell));
                // 칸의 그림은 UI 그림이다 (월드의 그림은 256² 캔버스에 작게 놓여 있어 칸에 넣으면 점이 된다. M11c S20).
                Assert.IsTrue(pet.Portrait != null, "종에 UI 그림이 없다: " + pet.Id);
                Assert.AreSame(pet.Portrait, AlmanacWindow.GetCellSprite(cell), "칸의 그림: " + pet.Id);
                Assert.AreSame(PetData.GetPet(cell).Portrait, AlmanacWindow.GetCellSprite(cell), "칸의 그림이 종의 표와 다르다: " + pet.Id);
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator AllFriends_CompleteCategory()
        {
            yield return LoadWithPets(
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, TwoHeartBond, NoDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, TwoHeartBond, NoDay));

            yield return OpenPets();

            AssertCell(SparrowCell, PlayModeTestHelpers.SparrowPetId, true);
            AssertCell(SquirrelCell, PlayModeTestHelpers.SquirrelPetId, true);
            AssertCell(OtterCell, PlayModeTestHelpers.OtterPetId, true);
            AssertProgress("3/3");
            Assert.IsTrue(Almanac.IsComplete(PlayModeTestHelpers.PetsTab), "셋이 다 친구인데 다 차지 않았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator PetCells_HaveNoMarks()
        {
            // 먹는 것을 알려 주는 곳을 두지 않는다. 친구의 칸에도 표시가 없다.
            yield return LoadWithPets(PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay));

            // 주민 탭을 먼저 보고 온다: 그 탭이 켠 표시가 남지 않는다.
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.NeighborsTab);
            Assert.Greater(AlmanacWindow.GetMarkCount(SparrowCell), 0, "전제: 주민 탭의 첫 칸에는 표시가 켜져 있다");
            yield return ClickAlmanacTab(PlayModeTestHelpers.PetsTab);

            Assert.IsTrue(AlmanacWindow.IsCellKnown(SparrowCell), "전제: 친구의 칸이다");
            for (int cell = 0; cell < PetCellCount; cell++)
            {
                Assert.AreEqual(0, AlmanacWindow.GetMarkCount(cell), "애완동물의 칸에 표시가 켜져 있다: " + Text(cell));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Pets_AreNotSavedInAlmanacSection()
        {
            yield return LoadWithPets(PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay));
            Assert.AreEqual(1, Almanac.GetProgress(PlayModeTestHelpers.PetsTab), "전제: 도감이 친구를 센다");

            Saver.SaveNow();

            // 친구는 애완동물의 섹션에만 있다. 도감의 섹션은 새 게임의 것과 같다.
            Assert.AreEqual(
                PlayModeTestHelpers.EmptyAlmanacJson,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "애완동물이 도감의 섹션에 저장됐다");
        }

        [UnityTest]
        public IEnumerator Tabs_AreEightAfterPetsAndNeighbors()
        {
            yield return LoadHome(true, _homeFloor, null);

            yield return OpenAlmanac();

            Assert.AreEqual(TabCount, AlmanacWindow.TabCount, "켜진 탭의 수");
            Assert.AreEqual(TabCount, Almanac.CategoryCount, "분류의 수");
            Assert.AreEqual(PetsTitle, AlmanacWindow.GetTabText(PlayModeTestHelpers.PetsTab), "애완동물 탭의 글자");
            Assert.AreEqual(NeighborsTitle, AlmanacWindow.GetTabText(PlayModeTestHelpers.NeighborsTab), "주민 탭의 글자");
            yield return CloseAlmanac();
        }

        // 집에서 시작한다: 진짜 시작 가방과 그 종들의 "pets" 섹션 (데리고 다니는 친구는 없다).
        private IEnumerator LoadWithPets(params string[] petJsons)
        {
            yield return LoadHome(
                true, _homeFloor, null, PlayModeTestHelpers.PetsSectionId, PlayModeTestHelpers.PetsJson(null, petJsons));
        }

        // 도감 창을 열고 애완동물 탭을 누른다.
        private IEnumerator OpenPets()
        {
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.PetsTab);
            Assert.AreEqual(PlayModeTestHelpers.PetsTab, AlmanacWindow.SelectedTab, "애완동물 탭으로 넘어가지 않았다");
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
