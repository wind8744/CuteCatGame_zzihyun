using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 임시 판의 씬을 실제로 불러와 보는 테스트의 바탕: 가상 키보드, 배속, 뒷정리.
    /// 이 씬은 저장을 쓰지 않는다 (S1 에는 저장이 없다).
    /// </summary>
    public abstract class ProtoSceneTestBase
    {
        protected const string SceneName = "ProtoMatch";

        private const string KeyboardName = "MakjaTestKeyboard";
        private const float TimeoutSeconds = 60f;

        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected MatchRunner Match { get; private set; }
        protected MatchDirector Director => Match.Director;

        /// <summary>그림을 남기는 시험인가 (CaptureClock).</summary>
        protected virtual bool TakesPictures => false;

        [SetUp]
        public void SetUpInput()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            Time.timeScale = 1f;
            if (TakesPictures) CaptureClock.Begin();
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (TakesPictures) CaptureClock.End();
            if (_keyboard != null)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;

            // 이 씬의 오브젝트가 다음 테스트로 넘어가지 않게 지운다
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Object.Destroy(root);
            }

            yield return null;
        }

        /// <summary>씬을 불러오고 경기가 차려질 때까지 기다린다.</summary>
        protected IEnumerator LoadProto()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            Match = Object.FindAnyObjectByType<MatchRunner>();
            Assert.IsNotNull(Match, "씬에 MatchRunner 가 없다. CatGames > Makja > Rebuild Proto World 를 돌린다");
            yield return null;
            Assert.IsNotNull(Match.Director, "경기가 차려지지 않았다");
        }

        /// <summary>그 키들을 누른 상태로 둔다. 아무것도 주지 않으면 다 뗀다.</summary>
        protected void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
        }

        /// <summary>조건이 될 때까지 기다린다 (실제 시간으로 잰다: 배치 모드의 프레임 수는 믿지 않는다).</summary>
        protected static IEnumerator WaitUntil(System.Func<bool> condition, string what)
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
