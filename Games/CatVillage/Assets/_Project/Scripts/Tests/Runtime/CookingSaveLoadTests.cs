using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "cooking" 을 Game 씬에서 확인한다: 먹은 날짜 하나만 싣고, 그날 다시 켜면 먹은 상태로 돌아오고,
    /// 날짜가 오늘과 다르면 (어제든 오늘보다 뒤든) 먹지 않은 상태다. 섹션이 없는 옛 저장과 벗어난 값은 먹은 날이 없는 것으로 시작한다.
    /// 전부 [정지] 다. 저장은 임시 폴더에 심는다.
    /// </summary>
    public sealed class CookingSaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string CookingSectionId = "cooking";
        private const string QuestSectionId = "quest";
        private const string CorruptSuffix = ".corrupt-";

        // 새 게임과 날 3 에 먹은 뒤의 골든. 이 글자가 바뀌면 이미 저장된 파일을 읽지 못한다.
        private const string NewGameCookingText = "{\"_fedDay\":0}";
        private const string FedOnDayThreeText = "{\"_fedDay\":3}";

        // 손상: 음수의 먹은 날.
        private const string NegativeFedDayText = "{\"_fedDay\":-1}";

        private const int NoFedDay = 0;
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FifthDay = 5;
        private const int FutureDay = 9;

        // 가방에 넣어 두는 요리의 수.
        private const int TwoDishes = 2;
        private const int OneDish = 1;

        private const float NormalSpeedMultiplier = 1f;

        // 요리 창의 넷째 줄 (Pudding: Egg 하나, Milk 하나).
        private const int PuddingRow = 3;

        // 마을의 스폰 Start. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesCookingSectionGolden()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 섹션에는 먹은 날짜 하나뿐이다. 레시피도 먹은 상태도 속도도 없다.
            string section = PlayModeTestHelpers.ReadSection(SaveDirectory, CookingSectionId);
            Assert.AreEqual(NewGameCookingText, section);
            Assert.AreEqual(PlayModeTestHelpers.CookingJson(NoFedDay), section);
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterEating_StaysFedThatDay()
        {
            yield return LoadInVillage(ThirdDay, SkewerBag(TwoDishes));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(UseOwnCell(), "전제: 먹었다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(FedOnDayThreeText, PlayModeTestHelpers.ReadSection(SaveDirectory, CookingSectionId));

            yield return Relaunch(SceneNames.Game);

            // 같은 날에 다시 켜면 첫 시각에서 먹은 상태가 켜진다.
            Assert.AreEqual(ThirdDay, Cooking.FedDay, "먹은 날이 돌아오지 않았다");
            Assert.IsTrue(Cooking.IsFed, "같은 날에 다시 켰는데 먹은 상태가 아니다");
            Assert.AreEqual(PlayModeTestHelpers.FedSpeedMultiplier, Mover.SpeedMultiplier, "고양이의 속도 배율");
            Assert.IsTrue(FedDisplay.IsShown, "먹은 표시가 꺼져 있다");
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "가방이 저장된 대로가 아니다");

            // 다시 켠 뒤에 또 먹지 못한다.
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(UseOwnCell(), "자기 칸의 동작이 받아들여지지 않았다");

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "다시 켠 뒤에 같은 날 또 먹었다");
            Assert.IsTrue(Notice.IsVisible, "오늘 이미 먹었다는 안내가 뜨지 않았다");
            Assert.AreEqual(AlreadyFedText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Load_FedYesterday_IsNotFedAndCanEat()
        {
            yield return LoadInVillage(
                SecondDay, SkewerBag(OneDish), CookingSectionId, PlayModeTestHelpers.CookingJson(FirstDay));

            // 지우는 코드 없이, 날짜가 오늘과 다르면 먹지 않은 것이다.
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날이 저장된 대로가 아니다");
            AssertNotFed();

            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(UseOwnCell(), "자기 칸의 동작이 받아들여지지 않았다");

            Assert.AreEqual(SecondDay, Cooking.FedDay, "오늘 먹었는데 먹은 날이 오늘이 아니다");
            Assert.IsTrue(Cooking.IsFed, "어제 먹은 저장에서 오늘 먹지 못했다");
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutCookingSection_StartsNotFed()
        {
            // 요리가 생기기 전의 저장: cooking 섹션이 없다. 로그 없이 읽힌다.
            yield return LoadInVillage(
                FifthDay, SkewerBag(OneDish), QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay));

            Assert.AreEqual(NoFedDay, Cooking.FedDay, "섹션이 없는데 먹은 날이 있다");
            AssertNotFed();
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "가방이 저장된 대로가 아니다");
        }

        [UnityTest]
        public IEnumerator Load_NegativeFedDay_LogsAndStartsNotFedAndKeepsOtherSections()
        {
            // 요리의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadInVillage(ThirdDay, SkewerBag(OneDish), CookingSectionId, NegativeFedDayText);

            Assert.AreEqual(NoFedDay, Cooking.FedDay, "벗어난 값이 들어왔다");
            Assert.IsFalse(Cooking.IsFed, "벗어난 값으로 먹은 상태가 됐다");

            // 요리 섹션만 기본 상태가 된다. 시계와 가방은 저장된 대로다.
            AssertClock(ThirdDay, SeededMinute);
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "가방이 저장된 대로가 아니다");

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string savePath = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(savePath);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = savePath + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_CookedDish_StaysInBag()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            Assert.IsTrue(Cooking.Cook(PuddingRow), "전제: 요리를 만들었다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "만든 요리가 돌아오지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "쓴 재료가 돌아왔다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "쓴 재료가 돌아왔다");

            // 조리는 이 섹션을 바꾸지 않는다.
            Assert.AreEqual(NewGameCookingText, PlayModeTestHelpers.ReadSection(SaveDirectory, CookingSectionId));
        }

        [UnityTest]
        public IEnumerator Load_FedDayInFuture_IsNotFedAndEatingOverwritesIt()
        {
            // 오늘보다 뒤의 먹은 날은 던지지 않는다. 로그 없이 읽히고, 오늘과 같지 않으므로 먹지 않은 상태다.
            yield return LoadInVillage(
                ThirdDay, SkewerBag(OneDish), CookingSectionId, PlayModeTestHelpers.CookingJson(FutureDay));

            Assert.AreEqual(FutureDay, Cooking.FedDay, "먹은 날이 저장된 대로가 아니다");
            AssertNotFed();

            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(UseOwnCell(), "자기 칸의 동작이 받아들여지지 않았다");

            Assert.AreEqual(ThirdDay, Cooking.FedDay, "먹었는데 먹은 날이 오늘이 아니다");
            Assert.IsTrue(Cooking.IsFed, "뒤의 날짜가 적힌 저장에서 오늘 먹지 못했다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리가 줄지 않았다");
            Assert.IsTrue(Notice.IsVisible, "먹은 안내가 뜨지 않았다");
            Assert.AreEqual(EatenText, Notice.Text);
        }

        // [정지] 마을의 스폰, 그날의 10:00.
        private IEnumerator LoadInVillage(int day, string inventoryJson, params string[] extraSections)
        {
            yield return LoadWild(true, VillageRegionId, _villageStart, day, SeededMinute, inventoryJson, extraSections);
            Assert.AreEqual(_villageStart, PlayerCell, "전제: 고양이가 마을의 스폰에 있다");
        }

        // 시작 물품 뒤의 첫 칸에 FishSkewer 를 count 개 넣은 가방.
        private static string SkewerBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, count));
        }

        // 먹지 않은 상태: 주인, 고양이의 속도 배율, 시계 줄의 표시.
        private void AssertNotFed()
        {
            Assert.IsFalse(Cooking.IsFed, "먹은 상태다");
            Assert.AreEqual(NormalSpeedMultiplier, Mover.SpeedMultiplier, "고양이의 속도 배율");
            Assert.IsFalse(FedDisplay.IsShown, "먹은 표시가 켜져 있다");
        }
    }
}
