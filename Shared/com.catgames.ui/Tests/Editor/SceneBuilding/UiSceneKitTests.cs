using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Core.Localization;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.UI.SceneBuilding.Tests
{
    /// <summary>씬 빌더의 도우미가 만드는 것: 캔버스, 세이프에어리어, 단추, 표에 묶인 라벨. 열려 있는 씬에 잠깐 만들고 지운다.</summary>
    public sealed class UiSceneKitTests
    {
        private RectTransform _canvas;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiSceneKit.CreateCanvas("UiSceneKitTests", 3, new Vector2(390f, 844f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas.gameObject);
        }

        [Test]
        public void Canvas_KeepsTheReferenceSizeInsideAnyScreen()
        {
            var scaler = _canvas.GetComponent<CanvasScaler>();

            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            Assert.AreEqual(new Vector2(390f, 844f), scaler.referenceResolution);
            Assert.AreEqual(3, _canvas.GetComponent<Canvas>().sortingOrder);
        }

        [Test]
        public void FitSafeArea_CalledWithFewerTargets_DropsTheOldOnes()
        {
            RectTransform first = UiSceneKit.CreateFill(_canvas, "First");
            RectTransform second = UiSceneKit.CreateFill(_canvas, "Second");
            UiSceneKit.FitSafeArea(_canvas, first, second);
            UiSceneKit.FitSafeArea(_canvas, first);

            SerializedProperty targets = SceneFields.Find(new SerializedObject(_canvas.GetComponent<SafeAreaFitter>()), "_targets");
            Assert.AreEqual(1, targets.arraySize);
            Assert.AreSame(first, targets.GetArrayElementAtIndex(0).objectReferenceValue);
        }

        [Test]
        public void Button_IsNotReachedByNavigation()
        {
            var plate = UiSceneKit.CreateRect(_canvas, "Button", Vector2.zero, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            Button button = UiSceneKit.AddButton(plate);

            Assert.AreEqual(Navigation.Mode.None, button.navigation.mode);
            Assert.AreSame(plate, button.targetGraphic);
        }

        [Test]
        public void Label_IsBoundToItsKeyAndTheFontTable()
        {
            var kit = new LabelKit("Texts", "Assets", "font.ui");
            TextMeshProUGUI label = kit.AddLabel(UiSceneKit.CreateFill(_canvas, "Label"), "title.start", "시작", 30f, 18f, Color.white);

            var localized = label.GetComponent<LocalizeStringEvent>();
            Assert.AreEqual("Texts", localized.StringReference.TableReference.TableCollectionName);
            Assert.AreEqual("title.start", localized.StringReference.TableEntryReference.Key);
            Assert.AreEqual(1, localized.OnUpdateString.GetPersistentEventCount());
            Assert.AreSame(label, localized.OnUpdateString.GetPersistentTarget(0));
            Assert.AreEqual("set_text", localized.OnUpdateString.GetPersistentMethodName(0));
            Assert.AreEqual("font.ui", label.GetComponent<LocalizedFontAsset>().AssetReference.TableEntryReference.Key);
        }

        [Test]
        public void Number_IsNotLocalizedAndKeepsOneFont()
        {
            TextMeshProUGUI number = new LabelKit("Texts", "Assets", "font.ui").AddNumber(UiSceneKit.CreateFill(_canvas, "Number"), "ko", 30f, Color.white);

            Assert.IsNull(number.GetComponent<LocalizeStringEvent>(), "코드가 쓰는 라벨을 표가 덮어쓴다");
            Assert.AreEqual("ko", SceneFields.Find(new SerializedObject(number.GetComponent<LocalizedFontAsset>()), "_fixedLocaleCode").stringValue);
        }

        [Test]
        public void Fields_WithAWrongNameOrNoValue_Throw()
        {
            Assert.Throws<InvalidOperationException>(() => SceneFields.Fill(_canvas.GetComponent<SafeAreaFitter>(), ("_none", _canvas)));
            Assert.Throws<ArgumentNullException>(() => SceneFields.Fill(_canvas.GetComponent<SafeAreaFitter>(), ("_targets", null)));
        }

        [Test]
        public void EventSystem_WithoutItsActions_ThrowsInsteadOfUsingTheDefaults()
        {
            Assert.Throws<InvalidOperationException>(() => UiSceneKit.CreateEventSystem("Assets/NoSuchActions.inputactions"));
            Object.DestroyImmediate(Object.FindAnyObjectByType<InputSystemUIInputModule>().gameObject);
        }
    }
}
