using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.UI;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 씬에서 손가락 셋과 키와 앱 떠나기를 무작위로 섞는다 (M1 §4). 오류 로그가 없고, 손을 떼면 쥔 것이 남지 않고, 어디서든 단추만으로 타이틀의 메뉴로 돌아온다.
    /// 평소에는 짧게 돈다. 길게: CATMAKJA_MONKEY_SECONDS=600, 씨앗: CATMAKJA_MONKEY_SEED=숫자. 실패하면 씨앗과 마지막 손짓이 메시지에 남는다.
    /// </summary>
    public sealed class RandomTouchTests : GameSceneTestBase
    {
        private const string KeyboardName = "MakjaTestKeyboard";
        private const int Fingers = 3;
        private const int FramesPerSecond = 60;
        private const int FramesBetweenChecks = 60 * 15;
        private const int DefaultSeconds = 30;
        private const float MatchSpeed = 3f;
        private const int DefaultSeed = 20261216;
        private const int MaxStepsHome = 60;
        private const int Remembered = 60;

        private static readonly Key[] Keys =
        {
            Key.Escape, Key.P, Key.R, Key.Enter, Key.Space, Key.Z, Key.X, Key.J, Key.K, Key.E, Key.W, Key.A, Key.S, Key.D,
            Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Digit1, Key.Digit3, Key.Digit5, Key.Tab,
        };

        private readonly Queue<string> _recent = new Queue<string>();
        private readonly List<string> _errors = new List<string>();
        private readonly SortedDictionary<string, int> _seen = new SortedDictionary<string, int>();
        private readonly Vector2[] _at = new Vector2[Fingers];
        private readonly int[] _ids = new int[Fingers];
        private System.Random _random;
        private Keyboard _keyboard;
        private int _nextId = 100;
        private int _presses;

        // 멈춤과 떠나기를 거의 누르지 않아 결과와 다음 판, 다시 보기까지 간다
        private bool _staysInMatches;

        [SetUp]
        public void AddKeyboard()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            Application.logMessageReceived -= OnLog;
            InputSystem.RemoveDevice(_keyboard);
        }

        [UnityTest]
        [Timeout(7200000)]
        public IEnumerator Anything_PressedAtRandom_NeverBreaksOrTraps([Values("Everything", "NewPlayer", "InMatches")] string hands)
        {
            int seconds = ReadNumber("CATMAKJA_MONKEY_SECONDS", DefaultSeconds);
            int seed = ReadNumber("CATMAKJA_MONKEY_SEED", DefaultSeed) + hands.Length;
            _staysInMatches = hands == "InMatches";
            int framesBetweenChecks = _staysInMatches ? FramesBetweenChecks * 6 : FramesBetweenChecks;
            _random = new System.Random(seed);
            if (hands != "NewPlayer") SeedEverythingOpen();
            yield return BootToTitle();
            double started = Time.realtimeSinceStartupAsDouble;

            // 화면은 실제 시간으로 가고(두 번 두드림을 막는 짧은 쉼이 시계를 본다) 경기만 빨리 간다: 결과와 다음 판까지 자주 닿게
            Time.timeScale = MatchSpeed;
            for (int frame = 1; frame <= seconds * FramesPerSecond; frame++)
            {
                DoSomething();
                yield return null;
                Assert.IsEmpty(_errors, Story(seed, frame));
                Count();
                if (frame % framesBetweenChecks != 0) continue;
                LiftAll();
                for (int i = 0; i < 4; i++) yield return null;
                AssertNothingHeld(Story(seed, frame));
                yield return GoHome(Story(seed, frame));
            }

            LiftAll();
            yield return null;
            yield return GoHome(Story(seed, seconds * FramesPerSecond));
            Assert.IsEmpty(_errors, Story(seed, 0));
            Services.Get<SaveSystem>().Save();
            Assert.AreEqual(SaveLoadProblem.None, Reload().LoadProblem, "저장이 깨졌다");
            TestContext.WriteLine($"씨앗 {seed}: {seconds}초어치, 실제 {Time.realtimeSinceStartupAsDouble - started:F0}초, 누름 {_presses}번");
            TestContext.WriteLine("들른 곳(초): " + string.Join(", ", _seen.Select(pair => pair.Key + " " + (pair.Value / (float)FramesPerSecond).ToString("F0"))));
        }

        private void DoSomething()
        {
            for (int i = 0; i < Fingers; i++)
            {
                double roll = _random.NextDouble();
                if (_ids[i] == 0)
                {
                    if (roll < 0.06) Press(i);
                }
                else if (roll < 0.10) Lift(i, TouchPhase.Ended);
                else if (roll < 0.35)
                {
                    _at[i] += new Vector2(Between(-60f, 60f), Between(-60f, 60f));
                    Touch(_ids[i], TouchPhase.Moved, _at[i]);
                }
            }

            double other = _random.NextDouble();
            if (_staysInMatches && Match != null && Match.IsPaused && other < 0.05) TapKey(Key.P);
            else if (_staysInMatches) return;
            else if (other < 0.004) TapKey(Keys[_random.Next(Keys.Length)]);
            else if (other < 0.0052) LeaveAndReturn();
        }

        private void Press(int finger)
        {
            Vector2 point = PickPoint(out string what);
            _ids[finger] = ++_nextId;
            _at[finger] = point;
            _presses++;
            Remember($"손가락 {finger} 누름 {what}");
            Touch(_ids[finger], TouchPhase.Began, point);
        }

        // 절반 남짓은 지금 보이는 단추, 나머지는 아무 데나
        private Vector2 PickPoint(out string what)
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(button => button.IsInteractable() && !IsAvoided(button)).OrderBy(button => Path(button.transform), StringComparer.Ordinal).ToArray();
            if (buttons.Length > 0 && _random.NextDouble() < 0.6)
            {
                Button button = buttons[_random.Next(buttons.Length)];
                var rect = (RectTransform)button.transform;
                what = Path(rect);
                return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            }

            var point = new Vector2(Between(0f, Screen.width), Between(0f, Screen.height));
            what = point.ToString();
            return point;
        }

        private bool IsAvoided(Button button)
        {
            return _staysInMatches && Match != null && (button.name == "PauseButton" || button.name == "TitleButton" || button.name == "RestartButton");
        }

        private void Lift(int finger, TouchPhase phase)
        {
            if (_ids[finger] == 0) return;
            Touch(_ids[finger], phase, _at[finger]);
            _ids[finger] = 0;
        }

        private void LiftAll()
        {
            for (int i = 0; i < Fingers; i++) Lift(i, TouchPhase.Ended);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        }

        private void TapKey(Key key)
        {
            Remember("키 " + key);
            InputSystem.QueueStateEvent(_keyboard, _random.Next(2) == 0 ? new KeyboardState(key) : new KeyboardState(key, Keys[_random.Next(Keys.Length)]));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        }

        // iOS 는 떠날 때 닿아 있던 손가락을 거둔다. 알림 창만 내려온 때는 닿은 채다.
        private void LeaveAndReturn()
        {
            bool isCancelled = _random.Next(2) == 0;
            Remember("앱을 떠났다 옴" + (isCancelled ? string.Empty : " (손가락은 그대로)"));
            if (isCancelled)
            {
                for (int i = 0; i < Fingers; i++) Lift(i, TouchPhase.Canceled);
            }

            LeaveApp();
            ReturnToApp();
        }

        // 사람이 할 법한 대로 보이는 단추만 눌러 메뉴까지 간다
        private IEnumerator GoHome(string story)
        {
            var walked = new List<string>();
            for (int i = 0; i < MaxStepsHome; i++)
            {
                var flow = Services.Get<ISceneFlow>();
                yield return WaitUntil(() => !flow.IsLoading, "씬 로드의 끝. " + story);
                for (int frame = 0; frame < 30; frame++) yield return null;
                if (flow.IsLoading) continue;
                if (flow.CurrentScene == SceneNames.Title && IsShown(StartButton) && !IsShown(OpeningCanvas)) yield break;
                string way = FindWayHome();
                if (way == null)
                {
                    // 넘기는 것밖에 없는 순간이다 (훑기, 카드, 결과를 기다리는 동안)
                    continue;
                }

                walked.Add(WhereAmI() + " → " + way);
                yield return Tap(way);
                Assert.IsEmpty(_errors, story);
            }

            Assert.Fail("메뉴로 돌아오지 못했다. " + WhereAmI() + "\n" + string.Join("\n", walked.Take(12)) + "\n보이는 단추: " + string.Join(", ", Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Select(button => Path(button.transform))) + "\n" + story);
        }

        private static string FindWayHome()
        {
            string[] ways =
            {
                CreditsCanvas + "/Licenses/Card/CloseButton", SettingsCloseButton, ConfirmLeaveButton, ConfirmBackButton, PauseToTitleButton,
                RewardCanvas + "/Content/Card/TakeButton", ToTitleButton, PracticeCanvas + "/Content/SkipButton", PauseButton,
                EndingCanvas + "/SkipButton", CreditsCanvas + "/SkipButton", OpeningCanvas + "/Card/CloseButton",
                FurCanvas + "/Card/ConfirmButton", BracketCanvas + "/Card/BackButton", LeagueCanvas + "/Card/BackButton",
                DailyCanvas + "/Card/BackButton", FreeCard + "/BackButton", StickersCanvas + "/Card/BackButton",
            };
            return ways.FirstOrDefault(way => IsShown(way) && IsPressable(way));
        }

        private static bool IsPressable(string path)
        {
            var button = GameObject.Find(path).GetComponent<Button>();
            if (button == null || !button.IsInteractable()) return false;
            return button.GetComponentsInParent<CanvasGroup>().All(group => group.alpha > 0f && group.blocksRaycasts);
        }

        private static void AssertNothingHeld(string story)
        {
            if (Gamepad.current != null) Assert.AreEqual(Vector2.zero, Gamepad.current.leftStick.ReadValue(), "스틱이 쥔 채로 남았다. " + story);
            foreach (TouchButton button in Object.FindObjectsByType<TouchButton>(FindObjectsInactive.Include)) Assert.IsFalse(button.IsPressed, button.name + " 이 눌린 채로 남았다. " + story);
            foreach (TouchStick stick in Object.FindObjectsByType<TouchStick>(FindObjectsInactive.Include)) Assert.IsFalse(stick.IsHeld, "스틱이 손가락을 쥐고 있다. " + story);
            Assert.IsFalse(Services.Get<SoundPlayer>().IsSuspended, "소리가 멈춘 채로 남았다. " + story);
            Assert.IsTrue(Services.Get<SoundPlayer>().IsMusicPlaying || Match != null, "타이틀에 곡이 없다. " + story);
        }

        private static SaveSystem Reload()
        {
            var saves = new SaveSystem(System.IO.Path.GetDirectoryName(Services.Get<SaveSystem>().FilePath));
            return saves;
        }

        private void Count()
        {
            string where = WhereAmI();
            _seen.TryGetValue(where, out int frames);
            _seen[where] = frames + 1;
        }

        private static string WhereAmI()
        {
            if (Match == null || Match.Director == null)
            {
                var title = Object.FindAnyObjectByType<TitleScreen>();
                return title != null ? title.Page.ToString() : "전환";
            }

            return (Match.IsPractice ? "연습 " : string.Empty) + Match.Director.Stage + (Match.IsPaused ? " (멈춤)" : string.Empty);
        }

        private void Remember(string what)
        {
            _recent.Enqueue(WhereAmI() + ": " + what);
            if (_recent.Count > Remembered) _recent.Dequeue();
        }

        private string Story(int seed, int frame)
        {
            if (_errors.Count == 0 && frame % FramesBetweenChecks != 0) return string.Empty;
            return $"씨앗 {seed}, 프레임 {frame}\n오류: {string.Join("\n", _errors.Take(3))}\n마지막 손짓:\n{string.Join("\n", _recent)}";
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning) _errors.Add(message + "\n" + stack);
        }

        private float Between(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }

        private static string Path(Transform at)
        {
            return at.parent == null ? at.name : Path(at.parent) + "/" + at.name;
        }

        private static int ReadNumber(string variable, int standard)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(variable), out int number) ? number : standard;
        }
    }
}
