using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core.Localization;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>씬 빌더들이 함께 쓰는 도우미: 씬 열고 비우기, 캔버스, 표에 묶인 라벨과 단추, 직렬화 필드 채우기.</summary>
    internal static class SceneKit
    {
        private const string CameraName = "Main Camera";
        private const string LightName = "Global Light 2D";
        private const string EventSystemName = "EventSystem";
        private const string PointActionName = "Point";
        private const string ClickActionName = "Click";
        private const string ScrollActionName = "ScrollWheel";
        private const string LabelName = "Label";
        private const string FixedLocaleField = "_fixedLocaleCode";
        private const string BuiltinButtonSprite = "UI/Skin/UISprite.psd";
        private const float CameraDistance = 10f;
        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;

        // 내장 스프라이트의 모서리(10 px)를 이만큼 키워 둥근 단추로 보이게 한다. 단추 그림은 S3 에서 온다.
        private const float ButtonCornerScale = 0.28f;

        /// <summary>씬을 열고(없으면 템플릿에서 만들고) 카메라와 Global Light 2D 만 남긴다. 연 뒤에 에셋을 불러온다 (열면 앞의 참조가 무효가 된다).</summary>
        public static Scene OpenEmptied(string path, Color background, out Camera camera)
        {
            ProjectSetup.EnsureScene(path);
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == CameraName)
                {
                    camera = root.GetComponent<Camera>();
                }
                else if (root.name != LightName)
                {
                    Object.DestroyImmediate(root);
                }
            }

            if (camera == null) throw new InvalidOperationException("씬에 카메라가 없다: " + path);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -CameraDistance), Quaternion.identity);
            return scene;
        }

        public static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("씬 저장 실패: " + scene.path);
        }

        /// <summary>
        /// EventSystem 과 UI 입력 모듈. 패키지의 DefaultInputActions 대신 키보드 바인딩이 없는 IA_UI 를 준다:
        /// 키보드의 ConfigurationChanged (한/영 전환, 하드웨어 키보드 연결)가 오면 키보드가 든 에셋은 통째로 다시 묶이고, 모듈이 쥔 손가락을 놓아 버린다 (실측, HeldTouchTests).
        /// </summary>
        public static EventSystem CreateEventSystem()
        {
            var eventSystem = new GameObject(EventSystemName, typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
            var module = eventSystem.GetComponent<InputSystemUIInputModule>();

            // 컴포넌트를 더할 때 에디터가 넣은 기본 액션을 먼저 비운다 (확인·이동 같은 나머지 칸이 남지 않게)
            module.UnassignActions();
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(MakjaPaths.UiActions);
            module.point = UiAction(PointActionName);
            module.leftClick = UiAction(ClickActionName);
            module.scrollWheel = UiAction(ScrollActionName);
            return eventSystem;
        }

        // 씬이 가리킬 수 있는 것은 에셋 안에 들여온 참조뿐이다 (InputActionReference.Create 로 만든 것은 씬에 저장되지 않는다)
        private static InputActionReference UiAction(string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(MakjaPaths.UiActions))
            {
                if (asset is InputActionReference reference && reference.action.name == name
                    && (reference.hideFlags & HideFlags.HideInHierarchy) == HideFlags.None) return reference;
            }

            throw new InvalidOperationException(MakjaPaths.UiActions + " 에 액션이 없다: " + name);
        }

        /// <summary>
        /// 화면을 덮는 루트 캔버스 (기준 1080×1920). fitsWhole 이면 기준 크기가 어느 화면비에서도 다 들어가고(Expand), 아니면 높이에 맞춘다 (경기 HUD).
        /// </summary>
        public static RectTransform CreateCanvas(string name, int sortingOrder, bool fitsWhole)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SafeAreaFitter));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = fitsWhole ? CanvasScaler.ScreenMatchMode.Expand : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            return (RectTransform)canvasObject.transform;
        }

        public static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>표의 글이 들어가는 한 줄 라벨. 글이 길면 상자에 맞게 줄어든다. fixedLocale 을 주면 글꼴이 언제나 그 언어의 것이다 (언어 단추).</summary>
        public static TextMeshProUGUI AddLabel(RectTransform rect, string key, float fontSize, float minFontSize, Color color, string fixedLocale = null)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = MakjaStrings.English(key);
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = minFontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;

            var localized = rect.gameObject.AddComponent<LocalizeStringEvent>();
            localized.StringReference.SetReference(GameText.TableName, key);

            // 프로퍼티의 set 은 메서드 그룹 이름이 없어 이름으로 델리게이트를 만든다
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(localized.OnUpdateString, setText);

            // 씬은 언어별 글꼴을 직접 가리키지 않는다 (가리키면 빌드에 두 번 실린다). 켜질 때 글꼴 표에서 바꾼다.
            var font = rect.gameObject.AddComponent<LocalizedFontAsset>();
            font.AssetReference.SetReference(GameText.AssetTableName, GameText.FontKey);
            if (fixedLocale != null)
            {
                var serialized = new SerializedObject(font);
                Find(serialized, FixedLocaleField).stringValue = fixedLocale;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return text;
        }

        public static Button CreateButton(
            Transform parent, string name, string key, Vector2 anchor, Vector2 position, Vector2 size,
            float fontSize, Color fill, Color textColor, string fixedLocale = null)
        {
            RectTransform rect = CreateRect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(BuiltinButtonSprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ButtonCornerScale;
            image.color = fill;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.selectedColor = colors.normalColor;
            button.colors = colors;

            RectTransform label = CreateRect(rect, LabelName, Vector2.zero, Vector2.zero, Vector2.zero);
            label.anchorMax = Vector2.one;
            float inset = size.y * 0.5f;
            label.sizeDelta = new Vector2(-inset, 0f);
            AddLabel(label, key, fontSize, fontSize * 0.5f, textColor, fixedLocale);
            return button;
        }

        public static void SetObject(SerializedObject serialized, string name, Object value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value), name);
            Find(serialized, name).objectReferenceValue = value;
        }

        public static void SetObjects(SerializedObject serialized, string name, Object[] values)
        {
            SerializedProperty array = Find(serialized, name);
            array.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        public static SerializedProperty Find(SerializedObject serialized, string name)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null)
            {
                throw new InvalidOperationException(serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + name);
            }

            return property;
        }
    }
}
