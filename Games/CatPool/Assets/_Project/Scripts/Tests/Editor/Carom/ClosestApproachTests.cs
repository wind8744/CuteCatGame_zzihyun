using System;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>곡이 가라앉는 때 (M2 §8 S5): 둘째 공에 닿는 샷이면 닿는 때, 놓치는 샷이면 가장 가까이 비껴간 때다.</summary>
    public sealed class ClosestApproachTests
    {
        [Test]
        public void Time_OfManyShots_IsTheTouchOrTheNearestPass([Values] CaromGame game)
        {
            const int Shots = 9000;
            var hall = AssetDatabase.LoadAssetAtPath<CaromHallAsset>(CaromPaths.Hall);
            CaromSetup setup = hall.Rivals[0].ToRival().ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), game, 1);
            var match = new CaromMatch(setup);
            var record = new CaromRecord(setup);
            var random = new Random(20270102);
            int touched = 0;
            int passed = 0;
            int alone = 0;
            for (int i = 0; i < Shots; i++)
            {
                match.Open((ulong)(i / 50) + 1, CaromPlay.Me);
                double angle = random.NextDouble() * 2.0 * Math.PI;
                match.Shoot(CaromShot.Toward(Math.Sin(angle), Math.Cos(angle), 0.1 + 0.9 * random.NextDouble()), record);
                double time = ClosestApproach.TimeOf(record, setup);
                Assert.GreaterOrEqual(time, 0.0);
                Assert.LessOrEqual(time, record.Duration + 1e-9);
                int first = match.LastShot.First;
                int second = match.LastShot.Second;
                if (first == CaromBalls.None)
                {
                    alone++;
                    Assert.AreEqual(record.Duration, time, "하나도 안 맞혔다");
                }
                else if (second != CaromBalls.None)
                {
                    touched++;
                    Assert.AreEqual(2.0 * setup.Tuning.BallRadius, Apart(record, second, time), 0.02, "닿는 때가 아니다");
                    Assert.AreEqual(TouchOf(record, second), time, 1e-9);
                }
                else if (time < record.Duration)
                {
                    passed++;
                    AssertNearest(record, setup, game == CaromGame.Three ? 3 - first - record.Cue : CaromBalls.FirstRed * 2 + 1 - first, TouchOf(record, first), time);
                }
            }

            TestContext.WriteLine(game + ": 닿음 " + touched + ", 비껴감 " + passed + ", 첫 공도 못 맞힘 " + alone);
            Assert.Greater(touched, 30);
            Assert.Greater(passed, 200);
            Assert.Greater(alone, 50);
        }

        // 그 뒤로 더 가까운 때는, 첫 공에서 떨어져 나오며 멀어지던 동안뿐이다
        private static void AssertNearest(CaromRecord record, CaromSetup setup, int second, double from, double time)
        {
            double near = Apart(record, second, time);
            bool hasComeBack = false;
            double last = Apart(record, second, from);
            for (double at = from + setup.TickTime; at <= record.Duration; at += setup.TickTime)
            {
                double now = Apart(record, second, at);
                hasComeBack |= now < last - 1e-7;
                last = now;
                if (hasComeBack) Assert.GreaterOrEqual(now, near - 1e-4, "더 가까운 때가 있다: " + at + " (고른 때 " + time + ")");
            }
        }

        private static double TouchOf(CaromRecord record, int ball)
        {
            for (int i = 0; i < record.EventCount; i++)
            {
                CaromEvent happened = record.EventAt(i);
                if (happened.Kind == CaromEventKind.Ball && ((happened.Ball == record.Cue && happened.Other == ball) || (happened.Other == record.Cue && happened.Ball == ball))) return happened.Time;
            }

            return -1.0;
        }

        private static double Apart(CaromRecord record, int ball, double time)
        {
            record.PositionAt(record.Cue, time, out double x, out double y);
            record.PositionAt(ball, time, out double otherX, out double otherY);
            return Math.Sqrt((x - otherX) * (x - otherX) + (y - otherY) * (y - otherY));
        }
    }
}
