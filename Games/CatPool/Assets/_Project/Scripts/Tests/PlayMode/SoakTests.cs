#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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
    /// <summary>
    /// 진짜 Game 씬 하나에서 봇이 판을 잇달아 친다 (M1 §4): 밤의 판, 진심, 둘이서, 사이사이 한 수. 예외와 오류 로그가 없고, 60샷 한도에 닿지 않고, 메모리와 오브젝트가 늘지 않는다.
    /// 평소에는 열네 판, CATPOOL_SOAK=1 이면 데우는 한 바퀴 뒤에 이백 판이다. 한 프레임이 1/30 초씩 가고 프레임은 쉬지 않고 돈다.
    /// </summary>
    public sealed class SoakTests : MatchTestBase
    {
        private const string Variable = "CATPOOL_SOAK";
        private const float Frame = 1f / 30f;
        private const float MostGrowth = 5f;
        private const float Megabyte = 1024f * 1024f;

        // 유니티의 GC 는 아무도 쥐지 않은 것도 한둘은 늦게 거둔다
        private const int MostOldMatches = 2;

        private readonly List<string> _errors = new List<string>();
        private readonly List<WeakReference> _opened = new List<WeakReference>();
        private int _shots;
        private int _mostShots;
        private int _duos;
        private int _hards;
        private int _problems;
        private int _pauses;
        private int _fromTheMiddle;
        private float _gizmos;

        [SetUp]
        public void Listen()
        {
            _errors.Clear();
            _opened.Clear();
            _shots = _mostShots = _duos = _hards = _problems = _pauses = _fromTheMiddle = 0;
            Application.logMessageReceivedThreaded += OnLog;
        }

        [TearDown]
        public void StopListening()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(7_200_000)]
        public IEnumerator Matches_OneAfterAnother_NoErrorsNoGrowthNoShotLimit()
        {
            bool isLong = Environment.GetEnvironmentVariable(Variable) == "1";
            int matches = isLong ? 200 : 8;

            // 처음 여는 당구대의 그림과 곡이 늘어난 메모리로 잡히지 않게 먼저 돈다
            int warmUp = isLong ? 40 : 6;
            PassTheFirstRun();
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            yield return OpenGame();
            Time.captureDeltaTime = Frame;
            double began = Time.realtimeSinceStartupAsDouble;
            Census start = default;
            for (int i = 0; i < warmUp + matches; i++)
            {
                if (i == warmUp)
                {
                    yield return Settle();
                    yield return Weigh();
                    start = Census.Take(_gizmos);
                    _shots = _mostShots = _duos = _hards = _problems = _pauses = _fromTheMiddle = 0;
                    _opened.Clear();
                }

                yield return PlayMatch(i);
                if (i % 4 == 1) yield return PlayProblem(i);
                Assert.IsEmpty(_errors, i + " 번째: " + string.Join("\n", _errors));
            }

            yield return Settle();
            yield return Weigh();
            Census end = Census.Take(_gizmos);
            TestContext.WriteLine($"판 {matches} (둘이서 {_duos}, 진심 {_hards}, 그 밖은 밤), 한 수 {_problems}, 샷 {_shots}, 가장 긴 판 {_mostShots}샷, 뒤로 보내기 {_pauses}, 시계로 나갔다 잇기 {_fromTheMiddle}, 실제 {Time.realtimeSinceStartupAsDouble - began:F0}초");
            TestContext.WriteLine("처음 " + start);
            TestContext.WriteLine("끝   " + end);
            Assert.Greater(_duos, 0);
            Assert.Greater(_problems, 0);
            Assert.LessOrEqual(_opened.Count(play => play.IsAlive), 1 + MostOldMatches, "지나간 판이 남아 있다");
            Assert.Less(end.Managed - start.Managed, MostGrowth, "C# 의 메모리가 늘었다");
            Assert.Less(end.Engine - start.Engine, MostGrowth, "엔진의 메모리가 늘었다");
            Assert.AreEqual(start.Objects, end.Objects, "오브젝트가 남는다");
            Assert.AreEqual(start.Sources, end.Sources, "소리의 재생기가 남는다");
            Assert.AreEqual(start.Meshes, end.Meshes, "메시가 남는다");
            Assert.AreEqual(start.Materials, end.Materials, "머티리얼이 남는다");
            Assert.AreEqual(start.Textures, end.Textures, "텍스처가 남는다");
            Assert.LessOrEqual(end.Threads, start.Threads + MostOldMatches, "상대의 스레드가 남는다");
        }

        // 다섯 판에 하나는 둘이서, 다섯 판에 하나는 진심. 시각은 열을 돈다.
        private IEnumerator PlayMatch(int index)
        {
            int hour = NightHours.At(index * 3 % NightHours.Count);
            bool isDuo = index % 5 == 2;
            bool isHard = index % 5 == 4;
            ulong seed = 9000UL + (ulong)index;
            Assert.IsTrue(isDuo ? Night.OpenDuo(hour, seed) : Night.Open(hour, seed, isHard));
            if (isDuo) _duos++;
            if (isHard) _hards++;
            yield return null;
            Remember();
            Services.Get<PoolSettings>().SetAlwaysFast(index % 2 == 1);
            int half = 3 + index % 4;
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= half && Play.Stage == (index % 3 == 0 ? PlayStage.Roll : PlayStage.Aim));
            if (Play.Stage != PlayStage.Over && index % 3 == 0) yield return SendBack();
            else if (Play.Stage != PlayStage.Over && index % 3 == 1) yield return LeaveAndComeBack(isDuo);
            yield return PlayOn(new List<ulong>(), () => false);
            _shots += Play.Match.ShotCount;
            _mostShots = Mathf.Max(_mostShots, Play.Match.ShotCount);
            Assert.Less(Play.Match.ShotCount, Play.Setup.Tuning.ShotLimit, hour + "시, 씨앗 " + seed + ": 한도에 닿았다");
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            for (int i = 0; i < 20; i++) yield return null;
            yield return Press("ClockButton");
        }

        private IEnumerator SendBack()
        {
            _pauses++;
            ulong before = Play.Match.Fingerprint();
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver);
            yield return null;
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(before, Play.Match.Fingerprint());
        }

        private IEnumerator LeaveAndComeBack(bool isDuo)
        {
            _fromTheMiddle++;
            ulong before = Play.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("ResumeButton");
            Assert.AreEqual(isDuo, Play.IsDuo);
            Assert.AreEqual(before, Play.Match.Fingerprint());
            Remember();
        }

        private IEnumerator PlayProblem(int index)
        {
            _problems++;
            if (GameObject.Find("SoloText") != null) yield return Press("DuoButton");
            yield return Press("ShelfButton");
            if (index % 8 == 1) yield return Press("TodayButton");
            else yield return Press("Problem" + (1 + index % OneShot.BookCount));
            Remember();
            OneShot problem = Play.Problem;
            yield return WaitUntil(() => Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Aim, "문제");
            if (Play.Stage == PlayStage.Seat) Play.Sit(problem.AnswerSeat);
            yield return WaitForStage(PlayStage.Aim);

            // 한 번 틀리고 푼다
            Play.Aim(-problem.AnswerX, -problem.AnswerY);
            Table.Shoot(0.12);
            yield return WaitForStage(PlayStage.Over);
            if (!Play.IsSolved)
            {
                yield return WaitForStage(PlayStage.Aim);
                Play.Aim(problem.AnswerX, problem.AnswerY);
                Table.Shoot(problem.AnswerPower);
                yield return WaitForStage(PlayStage.Over);
            }

            Assert.IsTrue(Play.IsSolved, problem.Number + "번");
            yield return WaitUntil(() => GameObject.Find("ShelfBox") != null || GameObject.Find("SolvedBar") != null, "푼 뒤");
            if (GameObject.Find("SolvedBar") != null) yield return Press("ListButton");
            yield return Press("ShelfBackButton");
        }

        private void Remember() => _opened.Add(new WeakReference(Play));

        // 시계에서 잰다: 판이 닫혀 있다
        private IEnumerator Settle()
        {
            if (GameObject.Find("SoloText") != null) yield return Press("DuoButton");
            for (int i = 0; i < 120; i++) yield return null;
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            yield return null;
        }

        private IEnumerator Weigh()
        {
            var memory = new NativeMemory();
            memory.Take();
            yield return WaitUntil(() => memory.IsDone, "메모리");
            memory.Read();
            _gizmos = memory.Gizmos;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            lock (_errors) _errors.Add(message + "\n" + stack);
        }

        private readonly struct Census
        {
            private Census(float engine, float gizmos, float managed)
            {
                Engine = engine - gizmos;
                Gizmos = gizmos;
                Managed = managed;
                Objects = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
                Sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).Length;
                Meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
                Materials = Resources.FindObjectsOfTypeAll<Material>().Length;
                Textures = Resources.FindObjectsOfTypeAll<Texture>().Length;
                Threads = System.Diagnostics.Process.GetCurrentProcess().Threads.Count;
            }

            // 에디터만의 기즈모 버퍼를 뺀 것
            public float Engine { get; }
            public float Gizmos { get; }
            public float Managed { get; }
            public int Objects { get; }
            public int Sources { get; }
            public int Meshes { get; }
            public int Materials { get; }
            public int Textures { get; }
            public int Threads { get; }

            public static Census Take(float gizmos) => new Census(Profiler.GetTotalAllocatedMemoryLong() / Megabyte, gizmos, GC.GetTotalMemory(true) / Megabyte);

            public override string ToString()
            {
                return $"엔진 {Engine:F1} MB (따로 에디터의 기즈모 {Gizmos:F1}), C# {Managed:F1} MB, 오브젝트 {Objects}, 재생기 {Sources}, 메시 {Meshes}, 머티리얼 {Materials}, 텍스처 {Textures}, 스레드 {Threads}";
            }
        }
    }
}
#endif
