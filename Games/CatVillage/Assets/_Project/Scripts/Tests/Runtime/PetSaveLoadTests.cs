using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 애완동물의 저장을 Game 씬에서 확인한다: "pets" 섹션은 동반의 id 와 종마다의 수 넷이고 위치는 저장하지 않는다.
    /// 섹션이 없으면 친구도 진행도 없이 시작하고, 쓸 수 없는 값은 건너뛰거나 고친 뒤 경고 하나를 남긴다.
    /// 섹션 전체가 틀렸으면 (같은 종이 둘) 빈 장부로 시작하고 다른 섹션은 그대로 읽힌다.
    /// 경고가 났음은 LogAssert.Expect 로, 경고가 없음은 "[Pets]" 로그를 세어 본다.
    /// </summary>
    public sealed class PetSaveLoadTests : SceneTestBase
    {
        private const string EconomySectionId = "economy";

        // 새 게임이 쓰는 섹션과, 버전 1 의 골든.
        private const string EmptySection = "{\"_companionId\":\"\",\"_pets\":[]}";
        private const string GoldenSection =
            "{\"_companionId\":\"Sparrow\",\"_pets\":["
            + "{\"_petId\":\"Sparrow\",\"_tameCount\":3,\"_friendDay\":5,\"_bond\":6,\"_lastFedDay\":7},"
            + "{\"_petId\":\"Otter\",\"_tameCount\":1,\"_friendDay\":0,\"_bond\":0,\"_lastFedDay\":7}]}";

        // 골든의 수.
        private const int GoldenDay = 8;
        private const int GoldenSparrowBond = 6;
        private const int GoldenFedDay = 7;
        private const int GoldenOtterProgress = 1;

        // 이 빌드에 없는 종.
        private const string UnknownPetId = "Hamster";

        // 주인의 로그의 머리와, 고친 곳이 하나라는 경고.
        private const string PetsLogPrefix = "[Pets] ";
        private const string OneAdjustedPattern = @"\[Pets\] RestoreAdjusted.*: 1$";

        // 날짜.
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FutureDay = 99;

        // 장부의 빈 값.
        private const int NoDay = 0;
        private const int NoBond = 0;
        private const int NoProgress = 0;

        // 친밀도.
        private const int SeededBond = 6;
        private const int SeededBondAfterFeed = 7;
        private const int BondAboveMax = 999;

        private const int SeededCoins = 321;
        private const int SeededClover = 2;

        // 집의 한가운데, 빈 집의 첫 후보 칸 (Sparrow 가 앉는다) 과 그 이웃.
        private readonly Vector2Int _center = new Vector2Int(4, 3);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _besideFirstSpot = new Vector2Int(6, 2);

        // 마을의 참새의 칸과 그 이웃.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);

        // 이 테스트가 센 "[Pets]" 로그 (경고와 오류).
        private int _petLogCount;

        [UnityTest]
        public IEnumerator Save_NewGame_WritesTheEmptySection()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(string.Empty, Pets.CompanionId, "새 게임에 동반이 있다");

            Saver.SaveNow();

            Assert.AreEqual(
                EmptySection, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.PetsSectionId), "새 게임의 섹션");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenSection_RestoresAndWritesItBack()
        {
            _petLogCount = 0;
            Application.logMessageReceived += OnLogMessageReceived;
            try
            {
                yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, GoldenDay, null, GoldenSection);
            }
            finally
            {
                Application.logMessageReceived -= OnLogMessageReceived;
            }

            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, GoldenSparrowBond, GoldenFedDay);
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, GoldenOtterProgress, false, NoBond, GoldenFedDay);
            AssertPetLedger(PlayModeTestHelpers.SquirrelPetId, NoProgress, false, NoBond, NoDay);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "저장된 동반");
            Assert.AreEqual(0, _petLogCount, "골든을 읽는데 경고가 났다");

            Saver.SaveNow();

            // 글자까지 같다: 읽은 것을 그대로 다시 쓴다.
            Assert.AreEqual(
                GoldenSection, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.PetsSectionId), "다시 쓴 섹션");
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterAWildFeed_KeepsProgressAndTheFedDay()
        {
            yield return LoadPets(
                true, PlayModeTestHelpers.VillageRegionId, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(SeededClover), null);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_sparrowCell), "전제: 참새의 칸의 동작");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 먹이가 하나 줄었다");
            Saver.SaveNow();

            yield return Relaunch(SceneNames.Game);

            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, 1, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "저장된 가방");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.AreSame(PetData.FedBadge, SparrowObject().BadgeSprite, "오늘 먹은 야생의 것의 표시는 하트다");

            // 먹인 날이 저장돼 있어 같은 날에 다시 먹일 수 없다.
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_sparrowCell), "다시 켠 뒤의 동작이 거절됐다");

            AssertNotice(PetAlreadyFedText);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "오늘 이미 먹였는데 먹이가 줄었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, 1, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
        }

        [UnityTest]
        public IEnumerator Relaunch_NoPetsSection_StartsEmptyAndKeepsTheRest()
        {
            _petLogCount = 0;
            Application.logMessageReceived += OnLogMessageReceived;
            try
            {
                yield return LoadPets(
                    true,
                    PlayModeTestHelpers.HomeRegionId,
                    _center,
                    ThirdDay,
                    CloverBag(SeededClover),
                    null,
                    EconomySectionId,
                    PlayModeTestHelpers.EconomyJson(SeededCoins));
            }
            finally
            {
                Application.logMessageReceived -= OnLogMessageReceived;
            }

            for (int i = 0; i < PetData.PetCount; i++)
            {
                string petId = PetData.GetPet(i).Id;
                AssertPetLedger(petId, NoProgress, false, NoBond, NoDay);
                AssertPetHidden(petId);
            }

            Assert.AreEqual(string.Empty, Pets.CompanionId, "섹션이 없는데 동반이 있다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "재화가 저장된 대로가 아니다");
            Assert.AreEqual(SeededClover, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "가방이 저장된 대로가 아니다");
            Assert.AreEqual(_center, PlayerCell, "고양이의 칸이 저장된 대로가 아니다");
            Assert.AreEqual(0, _petLogCount, "섹션이 없을 뿐인데 애완동물의 로그가 났다");
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownPetId_SkipsItWithAWarning()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(UnknownPetId, SeededBond, SecondDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, SecondDay));

            LogAssert.Expect(LogType.Warning, new Regex(OneAdjustedPattern));
            yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, ThirdDay, null, pets);

            // 빠진 종의 항목 뒤의 멀쩡한 항목이 살아 있다.
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, SeededBond, SecondDay);
            Assert.AreEqual(PetData.PetCount, Pets.PetCount, "모르는 종이 장부에 들어왔다");
            Assert.AreEqual(PetRoster.NoPet, Pets.IndexOf(UnknownPetId), "모르는 종이 장부에 들어왔다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        [UnityTest]
        public IEnumerator Relaunch_DuplicatePetId_StartsEmptyAndKeepsOtherSections()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, SecondDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, SecondDay));

            // 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _center,
                ThirdDay,
                null,
                pets,
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(SeededCoins));

            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.AreEqual(string.Empty, Pets.CompanionId, "던진 섹션의 동반이 들어왔다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "지역이 저장된 대로가 아니다");
            Assert.AreEqual(_center, PlayerCell, "고양이의 칸이 저장된 대로가 아니다");
        }

        [UnityTest]
        public IEnumerator Relaunch_CompanionThatIsNotAFriend_IsCleared()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.OtterPetId,
                PlayModeTestHelpers.PetJson(PlayModeTestHelpers.OtterPetId, GoldenOtterProgress, NoDay, NoBond, SecondDay));

            LogAssert.Expect(LogType.Warning, new Regex(OneAdjustedPattern));
            yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, ThirdDay, null, pets);

            Assert.AreEqual(string.Empty, Pets.CompanionId, "친구가 아닌 종이 동반으로 남았다");
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, GoldenOtterProgress, false, NoBond, SecondDay);
        }

        [UnityTest]
        public IEnumerator Relaunch_FutureFedDay_CanFeedTodayAndHeals()
        {
            // 고양이는 첫 후보 칸의 이웃에 선다 ([정지] 에서는 걸어가지 못한다).
            string pets = PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, FutureDay));
            yield return LoadPets(
                true, PlayModeTestHelpers.HomeRegionId, _besideFirstSpot, ThirdDay, CloverBag(1), pets);

            // 미래의 날은 그대로 읽힌다. 시무룩하지 않고 오늘 먹인 것으로 치지도 않는다.
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, SeededBond, FutureDay);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "미래의 날인데 시무룩하다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsNull(SparrowObject().BadgeSprite, "미래의 날인데 표시가 떴다");

            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            // 먹이면 오늘로 덮인다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, SeededBondAfterFeed, ThirdDay);
        }

        [UnityTest]
        public IEnumerator Relaunch_BondAboveMax_IsClamped()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, BondAboveMax, SecondDay));

            LogAssert.Expect(LogType.Warning, new Regex(OneAdjustedPattern));
            yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, ThirdDay, null, pets);

            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.PetTameFeeds,
                true,
                PlayModeTestHelpers.PetMaxBond,
                SecondDay);
            Assert.AreEqual(
                PlayModeTestHelpers.PetMaxHearts, Pets.GetHearts(PlayModeTestHelpers.SparrowPetId), "하트의 상한");
        }

        // 주인의 경고와 오류만 센다.
        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Log && condition != null && condition.Contains(PetsLogPrefix))
            {
                _petLogCount++;
            }
        }

        // 시작 가방의 칸 4 에 Clover 를 count 개 든 가방.
        private static string CloverBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, count));
        }

        private Pet SparrowObject()
        {
            return PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }
    }
}
