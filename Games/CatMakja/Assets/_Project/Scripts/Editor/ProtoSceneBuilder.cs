using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim.Headless;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 임시 판의 씬(`ProtoMatch`)을 만든다 (M1 S1). 템플릿 씬의 카메라와 Global Light 2D 는 그대로 두고 나머지 루트를 새로 짓는다.
    /// 도형과 HUD 는 실행할 때 코드가 그리므로 씬에는 뼈대와 SO 참조만 있다. S2 에서 정식 `Game` 씬이 대신한다.
    /// </summary>
    public static class ProtoSceneBuilder
    {
        private const string CameraName = "Main Camera";
        private const string LightName = "Global Light 2D";
        private const string MatchName = "ProtoMatch";
        private const string ViewName = "World";
        private const string HudName = "UI_ProtoHud";
        private const string EventSystemName = "EventSystem";
        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;
        private const float MatchHeight = 1f;
        private const float CameraDistance = 10f;
        private const int NormalLevel = 1;

        // 우리 팀은 히어로와 까미, 상대는 나비(깃발)와 모찌다. 헤드리스 보고의 첫 짝과 같다.
        private const string PlayerPersona = BalanceReport.Hero;
        private const string PartnerPersona = BalanceReport.Kkami;
        private const string EnemyRunnerPersona = BalanceReport.Nabi;
        private const string EnemyMatePersona = BalanceReport.Mochi;

        [MenuItem("CatGames/Makja/Build Proto Scene (overwrites)")]
        public static void Build()
        {
            MakjaDataBuilder.EnsureFolder(MakjaPaths.ScenesFolder);
            if (!File.Exists(MakjaPaths.ProtoScene))
            {
                // 템플릿 씬(카메라 + Global Light 2D)을 복사해 2D 조명 구성을 그대로 가져온다
                if (!File.Exists(MakjaPaths.TemplateScene) || !AssetDatabase.CopyAsset(MakjaPaths.TemplateScene, MakjaPaths.ProtoScene))
                {
                    throw new IOException("씬 생성 실패: " + MakjaPaths.ProtoScene);
                }
            }

            // 씬을 열면 그 전에 불러온 에셋 참조가 무효가 된다. 연 뒤에 불러온다.
            Scene scene = EditorSceneManager.OpenScene(MakjaPaths.ProtoScene, OpenSceneMode.Single);
            Camera camera = null;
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

            if (camera == null) throw new InvalidOperationException("템플릿 씬에 카메라가 없다: " + CameraName);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -CameraDistance), Quaternion.identity);
            ProtoCamera protoCamera = camera.GetComponent<ProtoCamera>();
            if (protoCamera == null) protoCamera = camera.gameObject.AddComponent<ProtoCamera>();

            var matchObject = new GameObject(MatchName);
            var viewObject = new GameObject(ViewName);
            viewObject.transform.SetParent(matchObject.transform, false);
            ProtoWorldView view = viewObject.AddComponent<ProtoWorldView>();

            var hudObject = new GameObject(HudName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = hudObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hudObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = MatchHeight;
            ProtoHud hud = hudObject.AddComponent<ProtoHud>();

            var eventSystem = new GameObject(EventSystemName, typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(eventSystem, scene);

            ProtoMatch match = matchObject.AddComponent<ProtoMatch>();
            var serialized = new SerializedObject(match);
            SetObject(serialized, "_tuning", MakjaDataBuilder.LoadRequired<SimTuningAsset>(MakjaPaths.SimTuning));
            SetObject(serialized, "_ai", MakjaDataBuilder.LoadRequired<AiTuningAsset>(MakjaPaths.AiTuning));
            SetObject(serialized, "_course", MakjaDataBuilder.LoadRequired<CourseAsset>(MakjaPaths.CourseAlleyA));
            SetObject(serialized, "_feel", MakjaDataBuilder.LoadRequired<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            SetObject(serialized, "_player", Persona(PlayerPersona));
            SetObject(serialized, "_partner", Persona(PartnerPersona));
            SetObject(serialized, "_enemyRunner", Persona(EnemyRunnerPersona));
            SetObject(serialized, "_enemyMate", Persona(EnemyMatePersona));
            SetObject(serialized, "_camera", protoCamera);
            SetObject(serialized, "_view", view);
            SetObject(serialized, "_hud", hud);

            string[] levels = { BalanceReport.Easy, BalanceReport.Normal, BalanceReport.Hard };
            SerializedProperty levelArray = Find(serialized, "_levels");
            levelArray.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            levelArray.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                levelArray.GetArrayElementAtIndex(i).objectReferenceValue =
                    MakjaDataBuilder.LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(levels[i]));
            }

            Find(serialized, "_startLevel").intValue = NormalLevel;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("씬 저장 실패: " + scene.path);
            }

            // S1 에는 이 씬 하나뿐이다. 빌드 목록에 올려야 PlayMode 테스트가 이름으로 불러온다. S2 의 ProjectSetup 이 Boot·Title·Game 으로 바꾼다.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MakjaPaths.ProtoScene, true) };
        }

        private static PersonaAsset Persona(string name)
        {
            return MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(name));
        }

        private static void SetObject(SerializedObject serialized, string name, Object value)
        {
            Find(serialized, name).objectReferenceValue = value;
        }

        private static SerializedProperty Find(SerializedObject serialized, string name)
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
