using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 새 게임의 첫 아침 (M10h S5) 을 좁은 화면과 넓은 화면, 두 언어로 남긴다: 선물 줄이 있는 정산 판, 깬 방 (골라진 깔개, 목표, 놓기 버튼), 놓은 뒤의 도장과 한 줄,
    /// 가방이 찬 날의 방, 문장뿐인 정산 판 셋 (선물만, 억지 잠, 그동안), 막혔을 때의 힌트 둘.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class WelcomeGiftCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-s5-";
        private const string ReviewPrefix = "m10h-s8-";
        private const string FurnishedJson = "{\"_isOn\":true,\"_goalIds\":[\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\",\"furnish\"],\"_lineIds\":[\"press\",\"walk\",\"map\",\"furniture\",\"rearrange\"]}";
        private const int LongestCoins = 999999;
        private const string PngExtension = ".png";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string CatnipSeedsId = "CatnipSeeds";
        private const string RearrangeId = "rearrange";
        private const string GuideSectionId = "guide";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string HomeEntrance = "FromFarm";
        private const string FirstDayJson = "{\"_isOn\":true,\"_goalIds\":[\"harvest\",\"plant\",\"water\",\"ship\",\"sleep\"],\"_lineIds\":[\"press\",\"walk\",\"map\"]}";
        private const int GiftDay = 2;
        private const int Morning = 600;
        private const int LeftoverCount = 4;
        private const float Tick = 0.02f;
        private const float HelpStep = 0.05f;

        // 고양이와 카메라, 접히는 판이 자리를 잡기까지 (실제 초).
        private const float SettleSeconds = 1f;

        private static readonly Vector2Int s_wakeCell = new Vector2Int(1, 4);
        private static readonly Vector2Int s_bedCell = new Vector2Int(1, 5);
        private static readonly Vector2Int s_field = new Vector2Int(5, 11);

        private static GuideSettings Settings => PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();

        /// <summary>좁은 화면과 노치가 있는 넓은 화면 (z = 1).</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
        }

        [UnityTest]
        public IEnumerator Capture_NewGame_FirstMorning([ValueSource(nameof(Screens))] Vector3Int screen, [Values(KoreanCode, EnglishCode)] string locale)
        {
            string directory = RequireDirectory();
            UseLanguage(locale);
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            PlayModeTestHelpers.Click(GameObject.Find(TitleCanvasName).transform, "NewGameButton");
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.enabled && !World.IsTransitioning, "첫 화면에서 걸을 수 있음");
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);

                // 안내가 시키는 첫날: 거두고 심고 물 주고 넣는다.
                yield return WorkField(null);
                yield return WorkField(CatnipSeedsId);
                yield return WorkField(null);
                RequestShip();
                yield return null;
                Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, HomeEntrance));
                yield return null;
                yield return SleepInBed();
                string prefix = "first-" + screen.x + "-" + locale + "-";
                Save(view, directory, prefix + "1-summary");

                yield return DismissSummary();
                yield return ShowMorning(GuideGoalKind.Furnish);
                Save(view, directory, prefix + "2-awake");

                Player.Steer(Vector2.zero);
                Assert.AreEqual(ActionKind.Place, Player.PickOffer().Kind, "깨자마자 놓기가 버튼에 없다");
                Assert.IsTrue(Act());
                GuideGoalPlate plate = Object.FindAnyObjectByType<GuideGoalPlate>();
                yield return PlayModeTestHelpers.WaitUntil(() => plate.IsStamping, "도장");
                yield return PlayModeTestHelpers.WaitForRealSeconds(Settings.StampSeconds * 0.5f);
                Save(view, directory, prefix + "3-stamp");
                yield return PlayModeTestHelpers.WaitUntil(() => !plate.IsStamping, "다음 목표");

                // 깬 자리에서 놓은 직후에는 버튼이 "자기" 라 줄이 뜨지 않는다 (M10h S8d). 깔개를 향해 돌아서면 "집기" 와 함께 뜬다.
                Player.Face(Vector2Int.right);
                Player.Face(Vector2Int.down);
                yield return WaitForLine(RearrangeId);
                yield return null;
                Save(view, directory, prefix + "4-line");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_FullBag_RugIsInTheRoom([ValueSource(nameof(Screens))] Vector3Int screen, [Values(KoreanCode, EnglishCode)] string locale)
        {
            string directory = RequireDirectory();
            UseLanguage(locale);
            yield return LoadHome(false, s_wakeCell, PlayModeTestHelpers.FullBagJson(Inventory.NoSelection), GuideSectionId, FirstDayJson);
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return SleepInBed();
                string prefix = "full-" + screen.x + "-" + locale + "-";
                Save(view, directory, prefix + "1-summary");
                yield return DismissSummary();
                yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
                Save(view, directory, prefix + "2-awake");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_SentencesOnlyAndHints([ValueSource(nameof(Screens))] Vector3Int screen, [Values(KoreanCode, EnglishCode)] string locale)
        {
            string directory = RequireDirectory();
            UseLanguage(locale);
            string prefix = "short-" + screen.x + "-" + locale + "-";
            yield return LoadWild(
                true, PlayModeTestHelpers.HomeRegionId, s_wakeCell, GiftDay, Morning,
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.WelcomeRugItemId, 1)), GuideSectionId, FirstDayJson);
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return ShowMorning(GuideGoalKind.Furnish);
                yield return ShootHint(view, directory, prefix + "hint-place", TextKeys.NoticeGuidePlace);

                // 스스로 다시 골라 칸을 놓으면 가방에서 고르라고 한다.
                Bag.ToggleSelection(Bag.SelectedIndex);
                yield return null;
                Services.Get<EventBus>().Publish(new GuideHint(true, TextKeys.NoticeGuidePickFurniture));
                yield return ShootText(view, directory, prefix + "hint-pick", TextKeys.NoticeGuidePickFurniture);

                // 바로 위에서 고른 칸을 놓았으므로 그림은 표에서 찾는다 (그림 없는 선물 줄을 찍지 않게).
                Assert.IsTrue(
                    PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem(PlayModeTestHelpers.WelcomeRugItemId, out ItemDefinition rug),
                    "집들이 깔개가 표에 없다");
                var gift = new DaySummary(1, 1290, false);
                gift.SetGift(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineGift), rug.Icon);
                Night.Show();

                // 흐름이 하는 대로 침대 곁에 달빛을 둔다 (M10h S8c). 없으면 실제와 다른 고른 밤이 찍힌다.
                Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "집에 침대가 없다");
                Night.LightBed(bed.transform.position);
                yield return ShootSummary(view, directory, prefix + "gift-only", gift);

                // 가장 긴 하루에 선물까지 받았다 (M10h S8): 줄들 아래의 그림과 한 줄.
                DaySummary longest = CreateWidestSummary(false, LongestLines(), LongestCoins);
                longest.SetGift(gift.GiftLabel, gift.GiftIcon);
                yield return ShootSummary(view, directory, ReviewPrefix + screen.x + "-" + locale + "-gift-longest", longest, false);
                yield return ShootSummary(view, directory, prefix + "forced", new DaySummary(5, 1440, true));
                yield return ShootSummary(view, directory, prefix + "away", DaySummary.CreateAway(12, 900, 3));
                yield return ShootSummary(view, directory, prefix + "rest", new DaySummary(5, 1290, false));
                Night.Hide();
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_ThirdMorning_RugInFrontOfTheBed([ValueSource(nameof(Screens))] Vector3Int screen, [Values(KoreanCode, EnglishCode)] string locale)
        {
            // M10h S8: 둘째 날에 배운 대로 깬 자리의 앞 칸에 깔개를 놓아 둔 방. 셋째 날 아침의 큰 버튼은 "집기" 가 아니고, 스스로 그쪽을 다시 밀면 집기다.
            string directory = RequireDirectory();
            UseLanguage(locale);
            yield return LoadWild(
                false, PlayModeTestHelpers.HomeRegionId, s_wakeCell, GiftDay, Morning, null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.WelcomeRugItemId, s_wakeCell.x, s_wakeCell.y - 1)),
                GuideSectionId, FurnishedJson);
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return SleepInBed();
                yield return DismissSummary();
                yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
                ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
                Assert.AreNotEqual(ActionKind.Take, button.ShownKind, "셋째 날 아침의 버튼이 집기다");
                string prefix = ReviewPrefix + screen.x + "-" + locale + "-third-";
                view.Save(Path.Combine(directory, prefix + "1-awake" + PngExtension));

                Player.Face(Vector2Int.down);
                yield return PlayModeTestHelpers.WaitUntil(() => button.ShownKind == ActionKind.Take, "스스로 본 뒤의 집기");
                yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds * 0.5f);
                view.Save(Path.Combine(directory, prefix + "2-turned" + PngExtension));
            }
            finally
            {
                view.End();
            }
        }

        private IEnumerator ShootSummary(PhoneView view, string directory, string name, DaySummary summary, bool hasStepPrefix = true)
        {
            yield return OpenSummary(summary);
            if (hasStepPrefix)
            {
                Save(view, directory, name);
            }
            else
            {
                view.Save(Path.Combine(directory, name + PngExtension));
            }

            yield return CloseSummary();
        }

        // 정산에 나올 수 있는 줄 전부 (SummaryPanelTests 의 가장 긴 하루와 같다). 4 는 Jua 의 가장 넓은 숫자다.
        private static string LongestLines()
        {
            string[] counted =
            {
                TextKeys.SummaryLineHarvested, TextKeys.SummaryLineGrew, TextKeys.SummaryLineOutOfSeason, TextKeys.SummaryLineForaged,
                TextKeys.SummaryLineCaught, TextKeys.SummaryLineCollected, TextKeys.SummaryLineShipped, TextKeys.SummaryLineBrought,
                TextKeys.SummaryLineWages, TextKeys.SummaryLineSkipped, TextKeys.SummaryLineAtelierWaiting,
            };
            var lines = new List<string>();
            foreach (string key in counted)
            {
                lines.Add(GameText.Get(GameText.CurrentTable(), key) + ": 444");
            }

            lines.Add(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineQuestCompleted));
            return string.Join("\n", lines);
        }

        private IEnumerator ShootHint(PhoneView view, string directory, string name, string key)
        {
            GuideController guide = Object.FindAnyObjectByType<GuideController>();
            for (float passed = 0f; passed < Settings.HintIdleSeconds + 1f; passed += HelpStep)
            {
                guide.Help(HelpStep);
            }

            yield return ShootText(view, directory, name, key);
        }

        private IEnumerator ShootText(PhoneView view, string directory, string name, string key)
        {
            string text = GameText.Get(GameText.CurrentTable(), key);
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    Notice.Advance(Tick);
                    return Notice.IsVisible && Notice.Text == text;
                },
                "안내가 뜸: " + key);
            yield return null;
            Save(view, directory, name);
        }

        // 밭 한 줄을 앞에서부터 누른다. seedId 가 있으면 그 씨앗을 들고 심는다 (갈고 심고).
        private IEnumerator WorkField(string seedId)
        {
            for (int i = 0; i < LeftoverCount; i++)
            {
                if (seedId != null)
                {
                    SelectItem(seedId);
                }

                Assert.IsTrue(UseCell(s_field + Vector2Int.right * i), "밭일 " + i);
                yield return null;
            }
        }

        private IEnumerator SleepInBed()
        {
            StandFacing(s_wakeCell, s_bedCell - s_wakeCell);
            yield return null;
            Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
        }

        private static IEnumerator ShowMorning(GuideGoalKind goal)
        {
            GuideGoalPlate plate = Object.FindAnyObjectByType<GuideGoalPlate>();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return PlayModeTestHelpers.WaitUntil(() => plate.Goal == goal && button.ShownKind == ActionKind.Place, "아침의 목표와 버튼");
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
        }

        private IEnumerator WaitForLine(string id)
        {
            string text = GameText.Get(GameText.CurrentTable(), TextKeys.GuideLine(id));
            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible && Notice.Text == text, "한 줄이 뜸: " + id);
        }

        private void UseLanguage(string locale)
        {
            UseDeviceLanguage(locale == KoreanCode ? SystemLanguage.Korean : SystemLanguage.English);
        }

        private static void Save(PhoneView view, string directory, string name)
        {
            view.Save(Path.Combine(directory, FilePrefix + name + PngExtension));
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
    }
}
