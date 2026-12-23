#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.CatGolf.View;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>진짜 고양이와 거실의 화면: 여섯 화면비의 자리, 얼굴을 가리지 않는 공, 안내 손, 결과 띠와 소리의 차례, 연출이 바꾸지 않는 결과, 할당 (허브 §11, §12).</summary>
    public sealed class HoleScreenTests : HoleSceneTestBase
    {
        private const double LongDegrees = 140.0;
        private const double LongRange = 10.4;
        private const float PounceLength = 12f;
        private const int Tries = 10;
        private const float WideEnough = 15f;

        private PhoneScreen _screen;

        [TearDown]
        public void ReleaseScreen()
        {
            _screen?.Release();
            _screen = null;
        }

        [UnityTest]
        public IEnumerator Hud_OnSixScreens_NeverCoversTheHole([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            yield return LoadHole(1);
            _screen = PhoneScreen.Of(size.x, size.y);
            _screen.Attach();
            yield return null;
            _screen.Fit();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return null;
                Rect hole = ScreenRectOf(HoleFraming.BoundsOf(Play.Field.Hole));
                Assert.GreaterOrEqual(hole.xMin, -1f, "홀 " + number);
                Assert.GreaterOrEqual(hole.yMin, -1f, "홀 " + number);
                Assert.LessOrEqual(hole.xMax, size.x + 1f, "홀 " + number);
                Assert.LessOrEqual(hole.yMax, size.y + 1f, "홀 " + number);
                foreach (string name in new[] { "NamePlate", "HoleBadge", "StrokePlate", "ParPlate", "PauseButton", "RestartButton", "PounceLeft" })
                {
                    Rect shown = ScreenRectOf(GameObject.Find(name));
                    Assert.IsFalse(shown.Overlaps(hole), name + " 이 홀 " + number + " 을 덮는다: " + shown + ", " + hole);
                }
            }
        }

        [UnityTest]
        public IEnumerator Result_AfterTheCup_ShowsTheNameAndGoesOnOnlyLater()
        {
            yield return LoadHole(1);
            SoundPlayer player = Services.Get<SoundPlayer>();
            var played = new List<(string Clip, float At)>();
            Action<SoundCue, AudioClip, float, float> hear = (_, clip, _, _) => played.Add((clip.name, Time.time));
            player.Played += hear;
            float holedAt = 0f;
            yield return PlayToHole(1, () => holedAt = Time.time);
            var result = Object.FindAnyObjectByType<ResultBand>();
            Assert.IsFalse(result.IsShown, "컵 소리와 고양이가 먼저다");
            yield return WaitUntil(() => result.IsShown, "결과 띠");
            float shownAt = Time.time;
            Assert.IsNull(GameObject.Find("RestartButton"), "띠 밑에서 다시 하기가 눌리지 않는다");
            yield return new WaitForSeconds(1.6f);
            player.Played -= hear;

            (string Clip, float At) cup = played.First(sound => sound.Clip.Contains("Cup_In"));
            (string Clip, float At) stamp = played.First(sound => sound.Clip.Contains("Stamp_In"));
            Assert.LessOrEqual(cup.At - holedAt, 0.1f);
            Assert.Less(cup.At, shownAt);
            Assert.Less(cup.At, stamp.At);
            CollectionAssert.IsOrdered(played.Where(sound => sound.Clip.Contains("Stamp_") || sound.Clip.Contains("Jingle")).Select(sound => sound.At));

            yield return Pull(Vector2.zero);
            Assert.AreEqual(2, Game.HoleNumber);
            Assert.AreEqual(0, Play.Session.Strokes, "넘긴 손가락이 다음 홀을 치지 않는다");
            Assert.IsFalse(result.IsShown);
        }

        [UnityTest]
        public IEnumerator Restart_FromTheResultBand_IsReadyAtOnce()
        {
            yield return LoadHole(1);
            yield return PlayToHole(1);
            var result = Object.FindAnyObjectByType<ResultBand>();
            yield return WaitUntil(() => result.IsShown, "결과 띠");
            yield return new WaitForSeconds(0.3f);
            float pressed = Time.realtimeSinceStartup;
            yield return TapButton("ResultRestartButton");
            Assert.Less(Time.realtimeSinceStartup - pressed, 0.5f);
            Assert.AreEqual(1, Game.HoleNumber);
            Assert.IsTrue(Play.Session.CanTap);
            Assert.IsFalse(result.IsShown);
            Assert.IsNotNull(GameObject.Find("RestartButton"));
        }

        [UnityTest]
        public IEnumerator Views_WithEveryEffect_DoNotChangeTheResult([Values(2, 4, 7)] int number)
        {
            yield return LoadHole(number);
            yield return PlayToHole(number);
            var bare = new HoleSession(Play.Field, new WalkMap(Play.Field));
            foreach (StrokeRecord record in Play.Session.Records)
            {
                bare.Tap(record.Shot);
                while (bare.IsRolling)
                {
                    if (bare.Stroke.CurrentTick == record.PounceTick) bare.TryPounce(record.Pounce);
                    bare.Tick();
                }
            }

            Assert.AreEqual(bare.Hash, Play.Session.Hash);
            Assert.IsTrue(bare.IsHoled);
        }

        [UnityTest]
        public IEnumerator Ball_ThroughAHole_NeverCoversTheFace([Values(1, 2, 3, 4, 5, 6, 7, 8)] int number)
        {
            yield return LoadHole(number);
            var view = Object.FindAnyObjectByType<HoleView>();
            float least = float.MaxValue;
            int frames = 0;
            int covered = 0;
            MomentKind last = MomentKind.Restarted;
            string where = string.Empty;
            Runner.Happened += moment => last = moment.Kind;
            void Look()
            {
                if (view.IsBallArriving || !view.TryGetHeroFace(out Vector2 face)) return;
                frames++;
                float gap = Vector2.Distance(face, view.ShownBall) - FaceGuard.FaceRadius * HeroView.Scale;
                least = Mathf.Min(least, gap);
                if (gap >= 0f) return;
                covered++;
                string now = last + "/" + view.Hero.State + "/" + view.Hero.ActionPose + " ";
                if (!where.Contains(now)) where += now;
            }

            yield return new WaitForSeconds(1f);
            for (int i = 0; i < 10; i++)
            {
                Look();
                yield return null;
            }

            yield return PlayToHole(number, Look, Look);
            TestContext.WriteLine("홀 " + number + ": 얼굴이 보인 프레임 " + frames + ", 공의 가운데가 얼굴에 든 프레임 " + covered + ", 가장 가까운 틈 " + least.ToString("0.00") + " u " + where);
            Assert.Less(covered, 0.01f * frames);
        }

        [UnityTest]
        public IEnumerator Camera_WhileSlow_MovesOnlyWithoutReduceShake([Values(false, true)] bool isReduced)
        {
            Services.Get<DeviceSettings>().SetReduceShake(isReduced);
            yield return LoadHole(2);
            Camera camera = Object.FindAnyObjectByType<HoleFraming>().GetComponent<Camera>();
            float still = camera.orthographicSize;
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Play.TimeScale, 1f, "느려지는 것은 규칙이라 그대로다");
            if (isReduced) Assert.AreEqual(still, camera.orthographicSize, 0.0001f);
            else Assert.Less(camera.orthographicSize, still);
        }

        [UnityTest]
        public IEnumerator Guide_OnTheFirstTwoHoles_ShowsUntilEachIsLearned()
        {
            yield return LoadHole(2);
            var view = Object.FindAnyObjectByType<HoleView>();
            Assert.IsFalse(view.IsGuideShown);
            yield return WaitUntil(() => view.IsGuideShown, "당기라는 손");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(0f, -12f));
            yield return null;
            Assert.IsFalse(view.IsGuideShown, "당기면 물러난다");
            yield return Touch(First, TouchPhase.Moved, PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Ended, PullFor(LongDegrees, LongRange));
            yield return WaitUntil(() => Stroke.CanPounce, "닿는 거리");
            yield return null;
            Assert.IsTrue(view.IsGuideShown, "덮칠 때도 당기라고 보인다");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            yield return null;
            Assert.IsFalse(view.IsGuideShown);
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");

            Runner.Restart();
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(view.IsGuideShown, "배운 것은 다시 말하지 않는다");
        }

        [UnityTest]
        public IEnumerator Guide_OnTheThirdHole_IsNotShown()
        {
            yield return LoadHole(3);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(Object.FindAnyObjectByType<HoleView>().IsGuideShown);
        }

        [UnityTest]
        public IEnumerator Card_AtTheStart_LeavesAsSoonAsAPullBegins()
        {
            yield return LoadHole(2);
            var card = Object.FindAnyObjectByType<HoleCard>();
            yield return WaitUntil(() => card.Alpha >= 1f, "이름과 조문");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            Assert.IsTrue(Play.IsAiming, "뜬 동안에도 겨눈다");
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(0f, card.Alpha);
        }

        [UnityTest]
        public IEnumerator SixHundredFrames_InAHole_AllocateNothing()
        {
            yield return LoadHole(2);
            yield return new WaitForSeconds(2.5f);

            // 처음 한 판은 코드와 글자를 준비하느라 할당한다
            for (int i = 0; i < 2; i++) yield return PlayOneRoll(null);
            Runner.Restart();
            yield return new WaitForSeconds(0.5f);

            var probe = new GameObject("Probe").AddComponent<FrameAllocations>();
            Runner.Happened += moment => probe.LastMoment = moment.Kind;
            yield return PlayOneRoll(probe);
            while (probe.Frames < 600) yield return null;
            TestContext.WriteLine(probe.Report);
            Assert.AreEqual(0, probe.Count, probe.Report);
        }

        private IEnumerator PlayOneRoll(FrameAllocations probe)
        {
            Runner.Restart();
            yield return Pull(PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            if (probe != null) probe.IsOn = true;

            // 코루틴도 Update 와 LateUpdate 사이에 돈다. 재는 동안에는 단언도 새 객체도 쓰지 않는다.
            while (Play.Session.IsRolling && !Stroke.IsAimingPounce) yield return null;
            float until = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            if (probe != null) probe.IsOn = false;
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            if (probe != null) probe.IsOn = true;
            while (Play.Session.IsRolling) yield return null;
        }

        private IEnumerator PlayToHole(int number, Action onFrame = null, Action onPounceFrame = null)
        {
            (double degrees, double range) = HoleBot.RouteOf(number);
            var bot = new HoleBot();
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                if (i > 0) Runner.Restart();
                yield return Pull(PullFor(degrees, range));
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                float width = i < Tries / 2 ? WideEnough : 1f;
                while (Play.Session.IsRolling && !(bot.TryFind(Play) && bot.Width >= width))
                {
                    onPounceFrame?.Invoke();
                    yield return null;
                }

                Vector2 pull = -Toward(bot.Degrees) * PounceLength;
                yield return Touch(First, TouchPhase.Moved, pull);
                yield return Touch(First, TouchPhase.Ended, pull);
                while (Play.Session.IsRolling)
                {
                    onPounceFrame?.Invoke();
                    yield return null;
                }
            }

            Assert.IsTrue(Play.Session.IsHoled, "못 넣은 홀 " + number);
            onFrame?.Invoke();
        }

        private Rect ScreenRectOf(Rect world)
        {
            Vector2 low = _screen.Camera.WorldToScreenPoint(world.min);
            Vector2 high = _screen.Camera.WorldToScreenPoint(world.max);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private Rect ScreenRectOf(GameObject shown)
        {
            Assert.IsNotNull(shown);
            var corners = new Vector3[4];
            ((RectTransform)shown.transform).GetWorldCorners(corners);
            return ScreenRectOf(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }
    }
}
#endif
