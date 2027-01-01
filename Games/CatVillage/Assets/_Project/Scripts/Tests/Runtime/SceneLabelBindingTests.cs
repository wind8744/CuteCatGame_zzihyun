using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 씬의 정적 라벨이 표의 키에 묶여 있는지 본다. 영문자가 든 글자는 묶였거나, 런타임 컴포넌트가 글자를 쓰는 견본이어야 한다.
    /// 견본에는 바인딩을 붙이지 않는다 (붙이면 주인이 쓴 글자를 패키지가 덮는다).
    /// </summary>
    public sealed class SceneLabelBindingTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameLabelPath = "NewGameButton/Label";
        private const string TextSetterName = "set_text";
        private const string EnglishLetterPattern = "[A-Za-z]";
        private const string FurnitureOrderLabelPattern = @"(^|/)UI_Furniture/.+/Row\d+/OrderButton/Label$";

        // 주인이 글자를 쓰는 라벨의 경로 무늬. 호출마다 새 배열.
        private static string[] GameSamplePatterns()
        {
            return new[]
            {
                @"(^|/)Clock/Label$",
                @"(^|/)Notice/Plate/Label$",
                @"(^|/)UI_DaySummary/Sheet/Window/(Title|Lead|Body|Gift/Label)$",
                @"(^|/)UI_ExpandConfirm/Window/(Title|Body|PrimaryButton/Label)$",
                @"(^|/)UI_Dialogue/.+/(Title|Body)$",
                @"(^|/)UI_Almanac/.+/(Tab\d+/Label|ClaimButton/Label)$",
                @"(^|/)UI_Festival/.+/(Title|Hint|Entry\d+/Count|Result\d+/Name)$",
                @"(^|/)UI_Furniture/.+/(Title|Row\d+/OrderButton/Label)$",
                @"(^|/)UI_Shop/.+/Row\d+/BuyManyButton/Label$",
                @"(^|/)UI_Work/.+/(Crate/Label|Hint|Row\d+/Cell\d+/Label)$",
            };
        }

        private static string[] TitleSamplePatterns()
        {
            return new[] { @"^UI_TitleScreen/NewGameButton/Label$" };
        }

        [UnityTest]
        public IEnumerator Title_LabelsWithLetters_AreBoundOrKnownSamples()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            AssertLettersAreBoundOrSamples(TitleSamplePatterns());
        }

        [UnityTest]
        public IEnumerator Game_LabelsWithLetters_AreBoundOrKnownSamples()
        {
            yield return LoadGameFrozen();

            AssertLettersAreBoundOrSamples(GameSamplePatterns());
        }

        [UnityTest]
        public IEnumerator Game_Bindings_PointAtExistingKeys()
        {
            yield return LoadGameFrozen();

            LocalizeStringEvent[] bindings = FindBindings();
            Assert.Greater(bindings.Length, 0, "바인딩이 하나도 없다");
            StringTable table = GameText.CurrentTable();
            var offenders = new List<string>();
            foreach (LocalizeStringEvent binding in bindings)
            {
                string tableName = binding.StringReference.TableReference.TableCollectionName;
                string key = binding.StringReference.TableEntryReference.Key;
                bool isKnown = tableName == GameText.TableName
                    && !string.IsNullOrEmpty(key)
                    && table.GetEntry(key) != null
                    && !string.IsNullOrEmpty(table.GetEntry(key).Value);
                if (!isKnown)
                {
                    offenders.Add(PathOf(binding.transform) + " -> " + tableName + "/" + key);
                }
            }

            Assert.IsEmpty(offenders, "표에 없는 키에 묶인 라벨: " + string.Join(", ", offenders));
        }

        [UnityTest]
        public IEnumerator Game_Bindings_AreLiveInEditorAndRuntime()
        {
            yield return LoadGameFrozen();

            LocalizeStringEvent[] bindings = FindBindings();
            Assert.Greater(bindings.Length, 0, "바인딩이 하나도 없다");
            var offenders = new List<string>();
            foreach (LocalizeStringEvent binding in bindings)
            {
                // 이벤트가 그 라벨의 text 를 쓰고, 편집 중에도 도는 호출이어야 한다 (RuntimeOnly 면 편집기에서 잠든다).
                TMP_Text label = binding.GetComponent<TMP_Text>();
                UnityEventBase update = binding.OnUpdateString;
                bool isLive = update.GetPersistentEventCount() > 0
                    && ReferenceEquals(update.GetPersistentTarget(0), label)
                    && update.GetPersistentMethodName(0) == TextSetterName
                    && update.GetPersistentListenerState(0) == UnityEventCallState.EditorAndRuntime;
                if (!isLive)
                {
                    offenders.Add(PathOf(binding.transform));
                }
            }

            Assert.IsEmpty(offenders, "라벨의 text 에 이어지지 않았거나 편집 중에 잠든 바인딩: " + string.Join(", ", offenders));
        }

        [UnityTest]
        public IEnumerator Game_AfterLoad_LabelTextsEqualEnglishTable()
        {
            yield return LoadGameFrozen();

            // 꺼진 라벨은 구워진 영어 그대로, 켜진 라벨은 패키지가 넣은 영어다. 둘 다 표의 영어와 같아야 한다.
            StringTable table = GameText.CurrentTable();
            var offenders = new List<string>();
            foreach (LocalizeStringEvent binding in FindBindings())
            {
                string expected = GameText.Get(table, binding.StringReference.TableEntryReference.Key);
                string actual = binding.GetComponent<TMP_Text>().text;
                if (actual != expected)
                {
                    offenders.Add(PathOf(binding.transform) + ": '" + actual + "' != '" + expected + "'");
                }
            }

            Assert.IsEmpty(offenders, "표의 영어와 다른 라벨: " + string.Join(", ", offenders));
        }

        [UnityTest]
        public IEnumerator Game_AfterRefresh_KeepsSceneTexts()
        {
            yield return LoadGameFrozen();

            LocalizeStringEvent[] bindings = FindBindings();
            var before = new List<string>();
            foreach (LocalizeStringEvent binding in bindings)
            {
                before.Add(binding.GetComponent<TMP_Text>().text);
            }

            foreach (LocalizeStringEvent binding in bindings)
            {
                if (binding.isActiveAndEnabled)
                {
                    binding.RefreshString();
                }
            }

            for (int i = 0; i < bindings.Length; i++)
            {
                Assert.AreEqual(before[i], bindings[i].GetComponent<TMP_Text>().text, PathOf(bindings[i].transform));
            }
        }

        [UnityTest]
        public IEnumerator NewGameLabel_OnTitle_HasNoBinding()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 캔버스가 없다");
            Transform label = canvas.transform.Find(NewGameLabelPath);
            Assert.IsNotNull(label, NewGameLabelPath + " 가 없다");
            Assert.IsNull(label.GetComponent<LocalizeStringEvent>(), "TitleScreen 이 글자를 쓰는 라벨에 바인딩이 있다");
        }

        [UnityTest]
        public IEnumerator OrderLabels_InFurnitureWindow_HaveNoBinding()
        {
            yield return LoadGameFrozen();

            var pattern = new Regex(FurnitureOrderLabelPattern);
            int checkedCount = 0;
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (!pattern.IsMatch(PathOf(text.transform)))
                {
                    continue;
                }

                checkedCount++;
                Assert.IsNull(text.GetComponent<LocalizeStringEvent>(), "DecorController 가 글자를 쓰는 라벨에 바인딩이 있다: " + PathOf(text.transform));
            }

            Assert.Greater(checkedCount, 0, "가구 창의 주문 버튼 라벨을 찾지 못했다");
        }

        // 영문자가 든 글자는 바인딩이 있거나 견본 무늬에 든다. 꺼진 라벨도 본다.
        private static void AssertLettersAreBoundOrSamples(string[] samplePatterns)
        {
            var letters = new Regex(EnglishLetterPattern);
            var samples = new List<Regex>();
            foreach (string pattern in samplePatterns)
            {
                samples.Add(new Regex(pattern));
            }

            var offenders = new List<string>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                // 설정 창의 언어 버튼은 바인딩 없이 자기 언어의 글자로 구워진다 (어느 언어에서도 자기 표기로 남는다).
                if (!letters.IsMatch(text.text) || text.GetComponent<LocalizeStringEvent>() != null
                    || PlayModeTestHelpers.IsLanguageButton(text))
                {
                    continue;
                }

                string path = PathOf(text.transform);
                if (!samples.Exists(sample => sample.IsMatch(path)))
                {
                    offenders.Add(path + " = '" + text.text + "'");
                }
            }

            Assert.IsEmpty(offenders, "바인딩도 견본 무늬도 아닌, 영문자가 든 라벨: " + string.Join(", ", offenders));
        }

        private static LocalizeStringEvent[] FindBindings()
        {
            return Object.FindObjectsByType<LocalizeStringEvent>(FindObjectsInactive.Include);
        }

        // 루트부터의 경로 (UI_Hud/Clock/Label).
        private static string PathOf(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }
    }
}
