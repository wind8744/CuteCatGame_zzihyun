using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 한국어(와 영어)의 글자가 자기 칸에 들어가는지 실제 TMP 측정으로 본다. 세 묶음이다.
    /// (1) 씬의 LocalizeStringEvent 라벨 전부, 두 언어로. (2) 런타임이 쓰는 문구의 가장 긴 것 28가지.
    /// (3) 숫자만 담는 칸 16곳 (Jua 의 숫자는 LiberationSans 보다 6-21% 넓다).
    /// 꺼져 있는 창의 라벨은 켜서 잰다 (측정은 켜진 오브젝트에서만 믿을 수 있다). 창을 켜는 것은 기존 배치 테스트와 같다.
    /// </summary>
    public sealed class KoreanLayoutTests : SceneTestBase
    {
        // 목표 판의 가장 넓은 수: 줍고 낚는 것은 의뢰가 바라는 수, 그 밖은 44/44 (GuideGoalTexts 와 같다).
        private const string GuidePlatePath = "GuideGoal/Plate";
        private const int WidestCount = 44;

        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string JuaFontName = "FNT_Jua_SDF";

        // 월드 모서리가 아니라 로컬 폭(캔버스 단위)을 재므로 기존 배치 테스트와 같은 오차를 쓴다.
        private const float LayoutTolerance = 0.5f;

        // 줄바꿈이 켜진 칸에서도 "줄 하나의 폭" 을 재려고 칸 폭보다 훨씬 큰 값을 준다.
        private const float UnboundedSize = 100000f;

        // 정산의 날짜는 계절의 마지막 날이어야 다음 날이 다른 계절이 되어 끝줄(계절이 바뀐 줄)이 붙는다.
        private const int LastDayOfSeason = 28;
        private const int ClockStepMinutes = 10;
        private const int EndOfDayMinute = 1440;
        private const int SleptMinute = 1430;

        private const int HeartsAndFriendshipMax = 5;
        private const string WidestYear = "8929";

        private const string HudCoinsPath = "^UI_Hud/Coins/Label$";
        private const string WindowPrefix = "^UI_Hud/";
        private const string WindowInner = "/Content/Window/";

        [UnityTest]
        public IEnumerator BoundLabels_InEveryLanguage_FitTheirBoxes()
        {
            yield return LoadGameFrozen();
            yield return AssertBoundLabelsFit(SceneNames.Game);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return AssertBoundLabelsFit(SceneNames.Title);
        }

        // 글자 칸 16곳. 최악 글자 = 그 칸의 기존 영어 배치 테스트가 쓰는 최악 글자의 숫자를 전부 4 로 바꾼 것이다.
        // 4 는 Jua 의 숫자 중 가장 넓다 (0.628 em). 기존 테스트가 없는 칸은 값의 상한에서 같은 규칙으로 만든다 (Almanac 의 진행).
        // 근거 (기존 영어 최악 -> 여기): 재화 "999999" -> "444444" (EconomyLayoutTests), 핫바 "99" -> "44" (HotbarLayoutTests),
        // 가게 값 "999" -> "444" (EconomyLayoutTests), 재료 "99/3" -> "44/4" (KitchenLayoutTests), 일당 "999" -> "444" (WorkLayoutTests),
        // 축제 표·점수 "99"·"360" -> "44"·"444", 보상 "+12" -> "+44", 상품 값 "99" -> "44" (FestivalLayoutTests),
        // 가구 값 "99/10" -> "44/44" 와 "9999" -> "4444" (FurnitureLayoutTests), 게시판 "99 / 99"·"500 / 500" -> "44 / 44"·"444 / 444" (QuestLayoutTests),
        // 도감 진행은 기존 테스트가 없어 칸마다의 수(분류 하나의 칸 수)와 같은 두 자리 둘 "44/44".
        // 바뀐 칸 (S6): 재화 숫자 칸 172 -> 186 (왼쪽 6 당김), 재료 수 36pt/76 -> 32pt/78, 가구 값 36pt/96 -> 32pt/98.
        [UnityTest]
        public IEnumerator NumericLabel_FoursInKorean_FitsBox(
            [Values(
                "HudCoins", "ShopCoins", "FurnitureCoins", "HotbarCount", "ShopPrice", "KitchenCount", "WorkWage", "WorkMaxPay", "FestivalTickets",
                "FestivalEntryPoints", "FestivalResultScore", "FestivalReward", "FestivalPrizeCost", "FurnitureCost",
                "QuestRowCount", "AlmanacProgress", "QuestCoins")]
            string id)
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            yield return null;

            yield return AssertProbesFit(NumericProbes(id), KoreanCode);
        }

        // 런타임이 글자를 쓰는 칸의 가장 긴 문구. 글자는 지금 언어의 표와 같은 서식 도우미로 만든다 (어순은 표에서 온다).
        // 수는 그 문구가 실제로 받는 가장 큰 값이거나 (날짜 28, 시각 24:00, 호감도 5/5) 가장 넓은 숫자 4 로 채운 값이다.
        [UnityTest]
        public IEnumerator RuntimeText_WorstInKorean_FitsBox(
            [Values(
                "NoticeFixed", "NoticeShipped", "NoticeCrateTaken", "NoticePetCounts", "NoticeNewEntry", "NoticeNewEntryMore",
                "NoticeFestivalNext", "NoticeFestivalOpensAt", "NoticeFestivalEve", "ClockHud", "SummaryTitle", "SummaryBodyForced",
                "SummaryBodyAway", "SummaryBodySlept", "DialogueLines", "DialogueGiftLines", "DialogueName", "WorkHint", "WorkCrate",
                "WorkStatus", "WorkCellNames", "AlmanacDetail", "AlmanacCellNames", "AlmanacClaim", "FestivalTitle", "FestivalHint",
                "FestivalYouAndCount", "GuideGoals")]
            string id)
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            yield return null;

            yield return AssertProbesFit(RuntimeProbes(id, GameText.CurrentTable()), KoreanCode);
        }

        // 같은 칸을 영어로 잰다. UI 키트 B (M10b S5) 에서 영어도 Jua 라 영어 문구의 폭이 LiberationSans 때와 다르다.
        [UnityTest]
        public IEnumerator RuntimeText_WorstInEnglish_FitsBox(
            [Values(
                "NoticeFixed", "NoticeShipped", "NoticeCrateTaken", "NoticePetCounts", "NoticeNewEntry", "NoticeNewEntryMore",
                "NoticeFestivalNext", "NoticeFestivalOpensAt", "NoticeFestivalEve", "ClockHud", "SummaryTitle", "SummaryBodyForced",
                "SummaryBodyAway", "SummaryBodySlept", "DialogueLines", "DialogueGiftLines", "DialogueName", "WorkHint", "WorkCrate",
                "WorkStatus", "WorkCellNames", "AlmanacDetail", "AlmanacCellNames", "AlmanacClaim", "FestivalTitle", "FestivalHint",
                "FestivalYouAndCount", "GuideGoals")]
            string id)
        {
            yield return LoadGameFrozen();
            SelectLocale(EnglishCode);
            yield return null;

            yield return AssertProbesFit(RuntimeProbes(id, GameText.CurrentTable()), EnglishCode);
        }

        // 목표 판의 모든 문구 (M10f S4). 수가 없는 목표는 그대로, 있는 목표는 가장 넓은 수로, 이름이 드는 목표는 실제로 뜰 수 있는 아이템 전부로 만든다. 꼬리까지 단 폭은 GuideHudTests 가 잰다.
        internal static string[] GuideGoalTexts(StringTable table)
        {
            var texts = new List<string>();
            QuestDefinition quest = PlayModeTestHelpers.FindLoadedAsset<QuestDefinition>();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            foreach (GuideGoalKind kind in Enum.GetValues(typeof(GuideGoalKind)))
            {
                string key = TextKeys.GuideGoal(kind);
                switch (kind)
                {
                    case GuideGoalKind.None:
                        break;
                    case GuideGoalKind.Forage:
                    case GuideGoalKind.Fish:
                        for (int i = 0; i < quest.EntryCount; i++)
                        {
                            texts.Add(GameText.Format(table, key, GameText.Get(table, TextKeys.ItemName(quest.GetItem(i).Id)), "4/4"));
                        }

                        break;
                    case GuideGoalKind.BuySeeds:
                    case GuideGoalKind.BuyMore:
                        for (int i = 0; i < catalog.ItemCount; i++)
                        {
                            ItemDefinition item = catalog.GetItem(i);
                            if (item.Kind == ItemKind.Seed && IsBoughtByGuide(item, quest, catalog))
                            {
                                texts.Add(GameText.Format(table, key, GameText.Get(table, TextKeys.ItemName(item.Id)), "44/44"));
                            }
                        }

                        break;
                    default:
                        texts.Add(GameText.Format(table, key, "44/44"));
                        break;
                }
            }

            return texts.ToArray();
        }

        /// <summary>
        /// 목표 판에 뜰 수 있는 목표를 사건으로 (GuideGoalTexts 와 같은 목록. 줍고 낚는 것의 수만 의뢰가 바라는 수다). 의뢰의 꼬리 ("축사 4/5") 를 달 수 있는 목표에는 단다:
        /// 의뢰를 마친 뒤의 둘에는 붙지 않는다. 끝의 인사는 뺀다 (잠깐 떴다가 스스로 내리고, 실내에서도 접지 않는다).
        /// </summary>
        internal static List<GuideGoalChanged> GuideGoalEvents()
        {
            var goals = new List<GuideGoalChanged>();
            QuestDefinition quest = PlayModeTestHelpers.FindLoadedAsset<QuestDefinition>();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            foreach (GuideGoalKind kind in Enum.GetValues(typeof(GuideGoalKind)))
            {
                bool hasTail = kind != GuideGoalKind.VisitRanch && kind != GuideGoalKind.TendAnimal;
                // 의뢰의 줄은 모을 것들과 재화 한 줄이다 (GuideFacts.QuestRows). 하나만 남았을 때가 "축사 4/5" 다.
                int rows = hasTail ? quest.EntryCount + (quest.Coins > 0 ? 1 : 0) : 0;
                int done = hasTail ? rows - 1 : 0;
                switch (kind)
                {
                    case GuideGoalKind.None:
                    case GuideGoalKind.Farewell:
                        break;
                    case GuideGoalKind.Forage:
                    case GuideGoalKind.Fish:
                        for (int i = 0; i < quest.EntryCount; i++)
                        {
                            // 의뢰가 바라는 수 그대로다 (열이면 "10/10" 두 자리다).
                            int wanted = quest.GetCount(i);
                            goals.Add(new GuideGoalChanged(kind, quest.GetItem(i).Id, wanted, wanted, ActionKind.Ship, false, done, rows));
                        }

                        break;
                    case GuideGoalKind.BuySeeds:
                    case GuideGoalKind.BuyMore:
                        for (int i = 0; i < catalog.ItemCount; i++)
                        {
                            ItemDefinition item = catalog.GetItem(i);
                            if (item.Kind == ItemKind.Seed && IsBoughtByGuide(item, quest, catalog))
                            {
                                goals.Add(new GuideGoalChanged(kind, item.Id, WidestCount, WidestCount, ActionKind.Ship, false, done, rows));
                            }
                        }

                        break;
                    default:
                        goals.Add(new GuideGoalChanged(kind, string.Empty, WidestCount, WidestCount, ActionKind.Ship, false, done, rows));
                        break;
                }
            }

            return goals;
        }

        /// <summary>
        /// GuideGoalEvents 를 하나씩 실제 판에 띄워 보고, 판이 가장 넓었던 것을 띄워 둔 채 돌려준다. width 는 그 판의 폭 (캔버스 단위).
        /// 판이 펴져 있을 때 부른다 (실내라면 겨누는 것이 없고 글을 펴 두는 시간이 남았을 때).
        /// </summary>
        internal static GuideGoalChanged ShowWidestGuideGoal(out float width)
        {
            EventBus bus = Services.Get<EventBus>();
            GuideGoalPlate plate = Object.FindAnyObjectByType<GuideGoalPlate>();
            Assert.IsNotNull(plate, "목표 판이 없다");
            var rect = (RectTransform)GameObject.Find(HudCanvasName).transform.Find(GuidePlatePath);
            Assert.IsNotNull(rect, "목표 판의 판이 없다");
            GuideGoalChanged widest = default;
            string text = string.Empty;
            width = 0f;
            foreach (GuideGoalChanged goal in GuideGoalEvents())
            {
                bus.Publish(goal);
                Assert.IsFalse(plate.IsStamping || plate.IsFolded, "전제: 펴진 판을 잰다 (" + goal.Goal + ")");
                if (rect.rect.width > width)
                {
                    width = rect.rect.width;
                    widest = goal;
                    text = plate.Text + " | " + plate.QuestText;
                }
            }

            Assert.Greater(width, 0f, "목표 판에 띄운 것이 없다");
            TestContext.Out.WriteLine("가장 넓은 목표 판 " + width + ": " + text);
            Debug.Log("[GuideGoal] widest plate " + width + " units: " + text);
            bus.Publish(widest);
            return widest;
        }

        // 안내가 사라고 하는 씨앗: 의뢰의 작물과, 철마다 가장 싼 것.
        private static bool IsBoughtByGuide(ItemDefinition seed, QuestDefinition quest, ItemCatalog catalog)
        {
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                if (catalog.FindCheapestSeedSoldIn(season) == seed)
                {
                    return true;
                }
            }

            for (int i = 0; i < quest.EntryCount; i++)
            {
                if (seed.Crop != null && seed.Crop.Produce == quest.GetItem(i))
                {
                    return true;
                }
            }

            return false;
        }

        // ---- 씬의 바인딩 -------------------------------------------------------------------------------------------

        private IEnumerator AssertBoundLabelsFit(string sceneName)
        {
            LocalizeStringEvent[] bindings = Object.FindObjectsByType<LocalizeStringEvent>(FindObjectsInactive.Include);
            Assert.Greater(bindings.Length, 0, sceneName + " 에 바인딩이 하나도 없다");

            var labels = new List<TMP_Text>();
            for (int i = 0; i < bindings.Length; i++)
            {
                TMP_Text label = bindings[i].GetComponent<TMP_Text>();
                Assert.IsNotNull(label, PlayModeTestHelpers.PathOf(bindings[i].transform) + " 에 TMP_Text 가 없다");
                labels.Add(label);
            }

            // 꺼진 창의 라벨은 켜야 글자와 글꼴이 지금 언어로 바뀐다. 한 번 켜 두고 두 언어를 차례로 본다.
            ActivateWithAncestors(labels);
            yield return null;

            string[] codes = { EnglishCode, KoreanCode };
            for (int c = 0; c < codes.Length; c++)
            {
                SelectLocale(codes[c]);
                yield return null;

                string expectedFont = codes[c] == KoreanCode ? JuaFontName : PlayModeTestHelpers.EnglishFontName;
                for (int i = 0; i < bindings.Length; i++)
                {
                    string where = sceneName + " " + PlayModeTestHelpers.PathOf(labels[i].transform) + " (" + codes[c] + ")";
                    string text = bindings[i].StringReference.GetLocalizedString();
                    Assert.IsFalse(string.IsNullOrEmpty(text), where + " 의 글자가 비어 있다");
                    Assert.AreEqual(expectedFont, labels[i].font.name, where + " 의 글꼴이 그 언어의 것이 아니다");
                    AssertFits(labels[i], text, where);
                }
            }
        }

        // ---- 묶음의 공통 ------------------------------------------------------------------------------------------

        private IEnumerator AssertProbesFit(Probe[] probes, string code)
        {
            var found = new List<List<TMP_Text>>();
            var all = new List<TMP_Text>();
            for (int p = 0; p < probes.Length; p++)
            {
                List<TMP_Text> labels = FindLabels(probes[p].Pattern);
                Assert.Greater(labels.Count, 0, "칸을 찾지 못했다: " + probes[p].Pattern);
                found.Add(labels);
                all.AddRange(labels);
            }

            ActivateWithAncestors(all);
            yield return null;

            string expectedFont = code == KoreanCode ? JuaFontName : PlayModeTestHelpers.EnglishFontName;
            for (int p = 0; p < probes.Length; p++)
            {
                Assert.Greater(probes[p].Texts.Length, 0, "잴 글자가 없다: " + probes[p].Pattern);
                for (int i = 0; i < found[p].Count; i++)
                {
                    TMP_Text label = found[p][i];
                    string path = PlayModeTestHelpers.PathOf(label.transform);
                    Assert.AreEqual(expectedFont, label.font.name, path + " 의 글꼴이 그 언어의 것이 아니다 (잰 폭이 믿을 수 없다)");
                    for (int t = 0; t < probes[p].Texts.Length; t++)
                    {
                        AssertFits(label, probes[p].Texts[t], path + " (" + code + ")");
                    }
                }
            }
        }

        // 글자를 넣고 다시 그려, 세로로 넘치지 않고 (줄바꿈이 켜져 있어도) 줄 하나하나가 칸의 폭에 들어가는지 본다.
        private static void AssertFits(TMP_Text label, string text, string where)
        {
            label.text = text;
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, where + " 이 세로로 넘친다: " + text);

            float limit = label.rectTransform.rect.width + LayoutTolerance;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                float width = label.GetPreferredValues(lines[i], UnboundedSize, UnboundedSize).x;
                Assert.LessOrEqual(width, limit, where + " 이 가로로 넘친다 (폭 " + width + " > 칸 " + limit + "): " + lines[i]);
            }
        }

        // 경로(루트부터)가 무늬에 맞는 TMP_Text 를 꺼진 것까지 찾는다.
        private static List<TMP_Text> FindLabels(string pattern)
        {
            var regex = new Regex(pattern);
            var found = new List<TMP_Text>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (regex.IsMatch(PlayModeTestHelpers.PathOf(text.transform)))
                {
                    found.Add(text);
                }
            }

            return found;
        }

        private static void ActivateWithAncestors(List<TMP_Text> labels)
        {
            for (int i = 0; i < labels.Count; i++)
            {
                for (Transform node = labels[i].transform; node != null; node = node.parent)
                {
                    if (!node.gameObject.activeSelf)
                    {
                        node.gameObject.SetActive(true);
                    }
                }
            }
        }

        // ---- 숫자 칸 -----------------------------------------------------------------------------------------------

        private static Probe[] NumericProbes(string id)
        {
            switch (id)
            {
                case "HudCoins":
                    return One(HudCoinsPath, "444444");
                case "ShopCoins":
                    return One(Window("UI_Shop") + "Coins/Label$", "444444");
                case "FurnitureCoins":
                    return One(Window("UI_Furniture") + "Coins/Label$", "444444");
                case "HotbarCount":
                    return One("^UI_Hud/Hotbar/(Panel/Slot\\d+|Toggle/Held)/Count$", "44");
                case "ShopPrice":
                    return One(Window("UI_Shop") + "Row\\d+/Price$", "444");
                case "KitchenCount":
                    return One(Window("UI_Kitchen") + "Row\\d+/Ingredient\\d+/Count$", "44/4");
                case "WorkWage":
                    return One(Window("UI_Work") + "Row\\d+/Wage$", "444");
                case "WorkMaxPay":
                    return One(Window("UI_Work") + "MaxPayAmount$", "444");
                case "FestivalTickets":
                    return One(Window("UI_Festival") + "Tickets$", "44");
                case "FestivalEntryPoints":
                    return One(Window("UI_Festival") + "EntryRoot/Entry\\d+/Points$", "444");
                case "FestivalResultScore":
                    return One(Window("UI_Festival") + "ResultRoot/Result\\d+/Score$", "444");
                case "FestivalReward":
                    return One(Window("UI_Festival") + "ResultRoot/Result\\d+/Reward/Label$", "+44");
                case "FestivalPrizeCost":
                    return One(Window("UI_Festival") + "Prize\\d+/Cost$", "44");
                case "FurnitureCost":
                    return One(Window("UI_Furniture") + "Row\\d+/Cost\\d+/Label$", "44/44", "4444");
                case "QuestRowCount":
                    return One(Window("UI_QuestBoard") + "Row\\d+/Count$", "44 / 44");
                case "AlmanacProgress":
                    return One(Window("UI_Almanac") + "Progress$", "44/44");
                case "QuestCoins":
                    return One(Window("UI_QuestBoard") + "Coins/Count$", "444 / 444");
                default:
                    Assert.Fail("모르는 숫자 칸: " + id);
                    return null;
            }
        }

        // ---- 런타임 문구 --------------------------------------------------------------------------------------------

        private Probe[] RuntimeProbes(string id, StringTable table)
        {
            const string NoticePath = "^UI_Hud/Notice/Plate/Label$";
            string summaryBase = "^UI_Hud/UI_DaySummary/";
            string dialogueBase = "^UI_Hud/UI_Dialogue/Window/";
            var seasons = new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

            switch (id)
            {
                case "NoticeFixed":
                {
                    string[] keys =
                    {
                        TextKeys.NoticeBagFull, TextKeys.NoticeNothingToShip, TextKeys.NoticeShipPick, TextKeys.NoticeSeedPick, TextKeys.NoticeOutOfSeason, TextKeys.NoticeFishCaught,
                        TextKeys.NoticeFishEscaped, TextKeys.NoticeDelivered, TextKeys.NoticeNothingToDeliver, TextKeys.NoticeCoinsLast,
                        TextKeys.NoticeQuestCompleted, TextKeys.NoticeCooked, TextKeys.NoticeEaten, TextKeys.NoticeAlreadyFed,
                        TextKeys.NoticeEatConfirm, TextKeys.NoticeWorkerHired, TextKeys.NoticeCantPlace, TextKeys.NoticeBought,
                        TextKeys.NoticeCrafted, TextKeys.NoticeExpandConfirm, TextKeys.NoticeHomeExpanded, TextKeys.NoticePetHungry,
                        TextKeys.NoticePetBefriended, TextKeys.NoticePetBefriendedHome, TextKeys.NoticePetAlreadyFed,
                        TextKeys.NoticePetNotFood, TextKeys.NoticePetSulking, TextKeys.NoticePetFollows, TextKeys.NoticePetStays,
                        TextKeys.NoticeKeepsake, TextKeys.NoticeFestivalOver, TextKeys.NoticeFestivalNoTickets,
                        TextKeys.NoticeAtelierBuilt, TextKeys.NoticeAtelierHire, TextKeys.NoticeAtelierExpanded, TextKeys.AtelierNeeds("CheeseVat"),
                        TextKeys.AtelierNeeds("PickleJar"), TextKeys.AtelierNeeds("AgingShelf"), TextKeys.NoticeAtelierUses,
                        TextKeys.NoticeAtelierBusyTomorrow,
                        TextKeys.NoticeGuideWalk, TextKeys.NoticeGuideAway, TextKeys.NoticeGuideHarvest, TextKeys.NoticeGuidePlant, TextKeys.NoticeGuideWater,
                        TextKeys.NoticeGuideBox, TextKeys.NoticeGuideSleep, TextKeys.NoticeGuideShop, TextKeys.NoticeGuideNeighbor,
                        TextKeys.NoticeGuideBoard, TextKeys.NoticeGuideCrop, TextKeys.NoticeGuideForage, TextKeys.NoticeGuideFish,
                        TextKeys.NoticeGuideGift,
                        TextKeys.GuideLine("fishing"), TextKeys.GuideLine("seasonEnd"), TextKeys.GuideLine("pet"), TextKeys.GuideLine("map"),
                        TextKeys.GuideLine("festival"), TextKeys.GuideLine("rain"), TextKeys.GuideLine("repeat"), TextKeys.GuideLine("offline"),
                        TextKeys.GuideLine("neighbor"), TextKeys.GuideLine("gift"), TextKeys.GuideLine("board"), TextKeys.GuideLine("forage"),
                        TextKeys.GuideLine("ranch"), TextKeys.GuideLine("almanac"), TextKeys.GuideLine("kitchen"), TextKeys.GuideLine("furniture"),
                        TextKeys.GuideLine("craft"), TextKeys.GuideLine("worker"), TextKeys.GuideLine("sleep"),
                    };
                    return One(NoticePath, Texts(table, keys));
                }

                case "GuideGoals":
                    return One("^UI_Hud/GuideGoal/Plate/Label$", GuideGoalTexts(table));

                case "NoticeShipped":
                    return One(
                        NoticePath, GameText.Format(table, TextKeys.NoticeShipped, "444"), GameText.Format(table, TextKeys.NoticeShipConfirm, "44"),
                        GameText.Format(table, TextKeys.NoticeShippedKept, "444", "44"), GameText.Format(table, TextKeys.NoticeShipKept, "44"),
                        GameText.Format(table, TextKeys.NoticeShipQuest, "44"));
                case "NoticeCrateTaken":
                    // 수 하나를 받는 안내들: 받는 상자에서 꺼낸 수, 익는 설비의 남은 밤의 수 (S18).
                    return One(
                        NoticePath,
                        GameText.Format(table, TextKeys.NoticeCrateTaken, "44"),
                        GameText.Format(table, TextKeys.NoticeAtelierBusyNights, "4"));
                case "NoticePetCounts":
                    return One(
                        NoticePath,
                        GameText.Format(table, TextKeys.NoticePetLiked, "4", "4"),
                        GameText.Format(table, TextKeys.NoticePetFed, "4", "4"),
                        GameText.Format(table, TextKeys.NoticePetHearts, "4", "4"));
                case "NoticeNewEntry":
                {
                    var texts = new List<string>();
                    foreach (string name in AllNames(table))
                    {
                        texts.Add(GameText.Format(table, TextKeys.NoticeNewEntry, name));
                    }

                    return One(NoticePath, texts.ToArray());
                }

                case "NoticeNewEntryMore":
                {
                    var texts = new List<string>();
                    foreach (string name in AllNames(table))
                    {
                        texts.Add(GameText.Format(table, TextKeys.NoticeNewEntryMore, name, "44"));
                    }

                    return One(NoticePath, texts.ToArray());
                }

                case "NoticeFestivalNext":
                {
                    var texts = new List<string>();
                    foreach (Season season in seasons)
                    {
                        texts.Add(GameText.Format(
                            table, TextKeys.NoticeFestivalNext, ClockTextFormatter.FormatDate(table, season, LastDayOfSeason)));
                    }

                    return One(NoticePath, texts.ToArray());
                }

                case "NoticeFestivalOpensAt":
                    return One(NoticePath, GameText.Format(table, TextKeys.NoticeFestivalOpensAt, ClockTextFormatter.FormatTime(EndOfDayMinute)));
                case "NoticeFestivalEve":
                {
                    var texts = new List<string>();
                    foreach (Season season in seasons)
                    {
                        texts.Add(GameText.Format(table, TextKeys.NoticeFestivalEve, GameText.Get(table, TextKeys.FestivalTitle(season))));
                    }

                    return One(NoticePath, texts.ToArray());
                }

                case "ClockHud":
                {
                    var texts = new List<string>();
                    foreach (Season season in seasons)
                    {
                        texts.Add(ClockTextFormatter.FormatClock(table, season, LastDayOfSeason, EndOfDayMinute, ClockStepMinutes));
                    }

                    return One("^UI_Hud/Clock/Label$", texts.ToArray());
                }

                case "SummaryTitle":
                {
                    var texts = new List<string>();
                    foreach (Season season in seasons)
                    {
                        texts.Add(GameText.Format(
                            table, TextKeys.SummaryTitle, ClockTextFormatter.FormatDate(table, season, LastDayOfSeason), WidestYear));
                    }

                    return One(summaryBase + "Title$", texts.ToArray());
                }

                case "SummaryBodyForced":
                {
                    // 열네 줄: 강제 취침의 첫 줄, 수 줄 열둘 (일꾼의 줄 셋이 Earned 아래, 공방의 줄이 그 아래), 계절이 바뀐 줄 (WorkLayoutTests 의 가장 긴 정산).
                    var summary = new DaySummary(LastDayOfSeason, SleptMinute, true);
                    AddCountLine(summary, table, TextKeys.SummaryLineHarvested, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineGrew, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineOutOfSeason, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineForaged, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineCaught, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineCollected, "4");
                    AddCountLine(summary, table, TextKeys.SummaryLineShipped, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineEarned, "444444");
                    AddCountLine(summary, table, TextKeys.SummaryLineBrought, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineWages, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineSkipped, "4");
                    AddCountLine(summary, table, TextKeys.SummaryLineAtelierWaiting, "44");
                    string body = DaySummaryFormatter.FormatBody(table, summary, ClockStepMinutes, Seasons.DaysPerSeason);
                    Assert.AreEqual(14, body.Split('\n').Length, "전제: 정산 본문이 열네 줄이다");
                    return One(summaryBase + "Body$", body);
                }

                case "SummaryBodyAway":
                {
                    var summary = DaySummary.CreateAway(LastDayOfSeason - 2, SleptMinute, 44);
                    AddCountLine(summary, table, TextKeys.SummaryLineGrew, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineOutOfSeason, "44");
                    AddCountLine(summary, table, TextKeys.SummaryLineShipped, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineEarned, "444444");
                    string body = DaySummaryFormatter.FormatBody(table, summary, ClockStepMinutes, Seasons.DaysPerSeason);
                    string title = DaySummaryFormatter.FormatTitle(table, summary, Seasons.DaysPerSeason);
                    return new[] { new Probe(summaryBase + "Body$", body), new Probe(summaryBase + "Title$", title) };
                }

                case "SummaryBodySlept":
                {
                    var summary = new DaySummary(LastDayOfSeason, SleptMinute, false);
                    AddCountLine(summary, table, TextKeys.SummaryLineHarvested, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineShipped, "444");
                    AddCountLine(summary, table, TextKeys.SummaryLineEarned, "444444");
                    return One(
                        summaryBase + "Body$",
                        DaySummaryFormatter.FormatBody(table, summary, ClockStepMinutes, Seasons.DaysPerSeason));
                }

                case "DialogueLines":
                {
                    var texts = new List<string>();
                    foreach (string key in KeysWithPrefix(table, "dialogue."))
                    {
                        if (key != TextKeys.DialogueFriendship && key != TextKeys.DialogueGive && !key.Contains(".gift."))
                        {
                            texts.Add(DialogueFormatter.FormatBody(table, GameText.Get(table, key), HeartsAndFriendshipMax, HeartsAndFriendshipMax));
                        }
                    }

                    return One(dialogueBase + "Body$", texts.ToArray());
                }

                case "DialogueGiftLines":
                {
                    var texts = new List<string>();
                    foreach (string key in KeysWithPrefix(table, "dialogue."))
                    {
                        if (key.Contains(".gift."))
                        {
                            texts.Add(DialogueFormatter.FormatBody(table, GameText.Get(table, key), HeartsAndFriendshipMax, HeartsAndFriendshipMax));
                        }
                    }

                    return One(dialogueBase + "Body$", texts.ToArray());
                }

                case "DialogueName":
                    return One(dialogueBase + "Title$", Names(table, "name.cat."));
                case "WorkHint":
                    return One(Window("UI_Work") + "Hint$", WorkPanel.FormatHint(table, HeartsAndFriendshipMax));
                case "WorkCrate":
                    return One(Window("UI_Work") + "Crate/Label$", WorkPanel.FormatCrate(table, 44, 44));
                case "WorkStatus":
                {
                    var texts = new List<string>();
                    foreach (WorkStatus status in Enum.GetValues(typeof(WorkStatus)))
                    {
                        string text = WorkPanel.FormatStatus(table, status);
                        if (!string.IsNullOrEmpty(text))
                        {
                            texts.Add(text);
                        }
                    }

                    return One(Window("UI_Work") + "Row\\d+/Status$", texts.ToArray());
                }

                case "WorkCellNames":
                    return One(Window("UI_Work") + "Row\\d+/Cell\\d+/Label$", Names(table, "name.cat."));
                case "AlmanacDetail":
                    return One(
                        Window("UI_Almanac") + "Cell\\d+/Detail$",
                        AlmanacPanel.FormatLevel(table, TextKeys.AlmanacHearts, HeartsAndFriendshipMax, HeartsAndFriendshipMax),
                        AlmanacPanel.FormatLevel(table, TextKeys.AlmanacFriendship, HeartsAndFriendshipMax, HeartsAndFriendshipMax));
                case "AlmanacCellNames":
                    return One(Window("UI_Almanac") + "Cell\\d+/Name$", new List<string>(AllNames(table)).ToArray());
                case "AlmanacClaim":
                    return One(
                        Window("UI_Almanac") + "ClaimButton/Label$",
                        GameText.Get(table, TextKeys.AlmanacClaim),
                        GameText.Get(table, TextKeys.AlmanacClaimed));
                case "FestivalTitle":
                {
                    var texts = new List<string>();
                    foreach (Season season in seasons)
                    {
                        texts.Add(GameText.Get(table, TextKeys.FestivalTitle(season)));
                    }

                    return One(Window("UI_Festival") + "Title$", texts.ToArray());
                }

                case "FestivalHint":
                    return One(
                        Window("UI_Festival") + "EntryRoot/Hint$",
                        GameText.Get(table, TextKeys.FestivalHintPick),
                        GameText.Get(table, TextKeys.FestivalHintEmpty));
                case "FestivalYouAndCount":
                {
                    var names = new List<string>(Names(table, "name.cat."));
                    names.Add(GameText.Get(table, TextKeys.FestivalYou));
                    return new[]
                    {
                        new Probe(Window("UI_Festival") + "ResultRoot/Result\\d+/Name$", names.ToArray()),
                        new Probe(Window("UI_Festival") + "EntryRoot/Entry\\d+/Count$", GameText.Format(table, TextKeys.FestivalCount, "44")),
                    };
                }

                default:
                    Assert.Fail("모르는 런타임 문구: " + id);
                    return null;
            }
        }

        // 라벨은 표에서 꺼낸 글자로 정산 줄에 들어간다 (DayCycle 의 줄 만들기와 같다).
        private static void AddCountLine(DaySummary summary, StringTable table, string labelKey, string value)
        {
            summary.AddLine(GameText.Get(table, labelKey), value);
        }

        private static string Window(string panelName)
        {
            return WindowPrefix + panelName + WindowInner;
        }

        private static Probe[] One(string pattern, params string[] texts)
        {
            return new[] { new Probe(pattern, texts) };
        }

        private static string[] Texts(StringTable table, string[] keys)
        {
            var texts = new string[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                texts[i] = GameText.Get(table, keys[i]);
            }

            return texts;
        }

        private static List<string> KeysWithPrefix(StringTable table, string prefix)
        {
            var keys = new List<string>();
            foreach (StringTableEntry entry in table.Values)
            {
                if (entry.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    keys.Add(entry.Key);
                }
            }

            return keys;
        }

        private static string[] Names(StringTable table, string prefix)
        {
            return Texts(table, KeysWithPrefix(table, prefix).ToArray());
        }

        // 새 항목 안내와 도감 칸에 이름으로 나오는 것: 아이템, 애완동물, 주민.
        private static IEnumerable<string> AllNames(StringTable table)
        {
            foreach (string prefix in new[] { "name.item.", "name.pet.", "name.cat." })
            {
                foreach (string name in Names(table, prefix))
                {
                    yield return name;
                }
            }
        }

        private sealed class Probe
        {
            public Probe(string pattern, params string[] texts)
            {
                Pattern = pattern;
                Texts = texts;
            }

            public string Pattern { get; }

            public string[] Texts { get; }
        }
    }
}
