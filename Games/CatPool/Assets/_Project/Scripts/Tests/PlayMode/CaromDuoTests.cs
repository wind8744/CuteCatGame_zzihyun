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
using CatGames.CatPool.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>옆 당구대의 둘이서 (M2 §5.11): 손가락으로 목표를 고르고, 차례마다 폰을 넘기고, 혼자의 말을 쓰지 않고, 혼자의 기록을 건드리지 않는다.</summary>
    public sealed class CaromDuoTests : CaromTestBase
    {
        private static CaromBook Book => Services.Get<CaromBook>();

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Duo_ByFingers_FromTheBoardToTheResultAndBack([Values] CaromGame game)
        {
            yield return OpenBoard();
            yield return Press("DuoButton");
            var panel = Object.FindAnyObjectByType<CaromDuoPanel>();
            AssertNoSoloWords("고르기");
            if (game == CaromGame.Three)
            {
                yield return Press("GameThree");
                yield return Press("Cushions1");
            }

            yield return Press("Side0LessButton");
            yield return Press("Side0LessButton");
            Assert.AreEqual(CaromDeal.LeastTarget, panel.Deal.Target0, "더 줄지 않는다");
            yield return Press("Side1LessButton");
            yield return Press("Side1MoreButton");
            yield return Press("Side1LessButton");
            var wanted = new CaromDeal(game, 2, 2, game == CaromGame.Three ? 3 : 2);
            Assert.AreEqual(wanted, panel.Deal);
            yield return Press("DuoPlayButton");
            Assert.IsTrue(Round.IsDuo);
            Assert.AreEqual(wanted, Carom.Going.Deal);

            var decided = new HashSet<(int, CaromStage)>();
            CaromBot mind = MyMind();
            while (Round.Stage != CaromStage.Over)
            {
                yield return WaitUntil(() => Round.Stage == CaromStage.Pass || Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat || Round.Stage == CaromStage.Over, "차례");
                yield return null;
                if (Round.Stage == CaromStage.Over) break;
                int side = Round.Match.Shooter;
                CaromStage stage = Round.Stage;
                decided.Add((side, stage));
                AssertNoSoloWords(stage.ToString());
                for (int i = 0; i < CaromMatch.Sides; i++)
                {
                    Assert.AreEqual(stage == CaromStage.Pass && side == i, IsShown("PassLine" + i));
                    Assert.AreEqual(stage == CaromStage.Seat && side == i, IsShown("DuoSeat" + i));
                }

                Assert.IsFalse(IsShown("SeatPrompt"));
                if (stage == CaromStage.Pass) yield return TakeThePhoneHere();
                else if (stage == CaromStage.Seat) yield return SitAt(mind.ChooseSeat(Round.Match));

                // 한 편이 이어 쳐 끝내지 않게 넷에 한 번만 잘 친다
                else yield return PlayShot(Round.Match.ShotCount % 4 == 3 ? mind.ChooseShot(Round.Match).Shot : CaromShot.Toward(0.3, 1.0, 0.15));
                Assert.IsFalse(Round.Stage == stage && Round.Match.Shooter == side && Round.StageTime > 0.5, stage + " 에서 손가락이 안 들었다");
            }

            Assert.AreEqual(game == CaromGame.Four ? 6 : 4, decided.Count, "두 편이 저마다 받고, 치고, 사구면 앉는다");
            int winner = Round.Match.Winner;
            yield return WaitUntil(() => GameObject.Find("AgainButton") != null, "결과");
            Assert.AreEqual(TextOf(GameText.DuoWonOf(winner)), LabelOf("Verdict"));
            Assert.IsNull(GameObject.Find("NextBeadButton"));
            Assert.IsNull(GameObject.Find("WonBeads"), "둘이서에는 구슬이 없다");
            AssertNoSoloWords("결과");
            CaromPlay last = Round;
            yield return Press("AgainButton");
            yield return WaitUntil(() => Round != last && Round.Stage == CaromStage.Pass, "다음 판");
            Assert.AreEqual(1 - winner, Round.Match.Shooter, "진 쪽이 먼저 친다");
            ulong left = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            Assert.IsNull(Round);
            Assert.AreEqual(0, Book.LongestIn(game), "혼자의 기록이 바뀌었다");
            Assert.IsNull(Book.Solo);
            yield return Press("DuoButton");
            Assert.AreEqual(wanted, panel.Deal, "마지막으로 고른 것으로 열린다");
            yield return Press("DuoResumeButton");
            Assert.AreEqual(left, Round.Match.Fingerprint());
        }

        /// <summary>둘이서 치다 꺼지면 타이틀이 그 판을 말하고 그 판이 열린다. 스스로 떠난 판은 저절로 열리지 않고 혼자 하던 판이 앞이다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Title_AfterADuoWasCut_OffersIt_AndNotAfterItWasLeft()
        {
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Three, 0, 4, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            ulong solo = Round.Match.Fingerprint();
            Opener.OpenDuo(new CaromDeal(CaromGame.Four, 4, 5, 2), 6, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 2 && Round.Stage == CaromStage.Pass, 0);
            ulong duo = Round.Match.Fingerprint();
            string said = string.Format(TextOf(GameText.CaromDuoGoing), TextOf(GameText.NameOf(CaromGame.Four)), Round.ScoreOf(0), Round.ScoreOf(1));
            ColdStart(SystemLanguage.English);
            yield return OpenOnPhone(SceneNames.Title, 1170, 2532);
            Assert.AreEqual(said, LabelOf("CaromLine"));
            yield return OpenBoard();
            Assert.AreEqual(duo, Round.Match.Fingerprint());
            yield return WaitForStage(CaromStage.Pass);
            yield return Press("MenuButton");
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.AreEqual(solo, Round.Match.Fingerprint());
            yield return Press("MenuButton");
            yield return Press("DuoButton");

            // 다른 것을 고르면 접을지 묻는다
            yield return Press("Side0MoreButton");
            yield return Press("DuoPlayButton");
            yield return Press("DuoFoldNoButton");
            yield return Press("Side0LessButton");
            yield return Press("DuoResumeButton");
            Assert.AreEqual(duo, Round.Match.Fingerprint());
        }

        /// <summary>같은 자리를 두 번 두드려도 접겠다고 답한 것이 아니다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Play_TappedTwice_OnlyAsks([Values(0f, 0.2f)] float gap)
        {
            yield return OpenBoard();
            Opener.OpenDuo(new CaromDeal(CaromGame.Four, 4, 5, 2), 6, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            ulong going = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("DuoButton");
            yield return Press("Side0MoreButton");
            yield return TapTwice("DuoPlayButton", gap);
            Assert.IsNull(Round, "두 번째 톡이 하던 판을 접었다");
            Assert.IsNotNull(GameObject.Find("DuoFoldYesButton"), "아직 묻고 있다");
            yield return Press("DuoFoldNoButton");
            yield return Press("Side0LessButton");
            yield return Press("DuoResumeButton");
            Assert.AreEqual(going, Round.Match.Fingerprint());
        }

        /// <summary>자리를 고르던 때에 떠났다 이어도 폰을 먼저 넘기고, 받은 바로 그 톡의 둘째는 자리를 고르지 않는다 (M2 §5.11).</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Seat_AfterADuoWasCut_ComesAfterThePass()
        {
            yield return OpenBoard();
            Opener.OpenDuo(new CaromDeal(CaromGame.Four, 4, 4, 2), 6, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Stage == CaromStage.Seat, 0);
            ulong before = Round.Match.Fingerprint();
            int side = Round.Match.Shooter;
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.AreEqual(CaromStage.Pass, Round.Stage, "폰을 안 넘기고 자리를 고른다");
            Assert.IsTrue(IsShown("PassLine" + side));
            Assert.IsFalse(IsShown("DuoSeat" + side));
            yield return TakeThePhoneHere();
            Assert.AreEqual(CaromStage.Seat, Round.Stage);
            yield return TapSeatTooEarly(before);
            Assert.IsTrue(IsShown("DuoSeat" + side));
            Assert.IsFalse(IsShown("PassLine" + side));
            yield return WaitUntil(() => Round.StageTime > 0.45, "잠깐");
            yield return SitAt(SeatThatHolds());
            yield return WaitForStage(CaromStage.Pass);
            Assert.AreEqual(1 - side, Round.Match.Shooter, "앉으면 다음 편에게 폰이 간다");
        }

        /// <summary>앞 사람의 두 번째 톡이나 쥐고 있던 손가락은 폰을 받은 것이 아니다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pass_TakesOnlyAFreshTap_AfterAMoment()
        {
            yield return OpenBoard();
            Opener.OpenDuo(new CaromDeal(CaromGame.Four, 4, 4, 2), 6, CaromPlay.Me);
            yield return WaitUntil(() => Round.Stage == CaromStage.Pass, "넘기기");
            var middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f);
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Ended, middle);
            Assert.AreEqual(CaromStage.Pass, Round.Stage, "너무 이른 톡이 폰을 받는다");
            yield return WaitUntil(() => Round.StageTime > 0.6, "잠깐");
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Canceled, middle);
            Assert.AreEqual(CaromStage.Pass, Round.Stage, "끊긴 손가락이 폰을 받는다");
            yield return TakeThePhoneHere();
            Assert.AreEqual(CaromStage.Aim, Round.Stage);
            Assert.AreEqual(0, Round.Match.ShotCount);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator WholeMatches_NeverSpeakAsOnePlayer([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [Values] CaromGame game)
        {
            FreshStart(language);
            yield return OpenBoard();
            for (ulong seed = 0; seed < 4; seed++)
            {
                Opener.OpenDuo(new CaromDeal(game, 3, 3, 2 + (int)(seed % 2)), 40 + seed, (int)(seed / 2));
                CaromStage last = CaromStage.Opening;
                yield return PlayRound(null, () =>
                {
                    if (last != Round.Stage) AssertNoSoloWords(Round.Stage.ToString());
                    last = Round.Stage;
                    return false;
                }, 1 + (int)seed);
                yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
                AssertNoSoloWords("결과");
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Frames_OfAMatch_AllocateNothing([Values] CaromGame game)
        {
            yield return OpenBoard();
            Opener.OpenDuo(new CaromDeal(game, 6, 6, 3), 6, CaromPlay.Me);
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            MarkSaves(allocations);
            CaromBot mind = MyMind();
            CueCatWarmUp.Once(TablePlan.Of(Round.Setup.Table, Round.Setup.Tuning.BallRadius), Carom.Shapes);

            // 두 편이 한 번씩 친 뒤부터 잰다: 첫 샷은 JIT 와 소리의 준비가 섞인다
            for (int i = 0; i < 24 && Round.Match.Phase != CaromPhase.Over; i++)
            {
                yield return WaitUntil(IsMine, "차례");
                if (Round.Match.ShotCount >= 4) allocations.IsOn = true;
                if (Round.Stage == CaromStage.Pass) yield return TakeThePhoneHere();
                else if (Round.Stage == CaromStage.Seat) yield return SitAt(mind.ChooseSeat(Round.Match));
                else yield return PlayShot(CaromShot.Toward(Round.AimY + 0.3, -Round.AimX, 0.4, 0.3, 0.3));
                yield return WaitUntil(IsMine, "차례");
            }

            allocations.IsOn = false;
            TestContext.WriteLine(allocations.Report);
            Assert.Greater(allocations.Frames, 200);
            Assert.AreEqual(0, allocations.Count, allocations.Report);
            AssertSavesStaySmall(allocations);

            bool IsMine() => Round.Match.Phase == CaromPhase.Over || Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat || Round.Stage == CaromStage.Pass;
        }
    }
}
#endif
