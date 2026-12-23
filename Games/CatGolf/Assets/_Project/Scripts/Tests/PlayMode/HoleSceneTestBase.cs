#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Proto;
using CatGames.CatGolf.Sim;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 임시 판의 씬을 실제로 불러와 가상 터치와 마우스로 하는 테스트의 바탕. 이 씬은 저장을 쓰지 않는다.
    /// 자리는 화면의 mm 로 준다: 화면이 어떤 크기든 폰을 쥔 손과 같은 거리다.
    /// </summary>
    public abstract class HoleSceneTestBase
    {
        protected const int First = 1;
        protected const int Second = 2;

        private const string ScenePath = "Assets/_Project/Scenes/ProtoHole.unity";

        // 390×844 pt 인 폰의 화면 높이 (mm)
        protected const float PhoneHeight = 131.5f;
        private const float TimeoutSeconds = 30f;

        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected HoleRunner Runner { get; private set; }
        protected ProtoGame Game { get; private set; }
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
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(Screen);
            InputSystem.RemoveDevice(Mouse);
            InputSystem.RemoveDevice(Keyboard);
            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
            // 씬을 열지 않고 건너뛴 테스트에서는 활성 씬이 테스트 실행기의 것이다. 지우면 실행기가 멎는다.
            if (Runner == null) yield break;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(root);
            yield return null;
        }

        /// <summary>씬을 불러오고 그 번호의 홀을 연다.</summary>
        protected IEnumerator LoadHole(int number)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Runner = Object.FindAnyObjectByType<HoleRunner>();
            Game = Object.FindAnyObjectByType<ProtoGame>();
            Assert.IsNotNull(Runner, "씬에 HoleRunner 가 없다. CatGames > Setup > Rebuild Proto Hole Scene 을 돌린다");
            yield return WaitUntil(() => Play != null, "첫 홀");
            Runner.PixelsPerMillimeter = UnityEngine.Screen.height / PhoneHeight;
            Middle = new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height) * 0.5f;
            yield return OpenHole(number);
        }

        protected IEnumerator OpenHole(int number)
        {
            for (int i = 0; i < Game.HoleCount; i++)
            {
                Game.Open(i);
                if (Game.HoleNumber == number) break;
            }

            Assert.AreEqual(number, Game.HoleNumber);
            yield return null;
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
