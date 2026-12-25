using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기의 함께 보는 하이라이트 (M2 S4d): 전반 끝과 경기 끝에 확정된 입력으로 되살린 장면을 두 기기가 똑같이 본다.
    /// 고르는 가중이 1 이라 같은 장면을 고르고, 넘기기가 없어 같은 길이를 본다. 상대의 자리를 두뇌가 이어받은 턴, 방장을 잃고 혼자 끝낸 턴에서도
    /// 적어 둔 입력이 확정 세계와 같은 끝에 닿는다. 그리고 받을 사람이 없는 경기에는 이모트 줄이 뜨지 않는다.
    /// </summary>
    public sealed class OnlineReplayTests : OnlineTestBase
    {
        private const string OnlineCanvas = "UI_Online";
        private const string EmoteRow = OnlineCanvas + "/Emotes";
        private const string ReplayFrame = "UI_Replay/Frame";
        private const string ReplayTitle = ReplayFrame + "/Top/Body/Title";
        private const string ReplaySkipHint = ReplayFrame + "/Bottom/Body/SkipHint";
        private const int MaxMatches = 6;
        private const float Frame60 = 1f / 60f;

        private readonly List<Action> _forget = new List<Action>();
        private readonly int[] _replayFrames = new int[2];

        [TearDown]
        public void ForgetReplays()
        {
            foreach (Action forget in _forget) forget();
            _forget.Clear();
            ScreenClock.Release();
        }

        [UnityTest]
        public IEnumerator Match_FromThePicksToTheResult_BothDevicesSeeTheSameTableHashesAndHighlights(
            [Values(0, 60, 120, 200)] int roundTripMs, [Values] bool isHost)
        {
            // 다시 볼 장면이 나오는 판까지 한다 (지연과 자리에 따라 판이 달라 씨앗 하나로는 모자란다). 견줌은 모든 판에서 한다.
            int replays = 0;
            for (int match = 0; replays == 0; match++)
            {
                Assert.Less(match, MaxMatches, "다시 볼 장면이 나오지 않는다: 없으면 아래의 견줌이 빈말이다");
                yield return OpenOnline(new OnlineBedOptions
                {
                    Seed = 11u + (uint)match, RoundTripMs = roundTripMs, IsHost = isHost, RunsFirst = isHost,
                    MyPick = ItemKind.Spring, RemotePick = ItemKind.Cucumber, LockAt = 1.5f, RemoteLockAt = 1f,
                });
                for (int half = 0; half < OnlinePlan.TeamCount; half++)
                {
                    yield return PlayThrough(half);
                    if (AssertSameHalf(half, "rtt" + roundTripMs + (isHost ? " host" : " guest") + " 판 " + match + " 반 " + half)) replays++;
                }

                Assert.IsFalse(Online.IsFolded || Bed.Remote.IsFolded || Online.IsAlone || Bed.Remote.IsAlone);
            }
        }

        // 그 반이 끝난 뒤 두 기기를 견준다. 다시 보기가 있었으면 참이다.
        private bool AssertSameHalf(int half, string what)
        {
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;

            // 차림 (소품) 과 확정 세계
            TurnSetup a = mine.Session.Setup;
            TurnSetup b = theirs.Session.Setup;
            for (int seat = 0; seat < a.SeatCount; seat++) Assert.AreEqual(a.Item(seat), b.Item(seat), what + ": 자리 " + seat + " 의 소품");
            Assert.AreEqual(ItemKind.Spring, mine.PlayerItem, what);
            Assert.AreEqual(ItemKind.Cucumber, theirs.PlayerItem, what);
            Assert.AreNotEqual(0u, mine.EndHash(half), what + ": 확정 해시가 없다");
            Assert.AreEqual(theirs.EndHash(half), mine.EndHash(half), what + ": 확정 세계가 두 기기에서 다르다");

            // 고른 장면: 종류, 틱, 고양이. 문턱을 넘지 못한 턴도 가장 큰 장면은 같아야 한다.
            AssertSame(theirs.BestMoment, mine.BestMoment, what + " 의 가장 큰 장면");
            AssertSame(theirs.Moment(half), mine.Moment(half), what + " 의 다시 본 장면");
            bool isShown = mine.Moment(half).Score > 0f;
            Assert.AreEqual(isShown, mine.BestMoment.Score >= Feel.ReplayMinScore, what + ": 문턱과 다시 보기가 어긋난다");
            if (isShown)
            {
                Assert.AreNotEqual(0u, mine.ReplayHash(half), what + ": 다시 보기를 끝까지 보지 못했다");
                Assert.AreEqual(theirs.ReplayHash(half), mine.ReplayHash(half), what + ": 다시 보기가 그린 세계가 두 기기에서 다르다");
                Assert.That(_replayFrames[0] * Frame60, Is.InRange(1.5f, Feel.ReplaySeconds + 0.3f), what + ": 다시 보기의 길이 (초)");
                Assert.AreEqual(_replayFrames[1], _replayFrames[0], 2, what + ": 두 기기가 본 길이가 다르다");
            }
            else
            {
                Assert.AreEqual(0u, mine.ReplayHash(half) + theirs.ReplayHash(half), what + ": 보지 않은 다시 보기의 해시가 있다");
                Assert.AreEqual(0, _replayFrames[0] + _replayFrames[1], what + ": 볼 만한 장면이 없는데 다시 보기가 떴다");
            }

            // 적어 둔 입력을 끝까지 돌리면 확정 세계다 (다시 보기를 봤으면 그 세계를 이어 돌린다)
            Assert.AreEqual(mine.EndHash(half), mine.ReelEndHash(), what + ": 내 기기의 테이프가 확정 세계와 다르다");
            Assert.AreEqual(theirs.EndHash(half), theirs.ReelEndHash(), what + ": 상대 기기의 테이프가 확정 세계와 다르다");
            Highlight best = mine.BestMoment;
            TestContext.WriteLine("[online-replay] " + what + " 장면 " + best.Kind + " 틱 " + best.FirstTick + "–" + best.LastTick + " 고양이 " + best.Star
                + " 점수 " + best.Score.ToString("0.0") + (isShown ? " 다시 봄 " + (_replayFrames[0] * Frame60).ToString("0.00") + " 초" : " 지나감"));
            return isShown;
        }

        [UnityTest]
        public IEnumerator Replay_ComesWhereTheSoloMatchShowsIt_CannotBeSkipped_AndTheEmoteRowStaysOutOfTheWay()
        {
            // 볼 만한 장면이 나올 때까지 경기를 한다 (혼자 하는 경기의 시험과 같은 길). 다음 경기는 OpenOnline 이 타이틀로 돌아가 새로 연다.
            List<EmoteShown> shown = Collect<EmoteShown>();
            var stages = new List<MatchStage>();
            for (int match = 0; ; match++)
            {
                Assert.Less(match, MaxMatches, "다시 볼 장면이 나오지 않는다");
                yield return OpenOnline(new OnlineBedOptions { Seed = 11u + (uint)match, RoundTripMs = 60 });
                stages.Clear();
                OnlineDirector online = Online;
                online.StageChanged += () => stages.Add(online.Stage);
                yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Replay || Online.Stage == MatchStage.Result, "다시 보기나 결과");
                if (Online.Stage == MatchStage.Replay) break;
            }

            // 끝난 순간 바로 뒤다: 전반이면 교대 카드의 앞, 후반이면 결과의 앞
            int half = Online.Half;
            MatchStage before = half == 0 ? MatchStage.HalfEnd : MatchStage.MatchEnd;
            Assert.AreEqual(before, stages[stages.Count - 2], "다시 보기의 앞 구간");
            Assert.IsTrue(Online.IsTurnOver);
            Assert.IsFalse(Online.CanSkip, "함께 보는 장면은 넘길 수 없다");
            ReplayScene replay = Online.Replay;
            Assert.AreEqual(Feel.ReplaySpeed, replay.TimeScale, "느린 그림이 아니다");

            // 화면을 누르고, 밀치기와 소품을 눌러도 그대로다
            StepOnline(default);
            yield return null;
            Assert.Less(replay.World.Tick, Online.World.Tick, "되살린 세계가 지난 장면에 있지 않다");
            for (int cat = 0; cat < replay.World.CatCount; cat++)
            {
                Vector3 drawn = View.GetCat(cat).transform.localPosition;
                Assert.AreEqual(replay.DrawY(cat), drawn.y, 0.2f, "화면이 다시 보기의 세계를 그리지 않는다: 고양이 " + cat);
            }

            Assert.IsTrue(IsShown(ReplayTitle), "다시 보기의 틀이 없다");
            Assert.AreEqual(0f, GameObject.Find(ReplaySkipHint).GetComponent<CanvasGroup>().alpha, "넘길 수 없는데 넘기라는 안내가 보인다");
            float time = Online.StageTime;
            Services.Get<EventBus>().Publish(new SkipRequested());
            Match.PressShove();
            Match.PressItem();
            Match.Skip();
            StepOnline(new SimInput { Shove = true, ItemPress = true });
            Assert.AreEqual(MatchStage.Replay, Online.Stage, "눌렀더니 넘어갔다");
            Assert.Greater(Online.StageTime, time);

            // 보는 동안 이모트를 쓴다. 줄은 아래 띠 안에 있어 장면을 가리지 않는다.
            Assert.IsTrue(Online.CanEmote && Bed.Remote.CanEmote, "보는 동안에는 이모트를 보낸다");
            var row = GameObject.Find(EmoteRow).GetComponent<CanvasGroup>();
            yield return WaitUntil(() => row.interactable, "보는 동안의 이모트 줄");
            yield return Tap(EmoteRow + "/HappyButton");
            Assert.AreEqual(1, shown.Count, "보는 동안 누른 이모트가 뜨지 않았다");
            Assert.AreEqual(MatchStage.Replay, Online.Stage, "이모트를 눌렀더니 넘어갔다");
            var canvas = GameObject.Find(OnlineCanvas).GetComponent<Canvas>();

            // 띠가 닫히듯 들어온 뒤에 잰다
            for (int i = 0; i < 12; i++) StepOnline(default);
            yield return null;
            float bandTop = BandTop();
            foreach (EmoteKind emote in Enum.GetValues(typeof(EmoteKind)))
            {
                Assert.LessOrEqual(TopOf(EmoteRow + "/" + emote + "Button"), bandTop + 0.5f, emote + " 단추가 아래 띠 밖으로 나와 장면을 가린다");
            }

            Assert.Greater(canvas.sortingOrder, GameObject.Find("UI_Replay").GetComponent<Canvas>().sortingOrder, "이모트 줄이 다시 보기의 틀 밑에 깔린다");

            // 다 보면 제자리로 간다
            MatchStage after = half == 0 ? MatchStage.Swap : MatchStage.Result;
            int frames = 0;
            yield return PlayOnlineUntil(() => ++frames > 0 && Online.Stage != MatchStage.Replay, "다시 보기의 끝");
            Assert.AreEqual(after, Online.Stage, "다시 보기의 뒤 구간");
            Assert.Less(frames * Frame60, Feel.ReplaySeconds + 0.3f, "다시 보기가 길다");
            StepOnline(default);
            yield return null;
            Assert.AreEqual(Online.DrawY(World.RunnerIndex), View.GetCat(World.RunnerIndex).transform.localPosition.y, 0.2f, "다 본 뒤에도 다시 보기의 세계를 그린다");
            Assert.AreNotEqual(0u, Online.ReplayHash(half));
            yield return PlayOnlineToResult();
            Assert.AreEqual(Bed.Remote.EndHash(1), Online.EndHash(1));
        }

        [UnityTest]
        public IEnumerator Replay_WhenTheBrainTookOverMidTurn_TheTapeStillEndsAtTheConfirmedWorld([Values] bool isHost, [Values] bool notify)
        {
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, IsHost = isHost, RunsFirst = true });
            OnlineDirector mine = Online;
            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && mine.Session.Frame > 150, "전반의 달리기");

            // 방장인 내가 남으면 상대의 자리를 두뇌가 이어받고 (알리고 나갔거나, 말없이 꺼져 유예를 넘겼거나),
            // 손님인 내가 남으면 방장을 잃고 세션이 혼자 끝까지 간다
            if (isHost && notify) Bed.RemoteLeaves();
            else Bed.KillRemote(notify);

            yield return PlayThrough(0);
            if (isHost) Assert.AreNotEqual(InputLog.NoTakeOver, mine.Session.Log.AiFrom(OnlinePlan.BlockerSeat), "전제: 상대의 자리를 두뇌가 이어받았다");
            else Assert.IsTrue(mine.IsAlone, "전제: 방장을 잃고 혼자 끝냈다");
            Assert.AreNotEqual(0u, mine.EndHash(0));
            Assert.AreEqual(mine.EndHash(0), mine.ReelEndHash(), "이어받은 턴의 테이프가 확정 세계와 다르다");
            bool sawFirst = mine.Moment(0).Score > 0f;
            Assert.AreEqual(sawFirst, mine.ReplayHash(0) != 0u, "고른 장면과 본 것이 어긋난다");

            // 후반: 방장은 처음부터 두뇌와 열고, 손님은 이 기기에서만 돈다
            yield return PlayThrough(1);
            Assert.AreNotEqual(0u, mine.EndHash(1));
            Assert.AreEqual(mine.EndHash(1), mine.ReelEndHash(), "혼자 끝낸 후반의 테이프가 확정 세계와 다르다");
            Assert.AreEqual(mine.Moment(1).Score > 0f, mine.ReplayHash(1) != 0u);
            TestContext.WriteLine("[online-replay] takeover " + (isHost ? "host" : "guest") + (notify ? " notify" : " silent")
                + " 전반 " + mine.BestMoment.Kind + " 다시 봄 " + sawFirst + ", 후반 다시 봄 " + (mine.Moment(1).Score > 0f));
        }

        [UnityTest]
        public IEnumerator Replay_WithTheBrainInTheRivalsSeat_IsStillShown_AndIsTheConfirmedWorld()
        {
            // 상대가 대진 카드에서 나가 두 턴 모두 두뇌와 한다: 볼 만한 장면이 나오면 혼자서라도 본다
            for (int match = 0; ; match++)
            {
                Assert.Less(match, MaxMatches, "다시 볼 장면이 나오지 않는다");
                yield return OpenOnline(new OnlineBedOptions { Seed = 11u + (uint)match, RoundTripMs = 60, LockAt = 1f, RemoteLockAt = -1f });
                for (int i = 0; i < 30; i++) StepOnline(default);
                Bed.RemoteLeaves();
                int seen = 0;
                for (int half = 0; half < OnlinePlan.TeamCount; half++)
                {
                    yield return PlayThrough(half);
                    Assert.AreEqual(Online.EndHash(half), Online.ReelEndHash(), "두뇌와 한 반 " + half + " 의 테이프가 확정 세계와 다르다");
                    if (Online.Moment(half).Score <= 0f) continue;
                    seen++;
                    Assert.AreNotEqual(0u, Online.ReplayHash(half));
                    Assert.Greater(_replayFrames[0], 60, "고른 장면을 보지 않았다");
                }

                if (seen > 0) yield break;
            }
        }

        [UnityTest]
        public IEnumerator EmoteRow_WithNobodyToHear_DoesNotCome([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, IsHost = isHost, RunsFirst = true });
            List<EmoteShown> shown = Collect<EmoteShown>();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 150, "전반의 달리기");
            var row = GameObject.Find(EmoteRow).GetComponent<CanvasGroup>();
            yield return WaitUntil(() => row.alpha == 0f, "달리는 중에 이모트 줄이 사라지기");

            // 방장인 내가 남으면 상대가 나간 것이고, 손님인 내가 남으면 방장을 잃어 혼자 끝내는 것이다
            if (isHost) Bed.RemoteLeaves();
            else Bed.KillRemote(true);
            int sent = Bed.Link.Stats.EmotesSent;

            foreach (MatchStage stage in new[] { MatchStage.HalfEnd, MatchStage.Swap, MatchStage.Result })
            {
                yield return PlayOnlineUntil(() => Online.Stage == stage, stage.ToString());
                for (int i = 0; i < 20; i++) StepOnline(default);
                Assert.IsFalse(Online.CanEmote, stage + ": 받을 사람이 없는데 이모트를 보낼 수 있다");
                Assert.IsFalse(Online.SendEmote(EmoteKind.Sad), stage.ToString());
                Services.Get<EventBus>().Publish(new EmoteRequested(EmoteKind.Happy));
                yield return null;
                yield return null;
                Assert.IsFalse(row.blocksRaycasts || row.interactable, stage + ": 받을 사람이 없는데 이모트 줄이 누름을 받는다");
                Assert.AreEqual(0f, row.alpha, stage + ": 받을 사람이 없는데 이모트 줄이 보인다");
                if (stage == MatchStage.Result) break;
            }

            Assert.AreEqual(0, shown.Count, "받을 사람이 없는데 이모트가 떴다");
            Assert.AreEqual(sent, Bed.Link.Stats.EmotesSent, "받을 사람이 없는데 이모트가 나갔다");
        }

        [UnityTest]
        public IEnumerator Replay_SteadyFrames_AllocateNothing()
        {
            // 같은 씬의 첫 다시 보기는 몸풀기다: 처음 나는 소리와 효과가 자리를 만든다 (혼자 하는 경기의 검사도 한 번 본 뒤에 잰다).
            // 전반과 후반에 모두 볼 장면이 나오는 판을 찾아 후반의 것을 잰다.
            int seen = 0;
            for (int match = 0; seen < 2; match++)
            {
                Assert.Less(match, MaxMatches, "두 반 모두 다시 볼 장면이 나오는 판이 없다");
                yield return OpenOnline(new OnlineBedOptions { Seed = 11u + (uint)match, RoundTripMs = 60, IsHost = false, RunsFirst = false });
                for (seen = 0; seen < 2;)
                {
                    yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Replay || Online.Stage == MatchStage.Result, "다시 보기나 결과");
                    if (Online.Stage == MatchStage.Result) break;
                    seen++;
                    if (seen < 2) yield return PlayOnlineUntil(() => Online.Stage != MatchStage.Replay, "첫 다시 보기의 끝");
                }
            }

            // 다시 보는 동안의 프레임: 사건이 난 프레임은 듣는 쪽이 처음 내는 소리와 효과의 자리를 만들 수 있어 따로 센다 (달리는 중의 검사와 같다).
            // 소리가 난 프레임도 따로 센다: 시험의 바탕 (SoundTestBase) 이 소리마다 이름을 글로 적어 둔다 (장면 직전의 효과음 하나가 그랬다).
            MatchRunner match2 = Match;
            OnlineBed bed = Bed;
            int events = 0;
            Action<SimEvent> count = _ => events++;
            Action<CatGames.Core.Audio.SoundCue, AudioClip, float, float> hear = (cue, clip, volume, pitch) => events++;
            Online.Replay.EventRaised += count;
            Player.Played += hear;
            TestDelegate remote = () => bed.StepRemoteOnly();
            TestDelegate local = () => match2.Advance(OnlineBed.Frame, default);
            for (int i = 0; i < 20; i++)
            {
                remote();
                local();
            }

            int remoteFrames = 0;
            int quietFrames = 0;
            int eventFrames = 0;
            int measured = 0;
            var what = new System.Text.StringBuilder();
            while (Online.Stage == MatchStage.Replay && Bed.Remote.Stage == MatchStage.Replay && Online.StageTime < Feel.ReplaySeconds * 0.85f)
            {
                // 시험은 실제보다 훨씬 빨리 돈다: 앞 프레임의 소리를 치워 자리가 차지 않게 한다 (StepOnline 과 같다)
                Player.StopAllSounds();
                int had = events;
                if (Allocations(remote) > 0) remoteFrames++;
                int mine = Allocations(local);
                if (mine > 0)
                {
                    if (had == events) quietFrames++;
                    else eventFrames++;
                    what.Append(" [").Append(Online.StageTime.ToString("0.00")).Append(" 초, 장면까지 ").Append(Online.Replay.SecondsToMoment.ToString("0.00"))
                        .Append(" 초, 할당 ").Append(mine).Append(had == events ? string.Empty : ", 사건이나 소리").Append(']');
                }

                measured++;
            }

            Online.Replay.EventRaised -= count;
            Player.Played -= hear;
            Assert.Greater(measured, 60, "전제: 다시 보는 프레임을 쟀다");
            TestContext.WriteLine("[online-alloc] 다시 보기 " + measured + " 프레임, 사건이나 소리가 난 프레임 가운데 할당한 것 " + eventFrames + what);
            Assert.AreEqual("0 0", remoteFrames + " " + quietFrames, "다시 보는 동안 할당한 프레임의 수 (상대 기기, 사건이 없는 프레임의 내 경기와 그리기), " + measured + " 프레임 가운데." + what);
            Assert.Less(eventFrames, 8, "사건이 난 프레임마다 할당한다." + what);
        }

        // 그 반이 끝나고, 다시 보기가 있으면 그것까지 보고, 다음 턴이 시작하기 전까지 간다. 두 기기가 다시 보기에 머문 프레임을 센다.
        private IEnumerator PlayThrough(int half)
        {
            _replayFrames[0] = 0;
            _replayFrames[1] = 0;
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            yield return PlayOnlineUntil(
                () =>
                {
                    if (mine.Half == half && mine.Stage == MatchStage.Replay) _replayFrames[0]++;
                    if (!Bed.IsRemoteDead && theirs.Half == half && theirs.Stage == MatchStage.Replay) _replayFrames[1]++;
                    return IsAfter(mine, half) && (Bed.IsRemoteDead || IsAfter(theirs, half));
                },
                "반 " + half + " 의 끝과 다시 보기");
        }

        private static bool IsAfter(OnlineDirector device, int half)
        {
            return device.Half == half && device.Stage == (half == 0 ? MatchStage.Swap : MatchStage.Result);
        }

        private static void AssertSame(Highlight expected, Highlight actual, string what)
        {
            Assert.AreEqual(expected.Kind, actual.Kind, what + ": 종류");
            Assert.AreEqual(expected.FirstTick, actual.FirstTick, what + ": 첫 틱");
            Assert.AreEqual(expected.LastTick, actual.LastTick, what + ": 끝 틱");
            Assert.AreEqual(expected.Star, actual.Star, what + ": 고양이");
            Assert.AreEqual(expected.Score, actual.Score, what + ": 점수");
        }

        // 다시 보기의 아래 띠의 윗가장자리 (화면의 픽셀)
        private static float BandTop()
        {
            var bar = (RectTransform)GameObject.Find(ReplayFrame + "/Bottom/Body/Bar").transform;
            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            return RectTransformUtility.WorldToScreenPoint(null, corners[2]).y;
        }

        private static float TopOf(string path)
        {
            var rect = (RectTransform)Find(path).transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return RectTransformUtility.WorldToScreenPoint(null, corners[2]).y;
        }

        private List<T> Collect<T>() where T : struct
        {
            var seen = new List<T>();
            Action<T> listen = seen.Add;
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe(listen);
            _forget.Add(() => bus.Unsubscribe(listen));
            return seen;
        }

        // 그 일이 낸 GC 할당의 수 (OnlineMatchTests 의 것과 같은 길)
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
    }
}
