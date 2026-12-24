#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>CATGOLF_CAPTURE_DIR 를 주면 모든 화면을 그림으로 남긴다. 사람이 눈으로 보는 것이라 값을 단언하지 않는다.</summary>
    public sealed class ScreenCaptureTests : ScreenTourBase
    {
        private string _folder;
        private string _prefix;

        [UnityTest]
        public IEnumerator Capture_EveryScreen([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Open(language + "_");
            var size = new Vector2Int(1170, 2532);
            yield return TourTitle(language, size, Save);
            yield return TourGame(language, size, Save);
        }

        [UnityTest]
        public IEnumerator Capture_EveryScreen_OnEveryAspect([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            Open("aspect_" + size.x + "x" + size.y + "_");
            yield return TourTitle(SystemLanguage.English, size, Save);
            yield return TourGame(SystemLanguage.English, size, Save);
        }

        /// <summary>엔딩을 시간 순서로. 기다리는 곳에서 한 번씩 톡 친다.</summary>
        [UnityTest]
        public IEnumerator Capture_Ending_InOrder()
        {
            const float Step = 0.55f;
            Open("ending_");
            ColdStart(SystemLanguage.Korean);
            PassHoles(HoleNumbers.Last);
            Services.Get<GameFlow>().Continue();
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return null;
            yield return UsePhone(new Vector2Int(1170, 2532));
            var ending = FindScreen<EndingScreen>();
            bool isDone = false;
            ending.Finished += () => isDone = true;
            float since = 0f;
            for (int i = 0; i < 70 && !isDone; i++)
            {
                yield return Save(i.ToString("00"));
                float until = Time.time + Step;
                while (Time.time < until && !isDone)
                {
                    since = ending.IsWaiting ? since + Time.deltaTime : 0f;
                    if (since > (ending.IsOnPages ? 0.6f : 4.6f)) yield return TapEnding(ending);
                    yield return null;
                }
            }
        }

        /// <summary>결과 띠가 올라와 도장이 하나씩 찍히고 새로 얻은 것을 말하는 차례.</summary>
        [UnityTest]
        public IEnumerator Capture_Result_InOrder()
        {
            Open("result_");
            ColdStart(SystemLanguage.Korean);
            PassHoles(8);
            yield return LoadHole(9);
            yield return UsePhone(new Vector2Int(1170, 2532));
            HoleReplay.Run(Play.Session, HoleBot.Solve(Play));
            var band = FindScreen<ResultBand>();
            yield return WaitUntil(() => band.IsShown, "결과 띠");
            for (int i = 0; i < 26; i++)
            {
                yield return Save(i.ToString("00"));
                yield return new WaitForSeconds(0.1f);
            }

            for (int i = 26; i < 32; i++)
            {
                yield return new WaitForSeconds(0.8f);
                yield return Save(i.ToString("00"));
            }
        }

        private static void PassHoles(int last)
        {
            var course = Services.Get<CourseProgress>();
            for (int number = HoleNumbers.First; number <= last; number++) course.SetMark(number, new HoleMark(2, false, true, false));
            course.SetLastHole(last);
        }

        private void Open(string prefix)
        {
            _folder = Environment.GetEnvironmentVariable("CATGOLF_CAPTURE_DIR");
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore("CATGOLF_CAPTURE_DIR 이 없다");
            Directory.CreateDirectory(_folder);
            _prefix = prefix;
        }

        private IEnumerator Save(string name)
        {
            Phone.SavePng(Path.Combine(_folder, _prefix + name + ".png"));
            yield return null;
        }
    }
}
#endif
