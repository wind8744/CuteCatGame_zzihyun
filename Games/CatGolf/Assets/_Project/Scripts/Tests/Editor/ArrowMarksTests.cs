using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>덮칠 때의 화살 (허브 §6.4): 맞는 자리에서 나가고, 공에서 거기까지 이어지고, 규칙의 길보다 더 말하지 않고, 넘는 것이 있을 때만 내려앉을 자리를 보인다.</summary>
    public sealed class ArrowMarksTests
    {
        private const float Close = 0.001f;
        private const int Pounces = 24;

        [Test]
        public void Contact_IsWhereThePawReallyHits()
        {
            Field field = AimMarksTests.OpenField(3);
            var stroke = new Stroke(field, new WalkMap(field));
            var track = new BallTrack();
            var marks = new ArrowMarks(field);
            stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, AimMarksTests.Shot(field, 125.0, 9.3));
            while (!stroke.CanPounce) stroke.Tick();
            PounceInput pounce = PounceInput.BatAtAngle(1.0);
            Assert.IsTrue(stroke.TryPreviewPounce(pounce, track));
            marks.ReadContact(stroke, track, At(stroke.Ball));
            Vector2 shown = marks.Contact;

            Assert.IsTrue(stroke.TryPounce(pounce));
            while (stroke.CurrentTick < stroke.ContactTick) stroke.Tick();
            Assert.Less(Vector2.Distance(shown, At(stroke.Ball)), Close);
        }

        [Test]
        public void Leads_FillTheWayFromTheBallToTheContact()
        {
            const float RingAndGap = 0.7f;
            int seen = 0;
            ForEveryPounce(3, (stroke, track, marks) =>
            {
                Vector2 ball = At(stroke.Ball);
                marks.ReadContact(stroke, track, ball);
                if (Vector2.Distance(ball, marks.Contact) < 0.8f) return;
                seen++;
                Assert.Greater(marks.LeadCount, 0);
                Assert.Less(Vector2.Distance(marks.Lead(marks.LeadCount - 1), ball), RingAndGap, "마지막 점은 공의 고리 바로 밖이다");
            });
            Assert.Greater(seen, 0);
        }

        [Test]
        public void Arrow_OnEveryHole_NeverSaysMoreThanTheRules()
        {
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                ForEveryPounce(number, (stroke, track, marks) =>
                {
                    marks.ReadContact(stroke, track, At(stroke.Ball));
                    marks.ReadArrow(track);
                    float walked = 0f;
                    bool hasTip = false;
                    int tails = 0;
                    for (int tick = 0; tick <= track.LastTick && walked <= ArrowMarks.Length + Close; tick++)
                    {
                        Vector2 place = At(track[tick]);
                        Vector2 next = At(track[Math.Min(tick + 1, track.LastTick)]);
                        hasTip |= IsBetween(marks.Tip, place, next);
                        if (tails < marks.TailCount && IsBetween(marks.Tail(tails), place, next)) tails++;
                        if (tick > 0 && track[tick].Touch != BallTouch.None) break;
                        walked += Vector2.Distance(place, next);
                    }

                    Assert.IsTrue(hasTip, "홀 " + number + ": 화살의 끝이 길 위에 없다");
                    Assert.AreEqual(marks.TailCount, tails, "홀 " + number + ": 점이 길 위에 없다");
                });
            }
        }

        [Test]
        public void Landing_WithNothingLowOnTheWay_IsNotShown([Values(1, 2, 3, 5, 6)] int number)
        {
            ForEveryPounce(number, (stroke, track, marks) =>
            {
                marks.ReadArrow(track);
                Assert.IsFalse(marks.HasLanding);
            });
        }

        [Test]
        public void Landing_OnTheBookHole_IsShownOnlyWhenTheBooksAreCrossed()
        {
            const double Books = 6.4;
            const double BooksEnd = 2.2;
            int over = 0;
            int notOver = 0;
            ForEveryPounce(4, (stroke, track, marks) =>
            {
                marks.ReadArrow(track);
                int landing = 0;
                while (landing < track.LastTick && track[landing].AirTicks > 0) landing++;
                bool isOver = (track[0].Y - Books) * (track[landing].Y - Books) < 0.0 && Math.Max(track[0].X, track[landing].X) < BooksEnd;
                if (isOver && marks.HasLanding)
                {
                    over++;
                    Assert.Less(Vector2.Distance(At(track[landing]), marks.Landing), Close);
                }

                if ((track[0].Y - Books) * (track[landing].Y - Books) <= 0.0) return;
                notOver++;
                Assert.IsFalse(marks.HasLanding);
            });
            Assert.Greater(over, 0);
            Assert.Greater(notOver, 0);
        }

        [Test]
        public void Landing_OverWaterAndSand_IsShown([Values(10, 12)] int number)
        {
            int over = 0;
            ForEveryPounce(number, (stroke, track, marks) =>
            {
                marks.ReadArrow(track);
                if (marks.HasLanding) over++;
            });
            Assert.Greater(over, 0);
        }

        [Test]
        public void Read_Again_DoesNotAllocate()
        {
            Field field = AimMarksTests.OpenField(4);
            var stroke = new Stroke(field, new WalkMap(field));
            var track = new BallTrack();
            var marks = new ArrowMarks(field);
            stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, AimMarksTests.Shot(field, 78.0, 7.1));
            while (!stroke.CanPounce) stroke.Tick();
            stroke.TryPreviewPounce(PounceInput.BatAtAngle(2.0), track);
            marks.ReadContact(stroke, track, Vector2.zero);
            marks.ReadArrow(track);

            Assert.That(() =>
            {
                marks.ReadContact(stroke, track, Vector2.zero);
                marks.ReadArrow(track);
            }, Is.Not.AllocatingGCMemory());
        }

        // 여러 톡으로 굴리며 덮칠 수 있는 틱마다 여러 쪽으로 쳐 본다
        [Test]
        public void Arrowhead_WhenThereIsRoom_DoesNotCoverTheLandingRing([Values(4, 10, 18, 30)] int number)
        {
            // 고리의 반지름과 화살촉의 길이. 이보다 짧게 날면 비킬 자리가 없다.
            const float Ring = 0.3f;
            const float NoRoom = 0.34f + ArrowMarks.HeadLength;
            int seen = 0;
            ForEveryPounce(number, (stroke, track, marks) =>
            {
                marks.ReadArrow(track);
                if (!marks.HasLanding || Vector2.Distance(At(track[0]), marks.Landing) <= NoRoom + Close) return;
                seen++;
                Assert.Greater(Vector2.Distance(marks.Tip, marks.Landing), Ring);
            });
            Assert.Greater(seen, 0, "전제: 넘어가 내려앉는 때가 있었다");
        }

        private static void ForEveryPounce(int number, Action<Stroke, BallTrack, ArrowMarks> look)
        {
            const int TapStep = 20;
            const int TickStep = 6;
            Field field = AimMarksTests.OpenField(number);
            var stroke = new Stroke(field, new WalkMap(field));
            var track = new BallTrack();
            var marks = new ArrowMarks(field);
            int count = 0;
            for (int degrees = 0; degrees < 360; degrees += TapStep)
            {
                stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, AimMarksTests.Shot(field, degrees, 9.0));
                while (stroke.Tick())
                {
                    if (stroke.CurrentTick % TickStep != 0 || !stroke.CanPounce) continue;
                    for (int i = 0; i < Pounces; i++)
                    {
                        if (!stroke.TryPreviewPounce(PounceInput.BatAtAngle(i * 2.0 * Math.PI / Pounces), track)) continue;
                        count++;
                        look(stroke, track, marks);
                    }
                }
            }

            Assert.Greater(count, 0, "전제: 덮칠 수 있는 때가 있었다");
        }

        private static bool IsBetween(Vector2 point, Vector2 from, Vector2 to)
        {
            return Vector2.Distance(from, point) + Vector2.Distance(point, to) <= Vector2.Distance(from, to) + Close;
        }

        private static Vector2 At(in BallState ball)
        {
            return new Vector2((float)ball.X, (float)ball.Y);
        }
    }
}
