using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 Boot·Title·Game 씬을 보는 테스트의 바탕: 임시 폴더의 저장, 가짜 기기 언어, 가상 터치스크린, 뒷정리.
    /// 씬을 열기 전에 게임의 등록 경로(GameServices)를 임시 폴더로 먼저 돌려 실제 저장 폴더에 닿지 않는다.
    /// </summary>
    public abstract class GameSceneTestBase
    {
        protected const string Korean = "ko";
        protected const string English = "en";
        protected const string TitleCanvas = "UI_Title";
        protected const string ResultCanvas = "UI_Result";
        protected const string StartButton = TitleCanvas + "/StartButton";
        protected const string LanguageButtonPrefix = TitleCanvas + "/LanguageButton_";
        protected const string RematchButton = ResultCanvas + "/Content/RematchButton";
        protected const string ToTitleButton = ResultCanvas + "/Content/TitleButton";
        protected const string ShoveButton = "UI_ProtoHud/ShoveButton";
        protected const string StickKnob = "UI_ProtoHud/StickBase/Stick";
        protected const float FastTimeScale = 12f;

        private const string TouchscreenName = "MakjaTestTouchscreen";
        private const float TimeoutSeconds = 60f;

        private string _dataRoot;
        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected static MatchDirector Director => Object.FindAnyObjectByType<ProtoMatch>().Director;
        protected static string LocaleCode => LocalizationSettings.SelectedLocale.Identifier.Code;

        [SetUp]
        public void PrepareIsolatedRun()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenName);
            Time.timeScale = 1f;
            _dataRoot = Path.Combine(Application.temporaryCachePath, "PlayModeTests", Guid.NewGuid().ToString("N"));
            ColdStart(SystemLanguage.English);
        }

        [UnityTearDown]
        public IEnumerator CleanUpIsolatedRun()
        {
            Time.timeScale = 1f;
            string savePath = Services.TryGet(out SaveSystem saves) ? saves.FilePath : null;
            string settingsPath = Services.TryGet(out DeviceSettings settings) ? settings.FilePath : null;
            if (Services.TryGet(out ISceneFlow flow)) yield return WaitUntil(() => !flow.IsLoading, "씬 로드의 끝");

            yield return DestroySceneObjects();
            if (_touchscreen != null) InputSystem.RemoveDevice(_touchscreen);
            _touchscreen = null;
            InputSystem.settings.backgroundBehavior = _previousBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
            Services.Clear();
            LocalizationSettings.Instance.ResetState();
            if (Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);

            // 정리한 뒤에 단언한다. 여기서 실패해도 다음 테스트는 깨끗하게 시작한다.
            StringAssert.StartsWith(_dataRoot, savePath, "게임 저장이 임시 폴더 밖에 있었다");
            StringAssert.StartsWith(_dataRoot, settingsPath, "기기 설정이 임시 폴더 밖에 있었다");
        }

        /// <summary>앱을 새로 켠 상태로 만든다: 서비스를 비우고 같은 임시 폴더를 다시 읽고, 시작 언어를 다시 고르게 한다. 그다음 씬을 연다.</summary>
        protected void ColdStart(SystemLanguage deviceLanguage)
        {
            Services.Clear();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(deviceLanguage));
            GameServices.EnsureRegistered(_dataRoot);
            LocalizationSettings.Instance.ResetState();
        }

        /// <summary>저장 없이 껐다 켠 것: 씬의 오브젝트를 지우고 새로 켠 상태로 만든다.</summary>
        protected IEnumerator Relaunch(SystemLanguage deviceLanguage)
        {
            yield return DestroySceneObjects();
            ColdStart(deviceLanguage);
        }

        /// <summary>Boot 를 열고 타이틀에 닿을 때까지 기다린다.</summary>
        protected static IEnumerator BootToTitle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.Title);
        }

        protected static IEnumerator WaitForScene(string sceneName)
        {
            var flow = Services.Get<ISceneFlow>();
            yield return WaitUntil(() => flow.CurrentScene == sceneName && !flow.IsLoading, sceneName + " 씬");

            // 새 씬의 Start 가 돌고 캔버스가 자리를 잡게 한다
            yield return null;
            yield return null;
        }

        /// <summary>타이틀의 시작을 손가락으로 눌러 경기가 차려질 때까지 기다린다.</summary>
        protected IEnumerator TouchStart()
        {
            yield return Tap(StartButton);
            yield return WaitForScene(SceneNames.Game);
            Assert.IsNotNull(Director, "경기가 차려지지 않았다");
        }

        /// <summary>배속으로 결과까지 기다린 뒤 원래 속도로 돌린다.</summary>
        protected static IEnumerator PlayToResult()
        {
            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Result, "경기의 결과");
            Time.timeScale = 1f;
            yield return null;
        }

        /// <summary>그 UI 의 가운데를 손가락 하나로 짧게 누른다.</summary>
        protected IEnumerator Tap(string path)
        {
            Vector2 point = CenterOf(path);
            Touch(1, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Touch(1, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        protected void Touch(int id, TouchPhase phase, Vector2 point)
        {
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = id, phase = phase, position = point });
        }

        protected static Vector2 CenterOf(string path)
        {
            var rect = (RectTransform)Find(path).transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        protected static GameObject Find(string path)
        {
            GameObject found = GameObject.Find(path);
            Assert.IsNotNull(found, "켜져 있는 오브젝트가 없다: " + path);
            return found;
        }

        /// <summary>조건이 될 때까지 기다린다 (실제 시간으로 잰다: 배치 모드의 프레임 수는 믿지 않는다).</summary>
        protected static IEnumerator WaitUntil(Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "기다리다 시간이 넘었다: " + what);
                yield return null;
            }
        }

        private static IEnumerator DestroySceneObjects()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                // 테스트 러너의 오브젝트(DontSave)는 건드리지 않는다
                if ((root.hideFlags & HideFlags.DontSave) == HideFlags.None) Object.Destroy(root);
            }

            yield return null;
        }
    }
}
