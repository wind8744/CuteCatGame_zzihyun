#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 움직이는 것을 같은 간격의 그림으로 남긴다: 덮치기에서 결과 띠까지, 장치마다의 일, 이야기, 엔딩, 새 공. 파일 이름의 끝은 1/60초로 센 때다 (이야기와 새 공은 실제 시간이라 조금씩 늦다).
    /// 환경 변수 CATGOLF_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class SequenceCaptureTests : HoleSceneTestBase
    {
        private const string DirVariable = "CATGOLF_CAPTURE_DIR";
        private const int FramesPerSecond = 60;
        private const int CourseEnd = 9;

        private PhoneScreen _phone;
        private string _folder;
        private string _prefix;

        /// <summary>느려진 동안부터 홀인, 고양이의 기쁨, 결과 띠와 도장까지.</summary>
        [UnityTest]
        public IEnumerator Capture_FromThePounceToTheBand([Values(false, true)] bool isCalm)
        {
            const int Every = 4;
            const int Pictures = 60;
            const int Hole = 2;
            const float Length = 12f;
            Open("hole_" + (isCalm ? "calm_" : string.Empty));
            Services.Get<DeviceSettings>().SetReduceShake(isCalm);
            yield return OpenHole(Hole);
            var bot = new HoleBot();
            (double degrees, double range) = HoleBot.RouteOf(Hole);
            Play.Press(Vector2.zero, 0.0);
            Play.Move(PullFor(degrees, range), 0.0);
            Play.Release(PullFor(degrees, range), 1.0);
            while (!Play.Session.Stroke.CanPounce) yield return null;
            Play.Press(Vector2.zero, Time.realtimeSinceStartupAsDouble);
            for (int i = 0; i < 40; i++) yield return null;
            while (Play.Session.IsRolling && !bot.TryFind(Play)) yield return null;
            Vector2 aim = -Toward(bot.Degrees) * Length;
            Play.Move(aim, Time.realtimeSinceStartupAsDouble);
            yield return null;
            Shoot(0);
            Play.Release(aim, Time.realtimeSinceStartupAsDouble);
            for (int i = 1; i < Pictures; i++)
            {
                for (int j = 0; j < Every; j++) yield return null;
                Shoot(i * Every);
            }

            Assert.IsTrue(Play.Session.IsHoled);
        }

        /// <summary>장치마다 그 일이 나기 조금 앞부터.</summary>
        [UnityTest]
        [Timeout(900_000)]
        public IEnumerator Capture_EveryGimmick()
        {
            const int Every = 5;
            const int Pictures = 16;
            const int Before = 10;
            Open("gimmick_");
            yield return OpenHole(HoleNumbers.First);
            string[] wanted =
            {
                "BellyEntered", "BellyHit", "NabiBatted", "KkamiPushed", "BoxEntered", "CatBoxed", "Splashed", "SandDig", "SunNapped", "CatnipStepped", "Dunked", "BallCaught", "LippedOut", "Low1", "Wall4",
            };
            foreach (string moment in wanted)
            {
                List<HoleScript> found = HoleScript.Find(Enumerable.Range(1, 35), ReadHole, Play.Field.Tuning, Load<FeelSettingsAsset>(), new HashSet<string> { moment });
                Assert.IsNotEmpty(found, moment);
                HoleScript script = found[0];
                Game.Open(script.Number);
                _phone.Attach();
                yield return null;
                script.Tap(Play);
                for (int frame = 1; frame < script.FoundAt - Before; frame++)
                {
                    yield return null;
                    script.Step(Play);
                }

                for (int i = 0; i < Pictures * Every; i++)
                {
                    yield return null;
                    script.Step(Play);
                    if (i % Every == 0) Shoot(i, moment + "_h" + script.Number + "_");
                }
            }
        }

        [UnityTest]
        public IEnumerator Capture_StoriesAndTheEnding()
        {
            const float Every = 0.7f;
            const int Pictures = 8;
            Open("story_");
            yield return OpenHole(HoleNumbers.First);
            Services.Get<CourseProgress>().SeeEnding();

            // 그림과 엔딩은 실제 시간으로 흐른다
            Time.captureFramerate = 0;
            var story = Object.FindAnyObjectByType<StoryScreen>(FindObjectsInactive.Include);
            foreach (StoryPage page in Enum.GetValues(typeof(StoryPage)))
            {
                story.Show(page);
                for (int i = 0; i < Pictures; i++)
                {
                    yield return new WaitForSecondsRealtime(Every);
                    Shoot(Mathf.RoundToInt((i + 1) * Every * FramesPerSecond), (int)page + "_");
                }
            }

            _prefix = "ending_";
            var ending = Object.FindAnyObjectByType<EndingScreen>(FindObjectsInactive.Include);
            story.gameObject.SetActive(false);
            Assert.IsTrue(Services.Get<GameFlow>().TryReplayEnding());
            ending.Show(true);
            const float Half = 0.5f;
            float time = 0f;
            bool hasTapped = false;
            while (!ending.IsOnPages || !ending.IsWaiting)
            {
                yield return new WaitForSecondsRealtime(Half);
                time += Half;
                Shoot(Mathf.RoundToInt(time * FramesPerSecond));
                if (!ending.IsWaiting || hasTapped) continue;
                hasTapped = true;
                yield return TouchAt(Second, UnityEngine.InputSystem.TouchPhase.Began, PixelOf(ending.gameObject));
                yield return TouchAt(Second, UnityEngine.InputSystem.TouchPhase.Ended, PixelOf(ending.gameObject));
            }
        }

        /// <summary>거실의 마지막 홀을 넣어 공과 부칙과 오늘의 홀을 한꺼번에 얻는다. 그리고 엔딩 뒤 타이틀의 골프공을 여섯 화면에서 본다.</summary>
        [UnityTest]
        public IEnumerator Capture_NewBall()
        {
            const float Every = 0.1f;
            const int Pictures = 55;
            Open("ball_");
            var course = Services.Get<CourseProgress>();
            for (int number = HoleNumbers.First; number < CourseEnd; number++) course.SetMark(number, new HoleMark(2, false, true, false));
            yield return OpenHole(CourseEnd);
            Services.Get<Rulebook>().Add(RuleExtra.FirstSplash);
            Time.captureFramerate = 0;
            Assert.IsTrue(HoleReplay.Run(Play.Session, HoleBot.Solve(Play)));
            for (int i = 1; i <= Pictures; i++)
            {
                yield return new WaitForSecondsRealtime(Every);
                Shoot(Mathf.RoundToInt(i * Every * FramesPerSecond));
            }

            _prefix = "golfball_";
            foreach (Vector2Int size in PhoneScreen.Sizes)
            {
                course.SeeEnding();
                yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
                _phone.Release();
                _phone = PhoneScreen.Of(size.x, size.y);
                _phone.Attach();
                yield return null;
                _phone.Fit();
                var tag = Object.FindAnyObjectByType<NewsTag>();
                tag.Show(new HoleNews { Balls = new[] { BallKind.Golf }, Extras = new[] { RuleExtra.FirstSplash } }, 0, 0f);
                yield return new WaitForSecondsRealtime(1.6f);
                Shoot(100, size.x + "x" + size.y + "_");
            }
        }

        [TearDown]
        public void PutBack()
        {
            Time.captureFramerate = 0;
            _phone?.Release();
            _phone = null;
        }

        private void Open(string prefix)
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
            _prefix = prefix;
        }

        private IEnumerator OpenHole(int number)
        {
            yield return LoadHole(number);
            _phone = PhoneScreen.Of(585, 1266);
            _phone.Attach();
            yield return null;
            _phone.Fit();
            Time.captureFramerate = FramesPerSecond;
            for (int i = 0; i < FramesPerSecond; i++) yield return null;
        }

        private HoleData ReadHole(int number)
        {
            Game.Open(number);
            return Play.Field.Hole;
        }

        // 지금 화면에 놓인 것은 앞 프레임의 LateUpdate 가 놓은 그대로다. 배치 모드에는 프레임의 끝(WaitForEndOfFrame)이 오지 않는다.
        private void Shoot(int frame, string part = "")
        {
            _phone.SavePng(Path.Combine(_folder, _prefix + part + frame.ToString("000") + ".png"));
        }

        private static T Load<T>() where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:" + typeof(T).Name)[0]));
        }
    }
}
#endif
