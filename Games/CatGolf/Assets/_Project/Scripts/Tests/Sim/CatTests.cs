using System;
using NUnit.Framework;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>고양이의 길과 쫓기 (허브 §6.2), 그리고 장치가 고양이에게 하는 일 (§7).</summary>
    public sealed class CatTests
    {
        private const string WalledRoom = "size 9 14 / par 3 / tee 0 2 / cup 3 13 / wall high -4 0.4 4 0.4 4 13.6 -4 13.6 close / ";

        [Test]
        public void Cat_BeforeStartDelay_WaitsBehindBall()
        {
            Stroke stroke = GolfBed.StrokeOn(GolfBed.Room());
            stroke.Begin(0, 2, GolfBed.Shot(90, 8));

            stroke.RunTo(SimClock.ToTicks(0.25));
            Assert.AreEqual(2 - 0.55, stroke.Cat.Y, 1e-9);
            Assert.AreEqual(CatMode.Waiting, stroke.CatAt(0).Mode);

            stroke.Tick();
            Assert.AreEqual(CatMode.Running, stroke.Cat.Mode);
            Assert.Greater(stroke.Cat.Y, 2 - 0.55);
        }

        [Test]
        public void Cat_WhenRunning_MovesAtItsSpeed()
        {
            Field field = GolfBed.Room();
            Stroke stroke = GolfBed.StrokeOn(field);
            stroke.Begin(0, 2, GolfBed.Shot(90, 11));
            stroke.RunTo(30);
            CatState before = stroke.Cat;

            stroke.Tick();

            Assert.AreEqual(field.Tuning.CatSpeed * SimClock.Dt, Geometry.Distance(before.X, before.Y, stroke.Cat.X, stroke.Cat.Y), 1e-9);
        }

        [Test]
        public void Cat_ByHighWall_RunsAround_AndLeapsOverLowOne()
        {
            Field high = GolfBed.Hole(WalledRoom + "wall high -4 6 2 6");
            Field low = GolfBed.Hole(WalledRoom + "wall low -4 6 2 6");

            Assert.Greater(FarthestRight(high), 2);
            Assert.Less(FarthestRight(low), 1.8);
        }

        [Test]
        public void Cat_OnSunbeam_NapsForTheRestOfTheStroke()
        {
            Stroke stroke = GolfBed.StrokeOn(GolfBed.Room("sun rect -5 4 5 6"));
            stroke.Begin(0, 2, GolfBed.Shot(90, 11));

            stroke.RunTo(stroke.LastTick);

            Assert.AreEqual(CatMode.Napping, stroke.Cat.Mode);
            Assert.That(stroke.Cat.Y, Is.InRange(4.0, 4.3));
        }

        [Test]
        public void Cat_OnCatnip_RunsFasterForTheRestOfTheStroke()
        {
            Field field = GolfBed.Room("nip circle 0 3 0.5");
            Stroke stroke = GolfBed.StrokeOn(field);
            stroke.Begin(0, 2, GolfBed.Shot(90, 11));
            while (!stroke.Cat.HasCatnip) Assert.IsTrue(stroke.Tick(), "캣닢을 밟지 못했다");
            stroke.Tick();
            CatState before = stroke.Cat;

            stroke.Tick();

            double expected = field.Tuning.CatSpeed * field.Tuning.CatnipBoost * SimClock.Dt;
            Assert.AreEqual(expected, Geometry.Distance(before.X, before.Y, stroke.Cat.X, stroke.Cat.Y), 1e-9);
        }

        [Test]
        public void Cat_AfterBallInBox_FollowsThroughIt()
        {
            // 벽으로 나뉜 두 방. 상자로만 오간다.
            Stroke stroke = GolfBed.StrokeOn(GolfBed.Hole(WalledRoom + "wall high -4 7 4 7 / tele 0 5 0 8.5 90"));
            stroke.Begin(0, 2, GolfBed.Shot(90, 8));

            stroke.RunTo(stroke.LastTick);

            Assert.Greater(stroke.Ball.Y, 7);
            Assert.Greater(stroke.Cat.Y, 7);
        }

        [Test]
        public void Cat_AnyShotOnAnyHole_NeverStandsOnWaterOrFoilOrCrossesHighWall()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var stroke = new Stroke(field, map);
                foreach (ShotInput shot in GolfBed.Spread(200))
                {
                    stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                    stroke.RunTo(stroke.LastTick);
                    for (int tick = 1; tick <= stroke.LastTick; tick++)
                    {
                        CatState before = stroke.CatAt(tick - 1);
                        CatState cat = stroke.CatAt(tick);
                        if (cat.Mode == CatMode.InBox) continue;
                        Assert.IsTrue(field.CanWalk(before.X, before.Y, cat.X, cat.Y), name + " 틱 " + tick + ": " + cat.X + ", " + cat.Y);
                    }
                }
            }
        }

        [Test]
        public void Cat_AnyShotOnAnyHole_NeverStallsBeforeItsGoal()
        {
            // 덮칠 수도 없는 곳에서 0.5 s 넘게 서 있으면 낀 것이다. 볕에 누웠거나, 공이 갈 수 없는 자리에 섰거나, 공 앞에 다 왔으면 아니다.
            const int Patience = SimClock.TicksPerSecond / 2;
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var stroke = new Stroke(field, map);
                foreach (ShotInput shot in GolfBed.Spread(300))
                {
                    stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                    stroke.RunTo(stroke.LastTick);
                    if (stroke.Cat.Mode == CatMode.Napping) continue;
                    BallState rest = stroke.BallAt(stroke.LastTick);
                    if (field.IsForbiddenToCat(rest.X, rest.Y)) continue;
                    int still = 0;
                    for (int tick = SimClock.ToTicks(field.Tuning.CatStartDelay) + 1; tick <= stroke.LastTick; tick++)
                    {
                        CatState before = stroke.CatAt(tick - 1);
                        CatState cat = stroke.CatAt(tick);
                        bool isStill = Geometry.Distance(before.X, before.Y, cat.X, cat.Y) < 1e-6;
                        bool isWaiting = IsAtFuturePath(stroke, tick, cat, field.Tuning.CatStopDistance + 0.1);
                        still = isStill && !isWaiting ? still + 1 : 0;
                        Assert.Less(still, Patience, name + " 톡 " + shot.DirectionStep + "/" + shot.RangeStep + " 틱 " + tick + ": " + cat.X + ", " + cat.Y);
                    }
                }
            }
        }

        [Test]
        public void Walk_FromAnywhereToAnywhere_Arrives()
        {
            // 칸마다 홀 안의 여러 칸으로 걸어 본다. 허브 §17.1 의 "고양이는 영원히 끼지 않는다".
            const double Step = 6.8 * SimClock.Dt;
            const int Targets = 12;
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                for (int from = 0; from < map.CellCount; from += 3)
                {
                    for (int k = 0; k < Targets; k++)
                    {
                        int to = (int)((from * 31L + k * (long)map.CellCount / Targets) % map.CellCount);
                        double distance = map.CellDistance(from, to);
                        if (distance == double.MaxValue) continue;
                        Assert.IsTrue(Arrives(map, from, to, Step, (int)(1.3 * distance / Step) + 30), name + " " + from + " → " + to);
                    }
                }
            }
        }

        [Test]
        public void WalkMap_EveryCell_IsReachableFromTheTee_ByFootOrBox()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                int tee = map.CellNear(field.Hole.TeeX, field.Hole.TeeY);
                for (int cell = 0; cell < map.CellCount; cell++)
                {
                    double distance = map.CellDistance(tee, cell);
                    foreach (BoxData box in field.Hole.Boxes) distance = Math.Min(distance, map.CellDistance(map.CellNear(box.CatOutX, box.CatOutY), cell));
                    Assert.Less(distance, double.MaxValue, name + " 칸 " + map.CellX(cell) + ", " + map.CellY(cell));
                }
            }
        }

        // 벽 너머에 선 공까지 달리며 가장 오른쪽으로 간 자리
        private static double FarthestRight(Field field)
        {
            var track = new BallTrack();
            track.Roll(field, BallState.At(-3, 8, 0, 0.5));
            var chaser = new CatChaser(field, new WalkMap(field));
            chaser.Place(-3, 2, 0, false);
            double right = double.MinValue;
            for (int tick = 0; tick < 3 * SimClock.TicksPerSecond; tick++)
            {
                chaser.Step(tick, track);
                right = Math.Max(right, chaser.Cat.X);
            }

            Assert.AreEqual(8, chaser.Cat.Y, 0.6, "공까지 갔다");
            return right;
        }

        private static bool IsAtFuturePath(Stroke stroke, int tick, in CatState cat, double within)
        {
            for (int t = tick; t <= stroke.LastTick; t++)
            {
                if (Geometry.Distance(stroke.BallAt(t).X, stroke.BallAt(t).Y, cat.X, cat.Y) < within) return true;
            }

            return false;
        }

        private static bool Arrives(WalkMap map, int from, int to, double step, int limit)
        {
            double x = map.CellX(from);
            double y = map.CellY(from);
            for (int i = 0; i < limit; i++)
            {
                map.NextPoint(x, y, map.CellX(to), map.CellY(to), ref to, out double nextX, out double nextY);
                double length = Geometry.Distance(x, y, nextX, nextY);
                if (length <= step && nextX == map.CellX(to) && nextY == map.CellY(to)) return true;
                if (length < 1e-9) return false;
                double part = Math.Min(1.0, step / length);
                x += (nextX - x) * part;
                y += (nextY - y) * part;
            }

            return false;
        }
    }
}
