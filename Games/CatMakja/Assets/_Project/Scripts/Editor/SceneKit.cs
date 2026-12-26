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
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.UI;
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
        private const string PlateName = "Plate";
        private const string FixedLocaleField = "_fixedLocaleCode";
        private const string UiGroup = "UI";
        internal const string PressedSuffix = "Pressed";
        private const string KoreanNumbers = MakjaStrings.KoreanCode;
        private const float CameraDistance = 10f;
        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;

        // 단추 그림의 아래쪽은 두께다. 글은 그만큼 올려 윗면의 가운데에 선다.
        private const float ButtonThickness = 14f;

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

            // 대문자의 가운데를 상자의 가운데에 맞춘다: 밑줄이 언제나 같은 높이에 온다. 글자 모양의 가운데로 맞추면(Midline) g, y 처럼
            // 아래로 내려오는 글자가 있는 낱말만 위로 올라가고, 줄 높이로 맞추면(Center) Jua 의 한글이 글자 크기의 0.07 배만큼 위로 뜬다.
            // 첫 줄만 보고 맞추므로 여러 줄이 되는 글에는 Midline 을 준다.
            text.alignment = TextAlignmentOptions.Capline;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            Localize(text, key, fixedLocale);
            return text;
        }

        /// <summary>코드가 채우는 숫자 라벨. 어느 언어에서나 같은 둥근 글꼴이다.</summary>
        public static TextMeshProUGUI AddNumber(RectTransform rect, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Capline)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = "0";
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            AddFont(text, KoreanNumbers);
            return text;
        }

        /// <summary>코드가 글을 쓰는 라벨 (중계 자막). 글꼴은 언어를 따르고, 길면 상자에 맞게 줄어든다.</summary>
        public static TextMeshProUGUI AddWrittenText(RectTransform rect, float fontSize, float minFontSize, Color color)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = minFontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            AddFont(text, null);
            return text;
        }

        /// <summary>글을 표의 키에, 글꼴을 글꼴 표에 묶는다. 화면의 글과 판 위의 글이 함께 쓴다.</summary>
        public static void Localize(TMP_Text text, string key, string fixedLocale = null)
        {
            var localized = text.gameObject.AddComponent<LocalizeStringEvent>();
            localized.StringReference.SetReference(GameText.TableName, key);

            // 프로퍼티의 set 은 메서드 그룹 이름이 없어 이름으로 델리게이트를 만든다
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(localized.OnUpdateString, setText);

            AddFont(text, fixedLocale);
        }

        // 씬은 언어별 글꼴을 직접 가리키지 않는다 (가리키면 빌드에 두 번 실린다). 켜질 때 글꼴 표에서 바꾼다.
        private static void AddFont(TMP_Text text, string fixedLocale)
        {
            var font = text.gameObject.AddComponent<LocalizedFontAsset>();
            font.AssetReference.SetReference(GameText.AssetTableName, GameText.FontKey);
            if (fixedLocale != null)
            {
                var serialized = new SerializedObject(font);
                Find(serialized, FixedLocaleField).stringValue = fixedLocale;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>UI 그림 하나. 가장자리가 있는 그림은 늘여 쓴다. 누름을 받지 않는다.</summary>
        public static Image CreateImage(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            return CreateImage(parent, name, MakjaViewBuilder.LoadSprite(UiGroup, sprite), anchor, position, size);
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = CreateRect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>누르는 동안 그림이 바뀌는 단추. 같은 이름에 Pressed 가 붙은 그림이 눌린 모습이다.</summary>
        public static Button CreateImageButton(
            Transform parent, string name, string sprite, string pressedSprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, sprite, anchor, position, size);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = MakjaViewBuilder.LoadSprite(UiGroup, pressedSprite) };

            // 키보드와 게임패드로 옮겨 다니지 않는다 (키보드는 KeyMenu 가 받는다)
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        /// <summary>그림 하나를 눌림 모습이 없는 단추로 만든다 (고르는 판, 줄, 작은 딱지).</summary>
        public static Button AddPlainButton(Image plate, SoundId? sound)
        {
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (sound.HasValue) AddSound(button, sound.Value);
            return button;
        }

        /// <summary>누르는 자리(size)보다 그림을 안으로 들인 단추. 줄 안에 드는 단추가 줄의 테두리에 붙지 않으면서도 엄지에는 넓다.</summary>
        public static Button CreateInsetButton(Transform parent, string name, Sprite sprite, SoundId sound, Vector2 position, Vector2 size, Vector2 inset)
        {
            var area = CreateRect(parent, name, new Vector2(0.5f, 0.5f), position, size).gameObject.AddComponent<Image>();
            area.color = Color.clear;
            area.canvasRenderer.cullTransparentMesh = true;
            Button button = AddPlainButton(area, sound);
            button.targetGraphic = CreateImage(area.transform, PlateName, sprite, new Vector2(0.5f, 0.5f), Vector2.zero, size - inset * 2f);
            return button;
        }

        /// <summary>글이 든 넓은 단추와 그 소리.</summary>
        public static Button CreateButton(
            Transform parent, string name, string key, string sprite, SoundId sound, Vector2 anchor, Vector2 position, Vector2 size,
            float fontSize, Color textColor, string fixedLocale = null)
        {
            Button button = CreateImageButton(parent, name, sprite, sprite + PressedSuffix, anchor, position, size);
            AddButtonLabel(button.transform, size.y, key, fontSize, textColor, fixedLocale);
            AddSound(button, sound);
            return button;
        }

        /// <summary>단추 그림의 윗면 가운데에 서는 글.</summary>
        public static void AddButtonLabel(Transform plate, float height, string key, float fontSize, Color textColor, string fixedLocale = null)
        {
            RectTransform label = CreateRect(plate, LabelName, Vector2.zero, Vector2.zero, Vector2.zero);
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(height * 0.25f, ButtonThickness);
            label.offsetMax = new Vector2(-height * 0.25f, 0f);
            AddLabel(label, key, fontSize, fontSize * 0.5f, textColor, fixedLocale);
        }

        /// <summary>같은 단추에 겹쳐 두고 하나만 켜는 둘째 글. 꺼진 채로 만든다.</summary>
        public static GameObject CopyLabel(Button button, string name, string key, float fontSize)
        {
            var first = (RectTransform)button.transform.Find(LabelName);
            RectTransform label = CreateRect(button.transform, name, first.anchorMin, Vector2.zero, Vector2.zero);
            label.anchorMax = first.anchorMax;
            label.offsetMin = first.offsetMin;
            label.offsetMax = first.offsetMax;
            AddLabel(label, key, fontSize, fontSize * 0.5f, button.GetComponentInChildren<TextMeshProUGUI>().color);
            label.gameObject.SetActive(false);
            return label.gameObject;
        }

        /// <summary>그 화면에 키보드를 붙인다: Enter 는 main, Esc 는 cancel (없으면 null), 방향키로 buttons 사이를 옮긴다.</summary>
        public static KeyMenu AddKeyMenu(Component screen, Button main, Button cancel, params Button[] buttons)
        {
            Image cursor = CreateImage(screen.transform, "Cursor", "SPR_Focus_Ring", Vector2.zero, Vector2.zero, Vector2.zero);
            cursor.gameObject.SetActive(false);
            var component = screen.gameObject.AddComponent<KeyMenu>();
            var menu = new SerializedObject(component);
            SetObjects(menu, "_buttons", buttons);
            if (main != null) SetObject(menu, "_default", main);
            if (cancel != null) SetObject(menu, "_cancel", cancel);
            SetObject(menu, "_cursor", cursor.rectTransform);
            menu.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        public static void AddSound(Button button, SoundId sound)
        {
            var serialized = new SerializedObject(button.gameObject.AddComponent<ButtonSound>());
            SetObject(serialized, "_set", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            Find(serialized, "_sound").intValue = (int)sound;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>그 요소를 세이프에어리어 안으로 옮기게 한다. 화면 전체를 덮는 것과 누르는 구역은 넣지 않는다.</summary>
        public static void Fit(RectTransform canvas, params Component[] targets)
        {
            var fitter = new SerializedObject(canvas.GetComponent<SafeAreaFitter>());
            SetObjects(fitter, "_targets", Array.ConvertAll(targets, target => (Object)target.transform));
            fitter.ApplyModifiedPropertiesWithoutUndo();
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

        /// <summary>글의 칸 여럿: (필드, 값).</summary>
        public static void SetKeys(SerializedObject serialized, params (string Field, string Key)[] keys)
        {
            foreach ((string field, string key) in keys) Find(serialized, field).stringValue = key;
        }

        public static void SetStrings(SerializedObject serialized, string name, string[] values)
        {
            SerializedProperty array = Find(serialized, name);
            array.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = values[i];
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
