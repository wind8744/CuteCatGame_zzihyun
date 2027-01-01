#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>해 본 사람이 잘못 읽은 표시들이 이제 맞게 말하나 (M2 §8 S3 의 관문): 칠판의 줄이 서고 지는 때, 잡을 공의 고리, 맞은 공의 화살, 띠의 자국.</summary>
    public sealed class CaromSignsTests : CaromTestBase
    {
        private const string SoftLine = "BoardSoft";
        private const string PullLine = "BoardPulled";
        private const string HabitLine = "BoardMochi";

        private static readonly string[] s_myReasons = { SoftLine, "BoardNoBall0", "BoardOneBall0", "BoardShort0", "BoardShort1" };

        /// <summary>조금 약했던 샷에만 그렇게 말하고, 상대가 겨누기 시작하면 내 샷의 글은 없다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Board_SaysSoftOnlyWhenItWas_AndForgetsItWhenTheRivalAims([Values] CaromGame game, [Values] bool isSoft)
        {
            yield return OpenCarom();
            Opener.Open(0, game, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            CaromShot shot = isSoft ? FindShot(IsSoft, "조금 약한 샷") : FindShot((one, outcome) => outcome.Miss == CaromMiss.OneBall && !IsSoft(one, outcome), "하나만 맞히는 샷");
            yield return PlayExactly(shot);
            Carom.Shoot(shot.Power);
            yield return WaitForStage(CaromStage.Hush);
            Assert.AreEqual(isSoft, Round.WasSoft);
            Assert.AreEqual(isSoft, IsShown(SoftLine));
            if (game == CaromGame.Four)
            {
                yield return WaitForStage(CaromStage.Seat);
                yield return SitAt(Round.Match.SeatOf(CaromPlay.Me));
            }

            yield return WaitForStage(CaromStage.RivalAim);
            yield return null;
            foreach (string line in s_myReasons) Assert.IsFalse(IsShown(line), line + ": 상대가 겨누는데 내 샷의 글이 서 있다");
        }

        /// <summary>자리의 버릇은 판이 열릴 때의 이야기다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Habit_IsToldBeforeTheFirstShot_AndNeverAfter()
        {
            yield return OpenCarom();
            yield return WaitForStage(CaromStage.Aim);
            yield return WaitUntil(() => IsShown(HabitLine), "버릇");
            for (int i = 0; i < 2000 && Round.Stage != CaromStage.Over; i++)
            {
                if (Round.Stage == CaromStage.Aim)
                {
                    CaromShot shot = CaromShot.Toward(Round.AimX, Round.AimY, 0.1);
                    Carom.Shoot(shot.Power);
                    yield return null;
                }
                else if (Round.Stage == CaromStage.Seat)
                {
                    Round.Sit(Round.Match.SeatOf(CaromPlay.Me));
                }

                Round.Tick(0.2, true);
                yield return null;
                Assert.IsFalse(IsShown(HabitLine), Round.Stage + ": 첫 샷 뒤에도 버릇이 서 있다");
            }

            Assert.AreEqual(CaromStage.Over, Round.Stage);
        }

        /// <summary>앞발이 공을 처음 끌 때 한 번 말하고, 다음 판에서는 말하지 않는다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Pull_IsExplainedOnce()
        {
            yield return OpenCarom();
            for (int round = 0; round < 2; round++)
            {
                ulong seed = SeedThatPulls();
                Opener.Open(seed, CaromPlay.Me);
                yield return WaitForStage(CaromStage.Aim);
                Assert.AreEqual(round == 0, IsShown(PullLine));
            }
        }

        /// <summary>자리를 미리 볼 때 내가 잡을 공은 내 색의 고리를 두른다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Ring_OfTheBallIWouldHold_IsMine()
        {
            yield return OpenCarom();
            yield return WaitForStage(CaromStage.Aim);
            CaromShot shot = FindShot((one, outcome) => !outcome.IsPoint, "놓치는 샷");
            yield return PlayExactly(shot);
            Carom.Shoot(shot.Power);
            yield return WaitForStage(CaromStage.Seat);
            Assert.IsNull(GameObject.Find("HoldRing"), "아직 누르지 않았다");
            Vector2 pixel = Carom.Hand.SeatPixel(SeatThatHolds());
            yield return Touch(TouchPhase.Began, pixel);
            yield return Wait(0.3f);
            Assert.AreNotEqual(CaromBalls.None, Round.HeldIfSeated, "전제: 잡을 공이 있다");
            SpriteRenderer ring = GameObject.Find("HoldRing").GetComponent<SpriteRenderer>();
            Assert.AreEqual(PoolPalette.Of(CaromPlay.Me), ring.color);
            Round.BallAt(Round.HeldIfSeated, out double x, out double y);
            Assert.AreEqual((float)x, ring.transform.localPosition.x, 1e-4f);
            Assert.AreEqual((float)y, ring.transform.localPosition.y, 1e-4f);
            yield return Touch(TouchPhase.Ended, pixel);
        }

        /// <summary>어디로 겨눠도 맞은 공의 화살은 천 안에 있다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ObjectArrow_StaysOnTheCloth([Values] CaromGame game)
        {
            const int Ways = 120;
            yield return OpenCarom();
            int seen = 0;
            for (ulong seed = 1; seed <= 4; seed++)
            {
                Opener.Open(0, game, 1, seed, CaromPlay.Me);
                yield return WaitForStage(CaromStage.Aim);
                for (int i = 0; i < Ways; i++)
                {
                    double angle = i * 2.0 * Math.PI / Ways;
                    Round.Aim(Math.Sin(angle), Math.Cos(angle));
                    yield return null;
                    GameObject arrow = GameObject.Find("ObjectArrow");
                    if (arrow == null) continue;
                    seen++;
                    Vector3 at = arrow.transform.localPosition;
                    Assert.That(at.x, Is.InRange(0f, (float)Round.Setup.Table.Width));
                    Assert.That(at.y, Is.InRange(0f, (float)Round.Setup.Table.Length));
                }
            }

            Assert.Greater(seen, Ways / 2);
        }

        /// <summary>띠의 자국은 지난 샷을 놓은 바로 그 자리에 선다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Chalk_StandsWhereTheLastPullWasLetGo([Values(0.4, 0.75)] double power, [Values] bool isLeftHanded)
        {
            yield return OpenCarom(7, isLeftHanded: isLeftHanded);
            Opener.Open(0, CaromGame.Three, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            CaromShot miss = FindShot((one, outcome) => outcome.Miss == CaromMiss.NoBall && one.Power > 0.3, "빈 데로 가는 샷");
            yield return AimTo(miss.DirectionX, miss.DirectionY);
            yield return Pull(power);
            float knob = GameObject.Find("BandKnob").transform.localPosition.x;
            yield return LetGo(power);
            Assert.AreEqual(CaromStage.Roll, Round.Stage);
            yield return WaitForMyTurn();
            yield return null;
            Assert.AreEqual(knob, GameObject.Find("BandChalk").transform.localPosition.x, 0.006f);
        }

        private ulong SeedThatPulls()
        {
            var match = new CaromMatch(Round.Setup);
            for (ulong seed = 1; seed < 50; seed++)
            {
                match.Open(seed, CaromPlay.Me);
                if (match.PullOf(CaromPlay.Me).IsMoved || match.PullOf(CaromPlay.Rival).IsMoved) return seed;
            }

            Assert.Fail("끌리는 배치가 없다");
            return 0;
        }
    }
}
#endif
