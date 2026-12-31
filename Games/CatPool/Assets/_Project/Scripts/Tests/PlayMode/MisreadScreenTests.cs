#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TMPro;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>처음 친 사람이 화면에서 막힌 곳 (M1 S6b): 겨눌 때의 흰 공, 내 차례에 거짓말이 되는 상대의 줄, 시계의 막다른 데.</summary>
    public sealed class MisreadScreenTests : MatchTestBase
    {
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Aiming_WithTheCueInReach_MarksNothingOnTheCue()
        {
            int seen = 0;
            for (ulong seed = 0; seed < 40 && seen < 3; seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(11, 40 + seed);
                PoolBot mind = MindOf(Play);
                while (Play.Stage != PlayStage.Over)
                {
                    if (Play.Stage == PlayStage.Aim)
                    {
                        for (int side = 0; side < PoolMatch.Sides; side++)
                        {
                            if (Play.Match.InReachOf(side) != BallSet.Cue) continue;
                            yield return null;
                            seen++;
                            Assert.IsNull(GameObject.Find("CueDropRing"), "칠 흰 공에 떨어진다는 테가 있다");
                            Assert.IsNull(GameObject.Find("WaitingLeg" + side), "칠 흰 공으로 앞발이 뻗어 있다");
                        }
                    }

                    Act(mind);
                    yield return null;
                }
            }

            Assert.Greater(seen, 0, "흰 공이 앞발 안에 있는 차례가 없었다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Board_WhenMyTurnBegins_TellsOnlyWhyItIsMine()
        {
            var told = new HashSet<PlayMomentKind>();
            for (ulong seed = 0; seed < 60 && told.Count < 2; seed++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(seed % 2 == 0 ? 11 : 3, 60 + seed);
                PoolBot mind = MindOf(Play);
                PlayMomentKind rivals = PlayMomentKind.Opened;
                Table.Happened += moment =>
                {
                    if (moment.Kind == PlayMomentKind.TurnSpent || moment.Kind == PlayMomentKind.AgainLost) rivals = moment.Side == MatchPlay.Rival ? moment.Kind : PlayMomentKind.Opened;
                };
                while (Play.Stage != PlayStage.Over)
                {
                    foreach (string mine in new[] { "BoardAgain", "BoardAgainLost", "BoardTurnSpent" })
                    {
                        if (Play.Turn == MatchPlay.Rival && Play.Match.LastShot.Shooter == MatchPlay.Rival && Play.Stage == PlayStage.RivalSeat) Assert.IsFalse(IsShown(mine), "상대의 일을 내 일처럼 적는다: " + mine);
                    }

                    if (Play.Stage == PlayStage.Aim && rivals != PlayMomentKind.Opened)
                    {
                        yield return null;
                        Assert.IsFalse(IsShown("BoardRivalAgain"), "내 차례인데 저쪽이 한 번 더 친다고 적혀 있다");

                        // 차례가 왜 왔는지는 남아도 된다. 그 줄은 "이제 내 차례다" 로 끝난다.
                        string why = rivals == PlayMomentKind.TurnSpent ? "BoardRivalTurnSpent" : "BoardRivalAgainLost";
                        Assert.IsTrue(IsShown("BoardLine") || IsShown(why), "내 차례에 다른 줄이 적혀 있다: " + rivals);
                        told.Add(rivals);
                        rivals = PlayMomentKind.Opened;
                    }

                    Act(mind);
                    yield return null;
                }
            }

            Assert.AreEqual(2, told.Count, "상대가 둘째를 넣거나 한 번 더를 잃는 일을 다 만나지 못했다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Clock_MarksTheHourOfTheUnfinishedMatch_AndKeepItGoesBackThere()
        {
            PassTheFirstRun();
            WinUntil(11);
            Services.Get<OneShotBook>().Solve(7);
            yield return OpenMatch(10, 5);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            yield return Press("MenuButton");
            Assert.IsNotNull(MarkOf(10), "하던 판의 표시");
            Assert.IsNull(MarkOf(9));
            yield return Press("Hour9");
            Assert.IsNotNull(MarkOf(10), "다른 시각을 골라도 남는다");
            yield return Press("PlayButton");
            yield return Press("FoldNoButton");
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text);
            Assert.IsNotNull(GameObject.Find("ResumeButton"), "이어 할 수 있는 카드로 돌아간다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Clock_TappingAClosedHour_SaysWhyAndGoesBackToTheCard([Values(11, 7)] int hour)
        {
            PassTheFirstRun();
            WinUntil(10);
            yield return OpenGame();
            Assert.IsNull(GameObject.Find("ClosedLine"));
            yield return Press("Hour" + hour);
            Assert.IsNotNull(GameObject.Find("ClosedLine"), "까닭");
            Assert.IsNotEmpty(GameObject.Find("ClosedLine").GetComponent<TMP_Text>().text);
            Assert.IsFalse(Table.HasScene, "엔딩이 열렸다");
            Assert.IsNotNull(GameObject.Find("PlayButton"), "지금 시각은 그대로 칠 수 있다");
            yield return WaitUntil(() => GameObject.Find("ClosedLine") == null, "카드로 돌아간다");
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text);
        }

        private static GameObject MarkOf(int hour)
        {
            Transform mark = GameObject.Find("Hour" + hour).transform.Find("Going");
            return mark != null && mark.GetComponent<UnityEngine.UI.Image>().enabled ? mark.gameObject : null;
        }

        private void Act(PoolBot mind)
        {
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
}
#endif
