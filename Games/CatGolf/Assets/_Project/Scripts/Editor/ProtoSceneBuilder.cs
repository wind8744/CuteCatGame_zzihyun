using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Proto;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using CatGames.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Editor
{
    /// <summary>임시 판의 씬과 홀 묶음을 만든다 (S1b). 두 번 돌려도 같다. 빌드 목록에는 넣지 않는다: 맥 앱은 MacPlayBuild 가 이 씬을 직접 고른다.</summary>
    public static class ProtoSceneBuilder
    {
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string CameraName = "Main Camera";
        private const string LightName = "Global Light 2D";
        private const float CameraDistance = 10f;
        private const float ReferenceWidth = 390f;
        private const float ReferenceHeight = 844f;

        // 재미 관문에 내놓는 홀 (M1 S1b)
        private static int[] GateHoles => new[] { 1, 2, 3, 4, 6, 11, 20, 22, 36 };

        // 흰 점을 끝까지 보이는, 가르치는 홀 (허브 §6.4)
        private static int[] WholePathHoles => new[] { 1, 2, 5, 28 };

        [MenuItem("CatGames/Setup/Rebuild Proto Hole Scene")]
        public static void Build()
        {
            GolfDataBuilder.Build();
            BuildHoles();
            BuildScene();
            AssetDatabase.SaveAssets();
        }

        private static void BuildHoles()
        {
            var serialized = new SerializedObject(GolfDataBuilder.LoadOrCreate<ProtoHolesAsset>(GolfPaths.ProtoHoles));
            SerializedProperty holes = Find(serialized, "_holes");
            holes.arraySize = GateHoles.Length;
            for (int i = 0; i < GateHoles.Length; i++)
            {
                int number = GateHoles[i];
                string[] files = Directory.GetFiles(GolfPaths.HolesFolder, number.ToString("00") + "_*.txt");
                if (files.Length != 1) throw new FileNotFoundException("홀의 글이 하나가 아니다: " + number);
                string text = File.ReadAllText(files[0]);
                HoleText.Parse(text);
                SerializedProperty hole = holes.GetArrayElementAtIndex(i);
                hole.FindPropertyRelative("_number").intValue = number;
                hole.FindPropertyRelative("_showsWholePath").boolValue = Array.IndexOf(WholePathHoles, number) >= 0;
                hole.FindPropertyRelative("_text").stringValue = text;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildScene()
        {
            if (!File.Exists(GolfPaths.ProtoScene) && !AssetDatabase.CopyAsset(GolfPaths.TemplateScene, GolfPaths.ProtoScene))
            {
                throw new IOException("씬 생성 실패: " + GolfPaths.ProtoScene);
            }

            Scene scene = EditorSceneManager.OpenScene(GolfPaths.ProtoScene, OpenSceneMode.Single);
            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == CameraName) camera = root.GetComponent<Camera>();
                else if (root.name != LightName) Object.DestroyImmediate(root);
            }

            if (camera == null) throw new InvalidOperationException("씬에 카메라가 없다: " + scene.path);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -CameraDistance), Quaternion.identity);
            if (!camera.TryGetComponent(out HoleFraming framing)) framing = camera.gameObject.AddComponent<HoleFraming>();

            // 씬을 연 뒤에 불러온다: 열면 앞서 불러온 참조가 무효가 된다
            var tuning = Load<ShotTuningAsset>(GolfPaths.ShotTuning);
            var feel = Load<FeelSettingsAsset>(GolfPaths.FeelSettings);
            var holes = Load<ProtoHolesAsset>(GolfPaths.ProtoHoles);
            var material = Load<Material>(UnlitMaterial);

            // 임시 판은 키보드로 메뉴를 옮겨 다니지 않는다. 누른 단추가 스페이스로 다시 눌리지 않게 한다.
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = false;

            RectTransform canvas = CreateCanvas();
            RectTransform padRect = CreateFullRect(canvas, "AimPad");
            var padImage = padRect.gameObject.AddComponent<Image>();
            padImage.color = Color.clear;
            var pad = padRect.gameObject.AddComponent<AimPad>();
            RectTransform hudRect = CreateFullRect(canvas, "Hud");
            var hud = hudRect.gameObject.AddComponent<ProtoHud>();
            FillTargets(canvas.GetComponent<SafeAreaFitter>(), hudRect);

            var runner = new GameObject("HoleRunner").AddComponent<HoleRunner>();
            Fill(runner, ("_tuning", tuning), ("_feel", feel), ("_pad", pad));
            var view = new GameObject("ProtoHoleView").AddComponent<ProtoHoleView>();
            Fill(view, ("_runner", runner), ("_pad", pad), ("_framing", framing), ("_feel", feel), ("_material", material));
            var game = new GameObject("ProtoGame").AddComponent<ProtoGame>();
            Fill(game, ("_runner", runner), ("_hud", hud), ("_holes", holes));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("씬 저장 실패: " + scene.path);
        }

        private static RectTransform CreateCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SafeAreaFitter));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)canvasObject.transform;
        }

        private static RectTransform CreateFullRect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("에셋이 없다: " + path);
        }

        private static void Fill(Object target, params (string Name, Object Value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string name, Object value) in fields) Find(serialized, name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillTargets(SafeAreaFitter fitter, RectTransform target)
        {
            var serialized = new SerializedObject(fitter);
            SerializedProperty targets = Find(serialized, "_targets");
            targets.arraySize = 1;
            targets.GetArrayElementAtIndex(0).objectReferenceValue = target;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject target, string name)
        {
            return target.FindProperty(name) ?? throw new InvalidOperationException(target.targetObject.GetType().Name + " 에 칸이 없다: " + name);
        }
    }
}
