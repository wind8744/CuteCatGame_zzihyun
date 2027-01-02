#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Settings;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>첫 안내의 연습 여섯을 손가락으로 지난다 (M2 §5.8): 글을 안 읽어도 앞발이 보여 주고, 못 맞히면 다시 놓이고, 넘길 수 있고, 끝나면 모찌의 첫 칸이다.</summary>
    public sealed class CaromLessonTests : CaromTestBase
    {
        private const string Skip = "LessonSkipButton";

        private static readonly Vector2Int[] s_phones = { new Vector2Int(640, 1136), new Vector2Int(1170, 2532) };

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Lessons_ByTouchAlone_LeadToTheFirstMatch([ValueSource(nameof(s_phones))] Vector2Int size, [Values] CaromGame game, [Values] bool isLeftHanded)
        {
            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            yield return OpenBoard(size.x, size.y);
            Opener.Teach(game);
            for (int i = 0; i < 3; i++)
            {
                int lesson = (int)game * 3 + i;
                Assert.AreEqual(lesson, Opener.Lesson);
                yield return WaitForStage(CaromStage.Aim);
                Assert.IsNull(GameObject.Find(Skip), "아직 안 해 본 연습은 못 넘긴다");
                Assert.IsFalse(Carom.View.Trail.IsShown);
                var laid = new Vector2[Round.Setup.BallCount];
                for (int ball = 0; ball < laid.Length; ball++) laid[ball] = PixelOf(ball);

                // 처음 놓인 그대로 치면 못 맞히고, 같은 배치가 다시 놓인다
                yield return MissLesson();
                Assert.AreEqual(CaromStage.Roll, Round.Stage, lesson + ": 치지 못했다");
                yield return WaitForStage(CaromStage.Aim);
                Assert.AreEqual(lesson, Opener.Lesson);
                Assert.AreEqual(1, Round.Tries, lesson + ": 안 배우고도 됐다");
                for (int ball = 0; ball < laid.Length; ball++) Assert.AreEqual(laid[ball], PixelOf(ball), lesson + ": 다른 배치다");
                Assert.IsTrue(Carom.View.Trail.IsShown, "지난 길이 안 남았다");
                yield return null;
                Assert.IsNotNull(GameObject.Find(Skip), "한 번 못 맞히면 넘길 수 있다");

                // 가르친 대로 하면 된다
                CaromPlay played = Round;
                yield return SolveLesson();
                yield return WaitUntil(() => played.Stage == CaromStage.Over || played.Stage == CaromStage.Aim, "끝");
                Assert.AreEqual(CaromStage.Over, played.Stage, lesson + ": 가르친 대로 쳤는데 안 됐다");
                if (i == 2)
                {
                    yield return WaitUntil(() => Opener.IsGettingReady, "연습이 끝났다는 줄");
                    yield return null;
                    Assert.IsTrue(IsShown("BoardReady"), "말없이 판이 열린다");
                    Assert.IsNull(GameObject.Find(Skip));
                }

                yield return WaitUntil(() => Round != played, "다음 배치");
                yield return null;
            }

            Assert.IsNull(Round.Lesson);
            Assert.AreEqual(Carom.Hall.FirstSeedIn(game), Round.Match.Seed, "재서 고른 배치가 아니다");
            Assert.AreEqual(-1, Opener.Lesson);
            Assert.AreEqual(game, Round.Setup.Game);
            Assert.AreEqual(2, Round.Setup.TargetOf(CaromPlay.Me));
            Assert.AreEqual(3, Round.Setup.TargetOf(CaromPlay.Rival));
            Assert.IsNull(GameObject.Find(Skip));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Skip_AfterAMiss_GoesOn([Values] CaromGame game)
        {
            yield return OpenBoard(640, 1136);
            Opener.Teach(game);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual((int)game * 3 + i, Opener.Lesson);
                yield return WaitForStage(CaromStage.Aim);
                yield return MissLesson();
                yield return WaitUntil(() => Round.Tries == 1, "다시 놓기");
                yield return null;
                yield return null;
                yield return Press(Skip);
            }

            Assert.IsTrue(Opener.IsGettingReady, "셋을 다 넘겼으면 판이다");
            yield return WaitUntil(() => Round.Lesson == null, "첫 판");
            Assert.AreEqual(Carom.Hall.FirstSeedIn(game), Round.Match.Seed);
            Assert.AreEqual(game, Round.Setup.Game);
        }

        /// <summary>가만히 있으면 앞발이 나오고, 잠긴 것을 만지면 바로 나온다. 잠긴 것은 바뀌지 않는다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Coach_ComesWhenIdle_AndAtOnceWhenRefused([NUnit.Framework.Range(0, 5)] int lesson)
        {
            yield return OpenCarom(7, 640, 1136);
            Opener.OpenLesson(lesson);
            yield return WaitForStage(CaromStage.Aim);
            Assert.IsFalse(Carom.View.Lesson.IsCoaching);
            (double x, double y) = Line;
            Vector2 seats = Carom.Hand.SeatPixel(2);
            if (!Round.CanUse(CaromControl.Aim))
            {
                // 당구대를 끌어도 선은 그대로고, 떼면 바로 앞발이다
                Vector2 at = CuePixel() + Vector2.up * (60f * Layout.PixelsPerPoint);
                yield return Touch(TouchPhase.Began, at);
                yield return Touch(TouchPhase.Moved, at + Vector2.right * (40f * Layout.PixelsPerPoint));
                yield return Touch(TouchPhase.Ended, at + Vector2.right * (40f * Layout.PixelsPerPoint));
                Assert.AreEqual((x, y), Line, "잠긴 겨눔이 돌았다");
                yield return null;
                yield return null;
                Assert.IsTrue(Carom.View.Lesson.IsCoaching, "잠긴 것을 만졌는데 아무 말이 없다");
            }

            if (!Round.CanUse(CaromControl.Seat))
            {
                int before = Round.Match.SeatOf(CaromPlay.Me);
                yield return Touch(TouchPhase.Began, seats);
                yield return Touch(TouchPhase.Ended, seats);
                Assert.AreEqual(before, Round.Match.SeatOf(CaromPlay.Me), "잠긴 자리로 옮겼다");
            }

            // 당점을 안 배운 연습에는 단추가 없다. 그 자리를 당겨도 띠다.
            if (!Round.CanUse(CaromControl.Tip))
            {
                yield return Touch(TouchPhase.Began, Carom.TipPlace.Button);
                Assert.IsTrue(Carom.Hand.IsPulling);
                Assert.IsFalse(Carom.IsTipOpen);
                yield return Touch(TouchPhase.Ended, Carom.TipPlace.Button);
                Assert.AreEqual(CaromStage.Aim, Round.Stage);
            }

            yield return Wait(2f);
            Assert.IsTrue(Carom.View.Lesson.IsCoaching, "가만히 있는데 앞발이 안 나온다");
        }

        /// <summary>겨눔을 배우는 연습은 세 번 못 맞히면 칠 쪽이 점으로 보인다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Aim_AfterThreeMisses_IsShown([Values(0, 2, 3)] int lesson)
        {
            yield return OpenCarom(7);
            Opener.OpenLesson(lesson);
            for (int i = 0; i < 3; i++)
            {
                yield return WaitForStage(CaromStage.Aim);
                Assert.IsFalse(Carom.View.Lesson.IsAimShown);
                yield return MissLesson();
                int tries = i + 1;
                yield return WaitUntil(() => Round.Tries == tries, "다시 놓기");
            }

            yield return WaitForStage(CaromStage.Aim);
            Assert.IsTrue(Carom.View.Lesson.IsAimShown);
        }

        /// <summary>삼구에서는 겨누다 어느 빈 자리든 톡 하면 옮긴다. 샷은 안 나가고 겨눔도 그대로다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Seats_WhileAimingInThree_AreAllWithinReach([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isLeftHanded)
        {
            yield return OpenCarom(7, size.x, size.y, isLeftHanded);
            Opener.Open(0, CaromGame.Three, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            (double, double) line = Line;
            int rival = Round.Match.SeatOf(CaromPlay.Rival);
            for (int seat = 1; seat <= Round.Setup.Table.SeatCount; seat++)
            {
                int place = seat % Round.Setup.Table.SeatCount;
                int before = Round.Match.SeatOf(CaromPlay.Me);
                yield return SitAt(place);
                Assert.AreEqual(place == rival ? before : place, Round.Match.SeatOf(CaromPlay.Me), place + " 번 자리");
                Assert.AreEqual(CaromStage.Aim, Round.Stage);
                if (place != rival) Assert.AreEqual(line, Line, "옮겨 앉았는데 겨눔이 바뀌었다");
            }
        }
    }
}
#endif
