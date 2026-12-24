#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 실제 Game 씬에서 봇이 홀을 잇달아 한다 (M1 §4): 예외와 오류 로그가 없고, 메모리가 늘지 않고, 떨며 끼는 공이 없고, 홀이 0.5초 안에 바뀐다.
    /// 평소에는 스물네 홀, CATGOLF_SOAK=1 이면 삼백 홀이다. 화면의 시간은 한 프레임에 1/30초씩 가고 프레임은 쉬지 않고 돌아 빨리 간다.
    /// </summary>
    public sealed class SoakTests : HoleSceneTestBase
    {
        private const float Frame = 1f / 30f;
        private const float PounceLength = 12f;
        private const float LongestOpen = 0.5f;
        private const int MostStrokes = 30;
        private const int WildTaps = 3;

        // 메모리가 늘어도 되는 폭 (MB)
        private const float MostGrowth = 5f;
        private const float Megabyte = 1024f * 1024f;

        // 지금 홀 말고 거두어지지 않아도 되는 홀과 길 표. 유니티의 GC 는 아무도 쥐지 않은 것도 한둘은 늦게 거둔다.
        // 길 표는 한 장이 2–4 MB 라 그 한둘이 늘어난 메모리로 보인다 (모든 참조를 따라가 닿지 않는 것을 확인했다).
        // 그래서 크기는 빼고 재고, 대신 장수가 쌓이지 않는지 본다.
        private const int MostOldHoles = 2;
        private const int MostOldTables = 4;

        // 떨며 끼었다: 이만큼 이어서 공의 반지름 안에서만 움직이고 그동안 여러 번 되돌아갔다
        private const int StuckTicks = SimClock.TicksPerSecond / 2 + 1;
        private const int StuckTurns = 4;
        private const float StuckRoom = 0.22f;
        private const double LeastStep = 1e-5;

        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _stuck = new List<string>();
        private readonly List<WeakReference> _opened = new List<WeakReference>();
        private readonly List<(WeakReference Table, float Size)> _tables = new List<(WeakReference, float)>();
        private System.Random _random;
        private int _taps;
        private int _pounces;
        private float _slowestOpen;

        [SetUp]
        public void Listen()
        {
            _errors.Clear();
            _stuck.Clear();
            _opened.Clear();
            _tables.Clear();
            _random = new System.Random(20261224);
            _taps = 0;
            _pounces = 0;
            _slowestOpen = 0f;
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void StopListening()
        {
            Application.logMessageReceived -= OnLog;
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(7_200_000)]
        public IEnumerator Holes_OneAfterAnother_NoErrorsNoGrowthNoStuckBall()
        {
            bool isLong = Environment.GetEnvironmentVariable("CATGOLF_SOAK") == "1";
            int holes = isLong ? 300 : 24;

            // 처음 여는 홀의 그림과 곡이 늘어난 메모리로 잡히지 않게 먼저 한 바퀴 돈다
            int warmUp = isLong ? HoleNumbers.Last : holes / 2;
            int round = isLong ? HoleNumbers.Last : holes / 2;
            int frameRate = Application.targetFrameRate;
            int sync = QualitySettings.vSyncCount;
            yield return LoadHole(1);
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = Frame;
            double began = Time.realtimeSinceStartupAsDouble;
            (float Engine, float Managed) start = default;
            float startTables = 0f;
            int holed = 0;
            for (int i = 0; i < holes; i++)
            {
                if (i == warmUp)
                {
                    yield return Settle();
                    start = ReadMemory();
                    startTables = OldTables().Size;
                }

                yield return OpenHole(i % round + 1);
                Remember();
                yield return PlayHole(i);
                if (Play.Session.IsHoled) holed++;
                Assert.IsEmpty(_errors, i + " 번째, 홀 " + Game.HoleNumber + ": " + string.Join("\n", _errors));
            }

            yield return Settle();
            (float Engine, float Managed) end = ReadMemory();
            (int Count, float Size) tables = OldTables();
            Application.targetFrameRate = frameRate;
            QualitySettings.vSyncCount = sync;
            TestContext.WriteLine($"홀 {holes} (넣은 것 {holed}), 톡 {_taps}, 덮치기 {_pounces}, 실제 {Time.realtimeSinceStartupAsDouble - began:F0}초, 가장 오래 걸린 홀 바꾸기 {_slowestOpen * 1000f:F0} ms");
            TestContext.WriteLine($"{warmUp}홀 뒤부터: 엔진 {start.Engine:F1} → {end.Engine:F1} MB, C# {start.Managed:F1} → {end.Managed:F1} MB, 그 가운데 길 표 {startTables:F1} → {tables.Size:F1} MB (지난 홀의 것 {tables.Count}장)");
            Assert.LessOrEqual(_opened.Count(hole => hole.IsAlive), 1 + MostOldHoles, "지나간 홀이 남아 있다");
            Assert.IsEmpty(_stuck, string.Join("\n", _stuck));
            Assert.Greater(holed, holes * 3 / 4, "전제: 봇이 홀을 넣었다");
            Assert.Greater(_pounces, holes / 2, "전제: 덮치기를 썼다");
            Assert.Less(_slowestOpen, LongestOpen);
            Assert.LessOrEqual(tables.Count, MostOldTables, "옛 길 표가 쌓인다");
            Assert.Less(end.Managed - tables.Size - (start.Managed - startTables), MostGrowth, "C# 의 메모리가 늘었다");
            Assert.Less(end.Engine - start.Engine, MostGrowth, "엔진의 메모리가 늘었다");
        }

        /// <summary>끼인 공을 정말 잡는지: 좁은 틈에서 떠는 길과, 그냥 멈추는 길.</summary>
        [Test]
        public void IsStuck_TellsATremblingBallFromAStoppingOne()
        {
            Assert.IsTrue(IsStuck(tick => new Vector2(0.03f * (tick % 2), 0f), 60));
            Assert.IsFalse(IsStuck(tick => new Vector2(0.03f * (tick % 2), 0f), 20), "0.5초가 안 된다");
            Assert.IsFalse(IsStuck(tick => new Vector2(3f - 3f / (1f + 0.1f * tick), 0f), 120));
            Assert.IsFalse(IsStuck(_ => Vector2.one, 120), "모찌에게 안긴 공은 가만히 있다");
        }

        private IEnumerator Settle()
        {
            // 결과 띠가 떠 있으면 다음 홀의 방 하나를 미리 만들어 두고 있다. 그 길 표(2–4 MB)는 쌓이는 것이 아니므로 재기 전에 버린다.
            Runner.ForgetPrepared();
            yield return null;
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            yield return null;
        }

        private void Remember()
        {
            const string TableName = "_distances";
            FieldInfo field = typeof(WalkMap).GetField(TableName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, TableName);
            var table = (ushort[])field.GetValue(Play.Map);
            _opened.Add(new WeakReference(Play));
            _tables.Add((new WeakReference(table), table.Length * sizeof(ushort) / Megabyte));
        }

        // 마지막 것은 지금 홀의 길 표다. 홀마다 크기가 달라 그것도 뺀다.
        private (int Count, float Size) OldTables()
        {
            int count = _tables.Count(table => table.Table.IsAlive);
            return (count - 1, _tables.Where(table => table.Table.IsAlive).Sum(table => table.Size));
        }

        private static (float Engine, float Managed) ReadMemory()
        {
            return (Profiler.GetTotalAllocatedMemoryLong() / Megabyte, GC.GetTotalMemory(true) / Megabyte);
        }

        // 앞 홀을 넣었으면 "다음" 으로 간다. 마지막 홀 뒤와 못 넣은 홀 뒤에는 바로 연다.
        private IEnumerator OpenHole(int number)
        {
            bool isNext = Play.Session.IsHoled && number == Game.HoleNumber + 1;
            double start = Time.realtimeSinceStartupAsDouble;
            if (isNext) GameObject.Find("NextButton").GetComponent<Button>().onClick.Invoke();
            else Game.Open(number);
            _slowestOpen = Mathf.Max(_slowestOpen, (float)(Time.realtimeSinceStartupAsDouble - start));
            if (Object.FindAnyObjectByType<StoryScreen>() != null) yield return PassStory();
            Assert.AreEqual(number, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes);
            yield return null;
        }

        private IEnumerator PlayHole(int round)
        {
            // 먼저 마구 친다: 봇의 좋은 길만으로는 구석과 틈에 공이 가지 않는다
            for (int i = 0; i < WildTaps && !Play.Session.IsHoled; i++)
            {
                yield return Roll(_random.NextDouble() * 360.0, 1.0 + _random.NextDouble() * 10.0, true);
                if (i == 0 && round % 3 == 0) yield return LeaveAndPause();
            }

            if (!Play.Session.IsHoled) Runner.Restart();
            bool hasRoute = Array.IndexOf(HoleBot.LongHoles, Game.HoleNumber) < 0;
            while (!Play.Session.IsHoled && Play.Session.Strokes < MostStrokes)
            {
                (double degrees, double range) = hasRoute && Play.Session.Strokes == 0 ? HoleBot.RouteOf(Game.HoleNumber) : HoleBot.PlanFrom(Play);
                yield return Roll(degrees, range, false);
            }

            if (!Play.Session.IsHoled) yield break;
            var band = Object.FindAnyObjectByType<ResultBand>();
            yield return WaitUntil(() => band.IsSettled, "결과 띠");
        }

        private IEnumerator Roll(double degrees, double range, bool isWild)
        {
            yield return Pull(PullFor(degrees, range));
            _taps++;
            var bot = new HoleBot();
            int wildTick = _random.Next(20, 160);
            yield return Touch(First, UnityEngine.InputSystem.TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => !Play.Session.IsRolling || (isWild ? Stroke.IsAimingPounce && Stroke.CurrentTick >= wildTick : bot.TryFind(Play)), "좋은 때");
            double toward = isWild ? _random.NextDouble() * 360.0 : bot.Degrees;
            Vector2 pull = Play.Session.IsRolling ? -Toward(toward) * PounceLength : Vector2.zero;
            yield return Touch(First, UnityEngine.InputSystem.TouchPhase.Moved, pull);
            yield return Touch(First, UnityEngine.InputSystem.TouchPhase.Ended, pull);
            if (Stroke.HasPounced) _pounces++;
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Stroke stroke = Stroke;
            if (IsStuck(tick => new Vector2((float)stroke.BallAt(tick).X, (float)stroke.BallAt(tick).Y), stroke.LastTick)) _stuck.Add("홀 " + Game.HoleNumber + ": " + degrees + "도, " + range + "u");
        }

        private IEnumerator LeaveAndPause()
        {
            GameObject.Find("PauseButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Game.SendMessage("OnApplicationPause", true);
            Game.SendMessage("OnApplicationPause", false);
            GameObject.Find("ResumeButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        private static bool IsStuck(Func<int, Vector2> path, int lastTick)
        {
            int from = 0;
            var turnAt = new Queue<int>();
            for (int tick = 2; tick <= lastTick; tick++)
            {
                Vector2 before = path(tick - 1) - path(tick - 2);
                Vector2 now = path(tick) - path(tick - 1);
                if ((path(tick) - path(from)).magnitude > StuckRoom)
                {
                    from = tick;
                    turnAt.Clear();
                }
                else if (before.magnitude > LeastStep && now.magnitude > LeastStep && Vector2.Dot(before, now) < 0f)
                {
                    turnAt.Enqueue(tick);
                }

                while (turnAt.Count > 0 && turnAt.Peek() <= tick - StuckTicks) turnAt.Dequeue();
                if (tick - from >= StuckTicks && turnAt.Count >= StuckTurns) return true;
            }

            return false;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning) _errors.Add(message + "\n" + stack);
        }
    }
}
#endif
