using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>미리보기의 자국 (허브 §6.4): 분홍 발바닥은 덮칠 수 있는 자리에만 빠짐없이, 흰 점은 나머지에, 발자국은 둘과 겹치지 않게.</summary>
    public sealed class AimMarksTests
    {
        private const int Directions = 36;
        private const float Close = 0.001f;

        // 이어진 자국의 가장 먼 사이: 가장 빠른 공이 다섯 틱에 가는 거리
        private const float FarthestGap = 0.65f;

        // 비킨 발자국이 고양이의 길에서 벗어날 수 있는 거리
        private const float FarthestAside = 0.51f;

        private static readonly double[] Ranges = { 3.0, 6.0, 8.8, 10.8 };

        [Test]
        public void Paws_OnEveryHole_MarkTheWholePounceRangeAndNothingElse()
        {
            int narrow = 0;
            ForEveryShot((where, preview, marks) =>
            {
                Assert.AreEqual(preview.FirstPounceTick >= 0, marks.PawCount > 0, where);
                if (preview.FirstPounceTick >= 0) Assert.Less(Vector2.Distance(BallAt(preview, preview.FirstPounceTick), marks.Paw(0)), Close, where);
                int inReach = 0;
                for (int tick = 1; tick <= preview.VisibleTicks; tick++)
                {
                    if (!preview.CanContactAt(tick)) continue;
                    inReach++;
                    Vector2 ball = BallAt(preview, tick);
                    Assert.Less(Enumerable.Range(0, marks.PawCount).Min(i => Vector2.Distance(marks.Paw(i), ball)), FarthestGap, where + " 의 틱 " + tick);
                }

                if (inReach > 0 && inReach <= 5) narrow++;
                for (int i = 0; i < marks.PawCount; i++) Assert.IsTrue(IsOnPath(preview, marks.Paw(i), true), where + " 의 발바닥 " + i);
                for (int i = 0; i < marks.DotCount; i++) Assert.IsTrue(IsOnPath(preview, marks.Dot(i), false), where + " 의 점 " + i);
            });
            Assert.Greater(narrow, 0, "전제: 다섯 틱 안짝의 좁은 구간도 있었다");
        }

        [Test]
        public void Paws_OnTheFoilHole_ShowAtLeastOne()
        {
            const double RouteDegrees = 96.0;
            const double RouteRange = 10.4;
            Field field = OpenField(6);
            var preview = new ShotPreview(field, new WalkMap(field));
            preview.Compute(field.Hole.TeeX, field.Hole.TeeY, Shot(field, RouteDegrees, RouteRange));
            var marks = new AimMarks(field);
            marks.Read(preview);

            Assert.GreaterOrEqual(marks.PawCount, 1);
        }

        [Test]
        public void Feet_OnEveryHole_StayOffTheBallsMarksOrShrink()
        {
            const float FootAndDot = 0.25f;
            int feet = 0;
            int small = 0;
            ForEveryShot((where, preview, marks) =>
            {
                for (int i = 0; i < marks.FootCount; i++)
                {
                    feet++;
                    Vector2 foot = marks.Foot(i);
                    float aside = float.MaxValue;
                    for (int tick = 0; tick <= preview.VisibleTicks; tick++) aside = Mathf.Min(aside, Vector2.Distance(CatAt(preview, tick), foot));
                    Assert.Less(aside, FarthestAside, where + " 의 발자국 " + i);
                    if (marks.FootScale(i) < 1f)
                    {
                        small++;
                        continue;
                    }

                    for (int j = 0; j < marks.DotCount; j++) Assert.Greater(Vector2.Distance(foot, marks.Dot(j)), FootAndDot, where + " 의 발자국 " + i);
                    for (int j = 0; j < marks.PawCount; j++) Assert.Greater(Vector2.Distance(foot, marks.Paw(j)), FootAndDot, where + " 의 발자국 " + i);
                }
            });
            TestContext.WriteLine("발자국 " + feet + ", 작게 찍은 것 " + small);
            Assert.Less(small, 0.1f * feet, "거의 언제나 비킬 자리가 있다");
        }

        [Test]
        public void Read_Again_DoesNotAllocate()
        {
            Field field = OpenField(4);
            var preview = new ShotPreview(field, new WalkMap(field));
            preview.Compute(field.Hole.TeeX, field.Hole.TeeY, Shot(field, 78.0, 7.1));
            var marks = new AimMarks(field);
            marks.Read(preview);

            Assert.That(() => marks.Read(preview), Is.Not.AllocatingGCMemory());
        }

        private static void ForEveryShot(Action<string, ShotPreview, AimMarks> look)
        {
            foreach (HoleSource source in HoleSource.ReadAll())
            {
                Field field = OpenField(source.Number);
                var preview = new ShotPreview(field, new WalkMap(field));
                var marks = new AimMarks(field);
                foreach (double range in Ranges)
                {
                    for (int i = 0; i < Directions; i++)
                    {
                        double degrees = i * 360.0 / Directions + 3.0;
                        preview.Compute(field.Hole.TeeX, field.Hole.TeeY, Shot(field, degrees, range), i % 2 == 0);
                        marks.Read(preview);
                        look("홀 " + source.Number + ", " + degrees + "도, " + range + " u", preview, marks);
                    }
                }
            }
        }

        private static bool IsOnPath(ShotPreview preview, Vector2 mark, bool isInReach)
        {
            for (int tick = 1; tick <= preview.VisibleTicks; tick++)
            {
                if (preview.CanContactAt(tick) == isInReach && Vector2.Distance(BallAt(preview, tick), mark) < Close) return true;
            }

            return false;
        }

        internal static Field OpenField(int number)
        {
            HoleSource source = HoleSource.ReadAll()[number - 1];
            return new Field(HoleText.Parse(source.Text), ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText)));
        }

        internal static ShotInput Shot(Field field, double degrees, double range)
        {
            return ShotInput.FromAngle(degrees * Math.PI / 180.0, range, field.Tuning);
        }

        private static Vector2 BallAt(ShotPreview preview, int tick)
        {
            return new Vector2((float)preview.BallAt(tick).X, (float)preview.BallAt(tick).Y);
        }

        private static Vector2 CatAt(ShotPreview preview, int tick)
        {
            return new Vector2((float)preview.CatAt(tick).X, (float)preview.CatAt(tick).Y);
        }
    }
}
