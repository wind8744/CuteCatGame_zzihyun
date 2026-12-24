using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.Haptics;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 듣는 쪽 (소리, 진동, 중계, HUD 의 프레임, 그림) 을 진짜 Game 씬에서 가짜 경기 (FakeMatch, FakeFeed) 로 돌린다 (M2 S4a).
    /// 혼자 하는 경기에는 없는 모양을 본다: 내 고양이가 둘째 막는 자리, 내 팀이 1 번, 내가 판에 없는 턴, 보이는 세계만 먼저 끝난 때.
    /// 한 시험이 여러 가지를 보고, 어긋난 것을 모아 끝에 한 번에 알린다 (씬을 여는 값이 비싸다).
    /// </summary>
    public sealed class MatchFeedTests : SoundTestBase
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int MaxTicks = 60 * 600;

        // 전반의 기록 (완주, 초). 막판 (남은 10 초) 이 턴의 가운데에 온다.
        private const float ChallengeSeconds = 30f;

        // 확정된 세계가 보이는 세계보다 이만큼 뒤에 있다 (틱)
        private const int Behind = 8;

        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];
        private readonly List<string> _broken = new List<string>();
        private readonly List<CommentaryLine> _told = new List<CommentaryLine>();
        private FakeMatch _fake;
        private FakeFeed _feed;
        private PaintedMatchView _view;
        private Sprite _allyRing;
        private RecordingHaptics _hands;
        private EventBus _bus;
        private Commentator _commentator;
        private CommentaryDesk _desk;

        [SetUp]
        public void ForgetTheLastTest()
        {
            _broken.Clear();
            _told.Clear();
        }

        [UnityTest]
        public IEnumerator Listeners_WhenIBlockFromTheSecondSeatOnTeamOne_FollowMyCatAndMyTeam()
        {
            yield return OpenFake(2, 1, 0, false);
            World world = _fake.World;
            ExpectStreams(_feed);
            RunPrep();

            // 그림: 같은 편은 팀 번호가 아니라 내 팀과 같은가로 가른다
            Expect(Ring(1) == _allyRing && Ring(2) == _allyRing, "우리 편 (1 번 팀) 의 둘은 같은 편의 고리를 두른다");
            Expect(Ring(World.RunnerIndex) != _allyRing, "달리는 상대 (0 번 팀) 의 고리는 다르다");
            Expect(Arrow(2).enabled, "내 화살은 2 번 자리에 선다");
            Expect(!Arrow(1).enabled && !Arrow(World.RunnerIndex).enabled, "다른 자리에는 내 화살이 없다");

            // 진동과 소리: 내 고양이는 2 번이다
            Feel(Hit(1, World.RunnerIndex));
            Expect(_hands.Kinds.Count == 0, "같은 편 (1 번 자리) 의 밀치기에는 울리지 않는다");
            Feel(Hit(2, World.RunnerIndex));
            Expect(_hands.Kinds.Count == 1 && _hands.Kinds[0] == HapticKind.Medium, "내 (2 번 자리) 밀치기에 울린다");
            Heard.Clear();
            Feel(Make(SimEventType.ShoveStart, 1));
            Expect(!Heard.Contains("SFX_Charge_Build"), "남의 시동에는 모으는 소리가 없다");
            Feel(Make(SimEventType.ShoveStart, 2));
            Expect(Heard.Contains("SFX_Charge_Build"), "내 (2 번 자리) 시동에 모으는 소리가 난다");
            var ear = new MatchEar(_feed, Resources.FindObjectsOfTypeAll<AudioSetAsset>()[0]);
            Expect(ear.OfEvent(At(SimEventType.Whiff, 2, -1, world.GetCat(2))) == 1f, "내 일은 온전한 크기로 들린다");
            Expect(ear.OfEvent(At(SimEventType.Whiff, 1, -1, world.GetCat(1))) < 1f, "남의 일은 작게 들린다");

            // HUD 의 프레임: 모으는 게이지는 내 고양이의 것이다
            _inputs[2] = new SimInput { Shove = true };
            Run(world, SimTuning.Ticks(world.Tuning.ChargeMinHold));
            Show(2);
            MatchFrame frame = MatchReadout.Frame(_feed);
            Expect(frame.Charge > 0f, "모으는 게이지는 2 번 자리의 것이다");
            Expect(!frame.PlayerRuns, "우리 팀은 막는다");
            CatBody me = world.GetCat(2);
            Expect(frame.RunnerAway == new Vector2(world.Runner.X - me.X, world.Runner.Y - me.Y), "깃발 고양이까지의 거리는 내 자리에서 잰다");
            _inputs[2] = default;

            // 턴의 끝: 막아 냈다. 기쁜 편은 1 번 팀 (우리) 이다.
            Run(world, MaxTicks);
            Expect(world.Phase == TurnPhase.Done && !world.Record.Finished, "전제: 시간이 다 되어 막아 냈다");
            _fake.FirstRecord = world.Record;
            _fake.IsTurnOver = true;
            _feed.Enter(MatchStage.HalfEnd);
            Show(3);
            Expect(PoseOf(1) == CatAnimState.Happy && PoseOf(2) == CatAnimState.Happy, "막아 낸 우리 편이 기뻐한다");
            Expect(PoseOf(World.RunnerIndex) == CatAnimState.Sad, "못 들어온 상대는 시무룩하다");
            Expect(_view.ConfettiShown > 0, "우리 편이 기쁜 끝에는 색종이가 내린다");
            Expect(Heard.Contains("SFX_Match_Win"), "우리 편에게 좋은 끝의 소리");
            yield return null;
            Finish();
        }

        [UnityTest]
        public IEnumerator Listeners_WhenIAmNotOnTheBoard_HaveNoCatOfMine()
        {
            yield return OpenFake(MatchSeat.Absent, 0, 1, false);
            World world = _fake.World;
            _feed.Enter(MatchStage.Sweep);
            RunPrep();

            for (int i = 0; i < world.CatCount; i++) Expect(!Arrow(i).enabled, "내 화살이 없다: 자리 " + i);
            Expect(Ring(World.RunnerIndex) == _allyRing, "달리는 우리 편은 같은 편의 고리를 두른다");
            Expect(Ring(1) != _allyRing && Ring(2) != _allyRing, "막는 상대 둘의 고리는 다르다");

            // 시뮬레이션은 사건의 빈 자리 (치는 쪽이 없는 장치, 맞는 쪽이 없는 헛침) 를 −1 로 적는다. 그것이 내 일이 되지 않는다.
            SimEvent whiff = At(SimEventType.Whiff, 1, -1, world.GetCat(1));
            SimEvent bump = At(SimEventType.HazardBump, -1, 1, world.GetCat(1));
            _hands.Kinds.Clear();
            Feel(Hit(1, World.RunnerIndex));
            Feel(At(SimEventType.LungeStart, 1, -1, world.GetCat(1)));
            Feel(whiff);
            Feel(bump);
            Expect(_hands.Kinds.Count == 0, "내 고양이가 없으면 울리지 않는다: " + string.Join(",", _hands.Kinds));
            var ear = new MatchEar(_feed, Resources.FindObjectsOfTypeAll<AudioSetAsset>()[0]);
            Expect(ear.OfEvent(whiff) == ear.Others(whiff.Y) && ear.OfEvent(whiff) < 1f, "맞는 쪽이 없는 사건이 내 일의 크기로 들리지 않는다");
            Expect(ear.OfEvent(bump) == ear.Others(bump.Y) && ear.OfEvent(bump) < 1f, "치는 쪽이 없는 장치의 일이 내 일의 크기로 들리지 않는다");
            Expect(ear.Near(world.Runner.Y) == 1f, "귀는 화면이 따라가는 고양이 (달리는 우리 편) 의 자리에 있다");

            // 프레임마다 도는 것들이 내 고양이를 찾지 않는다
            Show(3);
            MatchFrame frame = MatchReadout.Frame(_feed);
            Expect(frame.Charge == 0f && frame.Cooldown == 0f && frame.ItemUses == 0 && !frame.IsItemReady, "내 손의 것 (모으기, 쿨다운, 소품) 은 비어 있다");
            Expect(frame.PlayerRuns, "우리 팀이 달린다");

            // 경기의 끝: 우리 편이 기록에 못 미쳤다. 진 쪽의 한 줄은 화면이 따라가던 고양이의 것이다.
            Run(world, MaxTicks);
            _fake.SecondRecord = world.Record;
            _fake.PlayerWon = false;
            _fake.IsTurnOver = true;
            _told.Clear();
            Heard.Clear();
            _feed.Enter(MatchStage.MatchEnd);
            _commentator.OnStageChanged();
            Show(3);
            Expect(_told.Count == 1 && _told[0].Kind == CommentaryKind.Lost && _told[0].Cat == World.RunnerIndex, "진 쪽의 한 줄은 판 위의 고양이를 가리킨다");
            Expect(Heard.Contains("SFX_Match_Lose"), "진 끝의 소리");
            Expect(PoseOf(World.RunnerIndex) == CatAnimState.Sad && PoseOf(1) == CatAnimState.Happy, "이긴 편 (1 번 팀) 이 기뻐한다");
            Expect(_view.ConfettiShown == 0, "남의 편이 기쁜 끝에는 색종이가 없다");
            Expect(MatchReadout.End(_fake).PlayerWon == false, "결과 카드가 받는 승패");
            yield return null;
            Finish();
        }

        [UnityTest]
        public IEnumerator Verdict_WhenOnlyTheShownWorldHasEnded_WaitsForTheConfirmedEnd()
        {
            yield return OpenFake(1, 1, 1, true);
            World shown = _fake.World;
            World confirmed = _fake.Confirmed;
            RunPrep();
            float rush = _feed.Feel.RushSeconds;
            int rushTick = SimTuning.Ticks(ChallengeSeconds - rush);

            // 막판의 금을 보이는 세계만 넘었다
            Run(shown, rushTick + Behind - shown.ClockTicks);
            Run(confirmed, rushTick - Behind - confirmed.ClockTicks);
            _fake.StageTime = ChallengeSeconds - rush;
            Expect(MatchClock.SecondsLeft(shown) <= rush && MatchClock.SecondsLeft(confirmed) > rush, "전제: 보이는 세계만 막판이다");
            Heard.Clear();
            _told.Clear();
            Show(2);
            _commentator.Tick(Frame);
            Expect(!Heard.Contains("SFX_Rush_Start"), "막판의 소리는 확정된 시계를 기다린다");
            Expect(!_told.Exists(line => line.Kind == CommentaryKind.Rush), "막판의 한 줄도 확정된 시계를 기다린다");
            Run(confirmed, Behind * 2);
            Show(2);
            _commentator.Tick(Frame);
            Expect(CountHeard("SFX_Rush_Start") == 1, "확정된 시계가 금을 넘으면 한 번 난다");
            Expect(_told.Exists(line => line.Kind == CommentaryKind.Rush), "그때 막판의 한 줄도 나온다");

            // 보이는 세계는 끝났고 확정은 아직이다
            Run(shown, MaxTicks);
            Run(confirmed, shown.ClockTicks - Behind - confirmed.ClockTicks);
            Expect(shown.Phase == TurnPhase.Done && confirmed.Phase != TurnPhase.Done, "전제: 보이는 세계만 끝났다");
            Heard.Clear();
            Show(5);
            for (int i = 0; i < shown.CatCount; i++)
            {
                Expect(PoseOf(i) != CatAnimState.Happy && PoseOf(i) != CatAnimState.Sad, "확정 전에는 끝난 자세가 없다: 자리 " + i);
            }

            Expect(_view.ConfettiShown == 0, "확정 전에는 색종이가 없다");
            Expect(_view.SparrowsHopping == 0, "확정 전에는 관중이 뛰지 않는다");
            Expect(MatchReadout.Frame(_feed).Verdict == RecordVerdict.None, "확정 전에는 HUD 의 판정이 없다");

            // 보이는 세계가 낸 판정의 사건은 느낌의 흐름으로만 온다
            Feel(Make(SimEventType.TimeUp, World.RunnerIndex));
            Feel(Make(SimEventType.Decided, World.RunnerIndex));
            Feel(Make(SimEventType.Finish, World.RunnerIndex));
            Show(2);
            foreach (string call in new[] { "SFX_Match_TimeUp", "SFX_Match_Broken", "SFX_Match_Finish", "SFX_Match_Win", "SFX_Match_Lose", "SFX_Confetti" })
            {
                Expect(!Heard.Contains(call), "확정 전에는 판정의 소리가 없다: " + call);
            }

            // 확정됐다: 판정은 이제 한 번 난다
            Run(confirmed, MaxTicks);
            _fake.SecondRecord = confirmed.Record;
            _fake.PlayerWon = true;
            _fake.IsTurnOver = true;
            _feed.SendRecord(Make(SimEventType.TimeUp, World.RunnerIndex));
            _feed.Enter(MatchStage.MatchEnd);
            Show(3);
            Expect(CountHeard("SFX_Match_TimeUp") == 1, "확정된 판정의 소리가 한 번 난다");
            Expect(Heard.Contains("SFX_Match_Win"), "이긴 끝의 소리");
            Expect(PoseOf(1) == CatAnimState.Happy && PoseOf(2) == CatAnimState.Happy, "지켜 낸 우리 편 (1 번 팀) 이 기뻐한다");
            Expect(PoseOf(World.RunnerIndex) == CatAnimState.Sad, "못 넘은 상대는 시무룩하다");
            Expect(_view.ConfettiShown > 0, "이기면 색종이가 내린다");
            Expect(_view.SparrowsHopping > 0, "턴의 끝에 관중이 뛴다");
            Expect(MatchReadout.Frame(_feed).Verdict == RecordVerdict.Held, "HUD 의 판정: 기록을 지켰다");
            yield return null;
            Finish();
        }

        [UnityTest]
        public IEnumerator SoloMatch_SendsBothStreams_ToTheRightListeners()
        {
            yield return BootToTitle();
            yield return TouchStart();
            ExpectStreams(Match);
            Assert.AreSame(Director, Match.State, "혼자 하는 경기의 창은 감독이다");
            Assert.AreSame(Director.World, Match.State.Confirmed, "혼자 하는 경기는 두 세계가 같은 것이다");
            int feel = 0;
            int record = 0;
            Match.FeelRaised += e => feel++;
            Match.RecordRaised += e => record++;
            yield return SkipTo(MatchStage.Run);
            Match.enabled = false;
            for (int i = 0; i < MaxFrames && feel == 0; i++) Match.Advance(Frame, new SimInput { MoveY = 1f, Shove = i % 30 < 2 });
            Assert.Greater(feel, 0, "전제: 사건이 났다");
            Assert.AreEqual(feel, record, "혼자 하는 경기에서는 느낌과 기록이 같은 사건이다");
            Finish();
        }

        // 진짜 씬을 열고, 듣는 쪽을 가짜 경기로 돌려 놓는다. 달리는 쪽은 늘 0 번 팀이다 (온라인의 세계처럼).
        private IEnumerator OpenFake(int playerCat, int playerTeam, int half, bool isSplit)
        {
            yield return OpenSoundMatch();
            MatchRunner real = Match;
            World like = Director.World;
            for (int i = 0; i < _inputs.Length; i++) _inputs[i] = default;

            // 자리는 혼자 하는 경기의 줄세우기와 일부러 다르게 앉힌다
            _fake = new FakeMatch(new[] { real.Player, real.Partner, real.EnemyRunner, real.EnemyMate })
            {
                PlayerCat = playerCat,
                FocusCat = playerCat >= 0 ? playerCat : World.RunnerIndex,
                PlayerTeam = playerTeam,
                Half = half,
                PlayerRunsFirst = (half == 0) == (playerTeam == 0),
                CheerLook = real.EnemyRunner.Look,
            };
            _fake.Seat(World.RunnerIndex, real.EnemyMate);
            _fake.Seat(1, real.Partner);
            _fake.Seat(2, real.Player);

            // 후반이면 전반의 기록이 있다: 내가 판에 없는 턴은 못 넘을 기록, 나머지는 완주한 기록
            if (half == 1)
            {
                _fake.FirstRecord = playerCat >= 0
                    ? new TurnRecord(true, SimTuning.Ticks(ChallengeSeconds), 1f)
                    : new TurnRecord(false, like.LimitTicks, 0.9f);
            }

            _fake.World = NewWorld(like);
            _fake.Confirmed = isSplit ? NewWorld(like) : _fake.World;

            _feed = new GameObject("FakeFeed").AddComponent<FakeFeed>();
            _feed.Match = _fake;
            _feed.Screen = real;
            Point<MatchAudio>();
            Point<MatchHaptics>();
            Point<MatchCommentary>();
            _hands = new RecordingHaptics();
            typeof(MatchHaptics).GetField("_haptics", Hidden).SetValue(
                Object.FindAnyObjectByType<MatchHaptics>(), new PacedHaptics(_hands, Services.Get<DeviceSettings>(), 0f));
            _view = Object.FindAnyObjectByType<PaintedMatchView>();
            _allyRing = _view.GetCat(Director.PlayerCat).Ring.sprite;
            _view.Build(_fake, _fake);
            _bus = Services.Get<EventBus>();
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            _desk = new CommentaryDesk(set, new CommentaryBags(1), line =>
            {
                _told.Add(line);
                return 2f;
            });
            _commentator = new Commentator(_fake, set, _desk, real.Feel.RushSeconds);
            Listen();

            // 경기가 하는 차례대로: 새 경기, 새 턴의 그림, 구간
            _feed.Begin();
            _view.BeginTurn(_fake);
            _feed.Enter(MatchStage.Lineup);
        }

        private World NewWorld(World like)
        {
            var world = new World(like.Tuning, like.Course, like.Items, like.Hazards);
            var blockers = new CatSpec[World.MaxBlockers];
            blockers[0] = like.GetCat(1).Spec;
            blockers[1] = like.GetCat(2).Spec;
            world.Begin(like.Runner.Spec, blockers, 2, 0);
            if (_fake.Half == 1) world.SetChallenge(_fake.FirstRecord);
            return world;
        }

        private void Point<T>() where T : MonoBehaviour
        {
            T listener = Object.FindAnyObjectByType<T>();
            listener.enabled = false;
            typeof(T).GetField("_match", Hidden).SetValue(listener, _feed);
            listener.enabled = true;
        }

        // 준비 (3-2-1) 를 지나 달리기 시작까지
        private void RunPrep()
        {
            _feed.Enter(MatchStage.Prep);
            for (int i = 0; i < MaxTicks && _fake.World.Phase == TurnPhase.Prep; i++) Run(_fake.World, 1);
            for (int i = 0; i < MaxTicks && _fake.Confirmed.Phase == TurnPhase.Prep; i++) Run(_fake.Confirmed, 1);
            _feed.Enter(MatchStage.Run);
            Show(2);
        }

        private void Run(World world, int ticks)
        {
            for (int i = 0; i < ticks && world.Phase != TurnPhase.Done; i++) world.Step(_inputs);
        }

        // 화면의 프레임: 경기가 하듯 그리고, 나아갔다고 알리고, HUD 에 프레임을 낸다
        private void Show(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _view.Render(_fake, Frame);
                _feed.Advance(Frame);
                _bus.Publish(MatchReadout.Frame(_feed));
            }
        }

        // 느낌의 사건: 경기가 하듯 그림에 먼저 건네고 듣는 쪽에 낸다
        private void Feel(SimEvent e)
        {
            _view.OnSimEvent(e);
            _feed.SendFeel(e);
        }

        private SimEvent Hit(int actor, int target)
        {
            return At(SimEventType.Hit, actor, target, _fake.World.GetCat(target));
        }

        private static SimEvent At(SimEventType type, int actor, int target, CatBody where)
        {
            return new SimEvent { Type = type, Actor = actor, Target = target, X = where.X, Y = where.Y, Value = 1f };
        }

        private Sprite Ring(int cat)
        {
            return _view.GetCat(cat).Ring.sprite;
        }

        private SpriteRenderer Arrow(int cat)
        {
            return _view.GetCat(cat).transform.Find("Arrow").GetComponent<SpriteRenderer>();
        }

        private CatAnimState PoseOf(int cat)
        {
            return _view.GetCat(cat).Animator.State;
        }

        // 느낌은 소리와 진동이, 기록은 중계와 판정의 소리가 듣는다
        private void ExpectStreams(MatchFeed feed)
        {
            List<Type> feel = ListenersOf(feed, nameof(MatchFeed.FeelRaised));
            List<Type> record = ListenersOf(feed, nameof(MatchFeed.RecordRaised));
            Expect(feel.Contains(typeof(MatchAudio)) && feel.Contains(typeof(MatchHaptics)), "소리와 진동은 느낌의 흐름을 듣는다");
            Expect(!feel.Contains(typeof(MatchCommentary)), "중계는 느낌의 흐름을 듣지 않는다");
            Expect(record.Contains(typeof(MatchCommentary)), "중계는 기록의 흐름을 듣는다");
            Expect(record.Contains(typeof(MatchAudio)), "판정의 소리는 기록의 흐름을 듣는다");
            Expect(!record.Contains(typeof(MatchHaptics)), "진동은 기록의 흐름을 듣지 않는다");
        }

        private static List<Type> ListenersOf(MatchFeed feed, string eventName)
        {
            var types = new List<Type>();
            var handlers = (Delegate)typeof(MatchFeed).GetField(eventName, Hidden).GetValue(feed);
            if (handlers == null) return types;
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                if (handler.Target != null) types.Add(handler.Target.GetType());
            }

            return types;
        }

        private void Expect(bool isRight, string what)
        {
            if (!isRight) _broken.Add(what);
        }

        private void Finish()
        {
            CollectionAssert.IsEmpty(_broken, "어긋난 것");
        }
    }
}
