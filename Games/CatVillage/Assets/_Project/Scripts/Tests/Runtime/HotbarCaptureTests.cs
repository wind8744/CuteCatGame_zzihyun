using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 접는 핫바(M10c S5)의 접힘·펼침과 화면 아래로 내린 대사 창을 영어·한국어로 PNG 로 남긴다. 사람이 눈으로 볼 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class HotbarCaptureTests : SceneTestBase
    {
        private const string EnglishPrefix = "m10c-en-";
        private const string KoreanPrefix = "m10c-ko-";
        private const string CollapsedFileName = "hotbar-collapsed.png";
        private const string ExpandedFileName = "hotbar-expanded.png";
        private const string DialogueFileName = "dialogue-beside.png";
        private const string EmptyFileName = "hotbar-empty.png";
        private const string GainFileName = "hotbar-gain.png";
        private const string NewGameBagFileName = "m11-s7-ko-hotbar-newgame.png";
        private const string OldSaveBagFileName = "m11-s7-ko-hotbar-v2read.png";
        private const string FoodBagPrefix = "m11b-s16-bag";
        private const string InventorySectionId = "inventory";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";

        // 옛 저장의 가방에서 괭이가 있던 칸 (고른 칸) 과 다른 칸의 수량.
        private const int OldHoeSlot = 3;
        private const int OldCarrotCount = 40;
        private const int OldSeedCount = 5;
        private const int OldEggCount = 3;
        private const int GainCount = 3;

        // 고른 칸: 캣닢 씨앗 (수량이 보이는 칸). 새 게임의 첫 칸이다 (M11 S7: 괭이와 물뿌리개가 없다).
        private const int SeedSlotIndex = 0;

        // Mochi 의 아침 칸 (8, 16) 의 오른쪽 옆 칸.
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        [UnityTest]
        public IEnumerator Capture_HotbarAndDialogue_InEnglish()
        {
            string directory = RequireDirectory();
            yield return CaptureAll(directory, EnglishPrefix);
        }

        [UnityTest]
        public IEnumerator Capture_HotbarAndDialogue_InKorean()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return CaptureAll(directory, KoreanPrefix);
        }

        [UnityTest]
        public IEnumerator Capture_HotbarWithoutFarmTools_NewGameAndOldSave()
        {
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);

            // 새 게임: 씨앗 둘, 빈 칸 아홉, 끝 칸에 낚싯대. 괭이와 물뿌리개가 없다 (M11 S7).
            yield return LoadGameFrozen();
            ExpandHotbar();
            yield return null;
            SaveShot(directory, NewGameBagFileName);
            Hotbar.Collapse();

            // 괭이(칸 3, 고른 칸)와 물뿌리개(칸 1)를 옮겨 둔 버전 2 의 가방을 읽은 모습: 그 두 칸만 비고 나머지는 제자리다.
            PlayModeTestHelpers.WriteSaveWithToolBag(
                SaveDirectory,
                Now,
                InventorySectionId,
                PlayModeTestHelpers.InventoryJson(
                    OldHoeSlot,
                    PlayModeTestHelpers.SlotJson(CarrotItemId, OldCarrotCount),
                    PlayModeTestHelpers.SlotJson(WateringCanItemId, 1),
                    PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, OldSeedCount),
                    PlayModeTestHelpers.SlotJson(HoeItemId, 1),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, OldEggCount),
                    PlayModeTestHelpers.SlotJson(string.Empty, 0),
                    PlayModeTestHelpers.SlotJson(CatnipItemId, GainCount),
                    PlayModeTestHelpers.SlotJson(string.Empty, 0),
                    PlayModeTestHelpers.SlotJson(string.Empty, 0),
                    PlayModeTestHelpers.SlotJson(string.Empty, 0),
                    PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, OldSeedCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            ExpandHotbar();
            yield return null;
            SaveShot(directory, OldSaveBagFileName);
            Hotbar.Collapse();
        }

        [UnityTest]
        public IEnumerator Capture_HotbarWithProductsGoodsAndDishes()
        {
            // 산출물·가공품·요리의 아이콘 열셋 (M11b S16) 을 가방의 실제 크기로. 열둘이 한 판에 들고 남은 하나는 고른 칸에 든다.
            string directory = RequireDirectory();
            UseDeviceLanguage(SystemLanguage.Korean);
            string[][] bags =
            {
                new[]
                {
                    PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.MilkItemId, PlayModeTestHelpers.CheeseItemId,
                    PlayModeTestHelpers.PickledEggItemId, PlayModeTestHelpers.AgedCheeseItemId, PlayModeTestHelpers.FishSkewerItemId,
                    PlayModeTestHelpers.SaladItemId, PlayModeTestHelpers.HotPotItemId, PlayModeTestHelpers.PuddingItemId,
                    PlayModeTestHelpers.CatnipCookieItemId, PlayModeTestHelpers.CarrotCakeItemId, PlayModeTestHelpers.CheeseOmeletItemId,
                },
                new[]
                {
                    PlayModeTestHelpers.EggSaladItemId, PlayModeTestHelpers.SaladItemId, PlayModeTestHelpers.CheeseItemId,
                    PlayModeTestHelpers.AgedCheeseItemId, PlayModeTestHelpers.PickledEggItemId, PlayModeTestHelpers.MilkItemId,
                    CarrotItemId, CatnipItemId,
                },
            };
            for (int bag = 0; bag < bags.Length; bag++)
            {
                var slots = new string[bags[bag].Length];
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = PlayModeTestHelpers.SlotJson(bags[bag][i], i + 1);
                }

                yield return LoadQuest(true, PlayModeTestHelpers.InventoryJson(0, slots), 0, null);
                yield return null;
                string name = FoodBagPrefix + (bag + 1);
                SaveShot(directory, name + "-collapsed.png");
                ExpandHotbar();
                yield return null;
                SaveShot(directory, name + "-expanded.png");
                Hotbar.Collapse();
            }
        }

        private IEnumerator CaptureAll(string directory, string prefix)
        {
            yield return LoadGameFrozen();

            // 고른 것이 없는 접힌 칸: 가방 그림과 "찬 칸/칸 수" (M10c R2).
            yield return null;
            SaveShot(directory, prefix + EmptyFileName);

            // 가방에 든 것: 칸 위의 그림과 "+N".
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(CatnipItemId, out ItemDefinition catnip), "카탈로그에 없다: " + CatnipItemId);
            Assert.IsTrue(Bag.TryAdd(catnip, GainCount), "가방에 넣지 못했다");
            yield return null;
            SaveShot(directory, prefix + GainFileName);

            TapSlot(SeedSlotIndex);

            // 접힘: 길이 가려지지 않는다. 안내가 아래 가운데에 뜬 모습도 함께 본다.
            Services.Get<EventBus>().Publish(new InventoryFull());
            yield return null;
            SaveShot(directory, prefix + CollapsedFileName);

            // 펼침: 조작 뭉치 위의 4 × 3 판.
            ExpandHotbar();
            yield return null;
            SaveShot(directory, prefix + ExpandedFileName);
            Hotbar.Collapse();

            // 대사 창: 옆에 선 두 고양이가 창 위로 보인다.
            StandAt(_rightOfMochi);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            yield return null;
            SaveShot(directory, prefix + DialogueFileName);
            yield return CloseDialogue();
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
