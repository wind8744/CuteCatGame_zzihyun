using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>임시 판의 씬을 키보드로 한 경기 돈다 (M1 S1).</summary>
    public sealed class ProtoMatchTests : ProtoSceneTestBase
    {
        private const float FastTimeScale = 12f;

        [UnityTest]
        public IEnumerator Proto_KeyboardHeldForward_RunnerLeavesStartAfterPrep()
        {
            yield return LoadProto();
            Assert.IsTrue(Director.PlayerRuns, "전제: 전반에는 우리가 달린다");
            float startY = Director.World.Runner.Y;

            Hold(Key.W);
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.World.ClockSeconds > 0.5f, "전반의 0.5초");

            Assert.Greater(Director.World.Runner.Y, startY + 1f, "W 를 누르면 깃발 고양이가 앞으로 간다");
        }

        [UnityTest]
        public IEnumerator Proto_SpaceTapped_PlayerCatShoves()
        {
            yield return LoadProto();
            yield return WaitUntil(() => Director.Stage == MatchStage.Run, "전반의 시작");
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            Assert.AreEqual(0f, me.Cooldown, "전제: 아직 밀치지 않았다");

            Hold(Key.Space);
            yield return null;
            yield return null;
            Hold();
            yield return WaitUntil(() => me.Cooldown > 0f, "밀치기의 쿨다운");
        }

        [UnityTest]
        public IEnumerator Proto_PlayedOnFastForward_ReachesResultThenRestartsOnR()
        {
            yield return LoadProto();
            Time.timeScale = FastTimeScale;

            Hold(Key.W, Key.Space);
            yield return WaitUntil(() => Director.Stage == MatchStage.Result, "경기의 결과");

            Assert.AreEqual(1, Director.Half);
            Assert.IsTrue(Director.HasFirstRecord);
            Assert.Greater(Director.FirstRecord.Ticks, 0);
            bool firstWins = MatchRules.FirstTeamWins(Director.FirstRecord, Director.SecondRecord, true);
            Assert.AreEqual(firstWins, Director.PlayerWon);

            Hold(Key.R);
            yield return WaitUntil(() => Director.Stage == MatchStage.Prep && Director.Half == 0, "R 로 다시 하기");
            Hold();
        }

        [UnityTest]
        public IEnumerator Proto_TabPressed_PlayerBlocksFirst()
        {
            yield return LoadProto();

            Hold(Key.Tab);
            yield return WaitUntil(() => !Director.PlayerRuns, "Tab 으로 순서 바꾸기");
            Hold();

            Assert.AreEqual(MatchStage.Prep, Director.Stage);
            Assert.AreEqual(2, Director.PartnerCat, "막는 턴에는 짝꿍이 함께 선다");
        }
    }
}
