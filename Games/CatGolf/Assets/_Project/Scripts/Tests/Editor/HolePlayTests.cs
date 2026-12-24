using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>한 홀의 진행: 화면의 시간과 틱, 느린 시간, 두 틱 사이를 잇기, 지난번 길 (허브 §6.3, §6.4, §12).</summary>
    public sealed class HolePlayTests
    {
        private const float Frame = 1f / 60f;

        // 두 번째 홀의 옆 벽으로 길게: 고양이가 한참 닿을 수 있다. 덮치지 않으면 들어가지 않는다.
        private static readonly Vector2 LongPull = new Vector2(16.5f, -14f);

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
        public void Advance_AnyFrameLength_GivesTheSameRoll()
        {
            HolePlay smooth = Open(2);
            HolePlay rough = Open(2);
            Tap(smooth, LongPull);
            Tap(rough, LongPull);
            while (smooth.Session.IsRolling) smooth.Advance(1f / 120f);
            while (rough.Session.IsRolling) rough.Advance(0.07f);

            Assert.AreEqual(smooth.Session.Hash, rough.Session.Hash);
            Assert.AreEqual(smooth.Session.Stroke.LastTick, rough.Session.Stroke.LastTick);
        }

        [Test]
        public void Hold_InReach_IsSlowForAsLongAsItIsHeld()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            float slow = 0f;
            while (play.Session.IsRolling)
            {
                bool isInReach = play.Session.Stroke.IsAimingPounce;
                Assert.AreEqual(isInReach ? _feel.HoldScale : 1f, play.TimeScale);
                if (isInReach) slow += Frame;
                play.Advance(Frame);
            }

            Assert.Greater(slow, 1f, "전제: 한참 닿아 있었다");
            Assert.IsFalse(play.IsHeld, "누른 채 공이 서면 그 손가락은 끝난다");
            Assert.IsFalse(play.Session.Stroke.HasPounced);
        }

        [Test]
        public void Pull_WhileHeld_IsSlowerUntilTheFingerLifts()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            while (!play.Session.Stroke.IsAimingPounce) play.Advance(Frame);
            Assert.AreEqual(_feel.HoldScale, play.TimeScale);

            play.Move(new Vector2(-9f, 3f), _time += 0.1);
            Assert.AreEqual(_feel.PullScale, play.TimeScale);
            play.Move(Vector2.zero, _time += 0.1);
            Assert.AreEqual(PounceKind.Catch, play.Pounce.Kind);
            Assert.AreEqual(_feel.PullScale, play.TimeScale, "당김의 문턱을 오가도 빠르기가 떨리지 않는다");

            play.Drop();
            play.Press(Vector2.zero, _time += 0.1);
            Assert.AreEqual(_feel.HoldScale, play.TimeScale, "새로 누르면 처음부터다");
        }

        [Test]
        public void Pull_BeforeInReach_IsSlowerFromTheFirstReach()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            play.Move(new Vector2(-9f, 3f), _time += 0.1);
            Assert.AreEqual(1f, play.TimeScale, "아직 안 닿으면 제 빠르기다");
            while (!play.Session.Stroke.IsAimingPounce) play.Advance(Frame);

            Assert.AreEqual(_feel.PullScale, play.TimeScale);
        }

        [Test]
        public void AutoSlow_HappensOnceAndOnlyWhenOn()
        {
            Assert.AreEqual(_feel.AutoTime, SlowSeconds(Open(2), LongPull), 2f * Frame);
            HolePlay off = Open(2);
            off.IsAutoSlowOn = false;
            Assert.AreEqual(0f, SlowSeconds(off, LongPull));
        }

        // 나비가 옆방 쪽으로 보내면 고양이는 다시 쫓아가 닿는다. 처음의 느린 때는 나비에게 가는 동안 끝났다.
        [Test]
        public void AutoSlow_AfterANeighbour_HappensOnceMoreAndNoMore()
        {
            int again = 0;
            foreach (string room in new[] { "nabi 0 8 0.8 0 6", "kkami 0 8 0.9 0 6", "mochi 0 8.6 0.75", "tele 0 8 -2.6 2 90", "nabi 0 8 0.8 0 6 / nabi 3 8 0.8 180 6 / mochi 0 11 0.75" })
            {
                for (float side = -4f; side <= 4f; side += 0.5f)
                {
                    int slows = CountSlows(OpenRoom(room), new Vector2(side, -20f), true, out bool hasMet);
                    Assert.LessOrEqual(slows, hasMet ? 2 : 1, room + " " + side);
                    if (slows == 2) again++;
                    Assert.AreEqual(0, CountSlows(OpenRoom(room), new Vector2(side, -20f), false, out _));
                }
            }

            Assert.Greater(again, 0, "이웃을 거친 뒤 한 번 더 느려진 판이 있다");
        }

        [Test]
        public void AutoSlow_WithoutANeighbour_HappensOnceHoweverOftenItIsReached()
        {
            for (float side = -16f; side <= 16f; side += 2f) Assert.LessOrEqual(CountSlows(OpenRoom(string.Empty), new Vector2(side, -14f), true, out _), 1);
        }

        // 더 느리게는 화면의 시간만 늘린다. 같은 입력이면 켜든 끄든 같은 판이다.
        [Test]
        public void Slower_WithTheSameInput_IsLongerButTheSameRound()
        {
            float plain = PulledSeconds(false, out ulong plainHash);
            float slower = PulledSeconds(true, out ulong slowerHash);
            Assert.AreEqual(plainHash, slowerHash);
            Assert.Greater(slower, plain * 1.5f);
        }

        /// <summary>
        /// 손이 두 배로 느린 사람이 더 느리게를 켜면 넣는 만큼이 그대로다 (M1 §4). 놓을 때를 화면의 시간(초)으로 어긋나게 해서 덮친다.
        /// 어긋남은 사람 흉내 봇의 것(BotNoise.Human)이 당기는 동안의 느린 시간에서 난 것으로 본다.
        /// </summary>
        [Test]
        public void Slower_WithTwiceTheTimingError_HolesAsOften()
        {
            const int Tries = 25;
            const float Spread = 2.2f;
            float error = (float)CatGames.CatGolf.Bots.BotNoise.Human.Time / _feel.PullScale;
            int plain = 0;
            int clumsy = 0;
            int slower = 0;

            // 홀마다 실행기의 trace 가 찾은 톡 (방향, 세기)
            var taps = new[] { (2, 140.0, 10.4), (3, 125.0, 9.3), (5, 148.0, 8.8), (12, 86.0, 10.4), (19, 118.0, 10.4), (24, 43.0, 10.8) };
            foreach ((int number, double degrees, double range) in taps)
            {
                HolePlay play = Open(number);
                StrokeRecord route = FindAce(play, degrees, range);
                for (int i = 0; i < Tries; i++)
                {
                    float late = error * Spread * (2f * i / (Tries - 1) - 1f);
                    if (HolesWith(play, route, late, false)) plain++;
                    if (HolesWith(play, route, 2f * late, false)) clumsy++;
                    if (HolesWith(play, route, 2f * late, true)) slower++;
                }
            }

            TestContext.WriteLine("그대로 " + plain + ", 때 오차 두 배 " + clumsy + ", 두 배에 더 느리게 " + slower + " / " + taps.Length * Tries);
            Assert.Less(clumsy, plain, "전제: 때가 어긋나면 덜 들어간다");
            Assert.That(slower, Is.InRange(plain - 6, plain + 6));
        }

        [Test]
        public void AutoSlow_ForAWeakTapOrABallGoingIn_DoesNotHappen()
        {
            Assert.AreEqual(0f, SlowSeconds(Open(2), new Vector2(0f, -8f)));

            HolePlay play = Open(1);
            HoleData hole = play.Field.Hole;
            var toCup = new Vector2((float)(hole.CupX - hole.TeeX), (float)(hole.CupY - hole.TeeY));
            for (float length = 12f; length < 24f && !play.Session.IsHoled; length += 0.5f)
            {
                play.Restart();
                float slow = SlowSeconds(play, -toCup.normalized * length);
                if (play.Session.IsHoled) Assert.AreEqual(0f, slow);
            }

            Assert.IsTrue(play.Session.IsHoled);
        }

        [Test]
        public void Pose_WhileSlow_MovesEveryFrame()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            while (!play.Session.Stroke.IsAimingPounce) play.Advance(Frame);

            Vector2 last = PlayPose.Read(play).Ball;
            float least = float.MaxValue;
            float most = 0f;
            for (int i = 0; i < 60 && play.TimeScale < 1f; i++)
            {
                play.Advance(Frame);
                Vector2 ball = PlayPose.Read(play).Ball;
                float step = Vector2.Distance(last, ball);
                least = Mathf.Min(least, step);
                most = Mathf.Max(most, step);
                last = ball;
            }

            Assert.Greater(least, 0f, "느린 동안에도 프레임마다 움직인다");
            Assert.Less(most, 3f * least, "뚝뚝 끊기지 않는다");
        }

        [Test]
        public void Release_OfAPounce_GoesWhereTheArrowWas()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            while (!play.HasPounceTrack) play.Advance(Frame);
            play.Move(new Vector2(-9f, 3f), _time += 0.2);
            Assert.AreEqual(PounceKind.Bat, play.Pounce.Kind);
            Assert.IsTrue(play.HasPounceTrack);
            BallState end = play.PounceTrack[play.PounceTrack.LastTick];
            play.Release(new Vector2(-9f, 3f), _time += 0.2);
            while (play.Session.IsRolling) play.Advance(Frame);

            Assert.AreEqual(end.X, play.Session.BallX);
            Assert.AreEqual(end.Y, play.Session.BallY);
        }

        [Test]
        public void Trail_AfterRestart_IsTheFirstStrokeOfTheLastTry()
        {
            HolePlay play = Open(2);
            Tap(play, new Vector2(0f, -8f));
            Finish(play);
            int first = play.Trail.Count;
            Tap(play, new Vector2(3f, -5f));
            Finish(play);
            Assert.AreNotEqual(first, play.Trail.Count);
            play.Restart();

            Assert.AreEqual(first, play.Trail.Count);
            Assert.AreEqual((float)play.Field.Hole.TeeX, play.Trail[0].x, 1e-5f);
        }

        [Test]
        public void Restart_WhileRolling_KeepsThePathSoFar()
        {
            HolePlay play = Open(2);
            Tap(play, LongPull);
            for (int i = 0; i < 20; i++) play.Advance(Frame);
            int tick = play.Session.Stroke.CurrentTick;
            play.Restart();

            Assert.AreEqual(tick + 1, play.Trail.Count);
            Assert.IsTrue(play.Session.CanTap);
        }

        [Test]
        public void Playing_AfterOpening_AllocatesNothing()
        {
            HolePlay play = Open(2);
            TestDelegate strokes = () =>
            {
                play.Restart();
                Tap(play, LongPull);
                play.Press(Vector2.zero, _time);
                play.Move(new Vector2(5f, 5f), _time);
                while (play.Session.IsRolling)
                {
                    play.Advance(Frame);
                    PlayPose.Read(play);
                }
            };

            // 처음 한 번은 코드를 준비하느라 할당한다
            strokes();
            Assert.That(strokes, Is.Not.AllocatingGCMemory());
        }

        private static HolePlay Open(int number, FeelSettingsAsset feel)
        {
            string file = Directory.GetFiles(GolfPaths.HolesFolder, number.ToString("00") + "_*.txt")[0];
            ShotTuning tuning = ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
            return new HolePlay(HoleText.Parse(File.ReadAllText(file)), tuning, feel, false);
        }

        // 그 톡에서 한 타로 넣는 덮치기: 이어서 넣을 수 있는 때가 가장 긴 방향의 한가운데
        private static StrokeRecord FindAce(HolePlay play, double degrees, double range)
        {
            const int Bats = 72;
            ShotInput shot = ShotInput.FromAngle(degrees * Math.PI / 180.0, range, play.Field.Tuning);
            var stroke = new Stroke(play.Field, play.Map);
            var track = new BallTrack();
            int most = 0;
            StrokeRecord best = default;
            for (int i = 0; i < Bats; i++)
            {
                PounceInput bat = PounceInput.BatAtAngle(i * 2.0 * Math.PI / Bats);
                stroke.Begin(play.Session.BallX, play.Session.BallY, shot);
                int good = 0;
                while (!stroke.IsOver)
                {
                    stroke.Tick();
                    bool isIn = stroke.CanPounce && stroke.TryPreviewPounce(bat, track) && track.End == BallEnd.Holed;
                    good = isIn ? good + 1 : 0;
                    if (good <= most) continue;
                    most = good;
                    best = new StrokeRecord(shot, stroke.CurrentTick - good / 2, bat);
                }
            }

            if (most > 0) return best;
            throw new InvalidOperationException("한 타 길이 없다: 컵 " + play.Field.Hole.CupX + ", " + play.Field.Hole.CupY);
        }

        // 그 톡을 치고, 일찍 눌러 당긴 채 기다렸다가 놓는다. 놓을 때는 화면의 시간으로 late 초 어긋난다.
        private bool HolesWith(HolePlay play, StrokeRecord route, float late, bool isSlower)
        {
            play.IsAutoSlowOn = false;
            play.IsSlowerOn = isSlower;
            float right = SecondsUntil(play, route, float.MaxValue);
            SecondsUntil(play, route, right + late);
            play.Release(PullOf(route), _time += 1.0);
            while (play.Session.IsRolling) play.Advance(Frame);
            return play.Session.IsHoled;
        }

        // 기록된 때나 seconds 가 될 때까지 당긴 채 굴리고, 톡에서 그때까지의 화면의 시간을 돌려준다
        private float SecondsUntil(HolePlay play, StrokeRecord route, float seconds)
        {
            const float Step = 1f / 240f;
            play.Restart();
            play.Session.Tap(route.Shot);
            play.Press(Vector2.zero, _time += 1.0);
            play.Move(PullOf(route), _time += 1.0);
            bool isTimed = seconds < float.MaxValue;
            float passed = 0f;
            while (play.Session.IsRolling && (isTimed ? passed < seconds : play.Session.Stroke.CurrentTick < route.PounceTick))
            {
                play.Advance(Step);
                passed += Step;
            }

            return passed;
        }

        // 치는 쪽의 반대로 당긴다
        private static Vector2 PullOf(StrokeRecord route)
        {
            const float Length = 12f;
            route.Pounce.GetDirection(out double x, out double y);
            return -new Vector2((float)x, (float)y) * Length;
        }

        private HolePlay Open(int number)
        {
            return Open(number, _feel);
        }

        private void Tap(HolePlay play, Vector2 pull)
        {
            play.Press(Vector2.zero, _time += 0.2);
            play.Move(pull, _time += 0.2);
            play.Release(pull, _time += 0.2);
        }

        // 컵을 구석에 치운 넓은 방
        private HolePlay OpenRoom(string parts)
        {
            HoleData hole = HoleText.Parse("size 9 14 / par 2 / tee 0 2 / cup -3.2 12.8 / wall high -3.8 0.4 3.8 0.4 3.8 13.4 -3.8 13.4 close / " + parts);
            return new HolePlay(hole, AssetDatabase.LoadAssetAtPath<ShotTuningAsset>(GolfPaths.ShotTuning).ToTuning(), _feel, false);
        }

        // 저절로 느려진 때를 센다. 느린 채 닿지 않게 되었다 남은 시간이 이어지는 것은 새로 느려진 것이 아니다: 쓴 시간으로 센다.
        private int CountSlows(HolePlay play, Vector2 pull, bool isOn, out bool hasMet)
        {
            const BallTouch Neighbours = BallTouch.Mochi | BallTouch.Nabi | BallTouch.Kkami | BallTouch.Box;
            play.IsAutoSlowOn = isOn;
            float slow = SlowSeconds(play, pull);
            hasMet = false;
            for (int tick = 0; tick <= play.Session.Stroke.LastTick; tick++) hasMet |= (play.Session.Stroke.BallAt(tick).Touch & Neighbours) != 0;
            return Mathf.CeilToInt((slow - 2f * Frame) / _feel.AutoTime);
        }

        private static void Finish(HolePlay play)
        {
            while (play.Session.IsRolling) play.Advance(Frame);
        }

        // 닿는 동안 당기고 있다가 정해진 틱에 놓는다
        private float PulledSeconds(bool isSlower, out ulong hash)
        {
            const int HeldTicks = 30;
            HolePlay play = Open(2);
            play.IsSlowerOn = isSlower;
            Tap(play, LongPull);
            play.Press(Vector2.zero, _time);
            play.Move(new Vector2(0f, -12f), _time);
            float seconds = 0f;
            while (!play.Session.Stroke.IsAimingPounce) play.Advance(Frame);
            int until = play.Session.Stroke.CurrentTick + HeldTicks;
            Assert.AreEqual(isSlower ? _feel.SlowerPullScale : _feel.PullScale, play.TimeScale);
            while (play.Session.Stroke.CurrentTick < until)
            {
                play.Advance(Frame * 0.1f);
                seconds += Frame * 0.1f;
            }

            play.Release(new Vector2(0f, -12f), _time);
            Assert.IsTrue(play.Session.Stroke.HasPounced);
            Finish(play);
            hash = play.Session.Hash;
            return seconds;
        }

        private float SlowSeconds(HolePlay play, Vector2 pull)
        {
            Tap(play, pull);
            float slow = 0f;
            while (play.Session.IsRolling)
            {
                if (play.TimeScale < 1f) slow += Frame;
                play.Advance(Frame);
            }

            return slow;
        }
    }
}
