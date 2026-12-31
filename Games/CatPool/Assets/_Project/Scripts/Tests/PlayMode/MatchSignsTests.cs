#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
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
        public IEnumerator Arc_DrawnEdge_IsWhereATouchingBallIsJustInReach([Values(9, 10, 11, 12, 6)] int hour)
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
            int aims = 0;
            int harmless = 0;
            for (ulong seed = 0; seed < 12; seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(NightHours.At((int)(seed % 4)), 700 + seed);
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
                        bool isPenalty = isLost && Play.Match.LastShot.IsAgainLost;
                        Assert.AreEqual(isLost, GameObject.Find("CueDropRing") != null, "흰 공이 떨어진다는 테");
                        Assert.AreEqual(isPenalty, GameObject.Find("LossCross") != null, "한 번 더를 잃는다는 가위표");
                        if (isPenalty) losses++;
                        else if (isLost) harmless++;
                    }

                    if (Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.RivalAim)
                    {
                        if (AgreeOnTurnPaws()) aims++;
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

            TestContext.WriteLine($"구멍 {pots}, 받기 {catches}, 그냥 {hits}, 흰 공을 잃음 {losses}, 떨어질 공 {drops}, 안 닿음 {misses}, 잃은 것 없이 돌아옴 {harmless}, 발자국 {aims}");
            CollectionAssert.DoesNotContain(new[] { pots, catches, hits, losses, drops, misses, harmless, aims }, 0, "만나지 못한 표시가 있다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator HeldSeat_ShowsTheHoleThatOpensAndTheHoleThatCloses()
        {
            yield return OpenMatch(10);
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
        public IEnumerator LostCue_IsStruckOutOnlyWhenItCostsAnotherShot()
        {
            bool hasCost = false;
            bool hasNoCost = false;
            for (ulong seed = 0; seed < 60 && !(hasCost && hasNoCost); seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(10, 500 + seed);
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
                        if (Play.Match.LastShot.IsAgainLost)
                        {
                            // 가위표는 흰 공이 떨어진 데에서 없어진 한 번 더로 와서 거기 멈춘다
                            Assert.AreEqual("BoardAgainLost", BoardSays());
                            yield return WaitUntil(() => CrossIsOnMyTurn(), "한 번 더를 지우는 가위표");
                            hasCost = true;
                        }
                        else
                        {
                            // 바로 넣고 차례를 다 썼으면 그 까닭이 먼저다
                            Assert.AreEqual(Play.Match.LastShot.Direct > 0 ? "BoardTurnSpent" : "BoardCueSpared", BoardSays());
                            Assert.IsNull(GameObject.Find("PotCross"), "잃은 것이 없으면 벌도 없다");
                            Assert.IsNull(GameObject.Find("TurnPaw0"));
                            hasNoCost = true;
                        }

                        Play.Sit(mind.ChooseSeat(Play.Match));
                    }
                    else if (Play.Stage == PlayStage.Seat)
                    {
                        Play.Sit(mind.ChooseSeat(Play.Match));
                    }
                }
            }

            Assert.IsTrue(hasCost && hasNoCost, "흰 공을 잃은 두 경우를 다 만나지 못했다");
        }

        [UnityTest]
        public IEnumerator MirrorCat_RingsTheBallItWillHitAndNothingElse_WhereverIHoldTheSeat()
        {
            const int Six = 6;
            yield return OpenMatch(Six);
            PoolBot mind = MindOf(Play);
            yield return PlayToMySeat(mind);
            for (int seat = 0; seat < Play.Setup.Table.PocketCount; seat++)
            {
                if (!Play.Match.CanSit(seat)) continue;
                Play.HoldSeat(seat);
                int ball = BallSet.None;
                yield return WaitUntil(() => Play.TryGetLook(out ball, out _), "비친 고양이의 눈길");
                yield return null;
                yield return null;
                Assert.Less(Vector2.Distance(GameObject.Find("LookBall").transform.position, BallPlace(ball)), Close);
                foreach (string hidden in new[] { "LookHole", "LookLanding", "LookHead", "LookDot0" }) Assert.IsNull(GameObject.Find(hidden), hidden);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator SeatPrompt_StandsOnlyWhileIChooseASeat([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [Values(640, 2048)] int width)
        {
            FreshStart(language);
            yield return OpenMatch(10, 7, width, width == 640 ? 1136 : 2732);
            Assert.IsFalse(IsShown("SeatPrompt"));
            PoolBot mind = MindOf(Play);
            yield return PlayToMySeat(mind);
            yield return null;
            yield return null;
            Assert.IsTrue(IsShown("SeatPrompt"));
            var prompt = GameObject.Find("SeatPrompt").GetComponent<TMP_Text>();
            Assert.AreEqual(TextOf(GameText.SeatPrompt), prompt.text);
            prompt.ForceMeshUpdate();
            Assert.AreEqual(2, prompt.textInfo.lineCount, prompt.text);
            Assert.IsFalse(prompt.isTextOverflowing, prompt.text);
            int mine = Play.Match.SeatOf(MatchPlay.Me);
            for (int seat = 0; seat < Play.Setup.Table.PocketCount; seat++)
            {
                bool isOpen = Play.Match.CanSit(seat) && seat != mine;
                Assert.AreEqual(isOpen, GameObject.Find("SeatCat" + seat) != null, "앉아 볼 수 있는 구멍의 옅은 고양이 " + seat);
            }

            Play.Sit(mine);
            yield return null;
            Assert.IsFalse(IsShown("SeatPrompt"));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator DirectPot_SaysAnotherShotForAMoment()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(10, 300 + seed);
                PoolBot mind = MindOf(Play);
                bool isAgain = false;
                Table.Happened += moment => isAgain |= moment.Kind == PlayMomentKind.Again && moment.Side == MatchPlay.Me;
                while (Play.Stage != PlayStage.Over && !isAgain)
                {
                    if (Play.Stage == PlayStage.Aim) ShootAs(mind);
                    else if (Play.Stage == PlayStage.Seat) Play.Sit(mind.ChooseSeat(Play.Match));
                    yield return null;
                }

                if (!isAgain) continue;
                Assert.AreEqual("BoardAgain", BoardSays());
                Assert.AreEqual(TextOf(GameText.BoardAgain), GameObject.Find("BoardAgain").GetComponent<TMP_Text>().text);
                yield return null;
                Assert.IsNull(GameObject.Find("TurnPaw0"), "새 발자국은 날아온 뒤에 선다");
                yield return WaitUntil(() => GameObject.Find("TurnPaw0") != null, "새로 생긴 발자국");
                yield return WaitUntil(() => BoardSays() == "BoardLine", "버릇의 줄로 돌아온다");
                Assert.AreEqual(TextOf(GameText.BoardTen), BoardLine().text);
                yield break;
            }

            Assert.Fail("바로 넣은 판이 없다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator BoardTexts_FitOnOneLine([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [Values(640, 750, 1170, 2048)] int width)
        {
            FreshStart(language);
            yield return OpenMatch(10, 7, width, width == 640 ? 1136 : width == 750 ? 1334 : width == 1170 ? 2532 : 2732);
            TMP_Text line = BoardLine();
            foreach (string key in new[] { GameText.BoardNine, GameText.BoardTen, GameText.BoardEleven, GameText.BoardTwelve, GameText.BoardOne, GameText.BoardTwo, GameText.BoardThree, GameText.BoardFour, GameText.BoardFive, GameText.BoardSix, GameText.BoardAgain, GameText.BoardAgainLost, GameText.BoardRivalFirst, GameText.BoardTurnSpent, GameText.BoardCueSpared, GameText.TipWhySit, GameText.TipHoldToSee })
            {
                line.text = TextOf(key);
                AgreeThatItFits(line);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator RivalFirst_AfterMyWin_SaysWhyUntilTheirFirstShot([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [Values(640, 750, 1170, 2048)] int width)
        {
            const int Easiest = 9;
            const int Next = 10;
            int height = width == 640 ? 1136 : width == 750 ? 1334 : width == 1170 ? 2532 : 2732;
            TMP_Text line = null;
            bool hasWon = false;
            for (ulong seed = 0; seed < 8 && !hasWon; seed++)
            {
                FreshStart(language);
                yield return OpenMatch(Easiest, 900 + seed, width, height);
                line = BoardLine();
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

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator SecondDirectPot_SaysThatTheTurnIsSpent()
        {
            for (ulong seed = 0; seed < 40; seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(10, 300 + seed);
                PoolBot mind = MindOf(Play);
                bool isSpent = false;
                Table.Happened += moment => isSpent |= moment.Kind == PlayMomentKind.TurnSpent && moment.Side == MatchPlay.Me;
                while (Play.Stage != PlayStage.Over && !isSpent)
                {
                    if (Play.Stage == PlayStage.Aim) ShootAs(mind);
                    else if (Play.Stage == PlayStage.Seat) Play.Sit(mind.ChooseSeat(Play.Match));
                    yield return null;
                }

                if (!isSpent) continue;
                Assert.AreEqual("BoardTurnSpent", BoardSays());
                Assert.AreEqual(TextOf(GameText.BoardTurnSpent), GameObject.Find("BoardTurnSpent").GetComponent<TMP_Text>().text);
                string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
                if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "TurnSpent.png"));
                yield return WaitUntil(() => BoardSays() == "BoardLine", "버릇의 줄로 돌아온다");
                yield break;
            }

            Assert.Fail("두 번 잇달아 바로 넣은 판이 없다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator FirstSeats_AtNine_SayOneTipEachAndNeverAgain()
        {
            FreshStart(SystemLanguage.Korean);
            yield return OpenMatch(9, 7);
            PoolBot mind = MindOf(Play);
            foreach (string tip in new[] { "TipWhySit", "TipHoldToSee" })
            {
                // 자리를 한 번만 고르고 끝나는 판도 있다. 못 한 말은 다음 9시 판이 한다.
                for (ulong seed = 20; Play.Stage != PlayStage.Seat; seed++)
                {
                    if (Play.Stage == PlayStage.Over) Assert.IsTrue(Hours.Open(9, seed));
                    mind = MindOf(Play);
                    while (Play.Stage != PlayStage.Seat && Play.Stage != PlayStage.Over)
                    {
                        if (Play.Stage == PlayStage.Aim) ShootAs(mind);
                        yield return null;
                    }
                }

                yield return WaitUntil(() => BoardSays() == tip, tip);
                Play.Sit(mind.ChooseSeat(Play.Match));
                yield return null;
                Assert.IsFalse(IsShown(tip), "앉으면 걷힌다");
            }

            Assert.IsTrue(Hours.Open(9, 8));
            yield return PlayToMySeat(MindOf(Play));
            for (float until = Time.time + 4f; Time.time < until;)
            {
                Assert.IsFalse(IsShown("TipWhySit") || IsShown("TipHoldToSee"), "두 번 말하지 않는다");
                yield return null;
            }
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

        private IEnumerator PlayToMySeat(PoolBot mind)
        {
            while (Play.Stage != PlayStage.Seat)
            {
                Assert.AreNotEqual(PlayStage.Over, Play.Stage);
                if (Play.Stage == PlayStage.Aim) yield return Decide(mind);
                yield return null;
            }
        }

        private void ShootAs(PoolBot mind)
        {
            Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
            Play.Aim(shot.DirectionX, shot.DirectionY);
            Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
        }

        // 칠판의 한 줄 자리에 비치는 것의 이름. 둘이 겹치면 안 된다
        private static string BoardSays() => string.Join(",", new[] { "BoardLine", "BoardAgain", "BoardAgainLost", "BoardTurnSpent", "BoardCueSpared", "TipWhySit", "TipHoldToSee" }.Where(IsShown));

        private static bool IsShown(string name) => GameObject.Find(name).GetComponent<TMP_Text>().canvasRenderer.GetAlpha() > 0f;

        private static TMP_Text BoardLine() => GameObject.Find("BoardLine").GetComponent<TMP_Text>();

        private static string TextOf(string key) => LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);

        private static void AgreeThatItFits(TMP_Text line)
        {
            line.ForceMeshUpdate();
            Assert.AreEqual(1, line.textInfo.lineCount, line.text);
            Assert.IsFalse(line.isTextOverflowing, line.text);

            // 줄을 안 바꾸는 글은 상자 밖으로 나가도 넘쳤다고 하지 않는다
            Assert.LessOrEqual(line.textBounds.size.x, line.rectTransform.rect.width + 0.5f, line.text);
        }

        // 발자국은 지금 칠 샷 하나뿐이고 차례인 쪽에만 선다. 날아오고 있거나 가위표가 지우고 있으면 보지 않는다 (false).
        private bool AgreeOnTurnPaws()
        {
            if (GameObject.Find("GivenPaw") != null || GameObject.Find("PotCross") != null) return false;
            int turn = Play.Match.Shooter;
            Assert.IsNotNull(GameObject.Find("TurnPaw" + turn), "이 차례의 발자국");
            Assert.IsNull(GameObject.Find("TurnPaw" + (1 - turn)), "쉬는 편의 발자국");
            return true;
        }

        private bool CrossIsOnMyTurn()
        {
            GameObject cross = GameObject.Find("PotCross");
            GameObject paw = GameObject.Find("TurnPaw0");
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
