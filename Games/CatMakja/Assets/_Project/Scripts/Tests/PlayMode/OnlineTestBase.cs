using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기를 실제 Game 씬에서 보는 시험의 바탕 (M2 S4b). 내 기기는 씬이고 상대 기기는 화면 없이 돈다 (OnlineBed).
    /// 씬의 경기 (MatchRunner) 는 꺼 두고 판이 한 프레임씩 돌린다: 시간이 가상이라 같은 시험은 늘 같은 판을 본다.
    /// </summary>
    public abstract class OnlineTestBase : SoundTestBase
    {
        private const int StepsPerYield = 120;
        private const int MaxMatchFrames = 60 * 300;

        private readonly List<RollbackSession> _sessions = new List<RollbackSession>();
        private readonly Stopwatch _stepWatch = new Stopwatch();
        private long _runSteps;
        private long _worstStepTicks;

        private protected OnlineBed Bed { get; private set; }

        protected static OnlineDirector Online => Match.Online;
        protected static PaintedMatchView View => Object.FindAnyObjectByType<PaintedMatchView>();
        protected static FeelSettingsAsset Feel => Resources.FindObjectsOfTypeAll<FeelSettingsAsset>()[0];

        /// <summary>Watch 를 부른 뒤로 감독이 낸 느낌, 기록, 물린 사건.</summary>
        protected List<SimEvent> Felt { get; } = new List<SimEvent>(8192);
        protected List<SimEvent> Recorded { get; } = new List<SimEvent>(8192);
        protected List<SimEvent> TakenBack { get; } = new List<SimEvent>(1024);

        /// <summary>타이틀에서 온라인 경기의 표를 올리고 Game 씬을 연다 (방 화면이 할 일을 시험이 한다). 상대 기기도 차려 함께 시작한다.</summary>
        private protected IEnumerator OpenOnline(OnlineBedOptions options)
        {
            var flow = Services.Get<ISceneFlow>();
            if (flow.CurrentScene != SceneNames.Title) yield return BootToTitle();
            Bed = new OnlineBed(options);
            _sessions.Clear();
            _stepWatch.Reset();
            _runSteps = 0;
            _worstStepTicks = 0;

            var maps = Services.Get<MapShelf>();
            maps.Request(Menu.GetCourse(options.Course).Map);
            yield return WaitUntil(() => maps.IsSettled, "맵의 그림");
            Services.Register(Bed.Ticket);

            // 씬이 열리고 경기를 끄기까지의 몇 프레임이 판의 시간을 쓰지 않게 한다: 그 프레임 수는 실행마다 다르다
            Time.timeScale = 0f;
            Awaitable load = flow.LoadAsync(SceneNames.Game);
            yield return WaitForScene(SceneNames.Game);
            Assert.IsTrue(load.IsCompleted, "씬 로드가 끝나지 않았다");
            Assert.IsNotNull(Match.Online, "온라인 경기가 차려지지 않았다");
            Assert.IsFalse(Services.IsRegistered<OnlineTicket>(), "표는 한 번 쓰고 내린다");
            Match.enabled = false;
            Time.timeScale = 1f;

            Bed.OpenRemote(Match.BuildOnlineConfig(Menu), Feel);
            Listen();
        }

        /// <summary>감독이 내는 사건을 적기 시작한다. 턴의 처음부터 적어야 느낀 것과 확정된 것이 맞아떨어진다 (확정은 몇 프레임 늦게 온다).</summary>
        protected void Watch()
        {
            Felt.Clear();
            Recorded.Clear();
            TakenBack.Clear();
            OnlineDirector online = Online;
            online.FeelRaised -= Felt.Add;
            online.RecordRaised -= Recorded.Add;
            online.Retracted -= TakenBack.Add;
            online.FeelRaised += Felt.Add;
            online.RecordRaised += Recorded.Add;
            online.Retracted += TakenBack.Add;
        }

        /// <summary>ScriptedPlayer 가 내 손을 한다.</summary>
        protected static SimInput MyHand()
        {
            SimInput input = ScriptedPlayer.Think(Match.State, out bool isPressing);
            if (isPressing) Match.PressShove();
            return input;
        }

        /// <summary>두 기기가 한 프레임 돈다. 달리는 동안의 걸린 시간을 잰다.</summary>
        private protected void StepOnline(SimInput mine)
        {
            // 실제보다 훨씬 빨리 돌아 소리의 자리가 가득 찬다: 앞 프레임의 소리를 치운다
            Player.StopAllSounds();
            bool isRunning = Online.Stage == MatchStage.Run;
            long before = _stepWatch.ElapsedTicks;
            if (isRunning) _stepWatch.Start();
            Bed.Step(Match, mine);
            _stepWatch.Stop();
            if (isRunning)
            {
                _runSteps++;
                _worstStepTicks = Math.Max(_worstStepTicks, _stepWatch.ElapsedTicks - before);
            }

            RollbackSession session = Online.Session;
            if (session != null && !_sessions.Contains(session)) _sessions.Add(session);
        }

        /// <summary>조건이 될 때까지 ScriptedPlayer 둘이 경기를 한다.</summary>
        private protected IEnumerator PlayOnlineUntil(Func<bool> isDone, string what, Func<SimInput> hand = null)
        {
            for (int i = 0; !isDone(); i++)
            {
                Assert.Less(i, MaxMatchFrames, "기다리다 프레임이 넘었다: " + what + " (" + Describe() + ")");
                Assert.IsFalse(Online.IsFolded, "경기가 접혔다: " + Online.FoldReason + " (" + what + ")");
                StepOnline(hand != null ? hand() : MyHand());
                if (i % StepsPerYield == StepsPerYield - 1) yield return null;
            }
        }

        private protected IEnumerator PlayOnlineToResult()
        {
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Result && (Bed.IsRemoteDead || Bed.Remote.Stage == MatchStage.Result), "두 기기의 결과");
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            yield return null;
        }

        /// <summary>느낌 흐름으로 낸 것 = 확정된 사건 (빠짐없이 한 번) + 물린 것. 열쇠는 (종류, 누가, 누구에게) 다.</summary>
        protected void AssertNothingFeltTwice()
        {
            var balance = new Dictionary<(SimEventType, int, int), int>();
            foreach (SimEvent e in Felt) Add(balance, e, 1);
            foreach (SimEvent e in Recorded) Add(balance, e, -1);
            foreach (SimEvent e in TakenBack) Add(balance, e, -1);
            var wrong = new List<string>();
            foreach (KeyValuePair<(SimEventType, int, int), int> pair in balance)
            {
                if (pair.Value != 0) wrong.Add(pair.Key + " " + pair.Value.ToString("+0;-0"));
            }

            CollectionAssert.IsEmpty(wrong, "느낀 수 − 확정된 수 − 물린 수가 0 이 아닌 사건");
        }

        protected int CountFelt(SimEventType type, int actor)
        {
            return Felt.FindAll(e => e.Type == type && e.Actor == actor).Count;
        }

        protected int CountRecorded(SimEventType type, int actor)
        {
            return Recorded.FindAll(e => e.Type == type && e.Actor == actor).Count;
        }

        /// <summary>이 경기의 세션들이 잰 것을 결과에 적는다 (보고가 읽는다).</summary>
        private protected void WriteStats(string name)
        {
            int rollbacks = 0;
            int deepest = 0;
            long resimulated = 0;
            int frames = 0;
            int stalls = 0;
            double longestStall = 0.0;
            double stalled = 0.0;
            int late = 0;
            int retracted = 0;
            foreach (RollbackSession session in _sessions)
            {
                SessionStats s = session.Stats;
                rollbacks += s.Rollbacks;
                deepest = Math.Max(deepest, s.DeepestRollback);
                resimulated += s.ResimulatedFrames;
                frames += s.Frames;
                stalls += s.Stalls;
                longestStall = Math.Max(longestStall, s.LongestStall);
                stalled += s.StalledSeconds;
                late += s.EventsLate;
                retracted += s.EventsRetracted;
            }

            double msPerStep = _runSteps > 0 ? _stepWatch.Elapsed.TotalMilliseconds / _runSteps : 0.0;
            double worstMs = _worstStepTicks * 1000.0 / Stopwatch.Frequency;
            TestContext.WriteLine(
                "[online-stats] " + name + " D=" + Bed.Ticket.Plan.Delay + " frames=" + frames + " rollbacks=" + rollbacks + " deepest=" + deepest
                + " resimulated=" + resimulated + " stalls=" + stalls + " longestStallMs=" + (longestStall * 1000.0).ToString("0")
                + " stalledMs=" + (stalled * 1000.0).ToString("0") + " lateEvents=" + late + " retracted=" + retracted
                + " stepMs(avg/worst, 두 기기+그리기, 에디터)=" + msPerStep.ToString("0.000") + "/" + worstMs.ToString("0.00"));
        }

        /// <summary>시험의 저장 폴더에 있는 모든 파일의 내용.</summary>
        private protected Dictionary<string, string> Snapshot()
        {
            var files = new Dictionary<string, string>();

            // 아직 아무것도 저장하지 않은 새 설치에는 폴더가 없다: 파일이 없는 것이다
            if (!Directory.Exists(DataRoot)) return files;
            foreach (string path in Directory.GetFiles(DataRoot, "*", SearchOption.AllDirectories))
            {
                files[path.Substring(DataRoot.Length)] = Convert.ToBase64String(File.ReadAllBytes(path));
            }

            return files;
        }

        /// <summary>달라진 파일의 이름과 크기, 처음 달라진 자리. 같으면 빈 글이다.</summary>
        private protected static string Changes(Dictionary<string, string> before, Dictionary<string, string> after)
        {
            var changes = new List<string>();
            foreach (KeyValuePair<string, string> file in after)
            {
                if (!before.TryGetValue(file.Key, out string old))
                {
                    changes.Add("새 파일 " + file.Key);
                    continue;
                }

                if (old == file.Value) continue;
                string a = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(old));
                string b = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(file.Value));
                int at = 0;
                while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
                changes.Add(file.Key + " " + a.Length + "→" + b.Length + " 글자, " + at + " 에서: …"
                    + a.Substring(Math.Max(0, at - 40), Math.Min(a.Length - Math.Max(0, at - 40), 100)) + " | …" + b.Substring(Math.Max(0, at - 40), Math.Min(b.Length - Math.Max(0, at - 40), 100)));
            }

            foreach (string name in before.Keys)
            {
                if (!after.ContainsKey(name)) changes.Add("없어진 파일 " + name);
            }

            return string.Join("\n", changes);
        }

        private static void Add(Dictionary<(SimEventType, int, int), int> balance, SimEvent e, int sign)
        {
            (SimEventType, int, int) key = (e.Type, e.Actor, e.Target);
            balance.TryGetValue(key, out int count);
            balance[key] = count + sign;
        }

        private string Describe()
        {
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            return "나 " + mine.Stage + " 반 " + mine.Half + (mine.IsStalled ? " 기다림" : string.Empty)
                + ", 상대 " + theirs.Stage + " 반 " + theirs.Half + (theirs.IsFolded ? " 접힘 " + theirs.FoldReason : string.Empty);
        }
    }
}
