#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.CatGolf.View;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using TMPro;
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

        // 공은 가장 작은 화면에서도 이보다 크다 (허브 §11)
        private const float LeastBallPixels = 28f;

        // 방의 테와 단추 사이 (세로 844 pt 의 화면에서 pt)
        private const float LeastGap = 4f;
        private const float PhoneHeightPoints = 844f;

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
                Rect hole = ScreenRectOf(HoleFraming.FrameOf(Play.Field.Hole));
                float ball = 2f * (float)Play.Field.Tuning.BallRadius * size.y / (2f * _screen.Camera.orthographicSize);
                Assert.GreaterOrEqual(ball, LeastBallPixels, "홀 " + number + " 의 공");
                Assert.GreaterOrEqual(hole.xMin, -1f, "홀 " + number);
                Assert.GreaterOrEqual(hole.yMin, -1f, "홀 " + number);
                Assert.LessOrEqual(hole.xMax, size.x + 1f, "홀 " + number);
                Assert.LessOrEqual(hole.yMax, size.y + 1f, "홀 " + number);
                foreach (string name in new[] { "NamePlate", "HoleBadge", "StrokePlate", "ParPlate", "PauseButton", "RestartButton" })
                {
                    Rect shown = ScreenRectOf(GameObject.Find(name));
                    float gap = LeastGap * size.y / PhoneHeightPoints;
                    var around = new Rect(shown.x - gap, shown.y - gap, shown.width + 2f * gap, shown.height + 2f * gap);
                    Assert.IsFalse(around.Overlaps(hole), name + " 이 홀 " + number + " 에 붙는다: " + shown + ", " + hole);
                }

                // 넓혀 둔 누르는 자리는 벽 안쪽에 닿지 않는다: 홀 위에서 당기려던 손가락이 단추를 누르면 안 된다
                Rect floor = ScreenRectOf(HoleFraming.BoundsOf(Play.Field.Hole));
                foreach (string name in new[] { "PauseButton", "RestartButton" })
                {
                    Rect touch = LayoutCheck.TouchOf(_screen, GameObject.Find(name).GetComponent<UnityEngine.UI.Selectable>());
                    Assert.IsFalse(touch.Overlaps(floor), name + " 의 누르는 자리가 홀 " + number + " 에 닿는다: " + touch + ", " + floor);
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
        public IEnumerator Views_WithEveryEffect_DoNotChangeTheResult([Values(2, 4, 7, 12, 19, 24, 28, 34)] int number)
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
        public IEnumerator Camera_PushedToTheCup_KeepsTheSidesOfTheRoom([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            const float Closest = 1.15f;
            yield return LoadHole(1);
            _screen = PhoneScreen.Of(size.x, size.y);
            _screen.Attach();
            yield return null;
            _screen.Fit();
            var framing = Object.FindAnyObjectByType<HoleFraming>();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return null;
                HoleData hole = Play.Field.Hole;
                framing.Push(Closest, new Vector2((float)hole.CupX, (float)hole.CupY));
                Rect room = ScreenRectOf(HoleFraming.FrameOf(hole));
                Assert.GreaterOrEqual(room.xMin, -1f, "홀 " + number);
                Assert.LessOrEqual(room.xMax, size.x + 1f, "홀 " + number);
            }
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
        public IEnumerator Guide_OnTheThirdHole_NoLongerTeachesTheTap()
        {
            yield return LoadHole(3);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(Object.FindAnyObjectByType<HoleView>().IsGuideShown);
        }

        /// <summary>둘째 홀을 덮치지 않고 넘긴 사람에게는 거실의 끝까지 덮칠 때 손이 나온다. 한 번 당겨 덮치면 다시 켜도 안 나온다.</summary>
        [UnityTest]
        public IEnumerator Guide_ForThePounce_StaysThroughTheLivingRoomUntilLearned([Values(3, 9, 10)] int number)
        {
            yield return LoadHole(number);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return RollUntilInReach();
            Assert.AreEqual(number <= 9, view.IsGuideShown);
            if (number > 9) yield break;
            Assert.Less(view.Finger.GuideTip.y, HoleFraming.BoundsOf(Play.Field.Hole).yMin, "방을 덮지 않는다");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            Services.Get<CatGames.Core.Save.SaveSystem>().Save();

            ColdStart(SystemLanguage.English);
            yield return LoadHole(number);
            yield return RollUntilInReach();
            Assert.IsFalse(Object.FindAnyObjectByType<HoleView>().IsGuideShown, "배운 것은 다시 말하지 않는다");
        }

        /// <summary>"놓아주기" 의 한 수는 덮쳐서 당기지 않고 떼는 것이다. 첫 타를 놓친 다음부터, 발바닥을 받을 때까지 손이 그것을 보인다.</summary>
        [UnityTest]
        public IEnumerator Guide_OnLetGo_ShowsThePressWithoutAPull_AfterTheFirstMiss([Values(false, true)] bool isRestarted)
        {
            const int LetGo = 29;
            Services.Get<GameFlow>().HasLearnedTap = true;
            Services.Get<GameFlow>().HasLearnedPounce = true;
            yield return LoadHole(LetGo);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return RollUntilInReach();
            Assert.IsFalse(view.IsGuideShown, "첫 타는 스스로 해 본다");
            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            if (isRestarted) Runner.Restart();
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(view.IsGuideShown, "톡은 이미 안다");
            yield return RollUntilInReach();
            Assert.IsTrue(view.IsGuideShown);
            Assert.IsNull(GameObject.Find("GuideTrack"), "당기라는 화살이 없다");
            Assert.IsNull(GameObject.Find("GuideTrackHead"));
            Vector2 tip = view.Finger.GuideTip;
            Assert.Less(tip.y, HoleFraming.BoundsOf(Play.Field.Hole).yMin, "방을 덮지 않는다");
            for (int i = 0; i < 20 && view.IsGuideShown; i++)
            {
                Assert.Less(Vector2.Distance(tip, view.Finger.GuideTip), 0.01f, "그 자리에서 누르고 뗀다");
                yield return null;
            }

            yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            var course = Services.Get<CourseProgress>();
            course.SetMark(LetGo, course.MarkOf(LetGo).With(new HoleResult(LetGo, 3, 1)));
            if (!Play.Session.CanTap) Runner.Restart();
            yield return RollUntilInReach();
            Assert.IsFalse(view.IsGuideShown, "발바닥을 받았다");
        }

        /// <summary>발바닥 도장이 빈 동안 몇 타에 넣으면 되는지가 카드, 결과 띠, 규칙서에 적힌다. 받으면 지워진다.</summary>
        [UnityTest]
        public IEnumerator PawStamp_WhileEmpty_SaysHowManyStrokesItTakes([Values(1, 9)] int number, [Values(false, true)] bool hasPaw)
        {
            int best = HoleNumbers.BestStrokesOf(number);
            for (int i = HoleNumbers.First; i <= HoleNumbers.CourseLength; i++) Services.Get<CourseProgress>().SetMark(i, new HoleMark(hasPaw ? best : 5, false, hasPaw, hasPaw));
            yield return LoadHole(number);
            AssertPaw(GameObject.Find("CardTrick"), best, hasPaw);

            var band = Object.FindAnyObjectByType<ResultBand>();
            band.Show(new HoleResult(number, 3, 5), Services.Get<CourseProgress>().MarkOf(number), new HoleNews(), best, false, false);
            AssertPaw(GameObject.Find("StampBest"), best, hasPaw);
            band.Hide();
            yield return TapButton("PauseButton");
            yield return null;
            yield return TapButton("PauseBookButton");
            yield return new WaitForSecondsRealtime(0.5f);
            AssertPaw(GameObject.Find("HoleSlot" + number).transform.Find("SlotBody/SlotTrick").gameObject, best, hasPaw);
        }

        /// <summary>닿는 테두리는 이웃 고양이의 몸에서 끊긴다: 가리개가 그 몸의 지금 그림과 같다. 앞 타의 길도 몸 아래다.</summary>
        [UnityTest]
        public IEnumerator Reach_OverANeighbor_IsCutToTheShapeOfItsBody([Values(11, 17, 34, 35)] int number)
        {
            yield return LoadHole(number);
            SpriteMask[] masks = Object.FindObjectsByType<SpriteMask>();
            HoleData hole = Play.Field.Hole;
            Assert.AreEqual(hole.Mochis.Length + hole.Nabis.Length + hole.Kkamis.Length, masks.Length, "이웃마다 하나");
            Assert.IsTrue(Array.TrueForAll(masks, mask => !mask.enabled), "덮칠 때만 쓴다");
            yield return RollUntilInReach();
            yield return null;
            Assert.AreEqual(SpriteMaskInteraction.VisibleOutsideMask, GameObject.Find("Reach").GetComponent<SpriteRenderer>().maskInteraction);
            foreach (SpriteMask mask in masks)
            {
                var body = mask.transform.parent.GetComponent<SpriteRenderer>();
                Assert.IsTrue(mask.enabled);
                Assert.AreSame(body.sprite, mask.sprite);
                Assert.AreEqual(body.flipX, mask.transform.localScale.x < 0f);
                Assert.Greater(body.sortingOrder, ViewOrder.Trail);
            }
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

        /// <summary>창이 낮은 화면에서는 조문 카드가 방의 위 벽을 덮는다. 컵은 언제나 보여야 한다.</summary>
        [UnityTest]
        public IEnumerator Card_OnSixScreens_NeverCoversTheHole([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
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
                Rect hole = ScreenRectOf(HoleFraming.FrameOf(Play.Field.Hole));
                Rect card = ScreenRectOf(Object.FindAnyObjectByType<HoleCard>().gameObject);
                Assert.IsFalse(card.Overlaps(hole), "홀 " + number + ": 카드 " + card + ", 홀 " + hole);
                Assert.IsFalse(card.Overlaps(ScreenRectOf(GameObject.Find("PauseButton"))), "카드가 일시정지를 덮는다");
            }
        }

        [UnityTest]
        public IEnumerator Card_WhenPaused_IsHiddenAtOnce()
        {
            yield return LoadHole(2);
            var card = Object.FindAnyObjectByType<HoleCard>();
            yield return WaitUntil(() => card.Alpha >= 1f, "조문");
            yield return TapButton("PauseButton");
            Assert.IsTrue(Game.IsPaused);
            Assert.AreEqual(0f, card.Alpha, "같은 조문이 두 번 보이지 않는다");
            yield return TapButton("ResumeButton");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, card.Alpha);
        }

        [UnityTest]
        public IEnumerator Rules_InBothLanguages_BreakIntoEvenLines([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            const float LeastShare = 0.55f;
            ColdStart(language);
            yield return LoadHole(1);
            TMP_Text card = Object.FindAnyObjectByType<HoleCard>().GetComponentInChildren<TMP_Text>();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return null;
                yield return null;
                AssertEvenLines(card, LeastShare, number);
                yield return TapButton("PauseButton");
                yield return null;
                EvenLines[] rules = Object.FindObjectsByType<EvenLines>();
                Assert.AreEqual(2, rules.Length, "카드와 일시정지 판");
                foreach (EvenLines rule in rules) AssertEvenLines(rule.GetComponent<TMP_Text>(), LeastShare, number);
                yield return TapButton("ResumeButton");
            }
        }

        [UnityTest]
        public IEnumerator Arrow_WhilePouncing_StartsWhereTheSimulationHits()
        {
            yield return LoadHole(2);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, PullFor(LongDegrees, LongRange));
            yield return null;
            Assert.Greater(view.Aim.ShownPaws, 0, "덮칠 수 있는 구간");
            yield return Touch(First, TouchPhase.Ended, PullFor(LongDegrees, LongRange));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return null;
            Assert.IsTrue(view.Pounce.IsRingShown);
            Assert.IsFalse(view.Pounce.IsArrowShown, "당기기 전에는 화살이 없다");
            yield return Touch(First, TouchPhase.Moved, new Vector2(-9f, 3f));
            for (int i = 0; i < 10; i++)
            {
                // 화면은 이 프레임의 끝에 그려진다. 지금의 길을 적어 두고 다음 프레임에 견준다.
                BallState hit = Play.PounceTrack[0];
                yield return null;
                Assert.IsTrue(view.Pounce.IsArrowShown);
                Assert.Less(Vector2.Distance(view.Pounce.ArrowStart, new Vector2((float)hit.X, (float)hit.Y)), 0.001f);
                Assert.IsFalse(view.Pounce.IsLandingShown, "넘을 것이 없는 방이다");
            }

            yield return Touch(First, TouchPhase.Ended, new Vector2(-9f, 3f));
            yield return null;
            Assert.IsTrue(Stroke.HasPounced);
            Assert.IsFalse(view.Pounce.IsRingShown, "한 번 덮쳤으면 고리가 없다");
            Assert.IsFalse(view.Pounce.IsArrowShown);
        }

        [UnityTest]
        public IEnumerator Arrow_OverTheBooks_ShowsWhereTheBallLands()
        {
            yield return LoadHole(4);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return Pull(PullFor(78.0, 7.1));
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce, "닿는 거리");
            yield return Touch(First, TouchPhase.Moved, new Vector2(3f, -9f));
            yield return WaitUntil(() => view.Pounce.IsLandingShown, "책 너머의 내려앉을 고리");
            Assert.IsTrue(view.Pounce.IsArrowShown);
            yield return Touch(First, TouchPhase.Ended, new Vector2(3f, -9f));
        }

        [UnityTest]
        public IEnumerator Guide_WhilePouncing_RepeatsPressPullAndLift()
        {
            const float PullLength = 1.5f;
            yield return LoadHole(2);
            var view = Object.FindAnyObjectByType<HoleView>();
            yield return Pull(PullFor(LongDegrees, LongRange));

            // 눌러 두면 느려져 두 바퀴를 볼 수 있다. 당기지 않았으니 손은 계속 보인다.
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => Stroke.IsAimingPounce && view.IsGuideShown, "안내 손");
            int rounds = 0;
            bool isOut = false;
            while (rounds < 2)
            {
                yield return null;
                Assert.IsTrue(view.IsGuideShown, "두 바퀴를 돌기 전에 끝났다: " + rounds);

                // 카메라가 천천히 다가가므로 누른 자리는 프레임마다 다시 읽는다
                Vector2 from = Camera.main.ScreenToWorldPoint(Middle);
                float pulled = Vector2.Distance(view.Finger.GuideTip, from);
                if (pulled > 0.3f * PullLength) Assert.IsTrue(view.Finger.IsLineShown, "당기는 동안 줄이 함께 보인다");
                if (!isOut && pulled > 0.95f * PullLength) isOut = true;
                else if (isOut && pulled < 0.05f * PullLength)
                {
                    isOut = false;
                    rounds++;
                }
            }
        }

        [UnityTest]
        public IEnumerator SixHundredFrames_InAHole_AllocateNothing([Values(2, 10, 11, 19)] int number)
        {
            yield return LoadHole(number);
            yield return new WaitForSeconds(2.5f);

            // 처음 한 판은 코드와 글자를 준비하느라 할당한다
            for (int i = 0; i < 2; i++) yield return PlayOneRoll(number, null);
            Runner.Restart();
            yield return new WaitForSeconds(0.5f);

            var probe = new GameObject("Probe").AddComponent<FrameAllocations>();
            Runner.Happened += moment => probe.LastMoment = moment.Kind;
            yield return PlayOneRoll(number, probe);
            while (probe.Frames < 600) yield return null;
            TestContext.WriteLine(probe.Report);
            Assert.AreEqual(0, probe.Count, probe.Report);
        }

        /// <summary>그리는 양 (허브 §16.5). 장치가 많은 홀에서 굴리고 덮칠 곳을 고르는 동안 가장 많았던 프레임을 잰다.</summary>
        [UnityTest]
        public IEnumerator Drawing_WhilePlaying_StaysInTheBudget([Values(4, 13, 25, 26, 34, 35)] int number)
        {
            const int MostSetPasses = 40;
            const int MostDraws = 80;
            yield return LoadHole(number);
            _screen = PhoneScreen.Of(1170, 2532);
            _screen.Attach();
            yield return null;
            _screen.Fit();
            yield return new WaitForSeconds(0.5f);

            using ProfilerRecorder setPasses = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using ProfilerRecorder plain = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Standard Draw Calls Count");
            using ProfilerRecorder batched = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SRP Batcher Draw Calls Count");
            long mostSetPasses = 0;
            long mostDraws = 0;
            Coroutine roll = Runner.StartCoroutine(PlayOneRoll(number, null));
            float until = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                mostSetPasses = Math.Max(mostSetPasses, setPasses.LastValue);
                mostDraws = Math.Max(mostDraws, plain.LastValue + batched.LastValue);
            }

            Runner.StopCoroutine(roll);
            string report = "홀 " + number + ": SetPass " + mostSetPasses + ", 그리기 " + mostDraws;
            TestContext.WriteLine(report);
            Assert.Greater(mostDraws, 0, "전제: 그리는 횟수를 읽을 수 있다");
            Assert.LessOrEqual(mostSetPasses, MostSetPasses, report);
            Assert.LessOrEqual(mostDraws, MostDraws, report);
        }

        // 두 벽을 도는 긴 톡, 물에 빠지는 톡, 캣닢과 상자를 지나는 톡
        private static (double Degrees, double Range) RollOf(int number)
        {
            switch (number)
            {
                case 2: return (LongDegrees, LongRange);
                case 10: return (90.0, 4.5);
                default: return HoleBot.RouteOf(number);
            }
        }

        private IEnumerator PlayOneRoll(int number, FrameAllocations probe)
        {
            (double degrees, double range) = RollOf(number);
            Runner.Restart();
            yield return Pull(PullFor(degrees, range));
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

        // 덮칠 수 있을 때까지 여러 쪽으로 쳐 본다. 닿지 않고 선 타는 되돌린다.
        private IEnumerator RollUntilInReach()
        {
            const int Turn = 40;
            const double Range = 7.0;
            for (int degrees = 90; degrees < 90 + 360; degrees += Turn)
            {
                Vector2 pull = PullFor(degrees, Range);
                yield return Pull(pull);
                yield return WaitUntil(() => !Play.Session.IsRolling || Stroke.CanPounce, "닿는 거리");
                if (Play.Session.IsRolling)
                {
                    yield return null;
                    yield break;
                }

                if (!Play.Session.CanTap) Runner.Restart();
            }

            Assert.Fail("어느 쪽으로 쳐도 닿지 않았다");
        }

        private static void AssertPaw(GameObject shown, int best, bool isFull)
        {
            Assert.AreEqual(isFull, shown.GetComponent<StampSlot>().IsFull, shown.name);
            TMP_Text target = shown.GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual(!isFull, target.enabled, shown.name);
            Assert.AreEqual(best.ToString(), target.text, shown.name);
        }

        // 줄이 하나면 볼 것이 없다. 둘이 넘으면 가장 짧은 줄이 가장 긴 줄의 이만큼은 된다.
        private static void AssertEvenLines(TMP_Text text, float leastShare, int number)
        {
            float shortest = float.MaxValue;
            float longest = 0f;
            for (int i = 0; i < text.textInfo.lineCount; i++)
            {
                Extents line = text.textInfo.lineInfo[i].lineExtents;
                shortest = Mathf.Min(shortest, line.max.x - line.min.x);
                longest = Mathf.Max(longest, line.max.x - line.min.x);
            }

            Assert.GreaterOrEqual(shortest, leastShare * longest, "홀 " + number + ": " + text.text);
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
