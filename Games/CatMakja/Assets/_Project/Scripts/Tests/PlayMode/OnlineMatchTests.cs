using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 1:1 한 경기가 Game 씬에서 끝까지 간다 (M2 S4b): 내 기기는 씬, 상대는 가짜 채널 너머에서 화면 없이 도는 기기다.
    /// 지연은 왕복 값이다 (가짜 링크에는 한쪽 지연으로 그 반을 준다).
    /// </summary>
    public sealed class OnlineMatchTests : OnlineTestBase
    {
        private const int MeasuredSteps = 600;

        [UnityTest]
        public IEnumerator Match_AgainstARemoteDevice_PlaysToTheResult_AndBothDevicesAgree(
            [Values(0, 60, 120, 200)] int roundTripMs, [Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = roundTripMs, IsHost = isHost, RunsFirst = isHost });
            Watch();
            Assert.AreEqual(MatchStage.Lineup, Online.Stage);
            Assert.AreEqual(isHost, Online.PlayerRunsFirst);

            yield return PlayOnlineToResult();

            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            Assert.IsFalse(mine.IsFolded || theirs.IsFolded, "경기가 접혔다");
            Assert.IsFalse(mine.IsAlone || theirs.IsAlone, "끊긴 적이 없는데 혼자 끝냈다");
            for (int half = 0; half < OnlinePlan.TeamCount; half++)
            {
                Assert.AreNotEqual(0u, mine.EndHash(half), "반 " + half + " 의 확정 해시가 없다");
                Assert.AreEqual(theirs.EndHash(half), mine.EndHash(half), "반 " + half + " 의 확정 세계가 두 기기에서 다르다");
            }

            AssertSame(theirs.FirstRecord, mine.FirstRecord, "전반");
            AssertSame(theirs.SecondRecord, mine.SecondRecord, "후반");
            Assert.AreNotEqual(theirs.PlayerWon, mine.PlayerWon, "이긴 쪽이 둘이거나 없다");
            AssertNothingFeltTwice();
            Assert.GreaterOrEqual(Felt.FindAll(e => EventLedger.IsVerdict(e.Type)).Count, OnlinePlan.TeamCount, "두 반의 판정이 느낌으로 오지 않았다");
            WriteStats("rtt" + roundTripMs + (isHost ? " host" : " guest"));
        }

        [UnityTest]
        public IEnumerator Rival_SilentInTheFirstHalf_TheHostGivesBothTurnsToTheBrain_AndTheMatchStillEnds()
        {
            // 상대의 기기가 알리지 않고 꺼졌다 (채널은 아직 끊긴 줄 모른다). 방장인 나는 유예 뒤에 그 자리를 두뇌에 넘기고,
            // 후반은 없는 기기를 기다리지 않고 처음부터 두뇌로 연다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = true, RunsFirst = true });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 120, "전반의 달리기");

            Bed.KillRemote(false);

            yield return PlayOnlineToResult();

            Assert.IsFalse(Online.IsFolded, "경기가 접혔다: " + Online.FoldReason);
            Assert.IsFalse(Online.IsAlone, "방장은 혼자 도는 길로 가지 않는다");
            Assert.AreEqual(-1, Online.Session.Setup.SeatOf(Bed.RemoteId), "후반의 차림에 없는 기기의 자리가 있다 (그 기기를 기다린다)");
            Assert.IsTrue(Online.HasFirstRecord && Online.HasSecondRecord);
            Assert.AreEqual(MatchStage.Result, Online.Stage);
        }

        [UnityTest]
        public IEnumerator Rival_GoneInTheFirstHalf_TheBrainTakesOver_AndTheMatchStillEnds([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, RunsFirst = true });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 120, "전반의 달리기");

            // 방장인 내가 남으면 상대가 알리고 나간 것이고, 손님인 내가 남으면 방장의 기기가 꺼진 것이다
            if (isHost) Bed.RemoteLeaves();
            else Bed.KillRemote(true);

            yield return PlayOnlineToResult();

            Assert.IsFalse(Online.IsFolded, "경기가 접혔다: " + Online.FoldReason);
            Assert.AreEqual(!isHost, Online.IsAlone, "방장을 잃은 손님만 혼자 끝낸다");
            if (isHost) Assert.AreEqual(-1, Online.Session.Setup.SeatOf(Bed.RemoteId), "후반의 차림에 나간 기기의 자리가 있다 (그 기기를 기다린다)");
            Assert.IsTrue(Online.HasFirstRecord && Online.HasSecondRecord);
            Assert.AreEqual(MatchStage.Result, Online.Stage);
        }

        [UnityTest]
        public IEnumerator OnlineMatch_FromTheTitleAndBack_WritesNothingToTheSaveFolder()
        {
            yield return BootToTitle();
            SeedEverythingOpen();
            Services.Get<CatGames.Core.Save.SaveSystem>().Save();

            // 타이틀이 제 몫으로 적는 것 (진행에서 나오는 스티커 따위) 을 먼저 적게 한다
            yield return ReopenTitle();
            yield return null;
            Dictionary<string, string> before = Snapshot();
            Assert.Greater(before.Count, 0, "전제: 저장 파일이 있다");

            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60 });
            LeaveApp();
            ReturnToApp();
            yield return PlayOnlineToResult();
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "경기가 끝난 때");

            Match.enabled = true;
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);

            yield return null;
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "타이틀로 돌아온 뒤");
        }

        [UnityTest]
        public IEnumerator OnlineRun_SteadyFrames_AllocateNothing()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 120, Jitter = 0.01, Loss = 0.02 });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 60, "전반의 달리기");
            MatchRunner match = Match;
            OnlineBed bed = Bed;
            var updates = new List<Action>();
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                string space = component.GetType().Namespace ?? string.Empty;
                if (component == match || !space.StartsWith("CatGames.", StringComparison.Ordinal) || space.Contains(".Tests")) continue;
                foreach (string name in new[] { "Update", "LateUpdate" })
                {
                    MethodInfo method = component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
                    if (method != null) updates.Add((Action)method.CreateDelegate(typeof(Action), component));
                }
            }

            // 꾸준한 상태를 잰다: 누르지 않고 스틱만 이리저리 움직인다 (상대의 스틱이 바뀔 때마다 예측이 틀려 되감는다).
            // 처음 나는 소리와 효과가 자리를 만드는 것은 재지 않는다 (혼자 하는 경기의 할당 검사와 같다).
            int rollbacks = Online.Session.Stats.Rollbacks;
            int step = 0;
            bed.RemoteHand = _ => Wiggle(step, 7);
            TestDelegate remote = () => bed.StepRemoteOnly();
            TestDelegate local = () => match.Advance(OnlineBed.Frame, Wiggle(step, 11));
            TestDelegate others = () =>
            {
                for (int j = 0; j < updates.Count; j++) updates[j]();
            };
            for (step = 0; step < MeasuredSteps; step++)
            {
                remote();
                local();
                others();
            }

            Assert.AreEqual(MatchStage.Run, Online.Stage, "전제: 아직 달리는 중이다");
            int remoteFrames = 0;
            int localFrames = 0;
            int otherFrames = 0;
            int eventFrames = 0;
            Watch();
            var what = new System.Text.StringBuilder();
            for (; step < MeasuredSteps * 2; step++)
            {
                int felt = Felt.Count;
                int recorded = Recorded.Count;
                if (Allocations(remote) > 0) remoteFrames++;
                int mine = Allocations(local);
                if (mine > 0)
                {
                    // 사건이 난 프레임은 듣는 쪽이 처음 내는 소리와 효과의 자리를 만들 수 있다 (혼자 하는 경기와 같은 코드다). 적어만 둔다.
                    // 사건을 고르고 넘기는 온라인의 길은 듣는 쪽이 없는 상대 기기가 같은 프레임들에서 0 인 것으로 본다.
                    if (felt == Felt.Count && recorded == Recorded.Count) localFrames++;
                    else eventFrames++;
                    what.Append(" [프레임 ").Append(Online.Session.Frame).Append(" 할당 ").Append(mine).Append(':');
                    for (int i = felt; i < Felt.Count; i++) what.Append(" 느낌 ").Append(Felt[i].Type).Append(' ').Append(Felt[i].Actor).Append('>').Append(Felt[i].Target);
                    for (int i = recorded; i < Recorded.Count; i++) what.Append(" 기록 ").Append(Recorded[i].Type);
                    what.Append(']');
                }

                if (Allocations(others) > 0) otherFrames++;
            }

            Assert.AreEqual(MatchStage.Run, Online.Stage, "재는 동안 턴이 끝났다");
            TestContext.WriteLine("[online-alloc] 사건이 난 프레임 가운데 할당한 것 " + eventFrames + what);
            Assert.AreEqual("0 0 0", remoteFrames + " " + localFrames + " " + otherFrames, "할당한 프레임의 수 (상대 기기와 가짜 채널, 사건이 없는 프레임의 내 경기와 그리기, 씬의 다른 컴포넌트), " + MeasuredSteps + " 프레임 가운데." + what);
            Assert.Less(eventFrames, 12, "사건이 난 프레임마다 할당한다: 처음 한 번의 자리 만들기가 아니다." + what);
            Assert.Greater(Online.Session.Stats.Rollbacks - rollbacks, 20, "재는 동안 되감기가 거의 없었다");
            Assert.Greater(updates.Count, 10, "전제: 컴포넌트들을 모았다");
        }

        [UnityTest]
        public IEnumerator Commentary_DrawsFromTheMatchSeed_NotFromTheAppsBags()
        {
            var told = new List<string>[] { new List<string>(), new List<string>() };
            for (int run = 0; run < told.Length; run++)
            {
                List<string> lines = told[run];
                if (run == 1)
                {
                    yield return Tap(ToTitleButton);
                    yield return WaitForScene(SceneNames.Title);

                    // 앱의 주머니가 다른 데까지 가 있다: 혼자 하는 경기였다면 다른 줄이 나온다
                    Services.Unregister<CommentaryBags>();
                    Services.Register(new CommentaryBags(4242));
                }

                yield return OpenOnline(new OnlineBedOptions { Seed = 21u });
                Assert.AreNotEqual(0u, Match.CommentarySeed);
                Action<CommentaryShown> listen = shown => lines.Add(shown.Text);
                Services.Get<EventBus>().Subscribe(listen);
                yield return PlayOnlineToResult();
                Services.Get<EventBus>().Unsubscribe(listen);
                Match.enabled = true;
            }

            Assert.Greater(told[0].Count, 6, "전제: 중계가 여러 줄 나왔다");
            CollectionAssert.AreEqual(told[0], told[1], "같은 씨앗의 온라인 경기가 다른 줄을 읽었다");
        }

        // 스틱을 몇 프레임마다 다른 쪽으로 민다
        private static SimInput Wiggle(int step, int period)
        {
            int phase = step / period % 4;
            return new SimInput { MoveX = phase == 0 ? 1f : phase == 2 ? -1f : 0f, MoveY = phase == 1 ? 1f : phase == 3 ? -0.5f : 0.3f, AimAssist = true };
        }

        // 그 일이 낸 GC 할당의 수 (UnityEngine.TestTools 의 Is.AllocatingGCMemory 가 재는 것과 같은 길)
        private static int Allocations(TestDelegate work)
        {
            UnityEngine.Profiling.Recorder recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            try
            {
                work();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }

            return recorder.sampleBlockCount;
        }

        private Dictionary<string, string> Snapshot()
        {
            var files = new Dictionary<string, string>();
            foreach (string path in Directory.GetFiles(DataRoot, "*", SearchOption.AllDirectories))
            {
                files[path.Substring(DataRoot.Length)] = Convert.ToBase64String(File.ReadAllBytes(path));
            }

            return files;
        }

        // 달라진 파일의 이름과 크기, 처음 달라진 자리
        private static string Changes(Dictionary<string, string> before, Dictionary<string, string> after)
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

        private static void AssertSame(TurnRecord expected, TurnRecord actual, string half)
        {
            Assert.AreEqual(expected.Finished, actual.Finished, half + " 의 완주");
            Assert.AreEqual(expected.Ticks, actual.Ticks, half + " 의 시간");
            Assert.AreEqual(expected.Progress, actual.Progress, half + " 의 거리");
        }
    }
}
