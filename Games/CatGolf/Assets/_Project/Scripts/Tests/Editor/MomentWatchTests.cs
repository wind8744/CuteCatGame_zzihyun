using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>연출이 듣는 일들의 차례, 그리고 연출이 결과를 바꾸지 않는 것 (허브 §12).</summary>
    public sealed class MomentWatchTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Vector2 LongPull = new Vector2(16.5f, -14f);
        private static readonly Vector2 StraightPull = new Vector2(0f, -20f);
        private static readonly Vector2 BatPull = new Vector2(-9f, 3f);

        private FeelSettingsAsset _feel;
        private FeelSettingsAsset _still;
        private double _time;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            _still = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            var serialized = new UnityEditor.SerializedObject(_still);
            serialized.FindProperty("_hitStopTime").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _time = 0.0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
            Object.DestroyImmediate(_still);
        }

        [Test]
        public void Step_ThroughAPounce_TellsEachMomentOnceInOrder()
        {
            HolePlay play = Open(2, _feel);
            List<GolfMoment> told = PlayWithPounce(play, BatPull);
            MomentKind[] kinds = told.Select(moment => moment.Kind).Where(kind => kind != MomentKind.AimTicked && kind != MomentKind.WallBounced).ToArray();
            CollectionAssert.AreEqual(new[] { MomentKind.Tapped, MomentKind.PounceReady, MomentKind.Leaped, MomentKind.BallHit }, kinds.Take(4));
            Assert.AreEqual(1, kinds.Count(kind => kind == MomentKind.PounceReady));
            Assert.IsTrue(kinds.Last() == MomentKind.Stopped || kinds.Last() == MomentKind.Holed);
        }

        // 티에서 곧장 위로 치는 방에 장치 하나씩 (허브 §7, §12)
        [TestCase("water rect -5 7 5 9", new[] { MomentKind.Splashed })]
        [TestCase("sand rect -5 7 5 9", new[] { MomentKind.SandEntered })]
        [TestCase("nabi 0 8 0.8 0 6", new[] { MomentKind.NabiBatted })]
        [TestCase("sand rect -5 7 5 9 / kkami 0 7.6 0.8 0 6", new[] { MomentKind.SandEntered, MomentKind.KkamiPushed })]
        [TestCase("wall high -6.8 9 6.8 9 / tele 0 7 4 11 90", new[] { MomentKind.BoxEntered, MomentKind.BoxLeft, MomentKind.CatBoxed, MomentKind.CatUnboxed })]
        [TestCase("nip circle 0 5 0.7", new[] { MomentKind.CatnipStepped })]
        [TestCase("sun rect -5 5 5 8", new[] { MomentKind.SunNapped })]
        [TestCase("mochi 0 8 0.8", new[] { MomentKind.BellyEntered, MomentKind.BellyLeft })]
        public void Step_ThroughAGimmick_TellsItOnceInOrder(string gimmick, MomentKind[] expected)
        {
            HoleData hole = HoleText.Parse("size 14 16 / par 2 / tee 0 2 / cup -6.4 15.4 / wall high -6.8 0.4 6.8 0.4 6.8 15.8 -6.8 15.8 close / " + gimmick);
            var play = new HolePlay(hole, Tuning(), _feel, false);
            var watch = new MomentWatch(play);
            var told = new List<GolfMoment>();
            watch.Happened += told.Add;
            Tap(play, StraightPull);
            for (watch.Step(); play.Session.IsRolling; watch.Step()) play.Advance(Frame);

            CollectionAssert.AreEqual(expected, told.Select(moment => moment.Kind).Where(kind => expected.Contains(kind)));
            Assert.AreEqual(expected[0] == MomentKind.Splashed ? 0 : 1, told.Count(moment => moment.Kind == MomentKind.Stopped));

            var replay = new HoleSession(play.Field, new WalkMap(play.Field));
            foreach (StrokeRecord record in play.Session.Records) Replay(replay, record);
            Assert.AreEqual(play.Session.Hash, replay.Hash, "연출이 결과를 바꾸지 않는다");
        }

        [Test]
        public void Step_ForACatch_TellsCaught()
        {
            List<GolfMoment> told = PlayWithPounce(Open(2, _feel), Vector2.zero);
            Assert.AreEqual(1, told.Count(moment => moment.Kind == MomentKind.BallCaught));
            Assert.AreEqual(0, told.Count(moment => moment.Kind == MomentKind.BallHit));
        }

        [Test]
        public void Step_WhileAiming_TicksAtEveryTenth()
        {
            HolePlay play = Open(1, _feel);
            var watch = new MomentWatch(play);
            int ticks = 0;
            watch.Happened += moment => ticks += moment.Kind == MomentKind.AimTicked ? 1 : 0;
            play.Press(Vector2.zero, _time);
            watch.Step();
            Assert.AreEqual(0, ticks);
            for (float length = 0f; length <= 24f; length += 0.25f)
            {
                play.Move(new Vector2(0f, -length), _time += 0.02);
                watch.Step();
            }

            Assert.That(ticks, Is.InRange(10, 11));
        }

        [Test]
        public void Restart_TellsHowManyStrokesWereThrownAway()
        {
            HolePlay play = Open(2, _feel);
            var watch = new MomentWatch(play);
            var told = new List<GolfMoment>();
            watch.Happened += told.Add;
            Tap(play, LongPull);
            play.Advance(Frame);
            watch.Step();
            told.Clear();
            play.Restart();
            watch.Step();

            Assert.AreEqual(MomentKind.Restarted, told.Single().Kind);
            Assert.AreEqual(1f, told.Single().Power);
        }

        [Test]
        public void HitStop_HoldsTheScreenButNotTheResult()
        {
            HolePlay stopped = Open(2, _feel);
            HolePlay still = Open(2, _still);
            float with = SecondsWithBat(stopped, Frame);
            float without = SecondsWithBat(still, Frame);

            Assert.AreEqual(still.Session.Hash, stopped.Session.Hash);
            Assert.AreEqual(_feel.HitStopTime, with - without, 2f * Frame);
        }

        [Test]
        public void Watching_AndFrameLength_ChangeNothing()
        {
            HolePlay watched = Open(2, _feel);
            PlayWithPounce(watched, BatPull);
            var replay = new HoleSession(watched.Field, new WalkMap(watched.Field));
            foreach (StrokeRecord record in watched.Session.Records) Replay(replay, record);

            Assert.AreEqual(watched.Session.Hash, replay.Hash);
        }

        private static void Replay(HoleSession session, StrokeRecord record)
        {
            session.Tap(record.Shot);
            while (session.IsRolling)
            {
                if (session.Stroke.CurrentTick == record.PounceTick) session.TryPounce(record.Pounce);
                session.Tick();
            }
        }

        private static HolePlay Open(int number, FeelSettingsAsset feel)
        {
            string file = Directory.GetFiles(GolfPaths.HolesFolder, number.ToString("00") + "_*.txt")[0];
            return new HolePlay(HoleText.Parse(File.ReadAllText(file)), Tuning(), feel, false);
        }

        private static ShotTuning Tuning()
        {
            return ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
        }

        private List<GolfMoment> PlayWithPounce(HolePlay play, Vector2 pull)
        {
            var watch = new MomentWatch(play);
            var told = new List<GolfMoment>();
            watch.Happened += told.Add;
            Tap(play, LongPull);
            watch.Step();
            HoldUntilReady(play, watch);
            Release(play, pull);
            watch.Step();
            while (play.Session.IsRolling)
            {
                play.Advance(Frame);
                PlayPose.Read(play);
                watch.Step();
            }

            return told;
        }

        private float SecondsWithBat(HolePlay play, float frame)
        {
            Tap(play, LongPull);
            HoldUntilReady(play, null);
            Release(play, BatPull);
            float seconds = 0f;
            for (; play.Session.IsRolling; seconds += frame) play.Advance(frame);
            return seconds;
        }

        private void HoldUntilReady(HolePlay play, MomentWatch watch)
        {
            play.Press(Vector2.zero, _time += 0.2);
            while (!play.HasPounceTrack)
            {
                play.Advance(Frame);
                watch?.Step();
            }
        }

        private void Release(HolePlay play, Vector2 pull)
        {
            play.Move(pull, _time += 0.2);
            play.Release(pull, _time += 0.2);
        }

        private void Tap(HolePlay play, Vector2 pull)
        {
            play.Press(Vector2.zero, _time += 0.2);
            play.Move(pull, _time += 0.2);
            play.Release(pull, _time += 0.2);
        }
    }
}
