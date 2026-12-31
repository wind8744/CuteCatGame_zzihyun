#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>판 위의 표시가 규칙과 같은 말을 하는지 (허브 §6.4). 화면에 켜진 그림을 이름으로 찾아 규칙이 답한 것과 견준다.</summary>
    public sealed class MatchSignsTests : MatchTestBase
    {
        private const float Close = 0.002f;

        [UnityTest]
        public IEnumerator Arc_DrawnEdge_IsWhereATouchingBallIsJustInReach([Values(0, 1, 2, 3, 4)] int hour)
        {
            yield return OpenMatch(hour);
            yield return WaitForStage(PlayStage.Aim);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                Mesh rim = GameObject.Find("Arc" + side + "Rim").GetComponent<MeshFilter>().sharedMesh;
                Vector2 hole = HoleOf(Play.SeatOf(side));
                float edge = 0f;
                foreach (Vector3 point in rim.vertices) edge = Mathf.Max(edge, ((Vector2)point - hole).magnitude);
                Assert.AreEqual(Play.Setup.ReachOf(side), edge + Play.Setup.Tuning.BallRadius, 1e-4, "편 " + side);
            }
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Signs_ThroughWholeMatches_SayWhatTheRulesSay()
        {
            int pots = 0;
            int catches = 0;
            int hits = 0;
            int losses = 0;
            int drops = 0;
            int misses = 0;
            for (ulong seed = 0; seed < 12; seed++)
            {
                ColdStart(SystemLanguage.Korean);
                yield return OpenMatch((int)(seed % 4), 700 + seed);
                PoolBot mind = MindOf(Play);
                int scoreBefore = 0;
                Table.Happened += moment =>
                {
                    int score = Play.ScoreOf(0) + Play.ScoreOf(1);
                    if (moment.Kind == PlayMomentKind.Missed)
                    {
                        misses++;
                        Assert.AreEqual(scoreBefore, score);
                        Assert.IsFalse(Play.IsInReach(moment.Side, moment.Ball), "닿는 공을 헛친다");
                    }

                    scoreBefore = score;
                };
                while (Play.Stage != PlayStage.Over)
                {
                    yield return null;
                    if (Play.Stage == PlayStage.Hush)
                    {
                        for (int side = 0; side < PoolMatch.Sides; side++)
                        {
                            int ball = Play.DropOf(side);
                            GameObject ring = GameObject.Find("DropRing" + side);
                            Assert.AreEqual(ball > BallSet.Cue, ring != null, "떨어질 공의 고리");
                            if (ring == null) continue;
                            drops++;
                            Assert.Less(Vector2.Distance(ring.transform.position, BallPlace(ball)), Close);
                        }

                        bool isLost = Play.DropOf(0) == BallSet.Cue || Play.DropOf(1) == BallSet.Cue;
                        Assert.AreEqual(isLost, GameObject.Find("LossCross") != null, "흰 공을 잃는다는 가위표");
                        if (isLost) losses++;
                    }

                    if (Play.Stage == PlayStage.Seat && Play.TryGetLook(out int aimed, out int pocket) && aimed != BallSet.None)
                    {
                        bool isCatch = pocket == Play.Match.SeatOf(1);
                        bool isPot = !isCatch && pocket != PoolMatch.NoSeat;
                        GameObject holeRing = GameObject.Find("LookHole");
                        Assert.Less(Vector2.Distance(GameObject.Find("LookBall").transform.position, BallPlace(aimed)), Close);
                        Assert.AreEqual(isPot, holeRing != null, "노리는 구멍의 고리");
                        Assert.AreEqual(isCatch, GameObject.Find("LookLanding") != null, "받을 자리");
                        if (isPot) Assert.Less(Vector2.Distance(holeRing.transform.position, HoleOf(pocket)), Close);
                        if (isPot) pots++;
                        else if (isCatch) catches++;
                        else hits++;
                    }

                    if (Play.Stage == PlayStage.Seat && Play.StageTime > 0.3)
                    {
                        Play.Sit(mind.ChooseSeat(Play.Match));
                    }
                    else if (Play.Stage == PlayStage.Aim)
                    {
                        Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                        Play.Aim(shot.DirectionX, shot.DirectionY);
                        Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                    }
                }
            }

            TestContext.WriteLine($"구멍 {pots}, 받기 {catches}, 그냥 {hits}, 흰 공을 잃음 {losses}, 떨어질 공 {drops}, 안 닿음 {misses}");
            Assert.Greater(Math.Min(Math.Min(pots, catches), Math.Min(hits, Math.Min(losses, Math.Min(drops, misses)))), 0, "만나지 못한 표시가 있다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator HeldSeat_ShowsTheHoleThatOpensAndTheHoleThatCloses()
        {
            yield return OpenMatch(1);
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Seat)
            {
                Assert.AreNotEqual(PlayStage.Over, Play.Stage);
                if (Play.Stage == PlayStage.Aim) yield return Decide(mind);
                yield return null;
            }

            int left = Play.Match.SeatOf(0);
            int held = PoolMatch.NoSeat;
            for (int i = 0; i < Play.Setup.Table.PocketCount; i++) if (i != left && Play.Match.CanSit(i)) held = i;
            Assert.IsNull(GameObject.Find("OpenRays"));
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Began, SeatPixel(held));
            yield return null;
            Assert.Less(Vector2.Distance(GameObject.Find("OpenRays").transform.position, HoleOf(left)), Close);
            Assert.Less(Vector2.Distance(GameObject.Find("LeftRing").transform.position, HoleOf(left)), Close);
            Assert.Less(Vector2.Distance(GameObject.Find("HeldRing").transform.position, HoleOf(held)), Close);
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Ended, SeatPixel(held));
            yield return null;
            yield return null;
            Assert.IsNull(GameObject.Find("OpenRays"));
            Assert.AreEqual(held, Play.Match.SeatOf(0));
        }

        private Vector2 BallPlace(int ball)
        {
            Play.BallAt(ball, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }

        private Vector2 HoleOf(int pocket) => new Vector2((float)Play.Setup.Table.PocketAt(pocket).X, (float)Play.Setup.Table.PocketAt(pocket).Y);
    }
}
#endif
