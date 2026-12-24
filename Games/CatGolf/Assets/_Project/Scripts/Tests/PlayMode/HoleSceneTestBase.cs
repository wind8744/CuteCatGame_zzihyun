#if UNITY_EDITOR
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
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 실제 Boot·Title·Game 씬을 불러와 가상 터치와 마우스로 하는 테스트의 바탕. 씬을 열기 전에 게임의 등록 경로를 임시 폴더로 먼저 돌려 실제 저장 폴더에 닿지 않는다.
    /// 자리는 화면의 mm 로 준다: 화면이 어떤 크기든 폰을 쥔 손과 같은 거리다.
    /// </summary>
    public abstract class HoleSceneTestBase
    {
        protected const int First = 1;
        protected const int Second = 2;

        // 390×844 pt 인 폰의 화면 높이 (mm)
        protected const float PhoneHeight = 131.5f;
        private const float TimeoutSeconds = 30f;

        private string _dataRoot;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected HoleRunner Runner { get; private set; }
        protected GameScreen Game { get; private set; }
        protected Touchscreen Screen { get; private set; }
        protected Mouse Mouse { get; private set; }
        protected Keyboard Keyboard { get; private set; }
        protected HolePlay Play => Runner.Play;
        protected Stroke Stroke => Runner.Play.Session.Stroke;

        /// <summary>손가락을 처음 대는 자리 (픽셀). 단추가 없는 화면 가운데다.</summary>
        protected Vector2 Middle { get; set; }

        [SetUp]
        public void SetUpInput()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Screen = InputSystem.AddDevice<Touchscreen>("GolfTestTouch");
            Mouse = InputSystem.AddDevice<Mouse>("GolfTestMouse");
            Keyboard = InputSystem.AddDevice<Keyboard>("GolfTestKeyboard");
            Time.timeScale = 1f;
            _dataRoot = Path.Combine(Application.temporaryCachePath, "PlayModeTests", Guid.NewGuid().ToString("N"));
            ColdStart(SystemLanguage.English);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            string savePath = Services.TryGet(out SaveSystem saves) ? saves.FilePath : null;
            string settingsPath = Services.TryGet(out DeviceSettings device) ? device.FilePath : null;
            if (Services.TryGet(out ISceneFlow flow)) yield return WaitUntil(() => !flow.IsLoading, "씬 로드의 끝");
            InputSystem.RemoveDevice(Screen);
            InputSystem.RemoveDevice(Mouse);
            InputSystem.RemoveDevice(Keyboard);
            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;

            // 씬을 열지 않고 건너뛴 테스트에서는 활성 씬이 테스트 실행기의 것이다. 지우면 실행기가 멎는다.
            if (IsGameScene(SceneManager.GetActiveScene().name))
            {
                foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
                yield return null;
            }

            // 재생기는 씬을 넘어 산다. 두면 다음 테스트의 곡과 겹쳐 난다.
            foreach (SoundPlayer player in Object.FindObjectsByType<SoundPlayer>(FindObjectsInactive.Include)) Object.Destroy(player.gameObject);
            Services.Clear();
            LocalizationSettings.Instance.ResetState();
            if (Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);

            // 정리한 뒤에 단언한다. 여기서 실패해도 다음 테스트는 깨끗하게 시작한다.
            StringAssert.StartsWith(_dataRoot, savePath, "게임 저장이 임시 폴더 밖에 있었다");
            StringAssert.StartsWith(_dataRoot, settingsPath, "기기 설정이 임시 폴더 밖에 있었다");
        }

        /// <summary>앱을 새로 켠 상태로 만든다: 서비스를 비우고 임시 폴더로 등록하고 시작 언어를 다시 고르게 한다. 그다음 씬을 연다. 폴더는 한 테스트 동안 같다.</summary>
        /// <param name="utcNow">가짜 시계 (유닉스 초). null 이면 기기의 시계다.</param>
        /// <param name="zone">가짜 시간대. null 이면 UTC 다.</param>
        protected void ColdStart(SystemLanguage deviceLanguage, Func<long> utcNow = null, Func<TimeZoneInfo> zone = null)
        {
            Services.Clear();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(deviceLanguage));
            GameServices.EnsureRegistered(_dataRoot, utcNow, zone ?? (() => TimeZoneInfo.Utc));
            LocalizationSettings.Instance.ResetState();
        }

        /// <summary>Game 씬을 그 번호의 홀로 연다.</summary>
        protected IEnumerator LoadHole(int number)
        {
            Services.Get<GameFlow>().GoTo(number);
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return FindHole();
            Assert.AreEqual(number, Game.HoleNumber);
        }

        /// <summary>떠 있는 이야기의 그림을 눌러 넘기고, 그림이 다 걷힐 때까지 기다린다.</summary>
        protected IEnumerator PassStory()
        {
            var story = Object.FindAnyObjectByType<StoryScreen>();
            while (story.isActiveAndEnabled)
            {
                if (story.IsShown)
                {
                    yield return TouchAt(Second, TouchPhase.Began, PixelOf(story.gameObject));
                    yield return TouchAt(Second, TouchPhase.Ended, PixelOf(story.gameObject));
                }

                yield return null;
            }
        }

        /// <summary>열려 있는 Game 씬의 홀을 잡는다. 이야기의 그림이 덮고 있으면 먼저 넘긴다. 화면의 크기와 상관없이 폰의 mm 로 재게 한다.</summary>
        protected IEnumerator FindHole()
        {
            yield return null;
            Runner = Object.FindAnyObjectByType<HoleRunner>();
            Game = Object.FindAnyObjectByType<GameScreen>();
            Assert.IsNotNull(Runner, "씬에 HoleRunner 가 없다. CatGames > Golf > Rebuild World 를 돌린다");
            if (Object.FindAnyObjectByType<StoryScreen>() != null) yield return PassStory();
            yield return WaitUntil(() => Play != null, "첫 홀");
            Runner.PixelsPerMillimeter = UnityEngine.Screen.height / PhoneHeight;
            Middle = new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height) * 0.5f;
            yield return null;
        }

        /// <summary>그 이름의 UI 를 다른 손가락으로 짧게 누른다.</summary>
        protected IEnumerator TapButton(string name)
        {
            GameObject button = GameObject.Find(name);
            Assert.IsNotNull(button, name);
            Vector2 pixel = PixelOf(button);
            yield return TouchAt(Second, TouchPhase.Began, pixel);
            yield return TouchAt(Second, TouchPhase.Ended, pixel);
        }

        /// <summary>그 UI 의 가운데 (화면의 픽셀). 캔버스를 카메라에 건 화면에서도 맞다.</summary>
        protected static Vector2 PixelOf(GameObject shown)
        {
            var rect = (RectTransform)shown.transform;
            Canvas canvas = shown.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        }

        private static bool IsGameScene(string name)
        {
            return name == SceneNames.Boot || name == SceneNames.Title || name == SceneNames.Game;
        }

        /// <summary>한 손가락의 일을 보내고 한 프레임 지낸다. offset 은 화면 가운데에서 mm 다.</summary>
        protected IEnumerator Touch(int id, TouchPhase phase, Vector2 offset)
        {
            yield return TouchAt(id, phase, Middle + offset * Runner.PixelsPerMillimeter);
        }

        protected IEnumerator TouchAt(int id, TouchPhase phase, Vector2 pixel)
        {
            InputSystem.QueueStateEvent(Screen, new TouchState { touchId = id, phase = phase, position = pixel });
            yield return null;
        }

        /// <summary>손가락 하나로 당겼다 놓는다 (mm).</summary>
        protected IEnumerator Pull(Vector2 pull)
        {
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            yield return Touch(First, TouchPhase.Ended, pull);
        }

        /// <summary>그 방향(도)과 세기(u)로 치려면 손가락을 당길 곳 (mm). 세기의 식을 거꾸로 푼다.</summary>
        protected Vector2 PullFor(double degrees, double range)
        {
            const float Cancel = 3f;
            const float Full = 24f;
            double least = 0.0;
            double most = 1.0;
            for (int i = 0; i < 40; i++)
            {
                double middle = (least + most) * 0.5;
                if (ShotInput.FromPull(1.0, 0.0, middle, Play.Field.Tuning).Range < range) least = middle;
                else most = middle;
            }

            return -Toward(degrees) * Mathf.Lerp(Cancel, Full, (float)most);
        }

        protected static Vector2 Toward(double degrees)
        {
            float radians = (float)(degrees * Math.PI / 180.0);
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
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
    }
}
#endif
