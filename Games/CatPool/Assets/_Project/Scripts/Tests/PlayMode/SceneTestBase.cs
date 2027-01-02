#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 실제 Boot·Title·Game 씬을 불러와 가상 터치로 하는 테스트의 바탕. 씬을 열기 전에 게임의 등록 경로를 임시 폴더로 먼저 돌려 실제 저장 폴더에 닿지 않는다.
    /// </summary>
    public abstract class SceneTestBase
    {
        private const int Finger = 1;
        private const float TimeoutSeconds = 30f;

        private string _dataRoot;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;
        private Touchscreen _touch;

        [SetUp]
        public void SetUpGame()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touch = InputSystem.AddDevice<Touchscreen>("PoolTestTouch");
            Time.timeScale = 1f;

            // 시험이 스피커로 소리를 내지 않는다. 섞은 소리를 재는 시험만 스스로 켠다 (그때는 장치로 나가지 않는다).
            AudioListener.volume = 0f;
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
            InputSystem.RemoveDevice(_touch);
            AudioListener.volume = 1f;
            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;

            // 씬을 열지 않고 건너뛴 테스트에서는 활성 씬이 테스트 실행기의 것이다. 지우면 실행기가 멎는다.
            if (IsGameScene(SceneManager.GetActiveScene().name))
            {
                foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
                yield return null;
            }

            // 재생기는 씬을 넘어 산다. 두면 다음 테스트의 소리와 겹쳐 난다.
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
        protected void ColdStart(SystemLanguage deviceLanguage, Func<long> utcNow = null)
        {
            Services.Clear();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(deviceLanguage));
            GameServices.EnsureRegistered(_dataRoot, utcNow);
            LocalizationSettings.Instance.ResetState();
        }

        /// <summary>처음 까는 앱의 상태로 만든다: 폴더까지 비우고 새로 켠다. 한 시험에서 판을 여럿 볼 때 앞 판의 저장이 다음 판의 차례를 바꾸지 않게 한다.</summary>
        protected void FreshStart(SystemLanguage deviceLanguage, Func<long> utcNow = null)
        {
            if (Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);
            ColdStart(deviceLanguage, utcNow);
        }

        /// <summary>처음 켠 앱이 아니게 한다: 들어오는 장면과 첫 수업을 이미 지났다.</summary>
        protected static void PassTheFirstRun()
        {
            Services.Get<FirstTips>().Tell(FirstTip.CameIn);
            Services.Get<OneShotBook>().Solve(1);
        }

        /// <summary>이 시험의 게임 저장 파일.</summary>
        protected string SaveFile => Path.Combine(_dataRoot, GameServices.SaveFolderName, SaveSystem.FileName);

        /// <summary>씬 하나를 바로 연다.</summary>
        protected static IEnumerator OpenScene(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
        }

        /// <summary>게임이 스스로 그 씬으로 넘어가기를 기다린다.</summary>
        protected static IEnumerator WaitForScene(string scene)
        {
            var flow = Services.Get<ISceneFlow>();
            yield return WaitUntil(() => flow.CurrentScene == scene && !flow.IsLoading, scene + " 씬");
            yield return null;
            yield return null;
        }

        /// <summary>그 이름의 UI 를 손가락으로 짧게 누른다.</summary>
        protected IEnumerator TapButton(string name)
        {
            GameObject button = GameObject.Find(name);
            Assert.IsNotNull(button, name);
            Vector2 pixel = PixelOf(button);
            yield return TouchAt(Finger, TouchPhase.Began, pixel);
            yield return TouchAt(Finger, TouchPhase.Ended, pixel);
        }

        /// <summary>막 바뀐 화면이 누름을 다시 들을 때까지 (TapGuard).</summary>
        protected static IEnumerator WaitToListen()
        {
            yield return WaitUntil(() => Object.FindObjectsByType<TapGuard>().All(guard => !guard.IsHolding), "누름을 다시 듣는다");
        }

        /// <summary>그 단추를 그만큼의 틈으로 두 번 두드린다. 두 번째 톡은 첫 톡이 바꾼 화면에 떨어진다.</summary>
        /// <param name="across">단추의 왼쪽 끝에서 얼마인 데를 두드리나. 가운데는 둘로 나뉜 답의 틈일 때가 있다.</param>
        protected IEnumerator TapTwice(string name, float gap, float across = 0.25f)
        {
            yield return WaitToListen();
            GameObject button = GameObject.Find(name);
            Assert.IsNotNull(button, name);
            Vector2 pixel = PixelOf(button, across);
            for (int i = 0; i < 2; i++)
            {
                yield return TouchAt(Finger, TouchPhase.Began, pixel);
                yield return TouchAt(Finger, TouchPhase.Ended, pixel);

                // 막 켜진 단추는 한 번 그려진 뒤에야 눌린다
                double since = Time.realtimeSinceStartupAsDouble;
                for (int frame = 0; frame < 3 || Time.realtimeSinceStartupAsDouble - since < gap; frame++) yield return null;
            }
        }

        protected IEnumerator TouchAt(int id, TouchPhase phase, Vector2 pixel)
        {
            QueueTouch(id, phase, pixel);
            yield return null;
        }

        /// <summary>다음 프레임에 올 손가락 하나를 더한다: 한 프레임에 두 손가락을 떼는 시험이 쓴다.</summary>
        protected void QueueTouch(int id, TouchPhase phase, Vector2 pixel) => InputSystem.QueueStateEvent(_touch, new TouchState { touchId = id, phase = phase, position = pixel });

        /// <summary>그 UI 의 가운데 (화면의 픽셀). 캔버스를 카메라에 건 화면에서도 맞다.</summary>
        protected static Vector2 PixelOf(GameObject shown, float across = 0.5f)
        {
            var rect = (RectTransform)shown.transform;
            Canvas canvas = shown.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Rect.NormalizedToPoint(rect.rect, new Vector2(across, 0.5f))));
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

        private static bool IsGameScene(string name)
        {
            return name == SceneNames.Boot || name == SceneNames.Title || name == SceneNames.Game || name == SceneNames.Carom;
        }
    }
}
#endif
