#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>성능 예산 (허브 §17) 을 진짜 Game 씬에서 잰다. 에디터의 숫자라 기기의 fps 는 말하지 않는다. 할당은 MatchTouchTests 와 DuoTests 가 본다. 그리는 횟수에서 묶인 것은 한 번으로 센다.</summary>
    public sealed class PerformanceTests : MatchTestBase
    {
        private const int MostSetPasses = 40;
        private const int MostDraws = 80;
        private const double MostPreviewMs = 1.0;
        private const double MostOpenMs = 500.0;
        private const float Megabyte = 1024f * 1024f;

        private ProfilerRecorder _setPasses;
        private ProfilerRecorder _plain;
        private ProfilerRecorder _batched;
        private long _mostSetPasses;
        private long _mostDraws;
        private string _where;

        [TearDown]
        public void StopCounting()
        {
            _setPasses.Dispose();
            _plain.Dispose();
            _batched.Dispose();
        }

        /// <summary>판 하나를 끝까지 치고 결과까지 보는 동안 가장 많이 그린 프레임. 자리를 누르고 있는 때와 당기는 때도 든다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Drawing_ThroughAWholeMatch_StaysInTheBudget([Values(9, 12, 2, 3, 5, 6)] int hour, [Values] bool isDuo)
        {
            if (isDuo) yield return OpenDuo(hour, 5);
            else yield return OpenMatch(hour, 5);
            Count();
            PoolBot mind = MindOf(Play);
            for (int i = 0; i < 6 && Play.Stage != PlayStage.Over; i++)
            {
                yield return Watch(WaitForMe(), "기다림");
                if (Play.Stage == PlayStage.Seat)
                {
                    yield return Watch(Touch(UnityEngine.InputSystem.TouchPhase.Began, SeatPixel(mind.ChooseSeat(Play.Match))), "자리");
                    for (int frame = 0; frame < 10; frame++) yield return Watch(null, "누른 자리");
                    yield return Watch(Touch(UnityEngine.InputSystem.TouchPhase.Ended, SeatPixel(mind.ChooseSeat(Play.Match))), "자리");
                }
                else if (Play.Stage != PlayStage.Over)
                {
                    yield return Watch(Decide(mind), Play.Stage.ToString());
                }
            }

            while (Play.Stage != PlayStage.Over)
            {
                if (Play.Stage == PlayStage.Pass) Play.TakeOver();
                else if (Play.Stage == PlayStage.Seat) Play.Sit(mind.ChooseSeat(Play.Match));
                else if (Play.Stage == PlayStage.Aim) Strike(mind);
                yield return Watch(null, Play.Stage.ToString());
            }

            for (int frame = 0; frame < 120; frame++) yield return Watch(null, "결과");
            Judge(hour + "시" + (isDuo ? " 둘이서" : string.Empty));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Drawing_OnTheOtherScreens_StaysInTheBudget()
        {
            yield return OpenGame();
            Count();
            while (Play == null) yield return Watch(null, "첫 장면");
            Judge("첫 장면");
            FreshStart(SystemLanguage.English);
            PassTheFirstRun();
            WinUntil(NightHours.None);
            for (int number = 1; number <= OneShot.BookCount; number++) Services.Get<OneShotBook>().Solve(number);
            yield return OpenGame();
            Count();
            for (int frame = 0; frame < 30; frame++) yield return Watch(null, "시계");
            Judge("시계");
            yield return Press("DuoButton");
            Count();
            for (int frame = 0; frame < 30; frame++) yield return Watch(null, "둘이서 시계");
            Judge("둘이서의 시계");
            yield return Press("DuoButton");
            yield return Press("ShelfButton");
            Count();
            for (int frame = 0; frame < 30; frame++) yield return Watch(null, "목록");
            Judge("한 수의 목록");
            yield return Press("ShelfBackButton");
            yield return Press("Hour7");
            Count();
            while (GameObject.Find("CreditsDoneButton") == null) yield return Watch(null, "엔딩 " + Table.SceneTime.ToString("F0"));
            Judge("엔딩");
            yield return OpenScene(SceneNames.Title);
            yield return Attach();
            Count();
            for (int frame = 0; frame < 60; frame++) yield return Watch(null, "타이틀");
            Judge("타이틀");
        }

        /// <summary>손가락이 선을 돌릴 때마다 드는 시간: 미리보기 하나를 새로 셈한다.</summary>
        [UnityTest]
        public IEnumerator Preview_TurnedAllAround_TakesUnderAMillisecond([Values(9, 3, 6)] int hour)
        {
            yield return OpenDuo(hour, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount > 0 && Play.Stage == PlayStage.Aim);
            const int Turns = 3600;
            var times = new double[Turns];
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < Turns; i++)
                {
                    double angle = i * 2.0 * Math.PI / Turns;
                    long start = Stopwatch.GetTimestamp();
                    Play.Aim(Math.Cos(angle), Math.Sin(angle));
                    times[i] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                }
            }

            Array.Sort(times);
            string report = $"{hour}시 미리보기: 가운데 {times[Turns / 2] * 1000:F1} µs, 99 % {times[Turns * 99 / 100] * 1000:F1} µs, 가장 긴 것 {times[Turns - 1] * 1000:F1} µs";
            TestContext.WriteLine(report);
            Assert.Less(times[Turns * 99 / 100], MostPreviewMs, report);
        }

        /// <summary>시계에서 판이 놓이기까지. 처음 여는 판과 그 뒤를 갈라 적는다. 다음 프레임이 그려지는 것까지 든다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Open_EveryTable_IsQuick()
        {
            PassTheFirstRun();
            yield return OpenGame();
            var report = new List<string>();
            double most = 0.0;
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < NightHours.Count * 2; i++)
                {
                    int hour = NightHours.At(i / 2);
                    long start = Stopwatch.GetTimestamp();
                    Assert.IsTrue(i % 2 == 0 ? Night.Open(hour, 3) : Night.OpenDuo(hour, 3));
                    yield return null;
                    double took = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                    most = Math.Max(most, took);
                    report.Add($"{hour}시{(i % 2 == 0 ? string.Empty : " 둘이서")} {took:F0}");
                }
            }

            TestContext.WriteLine("판 열기 (ms): " + string.Join(", ", report) + ". 가장 긴 것 " + most.ToString("F0"));
            Assert.Less(most, MostOpenMs);
        }

        /// <summary>판이 놓인 Game 씬이 쥔 우리 그림의 크기. 지금 빌드 대상의 형식이다.</summary>
        [UnityTest]
        public IEnumerator Textures_InAMatch_AreCounted()
        {
            const int LongestSide = 2048;
            PassTheFirstRun();
            yield return OpenMatch(2, 3);
            yield return WaitForStage(PlayStage.Aim);
            yield return Resources.UnloadUnusedAssets();
            Texture2D[] ours = Resources.FindObjectsOfTypeAll<Texture2D>().Where(IsOurs).OrderByDescending(Profiler.GetRuntimeMemorySizeLong).ToArray();
            foreach (Texture2D texture in ours.Take(24)) TestContext.WriteLine($"{texture.name} {texture.width}x{texture.height} {texture.format} {Profiler.GetRuntimeMemorySizeLong(texture) / Megabyte:F2} MB");
            TestContext.WriteLine($"모두 {ours.Length}장, {ours.Sum(texture => Profiler.GetRuntimeMemorySizeLong(texture)) / Megabyte:F1} MB (대상 {EditorUserBuildSettings.activeBuildTarget})");
            Assert.Greater(ours.Length, 0);
            foreach (Texture2D texture in ours) Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), LongestSide, texture.name);
        }

        // 앱에는 아틀라스만 들어간다. 에디터는 그 바탕이 된 낱장도 쥐고 있어 그것은 뺀다.
        private static bool IsOurs(Texture2D texture)
        {
            if (texture.name.StartsWith("sactx-", StringComparison.Ordinal)) return true;
            string path = AssetDatabase.GetAssetPath(texture);
            return path.StartsWith("Assets/", StringComparison.Ordinal) && !(AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType == TextureImporterType.Sprite);
        }

        private IEnumerator Attach()
        {
            Phone.Attach();
            yield return null;
            Phone.Fit();
            yield return null;
        }

        private void Strike(PoolBot mind)
        {
            Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
            Play.Aim(shot.DirectionX, shot.DirectionY);
            Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
        }

        private void Count()
        {
            StopCounting();
            _setPasses = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _plain = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Standard Draw Calls Count");
            _batched = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SRP Batcher Draw Calls Count");
            _mostSetPasses = 0;
            _mostDraws = 0;
            _where = string.Empty;
        }

        // 안의 걸음마다 한 프레임을 흘리고 앞 프레임의 수를 읽는다
        private IEnumerator Watch(IEnumerator steps, string where)
        {
            var open = new Stack<IEnumerator>();
            if (steps != null) open.Push(steps);
            do
            {
                if (open.Count > 0)
                {
                    if (!open.Peek().MoveNext())
                    {
                        open.Pop();
                        continue;
                    }

                    if (open.Peek().Current is IEnumerator inner)
                    {
                        open.Push(inner);
                        continue;
                    }
                }

                yield return null;
                long draws = _plain.LastValue + _batched.LastValue;
                if (draws > _mostDraws) _where = where;
                _mostDraws = Math.Max(_mostDraws, draws);
                _mostSetPasses = Math.Max(_mostSetPasses, _setPasses.LastValue);
            }
            while (open.Count > 0);
        }

        private void Judge(string what)
        {
            string report = what + ": SetPass " + _mostSetPasses + ", 그리기 " + _mostDraws + " (" + _where + ")";
            TestContext.WriteLine(report);
            Assert.Greater(_mostDraws, 0, "전제: 그리는 횟수를 읽을 수 있다");
            Assert.LessOrEqual(_mostSetPasses, MostSetPasses, report);
            Assert.LessOrEqual(_mostDraws, MostDraws, report);
        }
    }
}
#endif
