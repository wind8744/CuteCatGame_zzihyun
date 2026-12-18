using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 카드나 훑기가 떠 있을 때부터 쥔 손가락: 시작하는 순간 바로 먹는다. 카드를 넘긴 누름은 밀치기로 새지 않는다.
    /// 시뮬레이터에서 첫 판에 3.5 초 동안 제자리였던 문제의 재현이다 (2026-12-15).
    /// </summary>
    public sealed class HeldFromCardTests : GameSceneTestBase
    {
        private const float QuickTimeScale = 4f;

        // 땅! 뒤에 이만큼(경기의 시간) 안에 반응해야 한다
        private const float ReactSeconds = 0.35f;

        // 사람이 톡 누르는 시간 (화면의 시간)
        private const float TapSeconds = 0.12f;

        private int _shoves;
        private bool _shovedBeforeRun;

        [UnityTest]
        public IEnumerator Stick_HeldSinceLineupCard_RunsAsSoonAsTheMatchStarts()
        {
            yield return OpenLineup();
            yield return HoldStickUp();
            yield return WaitForRun();

            float from = Director.World.Runner.Y;
            yield return WaitGameSeconds(ReactSeconds);
            Assert.Greater(Director.World.Runner.Y, from + 0.5f, "카드부터 쥐고 있던 스틱이 먹지 않는다");
        }

        [UnityTest]
        public IEnumerator Stick_HeldSinceSweep_RunsAsSoonAsTheMatchStarts()
        {
            yield return OpenLineup();
            yield return SkipTo(MatchStage.Sweep);
            yield return HoldStickUp();
            yield return WaitForRun();

            float from = Director.World.Runner.Y;
            yield return WaitGameSeconds(ReactSeconds);
            Assert.Greater(Director.World.Runner.Y, from + 0.5f, "훑는 동안 쥔 스틱이 먹지 않는다");
        }

        [UnityTest]
        public IEnumerator Shove_HeldSinceLineupCard_StartsWithTheMatchAndSkipsNothing()
        {
            yield return OpenLineup();
            Touch(2, TouchPhase.Began, CenterOf(ShoveButton));
            yield return null;
            yield return null;
            Assert.AreEqual(MatchStage.Lineup, Director.Stage, "넘길 수 있기 전의 누름은 카드를 넘기지 않는다");

            Time.timeScale = QuickTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Sweep, "훑기");
            Assert.Less(Director.StageTime, 0.5f);
            yield return WaitGameSeconds(0.5f);
            Assert.AreEqual(MatchStage.Sweep, Director.Stage, "쥐고만 있는 손가락이 훑기를 넘겨 버렸다");
            yield return WaitForRun();
            yield return WaitGameSeconds(ReactSeconds);
            Assert.AreEqual(1, _shoves, "쥐고 있던 단추가 시작하는 순간 먹지 않는다");
            Assert.IsFalse(_shovedBeforeRun);
        }

        [UnityTest]
        public IEnumerator ShoveTap_ThatSkipsCards_DoesNotShove_InEitherHalf()
        {
            yield return OpenLineup();
            yield return WaitUntil(() => Director.CanSkip, "넘길 수 있는 카드");
            yield return LongTapShove();
            Assert.AreEqual(MatchStage.Sweep, Director.Stage, "밀치기 자리의 누름도 카드를 넘긴다");
            yield return LongTapShove();
            yield return WaitForRun();
            yield return WaitGameSeconds(ReactSeconds);
            Assert.AreEqual(0, _shoves, "전반: 카드를 넘긴 누름이 밀치기로 샜다");

            // 전반에 달려 둔다: 간 거리가 없으면 후반이 첫 걸음에 끝난다
            yield return HoldStickUp();

            // 막는 턴에는 준비 동안에도 움직일 수 있어 더 새기 쉽다
            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Swap && Director.CanSkip, "교대 카드");
            Time.timeScale = 1f;
            Touch(1, TouchPhase.Ended, CenterOf(StickZone));
            yield return null;
            yield return null;
            _shoves = 0;
            yield return LongTapShove();
            Assert.AreEqual(MatchStage.Sweep, Director.Stage);
            yield return LongTapShove();
            Assert.AreNotEqual(MatchStage.Sweep, Director.Stage, "둘째 누름이 훑기를 넘긴다");
            yield return WaitForRun();
            yield return WaitGameSeconds(ReactSeconds);
            Assert.AreEqual(0, _shoves, "후반: 카드를 넘긴 누름이 밀치기로 샜다");
        }

        [UnityTest]
        public IEnumerator StickZoneTap_OnCard_SkipsIt()
        {
            yield return OpenLineup();
            yield return WaitUntil(() => Director.CanSkip, "넘길 수 있는 카드");
            yield return Tap(StickZone);
            Assert.AreEqual(MatchStage.Sweep, Director.Stage, "화면 어디를 눌러도 카드가 넘어간다");
        }

        private IEnumerator OpenLineup()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Assert.AreEqual(MatchStage.Lineup, Director.Stage);
            _shoves = 0;
            _shovedBeforeRun = false;
            Match.SimEventRaised += OnSimEventRaised;
        }

        private IEnumerator HoldStickUp()
        {
            Vector2 stick = CenterOf(StickZone);
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, stick + Vector2.up * Screen.height * 0.1f);
        }

        // 사람의 톡: 몇 프레임이 아니라 0.1 초 남짓 눌려 있다
        private IEnumerator LongTapShove()
        {
            Vector2 point = CenterOf(ShoveButton);
            Touch(2, TouchPhase.Began, point);
            yield return new WaitForSecondsRealtime(TapSeconds);
            Touch(2, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitForRun()
        {
            Time.timeScale = QuickTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Run, "출발");
            Time.timeScale = 1f;
        }

        private static IEnumerator WaitGameSeconds(float seconds)
        {
            float until = Time.time + seconds;
            yield return WaitUntil(() => Time.time >= until, "경기의 시간 " + seconds);
        }

        private void OnSimEventRaised(SimEvent e)
        {
            if (e.Type != SimEventType.ShoveStart || e.Actor != Director.PlayerCat) return;
            _shoves++;
            _shovedBeforeRun |= Director.Stage != MatchStage.Run;
        }
    }
}
