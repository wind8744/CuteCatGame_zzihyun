#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>옆 당구대로 들어가는 길과 구슬판 (M2 §5.1, §5.2, §5.11): 타이틀에서 손가락으로 들어가 배우고, 이겨서 구슬을 얻고, 접고, 이어 한다.</summary>
    public sealed class CaromBoardTests : CaromTestBase
    {
        private static CaromBook Book => Services.Get<CaromBook>();

        /// <summary>처음 간 사람의 길: 타이틀 → 구슬판 → 연습 셋 → 모찌의 첫 칸. 꺼졌다 켜면 타이틀이 하던 판을 말하고 그 판이 바로 열린다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator FirstVisit_ByFingers_LearnsPlaysAndComesBack([Values] CaromGame game)
        {
            yield return OpenOnPhone(SceneNames.Title, 1170, 2532);
            Assert.AreEqual(TextOf(GameText.CaromGames), LabelOf("CaromLine"));
            yield return Press("CaromButton");
            yield return WaitForScene(SceneNames.Carom);
            yield return TakeCarom();
            Assert.IsNull(Round, "구슬판에서 시작한다");
            if (game == CaromGame.Three) yield return Press("GameThree");
            Assert.AreEqual(new CaromCell(game, 0, 0), Board.Picked);
            yield return Press("PlayButton");
            Assert.AreEqual((int)game * 3, Opener.Lesson, "처음 하는 놀이는 연습부터다");
            for (int i = 0; i < 3; i++)
            {
                yield return WaitForStage(CaromStage.Aim);
                yield return MissLesson();
                yield return WaitUntil(() => Round.Tries == 1, "다시 놓기");
                yield return Press("LessonSkipButton");
            }

            yield return WaitUntil(() => Round.Lesson == null, "첫 판");
            Assert.IsTrue(Book.IsTaught(game));
            Assert.AreEqual(new CaromCell(game, 0, 0), Carom.Going.Cell);
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            ulong going = Round.Match.Fingerprint();
            string said = string.Format(TextOf(GameText.CaromGoing), TextOf(GameText.NameOf(game)), Round.ScoreOf(0), Round.ScoreOf(1));

            ColdStart(SystemLanguage.English);
            yield return OpenOnPhone(SceneNames.Title, 1170, 2532);
            Assert.AreEqual(said, LabelOf("CaromLine"));
            Assert.IsNotNull(GameObject.Find("StartButtonText"), "시작은 밤의 것이다");
            yield return Press("CaromButton");
            yield return WaitForScene(SceneNames.Carom);
            yield return TakeCarom();
            Assert.AreEqual(going, Round.Match.Fingerprint());

            // 메뉴는 구슬판이고, 구슬판의 뒤로가 타이틀이다
            yield return Press("MenuButton");
            Assert.IsNull(Round);
            Assert.AreEqual(game, Board.Picked.Game);
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Round.Match.Fingerprint());
            yield return Press("MenuButton");
            yield return Press("BeadsBackButton");
            yield return WaitForScene(SceneNames.Title);
        }

        /// <summary>이기면 그 칸의 구슬이 날아와 꿰이고 다음 구슬로 바로 간다. 흔들림 줄이기면 날지 않는다. 지면 구슬은 없고 내가 먼저 다시 친다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Result_GivesTheBead_AndLeadsOn([Values] CaromGame game, [Values] bool isCalm)
        {
            Services.Get<DeviceSettings>().SetReduceShake(isCalm);
            yield return OpenBoard();
            var cell = new CaromCell(game, 0, 0);
            yield return PlayToResult(cell, false);
            Assert.IsNull(GameObject.Find("NextBeadButton"));
            Assert.IsFalse(Object.FindAnyObjectByType<WonBeads>().IsFlying);
            Assert.IsFalse(Book.HasBead(cell));
            CaromPlay lost = Round;
            yield return Press("AgainButton");
            Assert.AreNotSame(lost, Round);
            Assert.AreEqual(cell, Carom.Going.Cell);
            Assert.AreEqual(CaromPlay.Me, Round.Match.Shooter, "진 쪽이 먼저 친다");

            yield return PlayToResult(cell, true);
            Assert.IsNull(GameObject.Find("AgainButton"), "이겼으면 다음 구슬이다");
            Assert.AreEqual(!isCalm, Object.FindAnyObjectByType<WonBeads>().IsFlying);
            Assert.AreEqual(!isCalm, GameObject.Find("FlyingBead") != null);
            yield return WaitUntil(() => !Object.FindAnyObjectByType<WonBeads>().IsFlying, "구슬이 꿰인다");
            yield return null;
            Assert.IsNull(GameObject.Find("FlyingBead"));
            Assert.IsTrue(Book.HasBead(cell));
            yield return Press("NextBeadButton");
            Assert.AreEqual(new CaromCell(game, 0, 1), Carom.Going.Cell);
            Assert.AreEqual(CaromPlay.Rival, Round.Match.Shooter);

            // 구슬판에서도 그 칸이 얻은 칸이다
            yield return Press("MenuButton");
            Assert.AreEqual(new CaromCell(game, 0, 1), Board.Picked);
            yield return Press("Bead00");
            Assert.AreEqual(cell, Board.Picked);
        }

        /// <summary>아직 안 열린 칸은 골라지지 않고 까닭을 잠깐 말한다.</summary>
        [UnityTest]
        public IEnumerator ClosedCell_SaysWhy_AndStaysUnpicked()
        {
            yield return OpenBoard();
            yield return Press("Bead11");
            Assert.AreEqual(new CaromCell(CaromGame.Four, 0, 0), Board.Picked);
            Assert.IsNotNull(GameObject.Find("Closed"));
            Assert.IsNull(GameObject.Find("Terms"));
            yield return WaitUntil(() => GameObject.Find("Closed") == null, "목표가 돌아온다");
            Assert.IsNotNull(GameObject.Find("Terms"));
            yield return Press("Bead20");
            Assert.AreEqual(new CaromCell(CaromGame.Four, 2, 0), Board.Picked, "세 고양이의 첫 칸은 처음부터 열려 있다");
        }

        /// <summary>하던 판이 있는데 다른 칸을 시작하면 접을지 묻는다. 그대로 두면 그대로고, 접으면 새 판이다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Fold_IsAskedOnlyOverAnUnfinishedMatch()
        {
            Book.Teach(CaromGame.Four);
            Book.Teach(CaromGame.Three);
            yield return OpenBoard();
            yield return Press("PlayButton");
            Assert.IsNotNull(Round, "하던 판이 없으면 안 묻는다");
            yield return PlayRound(null, () => Round.Match.ShotCount > 0 && Round.Stage == CaromStage.Aim, 0);
            ulong going = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            Assert.IsNotNull(GameObject.Find("ResumeButton"));
            yield return Press("Bead10");
            Assert.IsNull(GameObject.Find("ResumeButton"));
            yield return Press("PlayButton");
            Assert.IsNull(Round);
            yield return Press("BeadsFoldNoButton");
            Assert.IsNull(Round);
            Assert.AreEqual(going, FingerprintOf(Book.Solo));
            yield return Press("GameThree");
            yield return Press("PlayButton");
            yield return Press("BeadsFoldYesButton");
            Assert.AreEqual(new CaromCell(CaromGame.Three, 0, 0), Carom.Going.Cell);
            ColdStart(SystemLanguage.English);
            Assert.AreEqual(new CaromCell(CaromGame.Three, 0, 0), Book.Solo.Cell, "접은 판이 저장에 남았다");
        }

        /// <summary>같은 자리를 두 번 두드려도 물음에 답한 것이 아니고, 다음 화면의 것을 누른 것도 아니다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TwoQuickTaps_AnswerNothing_AndOpenNothingMore([Values(0f, 0.2f)] float gap)
        {
            Book.Teach(CaromGame.Four);
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Four, 0, 5, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 0 && Round.Stage == CaromStage.Aim, 0);
            ulong going = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("Bead10");
            yield return TapTwice("PlayButton", gap);
            Assert.IsNull(Round, "두 번째 톡이 하던 판을 접었다");
            Assert.AreEqual(going, FingerprintOf(Book.Solo));
            Assert.IsNotNull(GameObject.Find("BeadsFoldYesButton"), "아직 묻고 있다");

            // "그대로 둔다" 의 자리 밑에는 "둘이서" 가 있다
            yield return Press("Bead10");
            yield return Press("PlayButton");
            yield return TapTwice("BeadsFoldNoButton", gap, 0.6f);
            Assert.IsNotNull(GameObject.Find("PlayButton"), "두 번째 톡이 둘이서로 갔다");

            // 둘이서의 "시작" 은 구슬판의 "둘이서" 와, 뒤로는 구슬판의 뒤로와 같은 데 있다
            yield return Press("PlayButton");
            yield return Press("BeadsFoldNoButton");
            yield return TapTwice("DuoButton", gap);
            Assert.IsNull(Round, "두 번째 톡이 둘이서를 시작했다");
            Assert.IsNotNull(GameObject.Find("DuoPlayButton"));
            yield return TapTwice("CaromDuoBackButton", gap);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(SceneNames.Carom, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            Assert.IsFalse(Services.Get<ISceneFlow>().IsLoading, "두 번째 톡이 타이틀로 나갔다");
            Assert.AreEqual(going, FingerprintOf(Book.Solo));
        }

        /// <summary>하던 사구가 있는 채 안 배운 삼구를 시작한다: 접을지 묻고, 접으면 판이 저장에서도 사라지고 연습을 지나 첫 판이다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NewGame_OverAnUnfinishedMatch_FoldsItThenTeaches()
        {
            yield return LeaveAFourUnfinished();
            yield return Press("GameThree");
            yield return Press("PlayButton");
            Assert.IsNull(Round, "묻지 않고 접었다");
            yield return Press("BeadsFoldYesButton");
            Assert.AreEqual(3, Opener.Lesson, "안 배운 놀이는 연습부터다");
            Assert.IsNull(Book.Solo);

            // 연습하다 꺼져도 접은 판은 돌아오지 않는다
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.IsNull(Round);
            Assert.IsNull(Book.Solo, "접은 판이 저장에 남았다");
            Assert.IsFalse(Book.IsTaught(CaromGame.Three));
            yield return Press("GameThree");
            yield return Press("PlayButton");
            yield return SkipTheLessons(3);
            yield return WaitUntil(() => Round.Lesson == null, "첫 판");
            Assert.AreEqual(new CaromCell(CaromGame.Three, 0, 0), Carom.Going.Cell);
            Assert.IsTrue(Book.IsTaught(CaromGame.Three));
        }

        /// <summary>같은 데서 "연습" 을 누르면 하던 판은 접히지 않고, 끝나면 배운 것으로 적히고 구슬판이다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NewGame_OnlyItsLessons_KeepsTheUnfinishedMatch()
        {
            yield return LeaveAFourUnfinished();
            ulong going = FingerprintOf(Book.Solo);
            yield return Press("GameThree");
            yield return Press("LessonsButton");
            yield return SkipTheLessons(3);
            Assert.IsNull(Round, "하던 판 위에 첫 판을 열었다");
            Assert.AreEqual(CaromGame.Three, Board.Picked.Game);
            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Book.IsTaught(CaromGame.Three));
            yield return OpenBoard();
            Assert.AreEqual(going, Round.Match.Fingerprint());
        }

        /// <summary>나가는 동안에는 함께 대고 있던 다른 손가락도 구슬판의 아무것도 누르지 않는다. 못 나갔으면 다시 눌린다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Leaving_LocksTheBoard_UntilItFails([Values] bool isFailing)
        {
            Book.Teach(CaromGame.Four);
            if (isFailing)
            {
                Services.Unregister<ISceneFlow>();
                Services.Register<ISceneFlow>(new StuckFlow());
                LogAssert.Expect(LogType.Exception, new Regex("막힌 길"));
            }

            yield return OpenBoard();
            var flow = Services.Get<ISceneFlow>();
            yield return WaitToListen();
            const int Other = 2;
            yield return TouchAt(1, TouchPhase.Began, PixelOf(GameObject.Find("BeadsBackButton")));
            yield return TouchAt(Other, TouchPhase.Began, PixelOf(GameObject.Find("PlayButton")));
            QueueTouch(1, TouchPhase.Ended, PixelOf(GameObject.Find("BeadsBackButton")));
            yield return TouchAt(Other, TouchPhase.Ended, PixelOf(GameObject.Find("PlayButton")));
            if (!isFailing)
            {
                Assert.IsNull(Round, "나가면서 판을 열었다");
                yield return WaitForScene(SceneNames.Title);
                Assert.IsNull(Book.Solo);
                yield break;
            }

            yield return WaitUntil(() => !flow.IsLoading, "길이 막혔다");
            Assert.IsNull(Round, "나가면서 판을 열었다");
            yield return Press("PlayButton");
            Assert.IsNotNull(Round, "못 나갔는데 잠긴 채다");
        }

        private IEnumerator LeaveAFourUnfinished()
        {
            Book.Teach(CaromGame.Four);
            yield return OpenBoard();
            yield return Press("PlayButton");
            yield return PlayRound(null, () => Round.Match.ShotCount > 0 && Round.Stage == CaromStage.Aim, 0);
            yield return Press("MenuButton");
        }

        private IEnumerator SkipTheLessons(int first)
        {
            for (int i = first; i < first + 3; i++)
            {
                Assert.AreEqual(i, Opener.Lesson);
                yield return WaitForStage(CaromStage.Aim);
                yield return MissLesson();
                yield return WaitUntil(() => Round.Tries == 1, "다시 놓기");
                yield return Press("LessonSkipButton");
            }
        }

        // 잠깐 부르다가 못 부르는 길
        private sealed class StuckFlow : ISceneFlow
        {
            public string CurrentScene => SceneNames.Carom;
            public bool IsLoading { get; private set; }

            public event Action<string> SceneLoaded
            {
                add { }
                remove { }
            }

            public async Awaitable LoadAsync(string sceneName)
            {
                IsLoading = true;
                await Awaitable.WaitForSecondsAsync(0.1f);
                IsLoading = false;
                throw new InvalidOperationException("막힌 길");
            }
        }

        /// <summary>다시 보는 연습은 하던 판을 접지 않고, 끝나면 구슬판으로 온다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator LessonsAgain_KeepTheMatch_AndComeBackToTheBoard()
        {
            Book.Teach(CaromGame.Four);
            yield return OpenBoard();
            yield return Press("PlayButton");
            yield return PlayRound(null, () => Round.Match.ShotCount > 0 && Round.Stage == CaromStage.Aim, 0);
            ulong going = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("LessonsButton");
            yield return SkipTheLessons(0);

            Assert.IsNull(Round);
            Assert.IsFalse(Opener.IsGettingReady);
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Round.Match.Fingerprint());
        }

        /// <summary>"여기서는 쿠션 셋이다" 는 그런 판에서 내가 처음 칠 때까지만 나온다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ThreeCushions_AreToldUntilIHavePlayedOne()
        {
            yield return OpenBoard();
            Opener.Open(1, CaromGame.Three, 0, 5, CaromPlay.Me);
            yield return null;
            Assert.IsTrue(IsShown("BoardThree"));
            Opener.Open(1, CaromGame.Three, 0, 5, CaromPlay.Me);
            yield return null;
            Assert.IsTrue(IsShown("BoardThree"), "아직 안 쳤다");
            yield return PlayRound(null, () => Round.Match.ShotCount > 0);
            Opener.Open(1, CaromGame.Three, 0, 5, CaromPlay.Me);
            yield return null;
            Assert.IsFalse(IsShown("BoardThree"));
        }

        /// <summary>자리를 고르던 때에 떠났다 이으면 고를 자리가 바로 서되, 이어 하기의 두 번째 톡은 자리를 고르지 않는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Seat_AfterComingBack_IgnoresTheEarlyTap()
        {
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Four, 0, 5, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Stage == CaromStage.Seat, 0);
            ulong before = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            yield return Press("ResumeButton");
            Assert.AreEqual(CaromStage.Seat, Round.Stage);
            yield return TapSeatTooEarly(before);
            yield return WaitUntil(() => Round.StageTime > 0.45, "잠깐");
            yield return SitAt(SeatThatHolds());
            Assert.AreNotEqual(CaromStage.Seat, Round.Stage);
            Assert.AreNotEqual(before, Round.Match.Fingerprint());
        }

        /// <summary>때마다 처음 만난 자리에서 끄고 켜며 끝까지 친 판이 끄지 않고 친 판과 같고, 구슬은 한 번 얻는다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Killed_InEveryStage_GoesOnAsTheSameMatch([Values] CaromGame game, [Values] bool isDuo)
        {
            const ulong Seed = 5;
            var whole = new List<ulong>();
            yield return OpenBoard();
            Begin();
            yield return PlayRound(whole, () => false, 3);

            FreshStart(SystemLanguage.English);
            yield return OpenBoard();
            Begin();
            var states = new List<ulong>();
            var killed = new HashSet<CaromStage>();
            while (true)
            {
                yield return PlayRound(states, () => !killed.Contains(Round.Stage) && (Round.StageTime > 0.15 || IsDecided(Round.Stage)), 3);
                if (!killed.Add(Round.Stage)) break;
                ulong before = Round.Match.Fingerprint();
                (int, int) scores = (Round.Match.ScoreOf(0), Round.Match.ScoreOf(1));
                CaromStage stage = Round.Stage;
                ColdStart(SystemLanguage.English);
                yield return OpenBoard();
                Assert.IsNotNull(Round, stage + " 에서 끈 판이 저절로 이어지지 않는다");
                Assert.AreEqual(isDuo, Round.IsDuo);
                if (isDuo && stage != CaromStage.Over && Round.Match.ShotCount > 0) Assert.AreEqual(CaromStage.Pass, Round.Stage, stage + " 에서 끈 판이 폰을 넘기지 않고 이어진다");

                // 겨누며 옮긴 상대의 자리는 샷과 함께 적힌다. 그 샷을 되살리면 옮기기 바로 앞이다.
                if (stage == CaromStage.RivalAim && game == CaromGame.Three && Round.Match.Fingerprint() != before)
                {
                    states.RemoveAt(states.Count - 1);
                    before = states[states.Count - 1];
                }

                // 씬이 열리는 몇 프레임 사이에 상대가 벌써 옮겼을 수 있다. 그것도 끄지 않은 판의 바로 다음이어야 한다.
                int at = whole.IndexOf(before);
                ulong now = Round.Match.Fingerprint();
                Assert.IsTrue(now == before || (at >= 0 && at + 1 < whole.Count && now == whole[at + 1]), stage + " 에서 끈 판이 다른 판이 되었다");
                Assert.AreEqual(scores, (Round.ScoreOf(0), Round.ScoreOf(1)), "보이는 점수");
                if (stage == CaromStage.Over) break;
            }

            CollectionAssert.AreEqual(whole, states);
            CaromStage[] must = isDuo ? new[] { CaromStage.Pass, CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.Over } : new[] { CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.RivalAim, CaromStage.Over };
            CollectionAssert.IsSupersetOf(killed, must);
            if (game == CaromGame.Four) CollectionAssert.IsSupersetOf(killed, new[] { CaromStage.Paws, CaromStage.Seat });
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            Assert.AreEqual(!isDuo && Round.Match.Winner == CaromPlay.Me, Book.HasBead(new CaromCell(game, 0, 0)));
            TestContext.WriteLine(game + ", 끈 때: " + string.Join(", ", killed));

            void Begin()
            {
                if (isDuo) Opener.OpenDuo(new CaromDeal(game, 2, 2, 2), Seed, CaromPlay.Me);
                else Opener.Open(0, game, 0, Seed, CaromPlay.Me);
            }
        }

        /// <summary>망가진 판은 그 판만 버리고 구슬판이 그렇다고 말한다. 구슬은 그대로다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator BrokenMatch_IsDropped_AndTheBoardSaysSo([Values] bool isUnreadable)
        {
            yield return OpenBoard();
            GiveBeads(CaromGame.Four, 0);
            Opener.Open(0, CaromGame.Four, 1, 5, CaromPlay.Me);
            yield return null;
            string whole = File.ReadAllText(SaveFile);

            // 칸이 없는 상대는 읽을 때, 한 자리에 앉은 두 고양이는 되살릴 때 걸린다
            string broken = isUnreadable ? whole.Replace("\\\"_rival\\\":0", "\\\"_rival\\\":8") : Regex.Replace(whole, "_seats\\\\\":\\[(\\d),\\d\\]", "_seats\\\":[$1,$1]");
            Assert.AreNotEqual(whole, broken, "전제");
            File.WriteAllText(SaveFile, broken);
            LogAssert.ignoreFailingMessages = true;
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.IsNull(Round);
            Assert.AreEqual(TextOf(GameText.SaveMatchLost), LabelOf("NoticeLine"));
            Assert.IsTrue(Book.HasBead(new CaromCell(CaromGame.Four, 0, 0)));
            Assert.IsNull(GameObject.Find("ResumeButton"));
        }

        /// <summary>디스크가 차면 판 안에서 한 번 말하고, 판은 그대로 친다. 다시 써지면 그동안의 것이 모두 남는다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator SaveThatFails_IsToldInTheMatch_AndNothingIsLost()
        {
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Four, 1, 5, CaromPlay.Me);
            string folder = Path.GetDirectoryName(SaveFile);
            Directory.Move(folder, folder + ".kept");
            File.WriteAllText(folder, "길이 막혔다");
            LogAssert.ignoreFailingMessages = true;
            yield return PlayRound(null, () => Round.Match.ShotCount > 0);
            yield return null;
            Assert.IsTrue(IsShown("BoardSaveFailed"));
            yield return PlayRound(null, () => Round.Match.ShotCount > 2 && Round.Stage == CaromStage.Aim, 0);
            Assert.IsFalse(IsShown("BoardSaveFailed"), "한 번만 말한다");
            ulong now = Round.Match.Fingerprint();
            File.Delete(folder);
            Directory.Move(folder + ".kept", folder);

            // 앱이 뒤로 물러날 때 다시 쓴다
            SendBack(true);
            LogAssert.ignoreFailingMessages = false;
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.AreEqual(now, Round.Match.Fingerprint());
        }

        /// <summary>당기다가 전화가 오면 치지 않고, 그때 꺼져도 같은 판이다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Call_WhileTheFingerIsDown_DecidesNothing([Values] CaromGame game)
        {
            yield return OpenBoard();
            Opener.Open(0, game, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            ulong before = Round.Match.Fingerprint();
            yield return Pull(0.7);
            SendBack(true);
            SendBack(false);
            yield return Touch(TouchPhase.Ended, PullPixel(0.7));
            yield return null;
            Assert.AreEqual((CaromStage.Aim, 0), (Round.Stage, Round.Match.ShotCount));
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            Assert.AreEqual(before, Round.Match.Fingerprint());
        }

        /// <summary>타이틀의 설정과 꾸미기가 이 씬에서도 든다: 왼손, 섬세한 조준, 늘 빨리, 흔들림 줄이기.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Settings_ReachThisTable()
        {
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Four, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            double share = Carom.Hand.ShareAt(200.0);
            Assert.IsFalse(Carom.Layout.IsLeftHanded);
            var device = Services.Get<DeviceSettings>();
            device.SetLeftHanded(true);
            device.SetReduceShake(true);
            Services.Get<PoolSettings>().SetFineAim(true);
            Services.Get<PoolSettings>().SetAlwaysFast(true);
            ColdStart(SystemLanguage.English);
            yield return OpenBoard();
            yield return WaitForStage(CaromStage.Aim);
            Assert.AreEqual(share * 0.5, Carom.Hand.ShareAt(200.0), 1e-6);
            Assert.IsTrue(Carom.Layout.IsLeftHanded);
            Round.Aim(Round.Match.Balls.X(1) - Round.Match.Balls.X(0), Round.Match.Balls.Y(1) - Round.Match.Balls.Y(0));
            Carom.Shoot(1.0);
            Assert.IsTrue(Carom.Hand.IsHurrying);
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Assert.IsFalse(Object.FindObjectsByType<SpriteRenderer>().Any(x => x.enabled && x.name.StartsWith("Dust", StringComparison.Ordinal)), "초크 가루");
            }
        }

        // 정하는 때는 PlayRound 가 바로 정하고, 상대의 생각은 답이 나오는 대로 끝난다: 들어선 그 프레임에서 끈다
        private static bool IsDecided(CaromStage stage) => stage == CaromStage.Pass || stage == CaromStage.Aim || stage == CaromStage.Seat || stage == CaromStage.RivalThink;

        private static ulong FingerprintOf(CaromGoing going)
        {
            var hall = Object.FindAnyObjectByType<CatGames.CatPool.View.CaromScene>().Hall;
            var match = new CaromMatch(going.Deal.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable()));
            Assert.IsTrue(match.TryRestore(going.State));
            return match.Fingerprint();
        }
    }
}
#endif
