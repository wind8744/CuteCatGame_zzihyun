#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using TMPro;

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
            int firsts = 0;
            int lasts = 0;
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
                        Assert.IsFalse(IsInReach(moment.Side, moment.Ball), "닿는 공을 헛친다");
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

                    if (Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.RivalAim)
                    {
                        AgreeOnTurnPaws();
                        if (Play.Match.IsLastOfTurn) lasts++;
                        else firsts++;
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

            TestContext.WriteLine($"구멍 {pots}, 받기 {catches}, 그냥 {hits}, 흰 공을 잃음 {losses}, 떨어질 공 {drops}, 안 닿음 {misses}, 한 번 더가 있음 {firsts}, 마지막 {lasts}");
            CollectionAssert.DoesNotContain(new[] { pots, catches, hits, losses, drops, misses, firsts, lasts }, 0, "만나지 못한 표시가 있다");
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

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator LostCue_StrikesOutTheTurnNotTheScore()
        {
            for (ulong seed = 0; seed < 40; seed++)
            {
                ColdStart(SystemLanguage.Korean);
                yield return OpenMatch(1, 500 + seed);
                PoolBot mind = MindOf(Play);
                while (Play.Stage != PlayStage.Over)
                {
                    yield return null;
                    if (Play.Stage == PlayStage.Aim)
                    {
                        Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                        Play.Aim(shot.DirectionX, shot.DirectionY);
                        Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                    }
                    else if (Play.Stage == PlayStage.Seat && Play.Match.LastShot.CueLoss != CueLoss.None)
                    {
                        // 가위표는 흰 공이 떨어진 데에서 내 발자국으로 와서 거기 멈춘다
                        yield return WaitUntil(() => CrossIsOnMyTurn(), "차례를 지우는 가위표");
                        yield break;
                    }
                    else if (Play.Stage == PlayStage.Seat)
                    {
                        Play.Sit(mind.ChooseSeat(Play.Match));
                    }
                }
            }

            Assert.Fail("흰 공을 잃은 판이 없다");
        }

        [UnityTest]
        public IEnumerator MirrorCat_LooksAtMyCat_WhereverIHoldTheSeat()
        {
            const int Six = 4;
            yield return OpenMatch(Six);
            Assert.IsFalse(Play.Mind.HasLook);
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Seat)
            {
                Assert.AreNotEqual(PlayStage.Over, Play.Stage);
                if (Play.Stage == PlayStage.Aim) yield return Decide(mind);
                yield return null;
            }

            yield return null;
            Assert.IsNull(GameObject.Find("LookBall"), "공은 보지 않는다");
            Assert.Less(Vector2.Distance(GameObject.Find("LookHole").transform.position, HoleOf(Play.Match.SeatOf(0))), Close);
            for (int seat = 0; seat < Play.Setup.Table.PocketCount; seat++)
            {
                if (!Play.Match.CanSit(seat)) continue;
                Play.HoldSeat(seat);
                yield return null;
                yield return null;
                Assert.Less(Vector2.Distance(GameObject.Find("LookHole").transform.position, HoleOf(seat)), Close);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RivalFirst_AfterMyWin_SaysWhyUntilTheirFirstShot([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [Values(640, 750, 1170, 2048)] int width)
        {
            const int Easiest = 0;
            const int Next = 1;
            int height = width == 640 ? 1136 : width == 750 ? 1334 : width == 1170 ? 2532 : 2732;
            TMP_Text line = null;
            bool hasWon = false;
            for (ulong seed = 0; seed < 8 && !hasWon; seed++)
            {
                ColdStart(language);
                yield return OpenMatch(Easiest, 900 + seed, width, height);
                line = GameObject.Find("BoardLine").GetComponent<TMP_Text>();
                yield return PlayToTheEnd();
                hasWon = Play.ScoreOf(MatchPlay.Me) > Play.ScoreOf(MatchPlay.Rival);
            }

            Assert.IsTrue(hasWon, "이긴 판이 없다");
            Hours.Open(Next, 900);
            yield return WaitForStage(PlayStage.RivalAim);
            Assert.AreEqual(TextOf(GameText.BoardRivalFirst), line.text);
            Assert.AreEqual(MatchPlay.Rival, Play.Match.Shooter);
            AgreeThatItFits(line);
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "RivalFirst_" + width + "_" + language + ".png"));
            yield return WaitUntil(() => Play.Stage != PlayStage.RivalAim, "상대의 첫 샷");
            yield return null;
            Assert.AreEqual(TextOf(GameText.BoardTen), line.text);
            AgreeThatItFits(line);
        }

        private IEnumerator PlayToTheEnd()
        {
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Over)
            {
                yield return null;
                if (Play.Stage == PlayStage.Seat)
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

        private static string TextOf(string key) => LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);

        private static void AgreeThatItFits(TMP_Text line)
        {
            line.ForceMeshUpdate();
            Assert.AreEqual(1, line.textInfo.lineCount, line.text);
            Assert.IsFalse(line.isTextOverflowing, line.text);
        }

        // 켜져 있는 발자국의 수가 이 차례에 칠 수 있는 샷의 수다. 쉬는 편에는 없다.
        private void AgreeOnTurnPaws()
        {
            int turn = Play.Match.Shooter;
            Assert.AreEqual(Play.Match.IsLastOfTurn ? 1 : Play.MostShots - Play.Match.RunLength, Play.ShotsLeft);
            Assert.AreEqual(Play.ShotsLeft, CountPaws(turn), "이 차례의 발자국");
        }

        private int CountPaws(int side)
        {
            int count = 0;
            for (int i = 0; i < Play.MostShots; i++) if (GameObject.Find("TurnPaw" + side + "_" + i) != null) count++;
            return count;
        }

        private bool CrossIsOnMyTurn()
        {
            GameObject cross = GameObject.Find("PotCross");
            GameObject paw = GameObject.Find("TurnPaw0_" + (Play.MostShots - 1));
            return cross != null && paw != null && Vector2.Distance(cross.transform.position, paw.transform.position) < Close;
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
