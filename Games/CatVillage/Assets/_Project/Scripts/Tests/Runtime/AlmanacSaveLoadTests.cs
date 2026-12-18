using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감의 저장과 복원을 Game 씬에서 확인한다: "almanac" 섹션에 얻은 것의 id 가 기록한 순서로 적히고, 다시 켜면 가진 것이 없어도 기록이 남는다.
    /// 칸이 없는 id 는 건너뛰고 경고를 남긴다. 읽다가 던지는 섹션(겹친 id, 깨진 글자)과 더 새 버전의 섹션은 버리고 빈 도감에서 시작한다.
    /// 그때도 켤 때의 훑기는 돌아서 지금 가진 것은 다시 채워진다.
    /// 저장은 디스크의 글자와 다시 켠 뒤의 상태로 본다 (SaveNow 의 반환값은 보지 않는다. 내용이 같으면 false 다). 전부 [정지] 다.
    /// </summary>
    public sealed class AlmanacSaveLoadTests : SceneTestBase
    {
        private const string CarrotItemId = "Carrot";
        private const string UnknownItemId = "Ghost";

        // 4절의 둘째 골든: 당근과 잉어를 얻고 모찌에게 호박을 주었다.
        private const string GoldenJson =
            "{\"_items\":[\"Carrot\",\"Carp\"],\"_gifts\":[{\"_residentId\":\"Mochi\",\"_itemId\":\"Pumpkin\"}]}";
        private const string CarpThenCarrotJson = "{\"_items\":[\"Carp\",\"Carrot\"],\"_gifts\":[],\"_earned\":[]}";
        private const string BrokenJson = "{\"_items\":";

        private const string RestoreAdjustedPattern = "\\[Almanac\\] RestoreAdjusted";
        private const string NewerSectionPattern = "\\[SaveSystem\\] NewerSection";

        // 저장에 적히는 섹션의 수와, 섹션의 id 가 적히는 모양.
        private const int SectionCount = 18;
        private const string SectionIdPrefix = "\"_id\":\"";

        // 지금의 버전(2)보다 새 버전.
        private const int NewerVersion = 3;
        private const int FirstVersion = 1;

        // 요리 탭의 끝의 두 칸 (M11b S14).
        private const int CheeseOmeletCell = 6;
        private const int EggSaladCell = 7;

        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesEmptyGolden()
        {
            yield return LoadHome(true, _homeFloor, null);

            Saver.SaveNow();

            Assert.AreEqual(PlayModeTestHelpers.EmptyAlmanacJson, ReadAlmanac(), "새 게임의 도감의 저장");
        }

        [UnityTest]
        public IEnumerator Save_WritesItemsInRecordOrder()
        {
            yield return LoadHome(true, _homeFloor, null);
            AddToBag(PlayModeTestHelpers.CarpItemId, 1);
            AddToBag(CarrotItemId, 1);

            Saver.SaveNow();

            // 탭이나 칸의 순서가 아니라 기록한 순서다.
            Assert.AreEqual(CarpThenCarrotJson, ReadAlmanac(), "도감의 저장");
        }

        [UnityTest]
        public IEnumerator Relaunch_KeepsRecordsAfterItemsAreGone()
        {
            yield return LoadHome(true, _homeFloor, null);
            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);
            // 새 게임의 가방이라 Minnow 는 첫 빈 칸에 들었다. 칸 번호를 상수로 두지 않는다 (M11 S7 에서 새 게임의 가방이 바뀌었다).
            Assert.IsTrue(Bag.TryRemoveAt(SlotOf(PlayModeTestHelpers.MinnowItemId), 1), "Minnow 를 빼지 못했다");
            Saver.SaveNow();

            yield return Relaunch(SceneNames.Game);

            // 가진 것이 없으니 켤 때의 훑기는 잡지 못한다. 저장된 기록이 복원된 것이다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "전제: 다시 켠 뒤 Minnow 가 가방에 없다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "다시 켜자 기록이 사라졌다");
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            AssertCell(0, PlayModeTestHelpers.MinnowItemId, true);
            AssertProgress("1/5");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Restore_GoldenSection_IsKnown()
        {
            yield return LoadHome(true, _homeFloor, null, PlayModeTestHelpers.AlmanacSectionId, GoldenJson);

            Assert.AreEqual(0, Bag.CountOf(CarrotItemId), "전제: 가방에 Carrot 이 없다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "전제: 가방에 Carp 가 없다");
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "골든의 Carrot 을 모른다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.CarpItemId), "골든의 Carp 를 모른다");
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "골든에 없는 것을 안다");
            yield return OpenAlmanac();
            AssertProgress("1/6");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Restore_UnknownItem_IsSkippedWithWarning()
        {
            // 칸이 없는 줄은 건너뛰고 알린다. 그 뒤의 멀쩡한 줄은 살아 있다.
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { CarrotItemId, UnknownItemId, PlayModeTestHelpers.CarpItemId }));

            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "건너뛴 줄의 앞의 기록이 없다");
            Assert.IsTrue(Almanac.IsItemKnown(PlayModeTestHelpers.CarpItemId), "건너뛴 줄의 뒤의 기록이 없다");
            Assert.IsFalse(Almanac.IsItemKnown(UnknownItemId), "칸이 없는 id 가 기록됐다");

            // 건너뛴 줄은 다시 저장하지 않는다.
            Saver.SaveNow();
            StringAssert.DoesNotContain(UnknownItemId, ReadAlmanac(), "칸이 없는 id 가 다시 저장됐다");
        }

        [UnityTest]
        public IEnumerator Restore_DuplicateItem_StartsEmptyAndLogsError()
        {
            // 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadHome(
                true,
                _homeFloor,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)),
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    new[] { PlayModeTestHelpers.CarpItemId, PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.MinnowItemId }));

            // 던진 섹션은 통째로 버린다. 겹치기 전의 줄도 들어오지 않는다.
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.CarpItemId), "던진 섹션의 앞 줄이 들어왔다");
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.MinnowItemId), "던진 섹션의 겹친 줄이 들어왔다");

            // 그래도 켤 때의 훑기는 돈다.
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "던진 뒤에 가방의 것이 기록되지 않았다");
            Assert.AreEqual(1, Almanac.GetProgress(PlayModeTestHelpers.CropsTab), "작물의 진행");
            Assert.AreEqual(0, Almanac.GetProgress(PlayModeTestHelpers.FishTab), "물고기의 진행");
        }

        [UnityTest]
        public IEnumerator Restore_DishesCompleteBeforeChainDishes_KeepsRecordsAndTrophy()
        {
            // S14 앞의 빌드에서 요리 여섯을 다 알고 기념 가구를 받아 둔 저장 (버전 1). 요리가 여덟이 되어도 그대로 읽히고, 받은 것은 받은 것이다.
            // 다시 쓸 때에는 버전 2 가 되어, 그때의 여섯 칸으로 생긴 받을 자격 하나가 끝에 붙는다 (S18).
            string oldJson = PlayModeTestHelpers.AlmanacJson(
                new[]
                {
                    PlayModeTestHelpers.FishSkewerItemId, PlayModeTestHelpers.SaladItemId, PlayModeTestHelpers.HotPotItemId,
                    PlayModeTestHelpers.PuddingItemId, PlayModeTestHelpers.CatnipCookieItemId, PlayModeTestHelpers.CarrotCakeItemId,
                });
            yield return LoadHomeWithLegacyAlmanac(
                _homeFloor,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TrophyDishesItemId, 1)),
                oldJson);
            Saver.SaveNow();
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacJsonWithEarned(oldJson, PlayModeTestHelpers.TrophyDishesItemId),
                ReadAlmanac(),
                "옛 도감의 기록이 바뀌었거나 그때의 자격이 붙지 않았다");
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacSectionVersion,
                PlayModeTestHelpers.ReadSectionVersion(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId),
                "다시 쓴 도감의 버전");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);
            AssertProgress("6/8");
            AssertCell(CheeseOmeletCell, PlayModeTestHelpers.UnknownName, false);
            AssertCell(EggSaladCell, PlayModeTestHelpers.UnknownName, false);
            Assert.AreEqual(AlmanacClaimState.Owned, AlmanacWindow.ClaimState, "받아 둔 기념 가구가 받은 것으로 보이지 않는다");
            yield return CloseAlmanac();

            // 새 요리 둘은 같은 섹션의 끝에 붙고, 다시 켜도 안다.
            AddToBag(PlayModeTestHelpers.CheeseOmeletItemId, 1);
            AddToBag(PlayModeTestHelpers.EggSaladItemId, 1);
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);
            LogAssert.NoUnexpectedReceived();
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);
            AssertProgress("8/8");
            AssertCell(CheeseOmeletCell, "Cheese Omelet", true);
            AssertCell(EggSaladCell, "Egg Salad", true);
            Assert.AreEqual(AlmanacClaimState.Owned, AlmanacWindow.ClaimState, "다 채운 뒤에 기념 가구를 또 준다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Restore_BrokenJson_StartsEmpty()
        {
            // 내용이 JSON 이 아니면 코덱에 닿기 전에 JsonUtility 가 던진다.
            LogAssert.Expect(LogType.Exception, new Regex("ArgumentException: JSON parse error"));
            yield return LoadHome(
                true,
                _homeFloor,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 1)),
                PlayModeTestHelpers.AlmanacSectionId,
                BrokenJson);

            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "깨진 섹션 뒤에 가방의 것이 기록되지 않았다");
            Assert.AreEqual(1, Almanac.GetProgress(PlayModeTestHelpers.CropsTab), "작물의 진행");
            for (int tab = PlayModeTestHelpers.FishTab; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                Assert.AreEqual(0, Almanac.GetProgress(tab), "깨진 섹션에서 기록이 들어왔다");
            }
        }

        [UnityTest]
        public IEnumerator Restore_NewerVersion_IsNotRead()
        {
            // 더 새 버전이 쓴 섹션을 심는다. PlayModeTestHelpers.WriteSave 와 같은 길이고 도감의 섹션만 버전이 다르다.
            FreezeTime();
            var saves = new SaveSystem(SaveDirectory, () => Now);
            saves.Register(new TestSaveable("clock", FirstVersion, PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute)));
            saves.Register(
                new TestSaveable(
                    "world",
                    FirstVersion,
                    PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.HomeRegionId, _homeFloor.x, _homeFloor.y)));
            saves.Register(
                new TestSaveable(
                    PlayModeTestHelpers.AlmanacSectionId,
                    NewerVersion,
                    PlayModeTestHelpers.AlmanacJson(new[] { PlayModeTestHelpers.CarpItemId })));
            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");

            // SaveSystem 이 복원을 부르지 않는다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Error, new Regex(NewerSectionPattern));
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "다른 섹션이 함께 버려졌다");
            Assert.IsFalse(Almanac.IsItemKnown(PlayModeTestHelpers.CarpItemId), "더 새 버전의 섹션을 읽었다");
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                Assert.AreEqual(0, Almanac.GetProgress(tab), "더 새 버전의 섹션에서 기록이 들어왔다");
            }
        }

        [UnityTest]
        public IEnumerator Save_WritesSeventeenSectionsIncludingAlmanac()
        {
            yield return LoadHome(true, _homeFloor, null);

            Saver.SaveNow();

            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Assert.IsTrue(File.Exists(path), "저장 파일이 없다: " + path);
            string text = File.ReadAllText(path);

            // 순서는 보지 않는다. 새 게임과 옛 저장에서 도감의 자리가 다르다.
            Assert.AreEqual(SectionCount, CountOf(text, SectionIdPrefix), "저장에 든 섹션의 수: " + text);
            Assert.AreEqual(
                1,
                CountOf(text, SectionIdPrefix + PlayModeTestHelpers.AlmanacSectionId + "\""),
                "저장에 든 도감의 섹션의 수: " + text);
        }

        [UnityTest]
        public IEnumerator Sleep_SavesRecordsOfTheDay()
        {
            yield return LoadHome(true, _homeFloor, null);
            AddToBag(PlayModeTestHelpers.MinnowItemId, 1);

            // 따로 저장하지 않는다. 하루를 넘길 때의 저장에 그날의 기록이 실린다.
            yield return SleepToSummary();
            yield return DismissSummary();

            string saved = ReadAlmanac();
            Assert.IsNotNull(saved, "하루를 넘겼는데 도감의 섹션이 저장되지 않았다");
            StringAssert.Contains("\"" + PlayModeTestHelpers.MinnowItemId + "\"", saved, "그날의 기록이 저장에 없다");
        }

        private string ReadAlmanac()
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AlmanacSectionId);
        }

        // 그 아이템을 가방에 넣는다 (얻는 길이 무엇이든 가방은 이 메서드로 받는다). 들어가지 않으면 실패한다.
        private void AddToBag(string itemId, int count)
        {
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(itemId, out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemId);
            Assert.IsTrue(Bag.TryAdd(item, count), "가방에 넣지 못했다: " + itemId);
        }

        private static int CountOf(string text, string word)
        {
            int count = 0;
            int index = text.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }
    }
}
