using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatGames.UI.SceneBuilding
{
    /// <summary>씬 빌더들이 함께 쓰는 도우미의 게임을 모르는 부분: 씬 열고 비우기, EventSystem, 캔버스, 자리, 단추, 세이프에어리어. 글자는 LabelKit 이 맡는다.</summary>
    public static class UiSceneKit
    {
        private const string CameraName = "Main Camera";
        private const string LightName = "Global Light 2D";
        private const string EventSystemName = "EventSystem";
        private const string PointActionName = "Point";
        private const string ClickActionName = "Click";
        private const string ScrollActionName = "ScrollWheel";
        private const float CameraDistance = 10f;

        /// <summary>
        /// 씬을 열고 카메라와 Global Light 2D 만 남긴다. 없으면 templatePath 의 씬을 복사해 만든다.
        /// 에셋은 연 뒤에 불러온다 (씬을 열면 앞의 참조가 무효가 된다).
        /// </summary>
        public static Scene OpenEmptied(string path, string templatePath, Color background, out Camera camera)
        {
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(templatePath, path)) throw new IOException("씬 생성 실패: " + path);
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == CameraName) camera = root.GetComponent<Camera>();
                else if (root.name != LightName) Object.DestroyImmediate(root);
            }

            if (camera == null) throw new InvalidOperationException("씬에 카메라가 없다: " + path);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -CameraDistance), Quaternion.identity);
            return scene;
        }

        /// <summary>씬을 저장한다. 실패하면 IOException.</summary>
        public static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("씬 저장 실패: " + scene.path);
        }

        /// <summary>
        /// EventSystem 과 UI 입력 모듈. actionsPath 는 Point, Click, ScrollWheel 만 있고 키보드 바인딩이 없는 액션 에셋이다. 패키지의 DefaultInputActions 를 쓰지 않는다:
        /// 키보드의 ConfigurationChanged (한/영 전환, 하드웨어 키보드 연결)가 오면 키보드가 든 에셋은 통째로 다시 묶이고, 모듈이 쥔 손가락을 놓아 버린다 (실측).
        /// </summary>
        public static EventSystem CreateEventSystem(string actionsPath)
        {
            var eventSystem = new GameObject(EventSystemName, typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
            var module = eventSystem.GetComponent<InputSystemUIInputModule>();

            // 컴포넌트를 더할 때 에디터가 넣은 기본 액션을 먼저 비운다 (확인·이동 같은 나머지 칸이 남지 않게)
            module.UnassignActions();
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(actionsPath);
            module.point = FindAction(actionsPath, PointActionName);
            module.leftClick = FindAction(actionsPath, ClickActionName);
            module.scrollWheel = FindAction(actionsPath, ScrollActionName);
            return eventSystem;
        }

        /// <summary>화면을 덮는 루트 캔버스. referenceSize 가 어느 화면비에서도 다 들어간다 (Expand). SafeAreaFitter 가 붙어 있다.</summary>
        public static RectTransform CreateCanvas(string name, int sortingOrder, Vector2 referenceSize)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SafeAreaFitter));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)canvasObject.transform;
        }

        /// <summary>부모의 한 점(anchor)에 붙는 자리.</summary>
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

        /// <summary>부모를 꽉 채우는 자리.</summary>
        public static RectTransform CreateFill(Transform parent, string name)
        {
            RectTransform rect = CreateRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>그림 하나를 단추로 만든다. 키보드와 게임패드로 옮겨 다니지 않는다.</summary>
        public static Button AddButton(Image plate)
        {
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        /// <summary>그 요소들을 세이프에어리어 안으로 옮기게 한다. 화면 전체를 덮는 것과 누르는 구역은 넣지 않는다.</summary>
        public static void FitSafeArea(RectTransform canvas, params RectTransform[] targets)
        {
            SceneFields.FillArray(canvas.GetComponent<SafeAreaFitter>(), "_targets", targets);
        }

        // 씬이 가리킬 수 있는 것은 에셋 안에 들여온 참조뿐이다 (InputActionReference.Create 로 만든 것은 씬에 저장되지 않는다)
        private static InputActionReference FindAction(string actionsPath, string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(actionsPath))
            {
                if (asset is InputActionReference reference && reference.action.name == name
                    && (reference.hideFlags & HideFlags.HideInHierarchy) == HideFlags.None) return reference;
            }

            throw new InvalidOperationException(actionsPath + " 에 액션이 없다: " + name);
        }
    }
}
