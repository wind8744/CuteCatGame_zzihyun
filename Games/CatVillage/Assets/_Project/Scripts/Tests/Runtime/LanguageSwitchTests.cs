using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 실행 중에 언어를 바꿀 때 화면이 따라오는지 본다 (SelectedLocale 에 대입). 한국어 글자는 literal 로, 영어는 S3 의 literal 그대로 단언한다.
    /// 영문자가 남았는지는 켜진 라벨 전부를 훑는다 (언어 버튼은 뺀다).
    /// </summary>
    public sealed class LanguageSwitchTests : SceneTestBase
    {
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string JuaFontName = "FNT_Jua_SDF";
        private const string LiberationFontName = "FNT_LiberationSans_SDF";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameLabelPath = "NewGameButton/Label";
        private const string NewGameConfirmName = "UI_NewGameConfirm";

        private const string EnglishClock = "Spring 1  06:00";
        private const string KoreanClock = "봄 1일  06:00";
        private const string KoreanShopTitle = "씨앗 가게";
        private const string KoreanNewGame = "새 게임";
        private const string KoreanEntryNotice = "새 항목: 당근";
        private const string KoreanEveNotice = "내일은 물고기 축제";
        private const string KoreanEatenNotice = "냠냠! 빨라졌어요";
        private const string KoreanMochi = "모찌";
        private const string KoreanFriendshipLine = "\n호감도 0 / 5";
        private const string KoreanForcedSummary = "깜빡 졸았어요. 이웃이 집에 데려다줬어요.";
        private const string KoreanSummaryTitle = "1년 봄 1일";
        private const string CarrotItemId = "Carrot";

        private const int ShippedCount = 12;
        private const float Tick = 0.01f;
        private const float TinyStep = 0.0001f;
        private const float WidthTolerance = 0.01f;
        private const int SavedDay = 3;
        private const int SavedMinute = 615;

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_UpdatesEveryBoundLabel()
        {
            yield return LoadGameFrozen();
            // Game 씬의 바인딩은 전부 창 안에 있고 창은 닫힌 채 시작한다. 창 하나를 연 채로 언어를 바꿔야 켜진 바인딩이 바뀌는 것을 본다.
            RequestShop();
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "가게 창이 열림");

            SelectLocale(KoreanCode);
            yield return null;

            // 기대값은 표에서 읽지 않고 글자로 적는다 (표가 틀려도 통과하는 것을 막는다). 가게 창이 열린 Game 씬에서 켜진 바인딩의 키다.
            var expectedByKey = new Dictionary<string, string>
            {
                { "shop.title", "씨앗 가게" },
                { "common.close", "닫기" },
                { "common.buy", "사기" },
            };
            int checkedCount = 0;
            foreach (LocalizeStringEvent binding in Object.FindObjectsByType<LocalizeStringEvent>())
            {
                string key = binding.StringReference.TableEntryReference.Key;
                Assert.IsTrue(expectedByKey.TryGetValue(key, out string expected), "기대값을 적지 않은 키: " + key);
                Assert.AreEqual(expected, binding.GetComponent<TMP_Text>().text, PlayModeTestHelpers.PathOf(binding.transform));
                checkedCount++;
            }

            Assert.Greater(checkedCount, 0, "켜진 바인딩이 하나도 없다");
            PlayModeTestHelpers.AssertNoLatinLetters("Game");
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_UpdatesHiddenWindowLabelsWhenShown()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);

            RequestShop();
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "가게 창이 열림");
            yield return null;

            Assert.AreEqual(KoreanShopTitle, FindLabel(Shop.transform, "Title").text);
            Assert.AreEqual(JuaFontName, FindLabel(Shop.transform, "Title").font.name);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_SwitchesEveryLabelFont()
        {
            yield return LoadGameFrozen();

            SelectLocale(KoreanCode);
            yield return null;

            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (!PlayModeTestHelpers.IsLanguageButton(text))
                {
                    Assert.AreEqual(JuaFontName, text.font.name, PlayModeTestHelpers.PathOf(text.transform));
                }
            }
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_KeepsSharedMaterials()
        {
            yield return LoadGameFrozen();

            SelectLocale(KoreanCode);
            yield return null;

            // 글꼴이 바뀌어도 라벨마다 머티리얼 사본이 생기지 않는다: 켜진 라벨 전부가 글꼴 에셋의 머티리얼 하나를 나눠 쓴다.
            var materials = new HashSet<Material>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (!PlayModeTestHelpers.IsLanguageButton(text))
                {
                    materials.Add(text.fontSharedMaterial);
                }
            }

            Assert.AreEqual(1, materials.Count, "라벨들이 머티리얼 하나를 나눠 쓰지 않는다");
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_ChangesInSameFrame()
        {
            yield return LoadGameFrozen();

            SelectLocale(KoreanCode);

            // 프레임을 넘기지 않고 곧바로 바뀌어 있다 (동기 읽기).
            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
            Assert.AreEqual(JuaFontName, FindLabel(ClockDisplay.transform, "Label").font.name);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_RedrawsClock()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(EnglishClock, ClockDisplay.Text, "전제: 영어 시계");

            SelectLocale(KoreanCode);

            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_HidesShownNotice()
        {
            yield return LoadGameFrozen();
            Services.Get<EventBus>().Publish(new ProduceShipped(ShippedCount));
            Assert.IsTrue(Notice.IsVisible, "전제: 안내가 떠 있다");

            SelectLocale(KoreanCode);

            Assert.IsFalse(Notice.IsVisible, "옛 언어의 안내가 남았다: " + Notice.Text);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_KeepsQueuedEntryAndShowsItInKorean()
        {
            yield return LoadGameFrozen();
            Services.Get<EventBus>().Publish(new ProduceShipped(ShippedCount));
            Services.Get<EventBus>().Publish(new AlmanacItemDiscovered(CarrotItemId));

            SelectLocale(KoreanCode);
            Notice.Advance(Tick);

            Assert.IsTrue(Notice.IsVisible, "기다리던 새 항목이 뜨지 않았다");
            Assert.AreEqual(KoreanEntryNotice, Notice.Text);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKorean_RemakesQueuedEveNotice()
        {
            yield return LoadGameFrozen();
            Services.Get<EventBus>().Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Summer, PlayModeTestHelpers.SpringFairDay));
            Assert.IsFalse(Notice.IsVisible, "전제: 전날 안내는 온 자리에서 뜨지 않는다");

            SelectLocale(KoreanCode);
            Notice.Advance(Tick);

            Assert.IsTrue(Notice.IsVisible, "기다리던 전날 안내가 뜨지 않았다");
            Assert.AreEqual(KoreanEveNotice, Notice.Text);
        }

        [UnityTest]
        public IEnumerator SelectLocale_ToKoreanWithSave_ShowsNewGameLabel()
        {
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute));
            RestartSaveSystem();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Assert.AreEqual("New Game", NewGameLabel().text, "전제: 영어의 새 게임");

            SelectLocale(KoreanCode);

            Assert.AreEqual(KoreanNewGame, NewGameLabel().text);
        }

        [UnityTest]
        public IEnumerator SelectLocale_BackToEnglish_RestoresTextsAndFonts()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            yield return null;

            SelectLocale(EnglishCode);
            yield return null;

            Assert.AreEqual(EnglishClock, ClockDisplay.Text);
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (!PlayModeTestHelpers.IsLanguageButton(text))
                {
                    Assert.AreEqual(LiberationFontName, text.font.name, PlayModeTestHelpers.PathOf(text.transform));
                }
            }

            PlayModeTestHelpers.AssertNoHangul("Game");
        }

        [UnityTest]
        public IEnumerator SelectLocale_BackToEnglish_RestoresMeasuredWidths()
        {
            yield return LoadGameFrozen();
            TMP_Text[] labels = Object.FindObjectsByType<TMP_Text>();
            var before = new List<float>();
            foreach (TMP_Text label in labels)
            {
                before.Add(label.GetPreferredValues().x);
            }

            SelectLocale(KoreanCode);
            yield return null;
            SelectLocale(EnglishCode);
            yield return null;

            for (int i = 0; i < labels.Length; i++)
            {
                Assert.AreEqual(before[i], labels[i].GetPreferredValues().x, WidthTolerance, PlayModeTestHelpers.PathOf(labels[i].transform));
            }
        }

        [UnityTest]
        public IEnumerator Window_OpenedAfterKorean_HasNoLatinLetters(
            [Values("Shop", "Board", "Kitchen", "Work", "FurnitureShop", "Craft", "Almanac", "Festival", "SleepConfirm", "NewGameConfirm")]
            string window)
        {
            if (window == "Festival")
            {
                yield return LoadFestivalAtBooth(true, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute, null, null);
            }
            else if (window == "NewGameConfirm")
            {
                PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute));
                RestartSaveSystem();
                yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            }
            else
            {
                yield return LoadGameFrozen();
            }

            SelectLocale(KoreanCode);
            yield return OpenWindow(window);

            PlayModeTestHelpers.AssertNoLatinLetters(window);
        }

        [UnityTest]
        public IEnumerator Dialogue_AfterKorean_HasNoLatinLetters()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);

            RequestTalk(MochiId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "대사 창이 열림");
            yield return null;

            Assert.AreEqual(KoreanMochi, DialoguePanel.TitleText);
            StringAssert.EndsWith(KoreanFriendshipLine, DialoguePanel.BodyText);
            PlayModeTestHelpers.AssertNoLatinLetters("Dialogue");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Summary_AfterKorean_HasNoLatinLetters()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);

            yield return SleepToSummary();
            yield return null;

            Assert.AreEqual(KoreanSummaryTitle, SummaryPanel.TitleText);
            StringAssert.StartsWith(KoreanForcedSummary, SummaryPanel.BodyText);
            PlayModeTestHelpers.AssertNoLatinLetters("Summary");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Window_OpenedAfterBackToEnglish_HasNoHangul([Values("Shop", "Almanac")] string window)
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            yield return null;
            SelectLocale(EnglishCode);

            yield return OpenWindow(window);

            PlayModeTestHelpers.AssertNoHangul(window);
        }

        [UnityTest]
        public IEnumerator SelectLocale_AfterSceneChange_LogsNoErrors()
        {
            UseDeviceLanguage(SystemLanguage.Korean);
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            // 시작 버튼으로 Game 씬으로 넘어가도 옛 씬의 구독이 남아 오류를 내지 않는다 (예상 밖의 오류 로그는 테스트를 실패시킨다).
            PlayModeTestHelpers.Click(Canvas(), NewGameButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
            SelectLocale(EnglishCode);
            yield return null;
            SelectLocale(KoreanCode);
            yield return null;

            Assert.AreEqual(KoreanClock, ClockDisplay.Text);
        }

        [UnityTest]
        public IEnumerator Advance_AfterKorean_DoesNotAllocate()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            Services.Get<EventBus>().Publish(new ProduceShipped(ShippedCount));
            Assert.IsTrue(Notice.IsVisible, "전제: 안내가 떠 있다");

            // 처음 불릴 때 한 번만 생기는 할당을 미리 지나게 한 뒤 같은 델리게이트를 잰다.
            TestDelegate advance = () => Notice.Advance(TinyStep);
            advance();

            Assert.That(advance, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator AlreadyFed_AfterKoreanEatenNotice_DoesNotOverwrite()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            Services.Get<EventBus>().Publish(new DishEaten());
            Assert.AreEqual(KoreanEatenNotice, Notice.Text, "전제: 먹은 안내");

            Services.Get<EventBus>().Publish(new AlreadyFed());

            // 어느 안내가 떠 있는지는 글자가 아니라 키로 가른다. 언어가 달라도 같다.
            Assert.AreEqual(KoreanEatenNotice, Notice.Text);
        }

        private IEnumerator OpenWindow(string window)
        {
            switch (window)
            {
                case "Shop":
                    RequestShop();
                    yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "가게 창이 열림");
                    break;
                case "Board":
                    RequestBoard();
                    yield return PlayModeTestHelpers.WaitUntil(() => Board.IsOpen, "게시판 창이 열림");
                    break;
                case "Kitchen":
                    RequestKitchen();
                    yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "요리 창이 열림");
                    break;
                case "Work":
                    RequestWorkBoard();
                    yield return PlayModeTestHelpers.WaitUntil(() => WorkWindow.IsOpen, "일꾼 창이 열림");
                    break;
                case "FurnitureShop":
                    RequestFurnitureShop();
                    yield return PlayModeTestHelpers.WaitUntil(() => FurnitureWindow.IsOpen, "가구 창이 열림");
                    break;
                case "Craft":
                    RequestCraftTable();
                    yield return PlayModeTestHelpers.WaitUntil(() => FurnitureWindow.IsOpen, "작업대 창이 열림");
                    break;
                case "Almanac":
                    RequestBookshelf();
                    yield return PlayModeTestHelpers.WaitUntil(() => AlmanacWindow.IsOpen, "도감 창이 열림");
                    break;
                case "Festival":
                    RequestBooth();
                    yield return PlayModeTestHelpers.WaitUntil(() => FestivalWindow.IsOpen, "축제 창이 열림");
                    break;
                case "SleepConfirm":
                    RequestSleep(false);
                    yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                    break;
                case "NewGameConfirm":
                    PlayModeTestHelpers.Click(Canvas(), NewGameButtonName);
                    ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);
                    yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 창이 열림");
                    break;
                default:
                    Assert.Fail("알 수 없는 창: " + window);
                    break;
            }

            // 한 프레임을 넘겨 그려지게 한다.
            yield return null;
        }

        private static TMP_Text FindLabel(Transform root, string name)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == name)
                {
                    return text;
                }
            }

            Assert.Fail("라벨이 없다: " + root.name + "/" + name);
            return null;
        }

        private static Transform Canvas()
        {
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 캔버스가 없다: " + TitleCanvasName);
            return canvas.transform;
        }

        private static TMP_Text NewGameLabel()
        {
            return Canvas().Find(NewGameLabelPath).GetComponent<TMP_Text>();
        }
    }
}
