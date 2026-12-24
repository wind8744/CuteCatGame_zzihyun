using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>
    /// 어제의 나 (허브 §9.2, §16.3): 기록한 입력이 같은 타수로 다시 들어가고, 사람의 톡에 맞춰 출발하고, 사람의 판을 바꾸지 않는다.
    /// 판은 그때그때 찾아서 만든다: 홀의 배치가 바뀌어도 이 테스트는 그대로다.
    /// </summary>
    public sealed class GhostPlayTests
    {
        private const float Frame = 1f / 60f;

        private FeelSettingsAsset _feel;
        private double _time;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            _time = 0.0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void Replay_OfARecordedRound_EndsWithTheSameStrokesAndHash([Values(1, 2, 4, 13, 22, 30)] int number, [Values(0, 2)] int wasted)
        {
            HolePlay play = Open(number);
            StrokeRecord[] round = FindRound(play, wasted, out ulong hash);

            GhostPlay ghost = GhostPlay.Create(play, round);
            Assert.IsNotNull(ghost);
            Assert.AreEqual(0, ghost.Session.Strokes, "사람이 치기 전에는 서 있다");
            for (int i = 0; i < round.Length; i++)
            {
                TapWeakly(play);
                while (play.Session.IsRolling || ghost.Session.IsRolling) Step(play, ghost);
            }

            Assert.IsTrue(ghost.Session.IsHoled);
            Assert.AreEqual(round.Length, ghost.Session.Strokes);
            Assert.AreEqual(hash, ghost.Session.Hash, "틱 하나까지 그때와 같다");
        }

        [Test]
        public void Follow_LeavesThePlayersRoundExactlyAsItWas()
        {
            HolePlay alone = Open(2);
            HolePlay followed = Open(2);
            GhostPlay ghost = GhostPlay.Create(followed, FindRound(followed, 1, out _));
            for (int i = 0; i < 3; i++)
            {
                TapWeakly(alone);
                TapWeakly(followed);
                while (alone.Session.IsRolling)
                {
                    alone.Advance(Frame);
                    Step(followed, ghost);
                }
            }

            Assert.AreEqual(alone.Session.Hash, followed.Session.Hash);
            Assert.AreEqual(alone.Session.Strokes, followed.Session.Strokes);
        }

        [Test]
        public void Follow_StartsEachTapWithThePlayers_AndSlowsWithThem()
        {
            HolePlay play = Open(2);
            GhostPlay ghost = GhostPlay.Create(play, FindRound(play, 2, out _));
            TapWeakly(play);
            Assert.AreEqual(0, ghost.Session.Strokes);
            Step(play, ghost);
            Assert.AreEqual(1, ghost.Session.Strokes);

            // 누르고 있으면 사람의 시간이 느리다. 고스트도 같은 틱에 있다.
            play.Press(Vector2.zero, _time += 0.2);
            bool wasSlow = false;
            while (play.Session.IsRolling && ghost.Session.IsRolling)
            {
                Assert.That(ghost.Session.Stroke.CurrentTick, Is.InRange(play.Session.Stroke.CurrentTick - 1, play.Session.Stroke.CurrentTick + 1));
                wasSlow |= play.TimeScale < 1f;
                Step(play, ghost);
            }

            Assert.IsTrue(wasSlow, "전제: 느려진 적이 있다");
        }

        [Test]
        public void Follow_WhenThePlayerTapsAgainEarly_JumpsToItsOwnNextTap()
        {
            HolePlay play = Open(2);
            StrokeRecord[] round = FindRound(play, 2, out ulong hash);
            GhostPlay ghost = GhostPlay.Create(play, round);

            // 고스트가 볼 틈 없이 다 쳤다
            for (int i = 0; i < round.Length; i++)
            {
                TapWeakly(play);
                while (play.Session.IsRolling) play.Advance(Frame);
            }

            ghost.Follow(play);
            Assert.AreEqual(round.Length, ghost.Session.Strokes);
            while (ghost.Session.IsRolling) Step(play, ghost);
            Assert.AreEqual(hash, ghost.Session.Hash);
        }

        [Test]
        public void Follow_AfterRestart_WaitsForTheFirstTapAgain()
        {
            HolePlay play = Open(2);
            GhostPlay ghost = GhostPlay.Create(play, FindRound(play, 1, out _));
            TapWeakly(play);
            for (int i = 0; i < 20; i++) Step(play, ghost);
            Assert.IsTrue(ghost.IsOut);

            play.Restart();
            Step(play, ghost);
            Assert.AreEqual(0, ghost.Session.Strokes);
            Assert.IsFalse(ghost.IsOut);
        }

        [Test]
        public void Follow_WhileSuspended_StandsStill()
        {
            HolePlay play = Open(2);
            GhostPlay ghost = GhostPlay.Create(play, FindRound(play, 0, out _));
            TapWeakly(play);
            for (int i = 0; i < 5; i++) Step(play, ghost);
            play.Suspend();
            int tick = ghost.Session.Stroke.CurrentTick;
            for (int i = 0; i < 30; i++) Step(play, ghost);
            Assert.AreEqual(tick, ghost.Session.Stroke.CurrentTick);
        }

        [Test]
        public void Create_FromARoundThatNoLongerGoesIn_IsNull()
        {
            HolePlay play = Open(2);
            StrokeRecord[] round = FindRound(play, 1, out _);

            // 규칙이나 배치가 바뀐 것처럼: 한 톡이 모자라거나, 남거나, 방이 다르다
            Assert.IsNull(GhostPlay.Create(play, new[] { round[0] }));
            Assert.IsNull(GhostPlay.Create(play, new[] { round[0], round[1], round[1] }));
            Assert.IsNull(GhostPlay.Create(play, Array.Empty<StrokeRecord>()));
            Assert.IsNull(GhostPlay.Create(play, new[] { round[0], new StrokeRecord(round[1].Shot, round[1].PounceTick + 100000, round[1].Pounce) }));
        }

        [Test]
        public void Book_WithAnotherStamp_HasNoGhost_AndTakesTheNextRound()
        {
            using (var bed = new ProgressBed())
            {
                bed.Ghosts.Offer(1, "0x1", ProgressBed.Round(2));
                Assert.IsNull(bed.Ghosts.Find(1, "0x2"), "배치나 수치가 다르면 조용히 버린다");
                Assert.IsFalse(bed.Ghosts.Offer(1, "0x1", ProgressBed.Round(3)), "더 나쁜 판은 덮지 않는다");
                Assert.IsTrue(bed.Ghosts.Offer(1, "0x1", ProgressBed.Round(1)));
                Assert.IsTrue(bed.Ghosts.Offer(1, "0x2", ProgressBed.Round(5)), "옛 배치의 기록과는 견주지 않는다");
                Assert.AreEqual(5, bed.Ghosts.Find(1, "0x2").Count);
                bed.Ghosts.Discard(1);
                Assert.IsNull(bed.Ghosts.Find(1, "0x2"));
            }
        }

        [Test]
        public void Book_KeepsItsOwnCopyOfTheRound()
        {
            HolePlay play = Open(2);
            FindRound(play, 1, out _);
            var session = new HoleSession(play.Field, play.Map);
            HoleReplay.Run(session, FindRound(play, 1, out _));
            using (var bed = new ProgressBed())
            {
                bed.Ghosts.Offer(2, "0x1", session.Records);
                session.Restart();
                bed.Saves.Save();
                bed.Open();
                Assert.IsNotNull(GhostPlay.Create(play, bed.Ghosts.Find(2, "0x1")), "저장을 다녀온 기록도 그대로 굴러간다");
            }
        }

        [Test]
        public void Follow_Always_DoesNotAllocate()
        {
            HolePlay play = Open(2);
            GhostPlay ghost = GhostPlay.Create(play, FindRound(play, 1, out _));
            TestDelegate frames = () =>
            {
                for (int i = 0; i < 60; i++) Step(play, ghost);
            };
            TapWeakly(play);
            frames();
            play.Restart();
            TapWeakly(play);

            Assert.That(frames, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void PullForward_IsTheSameTapFromTheOtherSide()
        {
            HolePlay sling = Open(2);
            HolePlay forward = Open(2);
            forward.IsPullForward = true;
            var pull = new Vector2(8f, -12f);
            Tap(sling, pull);
            Tap(forward, -pull);
            Assert.AreEqual(sling.Shot, forward.Shot);
            while (!sling.Session.Stroke.CanPounce && sling.Session.IsRolling) sling.Advance(Frame);
            while (!forward.Session.Stroke.CanPounce && forward.Session.IsRolling) forward.Advance(Frame);
            Assert.IsTrue(sling.Session.IsRolling, "전제: 덮칠 수 있다");
            Tap(sling, pull);
            Tap(forward, -pull);
            Assert.AreEqual(PounceKind.Bat, forward.Pounce.Kind);
            Assert.AreEqual(sling.Pounce.DirectionStep, forward.Pounce.DirectionStep);
        }

        private static void Step(HolePlay play, GhostPlay ghost)
        {
            play.Advance(Frame);
            ghost.Follow(play);
        }

        private HolePlay Open(int number)
        {
            string file = Directory.GetFiles(GolfPaths.HolesFolder, number.ToString("00") + "_*.txt")[0];
            return new HolePlay(HoleText.Parse(File.ReadAllText(file)), ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText)), _feel, false);
        }

        // 컵에 못 미치는 톡. 사람의 판은 끝나지 않는다.
        private void TapWeakly(HolePlay play)
        {
            Tap(play, new Vector2(0f, -7f));
        }

        private void Tap(HolePlay play, Vector2 pull)
        {
            play.Press(Vector2.zero, _time += 0.2);
            play.Move(pull, _time += 0.2);
            play.Release(pull, _time += 0.2);
        }

        // 약한 톡을 wasted 번 친 뒤, 톡과 덮치기를 훑어 넣는 길을 찾는다. 한 번에 안 되면 컵 쪽으로 다가가며 다시 찾는다.
        private static StrokeRecord[] FindRound(HolePlay play, int wasted, out ulong hash)
        {
            const int MostStrokes = 12;
            HoleData hole = play.Field.Hole;
            var session = new HoleSession(play.Field, play.Map);
            for (int i = 0; i < wasted; i++) Play(session, new StrokeRecord(ShotInput.FromAngle(1.0 + 2.5 * i, 2.0, play.Field.Tuning), 0, default));
            while (!session.IsHoled)
            {
                Assert.Less(session.Strokes, MostStrokes, "넣는 길을 못 찾았다");
                if (!TryFindLast(play, session, out StrokeRecord last))
                {
                    double angle = Math.Atan2(hole.CupY - session.BallY, hole.CupX - session.BallX) + session.Strokes;
                    last = new StrokeRecord(ShotInput.FromAngle(angle, 5.0, play.Field.Tuning), 0, default);
                }

                Play(session, last);
            }

            hash = session.Hash;
            return new List<StrokeRecord>(session.Records).ToArray();
        }

        private static bool TryFindLast(HolePlay play, HoleSession session, out StrokeRecord record)
        {
            const int Shots = 48;
            const int Bats = 24;
            const int TickStep = 6;
            var stroke = new Stroke(play.Field, play.Map);
            var track = new BallTrack();
            foreach (double range in new[] { 10.0, 7.5, 5.0 })
            {
                for (int i = 0; i < Shots; i++)
                {
                    ShotInput shot = ShotInput.FromAngle(i * 2.0 * Math.PI / Shots, range, play.Field.Tuning);
                    stroke.Begin(session.BallX, session.BallY, shot);
                    while (!stroke.IsOver)
                    {
                        stroke.Tick();
                        if (stroke.CurrentTick % TickStep != 0 || !stroke.CanPounce) continue;
                        for (int j = 0; j < Bats; j++)
                        {
                            PounceInput bat = PounceInput.BatAtAngle(j * 2.0 * Math.PI / Bats);
                            if (!stroke.TryPreviewPounce(bat, track) || track.End != BallEnd.Holed) continue;
                            record = new StrokeRecord(shot, stroke.CurrentTick, bat);
                            return true;
                        }
                    }
                }
            }

            record = default;
            return false;
        }

        private static void Play(HoleSession session, StrokeRecord record)
        {
            Assert.IsTrue(session.Tap(record.Shot));
            while (session.IsRolling)
            {
                Assert.IsTrue(HoleReplay.Feed(session, record));
                session.Tick();
            }
        }
    }
}
